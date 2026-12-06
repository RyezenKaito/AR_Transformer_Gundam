"""Headless Venus training approximation. Standard library only.

Matches the six base stats, split Armor/HP damage, five Burst cells, Speed initiative,
timed reaction outcomes and Challenge execution recovery. Human timing is sampled;
this simulator does not claim to reproduce animation, input latency or progression.
"""
from dataclasses import dataclass
import random

@dataclass
class Unit:
    max_hp: float
    max_armor: float
    attack: float
    defense: float
    speed: float
    break_dmg: float
    hp: float = 0
    armor: float = 0
    burst: int = 2

    def reset(self):
        self.hp, self.armor, self.burst = self.max_hp, self.max_armor, 2

def hit(source, target, hp_multiplier, armor_total, reaction=1.0):
    protected = target.armor > 0
    target.armor = max(0.0, target.armor - armor_total * reaction)
    damage = source.attack * hp_multiplier * 100 / (100 + target.defense)
    damage = max(1, round(damage * (.5 if protected else 1) * reaction)) if damage > 0 and reaction > 0 else 0
    target.hp = max(0.0, target.hp - damage)

class VenusCombatEnv:
    costs = (0, 1, 2, 5)
    multipliers = ((1.0,), (.75,), (1.15,), (.65, .7, .9))
    armor_a = (1.0, .8, 1.3, 1.6)
    armor_b = (1.1, 1.0, 1.4, 1.6)

    def __init__(self, seed=0):
        self.rng = random.Random(seed)
        self.boss = Unit(1850, 380, 135, 120, 144, 120)
        self.player = Unit(650, 190, 110, 80, 146, 50)
        self.reset()

    def reset(self):
        self.boss.reset(); self.player.reset(); self.boss.speed=144; self.player.speed=146; self.heavy=False
        self.turn = 0; self.buff = False; self.drained = False
        self.reactions = []; self.done = False
        self.player_time = 10000 / self.player.speed
        self.boss_time = 10000 / self.boss.speed
        self.style = self.rng.choice(("aggressive", "dodger", "guard", "adaptive"))
        return self.observe()

    def mask(self):
        return [self.boss.burst >= cost for cost in self.costs]

    def observe(self):
        b, p = self.boss, self.player
        n = max(1, len(self.reactions))
        values = [b.hp/b.max_hp, b.armor/b.max_armor, b.burst/5, float(self.buff),
                  p.hp/p.max_hp, p.armor/p.max_armor, p.burst/5, float(self.heavy),
                  .5 + (b.speed-p.speed)/80, float(b.hp < b.max_hp*.5 and p.burst >= 4),
                  self.reactions.count("dodge")/n, self.reactions.count("parry")/n,
                  .25, self.turn/25]
        return [min(1.0, max(0.0, v)) for v in values]

    def reaction(self):
        timing = {"aggressive": .35, "dodger": .85, "guard": .8, "adaptive": .65}[self.style]
        result, scale = "hit", 1.0
        if self.rng.random() < timing:
            dodge = self.style == "dodger" or (self.style != "guard" and self.rng.random() < .5)
            if dodge:
                if self.player.speed > self.boss.speed or self.rng.random() < .5:
                    result, scale = "dodge", 0.0
            else:
                result, scale = "parry", 0.0 if self.player.defense*1.25 > self.boss.attack else .5
        self.reactions.append(result); self.reactions = self.reactions[-3:]
        return scale

    def player_action(self):
        p, b = self.player, self.boss
        action = 3 if p.burst == 5 else 2 if p.burst >= 2 and self.rng.random() < .5 else 0
        p.burst -= self.costs[action]
        factors, armor_scale = {0: ((.65,), .45), 2: ((1.85,), 1.1),
                                3: ((3.4*.12, 3.4*.12, 3.4*.22, 3.4*.54), 1.65)}[action]
        total = sum(factors)
        for factor in factors:
            if action == 3 and b.hp < b.max_hp*.5:
                # Input success is an external player skill, not an action learned by this policy.
                if self.rng.random() < .7:
                    b.hp = 0
                else:
                    b.hp = min(b.max_hp, b.hp + b.max_hp*.1); b.armor = b.max_armor
                break
            hit(p, b, factor, (.5*p.attack+.5*p.break_dmg)*armor_scale*factor/total)
            if b.hp <= 0:
                break
        p.burst = min(5, p.burst + 1 + (action == 0))
        self.heavy=False; p.speed=146

    def step(self, action):
        if self.done:
            raise RuntimeError("reset after a terminal state")
        if not 0 <= action < 4 or not self.mask()[action]:
            raise ValueError("action is masked by Burst")
        b, p = self.boss, self.player
        before_hp, before_armor = p.hp, p.armor
        danger = b.hp < b.max_hp*.5 and p.burst >= 4
        b.burst -= self.costs[action]
        self.buff = False; b.speed=144
        b.armor=min(b.max_armor,b.armor+(110 if action==1 else 150 if action==3 else 0))
        self.drained = False
        scale = self.reaction()
        total = sum(self.multipliers[action])
        armor = .5*b.attack*self.armor_a[action] + .5*b.break_dmg*self.armor_b[action]
        for factor in self.multipliers[action]:
            hit(b, p, factor, armor*factor/total, scale)
        if action == 2 and scale > 0:
            previous=p.speed; p.speed=134; self.heavy=True
            self.player_time=self.boss_time+max(0,self.player_time-self.boss_time)*previous/p.speed
        b.burst = min(5, b.burst + 1 + (action == 0)); self.turn += 1
        reward = .02 * 100 * (before_hp-p.hp)/p.max_hp
        reward += .35 if before_armor > 0 and p.armor == 0 else 0
        reward += .45 if danger and action in (1,2) else 0
        reward += .5 if action == 3 and before_armor == 0 else 0
        self.boss_time += 10000/b.speed
        while p.hp > 0 and b.hp > 0 and self.player_time <= self.boss_time:
            self.player_action(); self.player_time += 10000/p.speed
        self.done = p.hp <= 0 or b.hp <= 0 or self.turn >= 25
        if p.hp <= 0: reward += 2
        elif b.hp <= 0: reward -= 2
        return self.observe(), reward, self.done

def self_test():
    for seed in range(30):
        env = VenusCombatEnv(seed)
        while not env.done:
            valid = [a for a, allowed in enumerate(env.mask()) if allowed]
            obs, reward, _ = env.step(env.rng.choice(valid))
            assert len(obs) == 14 and all(0 <= v <= 1 for v in obs)
            assert 0 <= env.boss.burst <= 5 and 0 <= env.player.burst <= 5
            assert env.boss.armor >= 0 and env.player.armor >= 0
    env = VenusCombatEnv(4); env.boss.burst = 0
    try:
        env.step(3)
        raise AssertionError("masked action was allowed")
    except ValueError:
        pass
    env=VenusCombatEnv(11); env.boss.armor=100;env.boss.burst=5;env.player_time=1e6
    env.step(1);assert env.boss.armor==210
    env.boss.burst=5;env.step(3);assert env.boss.armor==360
    env.boss.burst=5;env.reaction=lambda:1.0;env.step(2)
    assert env.heavy and env.player.speed==134 and env.observe()[7]==1 and env.observe()[12]==.25
    env.player_action();assert not env.heavy and env.player.speed==146
    print("PASS: Venus 30 seeded matches, bounds/masks/termination, 110/150 Armor restoration and one-turn Heavy")

if __name__ == "__main__":
    self_test()
