"""
Modern Cyber-Mecha Anime Electronic-Rock / Synthwave / DnB BGM Synthesizer for AR_Transformer_Gundam.
Inspired by Punishing: Gray Raven (Vanguard Sound), Honkai: Star Rail, Gundam 00 / Witch from Mercury,
and Cyberpunk 2077 — ZERO military march / brass band sound!

Generates 6 Stereo 44.1 kHz lossless WAV tracks into Assets/GundamLobby/Audio/Resources/BGM/:
  1. BGM_Login_Title.wav      (122 BPM · F#m · Lush Space Synthwave + Sidechain Supersaw + Crystal Plucks)
  2. BGM_Lobby_Hangar.wav     (108 BPM · Am  · Sleek Sci-Fi Neon Hangar Chill-Tech Groove + FM Bells + Deep Sub)
  3. BGM_Battle_Combat.wav    (140 BPM · Em  · High-Energy Anime Cyber-Rock + Electro Drop + Soaring Synth Lead)
  4. BGM_Battle_Boss.wav      (164 BPM · Cm  · Intense Cyber-Mecha Drum & Bass + Reese Bass + Shredding Lead)
  5. BGM_Victory_Fanfare.wav  (128 BPM · E Maj9 · Sleek Futuristic Victory Chord Bloom + Shimmer Arpeggio)
  6. BGM_Defeat_Tension.wav   ( 84 BPM · Cm9 · Atmospheric Sci-Fi Glass Piano + Deep Ambient Sub)
"""
from __future__ import annotations

import math
import os
import wave
from typing import Sequence, Tuple

import numpy as np
from scipy.signal import butter, sosfilt

SR = 44100
SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
OUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "GundamLobby", "Audio", "Resources", "BGM")
os.makedirs(OUT_DIR, exist_ok=True)


def m2hz(midi: float) -> float:
    return 440.0 * (2.0 ** ((midi - 69.0) / 12.0))


def lp(sig: np.ndarray, cutoff: float, order: int = 2) -> np.ndarray:
    c = float(np.clip(cutoff, 40.0, SR * 0.45))
    return sosfilt(butter(order, c / (SR * 0.5), btype="low", output="sos"), sig, axis=0)


def hp(sig: np.ndarray, cutoff: float, order: int = 2) -> np.ndarray:
    c = float(np.clip(cutoff, 20.0, SR * 0.42))
    return sosfilt(butter(order, c / (SR * 0.5), btype="high", output="sos"), sig, axis=0)


def bp(sig: np.ndarray, lo: float, hi: float, order: int = 2) -> np.ndarray:
    lo_c = float(np.clip(lo, 30.0, SR * 0.40))
    hi_c = float(np.clip(hi, lo_c + 40.0, SR * 0.46))
    return sosfilt(butter(order, [lo_c / (SR * 0.5), hi_c / (SR * 0.5)], btype="band", output="sos"), sig, axis=0)


def band_saw(freq: float, t: np.ndarray, phase0: float = 0.0, max_h: int = 9) -> np.ndarray:
    nh = min(max_h, max(1, int((SR * 0.42) / max(25.0, freq))))
    k = np.arange(1, nh + 1, dtype=np.float64)[:, None]
    signs = ((-1.0) ** (k + 1)) / k
    arg = 2.0 * math.pi * freq * (k * t[None, :]) + phase0 * k
    return np.sum(signs * np.sin(arg), axis=0) * (2.0 / math.pi)


def add_wrap(buf: np.ndarray, start_idx: int, clip: np.ndarray, loop_wrap: bool) -> None:
    L = buf.shape[0]
    N = clip.shape[0]
    if N <= 0:
        return
    if not loop_wrap:
        if start_idx >= L:
            return
        end = min(L, start_idx + N)
        buf[start_idx:end] += clip[: end - start_idx]
        return
    s = start_idx % L
    first = min(N, L - s)
    buf[s : s + first] += clip[:first]
    rem = N - first
    if rem > 0:
        buf[: min(rem, L)] += clip[first : first + min(rem, L)]


def pan_st(mono: np.ndarray, pan: float = 0.0) -> np.ndarray:
    p = (np.clip(pan, -1.0, 1.0) + 1.0) * 0.25 * math.pi
    return np.stack([mono * math.cos(p), mono * math.sin(p)], axis=1)


# ─── MODERN ELECTRONIC / ANIME CYBER-MECHA INSTRUMENTS ───

def synth_supersaw_chord(midis: Sequence[float], dur: float, vel: float = 1.0, cutoff: float = 3600.0, atk: float = 0.04) -> np.ndarray:
    """Lush wide 5-voice stereo EDM/Future-Bass Supersaw chord (zero brassy march feel!)."""
    rel = 0.25
    n = int((dur + rel) * SR)
    t = np.arange(n, dtype=np.float64) / SR
    l_ch = np.zeros(n, dtype=np.float64)
    r_ch = np.zeros(n, dtype=np.float64)
    detunes_l = (-0.011, -0.004, 0.002)
    detunes_r = (-0.002, 0.0045, 0.0115)
    for idx, m in enumerate(midis):
        f = m2hz(m)
        for j, d in enumerate(detunes_l):
            l_ch += band_saw(f * (1.0 + d), t, phase0=idx * 0.9 + j * 1.7, max_h=7)
        for j, d in enumerate(detunes_r):
            r_ch += band_saw(f * (1.0 + d), t, phase0=idx * 1.3 + j * 2.1, max_h=7)
    norm = max(1.0, len(midis) * 3.0)
    stereo = np.stack([l_ch / norm, r_ch / norm], axis=1)
    stereo = hp(lp(stereo, cutoff, order=2), 140.0, order=1)

    env = np.ones(n, dtype=np.float64)
    a_n = max(1, int(min(dur * 0.5, atk) * SR))
    env[:a_n] = np.linspace(0.0, 1.0, a_n) ** 0.8
    d_idx = min(n, int(dur * SR))
    if d_idx < n:
        env[d_idx:] = np.exp(-np.linspace(0.0, 5.0, n - d_idx))
    return stereo * env[:, None] * vel * 0.95


