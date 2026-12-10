import importlib
import sys
import types
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from test_beta_security import BetaDatabase


class CoopDomainAuditionTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.db = BetaDatabase()
        if "app.db" not in sys.modules:
            stub = types.ModuleType("app.db")
            stub.get_conn = cls.db.connect
            stub.close_pool = stub.init_pool = stub.init_schema = lambda: None
            sys.modules["app.db"] = stub
        cls.api = importlib.import_module("app.main")

    def _setup_ch6_two_player_battle(self, p1_hp=1000, p2_hp=800, boss_hp=2000, boss_armor=400.0):
        api = self.api
        store = type(api.room_store)()
        room = store.create(
            api.CreateRoomRequest(
                playerId="p1",
                commanderName="PilotA",
                unitId="Unicorn",
                level=30,
                mode="CHALLENGE",
                stageId="CH-06",
                maxPlayers=4,
                serverCode="S1",
            )
        )
        code = room["code"]
        store.join(
            code,
            api.RoomMemberPayload(
                playerId="p2",
                commanderName="PilotB",
                unitId="StrikeRouge",
                level=30,
                expectedMode="CHALLENGE",
                expectedStageId="CH-06",
                serverCode="S2",
            ),
        )
        store.launch(code, "p1")
        # Both players initialize battle; Boss HP scales x1.35 for 2 players -> 2700 HP
        store.battle_init(
            code,
            api.BattleInitRequest(
                playerId="p1",
                commanderName="PilotA",
                unitId="Unicorn",
                maxHp=p1_hp,
                maxArmor=200.0,
                stageId="CH-06",
                enemies=[api.BattleEnemyInit(index=0, name="FULL ARMOR UNICORN", maxHp=boss_hp, maxArmor=boss_armor)],
            ),
        )
        battle, _ = store.battle_init(
            code,
            api.BattleInitRequest(
                playerId="p2",
                commanderName="PilotB",
                unitId="StrikeRouge",
                maxHp=p2_hp,
                maxArmor=200.0,
                stageId="CH-06",
                enemies=[api.BattleEnemyInit(index=0, name="FULL ARMOR UNICORN", maxHp=boss_hp, maxArmor=boss_armor)],
            ),
        )
        return store, code, battle

    def test_auto_trigger_at_50_percent_and_both_win_applies_single_50pct_and_breaks_armor(self):
        api = self.api
        store, code, battle = self._setup_ch6_two_player_battle(boss_hp=2000, boss_armor=400.0)
        boss_max = battle["enemies"][0]["maxHp"]  # 2700
        self.assertEqual(boss_max, 2700)
        self.assertFalse(battle["domain"]["active"])

        # Hit brings Boss to 1300 HP (48.1% <= 50%) -> auto-triggers synchronized domain!
        battle, _, _ = store.battle_hit(
            code,
            api.BattleHitRequest(playerId="p1", targetIndex=0, damage=1400, armorDamage=100.0),
        )
        self.assertTrue(battle["domain"]["active"])
        self.assertTrue(battle["domain"]["triggered"])
        self.assertFalse(battle["domain"]["resolved"])
        self.assertEqual(battle["domain"]["totalCount"], 2)

        # P1 wins first -> waits for P2, Boss HP NOT reduced yet
        b1, resolved1, _ = store.battle_domain_result(code, api.BattleDomainResultRequest(playerId="p1", won=True))
        self.assertFalse(resolved1)
        self.assertTrue(b1["domain"]["active"])
        self.assertEqual(b1["domain"]["reportedCount"], 1)
        self.assertEqual(b1["enemies"][0]["hp"], 1300)

        # P2 also wins (2/2) -> resolves ONCE: Boss -50% (1300 -> 650) + Armor Broken (0.0), both players intact
        b2, resolved2, _ = store.battle_domain_result(code, api.BattleDomainResultRequest(playerId="p2", won=True))
        self.assertTrue(resolved2)
        self.assertFalse(b2["domain"]["active"])
        self.assertTrue(b2["domain"]["resolved"])
        self.assertEqual(b2["domain"]["winnersCount"], 2)
        self.assertEqual(b2["domain"]["bossDamageApplied"], 650)
        self.assertEqual(b2["enemies"][0]["hp"], 650)
        self.assertEqual(b2["enemies"][0]["armor"], 0.0)
        players = {p["playerId"]: p for p in b2["players"]}
        self.assertEqual(players["p1"]["hp"], 1000)
        self.assertEqual(players["p2"]["hp"], 800)

        # Duplicate report or restart must NEVER double-subtract Boss HP!
        b_dup, resolved_dup, _ = store.battle_domain_result(code, api.BattleDomainResultRequest(playerId="p2", won=True))
        self.assertFalse(resolved_dup)
        self.assertEqual(b_dup["enemies"][0]["hp"], 650)
        _, started_again, _ = store.battle_domain_start(code, api.BattleDomainStartRequest(playerId="p1", force=True))
        self.assertFalse(started_again)

    def test_one_win_one_lose_deals_25pct_boss_and_penalizes_only_loser(self):
        api = self.api
        store, code, _ = self._setup_ch6_two_player_battle(p1_hp=1000, p2_hp=800, boss_hp=2000, boss_armor=400.0)
        # Bring Boss to 1200 HP -> auto-triggers domain
        store.battle_hit(code, api.BattleHitRequest(playerId="p1", targetIndex=0, damage=1500, armorDamage=200.0))

        store.battle_domain_result(code, api.BattleDomainResultRequest(playerId="p1", won=True))
        b_res, resolved, _ = store.battle_domain_result(code, api.BattleDomainResultRequest(playerId="p2", won=False))

        self.assertTrue(resolved)
        self.assertEqual(b_res["domain"]["winnersCount"], 1)
        # 1/2 win -> Boss loses 25% of 1200 = 300 -> 900 HP
        self.assertEqual(b_res["domain"]["bossDamageApplied"], 300)
        self.assertEqual(b_res["enemies"][0]["hp"], 900)
        # P1 (winner) stays 1000 HP; P2 (loser) loses 50% of 800 -> 400 HP
        players = {p["playerId"]: p for p in b_res["players"]}
        self.assertEqual(players["p1"]["hp"], 1000)
        self.assertEqual(players["p2"]["hp"], 400)
        self.assertEqual(b_res["winner"], "")

    def test_both_lose_deals_zero_boss_recovers_armor_and_keeps_1hp_floor(self):
        api = self.api
        store, code, _ = self._setup_ch6_two_player_battle(p1_hp=1, p2_hp=600, boss_hp=2000, boss_armor=400.0)
        # Drop Boss to 1200 HP and Armor to 200
        store.battle_hit(code, api.BattleHitRequest(playerId="p1", targetIndex=0, damage=1500, armorDamage=200.0))

        store.battle_domain_result(code, api.BattleDomainResultRequest(playerId="p1", won=False))
        b_res, resolved, _ = store.battle_domain_result(code, api.BattleDomainResultRequest(playerId="p2", won=False))

        self.assertTrue(resolved)
        self.assertEqual(b_res["domain"]["winnersCount"], 0)
        self.assertEqual(b_res["domain"]["bossDamageApplied"], 0)
        self.assertEqual(b_res["enemies"][0]["hp"], 1200)
        # Boss recovers +25% maxArmor (200 + 100 = 300)
        self.assertAlmostEqual(b_res["enemies"][0]["armor"], 300.0, places=2)
        # P1 at 1 HP stays >= 1 HP (never instant-killed); P2 at 600 -> 300 HP; battle continues
        players = {p["playerId"]: p for p in b_res["players"]}
        self.assertEqual(players["p1"]["hp"], 1)
        self.assertTrue(players["p1"]["alive"])
        self.assertEqual(players["p2"]["hp"], 300)
        self.assertEqual(b_res["winner"], "")

    def test_teammate_leaving_mid_domain_unblocks_remaining_player(self):
        api = self.api
        store, code, _ = self._setup_ch6_two_player_battle(boss_hp=2000, boss_armor=400.0)
        store.battle_hit(code, api.BattleHitRequest(playerId="p1", targetIndex=0, damage=1500, armorDamage=0.0))
        # P1 finishes winning; P2 disconnects/leaves before reporting
        _, resolved_before, _ = store.battle_domain_result(code, api.BattleDomainResultRequest(playerId="p1", won=True))
        self.assertFalse(resolved_before)

        store.leave(code, "p2")
        state = store.battle_state(code)
        self.assertTrue(state["domain"]["resolved"])
        self.assertFalse(state["domain"]["active"])
        self.assertEqual(state["domain"]["winnersCount"], 1)
        self.assertEqual(state["domain"]["totalCount"], 1)
        # Remaining solo winner (1/1) gets full -50% Boss damage (1200 -> 600)
        self.assertEqual(state["enemies"][0]["hp"], 600)

    def test_coop_boss_one_player_abort_keeps_teammate_fighting_and_passes_turn(self):
        api = self.api
        store, code, _ = self._setup_ch6_two_player_battle(p1_hp=1000, p2_hp=900, boss_hp=2000, boss_armor=400.0)
        # P1 leaves mid-Boss fight -> must NOT abort match for P2!
        state, _ = store.battle_abort(code, api.BattleAbortRequest(playerId="p1", commanderName="PilotA"))
        self.assertFalse(state["aborted"])
        self.assertEqual(state["winner"], "")
        self.assertEqual(state["activeTurnPlayerId"], "p2")
        players = {p["playerId"]: p for p in state["players"]}
        self.assertTrue(players["p1"]["left"])
        self.assertFalse(players["p1"]["alive"])
        self.assertEqual(players["p2"]["hp"], 900)
        self.assertTrue(players["p2"]["alive"])

        # Only when P2 also leaves (0 players remaining) does the room abort
        state2, _ = store.battle_abort(code, api.BattleAbortRequest(playerId="p2", commanderName="PilotB"))
        self.assertTrue(state2["aborted"])

    def test_all_admin_demo_flag_true_only_for_all_admin_coop_rooms(self):
        api = self.api
        store = type(api.room_store)()
        # 2 Admin developers in Co-op Boss -> allAdminDemo == True
        r_coop = store.create(
            api.CreateRoomRequest(playerId="adm1", commanderName="Dev1", mode="CHALLENGE", stageId="CH-06"),
            is_admin=True,
        )
        self.assertTrue(r_coop["allAdminDemo"])
        r_coop, _ = store.join(
            r_coop["code"],
            api.RoomMemberPayload(playerId="adm2", commanderName="Dev2", expectedMode="CHALLENGE", expectedStageId="CH-06"),
            is_admin=True,
        )
        self.assertTrue(r_coop["allAdminDemo"])
        # Adding a non-admin player immediately disables allAdminDemo!
        r_coop, _ = store.join(
            r_coop["code"],
            api.RoomMemberPayload(playerId="user3", commanderName="Normal", expectedMode="CHALLENGE", expectedStageId="CH-06"),
            is_admin=False,
        )
        self.assertFalse(r_coop["allAdminDemo"])

        # Even 2 Admins in PvP 1v1 must NEVER enable allAdminDemo!
        r_pvp = store.create(
            api.CreateRoomRequest(playerId="adm1", commanderName="Dev1", mode="PVP ARENA", stageId="PVP_ARENA", maxPlayers=2),
            is_admin=True,
        )
        r_pvp, _ = store.join(
            r_pvp["code"],
            api.RoomMemberPayload(playerId="adm2", commanderName="Dev2", expectedMode="PVP ARENA"),
            is_admin=True,
        )
        self.assertFalse(r_pvp["allAdminDemo"])
        # PvP abort still cleanly aborts the 1v1 duel
        store.launch(r_pvp["code"], "adm1")
        pvp_abort, _ = store.battle_abort(r_pvp["code"], api.BattleAbortRequest(playerId="adm1", commanderName="Dev1"))
        self.assertTrue(pvp_abort["aborted"])

    def _setup_n_player_ch6_battle(self, count, boss_hp=2000, boss_armor=400.0):
        api = self.api
        store = type(api.room_store)()
        room = store.create(
            api.CreateRoomRequest(
                playerId="p1",
                commanderName="Pilot1",
                unitId="Unicorn",
                level=30,
                mode="CHALLENGE",
                stageId="CH-06",
                maxPlayers=4,
                serverCode="S1",
            )
        )
        code = room["code"]
        for i in range(2, count + 1):
            store.join(
                code,
                api.RoomMemberPayload(
                    playerId=f"p{i}",
                    commanderName=f"Pilot{i}",
                    unitId="Extreme",
                    level=30,
                    expectedMode="CHALLENGE",
                    expectedStageId="CH-06",
                    serverCode="S1",
                ),
            )
        store.launch(code, "p1")
        battle = None
        for i in range(1, count + 1):
            battle, _ = store.battle_init(
                code,
                api.BattleInitRequest(
                    playerId=f"p{i}",
                    commanderName=f"Pilot{i}",
                    unitId="Unicorn",
                    maxHp=1000,
                    maxArmor=200.0,
                    stageId="CH-06",
                    enemies=[api.BattleEnemyInit(index=0, name="FULL ARMOR UNICORN", maxHp=boss_hp, maxArmor=boss_armor)],
                ),
            )
        return store, code, battle

    def test_dead_and_left_pilot_excluded_so_sole_survivor_never_waits(self):
        api = self.api
        store, code, _ = self._setup_ch6_two_player_battle(boss_hp=2000, boss_armor=400.0)
        # P1 dies (hp=0) and then leaves
        store.battle_self(code, api.BattleSelfSyncRequest(playerId="p1", hp=0, maxHp=1000, armor=0.0, maxArmor=200.0))
        store.battle_abort(code, api.BattleAbortRequest(playerId="p1", commanderName="PilotA"))

        # Boss drops <= 50% HP (1300 HP) -> ONLY P2 enters Audition (totalCount == 1)
        battle, _, _ = store.battle_hit(code, api.BattleHitRequest(playerId="p2", targetIndex=0, damage=1400, armorDamage=100.0))
        self.assertTrue(battle["domain"]["active"])
        self.assertEqual(battle["domain"]["totalCount"], 1)
        self.assertEqual(battle["domain"]["participants"], ["p2"])

        # P2 submits -> resolves IMMEDIATELY as 1/1 without waiting for dead/left P1!
        b_res, resolved, _ = store.battle_domain_result(code, api.BattleDomainResultRequest(playerId="p2", won=True))
        self.assertTrue(resolved)
        self.assertTrue(b_res["domain"]["resolved"])
        self.assertFalse(b_res["domain"]["active"])
        self.assertEqual(b_res["domain"]["winnersCount"], 1)
        self.assertEqual(b_res["domain"]["bossDamageApplied"], 650)
        self.assertEqual(b_res["enemies"][0]["hp"], 650)
        self.assertEqual(b_res["enemies"][0]["armor"], 0.0)

    def test_3p_with_one_dead_runs_audition_for_2_alive_only(self):
        api = self.api
        store, code, battle = self._setup_n_player_ch6_battle(3, boss_hp=2000, boss_armor=400.0)
        # 3 players -> Boss HP scaled x1.70 = 3400
        self.assertEqual(battle["enemies"][0]["maxHp"], 3400)

        # P1 dies (without even leaving yet) -> must be excluded!
        store.battle_self(code, api.BattleSelfSyncRequest(playerId="p1", hp=0, maxHp=1000, armor=0.0, maxArmor=200.0))
        # Boss drops to 1600 HP (47% <= 50%) -> only P2 and P3 participate
        b_hit, _, _ = store.battle_hit(code, api.BattleHitRequest(playerId="p2", targetIndex=0, damage=1800, armorDamage=100.0))
        self.assertTrue(b_hit["domain"]["active"])
        self.assertEqual(b_hit["domain"]["totalCount"], 2)
        self.assertEqual(set(b_hit["domain"]["participants"]), {"p2", "p3"})

        # P2 wins, P3 loses -> 1/2 -> Boss -25% (1600 -> 1200), P3 -50% (1000 -> 500)
        _, r1, _ = store.battle_domain_result(code, api.BattleDomainResultRequest(playerId="p2", won=True))
        self.assertFalse(r1)
        b_res, r2, _ = store.battle_domain_result(code, api.BattleDomainResultRequest(playerId="p3", won=False))
        self.assertTrue(r2)
        self.assertEqual(b_res["domain"]["bossDamageApplied"], 400)
        self.assertEqual(b_res["enemies"][0]["hp"], 1200)
        players = {p["playerId"]: p for p in b_res["players"]}
        self.assertEqual(players["p1"]["hp"], 0)
        self.assertEqual(players["p2"]["hp"], 1000)
        self.assertEqual(players["p3"]["hp"], 500)

    def test_4p_prunes_dead_and_left_mid_audition_and_resolves_for_remaining(self):
        api = self.api
        store, code, battle = self._setup_n_player_ch6_battle(4, boss_hp=2000, boss_armor=400.0)
        # 4 players -> Boss HP scaled x2.05 = 4100
        self.assertEqual(battle["enemies"][0]["maxHp"], 4100)

        # Boss drops to 2000 HP (48.8% <= 50%) -> all 4 alive pilots enter
        b_hit, _, _ = store.battle_hit(code, api.BattleHitRequest(playerId="p1", targetIndex=0, damage=2100, armorDamage=100.0))
        self.assertEqual(b_hit["domain"]["totalCount"], 4)

        # P1 and P2 finish winning
        _, r1, _ = store.battle_domain_result(code, api.BattleDomainResultRequest(playerId="p1", won=True))
        _, r2, _ = store.battle_domain_result(code, api.BattleDomainResultRequest(playerId="p2", won=True))
        self.assertFalse(r1 or r2)

        # P3 dies via battle_self mid-domain, and P4 leaves via battle_abort -> remaining 2/2 already done!
        b_dead, _ = store.battle_self(code, api.BattleSelfSyncRequest(playerId="p3", hp=0, maxHp=1000, armor=0.0, maxArmor=200.0))
        self.assertTrue(b_dead["domain"]["active"])
        self.assertEqual(b_dead["domain"]["totalCount"], 3)

        b_left, _ = store.battle_abort(code, api.BattleAbortRequest(playerId="p4", commanderName="Pilot4"))
        self.assertTrue(b_left["domain"]["resolved"])
        self.assertFalse(b_left["domain"]["active"])
        self.assertEqual(b_left["domain"]["winnersCount"], 2)
        self.assertEqual(b_left["domain"]["totalCount"], 2)
        # Remaining 2/2 winners apply full -50% HP (2000 -> 1000) + Armor Break (0.0)
        self.assertEqual(b_left["enemies"][0]["hp"], 1000)
        self.assertEqual(b_left["enemies"][0]["armor"], 0.0)

    def test_2p_retry_request_accepted_exits_both_teammates_cleanly(self):
        api = self.api
        store, code, _ = self._setup_ch6_two_player_battle(p1_hp=1000, p2_hp=800, boss_hp=2000)
        store.battle_self(code, api.BattleSelfSyncRequest(playerId="p1", hp=0, maxHp=1000, armor=0.0, maxArmor=200.0))

        # Dead P1 clicks CHƠI LẠI -> prompt targets P2
        b_req, members_req = store.battle_retry_request(code, api.BattleRetryRequest(playerId="p1", commanderName="PilotA"))
        self.assertEqual(set(members_req), {"p1", "p2"})
        self.assertTrue(b_req["retryRequest"]["active"])
        self.assertEqual(b_req["retryRequest"]["requesterId"], "p1")
        self.assertEqual(b_req["retryRequest"]["pendingIds"], ["p2"])
        self.assertEqual(b_req["retryRequest"]["exitingPlayerIds"], [])

        # P2 clicks ĐỒNG Ý -> BOTH p1 and p2 exit into exitingPlayerIds AND their exact team room resets to "open"!
        b_acc, members_acc = store.battle_retry_respond(code, api.BattleRetryRespondRequest(playerId="p2", accept=True))
        self.assertEqual(set(members_acc), {"p1", "p2"})
        self.assertFalse(b_acc["retryRequest"]["active"])
        self.assertFalse(b_acc["retryRequest"]["allDeclined"])
        self.assertEqual(b_acc["retryRequest"]["exitingPlayerIds"], ["p1", "p2"])
        self.assertEqual(b_acc["retryRequest"]["returnRoomCode"], code)
        restored = store.get_room(code)
        self.assertEqual(restored["status"], "open")
        self.assertEqual([m["playerId"] for m in restored["members"]], ["p1", "p2"])
        self.assertTrue(all(m["ready"] for m in restored["members"]))
        # Restored squad room can be launched immediately for another Boss run
        relaunched, _ = store.launch(code, "p1")
        self.assertEqual(relaunched["status"], "deployed")

    def test_3p_retry_vote_partial_decline_and_accept_exits_only_agreeing_players(self):
        api = self.api
        store, code, _ = self._setup_n_player_ch6_battle(3, boss_hp=2000)
        store.battle_self(code, api.BattleSelfSyncRequest(playerId="p1", hp=0, maxHp=1000, armor=0.0, maxArmor=200.0))

        b_req, _ = store.battle_retry_request(code, api.BattleRetryRequest(playerId="p1", commanderName="Pilot1"))
        self.assertEqual(set(b_req["retryRequest"]["pendingIds"]), {"p2", "p3"})

        # P2 declines -> P1 & P3 still active, P2 stays in fight
        b_dec, _ = store.battle_retry_respond(code, api.BattleRetryRespondRequest(playerId="p2", accept=False))
        self.assertTrue(b_dec["retryRequest"]["active"])
        self.assertEqual(b_dec["retryRequest"]["declinedIds"], ["p2"])
        self.assertEqual(b_dec["retryRequest"]["exitingPlayerIds"], [])

        # P3 agrees -> P1 & P3 return together to an "open" follow-up squad room; P2 stays fighting Boss in original code!
        b_acc, members_acc = store.battle_retry_respond(code, api.BattleRetryRespondRequest(playerId="p3", accept=True))
        self.assertEqual(set(members_acc), {"p1", "p2", "p3"})
        self.assertFalse(b_acc["retryRequest"]["active"])
        self.assertFalse(b_acc["retryRequest"]["allDeclined"])
        self.assertEqual(b_acc["retryRequest"]["exitingPlayerIds"], ["p1", "p3"])
        follow_code = b_acc["retryRequest"]["returnRoomCode"]
        self.assertTrue(follow_code and follow_code != code)
        follow_room = store.get_room(follow_code)
        self.assertEqual(follow_room["status"], "open")
        self.assertEqual(follow_room["mode"], "CHALLENGE")
        self.assertEqual(follow_room["stageId"], "CH-6")
        self.assertEqual([m["playerId"] for m in follow_room["members"]], ["p1", "p3"])
        self.assertEqual([m["playerId"] for m in store.get_room(code)["members"]], ["p2"])
        self.assertEqual(b_acc["activeTurnPlayerId"], "p2")
        self.assertEqual(b_acc["winner"], "")

    def test_2p_retry_request_all_declined_sets_flag_and_keeps_survivor(self):
        api = self.api
        store, code, _ = self._setup_ch6_two_player_battle(p1_hp=1000, p2_hp=800, boss_hp=2000)
        store.battle_self(code, api.BattleSelfSyncRequest(playerId="p1", hp=0, maxHp=1000, armor=0.0, maxArmor=200.0))

        store.battle_retry_request(code, api.BattleRetryRequest(playerId="p1", commanderName="PilotA"))
        b_dec, _ = store.battle_retry_respond(code, api.BattleRetryRespondRequest(playerId="p2", accept=False))
        self.assertFalse(b_dec["retryRequest"]["active"])
        self.assertTrue(b_dec["retryRequest"]["allDeclined"])
        self.assertEqual(b_dec["retryRequest"]["declinedIds"], ["p2"])
        self.assertEqual(b_dec["retryRequest"]["exitingPlayerIds"], [])
        self.assertEqual([m["playerId"] for m in store.get_room(code)["members"]], ["p1", "p2"])

    def test_retry_vote_routes_enforce_owner_and_membership(self):
        from fastapi.testclient import TestClient

        api = self.api
        client = TestClient(api.app)
        store, code, _ = self._setup_ch6_two_player_battle(p1_hp=1000, p2_hp=800, boss_hp=2000)
        orig_store = api.room_store
        api.room_store = store
        try:
            # Unauthenticated request must fail (401/403)
            unauth = client.post(
                f"/api/rooms/{code}/battle/retry/request",
                json={"playerId": "p1", "commanderName": "PilotA"},
            )
            self.assertIn(unauth.status_code, (401, 403))

            # Non-member authenticated token must be rejected with 403 ROOM_NOT_MEMBER
            issue_fn = api._extract_bearer.__globals__["issue_token"]
            tok_outsider = issue_fn("outsider", "Outsider")
            forbidden = client.post(
                f"/api/rooms/{code}/battle/retry/request",
                headers={"Authorization": f"Bearer {tok_outsider}"},
                json={"playerId": "outsider", "commanderName": "Outsider"},
            )
            self.assertEqual(forbidden.status_code, 403)
            self.assertEqual(forbidden.json()["detail"], "ROOM_NOT_MEMBER")

            # Authenticated member p1 request + member p2 respond works over HTTP
            tok_p1 = issue_fn("p1", "PilotA")
            tok_p2 = issue_fn("p2", "PilotB")
            r_req = client.post(
                f"/api/rooms/{code}/battle/retry/request",
                headers={"Authorization": f"Bearer {tok_p1}"},
                json={"playerId": "p1", "commanderName": "PilotA"},
            )
            self.assertEqual(r_req.status_code, 200)
            self.assertTrue(r_req.json()["battle"]["retryRequest"]["active"])

            r_acc = client.post(
                f"/api/rooms/{code}/battle/retry/respond",
                headers={"Authorization": f"Bearer {tok_p2}"},
                json={"playerId": "p2", "accept": True},
            )
            self.assertEqual(r_acc.status_code, 200)
            self.assertEqual(r_acc.json()["battle"]["retryRequest"]["exitingPlayerIds"], ["p1", "p2"])
        finally:
            api.room_store = orig_store

    def _setup_pvp_battle(self, stage_id="PVP_MAP_4"):
        api = self.api
        store = type(api.room_store)()
        room = store.create(
            api.CreateRoomRequest(
                playerId="p1",
                commanderName="PilotA",
                unitId="Unicorn",
                level=20,
                mode="PVP ARENA",
                stageId=stage_id,
                maxPlayers=2,
                serverCode="S1",
            )
        )
        code = room["code"]
        self.assertEqual(room["stageId"], stage_id)
        store.join(
            code,
            api.RoomMemberPayload(
                playerId="p2",
                commanderName="PilotB",
                unitId="StrikeRouge",
                level=20,
                expectedMode="PVP ARENA",
                serverCode="S1",
            ),
        )
        store.launch(code, "p1")
        for pid, name in (("p1", "PilotA"), ("p2", "PilotB")):
            store.battle_init(
                code,
                api.BattleInitRequest(
                    playerId=pid,
                    commanderName=name,
                    unitId="Unicorn",
                    maxHp=1000,
                    maxArmor=200.0,
                    stageId="",
                ),
            )
        return store, code

    def test_pvp_abort_rules_leaver_defeat_and_stayer_victory(self):
        api = self.api
        store, code = self._setup_pvp_battle(stage_id="PVP_MAP_4")
        state, members = store.battle_abort(code, api.BattleAbortRequest(playerId="p1", commanderName="PilotA"))
        self.assertEqual(set(members), {"p1", "p2"})
        self.assertTrue(state["aborted"])
        self.assertEqual(state["forfeitPlayerId"], "p1")
        self.assertEqual(state["winner"], "PVP:p2")
        self.assertEqual(state["winnerName"], "PilotB")
        players = {p["playerId"]: p for p in state["players"]}
        self.assertEqual(players["p1"]["hp"], 0)
        self.assertFalse(players["p1"]["alive"])
        self.assertTrue(players["p1"]["left"])
        self.assertTrue(players["p2"]["alive"])

        # Subsequent self sync never clears forfeit winner
        state_after, _ = store.battle_self(code, api.BattleSelfSyncRequest(playerId="p2", hp=1000, maxHp=1000, armor=200.0, maxArmor=200.0))
        self.assertEqual(state_after["winner"], "PVP:p2")

    def test_pvp_ko_then_abort_preserves_original_ko_winner(self):
        api = self.api
        store, code = self._setup_pvp_battle(stage_id="PVP_MAP_2")
        store.battle_self(code, api.BattleSelfSyncRequest(playerId="p2", hp=0, maxHp=1000, armor=0.0, maxArmor=200.0))
        state_abort, _ = store.battle_abort(code, api.BattleAbortRequest(playerId="p1", commanderName="PilotA"))
        self.assertEqual(state_abort["winner"], "PVP:p1")
        self.assertEqual(state_abort["forfeitPlayerId"], "")
        self.assertTrue(state_abort["aborted"])

    def test_pvp_leave_mid_match_also_awards_forfeit_victory(self):
        store, code = self._setup_pvp_battle(stage_id="PVP_MAP_6")
        raw_room = store.rooms[code]
        _, affected = store.leave(code, "p2")
        self.assertEqual(set(affected), {"p1", "p2"})
        b = raw_room["battle"]
        self.assertEqual(b["winner"], "PVP:p1")
        self.assertEqual(b["forfeitPlayerId"], "p2")
        self.assertTrue(b["aborted"])

    def test_coop_dead_spectator_gets_aborted_and_squad_defeat_when_survivor_aborts(self):
        api = self.api
        store, code, _ = self._setup_ch6_two_player_battle(p1_hp=1000, p2_hp=800, boss_hp=2000)
        # P1 dies and spectates P2
        store.battle_self(code, api.BattleSelfSyncRequest(playerId="p1", hp=0, maxHp=1000, armor=0.0, maxArmor=200.0))

        # Surviving P2 leaves/aborts -> zero alive teammates remain, so P1 receives aborted + SQUAD_DEFEAT!
        state_abort, members = store.battle_abort(code, api.BattleAbortRequest(playerId="p2", commanderName="PilotB"))
        self.assertEqual(set(members), {"p1", "p2"})
        self.assertTrue(state_abort["aborted"])
        self.assertEqual(state_abort["winner"], "SQUAD_DEFEAT")
        self.assertEqual(state_abort["abortedBy"], "PilotB")

    def test_coop_dead_spectator_preserves_squad_victory_when_survivor_wins_and_leaves(self):
        api = self.api
        store, code, _ = self._setup_ch6_two_player_battle(p1_hp=1000, p2_hp=800, boss_hp=1000)
        # P1 dies, P2 finishes Boss -> SQUAD_VICTORY
        store.battle_self(code, api.BattleSelfSyncRequest(playerId="p1", hp=0, maxHp=1000, armor=0.0, maxArmor=200.0))
        b_win, _, _ = store.battle_hit(code, api.BattleHitRequest(playerId="p2", targetIndex=0, damage=1500, armorDamage=200.0))
        self.assertEqual(b_win["winner"], "SQUAD_VICTORY")

        # P2 clicks Về Sảnh first -> SQUAD_VICTORY must remain intact (aborted == False) for dead P1!
        state_after, _ = store.battle_abort(code, api.BattleAbortRequest(playerId="p2", commanderName="PilotB"))
        self.assertEqual(state_after["winner"], "SQUAD_VICTORY")
        self.assertFalse(state_after["aborted"])


if __name__ == "__main__":
    unittest.main()
