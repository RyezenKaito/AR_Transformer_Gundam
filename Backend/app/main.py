import json
import asyncio
import math
import os
import random
import string
import time
from contextlib import asynccontextmanager
from datetime import datetime, timezone
from pathlib import Path
from typing import Any

from fastapi import FastAPI, Header, HTTPException, Query, WebSocket, WebSocketDisconnect
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import FileResponse, JSONResponse
from fastapi.exceptions import RequestValidationError
from pydantic import BaseModel, Field

from app.auth import router as auth_router, _extract_bearer, session_listeners
from app.defaults import default_save_data
from app.administration import router as administration_router, provision_admin
import hmac
from app.db import close_pool, get_conn, init_pool, init_schema

STATIC_DIR = Path(__file__).parent / "static"


class ConnectionHub:
    """Manages live WebSocket connections for Unity clients and the Cloud Dashboard."""

    def __init__(self) -> None:
        self.player_sockets: dict[str, set[WebSocket]] = {}
        self.socket_sessions: dict[WebSocket, str] = {}
        self.dashboard_sockets: set[WebSocket] = set()

    async def connect_player(self, player_id: str, ws: WebSocket, session_id: str = "") -> None:
        await ws.accept()
        self.player_sockets.setdefault(player_id, set()).add(ws)
        self.socket_sessions[ws] = session_id
        await self.broadcast_dashboard({"event": "presence", "onlinePlayers": list(self.player_sockets.keys())})

    async def disconnect_player(self, player_id: str, ws: WebSocket) -> None:
        self.socket_sessions.pop(ws, None)
        sockets = self.player_sockets.get(player_id)
        if sockets:
            sockets.discard(ws)
            if not sockets:
                self.player_sockets.pop(player_id, None)
        await self.broadcast_dashboard({"event": "presence", "onlinePlayers": list(self.player_sockets.keys())})

    async def connect_dashboard(self, ws: WebSocket) -> None:
        await ws.accept()
        self.dashboard_sockets.add(ws)
        await ws.send_json({"event": "presence", "onlinePlayers": list(self.player_sockets.keys())})

    def disconnect_dashboard(self, ws: WebSocket) -> None:
        self.dashboard_sockets.discard(ws)

    async def push_to_player(self, player_id: str, message: dict[str, Any]) -> None:
        dead: list[WebSocket] = []
        for ws in list(self.player_sockets.get(player_id, set())):
            try:
                await ws.send_json(message)
            except Exception:
                dead.append(ws)
        for ws in dead:
            await self.disconnect_player(player_id, ws)

    async def kick_replaced_sessions(self, player_id: str, current_session_id: str) -> None:
        """Single-device rule: a newer login signs every older device out immediately."""
        for ws in list(self.player_sockets.get(player_id, set())):
            if self.socket_sessions.get(ws, "") == current_session_id:
                continue
            try:
                await ws.send_json({"event": "session_replaced", "errorCode": "AUTH_SESSION_REPLACED"})
                await ws.close(code=4001)
            except Exception:
                pass
            await self.disconnect_player(player_id, ws)

    async def push_to_room(self, member_ids: list[str], message: dict[str, Any]) -> None:
        for pid in list(dict.fromkeys(member_ids)):
            await self.push_to_player(pid, message)

    async def broadcast_all_players(self, message: dict[str, Any]) -> None:
        for pid in list(self.player_sockets.keys()):
            await self.push_to_player(pid, message)

    async def broadcast_dashboard(self, message: dict[str, Any]) -> None:
        dead: list[WebSocket] = []
        for ws in list(self.dashboard_sockets):
            try:
                await ws.send_json(message)
            except Exception:
                dead.append(ws)
        for ws in dead:
            self.disconnect_dashboard(ws)


hub = ConnectionHub()


@asynccontextmanager
async def lifespan(_: FastAPI):
    init_pool()
    init_schema()
    provision_admin()
    loop = asyncio.get_running_loop()

    def on_session_replaced(player_id: str, session_id: str) -> None:
        # Login runs in FastAPI's threadpool; hop back onto the event loop.
        asyncio.run_coroutine_threadsafe(hub.kick_replaced_sessions(player_id, session_id), loop)

    session_listeners.append(on_session_replaced)
    yield
    session_listeners.remove(on_session_replaced)
    close_pool()


app = FastAPI(
    title="AR Transformer Gundam — Cloud & Docker Backend",
    version="1.0.0",
    description="REST + Real-time WebSocket Cloud Backend for Unity (AR Transformer Gundam).",
    lifespan=lifespan,
)

app.add_middleware(
    CORSMiddleware,
    allow_origins=[x.strip() for x in os.getenv("GUNDAM_CORS_ORIGINS", "http://localhost:8000,http://127.0.0.1:8000").split(",") if x.strip()],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)
app.include_router(auth_router)
app.include_router(administration_router)


@app.exception_handler(HTTPException)
async def api_error(_, error: HTTPException):
    detail = str(error.detail)
    code = detail if detail.replace("_", "").isalnum() and detail.upper() == detail else "REQUEST_FAILED"
    return JSONResponse(status_code=error.status_code, content={"detail": detail, "errorCode": code})


@app.exception_handler(RequestValidationError)
async def invalid_request(request, _):
    code = "AUTH_INVALID_REQUEST" if request.url.path.startswith("/api/auth/") else "REQUEST_INVALID"
    return JSONResponse(status_code=422, content={"detail": code, "errorCode": code})


def require_owner(player_id: str, authorization: str | None) -> None:
    if _extract_bearer(authorization)["pid"] != player_id:
        raise HTTPException(403, detail="PROFILE_OWNER_REQUIRED")


def require_admin(key: str | None) -> None:
    expected = os.getenv("GUNDAM_ADMIN_KEY", "")
    if not expected or not key or not hmac.compare_digest(key, expected):
        raise HTTPException(403, detail="ADMIN_KEY_REQUIRED")


class SavePlayerRequest(BaseModel):
    expectedVersion: int = Field(..., ge=0)
    saveData: dict[str, Any] = Field(..., description="Serialized PlayerProgress.SaveData JSON from Unity")
    summary: str = Field(default="Synced profile from Unity client", max_length=200)


class VictoryRequest(BaseModel):
    claimId: str = Field(..., min_length=1, max_length=120)
    stageId: str = Field(default="Stage_1_1", max_length=64)
    credits: int = Field(..., ge=0, le=1_000_000)
    fCores: int = Field(..., ge=0, le=10_000)


class GiftRequest(BaseModel):
    credits: int = Field(default=0, ge=0, le=1_000_000)
    crystals: int = Field(default=0, ge=0, le=100_000)
    fCores: int = Field(default=0, ge=0, le=10_000)
    xpChips: int = Field(default=0, ge=0, le=500)
    note: str = Field(default="Cloud Supply Drop", max_length=120)


class ProvisionAdminAccountRequest(BaseModel):
    username: str = Field(..., min_length=3, max_length=24)
    password: str = Field(default="", max_length=64)
    commanderName: str = Field(default="", max_length=24)
    unlockAll: bool = True


class FeedbackRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)
    description: str = Field(..., min_length=5, max_length=4000)
    diagnostics: str = Field(default="", max_length=20000)


@app.post("/api/feedback")
def submit_feedback(body: FeedbackRequest, authorization: str | None = Header(default=None)):
    require_owner(body.playerId, authorization)
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute(
                "INSERT INTO feedback_reports (player_id, description, diagnostics) VALUES (%s, %s, %s) RETURNING id;",
                (body.playerId, body.description, body.diagnostics),
            )
            row = cur.fetchone()
    return {"accepted": True, "reportId": row["id"]}


class LiveConfigRequest(BaseModel):
    eventTitle: str = Field(default="SIGNAL FROM ORBIT", max_length=80)
    eventBanner: str = Field(default="SECTOR 07 CLOUD SYNC ACTIVE", max_length=120)
    creditRewardMultiplier: float = Field(default=1.0, ge=0.5, le=5.0)
    maintenanceMode: bool = False
    motd: str = Field(default="", max_length=240)


MAX_ROOM_PLAYERS = 4
# 1v1 PvP is strictly two players: enforced on create, join and battle entry.
PVP_MAX_PLAYERS = 2


def is_pvp_mode(mode: str | None) -> bool:
    return "PVP" in (mode or "").strip().upper()


def room_capacity(room: dict[str, Any]) -> int:
    cap = int(room.get("maxPlayers", MAX_ROOM_PLAYERS))
    return min(cap, PVP_MAX_PLAYERS) if is_pvp_mode(room.get("mode")) else cap


def normalize_stage_id(stage_id: str | None) -> str:
    """'CH-01', 'ch-1 ' and 'CH-1' all name the same Challenge tier."""
    clean = (stage_id or "").strip().upper()
    if clean.startswith("CH-") and clean[3:].isdigit():
        return f"CH-{int(clean[3:])}"
    return clean


def room_is_stage_bound(room: dict[str, Any]) -> bool:
    return not is_pvp_mode(room.get("mode"))


def normalize_server_code(value: str | None) -> str:
    clean = (value or "").strip().upper()
    return clean if clean in {"S1", "S2", "S3"} else "S1"


def room_is_cross_server(room_or_mode: dict[str, Any] | str) -> bool:
    """Only Boss Challenge rooms are visible and joinable across servers (S1 <-> S2).
    PvP Arena and Story Campaign (small stages) are strictly isolated per server."""
    mode = room_or_mode.get("mode", "") if isinstance(room_or_mode, dict) else str(room_or_mode or "")
    return mode.strip().upper() == "CHALLENGE"


def _player_is_admin(player_id: str) -> bool:
    """Server-authoritative check whether a player account holds the 'admin' role."""
    if not player_id:
        return False
    try:
        with get_conn() as conn:
            with conn.cursor() as cur:
                cur.execute("SELECT role FROM accounts WHERE player_id = %s;", (player_id,))
                row = cur.fetchone()
        return bool(row and str(row.get("role") or "").strip().lower() == "admin")
    except Exception:
        return False


def require_challenge_unlocked(player_id: str, stage_id: str | None) -> None:
    """Shared Story/Challenge entry guard. Explicit Admin unlocks persist in saves."""
    from app.progression import can_enter, normalize
    stage = normalize(stage_id)
    if stage in ("", "PVP_ARENA"):
        return
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute("SELECT save_data FROM players WHERE player_id = %s;", (player_id,))
            row = cur.fetchone()
    save = ((row or {}).get("save_data") or {})
    if not can_enter(stage, save):
        raise HTTPException(status_code=403, detail="CHALLENGE_LOCKED" if stage.startswith("CH-") else "STORY_LOCKED")


class RoomMemberPayload(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)
    commanderName: str = Field(default="Commander", max_length=40)
    unitId: str = Field(default="Extreme", max_length=32)
    level: int = Field(default=20, ge=1, le=99)
    power: int = Field(default=1000, ge=0, le=999999)
    expectedMode: str = Field(default="", max_length=32)
    # Map the joining client currently has selected. A co-op room is bound to the
    # host's map, so a guest on another map is refused instead of fighting a
    # different boss in the "same" room.
    expectedStageId: str = Field(default="", max_length=32)
    serverCode: str = Field(default="S1", max_length=16)


class CreateRoomRequest(RoomMemberPayload):
    mode: str = Field(default="CHALLENGE", max_length=32)
    stageId: str = Field(default="CH-01", max_length=32)
    maxPlayers: int = Field(default=4, ge=2, le=4)


class ReadyRoomRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)
    ready: bool = True


class LeaveRoomRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)


class LaunchRoomRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)


class BattleEnemyInit(BaseModel):
    index: int = Field(..., ge=0, le=5)
    name: str = Field(default="RX-78-2", max_length=64)
    maxHp: int = Field(..., ge=1, le=999999)
    maxArmor: float = Field(default=0, ge=0, le=999999)


class BattleInitRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)
    commanderName: str = Field(default="Commander", max_length=40)
    unitId: str = Field(default="Extreme", max_length=32)
    maxHp: int = Field(..., ge=1, le=999999)
    maxArmor: float = Field(default=0, ge=0, le=999999)
    enemies: list[BattleEnemyInit] = Field(default_factory=list)
    stageId: str = Field(default="", max_length=32)


class BattleHitRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)
    commanderName: str = Field(default="Commander", max_length=40)
    unitId: str = Field(default="Extreme", max_length=32)
    targetIndex: int = Field(default=0, ge=0, le=5)
    targetPlayerId: str = Field(default="", max_length=40)
    damage: int = Field(default=0, ge=0, le=999999)
    armorDamage: float = Field(default=0, ge=0, le=999999)
    armorBroken: bool = False
    skillName: str = Field(default="ATTACK", max_length=48)
    skillSlot: int = Field(default=-1, ge=-1, le=3)


class BattleActionRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)
    commanderName: str = Field(default="Commander", max_length=40)
    unitId: str = Field(default="Unicorn", max_length=32)
    actorRole: str = Field(default="PLAYER", max_length=16)
    skillSlot: int = Field(default=0, ge=0, le=3)
    skillName: str = Field(default="ATTACK", max_length=48)
    targetIndex: int = Field(default=0, ge=0, le=5)
    targetPlayerId: str = Field(default="", max_length=40)


class BattleSelfSyncRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)
    hp: int = Field(..., ge=0, le=999999)
    maxHp: int = Field(..., ge=1, le=999999)
    armor: float = Field(default=0, ge=0, le=999999)
    maxArmor: float = Field(default=0, ge=0, le=999999)


class BattleEndTurnRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)
    commanderName: str = Field(default="Commander", max_length=40)
    skillName: str = Field(default="ACTION", max_length=48)
    hp: int = Field(default=-1, ge=-1, le=999999)
    maxHp: int = Field(default=-1, ge=-1, le=999999)
    armor: float = Field(default=-1.0, ge=-1.0, le=999999)
    maxArmor: float = Field(default=-1.0, ge=-1.0, le=999999)


class BattleAbortRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)
    commanderName: str = Field(default="Commander", max_length=40)


class BattleDomainStartRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)
    force: bool = False
    triggerRatio: float = Field(default=0.50, ge=0.1, le=0.9)


class BattleDomainResultRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)
    won: bool
    score: int = Field(default=0, ge=0, le=9999999)
    mistakes: int = Field(default=0, ge=0, le=99)


class BattleRetryRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)
    commanderName: str = Field(default="Commander", max_length=40)


class BattleRetryRespondRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)
    accept: bool = True