def synth_fm_bell_pluck(midi: float, dur: float, vel: float = 0.8, pan: float = 0.0, bright: float = 1.0) -> np.ndarray:
    """Crystal sci-fi FM glass bell / neon synth pluck (Honkai / PGR vibe)."""
    n = int((dur + 0.35) * SR)
    t = np.arange(n, dtype=np.float64) / SR
    f0 = m2hz(midi)
    mod_env = np.exp(-t * 11.0) * (1.8 * bright)
    mod = np.sin(2.0 * math.pi * (f0 * 2.0) * t) * mod_env + 0.35 * np.sin(2.0 * math.pi * (f0 * 3.0) * t) * np.exp(-t * 18.0)
    car = np.sin(2.0 * math.pi * f0 * t + mod) + 0.22 * np.sin(2.0 * math.pi * f0 * 2.0 * t) * np.exp(-t * 8.0)
    env = np.exp(-t / max(0.07, dur * 0.85))
    a_n = max(1, int(0.004 * SR))
    env[:a_n] *= np.linspace(0.0, 1.0, a_n)
    return pan_st(car * env * vel * 0.45, pan)


def synth_cyber_lead(midi: float, dur: float, vel: float = 1.0, pan: float = 0.0, glide_from: float | None = None, gritty: bool = False) -> np.ndarray:
    """Soaring bright Anime Cyber-Synth / J-Rock Lead with expressive portamento & vibrato."""
    rel = 0.18
    n = int((dur + rel) * SR)
    t = np.arange(n, dtype=np.float64) / SR
    f_tgt = m2hz(midi)
    if glide_from is not None:
        f_src = m2hz(glide_from)
        f_inst = f_tgt + (f_src - f_tgt) * np.exp(-t / 0.032)
    else:
        f_inst = np.full(n, f_tgt, dtype=np.float64)
    vib = 1.0 + 0.0045 * np.sin(2.0 * math.pi * 6.0 * t) * np.clip((t - 0.10) / 0.16, 0.0, 1.0)
    ph = 2.0 * math.pi * np.cumsum(f_inst * vib) / SR

    # Rich square + saw lead blend (classic anime synth lead)
    s = (
        np.sin(ph)
        + 0.48 * np.sin(2 * ph + 0.3)
        + 0.42 * np.sin(3 * ph)
        + 0.22 * np.sin(4 * ph + 0.7)
        + 0.20 * np.sin(5 * ph)
        + 0.10 * np.sin(7 * ph)
    ) * 0.55
    s2 = np.sin(ph * 1.004 + 0.8) + 0.38 * np.sin(3 * ph * 0.996)
    mono = (s + 0.45 * s2)
    if gritty:
        mono = np.tanh(mono * 2.9)
        mono = bp(mono, 280.0, 6200.0, order=2)
    else:
        mono = np.tanh(mono * 1.35)
        mono = bp(mono, 220.0, 6800.0, order=2)

    env = np.ones(n, dtype=np.float64)
    a_n = max(1, int(0.012 * SR))
    env[:a_n] = np.linspace(0.0, 1.0, a_n)
    d_idx = min(n, int(dur * SR))
    if d_idx < n:
        env[d_idx:] = np.exp(-np.linspace(0.0, 5.5, n - d_idx))
    return pan_st(mono * env * vel * 0.58, pan)


def synth_reese_bass(midi: float, dur: float, vel: float = 1.0, cutoff: float = 780.0, growl: float = 1.8) -> np.ndarray:
    """Modern snarling Cyberpunk / DnB Reese Bass (detuned phasing low saw + pure sub)."""
    n = int((dur + 0.06) * SR)
    t = np.arange(n, dtype=np.float64) / SR
    f0 = m2hz(midi)
    sub = np.sin(2.0 * math.pi * f0 * t)
    s_l = band_saw(f0 * 0.992, t, 0.1, max_h=8) + band_saw(f0 * 1.006, t, 1.4, max_h=8)
    s_r = band_saw(f0 * 1.008, t, 0.7, max_h=8) + band_saw(f0 * 0.994, t, 2.2, max_h=8)
    mid = np.stack([s_l, s_r], axis=1) * 0.5
    mid = lp(np.tanh(mid * growl), cutoff, order=2)
    mid = hp(mid, 90.0, order=1)

    env = np.ones(n, dtype=np.float64)
    a_n = max(1, int(0.008 * SR))
    env[:a_n] = np.linspace(0.0, 1.0, a_n)
    d_idx = min(n, int(dur * SR))
    if d_idx < n:
        env[d_idx:] = np.exp(-np.linspace(0.0, 6.0, n - d_idx))

    out = (np.stack([sub, sub], axis=1) * 0.62 + mid * 0.58) * env[:, None] * vel * 0.72
    return out


def synth_synthwave_bass(midi: float, dur: float, vel: float = 1.0, cutoff: float = 950.0) -> np.ndarray:
    """Punchy rolling 16th-note Synthwave / Cyber-Pop bass pluck."""
    n = int((dur + 0.04) * SR)
    t = np.arange(n, dtype=np.float64) / SR
    f0 = m2hz(midi)
    sub = np.sin(2.0 * math.pi * f0 * t)
    saw = band_saw(f0, t, 0.2, max_h=8) + 0.35 * band_saw(f0 * 2.0, t, 1.1, max_h=5)
    body = 0.58 * sub + 0.55 * lp(saw, cutoff, order=2)
    env = np.exp(-t / max(0.045, dur * 0.85))
    a_n = max(1, int(0.004 * SR))
    env[:a_n] *= np.linspace(0.0, 1.0, a_n)
    m = np.tanh(body * 1.35) * env * vel * 0.66
    return np.stack([m, m], axis=1)


def synth_cyber_guitar_riff(root_midi: float, dur: float, vel: float = 1.0, muted: bool = False) -> np.ndarray:
    """Tight modern Djent / Anime J-Rock distorted power-chord guitar (not boxy!)."""
    rel = 0.05 if muted else 0.10
    n = int((dur + rel) * SR)
    t = np.arange(n, dtype=np.float64) / SR
    l_ch = np.zeros(n, dtype=np.float64)
    r_ch = np.zeros(n, dtype=np.float64)
    for idx, off in enumerate((0.0, 7.0, 12.0)):
        f = m2hz(root_midi + off)
        w = 1.0 if idx == 0 else (0.78 if idx == 1 else 0.52)
        l_ch += w * band_saw(f * 0.997, t, idx * 0.9, max_h=8)
        r_ch += w * band_saw(f * 1.003, t, idx * 1.6, max_h=8)
    drive = 3.2 if muted else 4.4
    st = bp(np.tanh(np.stack([l_ch, r_ch], axis=1) * drive), 130.0, 3200.0 if muted else 4600.0, order=2)
    env = np.exp(-t / max(0.035, dur * 0.55)) if muted else np.ones(n, dtype=np.float64)
    if not muted:
        d_idx = min(n, int(dur * SR))
        if d_idx < n:
            env[d_idx:] = np.exp(-np.linspace(0.0, 7.0, n - d_idx))
    a_n = max(1, int(0.004 * SR))
    env[:a_n] *= np.linspace(0.0, 1.0, a_n)
    return st * env[:, None] * vel * 0.40


