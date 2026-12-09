"""
PyTorch Neural Architecture for AR_Transformer_Gundam Deep Tactical Skill Advisor v2.0.
100% Unity Inference Engine (Sentis 2.6.1, ONNX Opset 15) compatible:
  - UnrolledGRUCell using pure Linear + Sigmoid + Tanh (zero native nn.GRU op risk)
  - MLP + LayerNorm + ResBlock state encoder
  - Multi-Head Outputs:
      1) skill_logits  [B, 4]  (masked policy logits)
      2) q_values      [B, 4]  (Dueling per-action expected win probability in [0, 1] for joint (Skill, Target) optimization)
      3) win_prob      [B, 1]  (overall state win probability V(s) in [0, 1])
      4) reason_logits [B, 6]  (Skill-Conditioned XAI Head taking Concat([fused(128), skill_probs(4)]) -> 0% conflict!)
"""
from __future__ import annotations

import torch
import torch.nn as nn
import torch.nn.functional as F

from advisor_env import HISTORY_DIM, HISTORY_LEN, NUM_REASONS, NUM_SKILLS, STATE_DIM


class UnrolledGRUCell(nn.Module):
    """Sentis-safe explicit GRU cell using only Linear, Sigmoid, Tanh, Mul, Add."""

    def __init__(self, input_size: int, hidden_size: int):
        super().__init__()
        self.hidden_size = hidden_size
        self.x2h = nn.Linear(input_size, 3 * hidden_size)
        self.h2h = nn.Linear(hidden_size, 3 * hidden_size)

    def forward(self, x: torch.Tensor, h: torch.Tensor) -> torch.Tensor:
        gx = self.x2h(x)
        gh = self.h2h(h)
        d = self.hidden_size
        x_r, x_z, x_n = gx[:, :d], gx[:, d : 2 * d], gx[:, 2 * d :]
        h_r, h_z, h_n = gh[:, :d], gh[:, d : 2 * d], gh[:, 2 * d :]
        r = torch.sigmoid(x_r + h_r)
        z = torch.sigmoid(x_z + h_z)
        n = torch.tanh(x_n + r * h_n)
        return (1.0 - z) * n + z * h


class ResBlock(nn.Module):
    def __init__(self, dim: int):
        super().__init__()
        self.fc1 = nn.Linear(dim, dim)
        self.ln1 = nn.LayerNorm(dim)
        self.fc2 = nn.Linear(dim, dim)
        self.ln2 = nn.LayerNorm(dim)

    def forward(self, x: torch.Tensor) -> torch.Tensor:
        out = F.relu(self.ln1(self.fc1(x)))
        out = self.ln2(self.fc2(out))
        return F.relu(x + out)


class PlayerSkillAdvisorNet(nn.Module):
    """
    Multi-Branch & Multi-Head Tactical Skill Advisor Network.
    Inputs:
      - state:        [B, 40]
      - boss_history: [B, 6, 6]
      - action_mask:  [B, 4]
    Outputs:
      - skill_logits:  [B, 4]
      - q_values:      [B, 4]
      - win_prob:      [B, 1]
      - reason_logits: [B, 6]
    """

    def __init__(
        self,
        state_dim: int = STATE_DIM,
        hist_dim: int = HISTORY_DIM,
        num_skills: int = NUM_SKILLS,
        num_reasons: int = NUM_REASONS,
    ):
        super().__init__()
        self.state_dim = state_dim
        self.hist_dim = hist_dim
        self.num_skills = num_skills
        self.num_reasons = num_reasons
        self.hidden_state = 128
        self.hidden_gru = 48

        self.state_proj = nn.Sequential(
            nn.Linear(state_dim, self.hidden_state),
            nn.LayerNorm(self.hidden_state),
            nn.ReLU(),
        )
        self.state_res = ResBlock(self.hidden_state)
        self.gru_cell = UnrolledGRUCell(hist_dim, self.hidden_gru)

        self.fusion = nn.Sequential(
            nn.Linear(self.hidden_state + self.hidden_gru, 128),
            nn.LayerNorm(128),
            nn.ReLU(),
            nn.Linear(128, 128),
            nn.LayerNorm(128),
            nn.ReLU(),
        )

        self.policy_head = nn.Linear(128, num_skills)
        self.value_head = nn.Linear(128, 1)
        self.advantage_head = nn.Linear(128, num_skills)

        # Skill-Conditioned XAI Head: takes fused(128) + skill_probs(4) = 132 dims -> 0% Policy/XAI conflict!
        self.reason_head = nn.Sequential(
            nn.Linear(128 + num_skills, 64),
            nn.LayerNorm(64),
            nn.ReLU(),
            nn.Linear(64, num_reasons),
        )

    def encode(self, state: torch.Tensor, boss_history: torch.Tensor) -> torch.Tensor:
        s_feat = self.state_res(self.state_proj(state))
        h = torch.zeros((state.shape[0], self.hidden_gru), dtype=state.dtype, device=state.device)
        for t in range(HISTORY_LEN):
            h = self.gru_cell(boss_history[:, t, :], h)
        return self.fusion(torch.cat([s_feat, h], dim=1))

    def forward(
        self,
        state: torch.Tensor,
        boss_history: torch.Tensor,
        action_mask: torch.Tensor,
    ):
        fused = self.encode(state, boss_history)

        raw_logits = self.policy_head(fused)
        masked_logits = raw_logits * action_mask + (1.0 - action_mask) * (-1e4)

        # Dueling Q-Head: V(s) + (A(s,a) - mean_valid(A(s,.))) passed through sigmoid -> [0, 1] win expectation
        val_logit = self.value_head(fused)  # [B, 1]
        win_prob = torch.sigmoid(val_logit)

        raw_adv = self.advantage_head(fused)  # [B, 4]
        valid_count = torch.clamp(torch.sum(action_mask, dim=1, keepdim=True), min=1.0)
        mean_adv = torch.sum(raw_adv * action_mask, dim=1, keepdim=True) / valid_count
        q_logits = val_logit + (raw_adv - mean_adv)
        q_values = torch.sigmoid(q_logits) * action_mask

        # Skill-Conditioned XAI Reason Head
        skill_probs = torch.softmax(masked_logits, dim=1)
        reason_logits = self.reason_head(torch.cat([fused, skill_probs], dim=1))

        return masked_logits, q_values, win_prob, reason_logits

    def forward_reason_for_action(
        self,
        state: torch.Tensor,
        boss_history: torch.Tensor,
        action_onehot: torch.Tensor,
    ) -> torch.Tensor:
        """Used during supervised auxiliary XAI training to condition reason_head on the exact chosen skill."""
        fused = self.encode(state, boss_history)
        return self.reason_head(torch.cat([fused, action_onehot], dim=1))
