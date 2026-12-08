import base64
import hashlib
import hmac
import json
import os
import re
import secrets
import time
from typing import Any

from fastapi import APIRouter, Header, HTTPException
from pydantic import BaseModel, Field

from app.db import get_conn

AUTH_SECRET = os.getenv("GUNDAM_AUTH_SECRET", "ar_transformer_gundam_iuh_auth_v1_secret").encode("utf-8")
TOKEN_TTL_SECONDS = 30 * 24 * 3600
USERNAME_RE = re.compile(r"^[a-zA-Z0-9_.]{3,24}$")

router = APIRouter(prefix="/api/auth", tags=["auth"])


def _default_account_save(commander_name: str) -> dict[str, Any]:
    return {
        "credits": 1500,
        "crystals": 100,
        "fCores": 0,
        "inventorySlots": 10,
        "unicornSkin": 0,
        "rougeSkin": 0,
        "schema": 3,
        "purchases": 0,
        "uses": 0,
        "upgrades": 0,
        "victories": 0,
        "commanderLevel": 1,
        "commanderXp": 0,
        "commanderName": commander_name,
        "activeGundam": "Unicorn",
        "tutorialStatus": 0,
        "tutorialFlags": [],
        "clearedStages": [],
        "items": [
            {"id": "xp_chip", "count": 3},
            {"id": "credit_cache", "count": 1},
            {"id": "assault_module", "count": 1},
        ],
        "units": [],
        "claims": [],
        "history": [],
        "gundams": ["Unicorn", "Extreme"],
        "skins": [],
        "rewardClaims": [],
    }


def hash_password(password: str, salt_hex: str | None = None) -> tuple[str, str]:
    salt = salt_hex or secrets.token_hex(16)
    dk = hashlib.pbkdf2_hmac("sha256", password.encode("utf-8"), salt.encode("utf-8"), 120_000)
    return dk.hex(), salt


def verify_password(password: str, expected_hash: str, salt_hex: str) -> bool:
    actual, _ = hash_password(password, salt_hex)
    return hmac.compare_digest(actual, expected_hash)


def issue_token(player_id: str, username: str) -> str:
    payload = {
        "pid": player_id,
        "usr": username,
        "exp": int(time.time()) + TOKEN_TTL_SECONDS,
    }
    raw = base64.urlsafe_b64encode(json.dumps(payload, separators=(",", ":")).encode("utf-8")).decode("ascii")
    sig = hmac.new(AUTH_SECRET, raw.encode("ascii"), hashlib.sha256).hexdigest()
    return f"{raw}.{sig}"


def verify_token(token: str) -> dict[str, Any] | None:
    if not token or "." not in token:
        return None
    raw, sig = token.split(".", 1)
    expected = hmac.new(AUTH_SECRET, raw.encode("ascii"), hashlib.sha256).hexdigest()
    if not hmac.compare_digest(sig, expected):
        return None
    try:
        padded = raw + "=" * (-len(raw) % 4)
        payload = json.loads(base64.urlsafe_b64decode(padded.encode("ascii")).decode("utf-8"))
        if int(payload.get("exp", 0)) < int(time.time()):
            return None
        return payload
    except Exception:
        return None


def _extract_bearer(authorization: str | None) -> dict[str, Any]:
    if not authorization or not authorization.lower().startswith("bearer "):
        raise HTTPException(status_code=401, detail="Thiếu mã xác thực phiên đăng nhập.")
    token = authorization[7:].strip()
    payload = verify_token(token)
    if not payload or not payload.get("pid"):
        raise HTTPException(status_code=401, detail="Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.")
    return payload


class RegisterRequest(BaseModel):
    username: str = Field(..., min_length=3, max_length=24)
    password: str = Field(..., min_length=4, max_length=64)
    commanderName: str = Field(default="", max_length=24)


class LoginRequest(BaseModel):
    username: str = Field(..., min_length=3, max_length=24)
    password: str = Field(..., min_length=4, max_length=64)


class TutorialUpdateRequest(BaseModel):
    tutorialStatus: str = Field(..., pattern="^(pending|active|completed|skipped)$")
    tutorialFlags: list[str] = Field(default_factory=list)


