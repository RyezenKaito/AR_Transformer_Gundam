# -*- coding: utf-8 -*-
"""
Generate 3 publication-grade 300-DPI diagrams for the complete IUH Word Report & PPTX:
  1. fig_system_4layer_arch.png     - 4-Layer System Architecture
  2. fig_docker_cloud_deployment.png - Docker Compose + Render Cloud Online 4P Architecture
  3. fig_bgm_combat_stateflow.png   - Dynamic Cyber-Mecha BGM & Boss 50% HP Audition Stateflow
"""
import os
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import FancyBboxPatch, FancyArrowPatch

OUT_DIR = r"D:\AR_Transformer_Gundam\Tools\BuildSlides\_report_figures"
os.makedirs(OUT_DIR, exist_ok=True)

plt.rcParams["font.sans-serif"] = ["Segoe UI", "DejaVu Sans", "Arial"]
plt.rcParams["axes.unicode_minus"] = False

NAVY   = "#0E2252"
BLUE   = "#1B3C8B"
SKY    = "#0284C7"
CYAN   = "#0EA5E9"
GOLD   = "#D97706"
GREEN  = "#15803D"
CRIMSON= "#BE123C"
PURPLE = "#6D28D9"
SLATE  = "#334155"
MUTED  = "#64748B"
BG     = "#FFFFFF"


def box(ax, x, y, w, h, title, body="", fc="#F1F5F9", ec=BLUE, tc=NAVY, lw=1.8, title_sz=10.5, body_sz=8.6, rad=0.02):
    p = FancyBboxPatch((x, y), w, h, boxstyle=f"round,pad=0.008,rounding_size={rad}",
                       facecolor=fc, edgecolor=ec, linewidth=lw, zorder=3)
    ax.add_patch(p)
    if body:
        ax.text(x + w / 2, y + h * 0.72, title, ha="center", va="center",
                fontsize=title_sz, fontweight="bold", color=tc, zorder=4)
        ax.text(x + w / 2, y + h * 0.34, body, ha="center", va="center",
                fontsize=body_sz, color=SLATE, linespacing=1.28, zorder=4)
    else:
        ax.text(x + w / 2, y + h / 2, title, ha="center", va="center",
                fontsize=title_sz, fontweight="bold", color=tc, zorder=4)


def arrow(ax, x1, y1, x2, y2, color=BLUE, lw=1.8, label="", lx=None, ly=None, style="-|>", rad=0.0):
    ar = FancyArrowPatch((x1, y1), (x2, y2), arrowstyle=style, mutation_scale=13,
                         color=color, linewidth=lw, connectionstyle=f"arc3,rad={rad}", zorder=5)
    ax.add_patch(ar)
    if label:
        tx = lx if lx is not None else (x1 + x2) / 2
        ty = ly if ly is not None else (y1 + y2) / 2 + 0.018
        ax.text(tx, ty, label, ha="center", va="center", fontsize=8.0, fontweight="bold",
                color=color, bbox=dict(boxstyle="round,pad=0.18", fc="#FFFFFF", ec=color, lw=0.8), zorder=6)