def synth_riser_sweep(dur: float, vel: float = 0.55, seed: int = 77) -> np.ndarray:
    """Modern EDM white-noise + pitch riser leading cleanly into drops/loops."""
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    prog = t / max(1e-5, dur)
    rng = np.random.default_rng(seed)
    noise = rng.standard_normal(n)
    # Sweep filtered noise + rising shimmer tone
    high = hp(noise, 1800.0, order=2) * (prog ** 2.2)
    tone_f = 220.0 * (4.0 ** prog)
    tone = np.sin(2.0 * math.pi * np.cumsum(tone_f) / SR) * (prog ** 1.8) * 0.35
    sig = (high * 0.35 + tone) * vel
    return np.stack([sig, np.roll(sig, 180)], axis=1)


# ─── MODERN ELECTRONIC / DNB / EDM DRUM KIT (ZERO MARCHING BAND!) ───

def edm_kick(vel: float = 1.0, punchy: bool = True) -> np.ndarray:
    """Tight club/EDM/DnB kick (clean transient + 50Hz sub thump)."""
    n = int(0.24 * SR)
    t = np.arange(n, dtype=np.float64) / SR
    freq = (48.0 if punchy else 44.0) + 170.0 * np.exp(-t * 48.0)
    ph = 2.0 * math.pi * np.cumsum(freq) / SR
    body = np.sin(ph) * np.exp(-t * (15.5 if punchy else 11.5))
    click = np.sin(2.0 * math.pi * 2400.0 * t) * np.exp(-t * 190.0) * 0.30
    m = np.tanh((body + click) * 1.45) * vel * 0.88
    return np.stack([m, m], axis=1)


def edm_clap_snare(vel: float = 1.0, dnb: bool = False, seed: int = 12) -> np.ndarray:
    """Crisp modern Electro/DnB Snare-Clap hybrid (snappy 200Hz punch + stereo clap splash!)."""
    n = int(0.22 * SR)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(seed)
    # Tight tonal punch
    f_p = (215.0 if dnb else 185.0) + 90.0 * np.exp(-t * 60.0)
    punch = np.sin(2.0 * math.pi * np.cumsum(f_p) / SR) * np.exp(-t * 32.0) * 0.62
    # Stereo multi-tap clap burst + airy tail
    n_l = bp(rng.standard_normal(n), 1100.0, 9500.0, order=2)
    n_r = bp(rng.standard_normal(n), 1200.0, 9800.0, order=2)
    clap_env = (
        np.exp(-t * 22.0)
        + 0.45 * np.exp(-np.maximum(0.0, t - 0.011) * 45.0) * (t >= 0.011)
        + 0.35 * np.exp(-np.maximum(0.0, t - 0.022) * 35.0) * (t >= 0.022)
    )
    st = np.stack([punch + n_l * clap_env * 0.48, punch + n_r * clap_env * 0.48], axis=1)
    return np.tanh(st * 1.35) * vel * 0.68


def edm_hat(vel: float = 0.45, open_hat: bool = False, pan: float = 0.25, seed: int = 3) -> np.ndarray:
    n = int((0.19 if open_hat else 0.045) * SR)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(seed)
    nz = hp(rng.standard_normal(n), 7800.0, order=2)
    env = np.exp(-t * (16.0 if open_hat else 85.0))
    return pan_st(nz * env * vel * 0.32, pan)


def edm_crash(vel: float = 0.68, seed: int = 55) -> np.ndarray:
    n = int(1.35 * SR)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(seed)
    l_n = hp(rng.standard_normal(n), 5000.0, order=2)
    r_n = hp(rng.standard_normal(n), 5400.0, order=2)
    env = np.exp(-t * 2.8)
    env[: max(1, int(0.008 * SR))] *= np.linspace(0.0, 1.0, max(1, int(0.008 * SR)))
    return np.stack([l_n * env, r_n * env], axis=1) * vel * 0.26


# ─── SIDECHAIN PUMPING + STEREO DELAY/REVERB + MASTERING ───

def build_sidechain_curve(total_samples: int, kick_positions: Sequence[int], depth: float = 0.58, release_sec: float = 0.16) -> np.ndarray:
    """Modern EDM/Anime sidechain ducking envelope: synths breathe dynamically around every kick!"""
    gain = np.ones(total_samples, dtype=np.float64)
    rel_n = int(release_sec * SR)
    curve = 1.0 - depth * np.exp(-np.linspace(0.0, 4.5, rel_n))
    for kp in kick_positions:
        s = kp % total_samples
        first = min(rel_n, total_samples - s)
        gain[s : s + first] = np.minimum(gain[s : s + first], curve[:first])
        rem = rel_n - first
        if rem > 0:
            gain[:rem] = np.minimum(gain[:rem], curve[first : first + rem])
    return gain


def apply_modern_space(stereo: np.ndarray, beat_sec: float, wet: float = 0.26, loop_wrap: bool = True) -> np.ndarray:
    """Crisp modern stereo shimmer reverb + subtle dotted-8th ping-pong delay."""
    L = stereo.shape[0]
    taps_l = [(0.021, 0.36), (0.043, 0.28), (0.079, 0.22), (0.137, 0.15), (beat_sec * 0.75, 0.14)]
    taps_r = [(0.027, 0.35), (0.053, 0.27), (0.089, 0.21), (0.157, 0.14), (beat_sec * 0.50, 0.13)]
    fx = np.zeros_like(stereo)
    for d_s, g in taps_l:
        d = int(d_s * SR) % L
        if loop_wrap:
            fx[:, 0] += np.roll(stereo[:, 0], d) * g
            fx[:, 1] += np.roll(stereo[:, 0], (d + int(0.011 * SR)) % L) * (g * 0.45)
        elif d < L:
            fx[d:, 0] += stereo[: L - d, 0] * g
    for d_s, g in taps_r:
        d = int(d_s * SR) % L
        if loop_wrap:
            fx[:, 1] += np.roll(stereo[:, 1], d) * g
            fx[:, 0] += np.roll(stereo[:, 1], (d + int(0.013 * SR)) % L) * (g * 0.45)
        elif d < L:
            fx[d:, 1] += stereo[: L - d, 1] * g
    fx = hp(lp(fx, 6800.0, order=2), 180.0, order=1)
    return stereo * (1.0 - wet * 0.25) + fx * wet


