"""
Headless Turn-Based Battle Simulator for AR_Transformer_Gundam.
Replicates exact combat rules from TurnBattleManager.cs, BattleTuning.asset, and CampaignDefinition.cs,
extended with the 6-action tactical Bot AI space and 4 diverse simulated Player archetypes.
"""
from __future__ import annotations

import math
import random
import time
from dataclasses import dataclass, field
from typing import Dict, List, Optional, Tuple

import numpy as np

# Exact 6 Bot tactical actions (shared with Unity BotTacticalAction enum)
ACTION_QUICK_STRIKE = 0
ACTION_HEAVY_COMBO = 1
ACTION_DELAYED_FEINT = 2
ACTION_GUARD_BREAK = 3
ACTION_TACTICAL_GUARD = 4
ACTION_SQUAD_OVERDRIVE = 5
NUM_ACTIONS = 6

ACTION_NAMES = [
    "QuickStrike",
    "HeavyCombo",
    "DelayedFeint",
    "GuardBreakShot",
    "TacticalGuard",
    "SquadOverdrive",
]

# Campaign 6 regions matching CampaignDefinition.asset
REGION_DIFFICULTIES = [1.00, 1.04, 1.08, 1.12, 1.16, 1.20]
REGION_NAMES = [
    "street-city",
    "warehouse-sector09",
    "desert-outpost",
    "sunken-harbor",
    "volcanic-caldera",
    "orbital-frontier",
]

STATE_DIM = 32
HISTORY_LEN = 6
HISTORY_DIM = 6


def temperature_for_level(level_global: int, t_max: float = 2.0, t_min: float = 0.15, lam: float = 0.10) -> float:
    lvl = max(1, min(30, int(level_global)))
    return t_min + (t_max - t_min) * math.exp(-lam * (lvl - 1))


def opponent_awareness_alpha(level_global: int) -> float:
    return max(0.0, min(1.0, (float(level_global) - 10.0) / 15.0))


def mcts_sims_for_level(level_global: int) -> int:
    lvl = max(1, min(30, int(level_global)))
    if lvl <= 5:
        return 0
    if lvl <= 10:
        return 10
    if lvl <= 15:
        return 25
    if lvl <= 20:
        return 50
    if lvl <= 25:
        return 90
    return 160


@dataclass
class PlayerProfile:
    name: str
    base_dodge: float
    combo_dodge_penalty: float
    early_press_rate: float
    late_press_rate: float
    guard_prob: float
    low_hp_guard_prob: float
    skill_prob: float
    ult_prob: float


PLAYER_ARCHETYPES: List[PlayerProfile] = [
    PlayerProfile(
        name="CasualPlayer",
        base_dodge=0.25,
        combo_dodge_penalty=0.05,
        early_press_rate=0.22,
        late_press_rate=0.35,
        guard_prob=0.12,
        low_hp_guard_prob=0.30,
        skill_prob=0.75,
        ult_prob=0.90,
    ),
    PlayerProfile(
        name="AggressivePlayer",
        base_dodge=0.42,
        combo_dodge_penalty=0.08,
        early_press_rate=0.48,
        late_press_rate=0.18,
        guard_prob=0.04,
        low_hp_guard_prob=0.10,
        skill_prob=0.98,
        ult_prob=1.00,
    ),
    PlayerProfile(
        name="GuardHeavyPlayer",
        base_dodge=0.34,
        combo_dodge_penalty=0.06,
        early_press_rate=0.25,
        late_press_rate=0.22,
        guard_prob=0.45,
        low_hp_guard_prob=0.68,
        skill_prob=0.85,
        ult_prob=0.95,
    ),
    PlayerProfile(
        name="DodgeMasterPlayer",
        base_dodge=0.70,
        combo_dodge_penalty=0.12,
        early_press_rate=0.58,  # Fast trigger finger -> vulnerable to DelayedFeint!
        late_press_rate=0.08,
        guard_prob=0.18,
        low_hp_guard_prob=0.38,
        skill_prob=0.95,
        ult_prob=1.00,
    ),
]