def make_system_4layer():
    fig, ax = plt.subplots(figsize=(13.2, 7.4), dpi=300)
    fig.patch.set_facecolor(BG)
    ax.set_facecolor(BG)
    ax.set_xlim(0, 1)
    ax.set_ylim(0, 1)
    ax.axis("off")

    # Header bar
    ax.add_patch(FancyBboxPatch((0.02, 0.90), 0.96, 0.08, boxstyle="round,pad=0.005,rounding_size=0.012",
                                facecolor=BLUE, edgecolor="none", zorder=2))
    ax.text(0.50, 0.942, "KIẾN TRÚC TỔNG THỂ 4 TẦNG — HỆ THỐNG AR_TRANSFORMER_GUNDAM",
            ha="center", va="center", fontsize=14, fontweight="bold", color="#FFFFFF", zorder=3)
    ax.text(0.50, 0.914, "Unity 6 URP 17.5  ·  Unity Inference Engine (Sentis CPU)  ·  Docker FastAPI + WebSocket  ·  PostgreSQL 16",
            ha="center", va="center", fontsize=9.2, color="#DBEAFE", zorder=3)

    # Layer 1: Client Unity 6
    ax.add_patch(FancyBboxPatch((0.02, 0.61), 0.96, 0.25, boxstyle="round,pad=0.006,rounding_size=0.015",
                                facecolor="#EFF6FF", edgecolor=BLUE, linewidth=1.8, zorder=1))
    ax.text(0.035, 0.835, "TẦNG 1: CLIENT GAME 3D — UNITY 6 (6000.5.8f1 · URP 17.5 · Win64 .EXE)",
            ha="left", va="center", fontsize=10.5, fontweight="bold", color=BLUE, zorder=2)
    box(ax, 0.04, 0.635, 0.21, 0.165, "Xác thực & Sảnh Hangar 3D",
        "AuthOverlay AAA · 3 Gundam 3D\nCửa hàng · Kho đồ · Trang bị 7 slot\nCài đặt Song ngữ VI ↔ EN", fc="#FFFFFF", ec=BLUE)
    box(ax, 0.27, 0.635, 0.22, 0.165, "Chiến Đấu & Hologram 3D",
        "4 Chế độ: Chiến dịch (30 màn),\nTập luyện (mở 6 Pin), Thử thách,\nĐấu trường Online 4P", fc="#FFFFFF", ec=SKY)
    box(ax, 0.51, 0.635, 0.22, 0.165, "6 Chiến trường & Audition Boss",
        "City · Warehouse · Desert\nHarbor · Volcano · Orbital\nLãnh Địa Boss 50% HP Audition", fc="#FFFFFF", ec=CRIMSON)
    box(ax, 0.75, 0.635, 0.21, 0.165, "Nhạc nền Động & Tân thủ",
        "GundamBgmManager (6 WAV Stereo)\nCrossfade · Duck Pause/Audition\nTutorial Spotlight Tân thủ", fc="#FFFFFF", ec=GOLD)

    # Layer 2: Deep Learning Offline Inference
    ax.add_patch(FancyBboxPatch((0.02, 0.34), 0.46, 0.22, boxstyle="round,pad=0.006,rounding_size=0.015",
                                facecolor="#F5F3FF", edgecolor=PURPLE, linewidth=1.8, zorder=1))
    ax.text(0.035, 0.535, "TẦNG 2A: DEEP LEARNING OFFLINE (SENTIS CPU)",
            ha="left", va="center", fontsize=10.0, fontweight="bold", color=PURPLE, zorder=2)
    box(ax, 0.04, 0.36, 0.21, 0.145, "GundamSkillAdvisor.onnx",
        "PPO+GRU (434.8 KB · 96.9K params)\n40-dim + History 6×6 · 0.393 ms\nGợi ý Skill + P(Win) + XAI + [F4]",
        fc="#FFFFFF", ec=PURPLE, tc=PURPLE, title_sz=9.5, body_sz=8.0)
    box(ax, 0.265, 0.36, 0.195, 0.145, "GundamBotPolicy.onnx",
        "Enemy Bot AI (253.5 KB)\nĐiều khiển Quái & Boss 6 chiêu\nAI Trợ lý đối đầu Boss AI",
        fc="#FFFFFF", ec=PURPLE, tc=PURPLE, title_sz=9.5, body_sz=8.0)

    # Layer 2B: Network Sync Client
    ax.add_patch(FancyBboxPatch((0.50, 0.34), 0.48, 0.22, boxstyle="round,pad=0.006,rounding_size=0.015",
                                facecolor="#ECFDF5", edgecolor=GREEN, linewidth=1.8, zorder=1))
    ax.text(0.515, 0.535, "TẦNG 2B: ĐỒNG BỘ MẠNG & ĐA PHIÊN (CLOUD CLIENT)",
            ha="left", va="center", fontsize=10.0, fontweight="bold", color=GREEN, zorder=2)
    box(ax, 0.52, 0.36, 0.21, 0.145, "CloudSyncClient & Auth",
        "HTTPS REST + Bearer Token 30d\nLưu hồ sơ theo tài khoản\nIsSecondaryInstance (2 cửa sổ)",
        fc="#FFFFFF", ec=GREEN, tc=GREEN, title_sz=9.5, body_sz=8.0)
    box(ax, 0.745, 0.36, 0.215, 0.145, "OnlineSquad & BattleSync",
        "Phòng 4P Mã mời 4 ký tự\nWebSocket Real-time HP/DMG\nCo-op (+15% thưởng) & PvP",
        fc="#FFFFFF", ec=GREEN, tc=GREEN, title_sz=9.5, body_sz=8.0)

    # Layer 3 & 4: Docker FastAPI + PostgreSQL 16
    ax.add_patch(FancyBboxPatch((0.02, 0.04), 0.56, 0.24, boxstyle="round,pad=0.006,rounding_size=0.015",
                                facecolor="#FEF3C7", edgecolor=GOLD, linewidth=1.8, zorder=1))
    ax.text(0.035, 0.255, "TẦNG 3: DOCKER CONTAINER API — FASTAPI + UVICORN (python:3.12-slim)",
            ha="left", va="center", fontsize=10.0, fontweight="bold", color="#92400E", zorder=2)
    box(ax, 0.04, 0.065, 0.175, 0.155, "Auth & Bảo mật",
        "PBKDF2-SHA256 + Salt\n/api/auth/register & login\nChống trùng thưởng",
        fc="#FFFFFF", ec=GOLD, tc="#92400E", title_sz=9.3, body_sz=8.0)
    box(ax, 0.23, 0.065, 0.175, 0.155, "17 REST Endpoints",
        "/health · /api/players\n/api/rooms · /join · /ready\n/battle/init · /hit · /self",
        fc="#FFFFFF", ec=GOLD, tc="#92400E", title_sz=9.3, body_sz=8.0)
    box(ax, 0.42, 0.065, 0.145, 0.155, "2 WebSocket & Web",
        "/ws/{player_id}\n/ws/dashboard\nAdmin Console (/)",
        fc="#FFFFFF", ec=GOLD, tc="#92400E", title_sz=9.3, body_sz=8.0)

    ax.add_patch(FancyBboxPatch((0.60, 0.04), 0.38, 0.24, boxstyle="round,pad=0.006,rounding_size=0.015",
                                facecolor="#F0F9FF", edgecolor=SKY, linewidth=1.8, zorder=1))
    ax.text(0.615, 0.255, "TẦNG 4: DOCKER DB — POSTGRESQL 16",
            ha="left", va="center", fontsize=10.0, fontweight="bold", color=SKY, zorder=2)
    box(ax, 0.62, 0.065, 0.34, 0.155, "gundam_cloud_db (postgres:16-alpine · Port 5432)",
        "4 Bảng: accounts · players · transactions · live_config\nPersistent Volume: gundam_pgdata  |  Healthcheck: pg_isready\nTriển khai thực tế: https://gundam-cloud-api.onrender.com",
        fc="#FFFFFF", ec=SKY, tc=NAVY, title_sz=9.4, body_sz=8.1)

    # Connecting arrows
    arrow(ax, 0.25, 0.61, 0.25, 0.56, color=PURPLE, label="Tensor 40d + 6×6", lx=0.17, ly=0.585, style="<->")
    arrow(ax, 0.74, 0.61, 0.74, 0.56, color=GREEN, label="State / Room UI", lx=0.83, ly=0.585, style="<->")
    arrow(ax, 0.66, 0.34, 0.36, 0.28, color=GOLD, label="HTTPS REST + WSS", lx=0.52, ly=0.312, style="<->")
    arrow(ax, 0.58, 0.14, 0.60, 0.14, color=SKY, style="<->")

    plt.tight_layout(pad=0.2)
    plt.savefig(os.path.join(OUT_DIR, "fig_system_4layer_arch.png"), dpi=300, facecolor=BG)
    plt.close(fig)