def master_save_wav(
    drums_bass: np.ndarray,
    synths_pad: np.ndarray,
    lead_fx: np.ndarray,
    kick_positions: Sequence[int],
    beat_sec: float,
    filename: str,
    loop_wrap: bool = True,
    sidechain_depth: float = 0.52,
    reverb_wet: float = 0.26,
    target_rms: float = 0.22,
) -> None:
    L = drums_bass.shape[0]
    if sidechain_depth > 0.01 and len(kick_positions) > 0:
        sc = build_sidechain_curve(L, kick_positions, depth=sidechain_depth, release_sec=min(0.18, beat_sec * 0.42))
        synths_pad = synths_pad * sc[:, None]

    wet_mix = apply_modern_space(synths_pad + lead_fx, beat_sec=beat_sec, wet=reverb_wet, loop_wrap=loop_wrap)
    mix = drums_bass + wet_mix
    mix = hp(mix, 28.0, order=2)

    rms = float(np.sqrt(np.mean(mix ** 2) + 1e-12))
    mix = mix * (target_rms / max(1e-5, rms))
    mix = np.tanh(mix * 1.18) / math.tanh(1.18) * 0.93

    if not loop_wrap:
        fn = min(L, int(0.22 * SR))
        mix[-fn:] *= np.linspace(1.0, 0.0, fn)[:, None]
    else:
        mn = int(0.004 * SR)
        w = np.linspace(0.0, 1.0, mn)[:, None]
        mix[:mn] = mix[:mn] * w + mix[-mn:] * (1.0 - w)

    assert np.all(np.isfinite(mix)), f"Non-finite audio in {filename}"
    peak = float(np.max(np.abs(mix)))
    final_rms = float(np.sqrt(np.mean(mix ** 2)))
    dur_s = L / float(SR)

    out_path = os.path.join(OUT_DIR, filename)
    pcm16 = np.clip(mix * 32767.0, -32767.0, 32767.0).astype("<i2")
    with wave.open(out_path, "wb") as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm16.tobytes())
    size_kb = os.path.getsize(out_path) / 1024.0
    print(f"[BGM-Cyber] {filename:26s} | {dur_s:5.2f}s | {size_kb:6.1f} KB | peak={peak:.3f} | rms={final_rms:.3f}", flush=True)


# ─── TRACK 1: BGM_Login_Title (122 BPM · F#m · Space Cyber-Synthwave Anthem) ───

