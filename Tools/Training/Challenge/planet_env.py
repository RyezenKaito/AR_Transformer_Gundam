"""Headless approximations for Mars, Jupiter and Saturn. Not a Unity animation simulator."""
from combat_env import MercuryCombatEnv, Unit, hit

SPECS = {
 'mars': ((2100,340,158,105,154,145), ((1.05,),(.75,.75),(1.35,),(2.5,)), (1,.9,1.2,1.7), (1.2,1.5,1.6,2), 2),
 'jupiter': ((2450,450,152,135,155,150), ((1,),(.65,.75),(1.3,),(.6,.8,1)), (1,1.1,1.2,1.6), (1,1.3,1.4,1.8), 3),
 'saturn': ((3000,550,170,145,159,165), ((.25,.25,.6),(.625,.625),(1.1,),(.65,.65,.65,.65)), (1.1,.9,1.1,1.8), (1.2,1.7,1.3,2), 4),
}
class PlanetCombatEnv(MercuryCombatEnv):
 def __init__(self, planet, seed=0):
  self.planet=planet; self.spec=SPECS[planet];self.guard=False
  super().__init__(seed)
  self.boss=Unit(*self.spec[0]);self.reset()
 def reset(self):
  super().reset()
  if self.planet in SPECS:
   self.boss.attack=self.spec[0][2];self.boss.defense=self.spec[0][3];self.boss.speed=self.spec[0][4]
  self.guard=False;return self.observe()
 def observe(self):
  o=super().observe();o[3]=float(self.guard);o[7]=0.;o[12]=self.spec[4]/4;return o
 def step(self, action):
  if self.done:raise RuntimeError('reset after terminal state')
  if action not in range(4) or not self.mask()[action]:raise ValueError('action masked by Burst')
  b,p=self.boss,self.player;before_hp,before_armor=p.hp,p.armor
  b.defense=self.spec[0][3];self.guard=False;b.burst-=self.costs[action]
  if self.planet=='saturn' and action==2:
   b.armor=min(b.max_armor,b.armor+140);b.defense+=15;self.guard=True
  b.attack=round(self.spec[0][2]*(1.2 if self.planet=='mars' and action==2 else 1))
  multipliers=self.spec[1][action];total=sum(multipliers)
  armor=.5*b.attack*self.spec[2][action]+.5*b.break_dmg*self.spec[3][action]
  scale=self.reaction();rewarded=False
  for multiplier in multipliers:
   old=p.armor;hit(b,p,multiplier,armor*multiplier/total,scale)
   if self.planet=='jupiter' and action==2 and old>0 and p.armor<=0 and not rewarded:
    b.burst=min(5,b.burst+1);rewarded=True
  b.attack=self.spec[0][2];b.burst=min(5,b.burst+1+(action==0));self.turn+=1
  reward=.02*100*(before_hp-p.hp)/p.max_hp + (.35 if before_armor>0 and p.armor==0 else 0)
  reward+=.5 if action==3 and before_armor==0 else 0
  self.boss_time+=10000/b.speed
  while p.hp>0 and b.hp>0 and self.player_time<=self.boss_time:
   self.player_action();self.player_time+=10000/p.speed
  self.done=p.hp<=0 or b.hp<=0 or self.turn>=25
  reward+=2 if p.hp<=0 else -2 if b.hp<=0 else 0
  return self.observe(),reward,self.done

def self_test():
 for planet in SPECS:
  for seed in range(30):
   env=PlanetCombatEnv(planet,seed)
   while not env.done:
    action=env.rng.choice([a for a,valid in enumerate(env.mask()) if valid]);o,_,_=env.step(action)
    assert len(o)==14 and all(0<=x<=1 for x in o)
    assert 0<=env.boss.burst<=5 and 0<=env.player.burst<=5 and env.boss.armor>=0
  env=PlanetCombatEnv(planet,4);env.player_time=1e6;env.boss.burst=5;env.reaction=lambda:1.
  if planet=='mars':
   before=env.player.hp;env.step(2);assert before>env.player.hp and env.boss.attack==158
  elif planet=='jupiter':
   env.player.armor=1;env.step(2);assert env.boss.burst==5
  else:
   env.boss.armor=100;env.step(2);assert env.boss.armor==240 and env.boss.defense==160
   env.step(0);assert env.boss.defense==145
 print('PASS: 90 seeded planetary matches, masks/observations/resources and action-scoped effects')
if __name__=='__main__':self_test()
