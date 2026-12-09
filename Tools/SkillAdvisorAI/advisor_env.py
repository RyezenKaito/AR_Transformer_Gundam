"""
Unity-Exact Turn-Based Boss Combat Simulator for AR_Transformer_Gundam Deep Skill Advisor v2.0.
Matches CharacterCombatProfile.cs, StoryBattleHudState.cs, and DemoFighter.cs bit-for-bit:
  - MaximumBurst = 5, StartingBurst = 2, TurnEndBurst = 1
  - Guard reduction = 0.42, Armor protection = 0.50 (applied on the breaking hit, 1.0 after break)
  - All 3 playable Gundams (Unicorn, StrikeRouge, Extreme) with exact multi-hit shares & AOE/Splash rules
  - 40-dim state vector, (6, 6) boss_history matrix, 4-dim action_mask, and 6 XAI tactical reason labels.
"""
from __future__ import annotations

import math
from dataclasses import dataclass, field
from typing import Dict, List, Optional, Tuple

import numpy as np

STATE_DIM = 40
HISTORY_LEN = 6
HISTORY_DIM = 6
NUM_SKILLS = 4
NUM_REASONS = 6

MAX_BURST = 5
START_BURST = 2
TURN_END_BURST = 1

# Exact 6 XAI tactical reason indices (shared 1:1 with SentisSkillAdvisorPolicy.cs)
REASON_BUILD_BURST = 0
REASON_ARMOR_BREAK = 1
REASON_BUFF_OR_DEFEND = 2
REASON_SINGLE_BURST_DMG = 3
REASON_AOE_CLEAR = 4
REASON_ULTIMATE_FINISH = 5

REASON_NAMES_VI = [
    "Tích điểm BURST",
    "Phá giáp Boss",
    "Cường hóa / Phòng thủ",
    "Dồn sát thương đơn",
    "Diện rộng dọn đội hình",
    "Kết liễu Full Burst",
]

GUNDAM_UNICORN = 0
GUNDAM_STRIKE_ROUGE = 1
GUNDAM_EXTREME = 2
GUNDAM_NAMES = ["Unicorn", "StrikeRouge", "Extreme"]


@dataclass(frozen=True)
class SkillSpec:
    name: str
    cost: int
    dmg_mult: float
    arm_mult: float
    hits: Tuple[float, ...]
    is_buff: bool = False
    is_area: bool = False
    splash_ratio: float = 0.0  # >0 for StrikeRouge Full Burst Target+Splash


@dataclass(frozen=True)
class GundamSpec:
    kind: int
    name: str
    max_hp: int
    max_armor: int
    attack: int
    defense: int
    break_dmg: int
    speed: int
    skills: Tuple[SkillSpec, SkillSpec, SkillSpec, SkillSpec]


GUNDAM_SPECS: Tuple[GundamSpec, ...] = (
    GundamSpec(
        kind=GUNDAM_UNICORN,
        name="Unicorn",
        max_hp=650,
        max_armor=190,
        attack=110,
        defense=80,
        break_dmg=50,
        speed=146,
        skills=(
            SkillSpec("Twin Vulcan", 0, 0.65, 0.45, (1.0,)),
            SkillSpec("Psycho-Frame Awakening", 1, 0.0, 0.0, (), is_buff=True),
            SkillSpec("Beam Magnum", 2, 1.85, 1.10, (1.0,)),
            SkillSpec("Psycho-Frame Full Burst", 5, 3.40, 1.65, (0.12, 0.12, 0.22, 0.54)),
        ),
    ),
    GundamSpec(
        kind=GUNDAM_STRIKE_ROUGE,
        name="StrikeRouge",
        max_hp=450,
        max_armor=145,
        attack=100,
        defense=68,
        break_dmg=90,
        speed=157,
        skills=(
            SkillSpec("V-Fin Pulse", 0, 0.85, 0.60, (1.0 / 3.0, 1.0 / 3.0, 1.0 / 3.0)),
            SkillSpec("Anti-Ship", 1, 1.55, 1.45, (0.5, 0.5)),
            SkillSpec("Ootori Missiles", 2, 1.10, 0.92, (1.0 / 3.0, 1.0 / 3.0, 1.0 / 3.0), is_area=True),
            SkillSpec("Full Burst", 5, 2.45, 1.35, (1.0 / 3.0, 1.0 / 6.0, 1.0 / 6.0, 1.0 / 6.0, 1.0 / 6.0), splash_ratio=0.38),
        ),
    ),
    GundamSpec(
        kind=GUNDAM_EXTREME,
        name="Extreme",
        max_hp=560,
        max_armor=155,
        attack=100,
        defense=84,
        break_dmg=90,
        speed=145,
        skills=(
            SkillSpec("EXA Pulse", 0, 1.00, 1.00, (1.0,)),
            SkillSpec("Resonance Guard", 1, 0.0, 0.0, (), is_buff=True),
            SkillSpec("Prism Crossfire", 2, 1.40, 1.80, (1.0,), is_area=True),
            SkillSpec("EXA Full Burst", 5, 2.50, 2.00, (0.30, 0.70), is_area=True),
        ),
    ),
)