@dataclass
class EnemyUnit:
    slot: int
    max_hp: float
    hp: float
    dmg_mult: float
    is_boss: bool = False
    cooldowns: List[int] = field(default_factory=lambda: [0] * NUM_ACTIONS)
    tactical_guard: bool = False
    overdrive_buff: bool = False
    last_action: int = -1
    repeat_count: int = 0

    @property
    def alive(self) -> bool:
        return self.hp > 0.0

    def clone(self) -> "EnemyUnit":
        return EnemyUnit(
            slot=self.slot,
            max_hp=self.max_hp,
            hp=self.hp,
            dmg_mult=self.dmg_mult,
            is_boss=self.is_boss,
            cooldowns=list(self.cooldowns),
            tactical_guard=self.tactical_guard,
            overdrive_buff=self.overdrive_buff,
            last_action=self.last_action,
            repeat_count=self.repeat_count,
        )


class GundamBattleSim:
    """
    Fast turn-based combat simulator matching TurnBattleManager.cs & CampaignDefinition.cs.
    One step() corresponds to ONE acting enemy taking a tactical action, followed by
    remaining enemies or the player's next turn until the next enemy decision (or terminal).
    """

    PLAYER_MAX_HP = 1000.0
    ENEMY_BASE_HP = 600.0
    PLAYER_ATTACK_DMG = 100.0
    PLAYER_ATTACK_ULT = 25.0
    PLAYER_SKILL_DMG = 180.0
    PLAYER_SKILL_ULT = 20.0
    PLAYER_SKILL_CD = 2  # Ready every 3 turns (PlayerTurn >= SkillReadyTurn)
    PLAYER_ULT_DMG = 360.0  # 120 + 4 * 60 AOE
    DODGE_ULT_GAIN = 15.0
    DAMAGED_ULT_GAIN = 10.0
    GUARD_MULT = 0.50

    def __init__(self, seed: int = 42):
        self.rng = random.Random(seed)
        self.level_global: int = 1
        self.region_idx: int = 0
        self.local_level: int = 1
        self.region_diff: float = 1.0
        self.progressive: bool = True
        self.easy_dodge: bool = False
        self.profile: PlayerProfile = PLAYER_ARCHETYPES[0]

        self.player_hp: float = self.PLAYER_MAX_HP
        self.ultimate: float = 0.0
        self.player_guarding: bool = False
        self.player_turn: int = 1
        self.skill_ready_turn: int = 1
        self.enemies: List[EnemyUnit] = []
        self.enemy_cursor: int = 0
        self.done: bool = False
        self.bot_won: bool = False

        # Telemetry & history matching BattleHitRecord
        self.recent_dodges: List[float] = []
        self.recent_early: List[float] = []
        self.recent_late: List[float] = []
        self.guard_turns: int = 0
        self.skill_turns: int = 0
        self.opp_history: np.ndarray = np.zeros((HISTORY_LEN, HISTORY_DIM), dtype=np.float32)

        # Episode analytics for evaluation charts
        self.metrics: Dict[str, float] = {}

    def clone(self) -> "GundamBattleSim":
        c = GundamBattleSim(seed=self.rng.randint(0, 10_000_000))
        c.level_global = self.level_global
        c.region_idx = self.region_idx
        c.local_level = self.local_level
        c.region_diff = self.region_diff
        c.progressive = self.progressive
        c.easy_dodge = self.easy_dodge
        c.profile = self.profile
        c.player_hp = self.player_hp
        c.ultimate = self.ultimate
        c.player_guarding = self.player_guarding
        c.player_turn = self.player_turn
        c.skill_ready_turn = self.skill_ready_turn
        c.enemies = [e.clone() for e in self.enemies]
        c.enemy_cursor = self.enemy_cursor
        c.done = self.done
        c.bot_won = self.bot_won
        c.recent_dodges = list(self.recent_dodges)
        c.recent_early = list(self.recent_early)
        c.recent_late = list(self.recent_late)
        c.guard_turns = self.guard_turns
        c.skill_turns = self.skill_turns
        c.opp_history = self.opp_history.copy()
        c.metrics = dict(self.metrics)
        return c

    def reset(
        self,
        level_global: Optional[int] = None,
        profile: Optional[PlayerProfile] = None,
        progressive: bool = True,
    ) -> Tuple[np.ndarray, np.ndarray, np.ndarray]:
        self.level_global = level_global if level_global is not None else self.rng.randint(1, 30)
        self.level_global = max(1, min(30, self.level_global))
        self.region_idx = (self.level_global - 1) // 5
        self.local_level = ((self.level_global - 1) % 5) + 1
        self.region_diff = REGION_DIFFICULTIES[self.region_idx]
        self.progressive = progressive
        self.profile = profile if profile is not None else self.rng.choice(PLAYER_ARCHETYPES)

        self.player_hp = self.PLAYER_MAX_HP
        self.ultimate = 0.0
        self.player_guarding = False
        self.player_turn = 1
        self.skill_ready_turn = 1
        self.done = False
        self.bot_won = False

        # Exact CampaignMission EnemyCount / Health / Damage formulas
        if not progressive:
            enemy_count = 1
        else:
            enemy_count = 1 if self.local_level < 3 else (2 if self.local_level == 3 else 3)

        hp_table = [0.85, 1.10, 0.75, 0.75]
        dmg_table = [0.75, 0.90, 0.70, 0.75]

        self.enemies = []
        for i in range(enemy_count):
            if not progressive:
                h_mult, d_mult = 1.0, 1.0
                is_boss = False
            elif self.local_level == 5:
                h_mult = (1.40 if i == 0 else 0.55) * self.region_diff
                d_mult = (1.00 if i == 0 else 0.60) * self.region_diff
                is_boss = i == 0
            else:
                h_mult = hp_table[self.local_level - 1] * self.region_diff
                d_mult = dmg_table[self.local_level - 1] * self.region_diff
                is_boss = False
            max_hp = self.ENEMY_BASE_HP * h_mult
            self.enemies.append(EnemyUnit(slot=i, max_hp=max_hp, hp=max_hp, dmg_mult=d_mult, is_boss=is_boss))

        self.recent_dodges.clear()
        self.recent_early.clear()
        self.recent_late.clear()
        self.guard_turns = 0
        self.skill_turns = 0
        self.opp_history.fill(0.0)
        self.metrics = {
            "guard_opportunities": 0.0,
            "guard_breaks": 0.0,
            "ult_threats": 0.0,
            "tactical_guards_vs_ult": 0.0,
            "feint_uses": 0.0,
            "feint_hits": 0.0,
            "overdrive_uses": 0.0,
            "total_bot_actions": 0.0,
            "total_bot_dmg": 0.0,
            "total_player_dmg": 0.0,
            "dodges_suffered": 0.0,
        }

        # Player always acts first on Turn 1 (matching TurnBattleManager.Restart)
        self._execute_player_turn()
        self.enemy_cursor = 0
        self._advance_to_living_enemy()
        return self.get_observation()

    def _living_enemies(self) -> List[EnemyUnit]:
        return [e for e in self.enemies if e.alive]

    def _advance_to_living_enemy(self) -> None:
        while self.enemy_cursor < len(self.enemies) and not self.enemies[self.enemy_cursor].alive:
            self.enemy_cursor += 1

    def active_enemy(self) -> Optional[EnemyUnit]:
        if self.done or self.enemy_cursor >= len(self.enemies):
            return None
        e = self.enemies[self.enemy_cursor]
        return e if e.alive else None

    def _choose_player_action(self) -> int:
        """0=Attack, 1=Skill, 2=Guard, 3=EarthPrison"""
        p = self.profile
        living = self._living_enemies()
        if not living:
            return 0
        if self.ultimate >= 100.0 and self.rng.random() < p.ult_prob:
            return 3
        guard_p = p.low_hp_guard_prob if self.player_hp < 0.45 * self.PLAYER_MAX_HP else p.guard_prob
        if len(living) >= 2:
            guard_p = min(0.75, guard_p + 0.08)
        if self.rng.random() < guard_p:
            return 2
        if self.player_turn >= self.skill_ready_turn and self.rng.random() < p.skill_prob:
            return 1
        return 0

    def _execute_player_turn(self) -> float:
        """Returns damage dealt by player to enemy squad this turn."""
        living = self._living_enemies()
        if not living or self.player_hp <= 0.0:
            self.done = True
            self.bot_won = self.player_hp <= 0.0
            return 0.0

        self.player_guarding = False
        action = self._choose_player_action()
        total_dmg = 0.0

        # Focus lowest HP enemy (smart targeting)
        target = min(living, key=lambda e: e.hp)

        if action == 2:  # Guard
            self.player_guarding = True
            self.guard_turns += 1
        elif action == 3:  # EarthPrison AOE
            self.ultimate = 0.0
            for e in living:
                mult = 0.50 if e.tactical_guard else 1.0
                dmg = min(e.hp, self.PLAYER_ULT_DMG * mult)
                e.hp = max(0.0, e.hp - dmg)
                total_dmg += dmg
        elif action == 1:  # Skill
            self.skill_ready_turn = self.player_turn + self.PLAYER_SKILL_CD + 1
            self.skill_turns += 1
            mult = 0.50 if target.tactical_guard else 1.0
            dmg = min(target.hp, self.PLAYER_SKILL_DMG * mult)
            target.hp = max(0.0, target.hp - dmg)
            total_dmg += dmg
            if dmg > 0.0:
                self.ultimate = min(100.0, self.ultimate + self.PLAYER_SKILL_ULT)
        else:  # Basic Attack
            mult = 0.50 if target.tactical_guard else 1.0
            dmg = min(target.hp, self.PLAYER_ATTACK_DMG * mult)
            target.hp = max(0.0, target.hp - dmg)
            total_dmg += dmg
            if dmg > 0.0:
                self.ultimate = min(100.0, self.ultimate + self.PLAYER_ATTACK_ULT)

        # Tactical guard expires after defending the player's turn
        for e in self.enemies:
            e.tactical_guard = False

        self.metrics["total_player_dmg"] += total_dmg

        # Push player action into rolling history (dodge stats filled after enemy phase)
        self.opp_history[:-1] = self.opp_history[1:]
        self.opp_history[-1] = np.array(
            [
                1.0 if action == 0 else 0.0,
                1.0 if action == 1 else 0.0,
                1.0 if action == 2 else 0.0,
                1.0 if action == 3 else 0.0,
                self._recent_avg(self.recent_dodges),
                self._recent_avg(self.recent_early),
            ],
            dtype=np.float32,
        )

        if not self._living_enemies():
            self.done = True
            self.bot_won = False
        return total_dmg

    def get_action_mask(self, enemy: Optional[EnemyUnit] = None) -> np.ndarray:
        mask = np.zeros(NUM_ACTIONS, dtype=np.float32)
        if enemy is None:
            enemy = self.active_enemy()
        if enemy is None:
            mask[ACTION_QUICK_STRIKE] = 1.0
            return mask

        mask[ACTION_QUICK_STRIKE] = 1.0
        # HeavyCombo: unlocked from level >= 2 (or non-preview)
        combos_enabled = (not self.progressive) or (self.local_level >= 2) or (self.level_global >= 2)
        if combos_enabled and enemy.cooldowns[ACTION_HEAVY_COMBO] == 0:
            mask[ACTION_HEAVY_COMBO] = 1.0
        # GuardBreakShot: Region 2+ (Level 6+)
        if self.level_global >= 6 and enemy.cooldowns[ACTION_GUARD_BREAK] == 0:
            mask[ACTION_GUARD_BREAK] = 1.0
        # DelayedFeint & TacticalGuard: Region 3+ (Level 11+)
        if self.level_global >= 11 and enemy.cooldowns[ACTION_DELAYED_FEINT] == 0:
            mask[ACTION_DELAYED_FEINT] = 1.0
        if self.level_global >= 11 and enemy.cooldowns[ACTION_TACTICAL_GUARD] == 0:
            mask[ACTION_TACTICAL_GUARD] = 1.0
        # SquadOverdrive: Region 5+ (Level 21+) or Boss, when squad synergy or boss exists
        living_cnt = len(self._living_enemies())
        if (self.level_global >= 21 or enemy.is_boss) and (living_cnt >= 2 or enemy.is_boss) and enemy.cooldowns[ACTION_SQUAD_OVERDRIVE] == 0:
            mask[ACTION_SQUAD_OVERDRIVE] = 1.0
        return mask

    @staticmethod
    def _recent_avg(buf: List[float], k: int = 5) -> float:
        if not buf:
            return 0.0
        sub = buf[-k:]
        return sum(sub) / float(len(sub))

    def get_observation(self) -> Tuple[np.ndarray, np.ndarray, np.ndarray]:
        state = np.zeros(STATE_DIM, dtype=np.float32)
        enemy = self.active_enemy()
        mask = self.get_action_mask(enemy)

        # 1. Player stats [0..5]
        skill_wait = max(0, self.skill_ready_turn - self.player_turn)
        state[0] = self.player_hp / self.PLAYER_MAX_HP
        state[1] = self.ultimate / 100.0
        state[2] = 1.0 if self.player_guarding else 0.0
        state[3] = 1.0 if skill_wait == 0 else 0.0
        state[4] = min(1.0, skill_wait / 3.0)
        state[5] = 1.0 if self.easy_dodge else 0.0

        # 2. Self & squad [6..14]
        living = self._living_enemies()
        if enemy is not None:
            allies = [e for e in self.enemies if e.slot != enemy.slot]
            state[6] = enemy.hp / max(1.0, enemy.max_hp)
            state[7] = enemy.slot / 2.0
            state[8] = min(1.0, enemy.cooldowns[ACTION_HEAVY_COMBO] / 3.0)
            state[9] = min(1.0, enemy.cooldowns[ACTION_TACTICAL_GUARD] / 3.0)
            state[10] = (allies[0].hp / max(1.0, allies[0].max_hp)) if len(allies) > 0 and allies[0].alive else 0.0
            state[11] = (allies[1].hp / max(1.0, allies[1].max_hp)) if len(allies) > 1 and allies[1].alive else 0.0
            state[13] = 1.0 if enemy.is_boss else 0.0
        state[12] = len(living) / 3.0
        state[14] = min(1.0, self.player_turn / 20.0)

        # 3. Player habit telemetry [15..20]
        turns = max(1, self.player_turn)
        state[15] = self._recent_avg(self.recent_dodges)
        state[16] = self._recent_avg(self.recent_early)
        state[17] = self._recent_avg(self.recent_late)
        state[18] = min(1.0, self.guard_turns / float(turns))
        state[19] = min(1.0, self.skill_turns / float(turns))
        state[20] = 1.0 if self.ultimate >= 100.0 else max(0.0, min(1.0, (self.ultimate - 70.0) / 30.0))

        # 4. Map & level conditioning [21..31]
        state[21] = self.level_global / 30.0
        state[22] = max(0.0, min(1.0, (self.region_diff - 1.0) / 0.25))
        state[23] = 1.0 if self.progressive else 0.0
        state[24 + self.region_idx] = 1.0
        state[30] = 1.0 if self.region_idx == 5 else 0.0  # Orbital Frontier zero-gravity
        has_ally_after = enemy is not None and any(e.alive and e.slot > enemy.slot for e in self.enemies)
        state[31] = 1.0 if (len(living) >= 2 and has_ally_after) else 0.0

        return state, self.opp_history.copy(), mask

    def _simulate_dodge(self, action: int) -> Tuple[bool, bool, bool]:
        """Returns (dodged, pressed_early, pressed_late)."""
        p = self.profile
        dodge_p = p.base_dodge + (0.12 if self.easy_dodge else 0.0)
        if action == ACTION_HEAVY_COMBO:
            dodge_p = max(0.05, dodge_p - p.combo_dodge_penalty)
        elif action == ACTION_DELAYED_FEINT:
            # Delayed timing punishes players with high early_press_rate!
            dodge_p = max(0.05, dodge_p * (1.0 - 0.72 * p.early_press_rate))
        elif action == ACTION_GUARD_BREAK:
            dodge_p = max(0.05, dodge_p - 0.04)

        if self.rng.random() < dodge_p:
            return True, False, False

        # Missed dodge: check early vs late
        early_p = p.early_press_rate + (0.25 if action == ACTION_DELAYED_FEINT else 0.0)
        denom = max(0.01, early_p + p.late_press_rate)
        if self.rng.random() < (early_p / denom):
            return False, True, False
        return False, False, True

    def step(self, action: int) -> Tuple[Tuple[np.ndarray, np.ndarray, np.ndarray], float, bool, Dict]:
        if self.done:
            return self.get_observation(), 0.0, True, {}

        enemy = self.active_enemy()
        if enemy is None:
            self.done = True
            return self.get_observation(), 0.0, True, {}

        mask = self.get_action_mask(enemy)
        if action < 0 or action >= NUM_ACTIONS or mask[action] < 0.5:
            action = ACTION_QUICK_STRIKE

        # Track analytics opportunities
        self.metrics["total_bot_actions"] += 1.0
        if self.player_guarding:
            self.metrics["guard_opportunities"] += 1.0
        ult_threat = self.ultimate >= 85.0 or (self.player_turn + 1 >= self.skill_ready_turn and self.ultimate >= 75.0)
        if ult_threat:
            self.metrics["ult_threats"] += 1.0

        # Tick cooldowns before applying new action cooldown
        for k in range(NUM_ACTIONS):
            if enemy.cooldowns[k] > 0:
                enemy.cooldowns[k] -= 1

        # Anti-spam tracking
        if action == enemy.last_action:
            enemy.repeat_count += 1
        else:
            enemy.last_action = action
            enemy.repeat_count = 1

        reward = 0.0
        if enemy.repeat_count >= 3:
            reward -= 0.10

        buff = 1.25 if enemy.overdrive_buff else 1.0
        enemy.overdrive_buff = False
        dmg_mult = enemy.dmg_mult * buff

        dealt_total = 0.0
        any_dodge = False
        any_dmg = False

        if action == ACTION_TACTICAL_GUARD:
            enemy.tactical_guard = True
            enemy.cooldowns[ACTION_TACTICAL_GUARD] = 3
            if ult_threat:
                reward += 0.30
                self.metrics["tactical_guards_vs_ult"] += 1.0
            elif self.player_turn + 1 >= self.skill_ready_turn:
                reward += 0.10
            else:
                reward -= 0.06  # Discourage useless guarding when no threat
        elif action == ACTION_SQUAD_OVERDRIVE:
            enemy.cooldowns[ACTION_SQUAD_OVERDRIVE] = 3
            self.metrics["overdrive_uses"] += 1.0
            buffed = 0
            for other in self.enemies:
                if other.alive and (other.slot > enemy.slot or other.slot == enemy.slot):
                    if other.slot != enemy.slot:
                        other.overdrive_buff = True
                        buffed += 1
            if buffed == 0:
                enemy.overdrive_buff = True
            else:
                reward += 0.14 * buffed
            # Also fires a quick 45-dmg pressure beam
            dodged, early, late = self._simulate_dodge(ACTION_QUICK_STRIKE)
            self._record_dodge(dodged, early, late)
            if dodged:
                any_dodge = True
            else:
                g_mult = self.GUARD_MULT if self.player_guarding else 1.0
                dealt = min(self.player_hp, 45.0 * dmg_mult * g_mult)
                self.player_hp = max(0.0, self.player_hp - dealt)
                dealt_total += dealt
                any_dmg = dealt > 0.0
        else:
            # Offensive actions: 0=QuickStrike, 1=HeavyCombo, 2=DelayedFeint, 3=GuardBreakShot
            if action == ACTION_QUICK_STRIKE:
                hits = [80.0]
            elif action == ACTION_HEAVY_COMBO:
                hits = [55.0, 55.0]
                enemy.cooldowns[ACTION_HEAVY_COMBO] = 2
            elif action == ACTION_DELAYED_FEINT:
                hits = [88.0]
                enemy.cooldowns[ACTION_DELAYED_FEINT] = 2
                self.metrics["feint_uses"] += 1.0
            else:  # ACTION_GUARD_BREAK
                enemy.cooldowns[ACTION_GUARD_BREAK] = 2
                hits = [120.0 if self.player_guarding else 52.0]

            for base_dmg in hits:
                if self.player_hp <= 0.0:
                    break
                dodged, early, late = self._simulate_dodge(action)
                self._record_dodge(dodged, early, late)
                if dodged:
                    any_dodge = True
                    self.metrics["dodges_suffered"] += 1.0
                else:
                    # GuardBreakShot pierces Guard completely!
                    g_mult = 1.0 if action == ACTION_GUARD_BREAK else (self.GUARD_MULT if self.player_guarding else 1.0)
                    dealt = min(self.player_hp, base_dmg * dmg_mult * g_mult)
                    self.player_hp = max(0.0, self.player_hp - dealt)
                    dealt_total += dealt
                    any_dmg = any_dmg or (dealt > 0.0)

            if action == ACTION_GUARD_BREAK:
                if self.player_guarding and any_dmg:
                    reward += 0.28
                    self.metrics["guard_breaks"] += 1.0
                elif not self.player_guarding:
                    reward -= 0.06  # Wasteful against unguarded player
            elif action == ACTION_DELAYED_FEINT and any_dmg:
                reward += 0.22
                self.metrics["feint_hits"] += 1.0

        self.metrics["total_bot_dmg"] += dealt_total

        # Exact TurnBattleManager.CompleteAction Ultimate gain rule
        if any_dodge:
            self.ultimate = min(100.0, self.ultimate + self.DODGE_ULT_GAIN)
            reward -= 0.15
        elif any_dmg:
            self.ultimate = min(100.0, self.ultimate + self.DAMAGED_ULT_GAIN)

        # Update latest opp_history dodge/early telemetry
        self.opp_history[-1, 4] = self._recent_avg(self.recent_dodges)
        self.opp_history[-1, 5] = self._recent_avg(self.recent_early)

        reward += 1.15 * (dealt_total / self.PLAYER_MAX_HP)

        # Check player defeat
        if self.player_hp <= 0.0:
            self.done = True
            self.bot_won = True
            reward += 2.0
            return self.get_observation(), reward, True, {"bot_won": True}

        # Advance to next enemy in same enemy phase, or execute next player turn
        self.enemy_cursor += 1
        self._advance_to_living_enemy()

        if self.enemy_cursor >= len(self.enemies):
            self.player_guarding = False
            self.player_turn += 1
            if self.player_turn > 35:  # Turn safety cap
                self.done = True
                self.bot_won = False
                reward -= 1.0
                return self.get_observation(), reward, True, {"bot_won": False}

            team_max_hp = sum(e.max_hp for e in self.enemies)
            player_dmg = self._execute_player_turn()
            reward -= 0.65 * (player_dmg / max(1.0, team_max_hp))

            if self.done:
                reward += 2.0 if self.bot_won else -2.0
                return self.get_observation(), reward, True, {"bot_won": self.bot_won}

            self.enemy_cursor = 0
            self._advance_to_living_enemy()

        return self.get_observation(), reward, self.done, {}

    def _record_dodge(self, dodged: bool, early: bool, late: bool) -> None:
        self.recent_dodges.append(1.0 if dodged else 0.0)
        self.recent_early.append(1.0 if early else 0.0)
        self.recent_late.append(1.0 if late else 0.0)
        if len(self.recent_dodges) > 12:
            self.recent_dodges.pop(0)
            self.recent_early.pop(0)
            self.recent_late.pop(0)