def make_docker_cloud():
    fig, ax = plt.subplots(figsize=(13.2, 6.8), dpi=300)
    fig.patch.set_facecolor(BG)
    ax.set_facecolor(BG)
    ax.set_xlim(0, 1)
    ax.set_ylim(0, 1)
    ax.axis("off")

    ax.add_patch(FancyBboxPatch((0.02, 0.89), 0.96, 0.085, boxstyle="round,pad=0.005,rounding_size=0.012",
                                facecolor=NAVY, edgecolor="none", zorder=2))
    ax.text(0.50, 0.942, "KIẾN TRÚC ỨNG DỤNG DOCKER COMPOSE & TRIỂN KHAI CLOUD ONLINE 4P",
            ha="center", va="center", fontsize=13.5, fontweight="bold", color="#FFFFFF", zorder=3)
    ax.text(0.50, 0.910, "Đóng gói chuẩn hóa Local Docker (Backend/docker-compose.yml) ↔ Cloud Production (gundam-cloud-api.onrender.com)",
            ha="center", va="center", fontsize=9.0, color="#BAE6FD", zorder=3)

    # Left: Players (Win64 .exe & Unity Editor)
    ax.add_patch(FancyBboxPatch((0.02, 0.08), 0.26, 0.76, boxstyle="round,pad=0.006,rounding_size=0.015",
                                facecolor="#EFF6FF", edgecolor=BLUE, linewidth=1.6, zorder=1))
    ax.text(0.15, 0.81, "NGƯỜI CHƠI (CLIENTS)", ha="center", va="center", fontsize=10.5, fontweight="bold", color=BLUE)
    box(ax, 0.04, 0.58, 0.22, 0.19, "Máy 1 (Chủ phòng)",
        "Transformer_Gundam.exe\nĐăng nhập tài khoản riêng\nTạo phòng → Mã mời 4 ký tự", fc="#FFFFFF", ec=BLUE, title_sz=9.8, body_sz=8.2)
    box(ax, 0.04, 0.34, 0.22, 0.19, "Máy 2..4 (Bạn bè)",
        "Transformer_Gundam.exe\nNhập mã 4 ký tự → Sẵn sàng\nChơi qua Internet khác Wi-Fi", fc="#FFFFFF", ec=SKY, title_sz=9.8, body_sz=8.2)
    box(ax, 0.04, 0.11, 0.22, 0.18, "Web Admin Console",
        "Trình duyệt mở URL /\nGiám sát người chơi Online,\nphòng 4P & giao dịch live", fc="#FFFFFF", ec=GREEN, title_sz=9.8, body_sz=8.2)

    # Center: Docker Engine / Render Cloud
    ax.add_patch(FancyBboxPatch((0.35, 0.08), 0.63, 0.76, boxstyle="round,pad=0.006,rounding_size=0.015",
                                facecolor="#F8FAFC", edgecolor=SKY, linewidth=2.0, linestyle="--", zorder=1))
    ax.text(0.665, 0.81, "DOCKER ENGINE / RENDER CLOUD (https://gundam-cloud-api.onrender.com)",
            ha="center", va="center", fontsize=10.3, fontweight="bold", color=SKY)

    # Container 1: API
    ax.add_patch(FancyBboxPatch((0.38, 0.44), 0.57, 0.32, boxstyle="round,pad=0.006,rounding_size=0.015",
                                facecolor="#FEF3C7", edgecolor=GOLD, linewidth=1.8, zorder=2))
    ax.text(0.40, 0.735, "CONTAINER 1: gundam_cloud_api  (Dockerfile: python:3.12-slim · Port 8000)",
            ha="left", va="center", fontsize=9.8, fontweight="bold", color="#92400E", zorder=3)
    box(ax, 0.40, 0.47, 0.165, 0.22, "FastAPI + Uvicorn",
        "17 REST API Endpoints\nPydantic Validation\nHealthcheck /health (15s)", fc="#FFFFFF", ec=GOLD, tc="#92400E", title_sz=9.2, body_sz=7.9)
    box(ax, 0.585, 0.47, 0.17, 0.22, "ConnectionManager",
        "WebSocket /ws/{id}\nWebSocket /ws/dashboard\nBroadcast HP/DMG 4P", fc="#FFFFFF", ec=GOLD, tc="#92400E", title_sz=9.2, body_sz=7.9)
    box(ax, 0.775, 0.47, 0.155, 0.22, "Auth & Room Engine",
        "PBKDF2-SHA256 + Salt\nToken 30 ngày\nQuản lý phòng tối đa 4P", fc="#FFFFFF", ec=GOLD, tc="#92400E", title_sz=9.2, body_sz=7.9)

    # Container 2: DB
    ax.add_patch(FancyBboxPatch((0.38, 0.11), 0.57, 0.26, boxstyle="round,pad=0.006,rounding_size=0.015",
                                facecolor="#E0F2FE", edgecolor=BLUE, linewidth=1.8, zorder=2))
    ax.text(0.40, 0.345, "CONTAINER 2: gundam_cloud_db  (Image: postgres:16-alpine · Port 5432 · depends_on: service_healthy)",
            ha="left", va="center", fontsize=9.3, fontweight="bold", color=BLUE, zorder=3)
    box(ax, 0.40, 0.135, 0.33, 0.17, "PostgreSQL 16 Schema (4 Bảng)",
        "accounts (tài khoản & hash) · players (tiến độ, kho đồ)\ntransactions (nhật ký thưởng) · live_config (cấu hình từ xa)",
        fc="#FFFFFF", ec=BLUE, tc=NAVY, title_sz=9.2, body_sz=7.9)
    box(ax, 0.75, 0.135, 0.18, 0.17, "Docker Volume",
        "gundam_pgdata\nBền vững khi restart\npg_isready (5s)",
        fc="#FFFFFF", ec=SKY, tc=SKY, title_sz=9.2, body_sz=7.9)

    # Arrows
    arrow(ax, 0.26, 0.67, 0.38, 0.62, color=BLUE, label="HTTPS / WSS", lx=0.315, ly=0.675, style="<->")
    arrow(ax, 0.26, 0.43, 0.38, 0.54, color=SKY, label="Room Sync", lx=0.315, ly=0.455, style="<->")
    arrow(ax, 0.26, 0.20, 0.38, 0.49, color=GREEN, label="WS Live", lx=0.315, ly=0.29, style="<->")
    arrow(ax, 0.665, 0.44, 0.665, 0.37, color=BLUE, label="Psycopg3 Pool (TCP 5432)", lx=0.665, ly=0.405, style="<->")

    plt.tight_layout(pad=0.2)
    plt.savefig(os.path.join(OUT_DIR, "fig_docker_cloud_deployment.png"), dpi=300, facecolor=BG)
    plt.close(fig)