class OnlineRoomStore:
    """In-memory real-time Online Squad / PvP Room manager (capped at 4 players per room)."""

    def __init__(self) -> None:
        self.rooms: dict[str, dict[str, Any]] = {}

    def _gen_code(self) -> str:
        alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"
        for _ in range(40):
            code = "".join(random.choices(alphabet, k=4))
            if code not in self.rooms:
                return code
        return "".join(random.choices(string.ascii_uppercase + string.digits, k=6))

    @staticmethod
    def _all_admin_demo(room: dict[str, Any]) -> bool:
        members = room.get("members") or []
        return (not is_pvp_mode(room.get("mode", ""))) and bool(members) and all(bool(m.get("isAdmin")) for m in members)

    def _serialize(self, room: dict[str, Any]) -> dict[str, Any]:
        return {
            "code": room["code"],
            "mode": room["mode"],
            "stageId": room["stageId"],
            "serverCode": normalize_server_code(room.get("serverCode")),
            "crossServer": room_is_cross_server(room),
            "allAdminDemo": self._all_admin_demo(room),
            "hostPlayerId": room["hostPlayerId"],
            "status": room["status"],
            "maxPlayers": room_capacity(room),
            "playerCount": len(room["members"]),
            "createdAt": room["createdAt"],
            "members": room["members"],
        }

    def list_rooms(self) -> list[dict[str, Any]]:
        active = [r for r in self.rooms.values() if r.get("status") != "aborted"]
        return [self._serialize(r) for r in active[-20:]]

    def get_room(self, code: str) -> dict[str, Any] | None:
        r = self.rooms.get(code.upper())
        return self._serialize(r) if r else None

    def create(self, req: CreateRoomRequest, is_admin: bool = False) -> dict[str, Any]:
        # Remove player from any previous room first
        self.remove_player_everywhere(req.playerId)
        code = self._gen_code()
        mode_up = req.mode.upper()
        if is_pvp_mode(mode_up):
            mode_up = "PVP ARENA"
        cap = PVP_MAX_PLAYERS if is_pvp_mode(mode_up) else max(2, min(MAX_ROOM_PLAYERS, int(req.maxPlayers)))
        srv_code = normalize_server_code(req.serverCode)
        room = {
            "code": code,
            "mode": mode_up,
            "stageId": normalize_stage_id(req.stageId) if mode_up != "PVP ARENA" else req.stageId,
            "serverCode": srv_code,
            "maxPlayers": cap,
            "hostPlayerId": req.playerId,
            "status": "open",
            "createdAt": datetime.now(timezone.utc).isoformat(),
            "members": [
                {
                    "playerId": req.playerId,
                    "commanderName": req.commanderName or req.playerId,
                    "unitId": req.unitId or "Extreme",
                    "level": req.level,
                    "power": req.power,
                    "serverCode": srv_code,
                    "ready": True,
                    "isHost": True,
                    "isAdmin": bool(is_admin),
                }
            ],
        }
        self.rooms[code] = room
        return self._serialize(room)

    def join(self, code: str, req: RoomMemberPayload, is_admin: bool = False) -> tuple[dict[str, Any], list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            raise HTTPException(status_code=404, detail="ROOM_NOT_FOUND")
        if room["status"] == "deployed":
            raise HTTPException(status_code=409, detail="Room has already deployed")
        expected_mode = (req.expectedMode or "").strip().upper()
        room_mode = (room.get("mode") or "").strip().upper()
        if expected_mode and room_mode and expected_mode != room_mode:
            raise HTTPException(
                status_code=400,
                detail=f"Room {room['code']} is {room_mode} — open {room_mode} to join!",
            )
        expected_stage = normalize_stage_id(req.expectedStageId)
        if room_is_stage_bound(room) and expected_stage and expected_stage != normalize_stage_id(room.get("stageId")):
            raise HTTPException(status_code=409, detail="ROOM_STAGE_MISMATCH")
        join_server = normalize_server_code(req.serverCode)
        room_server = normalize_server_code(room.get("serverCode"))
        if not room_is_cross_server(room) and join_server != room_server:
            raise HTTPException(status_code=409, detail="ROOM_SERVER_MISMATCH")
        for m in room["members"]:
            if m["playerId"] == req.playerId:
                m["commanderName"] = req.commanderName or m["commanderName"]
                m["unitId"] = req.unitId or m["unitId"]
                m["level"] = req.level
                m["power"] = req.power
                m["serverCode"] = join_server
                m["isAdmin"] = bool(is_admin)
                return self._serialize(room), [x["playerId"] for x in room["members"]]
        if len(room["members"]) >= room_capacity(room):
            raise HTTPException(status_code=409, detail="ROOM_FULL")
        self.remove_player_everywhere(req.playerId)
        room["members"].append(
            {
                "playerId": req.playerId,
                "commanderName": req.commanderName or req.playerId,
                "unitId": req.unitId or "Extreme",
                "level": req.level,
                "power": req.power,
                "serverCode": join_server,
                "ready": True,
                "isHost": False,
                "isAdmin": bool(is_admin),
            }
        )
        return self._serialize(room), [x["playerId"] for x in room["members"]]

    def set_ready(self, code: str, player_id: str, ready: bool) -> tuple[dict[str, Any], list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            raise HTTPException(status_code=404, detail="ROOM_NOT_FOUND")
        found = False
        for m in room["members"]:
            if m["playerId"] == player_id:
                m["ready"] = ready
                found = True
                break
        if not found:
            raise HTTPException(status_code=404, detail="ROOM_NOT_MEMBER")
        return self._serialize(room), [x["playerId"] for x in room["members"]]

    def _apply_pvp_forfeit(self, room: dict[str, Any], b: dict[str, Any], leaver_id: str, leaver_name: str = "") -> None:
        """Rule PvP forfeit: leaver loses (0 HP / left) and remaining opponent wins PVP:{opponentId}."""
        actor = b.get("players", {}).get(leaver_id)
        resolved_name = (actor or {}).get("commanderName") or leaver_name or leaver_id
        if not b.get("winner"):
            if actor is not None:
                actor["hp"] = 0
                actor["alive"] = False
                actor["left"] = True
            opponent = None
            for pid, pl in (b.get("players") or {}).items():
                if pid != leaver_id and not pl.get("left"):
                    opponent = pl
                    break
            if opponent is None:
                for m in room.get("members", []):
                    if m["playerId"] != leaver_id:
                        opponent = {"playerId": m["playerId"], "commanderName": m.get("commanderName", m["playerId"])}
                        break
            b["forfeitPlayerId"] = leaver_id
            b["forfeitByName"] = str(resolved_name)
            if opponent:
                opp_id = str(opponent["playerId"])
                opp_name = str(opponent.get("commanderName") or opp_id)
                b["winner"] = f"PVP:{opp_id}"
                b["winnerName"] = opp_name
                b["feed"].insert(0, f"{resolved_name} THOÁT TRẬN (XỬ THUA) — {opp_name} CHIẾN THẮNG PVP!")
            else:
                b["feed"].insert(0, f"{resolved_name} ĐÃ RỜI TRẬN PVP")
        room["status"] = "aborted"
        b["aborted"] = True
        b["abortedBy"] = str(resolved_name)
        del b["feed"][10:]

    def leave(self, code: str, player_id: str) -> tuple[dict[str, Any] | None, list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            return None, []
        affected = [x["playerId"] for x in room["members"]]
        b = room.get("battle")
        if b and is_pvp_mode(room["mode"]) and room.get("status") == "deployed":
            leaver_member = next((m for m in room["members"] if m["playerId"] == player_id), None)
            self._apply_pvp_forfeit(room, b, player_id, (leaver_member or {}).get("commanderName", ""))
            b["seq"] = int(b.get("seq", 0)) + 1
        if b and not is_pvp_mode(room["mode"]):
            leaver_member = next((m for m in room["members"] if m["playerId"] == player_id), None)
            self._finalize_coop_departure(room, b, player_id, (leaver_member or {}).get("commanderName", ""), allow_abort=True)
            b["seq"] = int(b.get("seq", 0)) + 1
            if not room["members"]:
                self.rooms.pop(code.upper(), None)
                return None, affected
            return self._serialize(room), affected
        room["members"] = [m for m in room["members"] if m["playerId"] != player_id]
        if not room["members"]:
            self.rooms.pop(code.upper(), None)
            return None, affected
        if room["hostPlayerId"] == player_id:
            room["hostPlayerId"] = room["members"][0]["playerId"]
            room["members"][0]["isHost"] = True
        return self._serialize(room), affected

    def remove_player_everywhere(self, player_id: str) -> None:
        for code in list(self.rooms.keys()):
            room = self.rooms[code]
            if any(m["playerId"] == player_id for m in room["members"]):
                self.leave(code, player_id)

    def launch(self, code: str, player_id: str) -> tuple[dict[str, Any], list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            raise HTTPException(status_code=404, detail="ROOM_NOT_FOUND")
        if room["hostPlayerId"] != player_id:
            raise HTTPException(status_code=403, detail="ROOM_HOST_REQUIRED")
        if len(room["members"]) < 2:
            raise HTTPException(status_code=409, detail="ROOM_MIN_PLAYERS_REQUIRED")
        room["status"] = "deployed"
        first_turn_pid = room["members"][0]["playerId"] if room["members"] else ""
        first_turn_name = room["members"][0]["commanderName"] if room["members"] else "HOST"
        room["battle"] = {
            "mode": room["mode"],
            "enemies": [],
            "players": {
                m["playerId"]: {
                    "playerId": m["playerId"],
                    "commanderName": m["commanderName"],
                    "unitId": m["unitId"],
                    "hp": 1000,
                    "maxHp": 1000,
                    "armor": 250.0,
                    "maxArmor": 250.0,
                    "totalDamage": 0,
                    "alive": True,
                    "initialized": False,
                }
                for m in room["members"]
            },
            "activeTurnPlayerId": first_turn_pid,
            "turnNumber": 1,
            "feed": [f"TURN 01: {first_turn_name}'S TURN" if len(room["members"]) > 1 else f"ONLINE {room['mode']} MATCH STARTED (1 PILOT)"],
            "winner": "",
            "seq": 1,
        }
        return self._serialize(room), [x["playerId"] for x in room["members"]]

    @staticmethod
    def _default_domain() -> dict[str, Any]:
        return {
            "active": False,
            "triggered": False,
            "resolved": False,
            "triggerRatio": 0.50,
            "startedAt": 0.0,
            "timeoutSeconds": 38,
            "participants": [],
            "results": {},
            "winnersCount": 0,
            "totalCount": 0,
            "bossDamageApplied": 0,
            "summary": "",
        }

    @staticmethod
    def _is_domain_boss_stage(room: dict[str, Any]) -> bool:
        sid = normalize_stage_id(room.get("stageId") or "")
        return sid in ("CH-6", "6-5")

    def _is_pilot_active_alive(self, room: dict[str, Any], b: dict[str, Any], pid: str) -> bool:
        if not any(m["playerId"] == pid for m in (room.get("members") or [])):
            return False
        p = (b.get("players") or {}).get(pid)
        if p is None:
            return True
        if p.get("left") or not p.get("alive", True) or int(p.get("hp", 0)) <= 0:
            return False
        return True

    def _advance_turn_past(self, room: dict[str, Any], b: dict[str, Any], departed_pid: str) -> None:
        if is_pvp_mode(room.get("mode", "")) or b.get("winner"):
            return
        cur = b.get("activeTurnPlayerId", "")
        member_ids = [m["playerId"] for m in (room.get("members") or [])]
        if cur == departed_pid or not any(pid == cur for pid in member_ids) or not self._is_pilot_active_alive(room, b, cur):
            remaining_alive = [pid for pid in member_ids if self._is_pilot_active_alive(room, b, pid)]
            if remaining_alive:
                b["activeTurnPlayerId"] = remaining_alive[0]

    def _sync_domain_participants(self, room: dict[str, Any], b: dict[str, Any]) -> bool:
        dom = b.get("domain")
        if not isinstance(dom, dict) or not dom.get("active") or dom.get("resolved"):
            return False
        dom["participants"] = [
            pid for pid in (dom.get("participants") or [])
            if self._is_pilot_active_alive(room, b, pid)
        ]
        dom["totalCount"] = len(dom["participants"])
        return self._resolve_domain_if_ready(room, b)

    def _start_domain_locked(self, room: dict[str, Any], b: dict[str, Any], trigger_ratio: float = 0.50, force: bool = False) -> bool:
        if is_pvp_mode(room["mode"]) or b.get("winner") or b.get("aborted"):
            return False
        dom = b.setdefault("domain", self._default_domain())
        if dom.get("triggered"):
            return False
        enemies = b.get("enemies") or []
        if enemies:
            boss = enemies[0]
            if int(boss.get("hp", 0)) <= 0:
                return False
            max_hp = max(1, int(boss.get("maxHp", 1)))
            if force:
                cap_hp = max(1, int(math.floor(max_hp * max(0.05, trigger_ratio - 0.01))))
                if int(boss["hp"]) > cap_hp:
                    boss["hp"] = cap_hp
            elif (int(boss["hp"]) / float(max_hp)) > trigger_ratio:
                return False
        elif not force:
            return False

        # Participants = strictly alive & still-in-room pilots (dead/left teammates NEVER enter or block Audition!)
        member_ids = [m["playerId"] for m in room["members"]]
        participants = [pid for pid in member_ids if self._is_pilot_active_alive(room, b, pid)]
        if not participants:
            return False

        dom["active"] = True
        dom["triggered"] = True
        dom["resolved"] = False
        dom["triggerRatio"] = float(trigger_ratio)
        dom["startedAt"] = time.time()
        dom["timeoutSeconds"] = 38
        dom["participants"] = participants
        dom["results"] = {}
        dom["winnersCount"] = 0
        dom["totalCount"] = len(participants)
        dom["bossDamageApplied"] = 0
        dom["summary"] = ""
        b["feed"].insert(0, f"BOSS DOMAIN 50% EXPANSION! ({len(participants)} PILOTS ENTER AUDITION)")
        del b["feed"][10:]
        return True

    def _resolve_domain_if_ready(self, room: dict[str, Any], b: dict[str, Any], force_timeout: bool = False) -> bool:
        dom = b.get("domain")
        if not dom or not dom.get("active") or dom.get("resolved"):
            return False
        participants = list(dom.get("participants") or [])
        if not participants:
            dom["active"] = False
            dom["resolved"] = True
            return True

        results = dom.setdefault("results", {})
        elapsed = time.time() - float(dom.get("startedAt", 0.0))
        timed_out = force_timeout or (elapsed >= float(dom.get("timeoutSeconds", 38)))
        if not timed_out and not all(pid in results for pid in participants):
            return False

        # Missing players on timeout default to False (failed) so squad never deadlocks
        winners = sum(1 for pid in participants if bool(results.get(pid, False)))
        total = max(1, len(participants))
        boss_dmg = 0

        enemies = b.get("enemies") or []
        if enemies:
            boss = enemies[0]
            cur_boss_hp = int(boss.get("hp", 0))
            max_arm = float(boss.get("maxArmor", 0.0))
            if winners == total and cur_boss_hp > 0:
                # Perfect Co-op break (e.g. 2/2): -50% current HP ONCE + Armor Break
                boss_dmg = max(1, int(math.ceil(cur_boss_hp * 0.50)))
                boss["hp"] = max(0, cur_boss_hp - boss_dmg)
                boss["armor"] = 0.0
                dom["summary"] = f"PHÁ LÃNH ĐỊA HOÀN HẢO ({winners}/{total})! BOSS -{boss_dmg} HP & VỠ GIÁP"
            elif winners > 0 and cur_boss_hp > 0:
                # Partial Co-op break (e.g. 1/2 -> -25% HP): scaled cleanly by winners/total * 50%
                frac = 0.50 * (winners / float(total))
                boss_dmg = max(1, int(math.ceil(cur_boss_hp * frac)))
                boss["hp"] = max(0, cur_boss_hp - boss_dmg)
                pct = int(round(frac * 100))
                dom["summary"] = f"PHÁ LÃNH ĐỊA BÁN PHẦN ({winners}/{total})! BOSS -{pct}% HP · NGƯỜI THUA -50% HP"
            else:
                # Total Co-op fail (0/2): Boss takes 0 dmg and recovers +25% maxArmor
                if max_arm > 0.0:
                    boss["armor"] = min(max_arm, float(boss.get("armor", 0.0)) + max_arm * 0.25)
                dom["summary"] = f"PHÁ LÃNH ĐỊA THẤT BẠI (0/{total})! BOSS +25% GIÁP · CẢ ĐỘI -50% HP"

        # Apply personal -50% current HP penalty (floor = 1 HP) ONLY to losing players
        for pid in participants:
            if bool(results.get(pid, False)):
                continue
            p = b["players"].get(pid)
            if p and int(p.get("hp", 0)) > 0:
                cur_hp = int(p["hp"])
                loss = max(1, int(math.ceil(cur_hp * 0.50)))
                p["hp"] = max(1, cur_hp - loss)
                p["alive"] = True

        dom["active"] = False
        dom["resolved"] = True
        dom["winnersCount"] = winners
        dom["totalCount"] = total
        dom["bossDamageApplied"] = boss_dmg
        b["feed"].insert(0, dom["summary"])
        del b["feed"][10:]
        b["seq"] = int(b.get("seq", 0)) + 1
        return True

    def _serialize_battle(self, room: dict[str, Any]) -> dict[str, Any]:
        b = room.setdefault("battle", {"mode": room["mode"], "enemies": [], "players": {}, "activeTurnPlayerId": "", "turnNumber": 1, "feed": [], "winner": "", "seq": 0})
        self._resolve_domain_if_ready(room, b)
        # Derive the shared terminal result from pools on every snapshot, also
        # covering deaths reported at end-turn instead of via /battle/self.
        if not is_pvp_mode(room["mode"]) and not b.get("winner"):
            active_players = [p for p in b["players"].values() if not p.get("left")]
            if b["enemies"] and all(int(enemy["hp"])<=0 for enemy in b["enemies"]):
                b["winner"]="SQUAD_VICTORY"
            elif active_players and all(player.get("initialized") for player in active_players) and all(int(player["hp"])<=0 for player in active_players):
                b["winner"]="SQUAD_DEFEAT"
        dom = b.get("domain") or self._default_domain()
        retry = b.get("retryRequest") or {
            "active": False,
            "requestId": 0,
            "requesterId": "",
            "requesterName": "",
            "pendingIds": [],
            "declinedIds": [],
            "acceptedIds": [],
            "exitingPlayerIds": [],
            "allDeclined": False,
            "returnRoomCode": "",
        }
        return {
            "code": room["code"],
            "mode": b["mode"],
            "winner": b["winner"],
            "winnerName": str(b.get("winnerName", "")),
            "forfeitPlayerId": str(b.get("forfeitPlayerId", "")),
            "forfeitByName": str(b.get("forfeitByName", "")),
            "seq": b["seq"],
            "allAdminDemo": self._all_admin_demo(room),
            "activeTurnPlayerId": b.get("activeTurnPlayerId", ""),
            "turnNumber": int(b.get("turnNumber", 1)),
            "lastAction": dict(b["lastAction"]) if b.get("lastAction") else None,
            "aborted": bool(b.get("aborted", False)),
            "abortedBy": str(b.get("abortedBy", "")),
            "enemies": [dict(enemy) for enemy in b["enemies"]],
            "players": [dict(player) for player in b["players"].values()],
            "feed": b["feed"][:6],
            "domain": {
                "active": bool(dom.get("active", False)),
                "triggered": bool(dom.get("triggered", False)),
                "resolved": bool(dom.get("resolved", False)),
                "winnersCount": int(dom.get("winnersCount", 0)),
                "totalCount": int(dom.get("totalCount", 0)),
                "reportedCount": len(dom.get("results") or {}),
                "bossDamageApplied": int(dom.get("bossDamageApplied", 0)),
                "summary": str(dom.get("summary", "")),
                "timeoutSeconds": int(dom.get("timeoutSeconds", 38)),
                "participants": list(dom.get("participants") or []),
            },
            "retryRequest": {
                "active": bool(retry.get("active", False)),
                "requestId": int(retry.get("requestId", 0)),
                "requesterId": str(retry.get("requesterId", "")),
                "requesterName": str(retry.get("requesterName", "")),
                "pendingIds": list(retry.get("pendingIds") or []),
                "declinedIds": list(retry.get("declinedIds") or []),
                "acceptedIds": list(retry.get("acceptedIds") or []),
                "exitingPlayerIds": list(retry.get("exitingPlayerIds") or []),
                "allDeclined": bool(retry.get("allDeclined", False)),
                "returnRoomCode": str(retry.get("returnRoomCode", "")),
            },
        }

    def battle_init(self, code: str, req: BattleInitRequest) -> tuple[dict[str, Any], list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            raise HTTPException(status_code=404, detail="ROOM_NOT_FOUND")
        if room_is_stage_bound(room) and req.stageId and normalize_stage_id(req.stageId) != normalize_stage_id(room.get("stageId")):
            raise HTTPException(status_code=409, detail="ROOM_STAGE_MISMATCH")
        b = room.setdefault("battle", {"mode": room["mode"], "enemies": [], "players": {}, "feed": [], "winner": "", "seq": 0})
        players = b["players"]
        existing = players.get(req.playerId)
        if existing is None or not existing.get("initialized"):
            taken_hp = max(0, int(existing.get("maxHp", 0)) - int(existing.get("hp", 0))) if existing else 0
            taken_arm = max(0.0, float(existing.get("maxArmor", 0)) - float(existing.get("armor", 0))) if existing else 0.0
            new_hp = max(0, req.maxHp - taken_hp)
            new_arm = max(0.0, float(req.maxArmor) - taken_arm)
            players[req.playerId] = {
                "playerId": req.playerId,
                "commanderName": req.commanderName or req.playerId,
                "unitId": req.unitId or "Unicorn",
                "hp": new_hp,
                "maxHp": req.maxHp,
                "armor": new_arm,
                "maxArmor": float(req.maxArmor),
                "totalDamage": existing.get("totalDamage", 0) if existing else 0,
                "alive": new_hp > 0,
                "initialized": True,
            }
        if not b["enemies"] and req.enemies:
            is_pvp = is_pvp_mode(room["mode"])
            coop_scale = 1.0 if is_pvp else (1.0 + 0.35 * max(0, len(room["members"]) - 1))
            b["enemies"] = [
                {
                    "index": e.index,
                    "name": e.name,
                    "hp": max(1, int(round(e.maxHp * coop_scale))),
                    "maxHp": max(1, int(round(e.maxHp * coop_scale))),
                    "armor": float(e.maxArmor),
                    "maxArmor": float(e.maxArmor),
                }
                for e in req.enemies
            ]
        b["seq"] += 1
        return self._serialize_battle(room), [x["playerId"] for x in room["members"]]

    def battle_hit(self, code: str, req: BattleHitRequest) -> tuple[dict[str, Any], dict[str, Any], list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            raise HTTPException(status_code=404, detail="ROOM_NOT_FOUND")
        b = room.setdefault("battle", {"mode": room["mode"], "enemies": [], "players": {}, "feed": [], "winner": "", "seq": 0})
        is_pvp = is_pvp_mode(room["mode"])
        actor = b["players"].setdefault(
            req.playerId,
            {
                "playerId": req.playerId,
                "commanderName": req.commanderName or req.playerId,
                "unitId": req.unitId or "Extreme",
                "hp": 1000,
                "maxHp": 1000,
                "armor": 250.0,
                "maxArmor": 250.0,
                "totalDamage": 0,
                "alive": True,
            },
        )
        actor["totalDamage"] = int(actor.get("totalDamage", 0)) + req.damage

        hit_meta = {
            "actorId": req.playerId,
            "actorName": actor["commanderName"],
            "actorUnitId": actor.get("unitId", req.unitId),
            "targetIndex": req.targetIndex,
            "targetPlayerId": req.targetPlayerId,
            "damage": req.damage,
            "armorDamage": req.armorDamage,
            "armorBroken": req.armorBroken,
            "skillName": req.skillName or "BEAM ATTACK",
            "skillSlot": req.skillSlot,
        }

        if is_pvp and req.targetPlayerId and req.targetPlayerId in b["players"]:
            target = b["players"][req.targetPlayerId]
            target["hp"] = max(0, int(target["hp"]) - req.damage)
            target["armor"] = max(0.0, float(target["armor"]) - req.armorDamage)
            target["alive"] = target["hp"] > 0
            b["feed"].insert(0, f"{actor['commanderName']} -> {target['commanderName']}: -{req.damage} HP")
            alive_players = [p for p in b["players"].values() if p["alive"]]
            if len(b["players"]) >= 2 and len(alive_players) == 1:
                b["winner"] = f"PVP:{alive_players[0]['playerId']}"
                b["feed"].insert(0, f"WINNER: {alive_players[0]['commanderName']}!")
        else:
            for e in b["enemies"]:
                if e["index"] == req.targetIndex:
                    e["hp"] = max(0, int(e["hp"]) - req.damage)
                    e["armor"] = max(0.0, float(e["armor"]) - req.armorDamage)
                    b["feed"].insert(0, f"{actor['commanderName']} HIT {e['name']}: -{req.damage} HP")
                    break
            if b["enemies"] and all(e["hp"] <= 0 for e in b["enemies"]):
                b["winner"] = "SQUAD_VICTORY"
                b["feed"].insert(0, "SQUAD VICTORY — ALL TARGETS NEUTRALIZED!")
            elif self._is_domain_boss_stage(room):
                # Synchronized Co-op Domain Audition triggers automatically once Boss crosses <= 50% HP
                self._start_domain_locked(room, b, trigger_ratio=0.50, force=False)

        del b["feed"][10:]
        b["seq"] += 1
        return self._serialize_battle(room), hit_meta, [x["playerId"] for x in room["members"]]

    def battle_domain_start(self, code: str, req: BattleDomainStartRequest) -> tuple[dict[str, Any], bool, list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            raise HTTPException(status_code=404, detail="ROOM_NOT_FOUND")
        b = room.setdefault("battle", {"mode": room["mode"], "enemies": [], "players": {}, "activeTurnPlayerId": "", "turnNumber": 1, "feed": [], "winner": "", "seq": 0})
        started = self._start_domain_locked(room, b, trigger_ratio=req.triggerRatio, force=req.force)
        if started:
            b["seq"] += 1
        return self._serialize_battle(room), started, [x["playerId"] for x in room["members"]]

    def battle_domain_result(self, code: str, req: BattleDomainResultRequest) -> tuple[dict[str, Any], bool, list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            raise HTTPException(status_code=404, detail="ROOM_NOT_FOUND")
        b = room.setdefault("battle", {"mode": room["mode"], "enemies": [], "players": {}, "activeTurnPlayerId": "", "turnNumber": 1, "feed": [], "winner": "", "seq": 0})
        dom = b.get("domain")
        if not dom or not dom.get("triggered"):
            # Fallback auto-start if a client somehow reported before start arrived
            self._start_domain_locked(room, b, trigger_ratio=0.50, force=True)
            dom = b.get("domain")
        resolved_now = False
        if dom and dom.get("active") and not dom.get("resolved"):
            results = dom.setdefault("results", {})
            results[req.playerId] = bool(req.won)
            b["seq"] += 1
            resolved_now = self._resolve_domain_if_ready(room, b)
        return self._serialize_battle(room), resolved_now, [x["playerId"] for x in room["members"]]

    def battle_action(self, code: str, req: BattleActionRequest) -> tuple[dict[str, Any], dict[str, Any], list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            raise HTTPException(status_code=404, detail="Room not found")
        b = room.setdefault("battle", {"mode": room["mode"], "enemies": [], "players": {}, "activeTurnPlayerId": "", "turnNumber": 1, "feed": [], "winner": "", "seq": 0})
        actor = b["players"].get(req.playerId)
        actor_name = actor["commanderName"] if actor else (req.commanderName or req.playerId)
        actor_unit = actor.get("unitId", req.unitId) if actor else (req.unitId or "Unicorn")
        role = (req.actorRole or "PLAYER").strip().upper()
        b["seq"] += 1
        action_meta = {
            "actionSeq": b["seq"],
            "actorId": req.playerId,
            "actorName": actor_name,
            "actorUnitId": actor_unit,
            "actorRole": role,
            "skillSlot": req.skillSlot,
            "skillName": req.skillName or "ATTACK",
            "targetIndex": req.targetIndex,
            "targetPlayerId": req.targetPlayerId,
        }
        b["lastAction"] = action_meta
        if role == "BOSS":
            b["feed"].insert(0, f"BOSS {action_meta['skillName'].upper()} -> {actor_name}")
        else:
            b["feed"].insert(0, f"{actor_name} CAST {action_meta['skillName'].upper()}")
        del b["feed"][10:]
        return self._serialize_battle(room), action_meta, [x["playerId"] for x in room["members"]]

    def battle_self(self, code: str, req: BattleSelfSyncRequest) -> tuple[dict[str, Any], list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            raise HTTPException(status_code=404, detail="Room not found")
        b = room.setdefault("battle", {"mode": room["mode"], "enemies": [], "players": {}, "activeTurnPlayerId": "", "turnNumber": 1, "feed": [], "winner": "", "seq": 0})
        if req.playerId in b["players"]:
            p = b["players"][req.playerId]
            p["hp"] = req.hp
            p["maxHp"] = req.maxHp
            p["armor"] = float(req.armor)
            p["maxArmor"] = float(req.maxArmor)
            p["alive"] = req.hp > 0
            # Re-evaluate PvP winner cleanly (unless already ended by forfeit/abort)
            if is_pvp_mode(room["mode"]) and len(b["players"]) >= 2 and not b.get("aborted") and not b.get("forfeitPlayerId"):
                alive_players = [pl for pl in b["players"].values() if pl.get("alive", False) and not pl.get("left")]
                if len(alive_players) >= 2:
                    b["winner"] = ""
                elif len(alive_players) == 1:
                    b["winner"] = f"PVP:{alive_players[0]['playerId']}"
            elif not is_pvp_mode(room["mode"]) and req.hp <= 0:
                self._advance_turn_past(room, b, req.playerId)
                self._sync_domain_participants(room, b)
        if req.playerId in b["players"] and req.hp == 0:
            self._sync_domain_participants(room, b)
        b["seq"] += 1
        return self._serialize_battle(room), [x["playerId"] for x in room["members"]]

    def battle_end_turn(self, code: str, req: BattleEndTurnRequest) -> tuple[dict[str, Any], list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            raise HTTPException(status_code=404, detail="Room not found")
        b = room.setdefault("battle", {"mode": room["mode"], "enemies": [], "players": {}, "activeTurnPlayerId": "", "turnNumber": 1, "feed": [], "winner": "", "seq": 0})
        if req.playerId in b["players"] and req.hp >= 0:
            p = b["players"][req.playerId]
            p["hp"] = min(int(p["maxHp"]), req.hp) if req.maxHp < 0 else req.hp
            if req.maxHp > 0:
                p["maxHp"] = req.maxHp
            if req.armor >= 0:
                p["armor"] = float(req.armor)
            if req.maxArmor >= 0:
                p["maxArmor"] = float(req.maxArmor)
            p["alive"] = int(p["hp"]) > 0
        if not b.get("winner"):
            cur_turn = b.get("activeTurnPlayerId", "")
            if not cur_turn or cur_turn == req.playerId:
                ordered_ids = [m["playerId"] for m in room["members"] if m["playerId"] in b["players"]]
                alive_order = [
                    b["players"][pid] for pid in ordered_ids
                    if not b["players"][pid].get("left") and b["players"][pid].get("alive", True) and int(b["players"][pid].get("hp", 0)) > 0
                ]
                if len(alive_order) >= 2:
                    ids = [p["playerId"] for p in alive_order]
                    nxt = alive_order[(ids.index(req.playerId) + 1) % len(alive_order)] if req.playerId in ids else alive_order[0]
                    b["activeTurnPlayerId"] = nxt["playerId"]
                    b["turnNumber"] = int(b.get("turnNumber", 1)) + 1
                    b["feed"].insert(0, f"TURN {b['turnNumber']:02d}: {nxt['commanderName']}'S TURN")
                    del b["feed"][10:]
                elif len(alive_order) == 1:
                    nxt = alive_order[0]
                    b["activeTurnPlayerId"] = nxt["playerId"]
                    b["turnNumber"] = int(b.get("turnNumber", 1)) + 1
        if req.playerId in b["players"] and req.hp == 0:
            self._sync_domain_participants(room, b)
        b["seq"] += 1
        return self._serialize_battle(room), [x["playerId"] for x in room["members"]]

    @staticmethod
    def _has_alive_coop_members(room: dict[str, Any], b: dict[str, Any]) -> bool:
        players = b.get("players") or {}
        for m in room.get("members", []):
            p = players.get(m["playerId"])
            if p is not None and not p.get("left") and p.get("alive", True) and int(p.get("hp", 0)) > 0:
                return True
        return False

    def _finalize_coop_departure(self, room: dict[str, Any], b: dict[str, Any], player_id: str, actor_name: str, allow_abort: bool = True) -> None:
        actor = (b.get("players") or {}).get(player_id)
        resolved_name = (actor or {}).get("commanderName") or actor_name or player_id
        if actor is not None:
            actor["hp"] = 0
            actor["alive"] = False
            actor["left"] = True
        room["members"] = [m for m in room["members"] if m["playerId"] != player_id]
        if room["members"] and room.get("hostPlayerId") == player_id:
            room["hostPlayerId"] = room["members"][0]["playerId"]
            room["members"][0]["isHost"] = True
        self._advance_turn_past(room, b, player_id)
        self._sync_domain_participants(room, b)

        if room["members"] and self._has_alive_coop_members(room, b):
            b["aborted"] = False
            b["feed"].insert(0, f"{resolved_name} ĐÃ RỜI TRẬN — ĐỒNG ĐỘI TIẾP TỤC CHIẾN ĐẤU!")
        elif allow_abort:
            if not b.get("winner"):
                b["winner"] = "SQUAD_DEFEAT"
            if b.get("winner") != "SQUAD_VICTORY":
                room["status"] = "aborted"
                b["aborted"] = True
                b["abortedBy"] = str(resolved_name)
                b["feed"].insert(0, f"{resolved_name} ĐÃ RỜI TRẬN — KHÔNG CÒN ĐỒNG ĐỘI CHIẾN ĐẤU!")
            else:
                b["aborted"] = False
                b["feed"].insert(0, f"{resolved_name} ĐÃ VỀ SẢNH SAU CHIẾN THẮNG")

    def battle_abort(self, code: str, req: BattleAbortRequest) -> tuple[dict[str, Any], list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            raise HTTPException(status_code=404, detail="Room not found")
        b = room.setdefault("battle", {"mode": room["mode"], "enemies": [], "players": {}, "activeTurnPlayerId": "", "turnNumber": 1, "feed": [], "winner": "", "seq": 0})
        actor = b["players"].get(req.playerId)
        actor_name = actor["commanderName"] if actor else (req.commanderName or req.playerId)
        members_before = [x["playerId"] for x in room["members"]]

        if is_pvp_mode(room["mode"]):
            # PvP 1v1: leaver is ruled DEFEAT and remaining opponent is ruled VICTORY, then both return to Lobby
            self._apply_pvp_forfeit(room, b, req.playerId, actor_name)
            b["seq"] += 1
            return self._serialize_battle(room), members_before

        # Co-op Team / Campaign / Boss Raid: leaving player exits; remaining alive teammates KEEP FIGHTING,
        # or if only dead spectators remain, trigger clean end so dead spectators return to Lobby too!
        self._finalize_coop_departure(room, b, req.playerId, actor_name, allow_abort=True)

        # Cancel or trim any pending retry vote if requester/voter leaves manually
        retry = b.get("retryRequest")
        if retry and retry.get("active"):
            if retry.get("requesterId") == req.playerId:
                retry["active"] = False
                retry["pendingIds"] = []
            elif req.playerId in (retry.get("pendingIds") or []):
                retry["pendingIds"] = [pid for pid in retry["pendingIds"] if pid != req.playerId]
                if not retry["pendingIds"]:
                    retry["active"] = False
                    if not retry.get("acceptedIds"):
                        retry["allDeclined"] = True

        del b["feed"][10:]
        b["seq"] += 1
        return self._serialize_battle(room), members_before

    def _remove_player_for_retry(self, room: dict[str, Any], b: dict[str, Any], player_id: str) -> None:
        pl = b["players"].get(player_id)
        if pl is not None:
            pl["hp"] = 0
            pl["alive"] = False
            pl["left"] = True
        room["members"] = [m for m in room["members"] if m["playerId"] != player_id]
        if room["members"] and room.get("hostPlayerId") == player_id:
            room["hostPlayerId"] = room["members"][0]["playerId"]
            room["members"][0]["isHost"] = True
        self._advance_turn_past(room, b, player_id)

    @staticmethod
    def _build_restored_members(
        pids: list[str],
        snapshots: dict[str, dict[str, Any]],
        b: dict[str, Any],
        default_server: str,
        orig_host_id: str,
    ) -> list[dict[str, Any]]:
        ordered = []
        if orig_host_id and orig_host_id in pids:
            ordered.append(orig_host_id)
        for pid in pids:
            if pid and pid not in ordered:
                ordered.append(pid)
        restored: list[dict[str, Any]] = []
        for idx, pid in enumerate(ordered):
            snap = dict(snapshots.get(pid) or {})
            pl = (b.get("players") or {}).get(pid) or {}
            restored.append({
                "playerId": pid,
                "commanderName": str(snap.get("commanderName") or pl.get("commanderName") or pid),
                "unitId": str(snap.get("unitId") or pl.get("unitId") or "Extreme"),
                "level": int(snap.get("level", 1)),
                "power": int(snap.get("power", 2000)),
                "serverCode": normalize_server_code(snap.get("serverCode") or default_server),
                "ready": True,
                "isHost": idx == 0,
                "isAdmin": bool(snap.get("isAdmin", False)),
            })
        return restored

    def battle_retry_request(self, code: str, req: BattleRetryRequest) -> tuple[dict[str, Any], list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            raise HTTPException(status_code=404, detail="ROOM_NOT_FOUND")
        if is_pvp_mode(room["mode"]):
            raise HTTPException(status_code=409, detail="RETRY_VOTE_COOP_ONLY")
        b = room.setdefault("battle", {"mode": room["mode"], "enemies": [], "players": {}, "activeTurnPlayerId": "", "turnNumber": 1, "feed": [], "winner": "", "seq": 0})
        snapshots = b.setdefault("retrySnapshots", {})
        for m in room["members"]:
            snapshots[m["playerId"]] = dict(m)
        if "origHostPlayerId" not in b:
            b["origHostPlayerId"] = room.get("hostPlayerId", "")
        actor = b["players"].get(req.playerId)
        actor_name = (actor or {}).get("commanderName") or req.commanderName or req.playerId
        teammates = [
            m["playerId"]
            for m in room["members"]
            if m["playerId"] != req.playerId and not b["players"].get(m["playerId"], {}).get("left")
        ]
        prev_id = int((b.get("retryRequest") or {}).get("requestId", 0))
        members_before = [m["playerId"] for m in room["members"]]

        if not teammates:
            # No teammates left fighting -> reset this exact room cleanly to "open" with requester ready!
            restored = self._build_restored_members([req.playerId], snapshots, b, room.get("serverCode", "S1"), b.get("origHostPlayerId", ""))
            room["members"] = restored
            room["hostPlayerId"] = restored[0]["playerId"]
            room["status"] = "open"
            b["retryRequest"] = {
                "active": False,
                "requestId": prev_id + 1,
                "requesterId": req.playerId,
                "requesterName": actor_name,
                "pendingIds": [],
                "declinedIds": [],
                "acceptedIds": [],
                "exitingPlayerIds": [req.playerId],
                "allDeclined": False,
                "returnRoomCode": room["code"],
            }
            b["feed"].insert(0, f"{actor_name} QUAY LẠI TỔ ĐỘI [{room['code']}] ĐỂ CHƠI LẠI")
        else:
            b["retryRequest"] = {
                "active": True,
                "requestId": prev_id + 1,
                "requesterId": req.playerId,
                "requesterName": actor_name,
                "pendingIds": teammates,
                "declinedIds": [],
                "acceptedIds": [],
                "exitingPlayerIds": [],
                "allDeclined": False,
                "returnRoomCode": "",
            }
            b["feed"].insert(0, f"{actor_name} MUỐN CHƠI LẠI — ĐANG HỎI Ý KIẾN ĐỒNG ĐỘI!")

        del b["feed"][10:]
        b["seq"] = int(b.get("seq", 0)) + 1
        return self._serialize_battle(room), members_before

    def battle_retry_respond(self, code: str, req: BattleRetryRespondRequest) -> tuple[dict[str, Any], list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            raise HTTPException(status_code=404, detail="ROOM_NOT_FOUND")
        b = room.setdefault("battle", {"mode": room["mode"], "enemies": [], "players": {}, "activeTurnPlayerId": "", "turnNumber": 1, "feed": [], "winner": "", "seq": 0})
        retry = b.get("retryRequest")
        if not retry or not retry.get("requesterId"):
            raise HTTPException(status_code=409, detail="RETRY_REQUEST_NOT_ACTIVE")
        snapshots = b.setdefault("retrySnapshots", {})
        for m in room["members"]:
            snapshots.setdefault(m["playerId"], dict(m))
        orig_host = str(b.get("origHostPlayerId") or room.get("hostPlayerId") or "")

        members_before = [m["playerId"] for m in room["members"]]
        actor = b["players"].get(req.playerId)
        actor_name = (actor or {}).get("commanderName") or req.playerId
        requester_id = str(retry.get("requesterId", ""))
        requester_name = str(retry.get("requesterName", requester_id))

        pending = [pid for pid in (retry.get("pendingIds") or []) if pid != req.playerId]
        retry["pendingIds"] = pending
        declined = list(retry.get("declinedIds") or [])
        accepted = list(retry.get("acceptedIds") or [])
        exiting = list(retry.get("exitingPlayerIds") or [])

        if req.accept:
            if req.playerId not in accepted:
                accepted.append(req.playerId)
            for pid in (requester_id, req.playerId):
                if pid and pid not in exiting:
                    exiting.append(pid)
                    self._remove_player_for_retry(room, b, pid)
            retry["acceptedIds"] = accepted
            retry["exitingPlayerIds"] = exiting
            retry["allDeclined"] = False
            retry["active"] = len(pending) > 0
            self._sync_domain_participants(room, b)

            existing_follow_code = str(retry.get("returnRoomCode") or "")
            if not room["members"] and not existing_follow_code:
                # Everyone agreed (2/2, 3/3, 4/4): restore this exact team room back to "open"!
                restored = self._build_restored_members(exiting, snapshots, b, room.get("serverCode", "S1"), orig_host)
                room["members"] = restored
                room["hostPlayerId"] = restored[0]["playerId"]
                room["status"] = "open"
                retry["returnRoomCode"] = room["code"]
            else:
                # Some teammates remain fighting/voting: return agreeing players into a shared follow-up squad room!
                follow_room = self.rooms.get(existing_follow_code) if existing_follow_code else None
                restored = self._build_restored_members(exiting, snapshots, b, room.get("serverCode", "S1"), orig_host)
                if follow_room is None:
                    follow_code = self._gen_code()
                    follow_room = {
                        "code": follow_code,
                        "mode": room["mode"],
                        "stageId": room["stageId"],
                        "serverCode": normalize_server_code(room.get("serverCode")),
                        "maxPlayers": room_capacity(room),
                        "hostPlayerId": restored[0]["playerId"],
                        "status": "open",
                        "createdAt": datetime.now(timezone.utc).isoformat(),
                        "members": restored,
                    }
                    self.rooms[follow_code] = follow_room
                    retry["returnRoomCode"] = follow_code
                else:
                    existing_ids = {m["playerId"] for m in follow_room["members"]}
                    for rm in restored:
                        if rm["playerId"] not in existing_ids:
                            rm["isHost"] = False
                            follow_room["members"].append(rm)
                            existing_ids.add(rm["playerId"])
                if not room["members"]:
                    room["status"] = "aborted"

            b["feed"].insert(0, f"{actor_name} ĐỒNG Ý CHƠI LẠI — VỀ TỔ ĐỘI [{retry['returnRoomCode']}] CÙNG {requester_name}!")
        else:
            if req.playerId not in declined:
                declined.append(req.playerId)
            retry["declinedIds"] = declined
            retry["active"] = len(pending) > 0
            if not pending and len(accepted) == 0:
                retry["allDeclined"] = True
                b["feed"].insert(0, f"ĐỒNG ĐỘI TỪ CHỐI CHƠI LẠI VỚI {requester_name}")
            else:
                b["feed"].insert(0, f"{actor_name} Ở LẠI TIẾP TỤC CHIẾN ĐẤU")

        del b["feed"][10:]
        b["seq"] = int(b.get("seq", 0)) + 1
        return self._serialize_battle(room), members_before

    def battle_state(self, code: str) -> dict[str, Any]:
        room = self.rooms.get(code.upper())
        if not room:
            raise HTTPException(status_code=404, detail="ROOM_NOT_FOUND")
        return self._serialize_battle(room)


room_store = OnlineRoomStore()


def _now_tag() -> str:
    return datetime.now(timezone.utc).strftime("%m-%d %H:%M")


def _add_item(save_data: dict[str, Any], item_id: str, count: int) -> None:
    if count <= 0:
        return
    items = save_data.setdefault("items", [])
    for stack in items:
        if stack.get("id") == item_id:
            stack["count"] = int(stack.get("count", 0)) + count
            return
    items.append({"id": item_id, "count": count})


@app.get("/", include_in_schema=False)
def dashboard_page():
    return FileResponse(STATIC_DIR / "index.html")


@app.get("/health")
def health():
    try:
        with get_conn() as conn:
            with conn.cursor() as cur:
                cur.execute("SELECT 1 AS ok;")
                cur.fetchone()
        return {
            "status": "ok",
            "service": "gundam-cloud-api",
            "revision": "coop-sync-20261210-r2",
            "commit": os.getenv("RENDER_GIT_COMMIT", ""),
            "database": "connected",
            "environment": os.getenv("APP_ENV", "docker"),
            "onlinePlayers": len(hub.player_sockets),
            "timestamp": datetime.now(timezone.utc).isoformat(),
        }
    except Exception as exc:
        raise HTTPException(status_code=503, detail="DB_UNAVAILABLE")


@app.get("/api/config")
def get_live_config():
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute("SELECT value, updated_at FROM live_config WHERE key = 'global';")
            row = cur.fetchone()
    if not row:
        raise HTTPException(status_code=404, detail="Config not found")
    return {"config": row["value"], "updatedAt": row["updated_at"].isoformat()}


@app.put("/api/config")
async def update_live_config(body: LiveConfigRequest, x_admin_key: str | None = Header(default=None)):
    require_admin(x_admin_key)
    cfg = body.model_dump()
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute(
                """
                INSERT INTO live_config (key, value, updated_at)
                VALUES ('global', %s::jsonb, NOW())
                ON CONFLICT (key) DO UPDATE
                SET value = EXCLUDED.value, updated_at = NOW()
                RETURNING updated_at;
                """,
                (json.dumps(cfg),),
            )
            row = cur.fetchone()
            cur.execute(
                """
                INSERT INTO transactions (player_id, tx_type, summary, payload)
                VALUES ('SYSTEM', 'config', %s, %s::jsonb);
                """,
                (f"Live config updated: {cfg['eventTitle']} (x{cfg['creditRewardMultiplier']})", json.dumps(cfg)),
            )

    event = {"event": "config_updated", "config": cfg, "updatedAt": row["updated_at"].isoformat()}
    await hub.broadcast_all_players(event)
    await hub.broadcast_dashboard(event)
    return event


@app.get("/api/players")
def list_players(x_admin_key: str | None = Header(default=None)):
    require_admin(x_admin_key)
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute(
                """
                SELECT player_id, commander_name, version, updated_at,
                       (save_data->>'credits')::int AS credits,
                       (save_data->>'crystals')::int AS crystals,
                       (save_data->>'fCores')::int AS f_cores,
                       (save_data->>'victories')::int AS victories,
                       (save_data->>'upgrades')::int AS upgrades,
                       save_data
                FROM players
                ORDER BY updated_at DESC
                LIMIT 50;
                """
            )
            rows = cur.fetchall()
    return {
        "players": [
            {
                "playerId": r["player_id"],
                "commanderName": r["commander_name"],
                "version": r["version"],
                "credits": r["credits"] or 0,
                "crystals": r["crystals"] or 0,
                "fCores": r["f_cores"] or 0,
                "victories": r["victories"] or 0,
                "upgrades": r["upgrades"] or 0,
                "online": r["player_id"] in hub.player_sockets,
                "updatedAt": r["updated_at"].isoformat(),
                "saveData": r["save_data"],
            }
            for r in rows
        ]
    }


@app.get("/api/transactions")
def list_transactions(limit: int = 30, x_admin_key: str | None = Header(default=None)):
    require_admin(x_admin_key)
    limit = max(1, min(limit, 100))
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute(
                """
                SELECT id, player_id, tx_type, claim_id, summary, created_at
                FROM transactions
                ORDER BY created_at DESC, id DESC
                LIMIT %s;
                """,
                (limit,),
            )
            rows = cur.fetchall()
    return {
        "transactions": [
            {
                "id": r["id"],
                "playerId": r["player_id"],
                "type": r["tx_type"],
                "claimId": r["claim_id"],
                "summary": r["summary"],
                "createdAt": r["created_at"].isoformat(),
            }
            for r in rows
        ]
    }


@app.get("/api/player/{player_id}")
def get_player(player_id: str, authorization: str | None = Header(default=None)):
    require_owner(player_id, authorization)
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute(
                "SELECT player_id, commander_name, save_data, version, updated_at FROM players WHERE player_id = %s;",
                (player_id,),
            )
            row = cur.fetchone()
    if not row:
        return {
            "exists": False,
            "playerId": player_id,
            "version": 0,
            "saveData": None,
        }
    return {
        "exists": True,
        "playerId": row["player_id"],
        "commanderName": row["commander_name"],
        "version": row["version"],
        "updatedAt": row["updated_at"].isoformat(),
        "saveData": row["save_data"],
    }


@app.put("/api/player/{player_id}")
async def save_player(player_id: str, body: SavePlayerRequest, authorization: str | None = Header(default=None)):
    require_owner(player_id, authorization)
    save_data = dict(body.saveData)
    commander = str(save_data.get("commanderName") or "AntAkA").strip()[:20] or "AntAkA"
    save_data["commanderName"] = commander

    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute("SELECT pg_advisory_xact_lock(hashtext(%s));", (player_id,))
            cur.execute("SELECT version FROM players WHERE player_id = %s;", (player_id,))
            current = cur.fetchone()
            if (current["version"] if current else 0) != body.expectedVersion:
                raise HTTPException(409, detail="SAVE_VERSION_CONFLICT")
            cur.execute(
                """
                INSERT INTO players (player_id, commander_name, save_data, version, updated_at)
                VALUES (%s, %s, %s::jsonb, 1, NOW())
                ON CONFLICT (player_id) DO UPDATE
                SET commander_name = EXCLUDED.commander_name,
                    save_data = EXCLUDED.save_data,
                    version = players.version + 1,
                    updated_at = NOW()
                WHERE players.version = %s
                RETURNING version, updated_at;
                """,
                (player_id, commander, json.dumps(save_data), body.expectedVersion),
            )
            row = cur.fetchone()
            if not row:
                raise HTTPException(409, detail="SAVE_VERSION_CONFLICT")
            cur.execute(
                """
                INSERT INTO transactions (player_id, tx_type, summary, payload)
                VALUES (%s, 'sync', %s, %s::jsonb);
                """,
                (
                    player_id,
                    body.summary,
                    json.dumps(
                        {
                            "credits": save_data.get("credits", 0),
                            "crystals": save_data.get("crystals", 0),
                            "fCores": save_data.get("fCores", 0),
                            "version": row["version"],
                        }
                    ),
                ),
            )

    payload = {
        "event": "player_updated",
        "playerId": player_id,
        "commanderName": commander,
        "version": row["version"],
        "updatedAt": row["updated_at"].isoformat(),
        "saveData": save_data,
    }
    await hub.broadcast_dashboard(payload)
    return payload


@app.post("/api/player/{player_id}/victory")
async def record_victory(player_id: str, body: VictoryRequest, authorization: str | None = Header(default=None)):
    require_owner(player_id, authorization)
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute("SELECT id FROM transactions WHERE claim_id = %s;", (body.claimId,))
            if cur.fetchone():
                cur.execute("SELECT save_data, version, updated_at FROM players WHERE player_id = %s;", (player_id,))
                existing = cur.fetchone()
                return {
                    "awarded": False,
                    "duplicate": True,
                    "playerId": player_id,
                    "version": existing["version"] if existing else 0,
                    "saveData": existing["save_data"] if existing else None,
                }

            cur.execute("SELECT value FROM live_config WHERE key = 'global';")
            cfg_row = cur.fetchone()
            mult = float((cfg_row["value"] if cfg_row else {}).get("creditRewardMultiplier", 1.0))
            final_credits = round(body.credits * mult)

            cur.execute("SELECT save_data FROM players WHERE player_id = %s FOR UPDATE;", (player_id,))
            p_row = cur.fetchone()
            save_data = dict(p_row["save_data"]) if p_row else default_save_data()

            claims = save_data.setdefault("rewardClaims", [])
            if body.claimId not in claims:
                claims.append(body.claimId)
                if len(claims) > 100:
                    claims.pop(0)
            save_data["credits"] = int(save_data.get("credits", 0)) + final_credits
            save_data["fCores"] = int(save_data.get("fCores", 0)) + body.fCores
            save_data["victories"] = int(save_data.get("victories", 0)) + 1
            history = save_data.setdefault("history", [])
            history.insert(0, f"{_now_tag()}  Cloud Victory ({body.stageId}): +{final_credits} Credits, +{body.fCores} F-Core")
            del history[50:]

            commander = str(save_data.get("commanderName") or "AntAkA")
            cur.execute(
                """
                INSERT INTO players (player_id, commander_name, save_data, version, updated_at)
                VALUES (%s, %s, %s::jsonb, 1, NOW())
                ON CONFLICT (player_id) DO UPDATE
                SET save_data = EXCLUDED.save_data,
                    version = players.version + 1,
                    updated_at = NOW()
                RETURNING version, updated_at;
                """,
                (player_id, commander, json.dumps(save_data)),
            )
            row = cur.fetchone()
            summary = f"Victory {body.stageId}: +{final_credits} Credits, +{body.fCores} F-Core"
            cur.execute(
                """
                INSERT INTO transactions (player_id, tx_type, claim_id, summary, payload)
                VALUES (%s, 'victory', %s, %s, %s::jsonb);
                """,
                (player_id, body.claimId, summary, json.dumps(body.model_dump())),
            )

    event = {
        "event": "player_updated",
        "source": "victory",
        "awarded": True,
        "duplicate": False,
        "playerId": player_id,
        "version": row["version"],
        "updatedAt": row["updated_at"].isoformat(),
        "saveData": save_data,
    }
    await hub.push_to_player(player_id, event)
    await hub.broadcast_dashboard(event)
    return event


@app.post("/api/player/{player_id}/gift")
async def send_cloud_gift(player_id: str, body: GiftRequest, x_admin_key: str | None = Header(default=None)):
    require_admin(x_admin_key)
    """Push real-time currency/material drop from Cloud to a connected Unity client."""
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute("SELECT save_data FROM players WHERE player_id = %s FOR UPDATE;", (player_id,))
            p_row = cur.fetchone()
            save_data = dict(p_row["save_data"]) if p_row else default_save_data()

            save_data["credits"] = int(save_data.get("credits", 0)) + body.credits
            save_data["crystals"] = int(save_data.get("crystals", 0)) + body.crystals
            save_data["fCores"] = int(save_data.get("fCores", 0)) + body.fCores
            _add_item(save_data, "xp_chip", body.xpChips)

            parts = []
            if body.credits:
                parts.append(f"+{body.credits} CR")
            if body.crystals:
                parts.append(f"+{body.crystals} Crystals")
            if body.fCores:
                parts.append(f"+{body.fCores} F-Core")
            if body.xpChips:
                parts.append(f"+{body.xpChips} Data Chip")
            detail = ", ".join(parts) or "Empty drop"

            history = save_data.setdefault("history", [])
            history.insert(0, f"{_now_tag()}  {body.note}: {detail}")
            del history[50:]

            commander = str(save_data.get("commanderName") or "AntAkA")
            cur.execute(
                """
                INSERT INTO players (player_id, commander_name, save_data, version, updated_at)
                VALUES (%s, %s, %s::jsonb, 1, NOW())
                ON CONFLICT (player_id) DO UPDATE
                SET save_data = EXCLUDED.save_data,
                    version = players.version + 1,
                    updated_at = NOW()
                RETURNING version, updated_at;
                """,
                (player_id, commander, json.dumps(save_data)),
            )
            row = cur.fetchone()
            cur.execute(
                """
                INSERT INTO transactions (player_id, tx_type, summary, payload)
                VALUES (%s, 'gift', %s, %s::jsonb);
                """,
                (player_id, f"{body.note}: {detail}", json.dumps(body.model_dump())),
            )

    event = {
        "event": "cloud_gift",
        "note": body.note,
        "detail": detail,
        "playerId": player_id,
        "version": row["version"],
        "updatedAt": row["updated_at"].isoformat(),
        "saveData": save_data,
    }
    await hub.push_to_player(player_id, event)
    await hub.broadcast_dashboard(event)
    return event


@app.post("/api/admin/provision-account")
async def provision_admin_account_via_key(
    body: ProvisionAdminAccountRequest,
    x_admin_key: str | None = Header(default=None),
):
    """Sanctioned server-operator endpoint (requires GUNDAM_ADMIN_KEY) to create or promote
    an Admin demo account and optionally unlock all 3 Gundams & all Story/Challenge maps (CH-1..CH-6)."""
    require_admin(x_admin_key)
    import secrets
    from app.auth import USERNAME_RE, hash_password, new_session_id, _default_account_save
    from app.administration import apply_command

    username = body.username.strip()
    if not USERNAME_RE.match(username):
        raise HTTPException(status_code=400, detail="AUTH_INVALID_USERNAME")
    username_lower = username.lower()
    commander = (body.commanderName or "").strip() or username
    if len(commander) > 24:
        commander = commander[:24]

    sid = new_session_id()
    created = False
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute(
                "SELECT player_id, username_display, commander_name FROM accounts WHERE username_lower = %s FOR UPDATE;",
                (username_lower,),
            )
            acc = cur.fetchone()
            if acc is None:
                if len(body.password) < 4:
                    raise HTTPException(status_code=400, detail="AUTH_INVALID_REQUEST")
                pw_hash, salt = hash_password(body.password)
                pid = "acc_" + secrets.token_hex(4)
                cur.execute(
                    """
                    INSERT INTO accounts (player_id, username_lower, username_display, password_hash, password_salt, commander_name, tutorial_status, tutorial_flags, role, session_id)
                    VALUES (%s, %s, %s, %s, %s, %s, 'skipped', '[]'::jsonb, 'admin', %s);
                    """,
                    (pid, username_lower, username, pw_hash, salt, commander, sid),
                )
                save_data = _default_account_save(commander)
                save_data["tutorialStatus"] = 3
                created = True
            else:
                pid = acc["player_id"]
                commander = (body.commanderName or "").strip() or acc.get("commander_name") or acc.get("username_display") or username
                if body.password:
                    if len(body.password) < 4:
                        raise HTTPException(status_code=400, detail="AUTH_INVALID_REQUEST")
                    pw_hash, salt = hash_password(body.password)
                    cur.execute(
                        "UPDATE accounts SET role = 'admin', password_hash = %s, password_salt = %s, commander_name = %s, tutorial_status = 'skipped', session_id = %s WHERE player_id = %s;",
                        (pw_hash, salt, commander, sid, pid),
                    )
                else:
                    cur.execute(
                        "UPDATE accounts SET role = 'admin', commander_name = %s, tutorial_status = 'skipped', session_id = %s WHERE player_id = %s;",
                        (commander, sid, pid),
                    )
                cur.execute("SELECT save_data FROM players WHERE player_id = %s FOR UPDATE;", (pid,))
                prow = cur.fetchone()
                save_data = dict(prow["save_data"]) if (prow and prow.get("save_data")) else _default_account_save(commander)

            if body.unlockAll:
                save_data = apply_command(save_data, "unlock", "", 0)
                save_data = apply_command(save_data, "stages", "", 0)
                for uid in ("Extreme", "Unicorn", "StrikeRouge"):
                    save_data = apply_command(save_data, "level", uid, 21)
                save_data["commanderLevel"] = max(int(save_data.get("commanderLevel", 1)), 21)
                save_data["credits"] = max(int(save_data.get("credits", 0)), 100000)
                save_data["crystals"] = max(int(save_data.get("crystals", 0)), 10000)
                save_data["fCores"] = max(int(save_data.get("fCores", 0)), 500)
                save_data["tutorialStatus"] = 3

            cur.execute(
                """
                INSERT INTO players (player_id, commander_name, save_data, version, updated_at)
                VALUES (%s, %s, %s::jsonb, 1, NOW())
                ON CONFLICT (player_id) DO UPDATE
                SET commander_name = EXCLUDED.commander_name,
                    save_data = EXCLUDED.save_data,
                    version = players.version + 1,
                    updated_at = NOW()
                RETURNING version, updated_at;
                """,
                (pid, commander, json.dumps(save_data)),
            )
            prow_after = cur.fetchone()
            cur.execute(
                """
                INSERT INTO transactions (player_id, tx_type, summary, payload)
                VALUES (%s, 'admin', %s, %s::jsonb);
                """,
                (
                    pid,
                    f"Provisioned admin account ({username})" + (" + unlocked CH-1..CH-6" if body.unlockAll else ""),
                    json.dumps({"username": username, "created": created, "unlockAll": body.unlockAll}),
                ),
            )

    event = {
        "event": "profile_synced",
        "playerId": pid,
        "username": username,
        "commanderName": commander,
        "role": "admin",
        "created": created,
        "unlockAll": body.unlockAll,
        "version": prow_after["version"],
    }
    await hub.broadcast_dashboard(event)
    return event


@app.delete("/api/admin/players/{player_id}")
async def delete_single_player_admin(
    player_id: str,
    x_admin_key: str | None = Header(default=None),
):
    """Delete one player profile and linked account/history (requires GUNDAM_ADMIN_KEY)."""
    require_admin(x_admin_key)
    pid = (player_id or "").strip()
    if not pid:
        raise HTTPException(status_code=400, detail="INVALID_PLAYER_ID")
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute("DELETE FROM transactions WHERE player_id = %s;", (pid,))
            cur.execute("DELETE FROM feedback_reports WHERE player_id = %s;", (pid,))
            cur.execute("DELETE FROM players WHERE player_id = %s;", (pid,))
            deleted_players = cur.rowcount
            cur.execute("DELETE FROM accounts WHERE player_id = %s;", (pid,))
            deleted_accounts = cur.rowcount
    event = {
        "event": "player_deleted",
        "ok": True,
        "playerId": pid,
        "deletedPlayers": deleted_players,
        "deletedAccounts": deleted_accounts,
    }
    await hub.broadcast_dashboard(event)
    return event


@app.delete("/api/admin/players")
async def wipe_players_admin(
    keep_admins: bool = Query(default=True),
    x_admin_key: str | None = Header(default=None),
):
    """Wipe cloud player profiles & accounts (requires GUNDAM_ADMIN_KEY).
    By default keep_admins=true preserves accounts with role='admin'."""
    require_admin(x_admin_key)
    with get_conn() as conn:
        with conn.cursor() as cur:
            if keep_admins:
                cur.execute(
                    "DELETE FROM transactions WHERE player_id NOT IN (SELECT player_id FROM accounts WHERE role = 'admin');"
                )
                cur.execute(
                    "DELETE FROM feedback_reports WHERE player_id NOT IN (SELECT player_id FROM accounts WHERE role = 'admin');"
                )
                cur.execute(
                    "DELETE FROM players WHERE player_id NOT IN (SELECT player_id FROM accounts WHERE role = 'admin');"
                )
                deleted_players = cur.rowcount
                cur.execute("DELETE FROM accounts WHERE role <> 'admin';")
                deleted_accounts = cur.rowcount
            else:
                cur.execute("DELETE FROM transactions;")
                cur.execute("DELETE FROM feedback_reports;")
                cur.execute("DELETE FROM players;")
                deleted_players = cur.rowcount
                cur.execute("DELETE FROM accounts;")
                deleted_accounts = cur.rowcount
    event = {
        "event": "players_wiped",
        "ok": True,
        "keepAdmins": keep_admins,
        "deletedPlayers": deleted_players,
        "deletedAccounts": deleted_accounts,
    }
    await hub.broadcast_dashboard(event)
    return event


@app.get("/api/rooms")
def list_online_rooms(mode: str = "", serverCode: str = ""):
    rooms = room_store.list_rooms()
    clean_mode = (mode or "").strip().upper()
    if clean_mode:
        rooms = [r for r in rooms if (r.get("mode") or "").strip().upper() == clean_mode]
    clean_server = (serverCode or "").strip().upper()
    if clean_server:
        srv = normalize_server_code(clean_server)
        rooms = [
            r for r in rooms
            if r.get("crossServer") or normalize_server_code(r.get("serverCode")) == srv
        ]
    return {"rooms": rooms, "maxPlayers": MAX_ROOM_PLAYERS}


@app.get("/api/rooms/{code}")
def get_online_room(code: str):
    room = room_store.get_room(code)
    if not room:
        raise HTTPException(status_code=404, detail="ROOM_NOT_FOUND")
    return {"room": room}


@app.post("/api/rooms")
async def create_online_room(body: CreateRoomRequest, authorization: str | None = Header(default=None)):
    require_owner(body.playerId, authorization)
    if not is_pvp_mode(body.mode):
        require_challenge_unlocked(body.playerId, body.stageId)
    room = room_store.create(body, is_admin=_player_is_admin(body.playerId))
    event = {"event": "room_updated", "room": room}
    await hub.push_to_room([m["playerId"] for m in room["members"]], event)
    await hub.broadcast_dashboard(event)
    return {"room": room}


@app.post("/api/rooms/{code}/join")
async def join_online_room(code: str, body: RoomMemberPayload, authorization: str | None = Header(default=None)):
    require_owner(body.playerId, authorization)
    target = room_store.rooms.get(code.upper())
    if target and room_is_stage_bound(target) and not any(m["playerId"] == body.playerId for m in target["members"]):
        require_challenge_unlocked(body.playerId, target.get("stageId"))
    room, members = room_store.join(code, body, is_admin=_player_is_admin(body.playerId))
    event = {"event": "room_updated", "room": room}
    await hub.push_to_room(members, event)
    await hub.broadcast_dashboard(event)
    return {"room": room}


@app.post("/api/rooms/{code}/ready")
async def ready_online_room(code: str, body: ReadyRoomRequest, authorization: str | None = Header(default=None)):
    require_owner(body.playerId, authorization)
    room, members = room_store.set_ready(code, body.playerId, body.ready)
    event = {"event": "room_updated", "room": room}
    await hub.push_to_room(members, event)
    await hub.broadcast_dashboard(event)
    return {"room": room}


@app.post("/api/rooms/{code}/leave")
async def leave_online_room(code: str, body: LeaveRoomRequest, authorization: str | None = Header(default=None)):
    require_owner(body.playerId, authorization)
    raw_before = room_store.rooms.get(code.upper())
    had_deployed_battle = bool(raw_before and raw_before.get("status") == "deployed" and raw_before.get("battle"))
    room, affected = room_store.leave(code, body.playerId)
    if had_deployed_battle and raw_before and raw_before.get("battle"):
        await hub.push_to_room(affected, {"event": "battle_sync", "battle": room_store._serialize_battle(raw_before)})
    event = {"event": "room_updated", "room": room, "closedCode": code.upper() if room is None else None}
    await hub.push_to_room(affected, event)
    await hub.broadcast_dashboard(event)
    return {"room": room, "left": True}


@app.post("/api/rooms/{code}/launch")
async def launch_online_room(code: str, body: LaunchRoomRequest, authorization: str | None = Header(default=None)):
    require_owner(body.playerId, authorization)
    pending = room_store.get_room(code)
    if pending and room_is_stage_bound(pending):
        for member in pending["members"]:
            require_challenge_unlocked(member["playerId"], pending.get("stageId"))
    room, members = room_store.launch(code, body.playerId)
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute(
                """
                INSERT INTO transactions (player_id, tx_type, summary, payload)
                VALUES (%s, 'online_deploy', %s, %s::jsonb);
                """,
                (
                    body.playerId,
                    f"Online {room['mode']} deployed ({room['code']}, {room['playerCount']}/{room['maxPlayers']} players)",
                    json.dumps(room),
                ),
            )
    event = {"event": "room_launched", "room": room}
    await hub.push_to_room(members, event)
    await hub.broadcast_dashboard(event)
    return {"room": room}


@app.get("/api/rooms/{code}/battle")
def get_battle_state(code: str):
    return {"battle": room_store.battle_state(code)}


@app.post("/api/rooms/{code}/battle/init")
async def init_room_battle(code: str, body: BattleInitRequest, authorization: str | None = Header(default=None)):
    require_owner(body.playerId, authorization)
    if not any(member["playerId"] == body.playerId for member in room_store.get_room(code)["members"]) if room_store.get_room(code) else True:
        raise HTTPException(403, detail="ROOM_NOT_MEMBER")
    target = room_store.get_room(code)
    if target and room_is_stage_bound(target):
        require_challenge_unlocked(body.playerId, target.get("stageId"))
    battle, members = room_store.battle_init(code, body)
    event = {"event": "battle_sync", "battle": battle}
    await hub.push_to_room(members, event)
    return {"battle": battle}


@app.post("/api/rooms/{code}/battle/action")
async def report_room_battle_action(code: str, body: BattleActionRequest):
    battle, action_meta, members = room_store.battle_action(code, body)
    event = {"event": "battle_sync", "battle": battle, "action": action_meta}
    await hub.push_to_room(members, event)
    await hub.broadcast_dashboard({"event": "room_updated"})
    return {"battle": battle, "action": action_meta}


@app.post("/api/rooms/{code}/battle/hit")
async def report_room_battle_hit(code: str, body: BattleHitRequest, authorization: str | None = Header(default=None)):
    require_owner(body.playerId, authorization)
    if not any(member["playerId"] == body.playerId for member in room_store.get_room(code)["members"]) if room_store.get_room(code) else True:
        raise HTTPException(403, detail="ROOM_NOT_MEMBER")
    battle, hit_meta, members = room_store.battle_hit(code, body)
    event = {"event": "battle_sync", "battle": battle, "hit": hit_meta}
    await hub.push_to_room(members, event)
    await hub.broadcast_dashboard({"event": "room_updated"})
    return {"battle": battle, "hit": hit_meta}


@app.post("/api/rooms/{code}/battle/self")
async def sync_room_battle_self(code: str, body: BattleSelfSyncRequest, authorization: str | None = Header(default=None)):
    require_owner(body.playerId, authorization)
    if not any(member["playerId"] == body.playerId for member in room_store.get_room(code)["members"]) if room_store.get_room(code) else True:
        raise HTTPException(403, detail="ROOM_NOT_MEMBER")
    battle, members = room_store.battle_self(code, body)
    event = {"event": "battle_sync", "battle": battle}
    await hub.push_to_room(members, event)
    return {"battle": battle}


@app.post("/api/rooms/{code}/battle/end-turn")
async def end_room_battle_turn(code: str, body: BattleEndTurnRequest):
    battle, members = room_store.battle_end_turn(code, body)
    event = {"event": "battle_sync", "battle": battle}
    await hub.push_to_room(members, event)
    await hub.broadcast_dashboard({"event": "room_updated"})
    return {"battle": battle}


@app.post("/api/rooms/{code}/battle/abort")
async def abort_room_battle(code: str, body: BattleAbortRequest):
    battle, members = room_store.battle_abort(code, body)
    event = {"event": "battle_sync", "battle": battle}
    await hub.push_to_room(members, event)
    dash = {"event": "room_updated"}
    if battle.get("aborted"):
        dash["closedCode"] = code.upper()
    await hub.broadcast_dashboard(dash)
    return {"battle": battle}


@app.post("/api/rooms/{code}/battle/domain/start")
async def start_room_battle_domain(code: str, body: BattleDomainStartRequest, authorization: str | None = Header(default=None)):
    require_owner(body.playerId, authorization)
    room = room_store.get_room(code)
    if room and not any(member["playerId"] == body.playerId for member in room["members"]):
        raise HTTPException(403, detail="ROOM_NOT_MEMBER")
    battle, started, members = room_store.battle_domain_start(code, body)
    event = {"event": "battle_sync", "battle": battle}
    await hub.push_to_room(members, event)
    await hub.broadcast_dashboard({"event": "room_updated"})
    return {"battle": battle, "started": started}


@app.post("/api/rooms/{code}/battle/domain/result")
async def submit_room_battle_domain_result(code: str, body: BattleDomainResultRequest, authorization: str | None = Header(default=None)):
    require_owner(body.playerId, authorization)
    room = room_store.get_room(code)
    if room and not any(member["playerId"] == body.playerId for member in room["members"]):
        raise HTTPException(403, detail="ROOM_NOT_MEMBER")
    battle, resolved, members = room_store.battle_domain_result(code, body)
    event = {"event": "battle_sync", "battle": battle}
    await hub.push_to_room(members, event)
    await hub.broadcast_dashboard({"event": "room_updated"})
    return {"battle": battle, "resolved": resolved}


@app.post("/api/rooms/{code}/battle/retry/request")
async def request_room_battle_retry(code: str, body: BattleRetryRequest, authorization: str | None = Header(default=None)):
    require_owner(body.playerId, authorization)
    room = room_store.get_room(code)
    if room and not any(member["playerId"] == body.playerId for member in room["members"]):
        raise HTTPException(403, detail="ROOM_NOT_MEMBER")
    battle, members = room_store.battle_retry_request(code, body)
    event = {"event": "battle_sync", "battle": battle}
    await hub.push_to_room(members, event)
    await hub.broadcast_dashboard({"event": "room_updated"})
    return {"battle": battle}


@app.post("/api/rooms/{code}/battle/retry/respond")
async def respond_room_battle_retry(code: str, body: BattleRetryRespondRequest, authorization: str | None = Header(default=None)):
    require_owner(body.playerId, authorization)
    room = room_store.get_room(code)
    if room and not any(member["playerId"] == body.playerId for member in room["members"]):
        raise HTTPException(403, detail="ROOM_NOT_MEMBER")
    battle, members = room_store.battle_retry_respond(code, body)
    event = {"event": "battle_sync", "battle": battle}
    await hub.push_to_room(members, event)
    ret_code = str((battle.get("retryRequest") or {}).get("returnRoomCode") or "")
    if ret_code:
        ret_room = room_store.get_room(ret_code)
        if ret_room:
            await hub.push_to_room([m["playerId"] for m in ret_room["members"]], {"event": "room_updated", "room": ret_room})
    await hub.broadcast_dashboard({"event": "room_updated"})
    return {"battle": battle}


@app.websocket("/ws/dashboard")
async def dashboard_websocket(ws: WebSocket):
    try:
        protocols = [part.strip() for part in ws.headers.get("sec-websocket-protocol", "").split(",")]
        require_admin(ws.headers.get("x-admin-key") or (protocols[1] if len(protocols) == 2 and protocols[0] == "gundam-admin" else None))
    except HTTPException:
        await ws.close(code=1008)
        return
    await hub.connect_dashboard(ws)
    try:
        while True:
            await ws.receive_text()
    except WebSocketDisconnect:
        hub.disconnect_dashboard(ws)


@app.websocket("/ws/{player_id}")
async def player_websocket(ws: WebSocket, player_id: str):
    try:
        identity = _extract_bearer(ws.headers.get("authorization"))
        if identity["pid"] != player_id:
            raise HTTPException(403, detail="PROFILE_OWNER_REQUIRED")
    except HTTPException as error:
        await ws.close(code=4001 if error.detail == "AUTH_SESSION_REPLACED" else 1008)
        return
    await hub.connect_player(player_id, ws, str(identity.get("sid") or ""))
    try:
        await ws.send_json({"event": "connected", "playerId": player_id})
        while True:
            text = await ws.receive_text()
            if text.strip().lower() == "ping":
                await ws.send_json({"event": "pong", "timestamp": datetime.now(timezone.utc).isoformat()})
    except WebSocketDisconnect:
        await hub.disconnect_player(player_id, ws)
        asyncio.create_task(expire_disconnected_player(player_id))


async def expire_disconnected_player(player_id: str):
    await asyncio.sleep(20)
    if player_id in hub.player_sockets:
        return
    for code, raw in list(room_store.rooms.items()):
        if not any(member["playerId"] == player_id for member in raw["members"]):
            continue
        if raw.get("status") == "deployed":
            cname = next((m.get("commanderName", player_id) for m in raw["members"] if m["playerId"] == player_id), player_id)
            battle, affected = room_store.battle_abort(code, BattleAbortRequest(playerId=player_id, commanderName=cname))
            await hub.push_to_room(affected, {"event": "battle_sync", "battle": battle})
            dash = {"event": "room_updated"}
            if battle.get("aborted"):
                dash["closedCode"] = code
            await hub.broadcast_dashboard(dash)
        else:
            room, affected = room_store.leave(code, player_id)
            event = {"event": "room_updated", "room": room, "closedCode": code if room is None else None}
            await hub.push_to_room(affected, event)
            await hub.broadcast_dashboard(event)