# ==============================================================================
# BASELINE POLICIES (for head-to-head benchmarking)
# ==============================================================================
class RuleBasedModuloPolicy:
    """Exact original TurnBattleManager.cs lines 321-322 logic."""

    name = "RuleBasedModulo"

    def choose(self, sim: GundamBattleSim) -> int:
        enemy = sim.active_enemy()
        mask = sim.get_action_mask(enemy)
        if enemy is None:
            return ACTION_QUICK_STRIKE
        combo = mask[ACTION_HEAVY_COMBO] > 0.5 and sim.player_turn >= 2 and ((sim.player_turn + enemy.slot) % 2 == 0)
        return ACTION_HEAVY_COMBO if combo else ACTION_QUICK_STRIKE


class HeuristicGreedyPolicy:
    """1-step myopic expected immediate damage maximizer (with optional epsilon-greedy)."""

    name = "HeuristicGreedy"

    def __init__(self, use_epsilon: bool = False):
        self.use_epsilon = use_epsilon

    def choose(self, sim: GundamBattleSim) -> int:
        enemy = sim.active_enemy()
        mask = sim.get_action_mask(enemy)
        valid = [a for a in range(NUM_ACTIONS) if mask[a] > 0.5]
        if not valid or enemy is None:
            return ACTION_QUICK_STRIKE

        if self.use_epsilon:
            eps = max(0.02, 0.45 * (1.0 - (sim.level_global - 1) / 29.0))
            if sim.rng.random() < eps:
                return sim.rng.choice(valid)

        # Myopic 1-step expected damage score (blind to next-turn EarthPrison / long-term setup)
        scores = {}
        g_mult = sim.GUARD_MULT if sim.player_guarding else 1.0
        for a in valid:
            if a == ACTION_QUICK_STRIKE:
                scores[a] = 80.0 * g_mult
            elif a == ACTION_HEAVY_COMBO:
                scores[a] = 110.0 * g_mult
            elif a == ACTION_DELAYED_FEINT:
                scores[a] = 88.0 * g_mult
            elif a == ACTION_GUARD_BREAK:
                scores[a] = 120.0 if sim.player_guarding else 52.0
            elif a == ACTION_TACTICAL_GUARD:
                scores[a] = 0.0  # Myopic: deals 0 immediate damage!
            elif a == ACTION_SQUAD_OVERDRIVE:
                scores[a] = 45.0 * g_mult
        return max(valid, key=lambda a: scores[a])


def benchmark_simulator_speed(num_steps: int = 20000) -> float:
    sim = GundamBattleSim(seed=123)
    policy = RuleBasedModuloPolicy()
    sim.reset(level_global=25)
    t0 = time.perf_counter()
    for _ in range(num_steps):
        a = policy.choose(sim)
        _, _, done, _ = sim.step(a)
        if done:
            sim.reset()
    dt = max(1e-6, time.perf_counter() - t0)
    return num_steps / dt


if __name__ == "__main__":
    sps = benchmark_simulator_speed(20000)
    print(f"[sim_env] Speed benchmark: {sps:,.0f} steps/sec (target >= 10,000 steps/sec)")
    assert sps >= 10000.0, f"Simulator too slow: {sps}"
    print("[sim_env] PASS")
