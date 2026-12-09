"""Auth API tests with an isolated in-memory DB adapter; no live profiles are used."""
import ast
import contextlib
import importlib
import json
from pathlib import Path
import sys
import types
import unittest
from unittest.mock import patch

from fastapi import FastAPI
from fastapi.testclient import TestClient


class MemoryDatabase:
    def __init__(self):
        self.accounts = {}
        self.players = {}

    @contextlib.contextmanager
    def connect(self):
        yield self

    @contextlib.contextmanager
    def cursor(self):
        yield self

    def execute(self, query, params):
        sql = " ".join(query.lower().split())
        self.row = None
        if sql.startswith("insert into accounts"):
            pid, lower, display, pw, salt, commander = params
            self.accounts[pid] = dict(player_id=pid, username_lower=lower, username_display=display,
                password_hash=pw, password_salt=salt, commander_name=commander,
                tutorial_status="pending", tutorial_flags=[])
        elif sql.startswith("insert into players"):
            pid, commander, save = params
            self.players[pid] = {"save_data": json.loads(save)}
        elif sql.startswith("select") and "from accounts" in sql:
            field = "username_lower" if "where username_lower" in sql else "player_id"
            self.row = next((r for r in self.accounts.values() if r[field] == params[0]), None)
        elif sql.startswith("select save_data from players"):
            self.row = self.players.get(params[0])
        elif sql.startswith("update accounts set tutorial_status"):
            status, flags, pid = params
            self.accounts[pid].update(tutorial_status=status, tutorial_flags=json.loads(flags))
        elif sql.startswith("update accounts set last_login_at"):
            sid, pid = params
            self.accounts[pid]["session_id"] = sid
        elif sql.startswith("update accounts set session_id"):
            sid, pid = params
            self.accounts[pid]["session_id"] = sid
        else:
            raise AssertionError("Unimplemented test DB query: " + sql)

    def fetchone(self):
        return self.row


class AuthIntegrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        backend = Path(__file__).resolve().parents[1]
        sys.path.insert(0, str(backend))
        cls.db = MemoryDatabase()
        module = types.ModuleType("app.db")
        module.get_conn = cls.db.connect
        cls.original_db = sys.modules.get("app.db")
        sys.modules["app.db"] = module
        cls.auth = importlib.import_module("app.auth")
        cls.app = FastAPI()
        cls.app.include_router(cls.auth.router)

    def setUp(self):
        self.db.accounts.clear()
        self.db.players.clear()
        self.client = TestClient(self.app)

    def register(self, username="mergeqa_alpha"):
        r = self.client.post("/api/auth/register", json={"username": username, "password": "test_secret_12", "commanderName": username})
        self.assertEqual(200, r.status_code)
        return r.json()

    def test_registration_starts_level_one_with_separate_save(self):
        a, b = self.register(), self.register("mergeqa_beta")
        self.assertNotEqual(a["playerId"], b["playerId"])
        self.assertEqual(1, a["saveData"]["commanderLevel"])
        self.assertEqual("Extreme", a["saveData"]["activeGundam"])
        self.assertEqual(["Extreme"], a["saveData"]["gundams"])
        self.assertEqual(2, a["saveData"]["fCores"])
        self.assertEqual(4, a["saveData"]["schema"])
        self.assertEqual("pending", a["tutorialStatus"])
        self.db.players[a["playerId"]]["save_data"]["credits"] = 9999
        self.assertEqual(1500, self.db.players[b["playerId"]]["save_data"]["credits"])
        self.assertNotEqual("test_secret_12", self.db.accounts[a["playerId"]]["password_hash"])

    def test_duplicate_case_insensitive_username_and_invalid_input(self):
        self.register()
        r = self.client.post("/api/auth/register", json={"username": "MERGEQA_ALPHA", "password": "other_secret"})
        self.assertEqual(409, r.status_code)
        self.assertEqual(400, self.client.post("/api/auth/register", json={"username": "invalid name", "password": "other_secret"}).status_code)
        self.assertEqual(422, self.client.post("/api/auth/register", json={"username": "tiny", "password": "1"}).status_code)

    def test_login_rejects_wrong_password_and_restores_existing_save(self):
        a = self.register()
        self.db.players[a["playerId"]]["save_data"]["credits"] = 4321
        self.assertEqual(401, self.client.post("/api/auth/login", json={"username": "mergeqa_alpha", "password": "wrong_password"}).status_code)
        r = self.client.post("/api/auth/login", json={"username": "MERGEQA_ALPHA", "password": "test_secret_12"})
        self.assertEqual(200, r.status_code)
        self.assertEqual(a["playerId"], r.json()["playerId"])
        self.assertEqual(4321, r.json()["saveData"]["credits"])

    def test_bearer_session_validation_tampering_and_expiry(self):
        a = self.register(); headers = {"Authorization": "Bearer " + a["token"]}
        self.assertEqual(a["playerId"], self.client.get("/api/auth/me", headers=headers).json()["playerId"])
        self.assertEqual(401, self.client.get("/api/auth/me").status_code)
        raw, sig = a["token"].split(".")
        altered = raw + "." + ("0" if sig[0] != "0" else "1") + sig[1:]
        self.assertEqual(401, self.client.get("/api/auth/me", headers={"Authorization": "Bearer " + altered}).status_code)
        with patch.object(self.auth.time, "time", return_value=self.auth.time.time() + self.auth.TOKEN_TTL_SECONDS + 1):
            self.assertEqual(401, self.client.get("/api/auth/me", headers=headers).status_code)

    def test_newest_login_signs_out_older_device(self):
        a = self.register()
        first = {"Authorization": "Bearer " + a["token"]}
        self.assertEqual(200, self.client.get("/api/auth/me", headers=first).status_code)
        kicked = []
        self.auth.session_listeners.append(lambda pid, sid: kicked.append(pid))
        self.addCleanup(self.auth.session_listeners.clear)
        r = self.client.post("/api/auth/login", json={"username": "mergeqa_alpha", "password": "test_secret_12"})
        second = {"Authorization": "Bearer " + r.json()["token"]}
        self.assertEqual(200, self.client.get("/api/auth/me", headers=second).status_code)
        old = self.client.get("/api/auth/me", headers=first)
        self.assertEqual(401, old.status_code)
        self.assertEqual("AUTH_SESSION_REPLACED", old.json()["detail"])
        self.assertEqual([a["playerId"]], kicked)

    def test_tutorial_progress_is_scoped_to_authenticated_account(self):
        a, b = self.register(), self.register("mergeqa_beta")
        r = self.client.post("/api/auth/tutorial", headers={"Authorization": "Bearer " + a["token"]},
            json={"tutorialStatus": "completed", "tutorialFlags": ["done_battle", "done_shop", "done_equip"]})
        self.assertEqual(200, r.status_code)
        self.assertEqual("completed", self.db.accounts[a["playerId"]]["tutorial_status"])
        self.assertEqual("pending", self.db.accounts[b["playerId"]]["tutorial_status"])
        self.assertEqual(401, self.client.post("/api/auth/tutorial", json={"tutorialStatus": "skipped"}).status_code)

    def test_all_backend_python_sources_parse(self):
        for source in Path(__file__).resolve().parents[1].joinpath("app").rglob("*.py"):
            ast.parse(source.read_text(encoding="utf-8-sig"), filename=str(source))


if __name__ == "__main__":
    unittest.main(verbosity=2)