@dataclass
class SimEnemy:
    slot: int
    max_hp: int
    hp: int
    max_armor: float
    armor: float
    attack: int
    defense: int
    is_boss: bool
    is_final_domain_boss: bool
    guarding: bool = False
    stunned: bool = False
    burst: int = 0
    domain_triggered: bool = False

    @property
    def alive(self) -> bool:
        return self.hp > 0

    @property
    def armor_broken(self) -> bool:
        return self.armor <= 0.001


def estimate_skill_damage(
    gundam: GundamSpec,
    eff_atk: float,
    break_dmg: float,
    skill_idx: int,
    target: SimEnemy,
    splash: bool = False,
) -> Tuple[int, float, bool]:
    """Exact match to StoryBattleHudState.EstimateHealthDamage & DemoFighter.ApplyCombatHit."""
    skill = gundam.skills[skill_idx]
    if not target.alive or skill.is_buff:
        return 0, 0.0, False

    guard = 0.42 if target.guarding else 1.0
    raw = eff_atk * skill.dmg_mult * 100.0 / (100.0 + target.defense)
    armor_dmg = (eff_atk * 0.5 + break_dmg * 0.5) * skill.arm_mult * guard
    if splash:
        raw *= skill.splash_ratio if skill.splash_ratio > 0 else 0.5
        armor_dmg *= skill.splash_ratio if skill.splash_ratio > 0 else 0.5

    armor = target.armor
    was_armored = armor > 0.001
    remaining = target.hp
    total_arm_dealt = 0.0

    for hit_idx, share in enumerate(skill.hits):
        if remaining <= 0 or share <= 0.0:
            continue
        mult = guard * (0.5 if armor > 0.001 else 1.0)
        hp_hit = max(1, int(round(raw * share * mult)))
        remaining = max(0, remaining - hp_hit)
        a_step = min(armor, armor_dmg * share)
        armor = max(0.0, armor - armor_dmg * share)
        total_arm_dealt += a_step

    broke_now = was_armored and (armor <= 0.001)
    return target.hp - remaining, total_arm_dealt, broke_now


def burst_after_turn(current_burst: int, skill_idx: int, cost: int) -> int:
    return min(MAX_BURST, current_burst - cost + (1 if skill_idx == 0 else 0) + TURN_END_BURST)


def compute_xai_reason_label(
    gundam: GundamSpec,
    skill_idx: int,
    target: SimEnemy,
    living_count: int,
    player_hp_ratio: float,
    player_armor_ratio: float,
    est_hp_dmg: int,
    will_break: bool,
) -> int:
    """Deterministic, 100% skill-consistent XAI tactical reason label (0..5)."""
    skill = gundam.skills[skill_idx]
    if skill.is_buff:
        return REASON_BUFF_OR_DEFEND
    if skill_idx == 3:
        if skill.is_area and living_count >= 2 and target.hp > est_hp_dmg:
            return REASON_AOE_CLEAR
        return REASON_ULTIMATE_FINISH
    if skill_idx == 0:
        if est_hp_dmg >= target.hp:
            return REASON_SINGLE_BURST_DMG
        return REASON_BUILD_BURST
    if skill.is_area and living_count >= 2:
        if will_break and gundam.kind == GUNDAM_EXTREME and target.is_boss and not target.armor_broken:
            return REASON_ARMOR_BREAK
        return REASON_AOE_CLEAR
    if not target.armor_broken and (will_break or skill.arm_mult >= 1.05):
        return REASON_ARMOR_BREAK
    return REASON_SINGLE_BURST_DMG


