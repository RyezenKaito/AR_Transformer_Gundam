"""Train the five planets with masked PPO; export ONLY after real optimization.

Install dependencies in a separate Python environment: torch and onnx.
Example: python train_ppo.py --steps 200000 --device cuda
No dependency installation or GPU training is triggered by importing this file.
"""
import argparse
from pathlib import Path
from combat_env import MercuryCombatEnv
from venus_env import VenusCombatEnv
from planet_env import PlanetCombatEnv

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--steps", type=int, default=200000)
    parser.add_argument("--device", default="cpu")
    parser.add_argument("--seed", type=int, default=7)
    parser.add_argument("--planet", choices=("mercury","venus","mars","jupiter","saturn"), default="mercury")
    parser.add_argument("--output", default=None)
    args = parser.parse_args()
    import torch
    from torch import nn
    from torch.distributions import Categorical
    torch.manual_seed(args.seed)
    class Policy(nn.Module):
        def __init__(self):
            super().__init__()
            self.body = nn.Sequential(nn.Linear(14, 64), nn.Tanh(), nn.Linear(64, 64), nn.Tanh())
            self.actor, self.value = nn.Linear(64, 4), nn.Linear(64, 1)
        def forward(self, x):
            return self.actor(self.body(x))
        def both(self, x):
            h = self.body(x)
            return self.actor(h), self.value(h).squeeze(-1)
    device = torch.device(args.device)
    model = Policy().to(device); optimizer = torch.optim.Adam(model.parameters(), lr=3e-4)
    env = (VenusCombatEnv(args.seed) if args.planet=="venus" else MercuryCombatEnv(args.seed) if args.planet=="mercury" else PlanetCombatEnv(args.planet,args.seed)); obs = env.observe(); processed = 0
    while processed < args.steps:
        states, masks, actions, old_logp, values, rewards, dones = [], [], [], [], [], [], []
        for _ in range(min(512, args.steps-processed)):
            x = torch.tensor(obs, dtype=torch.float32, device=device)
            mask = torch.tensor(env.mask(), dtype=torch.bool, device=device)
            with torch.no_grad():
                logits, value = model.both(x)
                distribution = Categorical(logits=logits.masked_fill(~mask, -1e9))
                action = distribution.sample()
            states.append(x); masks.append(mask); actions.append(action)
            old_logp.append(distribution.log_prob(action)); values.append(value)
            obs, reward, done = env.step(int(action)); rewards.append(reward); dones.append(done)
            if done: obs = env.reset()
            processed += 1
        with torch.no_grad():
            _, bootstrap = model.both(torch.tensor(obs, dtype=torch.float32, device=device))
        advantage = torch.zeros(len(rewards), device=device); gae = 0.0
        for t in reversed(range(len(rewards))):
            next_value = bootstrap if t == len(rewards)-1 else values[t+1]
            continuation = 0.0 if dones[t] else 1.0
            delta = rewards[t] + .99*next_value*continuation - values[t]
            gae = delta + .99*.95*continuation*gae; advantage[t] = gae
        returns = advantage + torch.stack(values)
        advantage = (advantage-advantage.mean())/(advantage.std(unbiased=False)+1e-8)
        x, mask, act, old = torch.stack(states), torch.stack(masks), torch.stack(actions), torch.stack(old_logp)
        for _ in range(4):
            permutation = torch.randperm(len(states), device=device)
            for idx in permutation.split(128):
                logits, value = model.both(x[idx]); distribution = Categorical(logits=logits.masked_fill(~mask[idx], -1e9))
                ratio = (distribution.log_prob(act[idx])-old[idx]).exp()
                loss = -torch.minimum(ratio*advantage[idx], ratio.clamp(.8, 1.2)*advantage[idx]).mean()
                loss += .5*(value-returns[idx]).square().mean()-.01*distribution.entropy().mean()
                optimizer.zero_grad(); loss.backward(); nn.utils.clip_grad_norm_(model.parameters(), .5); optimizer.step()
        if processed % 10240 < 512:
            print(f"steps={processed} rollout_reward={sum(rewards):.3f}", flush=True)
    output = Path(args.output or "work/ChallengeTraining/Boss_"+args.planet.capitalize()+".onnx"); output.parent.mkdir(parents=True, exist_ok=True)
    model = model.cpu().eval()
    torch.save(model.state_dict(), output.with_suffix(".pt"))
    torch.onnx.export(model, torch.zeros(1, 14), output, input_names=["observations"], output_names=["logits"], opset_version=13, dynamo=False)
    print(f"Optimized policy exported to {output}. Evaluate before assigning it to the Unity Boss Definition.")

if __name__ == "__main__":
    main()
