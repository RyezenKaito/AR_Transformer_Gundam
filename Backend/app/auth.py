import base64
import hashlib
import hmac
import json
import os
import re
import secrets
import time
from typing import Any, Callable

from fastapi import APIRouter, Header, HTTPException
from pydantic import BaseModel, Field

from app.db import get_conn
from app.defaults import default_save_data

AUTH_SECRET = (os.getenv("GUNDAM_AUTH_SECRET") or secrets.token_urlsafe(48)).encode("utf-8")
TOKEN_TTL_SECONDS = 30 * 24 * 3600
USERNAME_RE = re.compile(r"^[a-zA-Z0-9_.]{3,24}$")

router = APIRouter(prefix="/api/auth", tags=["auth"])

# One account = one device. Every login/register rotates accounts.session_id and
# embeds it in the token as "sid"; a token whose sid is no longer current is
# refused with AUTH_SESSION_REPLACED (newest login wins, older device is signed out).
# Listeners (wired by main.py) kick the old device's live WebSocket at once.
session_listeners: list[Callable[[str, str], None]] = []


def new_session_id() -> str:
    return secrets.token_urlsafe(18)


def _notify_session_replaced(player_id: str, session_id: str) -> None:
    for listener in list(session_listeners):
        try:
            listener(player_id, session_id)
        except Exception:
            pass


_default_account_save = default_save_data


def hash_password(password: str, salt_hex: str | None = None) -> tuple[str, str]:
    salt = salt_hex or secrets.token_hex(16)
    dk = hashlib.pbkdf2_hmac("sha256", password.encode("utf-8"), salt.encode("utf-8"), 120_000)
    return dk.hex(), salt


def verify_password(password: str, expected_hash: str, salt_hex: str) -> bool:
    actual, _ = hash_password(password, salt_hex)
    return hmac.compare_digest(actual, expected_hash)


def issue_token(player_id: str, username: str, role: str = "user", sid: str | None = None) -> str:
    payload = {
        "pid": player_id,
        "usr": username,
        "role": role,
        "exp": int(time.time()) + TOKEN_TTL_SECONDS,
    }
    if sid:
        payload["sid"] = sid
    raw = base64.urlsafe_b64encode(json.dumps(payload, separators=(",", ":")).encode("utf-8")).decode("ascii")
    sig = hmac.new(AUTH_SECRET, raw.encode("ascii"), hashlib.sha256).hexdigest()
    return f"{raw}.{sig}"


def verify_token(token: str) -> dict[str, Any] | None:
    if not token or len(token)>4096 or not token.isascii() or "." not in token:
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
        raise HTTPException(status_code=401, detail="AUTH_TOKEN_REQUIRED")
    token = authorization[7:].strip()
    payload = verify_token(token)
    if not payload or not payload.get("pid"):
        raise HTTPException(status_code=401, detail="AUTH_TOKEN_EXPIRED")
    _require_current_session(payload)
    return payload


def _require_current_session(payload: dict[str, Any]) -> None:
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute("SELECT session_id FROM accounts WHERE player_id = %s;", (payload["pid"],))
            row = cur.fetchone()
    current = row.get("session_id") if row else None
    # Accounts that never logged in after this rule shipped have no session yet.
    if current and not hmac.compare_digest(str(payload.get("sid") or ""), str(current)):
        raise HTTPException(status_code=401, detail="AUTH_SESSION_REPLACED")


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
            detail="AUTH_INVALID_USERNAME",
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
                raise HTTPException(status_code=409, detail="AUTH_USERNAME_EXISTS")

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
            sid = new_session_id()
            cur.execute("UPDATE accounts SET session_id = %s WHERE player_id = %s;", (sid, player_id))

    token = issue_token(player_id, username, sid=sid)
    return {
        "playerId": player_id,
        "username": username,
        "commanderName": commander,
        "token": token,
        "role": "user",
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
                SELECT player_id, username_display, password_hash, password_salt, commander_name, tutorial_status, tutorial_flags, role
                FROM accounts WHERE username_lower = %s;
                """,
                (username_lower,),
            )
            acc = cur.fetchone()
            if not acc or not verify_password(body.password, acc["password_hash"], acc["password_salt"]):
                raise HTTPException(status_code=401, detail="AUTH_INVALID_CREDENTIALS")

            sid = new_session_id()
            cur.execute("UPDATE accounts SET last_login_at = NOW(), session_id = %s WHERE player_id = %s;", (sid, acc["player_id"]))
            cur.execute("SELECT save_data FROM players WHERE player_id = %s;", (acc["player_id"],))
            prow = cur.fetchone()
            save_data = prow["save_data"] if prow and prow.get("save_data") else _default_account_save(acc["commander_name"])

    token = issue_token(acc["player_id"], acc["username_display"], acc.get("role", "user"), sid=sid)
    _notify_session_replaced(acc["player_id"], sid)
    return {
        "playerId": acc["player_id"],
        "username": acc["username_display"],
        "role": acc.get("role", "user"),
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
                SELECT player_id, username_display, commander_name, tutorial_status, tutorial_flags, role
                FROM accounts WHERE player_id = %s;
                """,
                (player_id,),
            )
            acc = cur.fetchone()
            if not acc:
                raise HTTPException(status_code=401, detail="AUTH_ACCOUNT_NOT_FOUND")
            cur.execute("SELECT save_data FROM players WHERE player_id = %s;", (player_id,))
            prow = cur.fetchone()
            save_data = prow["save_data"] if prow and prow.get("save_data") else _default_account_save(acc["commander_name"])

    return {
        "playerId": acc["player_id"],
        "username": acc["username_display"],
        "role": acc.get("role", "user"),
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