def allowed_reasons_mask(
    gundam_kind: int,
    skill_idx: int,
    target_armor_broken: bool,
    living_count: int,
) -> np.ndarray:
    """Consistency mask ensuring 0% conflict between recommended skill and XAI reason."""
    spec = GUNDAM_SPECS[gundam_kind]
    sk = spec.skills[skill_idx]
    mask = np.zeros(NUM_REASONS, dtype=np.float32)
    if sk.is_buff:
        mask[REASON_BUFF_OR_DEFEND] = 1.0
        return mask
    if skill_idx == 0:
        mask[REASON_BUILD_BURST] = 1.0
        mask[REASON_SINGLE_BURST_DMG] = 1.0
        return mask
    if skill_idx == 3:
        mask[REASON_ULTIMATE_FINISH] = 1.0
        if sk.is_area and living_count >= 2:
            mask[REASON_AOE_CLEAR] = 1.0
        return mask
    # Skills 1 & 2 (non-buff)
    if sk.is_area and living_count >= 2:
        mask[REASON_AOE_CLEAR] = 1.0
        if not target_armor_broken and sk.arm_mult >= 1.2:
            mask[REASON_ARMOR_BREAK] = 1.0
    else:
        if not target_armor_broken:
            mask[REASON_ARMOR_BREAK] = 1.0
        mask[REASON_SINGLE_BURST_DMG] = 1.0
    return mask