def build_login_title():
    bpm = 122.0
    beat = 60.0 / bpm
    bars = 16
    L = int(round(bars * 4.0 * beat * SR))
    db = np.zeros((L, 2))
    syn = np.zeros((L, 2))
    lead = np.zeros((L, 2))
    kicks: list[int] = []

    # Modern Anime Space Progression: Dmaj7 -> E -> F#m9 -> C#m7 (soaring, futuristic, emotional!)
    chords = [
        (38, [54, 57, 61, 66]), (40, [56, 59, 64, 68]), (42, [54, 57, 61, 64]), (37, [52, 56, 59, 64]),
        (38, [54, 57, 61, 66]), (40, [56, 59, 64, 68]), (42, [57, 61, 64, 68]), (42, [57, 61, 64, 66]),
        (38, [54, 57, 61, 66]), (40, [56, 59, 64, 68]), (42, [54, 57, 61, 64]), (45, [57, 61, 64, 69]),
        (38, [54, 57, 61, 66]), (40, [56, 59, 64, 68]), (42, [54, 57, 61, 64]), (40, [56, 59, 64, 68]),
    ]

    for b in range(bars):
        root, notes = chords[b]
        bt = b * 4.0 * beat
        cutoff = 2100.0 if b < 8 else 4200.0
        add_wrap(syn, int(bt * SR), synth_supersaw_chord(notes, 3.95 * beat, vel=0.72 if b < 8 else 0.96, cutoff=cutoff, atk=0.06), True)

        if b in (0, 8):
            add_wrap(lead, int(bt * SR), edm_crash(0.75, seed=b + 1), True)
        if b in (7, 15):
            add_wrap(lead, int((bt + 2.0 * beat) * SR), synth_riser_sweep(2.0 * beat, vel=0.52, seed=b), True)

        # Rolling 16th-note Synthwave Bass + Crystal Orbital Arp
        for s16 in range(16):
            st = bt + s16 * 0.25 * beat
            idx = int(st * SR)
            if s16 % 2 == 0:
                add_wrap(db, idx, synth_synthwave_bass(root, 0.44 * beat, vel=0.78 if s16 % 4 == 0 else 0.56, cutoff=720.0 + 400.0 * (b >= 8)), True)
            arp_n = notes[s16 % len(notes)] + (12 if (s16 // 4) % 2 == 1 else 0)
            add_wrap(lead, idx, synth_fm_bell_pluck(arp_n, 0.30 * beat, vel=0.58 if b < 8 else 0.45, pan=-0.42 if s16 % 2 == 0 else 0.42), True)
            if s16 % 2 == 1:
                add_wrap(db, idx, edm_hat(0.42 if s16 % 4 == 3 else 0.22, open_hat=(s16 == 15), pan=0.28, seed=b * 16 + s16), True)

        # Modern Four-on-the-Floor Synthwave Electro Beat (triggers lush supersaw sidechain!)
        for kb in (0.0, 1.0, 2.0, 3.0):
            kp = int((bt + kb * beat) * SR)
            kicks.append(kp)
            add_wrap(db, kp, edm_kick(0.92 if b >= 8 else 0.78), True)
        for sb in (1.0, 3.0):
            add_wrap(db, int((bt + sb * beat) * SR), edm_clap_snare(0.78 if b >= 4 else 0.50, seed=b * 5 + int(sb)), True)

    # Soaring Modern Anime Space Lead Melody (Bars 8..15)
    melody = [
        (8, 0.0, 73, 1.5), (8, 1.5, 76, 0.5), (8, 2.0, 78, 1.5), (8, 3.5, 76, 0.5),
        (9, 0.0, 75, 1.5), (9, 1.5, 76, 0.5), (9, 2.0, 71, 2.0),
        (10, 0.0, 73, 1.5), (10, 1.5, 76, 0.5), (10, 2.0, 81, 1.5), (10, 3.5, 80, 0.5),
        (11, 0.0, 76, 3.0), (11, 3.0, 73, 1.0),
        (12, 0.0, 78, 1.5), (12, 1.5, 80, 0.5), (12, 2.0, 81, 1.5), (12, 3.5, 80, 0.5),
        (13, 0.0, 76, 1.5), (13, 1.5, 75, 0.5), (13, 2.0, 76, 2.0),
        (14, 0.0, 81, 1.5), (14, 1.5, 80, 0.5), (14, 2.0, 78, 1.0), (14, 3.0, 76, 1.0),
        (15, 0.0, 75, 2.5), (15, 2.5, 76, 1.5),
    ]
    prev_m = None
    for bi, bo, m, db_b in melody:
        add_wrap(lead, int(((bi * 4.0 + bo) * beat) * SR), synth_cyber_lead(m, db_b * beat * 0.94, vel=0.82, pan=0.05, glide_from=prev_m), True)
        prev_m = m

    master_save_wav(db, syn, lead, kicks, beat, "BGM_Login_Title.wav", loop_wrap=True, sidechain_depth=0.58, reverb_wet=0.30, target_rms=0.21)


# ─── TRACK 2: BGM_Lobby_Hangar (108 BPM · Am · Sleek Neon Sci-Fi Hangar) ───

def build_lobby_hangar():
    bpm = 108.0
    beat = 60.0 / bpm
    bars = 16
    L = int(round(bars * 4.0 * beat * SR))
    db = np.zeros((L, 2))
    syn = np.zeros((L, 2))
    lead = np.zeros((L, 2))
    kicks: list[int] = []

    # Cool futuristic Am9 -> Fmaj7 -> G6 -> Em7 progression (Punishing Gray Raven / Valorant Hangar feel!)
    chords = [
        (33, [52, 55, 59, 64]), (41, [52, 57, 60, 64]), (43, [50, 55, 59, 64]), (40, [52, 55, 59, 62]),
        (33, [52, 55, 59, 64]), (41, [52, 57, 60, 64]), (38, [50, 53, 57, 64]), (40, [52, 56, 59, 64]),
        (41, [52, 57, 60, 64]), (43, [50, 55, 59, 64]), (33, [52, 55, 59, 64]), (36, [52, 55, 59, 64]),
        (41, [52, 57, 60, 64]), (38, [50, 53, 57, 64]), (40, [52, 55, 59, 62]), (40, [52, 56, 59, 64]),
    ]

    for b in range(bars):
        root, notes = chords[b]
        bt = b * 4.0 * beat
        # Silky warm future-pad + smooth deep sub bass
        add_wrap(syn, int(bt * SR), synth_supersaw_chord(notes, 3.9 * beat, vel=0.58, cutoff=1750.0, atk=0.14), True)
        add_wrap(db, int(bt * SR), synth_reese_bass(root, 3.85 * beat, vel=0.72, cutoff=420.0, growl=1.25), True)

        # Relaxed syncopated electronic future-garage beat (super stylish, NOT a march!)
        for kb, kv in [(0.0, 0.85), (1.75, 0.62), (2.5, 0.78)]:
            kp = int((bt + kb * beat) * SR)
            kicks.append(kp)
            add_wrap(db, kp, edm_kick(kv, punchy=False), True)
        for sb, sv in [(1.0, 0.56), (3.0, 0.66)]:
            add_wrap(db, int((bt + sb * beat) * SR), edm_clap_snare(sv, seed=b * 7 + int(sb)), True)

        for s16 in range(16):
            st = bt + s16 * 0.25 * beat
            idx = int(st * SR)
            if s16 in (2, 6, 7, 10, 14, 15):
                add_wrap(db, idx, edm_hat(0.32 if s16 in (2, 10) else 0.18, open_hat=(s16 == 14), pan=-0.30 if s16 % 2 == 0 else 0.30, seed=b * 16 + s16), True)
            if s16 in (0, 3, 6, 8, 11, 14):
                bell_n = notes[(s16 // 3) % len(notes)] + 12
                add_wrap(lead, idx, synth_fm_bell_pluck(bell_n, 0.55 * beat, vel=0.52, pan=0.35 if s16 % 2 == 0 else -0.35, bright=0.8), True)

    # Cool melodic cyber-piano motif in second half
    hook = [
        (8, 0.0, 76, 1.5), (8, 1.5, 79, 0.5), (8, 2.0, 76, 1.0), (8, 3.0, 74, 1.0),
        (9, 0.0, 72, 2.0), (9, 2.0, 71, 2.0),
        (10, 0.0, 69, 1.5), (10, 1.5, 72, 0.5), (10, 2.0, 76, 2.0),
        (11, 0.0, 79, 2.5), (11, 2.5, 76, 1.5),
        (12, 0.0, 81, 1.5), (12, 1.5, 79, 0.5), (12, 2.0, 76, 2.0),
        (13, 0.0, 74, 1.5), (13, 1.5, 72, 0.5), (13, 2.0, 71, 2.0),
        (14, 0.0, 72, 2.0), (14, 2.0, 74, 2.0),
        (15, 0.0, 76, 3.5),
    ]
    for bi, bo, m, db_b in hook:
        add_wrap(lead, int(((bi * 4.0 + bo) * beat) * SR), synth_fm_bell_pluck(m, db_b * beat, vel=0.72, pan=0.0, bright=1.25), True)

    master_save_wav(db, syn, lead, kicks, beat, "BGM_Lobby_Hangar.wav", loop_wrap=True, sidechain_depth=0.45, reverb_wet=0.34, target_rms=0.18)


# ─── TRACK 3: BGM_Battle_Combat (140 BPM · Em · Anime Cyber-Rock Electro Drop) ───

def build_battle_combat():
    bpm = 140.0
    beat = 60.0 / bpm
    bars = 16
    L = int(round(bars * 4.0 * beat * SR))
    db = np.zeros((L, 2))
    syn = np.zeros((L, 2))
    lead = np.zeros((L, 2))
    kicks: list[int] = []

    # High-adrenaline J-Rock / Cyber-Electro: Em -> C -> D -> Bm | Em -> C -> Am -> B7 | C -> D -> Em -> G | C -> D -> B7 -> B7
    chords = [
        (40, [52, 55, 59, 64]), (36, [48, 55, 60, 64]), (38, [50, 57, 62, 66]), (35, [47, 54, 59, 62]),
        (40, [52, 55, 59, 64]), (36, [48, 55, 60, 64]), (33, [45, 52, 57, 60]), (35, [47, 54, 59, 63]),
        (36, [48, 55, 60, 64]), (38, [50, 57, 62, 66]), (40, [52, 55, 59, 64]), (43, [50, 55, 59, 62]),
        (36, [48, 55, 60, 64]), (38, [50, 57, 62, 66]), (35, [47, 54, 59, 63]), (35, [47, 54, 59, 63]),
    ]

    for b in range(bars):
        root, notes = chords[b]
        bt = b * 4.0 * beat
        if b in (0, 8):
            add_wrap(lead, int(bt * SR), edm_crash(0.90, seed=b + 20), True)
        if b in (7, 15):
            add_wrap(lead, int((bt + 2.5 * beat) * SR), synth_riser_sweep(1.5 * beat, vel=0.58, seed=b + 30), True)

        # Wide sidechained Cyber-Supersaw + Syncopated Anime Guitar Chugs
        add_wrap(syn, int(bt * SR), synth_supersaw_chord(notes, 3.92 * beat, vel=0.80 if b < 8 else 1.05, cutoff=3200.0 if b < 8 else 5200.0, atk=0.025), True)
        for gt, gd, gm in [(0.0, 0.75, False), (0.75, 0.25, True), (1.5, 0.5, False), (2.0, 0.5, True), (2.5, 0.5, False), (3.25, 0.75, False)]:
            add_wrap(db, int((bt + gt * beat) * SR), synth_cyber_guitar_riff(root, gd * beat, vel=0.82, muted=gm), True)

        # Driving 16th Electro Bass + Hyper Synth Arp
        for s16 in range(16):
            st = bt + s16 * 0.25 * beat
            idx = int(st * SR)
            if s16 % 2 == 0:
                add_wrap(db, idx, synth_synthwave_bass(root + (12 if s16 in (6, 14) else 0), 0.40 * beat, vel=0.85, cutoff=1150.0), True)
                add_wrap(db, idx, edm_hat(0.48 if s16 % 4 == 2 else 0.28, open_hat=(s16 == 14), pan=0.25, seed=b * 20 + s16), True)
            arp_n = notes[s16 % 4] + 12
            add_wrap(lead, idx, synth_fm_bell_pluck(arp_n, 0.20 * beat, vel=0.42 if b >= 8 else 0.32, pan=-0.45 if s16 % 2 == 0 else 0.45, bright=1.3), True)

        # Syncopated High-Energy Electro-Rock Beat (zero parade march!)
        for kb in (0.0, 0.75, 2.0, 2.5, 3.5):
            kp = int((bt + kb * beat) * SR)
            kicks.append(kp)
            add_wrap(db, kp, edm_kick(0.96), True)
        for sb in (1.0, 3.0):
            add_wrap(db, int((bt + sb * beat) * SR), edm_clap_snare(0.95, dnb=True, seed=b * 11 + int(sb)), True)

    # Catchy Syncopated Anime Action Synth Lead!
    melody = [
        (0, 0.0, 76, 0.75), (0, 0.75, 79, 0.75), (0, 1.5, 83, 1.0), (0, 2.5, 81, 0.5), (0, 3.0, 79, 1.0),
        (1, 0.0, 76, 1.5), (1, 1.5, 74, 0.5), (1, 2.0, 76, 1.5), (1, 3.5, 79, 0.5),
        (2, 0.0, 78, 0.75), (2, 0.75, 81, 0.75), (2, 1.5, 86, 1.5), (2, 3.0, 83, 1.0),
        (3, 0.0, 83, 1.5), (3, 1.5, 81, 0.5), (3, 2.0, 78, 2.0),
        (4, 0.0, 76, 0.75), (4, 0.75, 79, 0.75), (4, 1.5, 83, 1.0), (4, 2.5, 86, 0.5), (4, 3.0, 88, 1.0),
        (5, 0.0, 88, 1.5), (5, 1.5, 86, 0.5), (5, 2.0, 84, 1.5), (5, 3.5, 83, 0.5),
        (6, 0.0, 81, 0.75), (6, 0.75, 79, 0.75), (6, 1.5, 81, 1.0), (6, 2.5, 83, 1.5),
        (7, 0.0, 83, 2.5), (7, 2.5, 78, 1.5),
        # Chorus Drop!
        (8, 0.0, 88, 0.75), (8, 0.75, 86, 0.75), (8, 1.5, 84, 1.0), (8, 2.5, 86, 0.5), (8, 3.0, 88, 1.0),
        (9, 0.0, 86, 1.5), (9, 1.5, 83, 0.5), (9, 2.0, 86, 2.0),
        (10, 0.0, 88, 0.75), (10, 0.75, 91, 0.75), (10, 1.5, 90, 1.0), (10, 2.5, 88, 0.5), (10, 3.0, 86, 1.0),
        (11, 0.0, 91, 2.5), (11, 2.5, 86, 1.5),
        (12, 0.0, 88, 0.75), (12, 0.75, 86, 0.75), (12, 1.5, 84, 1.0), (12, 2.5, 83, 1.5),
        (13, 0.0, 86, 1.5), (13, 1.5, 83, 0.5), (13, 2.0, 81, 2.0),
        (14, 0.0, 83, 1.5), (14, 1.5, 87, 0.5), (14, 2.0, 90, 2.0),
        (15, 0.0, 90, 1.0), (15, 1.0, 88, 1.0), (15, 2.0, 87, 2.0),
    ]
    prev_m = None
    for bi, bo, m, db_b in melody:
        add_wrap(lead, int(((bi * 4.0 + bo) * beat) * SR), synth_cyber_lead(m - 12, db_b * beat * 0.92, vel=0.86, pan=0.0, glide_from=(prev_m - 12) if prev_m else None, gritty=(bi >= 8)), True)
        prev_m = m

    master_save_wav(db, syn, lead, kicks, beat, "BGM_Battle_Combat.wav", loop_wrap=True, sidechain_depth=0.60, reverb_wet=0.24, target_rms=0.23)


# ─── TRACK 4: BGM_Battle_Boss (164 BPM · Cm · Cyber-Mecha Drum & Bass / Metal) ───

def build_battle_boss():
    bpm = 164.0
    beat = 60.0 / bpm
    bars = 16
    L = int(round(bars * 4.0 * beat * SR))
    db = np.zeros((L, 2))
    syn = np.zeros((L, 2))
    lead = np.zeros((L, 2))
    kicks: list[int] = []

    # Intense Dark Sci-Fi Boss DnB: Cm -> Ab -> Fm -> G | Cm -> Ab -> Bb -> G | Ab -> Bb -> Cm -> Eb | Fm -> Ab -> G -> G
    chords = [
        (36, [48, 55, 60, 63]), (32, [44, 51, 56, 60]), (41, [48, 53, 56, 60]), (31, [43, 50, 55, 59]),
        (36, [48, 55, 60, 63]), (32, [44, 51, 56, 60]), (34, [46, 53, 58, 62]), (31, [43, 50, 55, 59]),
        (32, [44, 51, 56, 60]), (34, [46, 53, 58, 62]), (36, [48, 55, 60, 63]), (39, [51, 55, 58, 63]),
        (41, [48, 53, 56, 60]), (32, [44, 51, 56, 60]), (31, [43, 50, 55, 59]), (31, [43, 50, 55, 59]),
    ]

    for b in range(bars):
        root, notes = chords[b]
        bt = b * 4.0 * beat
        if b in (0, 4, 8, 12):
            add_wrap(lead, int(bt * SR), edm_crash(0.92, seed=b + 40), True)
        if b in (7, 15):
            add_wrap(lead, int((bt + 2.0 * beat) * SR), synth_riser_sweep(2.0 * beat, vel=0.62, seed=b + 60), True)

        # Snarling Cyberpunk Reese Bass + Wide Dark Supersaw Swells
        add_wrap(db, int(bt * SR), synth_reese_bass(root, 3.88 * beat, vel=0.95, cutoff=920.0 if b < 8 else 1450.0, growl=2.4), True)
        add_wrap(syn, int(bt * SR), synth_supersaw_chord([n + 12 for n in notes], 3.92 * beat, vel=0.82 if b < 8 else 1.05, cutoff=3800.0 if b < 8 else 5800.0, atk=0.02), True)

        # Djent Cyber-Metal Rhythm Guitar Stabs
        for gt, gd, gm in [(0.0, 0.5, False), (0.5, 0.25, True), (1.0, 0.5, False), (2.25, 0.25, True), (2.5, 0.5, False), (3.5, 0.5, True)]:
            add_wrap(db, int((bt + gt * beat) * SR), synth_cyber_guitar_riff(root, gd * beat, vel=0.90, muted=gm), True)

        # Authentic Blistering Drum & Bass Breakbeat (Kick on 0 & 2.5, Snappy Snare on 1 & 3 + Ghost Snares!)
        for kb, kv in [(0.0, 1.0), (2.5, 0.94)] + ([(3.75, 0.72)] if b % 2 == 1 else []):
            kp = int((bt + kb * beat) * SR)
            kicks.append(kp)
            add_wrap(db, kp, edm_kick(kv, punchy=True), True)
        for sb, sv in [(1.0, 1.0), (1.75, 0.36), (2.25, 0.32), (3.0, 1.0)]:
            add_wrap(db, int((bt + sb * beat) * SR), edm_clap_snare(sv, dnb=True, seed=b * 17 + int(sb * 4)), True)

        # Rapid Hyper-Speed 16th Hats & Sci-Fi Cyber Arp
        for s16 in range(16):
            st = bt + s16 * 0.25 * beat
            idx = int(st * SR)
            if s16 % 2 == 0:
                add_wrap(db, idx, edm_hat(0.52 if s16 % 4 == 2 else 0.32, open_hat=(s16 == 14), pan=-0.28, seed=b * 33 + s16), True)
            arp_n = notes[(s16 + b) % len(notes)] + (24 if s16 % 4 == 3 else 12)
            add_wrap(lead, idx, synth_fm_bell_pluck(arp_n, 0.16 * beat, vel=0.45, pan=0.45 if s16 % 2 == 0 else -0.45, bright=1.5), True)

    # Fierce Shredding Cyber-Boss Lead Melody (Armored Core / PGR Overlord Boss Climax!)
    melody = [
        (0, 0.0, 72, 1.0), (0, 1.0, 75, 0.5), (0, 1.5, 74, 1.0), (0, 2.5, 71, 0.5), (0, 3.0, 72, 1.0),
        (1, 0.0, 75, 1.5), (1, 1.5, 74, 0.5), (1, 2.0, 72, 1.0), (1, 3.0, 68, 1.0),
        (2, 0.0, 68, 0.75), (2, 0.75, 72, 0.75), (2, 1.5, 75, 1.0), (2, 2.5, 77, 0.5), (2, 3.0, 75, 1.0),
        (3, 0.0, 74, 2.0), (3, 2.0, 79, 1.0), (3, 3.0, 74, 1.0),
        (4, 0.0, 72, 1.0), (4, 1.0, 75, 0.5), (4, 1.5, 79, 1.0), (4, 2.5, 77, 0.5), (4, 3.0, 75, 1.0),
        (5, 0.0, 80, 1.5), (5, 1.5, 79, 0.5), (5, 2.0, 75, 2.0),
        (6, 0.0, 77, 1.0), (6, 1.0, 75, 0.5), (6, 1.5, 74, 1.0), (6, 2.5, 77, 1.5),
        (7, 0.0, 79, 2.5), (7, 2.5, 83, 1.5),
        # Overdrive Second Half!
        (8, 0.0, 80, 0.75), (8, 0.75, 82, 0.75), (8, 1.5, 84, 1.0), (8, 2.5, 82, 0.5), (8, 3.0, 80, 1.0),
        (9, 0.0, 82, 1.5), (9, 1.5, 80, 0.5), (9, 2.0, 79, 2.0),
        (10, 0.0, 84, 1.0), (10, 1.0, 87, 0.5), (10, 1.5, 86, 1.0), (10, 2.5, 84, 0.5), (10, 3.0, 79, 1.0),
        (11, 0.0, 82, 2.5), (11, 2.5, 79, 1.5),
        (12, 0.0, 77, 0.75), (12, 0.75, 79, 0.75), (12, 1.5, 80, 1.0), (12, 2.5, 77, 1.5),
        (13, 0.0, 80, 1.5), (13, 1.5, 79, 0.5), (13, 2.0, 75, 2.0),
        (14, 0.0, 79, 1.0), (14, 1.0, 83, 1.0), (14, 2.0, 86, 2.0),
        (15, 0.0, 86, 1.0), (15, 1.0, 84, 1.0), (15, 2.0, 83, 2.0),
    ]
    prev_m = None
    for bi, bo, m, db_b in melody:
        add_wrap(lead, int(((bi * 4.0 + bo) * beat) * SR), synth_cyber_lead(m, db_b * beat * 0.90, vel=0.92, pan=0.0, glide_from=prev_m, gritty=True), True)
        prev_m = m

    master_save_wav(db, syn, lead, kicks, beat, "BGM_Battle_Boss.wav", loop_wrap=True, sidechain_depth=0.64, reverb_wet=0.22, target_rms=0.24)


# ─── TRACK 5: BGM_Victory_Fanfare (128 BPM · E Maj9 · Sleek Modern Anime Victory) ───

def build_victory_fanfare():
    bpm = 128.0
    beat = 60.0 / bpm
    bars = 5
    L = int(round(bars * 4.0 * beat * SR))
    db = np.zeros((L, 2))
    syn = np.zeros((L, 2))
    lead = np.zeros((L, 2))
    kicks: list[int] = []

    # Modern Future-Bass Victory: Cmaj7 -> Dadd9 -> Emaj9!
    prog = [
        (0, 36, [52, 55, 59, 64]),
        (1, 38, [54, 57, 61, 66]),
        (2, 40, [56, 59, 63, 66, 71]),
    ]
    for b, root, notes in prog:
        bt = b * 4.0 * beat
        dur_b = 4.0 if b < 2 else 11.2
        add_wrap(syn, int(bt * SR), synth_supersaw_chord(notes, dur_b * beat, vel=0.95, cutoff=4600.0, atk=0.03), False)
        add_wrap(db, int(bt * SR), synth_reese_bass(root, dur_b * beat, vel=0.75, cutoff=560.0, growl=1.3), False)
        kp = int(bt * SR)
        kicks.append(kp)
        add_wrap(db, kp, edm_kick(0.95), False)
        add_wrap(lead, kp, edm_crash(0.88, seed=b + 90), False)
        for s8 in range(8 if b < 2 else 16):
            n = notes[s8 % len(notes)] + (12 if s8 >= 4 else 0)
            add_wrap(lead, int((bt + s8 * 0.5 * beat) * SR), synth_fm_bell_pluck(n, 0.8 * beat, vel=0.62 * (0.94 ** s8), pan=-0.4 + 0.08 * (s8 % 10), bright=1.4), False)

    mel = [(0, 0.0, 76, 1.5), (0, 1.5, 79, 0.5), (0, 2.0, 83, 2.0), (1, 0.0, 81, 1.5), (1, 1.5, 83, 0.5), (1, 2.0, 86, 2.0), (2, 0.0, 88, 6.0)]
    prev_m = None
    for bi, bo, m, db_b in mel:
        add_wrap(lead, int(((bi * 4.0 + bo) * beat) * SR), synth_cyber_lead(m - 12, db_b * beat, vel=0.78, glide_from=(prev_m - 12) if prev_m else None), False)
        prev_m = m

    master_save_wav(db, syn, lead, kicks, beat, "BGM_Victory_Fanfare.wav", loop_wrap=False, sidechain_depth=0.42, reverb_wet=0.38, target_rms=0.20)


# ─── TRACK 6: BGM_Defeat_Tension (84 BPM · Cm9 · Atmospheric Sci-Fi Glass Piano) ───

def build_defeat_tension():
    bpm = 84.0
    beat = 60.0 / bpm
    bars = 4
    L = int(round(bars * 4.0 * beat * SR))
    db = np.zeros((L, 2))
    syn = np.zeros((L, 2))
    lead = np.zeros((L, 2))

    prog = [
        (0, 36, [48, 55, 62, 63]),
        (1, 32, [44, 51, 58, 60]),
        (2, 41, [48, 53, 56, 62]),
        (3, 36, [48, 55, 60, 62]),
    ]
    for b, root, notes in prog:
        bt = b * 4.0 * beat
        add_wrap(syn, int(bt * SR), synth_supersaw_chord(notes, 3.8 * beat, vel=0.55, cutoff=1050.0, atk=0.28), False)
        add_wrap(db, int(bt * SR), synth_reese_bass(root, 3.7 * beat, vel=0.62, cutoff=280.0, growl=1.1), False)

    glass = [
        (0, 0.0, 75, 2.0), (0, 2.0, 74, 2.0),
        (1, 0.0, 72, 2.0), (1, 2.0, 70, 2.0),
        (2, 0.0, 68, 2.0), (2, 2.0, 67, 2.0),
        (3, 0.0, 62, 1.5), (3, 1.5, 60, 2.3),
    ]
    for bi, bo, m, db_b in glass:
        add_wrap(lead, int(((bi * 4.0 + bo) * beat) * SR), synth_fm_bell_pluck(m, db_b * beat, vel=0.68, pan=-0.1, bright=0.75), False)

    master_save_wav(db, syn, lead, [], beat, "BGM_Defeat_Tension.wav", loop_wrap=False, sidechain_depth=0.0, reverb_wet=0.45, target_rms=0.16)


def main():
    print(f"[AudioGen] Synthesizing 6 Modern Cyber-Mecha Anime BGM tracks -> {OUT_DIR}", flush=True)
    build_login_title()
    build_lobby_hangar()
    build_battle_combat()
    build_battle_boss()
    build_victory_fanfare()
    build_defeat_tension()
    print("[AudioGen] All 6 Modern Cyber-Mecha WAV tracks mastered cleanly!", flush=True)


if __name__ == "__main__":
    main()
