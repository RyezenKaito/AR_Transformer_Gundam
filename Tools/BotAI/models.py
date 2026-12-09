"""
PyTorch Neural Architectures for AR_Transformer_Gundam Progressive Deep Bot AI.
All architectures use 100% Unity Inference Engine (Sentis 2.6.1) compatible ONNX ops
(explicitly unrolled GRUCell, Linear, LayerNorm, ReLU, Sigmoid, Tanh, Concat, Mul, Add).
"""
from __future__ import annotations

import torch
import torch.nn as nn
import torch.nn.functional as F

from sim_env import HISTORY_DIM, HISTORY_LEN, NUM_ACTIONS, STATE_DIM


class UnrolledGRUCell(nn.Module):
    """Exact GRU cell math using pure Linear + Sigmoid + Tanh for 100% Sentis ONNX opset-15 safety."""

    def __init__(self, input_size: int, hidden_size: int):
        super().__init__()
        self.hidden_size = hidden_size
        self.x2h = nn.Linear(input_size, 3 * hidden_size)
        self.h2h = nn.Linear(hidden_size, 3 * hidden_size)

    def forward(self, x: torch.Tensor, h: torch.Tensor) -> torch.Tensor:
        gx = self.x2h(x)
        gh = self.h2h(h)
        h_dim = self.hidden_size
        x_r, x_z, x_n = gx[:, :h_dim], gx[:, h_dim : 2 * h_dim], gx[:, 2 * h_dim :]
        h_r, h_z, h_n = gh[:, :h_dim], gh[:, h_dim : 2 * h_dim], gh[:, 2 * h_dim :]
        r = torch.sigmoid(x_r + h_r)
        z = torch.sigmoid(x_z + h_z)
        n = torch.tanh(x_n + r * h_n)
        return (1.0 - z) * n + z * h


class PpoGruBotNet(nn.Module):
    """
    Difficulty-Conditioned PPO + Unrolled GRU Opponent Encoder.
    Inputs:
      - state:       [B, 32]   (index 21 = difficultyNorm = level / 30)
      - opp_history: [B, 6, 6] (last 6 player turns)
      - action_mask: [B, 6]    (1 = valid, 0 = masked)
    Outputs:
      - logits:      [B, 6]    (masked action logits ready for Temperature Softmax)
      - value:       [B, 1]    (state value estimate V(s))
    """

    def __init__(self, state_dim: int = STATE_DIM, hist_dim: int = HISTORY_DIM, num_actions: int = NUM_ACTIONS):
        super().__init__()
        self.hidden_state = 128
        self.hidden_gru = 48

        self.state_enc = nn.Sequential(
            nn.Linear(state_dim, self.hidden_state),
            nn.LayerNorm(self.hidden_state),
            nn.ReLU(),
            nn.Linear(self.hidden_state, self.hidden_state),
            nn.LayerNorm(self.hidden_state),
            nn.ReLU(),
        )
        self.gru_cell = UnrolledGRUCell(hist_dim, self.hidden_gru)

        self.fusion = nn.Sequential(
            nn.Linear(self.hidden_state + self.hidden_gru, 128),
            nn.LayerNorm(128),
            nn.ReLU(),
        )
        self.policy_head = nn.Linear(128, num_actions)
        self.value_head = nn.Linear(128, 1)

    def forward(
        self,
        state: torch.Tensor,
        opp_history: torch.Tensor,
        action_mask: torch.Tensor,
    ):
        s_feat = self.state_enc(state)

        # Unrolled 6-step GRU over player history [B, 6, 6]
        h = torch.zeros((state.shape[0], self.hidden_gru), dtype=state.dtype, device=state.device)
        for t in range(HISTORY_LEN):
            h = self.gru_cell(opp_history[:, t, :], h)

        # Opponent-Awareness Gating alpha(L) = clamp((level - 10) / 15, 0, 1)
        # state[:, 21] = level / 30 -> level = state[:, 21] * 30
        level_est = state[:, 21:22] * 30.0
        alpha = torch.clamp((level_est - 10.0) / 15.0, 0.0, 1.0)
        h_gated = h * alpha

        fused = self.fusion(torch.cat([s_feat, h_gated], dim=1))
        raw_logits = self.policy_head(fused)
        # Safe ONNX masking: keep valid logits untouched, push invalid logits to -1e4
        masked_logits = raw_logits * action_mask + (1.0 - action_mask) * (-1e4)
        value = self.value_head(fused)
        return masked_logits, value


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


class AlphaZeroPolicyValueNet(nn.Module):
    """
    Expectimax-AlphaZero-lite Dual-Head Residual Policy-Value Network.
    Inputs:
      - state:       [B, 32]
      - opp_history: [B, 6, 6]
      - action_mask: [B, 6]
    Outputs:
      - logits:      [B, 6]  (prior policy logits, masked)
      - value:       [B, 1]  (win value in [-1, 1] via tanh)
    """

    def __init__(self, state_dim: int = STATE_DIM, hist_dim: int = HISTORY_DIM, num_actions: int = NUM_ACTIONS):
        super().__init__()
        in_dim = state_dim + HISTORY_LEN * hist_dim
        dim = 128
        self.input_proj = nn.Sequential(
            nn.Linear(in_dim, dim),
            nn.LayerNorm(dim),
            nn.ReLU(),
        )
        self.block1 = ResBlock(dim)
        self.block2 = ResBlock(dim)
        self.policy_head = nn.Linear(dim, num_actions)
        self.value_head = nn.Linear(dim, 1)

    def forward(
        self,
        state: torch.Tensor,
        opp_history: torch.Tensor,
        action_mask: torch.Tensor,
    ):
        hist_flat = opp_history.reshape(state.shape[0], HISTORY_LEN * HISTORY_DIM)
        x = self.input_proj(torch.cat([state, hist_flat], dim=1))
        x = self.block1(x)
        x = self.block2(x)
        raw_logits = self.policy_head(x)
        masked_logits = raw_logits * action_mask + (1.0 - action_mask) * (-1e4)
        value = torch.tanh(self.value_head(x))
        return masked_logits, value