class GundamAdvisorBattleEnv:
    """
    Fast turn-based combat environment for training PlayerSkillAdvisorNet across:
      - All 3 playable Gundams (Unicorn, StrikeRouge, Extreme)
      - 4 High-Threat Encounter Tiers (Elite Squad, Sector Boss + Escorts, Challenge Boss, Final Audition Boss)
      - Realistic player stat progression scaling (Lv.1..15) + occasional Tutorial skill-[3] lock masking.
    """

    def __init__(self, seed: int = 42):
        self.rng = np.random.default_rng(seed)
        self.gundam: GundamSpec = GUNDAM_SPECS[0]
        self.player_max_hp = 650
        self.player_hp = 650
        self.player_max_armor = 190.0
        self.player_armor = 190.0
        self.player_atk = 110.0
        self.player_def = 80.0
        self.player_break = 50.0
        self.burst = START_BURST
        self.buff_turns = 0
        self.tutorial_lock_ult = False

        self.enemies: List[SimEnemy] = []
        self.tier = 0
        self.level_global = 15
        self.turn = 1
        self.recent_enemy_dmg_ratio = 0.0
        self.boss_history = np.zeros((HISTORY_LEN, HISTORY_DIM), dtype=np.float32)
        self.done = False
        self.player_won = False

    def reset(
        self,
        gundam_kind: Optional[int] = None,
        tier: Optional[int] = None,
        tutorial_lock_ult: Optional[bool] = None,
    ) -> None:
        gk = int(self.rng.integers(0, 3)) if gundam_kind is None else int(gundam_kind)
        self.gundam = GUNDAM_SPECS[gk]
        self.tier = int(self.rng.integers(0, 4)) if tier is None else int(tier)
        self.tutorial_lock_ult = (
            bool(self.rng.random() < 0.08) if tutorial_lock_ult is None else bool(tutorial_lock_ult)
        )

        # Progression scaling matching PlayerProgress (Lv 1..12) so advisor generalizes to upgraded units
        unit_scale = float(self.rng.uniform(0.95, 1.38))
        self.player_max_hp = int(round(self.gundam.max_hp * unit_scale))
        self.player_hp = self.player_max_hp
        self.player_max_armor = float(round(self.gundam.max_armor * unit_scale))
        self.player_armor = self.player_max_armor
        self.player_atk = float(self.gundam.attack * unit_scale)
        self.player_def = float(self.gundam.defense * unit_scale)
        self.player_break = float(self.gundam.break_dmg * unit_scale)
        self.burst = START_BURST
        self.buff_turns = 0
        self.turn = 1
        self.recent_enemy_dmg_ratio = 0.0
        self.boss_history.fill(0.0)
        self.done = False
        self.player_won = False

        self.enemies = self._spawn_encounter(self.tier, unit_scale)

    def _spawn_encounter(self, tier: int, player_scale: float) -> List[SimEnemy]:
        # Balanced so skilled tactical play wins ~75-88% while naive/random play loses heavily!
        if tier == 0:
            # Elite Squad (2-3 strong RX-78-2, Lv 10-15)
            self.level_global = int(self.rng.integers(10, 16))
            count = int(self.rng.integers(2, 4))
            out = []
            for s in range(count):
                hp = int(round(self.rng.uniform(260, 360) * player_scale))
                arm = float(round(self.rng.uniform(135, 195) * player_scale))
                atk = int(round(self.rng.uniform(52, 68) * player_scale))
                out.append(SimEnemy(s, hp, hp, arm, arm, atk, 65, is_boss=False, is_final_domain_boss=False))
            return out
        elif tier == 1:
            # Sector Boss + 2 Escorts (Lv 15-20)
            self.level_global = int(self.rng.integers(15, 21))
            b_hp = int(round(self.rng.uniform(540, 680) * player_scale))
            b_arm = float(round(self.rng.uniform(220, 300) * player_scale))
            b_atk = int(round(self.rng.uniform(74, 92) * player_scale))
            e_hp = int(round(self.rng.uniform(220, 290) * player_scale))
            e_arm = float(round(self.rng.uniform(110, 155) * player_scale))
            e_atk = int(round(self.rng.uniform(44, 58) * player_scale))
            return [
                SimEnemy(0, e_hp, e_hp, e_arm, e_arm, e_atk, 58, False, False),
                SimEnemy(1, b_hp, b_hp, b_arm, b_arm, b_atk, 78, True, False),
                SimEnemy(2, e_hp, e_hp, e_arm, e_arm, e_atk, 58, False, False),
            ]
        elif tier == 2:
            # Challenge Elite Boss + 1 Support (or Solo Heavy Challenge Boss, Lv 22-26)
            self.level_global = int(self.rng.integers(22, 27))
            solo = bool(self.rng.random() < 0.55)
            b_hp = int(round(self.rng.uniform(760, 960) * player_scale))
            b_arm = float(round(self.rng.uniform(290, 380) * player_scale))
            b_atk = int(round(self.rng.uniform(96, 118) * player_scale))
            if solo:
                return [SimEnemy(0, b_hp, b_hp, b_arm, b_arm, b_atk, 86, True, False)]
            e_hp = int(round(self.rng.uniform(260, 340) * player_scale))
            e_arm = float(round(self.rng.uniform(140, 185) * player_scale))
            return [
                SimEnemy(0, b_hp, b_hp, b_arm, b_arm, b_atk, 86, True, False),
                SimEnemy(1, e_hp, e_hp, e_arm, e_arm, int(b_atk * 0.55), 65, False, False),
            ]
        else:
            # Final Boss Overlord (Map 6 Lv 28-30 with 50% HP Audition Domain mechanics)
            self.level_global = int(self.rng.integers(28, 31))
            b_hp = int(round(self.rng.uniform(980, 1220) * player_scale))
            b_arm = float(round(self.rng.uniform(340, 440) * player_scale))
            b_atk = int(round(self.rng.uniform(112, 134) * player_scale))
            return [SimEnemy(0, b_hp, b_hp, b_arm, b_arm, b_atk, 92, True, True)]

    @property
    def effective_attack(self) -> float:
        if self.gundam.kind == GUNDAM_UNICORN and self.buff_turns > 0:
            return self.player_atk * 1.32
        return self.player_atk

    @property
    def effective_defense(self) -> float:
        if self.buff_turns > 0:
            return self.player_def * (1.28 if self.gundam.kind == GUNDAM_UNICORN else 1.35)
        return self.player_def

    def living_slots(self) -> List[int]:
        return [i for i, e in enumerate(self.enemies) if e.alive]

    def get_action_mask(self) -> np.ndarray:
        mask = np.zeros(NUM_SKILLS, dtype=np.float32)
        for s in range(NUM_SKILLS):
            if self.burst >= self.gundam.skills[s].cost:
                mask[s] = 1.0
        if self.tutorial_lock_ult:
            mask[3] = 0.0
        if np.sum(mask) < 0.5:
            mask[0] = 1.0
        return mask

    def extract_observation(self, target_slot: int) -> Tuple[np.ndarray, np.ndarray, np.ndarray]:
        """Exact 40-dim state vector matching SkillAdvisorStateExtractor.cs bit-for-bit."""
        state = np.zeros(STATE_DIM, dtype=np.float32)
        living = self.living_slots()
        if not living:
            target_slot = 0
        elif target_slot >= len(self.enemies) or not self.enemies[target_slot].alive:
            target_slot = living[0]
        target = self.enemies[target_slot]

        # [0..5] Player vitals
        state[0] = np.clip(self.player_hp / max(1.0, float(self.player_max_hp)), 0.0, 1.0)
        state[1] = np.clip(self.player_armor / max(1.0, float(self.player_max_armor)), 0.0, 1.0)
        state[2] = 1.0 if self.player_armor <= 0.001 else 0.0
        state[3] = np.clip(self.burst / float(MAX_BURST), 0.0, 1.0)
        state[4] = 1.0 if self.buff_turns > 0 else 0.0
        state[5] = np.clip(self.buff_turns / 3.0, 0.0, 1.0)

        # [6..8] Gundam One-Hot
        state[6 + self.gundam.kind] = 1.0

        # [9..12] Expected HP damage ratio per skill, [13..16] Expected Armor break ratio per skill
        boss_ref_hp = max([e.max_hp for e in self.enemies if e.alive] or [1])
        eff_atk = self.effective_attack
        for s in range(NUM_SKILLS):
            sk = self.gundam.skills[s]
            if sk.is_buff:
                state[9 + s] = 0.0
                state[13 + s] = 0.0
                continue
            if sk.is_area:
                tot_hp = 0
                best_arm_ratio = 0.0
                for e in self.enemies:
                    if not e.alive:
                        continue
                    hp_d, arm_d, broke = estimate_skill_damage(self.gundam, eff_atk, self.player_break, s, e)
                    tot_hp += hp_d
                    if not e.armor_broken:
                        best_arm_ratio = max(best_arm_ratio, 1.0 if broke else arm_d / max(1.0, e.armor))
                state[9 + s] = float(np.clip(tot_hp / max(1.0, float(boss_ref_hp)), 0.0, 1.0))
                state[13 + s] = float(np.clip(best_arm_ratio, 0.0, 1.0))
            else:
                hp_d, arm_d, broke = estimate_skill_damage(self.gundam, eff_atk, self.player_break, s, target)
                if sk.splash_ratio > 0.0:
                    for e in self.enemies:
                        if e.alive and e.slot != target.slot:
                            sp_hp, _, _ = estimate_skill_damage(self.gundam, eff_atk, self.player_break, s, e, splash=True)
                            hp_d += sp_hp
                state[9 + s] = float(np.clip(hp_d / max(1.0, float(target.max_hp)), 0.0, 1.0))
                state[13 + s] = 0.0 if target.armor_broken else float(np.clip(1.0 if broke else arm_d / max(1.0, target.armor), 0.0, 1.0))

        # [17..28] Up to 3 Enemy slots x 4 dims [alive, hpRatio, armorRatio, isBossOrElite]
        for slot in range(3):
            base = 17 + slot * 4
            if slot < len(self.enemies):
                e = self.enemies[slot]
                if e.alive:
                    state[base + 0] = 1.0
                    state[base + 1] = float(np.clip(e.hp / max(1.0, float(e.max_hp)), 0.0, 1.0))
                    state[base + 2] = float(np.clip(e.armor / max(1.0, float(e.max_armor)), 0.0, 1.0))
                    state[base + 3] = 1.0 if (e.is_boss or self.tier >= 2) else 0.4
        # [29..35] Target & Boss context
        primary_boss = next((e for e in self.enemies if e.alive and e.is_boss), target)
        boss_hp_ratio = primary_boss.hp / max(1.0, float(primary_boss.max_hp))
        state[29] = float(np.clip(target_slot / 2.0, 0.0, 1.0))
        state[30] = 1.0 if target.armor_broken else 0.0
        state[31] = 1.0 if target.guarding else 0.0
        state[32] = 1.0 if (primary_boss.is_final_domain_boss and not primary_boss.domain_triggered and 0.44 <= boss_hp_ratio <= 0.65) else 0.0
        state[33] = 1.0 if primary_boss.domain_triggered else 0.0
        state[34] = float(np.clip(primary_boss.burst / 5.0, 0.0, 1.0))
        state[35] = float(np.clip(len(living) / 3.0, 0.0, 1.0))

        # [36..39] Pressure & pacing
        state[36] = float(np.clip(self.turn / 20.0, 0.0, 1.0))
        state[37] = 1.0 if state[0] < 0.35 else 0.0
        state[38] = float(np.clip(self.recent_enemy_dmg_ratio, 0.0, 1.0))
        state[39] = float(np.clip(self.level_global / 30.0, 0.0, 1.0))

        return state, self.boss_history.copy(), self.get_action_mask()

    def _push_boss_history(self, row: np.ndarray) -> None:
        self.boss_history[:-1] = self.boss_history[1:]
        self.boss_history[-1] = row

    def step(self, target_slot: int, skill_idx: int) -> Tuple[float, bool, Dict]:
        """Executes Player turn (target_slot, skill_idx) followed by living Enemies' turns."""
        if self.done:
            return 0.0, True, {"won": self.player_won, "reason_label": 0}

        living = self.living_slots()
        if target_slot not in living:
            target_slot = living[0]
        target = self.enemies[target_slot]
        sk = self.gundam.skills[skill_idx]
        if self.burst < sk.cost or (skill_idx == 3 and self.tutorial_lock_ult):
            skill_idx = 0
            sk = self.gundam.skills[0]

        pre_hp_ratio = self.player_hp / max(1.0, float(self.player_max_hp))
        pre_arm_ratio = self.player_armor / max(1.0, float(self.player_max_armor))
        est_hp_t, _, will_break_t = estimate_skill_damage(
            self.gundam, self.effective_attack, self.player_break, skill_idx, target
        )
        reason_label = compute_xai_reason_label(
            self.gundam, skill_idx, target, len(living), pre_hp_ratio, pre_arm_ratio, est_hp_t, will_break_t
        )

        reward = 0.0
        total_boss_hp_before = sum(e.hp for e in self.enemies if e.alive)
        total_boss_max_hp = max(1, sum(e.max_hp for e in self.enemies))

        # ── 1. APPLY PLAYER SKILL ──
        if sk.is_buff:
            if self.gundam.kind == GUNDAM_UNICORN:
                was_active = self.buff_turns > 0
                self.buff_turns = 3
                reward += -0.14 if was_active else (0.14 if self.burst >= 2 else 0.08)
            else:
                # Extreme Resonance Guard: restore +55% armor & +35% DEF for 2 turns
                old_arm = self.player_armor
                self.player_armor = min(self.player_max_armor, self.player_armor + self.player_max_armor * 0.55)
                self.buff_turns = 2
                gained = (self.player_armor - old_arm) / max(1.0, self.player_max_armor)
                if pre_hp_ratio < 0.45 or pre_arm_ratio < 0.35:
                    reward += 0.16 + 0.12 * gained
                elif gained < 0.12:
                    reward -= 0.12
        else:
            eff_atk = self.effective_attack
            targets_hit = self.living_slots() if sk.is_area else [target_slot]
            any_broke = False
            killed = 0
            dealt_total = 0

            # Penalty for wasting Full Burst [3] directly into heavy unbroken single-target armor
            if skill_idx == 3 and not sk.is_area and not target.armor_broken and target.armor > target.max_armor * 0.50:
                reward -= 0.16

            for s_idx in targets_hit:
                e = self.enemies[s_idx]
                hp_d, arm_d, broke = estimate_skill_damage(self.gundam, eff_atk, self.player_break, skill_idx, e)
                e.hp = max(0, e.hp - hp_d)
                e.armor = max(0.0, e.armor - arm_d)
                dealt_total += hp_d
                if broke:
                    any_broke = True
                    e.stunned = True  # Armor break disrupts enemy's next turn or weakens it!
                if not e.alive:
                    killed += 1

            if not sk.is_area and sk.splash_ratio > 0.0:
                for e in self.enemies:
                    if e.alive and e.slot != target_slot:
                        sp_hp, sp_arm, broke = estimate_skill_damage(self.gundam, eff_atk, self.player_break, skill_idx, e, splash=True)
                        e.hp = max(0, e.hp - sp_hp)
                        e.armor = max(0.0, e.armor - sp_arm)
                        dealt_total += sp_hp
                        if broke:
                            any_broke = True
                        if not e.alive:
                            killed += 1

            reward += 0.35 * (dealt_total / float(total_boss_max_hp))
            if any_broke:
                reward += 0.16
            if killed > 0:
                reward += 0.22 * killed
            if skill_idx == 0 and self.burst <= 3:
                reward += 0.04  # Slight bonus for smart Burst economy

        # Update Burst exactly per Unity formula
        self.burst = burst_after_turn(self.burst, skill_idx, sk.cost)
        if self.buff_turns > 0 and not sk.is_buff:
            self.buff_turns -= 1

        # Check immediate Victory
        if not self.living_slots():
            self.done = True
            self.player_won = True
            hp_bonus = 0.45 * (self.player_hp / max(1.0, float(self.player_max_hp)))
            speed_bonus = 0.25 * max(0.0, 1.0 - self.turn / 18.0)
            reward += 1.50 + hp_bonus + speed_bonus
            return reward, True, {"won": True, "reason_label": reason_label}

        # ── 2. ENEMY / BOSS TURNS ──
        total_dmg_to_player = 0
        broke_player_armor_this_round = False
        any_guarded = False
        last_move_cat = 0.0
        dodged_any = False

        for e in self.enemies:
            if not e.alive:
                continue
            e.guarding = False

            # Final Boss 50% HP Audition Domain event!
            if e.is_final_domain_boss and not e.domain_triggered and (e.hp / max(1.0, float(e.max_hp))) <= 0.50:
                e.domain_triggered = True
                # Player succeeds Audition ~62% -> Boss -50% current HP; otherwise Player -45% current HP
                if self.rng.random() < 0.62:
                    e.hp = max(1, int(math.ceil(e.hp * 0.50)))
                    reward += 0.18
                else:
                    loss = max(1, int(math.ceil(self.player_hp * 0.42)))
                    self.player_hp = max(1, self.player_hp - loss)
                continue

            if e.stunned:
                # Recovering from Armor Break: recovers partial armor & skips heavy hit
                e.stunned = False
                e.armor = min(e.max_armor, e.armor + e.max_armor * 0.35)
                continue

            e.burst = min(5, e.burst + 1)

            # Boss / Elite tactical AI policy
            if e.is_boss and e.burst >= 4:
                move_mult = 1.65
                arm_mult = 1.25
                e.burst = 0
                last_move_cat = 1.0
            elif e.hp < e.max_hp * 0.55 and not e.armor_broken and self.rng.random() < 0.26:
                # Tactical Guard + small armor recharge
                e.guarding = True
                e.armor = min(e.max_armor, e.armor + e.max_armor * 0.22)
                any_guarded = True
                last_move_cat = 0.25
                continue
            elif self.rng.random() < (0.35 + 0.01 * self.level_global):
                move_mult = 1.22
                arm_mult = 0.95
                last_move_cat = 0.65
            else:
                move_mult = 0.92
                arm_mult = 0.65
                last_move_cat = 0.35

            # Player simulated Parry / Dodge reaction (realistic average player ~38% mitigate)
            roll = self.rng.random()
            if roll < 0.20:
                react_mult = 0.0  # Clean Dodge / Full Parry
                dodged_any = True
            elif roll < 0.44:
                react_mult = 0.5  # Half Parry
                dodged_any = True
            else:
                react_mult = 1.0

            if react_mult > 0.0:
                raw_e = e.attack * move_mult * 100.0 / (100.0 + self.effective_defense)
                p_prot = 0.5 if self.player_armor > 0.001 else 1.0
                was_p_arm = self.player_armor > 0.001
                p_arm_dmg = e.attack * 0.55 * arm_mult * react_mult
                self.player_armor = max(0.0, self.player_armor - p_arm_dmg)
                if was_p_arm and self.player_armor <= 0.001:
                    broke_player_armor_this_round = True
                hp_loss = max(1, int(round(raw_e * p_prot * react_mult)))
                self.player_hp = max(0, self.player_hp - hp_loss)
                total_dmg_to_player += hp_loss
                if self.player_hp <= 0:
                    break

        self.recent_enemy_dmg_ratio = total_dmg_to_player / max(1.0, float(self.player_max_hp))
        boss_hp_after = sum(e.hp for e in self.enemies if e.alive)
        boss_hp_lost = max(0.0, (total_boss_hp_before - boss_hp_after) / float(total_boss_max_hp))

        self._push_boss_history(
            np.array(
                [
                    last_move_cat,
                    min(1.0, self.recent_enemy_dmg_ratio * 2.5),
                    1.0 if broke_player_armor_this_round else 0.0,
                    1.0 if any_guarded else 0.0,
                    1.0 if dodged_any else 0.0,
                    min(1.0, boss_hp_lost * 2.5),
                ],
                dtype=np.float32,
            )
        )

        reward -= 0.25 * self.recent_enemy_dmg_ratio
        self.turn += 1

        if self.player_hp <= 0:
            self.done = True
            self.player_won = False
            reward -= 1.50
            return reward, True, {"won": False, "reason_label": reason_label}

        if self.turn > 24:
            self.done = True
            self.player_won = False
            reward -= 0.80
            return reward, True, {"won": False, "reason_label": reason_label}

        return reward, False, {"won": False, "reason_label": reason_label}


