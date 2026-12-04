import json
import os
import random
import string
from contextlib import asynccontextmanager
from datetime import datetime, timezone
from pathlib import Path
from typing import Any

from fastapi import FastAPI, HTTPException, WebSocket, WebSocketDisconnect
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import FileResponse
from pydantic import BaseModel, Field

from app.db import close_pool, get_conn, init_pool, init_schema

STATIC_DIR = Path(__file__).parent / "static"


class ConnectionHub:
    """Manages live WebSocket connections for Unity clients and the Cloud Dashboard."""

    def __init__(self) -> None:
        self.player_sockets: dict[str, set[WebSocket]] = {}
        self.dashboard_sockets: set[WebSocket] = set()

    async def connect_player(self, player_id: str, ws: WebSocket) -> None:
        await ws.accept()
        self.player_sockets.setdefault(player_id, set()).add(ws)
        await self.broadcast_dashboard({"event": "presence", "onlinePlayers": list(self.player_sockets.keys())})

    async def disconnect_player(self, player_id: str, ws: WebSocket) -> None:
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
    yield
    close_pool()


app = FastAPI(
    title="AR Transformer Gundam — Cloud & Docker Backend",
    version="1.0.0",
    description="REST + Real-time WebSocket Cloud Backend for Unity (AR Transformer Gundam).",
    lifespan=lifespan,
)

app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)


class SavePlayerRequest(BaseModel):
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


class LiveConfigRequest(BaseModel):
    eventTitle: str = Field(default="SIGNAL FROM ORBIT", max_length=80)
    eventBanner: str = Field(default="SECTOR 07 CLOUD SYNC ACTIVE", max_length=120)
    creditRewardMultiplier: float = Field(default=1.0, ge=0.5, le=5.0)
    maintenanceMode: bool = False
    motd: str = Field(default="", max_length=240)


MAX_ROOM_PLAYERS = 4


class RoomMemberPayload(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)
    commanderName: str = Field(default="Commander", max_length=40)
    unitId: str = Field(default="Unicorn", max_length=32)
    level: int = Field(default=20, ge=1, le=99)
    power: int = Field(default=1000, ge=0, le=999999)


class CreateRoomRequest(RoomMemberPayload):
    mode: str = Field(default="CAMPAIGN", max_length=32)
    stageId: str = Field(default="1-1", max_length=32)


class ReadyRoomRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)
    ready: bool = True


class LeaveRoomRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)


class LaunchRoomRequest(BaseModel):
    playerId: str = Field(..., min_length=1, max_length=40)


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

    def _serialize(self, room: dict[str, Any]) -> dict[str, Any]:
        return {
            "code": room["code"],
            "mode": room["mode"],
            "stageId": room["stageId"],
            "hostPlayerId": room["hostPlayerId"],
            "status": room["status"],
            "maxPlayers": MAX_ROOM_PLAYERS,
            "playerCount": len(room["members"]),
            "createdAt": room["createdAt"],
            "members": room["members"],
        }

    def list_rooms(self) -> list[dict[str, Any]]:
        return [self._serialize(r) for r in list(self.rooms.values())[-20:]]

    def get_room(self, code: str) -> dict[str, Any] | None:
        r = self.rooms.get(code.upper())
        return self._serialize(r) if r else None

    def create(self, req: CreateRoomRequest) -> dict[str, Any]:
        # Remove player from any previous room first
        self.remove_player_everywhere(req.playerId)
        code = self._gen_code()
        room = {
            "code": code,
            "mode": req.mode.upper(),
            "stageId": req.stageId,
            "hostPlayerId": req.playerId,
            "status": "open",
            "createdAt": datetime.now(timezone.utc).isoformat(),
            "members": [
                {
                    "playerId": req.playerId,
                    "commanderName": req.commanderName or req.playerId,
                    "unitId": req.unitId or "Unicorn",
                    "level": req.level,
                    "power": req.power,
                    "ready": True,
                    "isHost": True,
                }
            ],
        }
        self.rooms[code] = room
        return self._serialize(room)

    def join(self, code: str, req: RoomMemberPayload) -> tuple[dict[str, Any], list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            raise HTTPException(status_code=404, detail=f"Room {code.upper()} not found")
        if room["status"] == "deployed":
            raise HTTPException(status_code=409, detail="Room has already deployed")
        for m in room["members"]:
            if m["playerId"] == req.playerId:
                m["commanderName"] = req.commanderName or m["commanderName"]
                m["unitId"] = req.unitId or m["unitId"]
                m["level"] = req.level
                m["power"] = req.power
                return self._serialize(room), [x["playerId"] for x in room["members"]]
        if len(room["members"]) >= MAX_ROOM_PLAYERS:
            raise HTTPException(status_code=409, detail=f"Room is full ({MAX_ROOM_PLAYERS}/{MAX_ROOM_PLAYERS} players)")
        self.remove_player_everywhere(req.playerId)
        room["members"].append(
            {
                "playerId": req.playerId,
                "commanderName": req.commanderName or req.playerId,
                "unitId": req.unitId or "Unicorn",
                "level": req.level,
                "power": req.power,
                "ready": True,
                "isHost": False,
            }
        )
        return self._serialize(room), [x["playerId"] for x in room["members"]]

    def set_ready(self, code: str, player_id: str, ready: bool) -> tuple[dict[str, Any], list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            raise HTTPException(status_code=404, detail="Room not found")
        found = False
        for m in room["members"]:
            if m["playerId"] == player_id:
                m["ready"] = ready
                found = True
                break
        if not found:
            raise HTTPException(status_code=404, detail="Player not in room")
        return self._serialize(room), [x["playerId"] for x in room["members"]]

    def leave(self, code: str, player_id: str) -> tuple[dict[str, Any] | None, list[str]]:
        room = self.rooms.get(code.upper())
        if not room:
            return None, []
        affected = [x["playerId"] for x in room["members"]]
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
            raise HTTPException(status_code=404, detail="Room not found")
        if room["hostPlayerId"] != player_id:
            raise HTTPException(status_code=403, detail="Only the room host can launch deployment")
        room["status"] = "deployed"
        return self._serialize(room), [x["playerId"] for x in room["members"]]


room_store = OnlineRoomStore()


def default_save_data(commander_name: str = "AntAkA") -> dict[str, Any]:
    return {
        "credits": 17020,
        "crystals": 925,
        "fCores": 0,
        "inventorySlots": 10,
        "unicornSkin": 0,
        "rougeSkin": 0,
        "schema": 3,
        "purchases": 0,
        "uses": 0,
        "upgrades": 0,
        "victories": 0,
        "commanderName": commander_name,
        "items": [
            {"id": "xp_chip", "count": 3},
            {"id": "credit_cache", "count": 1},
            {"id": "assault_module", "count": 1},
        ],
        "units": [],
        "claims": [],
        "history": [],
        "gundams": ["Unicorn"],
        "skins": [],
        "rewardClaims": [],
    }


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
            "database": "connected",
            "environment": os.getenv("APP_ENV", "docker"),
            "onlinePlayers": len(hub.player_sockets),
            "timestamp": datetime.now(timezone.utc).isoformat(),
        }
    except Exception as exc:
        raise HTTPException(status_code=503, detail=f"Database unavailable: {exc}")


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
async def update_live_config(body: LiveConfigRequest):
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
def list_players():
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
def list_transactions(limit: int = 30):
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
def get_player(player_id: str):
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
async def save_player(player_id: str, body: SavePlayerRequest):
    save_data = dict(body.saveData)
    commander = str(save_data.get("commanderName") or "AntAkA").strip()[:20] or "AntAkA"
    save_data["commanderName"] = commander

    with get_conn() as conn:
        with conn.cursor() as cur:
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
                (player_id, commander, json.dumps(save_data)),
            )
            row = cur.fetchone()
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
async def record_victory(player_id: str, body: VictoryRequest):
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
async def send_cloud_gift(player_id: str, body: GiftRequest):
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