def make_bgm_combat_flow():
    fig, ax = plt.subplots(figsize=(13.2, 5.4), dpi=300)
    fig.patch.set_facecolor(BG)
    ax.set_facecolor(BG)
    ax.set_xlim(0, 1)
    ax.set_ylim(0, 1)
    ax.axis("off")

    ax.add_patch(FancyBboxPatch((0.02, 0.86), 0.96, 0.11, boxstyle="round,pad=0.005,rounding_size=0.012",
                                facecolor=BLUE, edgecolor="none", zorder=2))
    ax.text(0.50, 0.928, "MÁY TRẠNG THÁI NHẠC NỀN ĐỘNG CYBER-MECHA BGM & LÃNH ĐỊA BOSS AUDITION 50% HP",
            ha="center", va="center", fontsize=13.0, fontweight="bold", color="#FFFFFF", zorder=3)
    ax.text(0.50, 0.888, "GundamBgmManager.cs (Dual A/B Equal-Power Crossfade · 6 Track WAV 44.1 kHz Stereo · Phím tắt [M])",
            ha="center", va="center", fontsize=9.0, color="#DBEAFE", zorder=3)

    box(ax, 0.03, 0.48, 0.15, 0.26, "1. LOGIN TITLE",
        "BGM_Login_Title\n5.30 MB · 118 BPM\nCyber-Synth Mở màn", fc="#EFF6FF", ec=BLUE, title_sz=9.4, body_sz=8.0)
    box(ax, 0.22, 0.48, 0.16, 0.26, "2. LOBBY HANGAR",
        "BGM_Lobby_Hangar\n5.98 MB · 108 BPM\nHangar · Shop · Weaponry", fc="#ECFEFF", ec=SKY, title_sz=9.4, body_sz=8.0)
    box(ax, 0.42, 0.56, 0.17, 0.23, "3A. BATTLE COMBAT",
        "BGM_Battle_Combat\n4.61 MB · 142 BPM\nChiến dịch / Tập luyện", fc="#F0FDF4", ec=GREEN, title_sz=9.4, body_sz=8.0)
    box(ax, 0.42, 0.24, 0.17, 0.24, "3B. BOSS THEME",
        "BGM_Battle_Boss\n3.94 MB · 156 BPM\nBoss / Challenge / Lv≥15", fc="#FFF1F2", ec=CRIMSON, title_sz=9.4, body_sz=8.0)
    box(ax, 0.64, 0.24, 0.16, 0.24, "4. AUDITION 50% HP",
        "BossDomainController\nTự Duck BGM → 0%\nNhạc nhịp điệu 4 làn phím", fc="#FEF3C7", ec=GOLD, tc="#92400E", title_sz=9.4, body_sz=8.0)
    box(ax, 0.83, 0.56, 0.145, 0.23, "5A. VICTORY",
        "BGM_Victory_Fanfare\n1.58 MB Stinger\nChiến thắng", fc="#ECFDF5", ec=GREEN, title_sz=9.3, body_sz=8.0)
    box(ax, 0.83, 0.24, 0.145, 0.24, "5B. DEFEAT",
        "BGM_Defeat_Tension\n1.92 MB Stinger\nThất bại / Thử lại", fc="#FEF2F2", ec=CRIMSON, title_sz=9.3, body_sz=8.0)

    # Bottom bar: realtime ducking rules
    box(ax, 0.03, 0.05, 0.94, 0.13, "BỘ ĐIỀU CHỈNH ĐỘNG THỜI GIAN THỰC (REAL-TIME MIXER)",
        "Tạm dừng (Pause): Duck BGM xuống 35%  |  Boss ≤ 50% HP hoặc Full Burst 5/5: Tăng cường độ Climax (+15%)  |  Phím [M] hoặc Cài đặt: Bật/Tắt & chỉnh 0–100% độc lập",
        fc="#F8FAFC", ec=SLATE, tc=NAVY, title_sz=9.4, body_sz=8.3)

    arrow(ax, 0.18, 0.61, 0.22, 0.61, color=BLUE)
    arrow(ax, 0.38, 0.65, 0.42, 0.67, color=GREEN)
    arrow(ax, 0.38, 0.54, 0.42, 0.38, color=CRIMSON)
    arrow(ax, 0.59, 0.36, 0.64, 0.36, color=GOLD, label="HP≤50%", lx=0.615, ly=0.41)
    arrow(ax, 0.59, 0.67, 0.83, 0.67, color=GREEN)
    arrow(ax, 0.80, 0.42, 0.83, 0.62, color=GREEN)
    arrow(ax, 0.80, 0.34, 0.83, 0.34, color=CRIMSON)

    plt.tight_layout(pad=0.2)
    plt.savefig(os.path.join(OUT_DIR, "fig_bgm_combat_stateflow.png"), dpi=300, facecolor=BG)
    plt.close(fig)


if __name__ == "__main__":
    make_system_4layer()
    make_docker_cloud()
    make_bgm_combat_flow()
    print("ALL_3_DIAGRAMS_GENERATED_OK")