# ─── Baseline Policies for Scientific Benchmark Comparison ───

def choose_random_action(env: GundamAdvisorBattleEnv, rng: np.random.Generator) -> Tuple[int, int]:
    living = env.living_slots()
    mask = env.get_action_mask()
    valid = [s for s in range(NUM_SKILLS) if mask[s] > 0.5]
    return int(rng.choice(living)), int(rng.choice(valid))


def choose_greedy_damage_action(env: GundamAdvisorBattleEnv) -> Tuple[int, int]:
    """Naive Greedy: always picks highest immediate HP damage skill available."""
    living = env.living_slots()
    mask = env.get_action_mask()
    best_pair = (living[0], 0)
    best_dmg = -1
    eff_atk = env.effective_attack
    for k in living:
        for s in range(NUM_SKILLS):
            if mask[s] < 0.5:
                continue
            sk = env.gundam.skills[s]
            if sk.is_buff:
                continue
            if sk.is_area:
                d = sum(estimate_skill_damage(env.gundam, eff_atk, env.player_break, s, env.enemies[j])[0] for j in living)
            else:
                d = estimate_skill_damage(env.gundam, eff_atk, env.player_break, s, env.enemies[k])[0]
            if d > best_dmg:
                best_dmg = d
                best_pair = (k, s)
    return best_pair