@router.post("/register")
def register_account(body: RegisterRequest):
    username = body.username.strip()
    if not USERNAME_RE.match(username):
        raise HTTPException(
            status_code=400,
            detail="Tên đăng nhập phải từ 3–24 ký tự (chữ cái, số, '_' hoặc '.').",
        )
    username_lower = username.lower()
    commander = body.commanderName.strip() or username
    if len(commander) > 24:
        commander = commander[:24]

    pw_hash, salt = hash_password(body.password)
    player_id = "acc_" + secrets.token_hex(4)
    initial_save = _default_account_save(commander)

    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute("SELECT 1 FROM accounts WHERE username_lower = %s;", (username_lower,))
            if cur.fetchone():
                raise HTTPException(status_code=409, detail="Tên đăng nhập đã tồn tại. Vui lòng chọn tên khác.")

            cur.execute(
                """
                INSERT INTO accounts (player_id, username_lower, username_display, password_hash, password_salt, commander_name, tutorial_status, tutorial_flags)
                VALUES (%s, %s, %s, %s, %s, %s, 'pending', '[]'::jsonb);
                """,
                (player_id, username_lower, username, pw_hash, salt, commander),
            )
            cur.execute(
                """
                INSERT INTO players (player_id, commander_name, save_data, version)
                VALUES (%s, %s, %s::jsonb, 1)
                ON CONFLICT (player_id) DO NOTHING;
                """,
                (player_id, commander, json.dumps(initial_save)),
            )

    token = issue_token(player_id, username)
    return {
        "playerId": player_id,
        "username": username,
        "commanderName": commander,
        "token": token,
        "isNewAccount": True,
        "tutorialStatus": "pending",
        "tutorialFlags": [],
        "saveData": initial_save,
    }


@router.post("/login")
def login_account(body: LoginRequest):
    username_lower = body.username.strip().lower()
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute(
                """
                SELECT player_id, username_display, password_hash, password_salt, commander_name, tutorial_status, tutorial_flags
                FROM accounts WHERE username_lower = %s;
                """,
                (username_lower,),
            )
            acc = cur.fetchone()
            if not acc or not verify_password(body.password, acc["password_hash"], acc["password_salt"]):
                raise HTTPException(status_code=401, detail="Sai tên đăng nhập hoặc mật khẩu.")

            cur.execute("UPDATE accounts SET last_login_at = NOW() WHERE player_id = %s;", (acc["player_id"],))
            cur.execute("SELECT save_data FROM players WHERE player_id = %s;", (acc["player_id"],))
            prow = cur.fetchone()
            save_data = prow["save_data"] if prow and prow.get("save_data") else _default_account_save(acc["commander_name"])

    token = issue_token(acc["player_id"], acc["username_display"])
    return {
        "playerId": acc["player_id"],
        "username": acc["username_display"],
        "commanderName": acc["commander_name"],
        "token": token,
        "isNewAccount": False,
        "tutorialStatus": acc["tutorial_status"] or "pending",
        "tutorialFlags": acc["tutorial_flags"] or [],
        "saveData": save_data,
    }


@router.get("/me")
def get_me(authorization: str | None = Header(default=None)):
    payload = _extract_bearer(authorization)
    player_id = payload["pid"]
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute(
                """
                SELECT player_id, username_display, commander_name, tutorial_status, tutorial_flags
                FROM accounts WHERE player_id = %s;
                """,
                (player_id,),
            )
            acc = cur.fetchone()
            if not acc:
                raise HTTPException(status_code=401, detail="Tài khoản không tồn tại.")
            cur.execute("SELECT save_data FROM players WHERE player_id = %s;", (player_id,))
            prow = cur.fetchone()
            save_data = prow["save_data"] if prow and prow.get("save_data") else _default_account_save(acc["commander_name"])

    return {
        "playerId": acc["player_id"],
        "username": acc["username_display"],
        "commanderName": acc["commander_name"],
        "tutorialStatus": acc["tutorial_status"] or "pending",
        "tutorialFlags": acc["tutorial_flags"] or [],
        "saveData": save_data,
    }


@router.post("/tutorial")
def update_tutorial(body: TutorialUpdateRequest, authorization: str | None = Header(default=None)):
    payload = _extract_bearer(authorization)
    player_id = payload["pid"]
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute(
                """
                UPDATE accounts
                SET tutorial_status = %s, tutorial_flags = %s::jsonb
                WHERE player_id = %s;
                """,
                (body.tutorialStatus, json.dumps(body.tutorialFlags), player_id),
            )
    return {"ok": True, "tutorialStatus": body.tutorialStatus, "tutorialFlags": body.tutorialFlags}