@app.get("/api/rooms")
def list_online_rooms():
    return {"rooms": room_store.list_rooms(), "maxPlayers": MAX_ROOM_PLAYERS}


@app.get("/api/rooms/{code}")
def get_online_room(code: str):
    room = room_store.get_room(code)
    if not room:
        raise HTTPException(status_code=404, detail="Room not found")
    return {"room": room}


@app.post("/api/rooms")
async def create_online_room(body: CreateRoomRequest):
    room = room_store.create(body)
    event = {"event": "room_updated", "room": room}
    await hub.push_to_room([m["playerId"] for m in room["members"]], event)
    await hub.broadcast_dashboard(event)
    return {"room": room}


@app.post("/api/rooms/{code}/join")
async def join_online_room(code: str, body: RoomMemberPayload):
    room, members = room_store.join(code, body)
    event = {"event": "room_updated", "room": room}
    await hub.push_to_room(members, event)
    await hub.broadcast_dashboard(event)
    return {"room": room}


@app.post("/api/rooms/{code}/ready")
async def ready_online_room(code: str, body: ReadyRoomRequest):
    room, members = room_store.set_ready(code, body.playerId, body.ready)
    event = {"event": "room_updated", "room": room}
    await hub.push_to_room(members, event)
    await hub.broadcast_dashboard(event)
    return {"room": room}


@app.post("/api/rooms/{code}/leave")
async def leave_online_room(code: str, body: LeaveRoomRequest):
    room, affected = room_store.leave(code, body.playerId)
    event = {"event": "room_updated", "room": room, "closedCode": code.upper() if room is None else None}
    await hub.push_to_room(affected, event)
    await hub.broadcast_dashboard(event)
    return {"room": room, "left": True}


@app.post("/api/rooms/{code}/launch")
async def launch_online_room(code: str, body: LaunchRoomRequest):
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
                    f"Online {room['mode']} deployed ({room['code']}, {room['playerCount']}/{MAX_ROOM_PLAYERS} players)",
                    json.dumps(room),
                ),
            )
    event = {"event": "room_launched", "room": room}
    await hub.push_to_room(members, event)
    await hub.broadcast_dashboard(event)
    return {"room": room}


@app.websocket("/ws/dashboard")
async def dashboard_websocket(ws: WebSocket):
    await hub.connect_dashboard(ws)
    try:
        while True:
            await ws.receive_text()
    except WebSocketDisconnect:
        hub.disconnect_dashboard(ws)


@app.websocket("/ws/{player_id}")
async def player_websocket(ws: WebSocket, player_id: str):
    await hub.connect_player(player_id, ws)
    try:
        await ws.send_json({"event": "connected", "playerId": player_id})
        while True:
            text = await ws.receive_text()
            if text.strip().lower() == "ping":
                await ws.send_json({"event": "pong", "timestamp": datetime.now(timezone.utc).isoformat()})
    except WebSocketDisconnect:
        await hub.disconnect_player(player_id, ws)