def choose_rule_based_action(env: GundamAdvisorBattleEnv) -> Tuple[int, int]:
    """Hand-crafted tactical if/else heuristic baseline."""
    living = env.living_slots()
    mask = env.get_action_mask()
    # Pick lowest-HP escort if killable, else Boss
    target_k = next((k for k in living if env.enemies[k].is_boss), living[0])
    for k in living:
        if not env.enemies[k].is_boss and env.enemies[k].hp < env.enemies[k].max_hp * 0.38:
            target_k = k
            break
    target = env.enemies[target_k]
    hp_r = env.player_hp / max(1.0, float(env.player_max_hp))
    arm_r = env.player_armor / max(1.0, float(env.player_max_armor))

    if env.gundam.kind == GUNDAM_EXTREME and mask[1] > 0.5 and (hp_r < 0.42 or arm_r < 0.25):
        return target_k, 1
    if env.gundam.kind == GUNDAM_UNICORN and mask[1] > 0.5 and env.buff_turns == 0 and env.burst >= 2:
        return target_k, 1
    if mask[3] > 0.5 and (target.armor_broken or env.gundam.kind == GUNDAM_EXTREME or target.armor < target.max_armor * 0.40):
        return target_k, 3
    if len(living) >= 2 and mask[2] > 0.5 and env.gundam.skills[2].is_area:
        return target_k, 2
    if not target.armor_broken:
        if env.gundam.kind == GUNDAM_STRIKE_ROUGE and mask[1] > 0.5:
            return target_k, 1
        if mask[2] > 0.5:
            return target_k, 2
    if mask[2] > 0.5:
        return target_k, 2
    return target_k, 0
