#!/usr/bin/env python3
"""Project An Sinh Campus V2.0 — 48 kHz Spatial Hospital Ambience Loops (Pure NumPy/SciPy, 100% Original).

Synthesizes 8 seamless 24-second 48 kHz mono 16-bit PCM hospital ambience loops covering all missing
acoustic zones across B1, 2F/3F stairwells/archive, and the 6-block campus (K-A..K-F):
  1. B1_MechHum.wav         — B1 Technical 50Hz mains/pump concrete drone (LOC09/LOC11)
  2. B1_MorgueCompressor.wav — B1 Morgue cold-storage refrigeration cycle + tiled room tone (LOC10)
  3. B1_PipeDrip.wav        — B1 hollow metallic pipe drips & subterranean sump echo (LOC09/E05b)
  4. S1_BreezeWind.wav      — Monsoon night wind whistling softly through 1987 concrete breeze-blocks (S1)
  5. Archive_RoomTone.wav   — Dry 3F timber/paper archive silence + soft roof rain thrum (LOC07/LOC08)
  6. Campus_WindTrees.wav   — Tropical foliage rustle + wet courtyard drizzle (K-B/K-D/K-C yards)
  7. Campus_DistantTraffic.wav — Faint distant provincial night wet avenue hum (South Avenue)
  8. KF_BoilerHum_B.wav     — 2005 operational hospital steam boiler & water-pump steady thrum (K-F B)
"""
from __future__ import annotations

import wave
from pathlib import Path
import numpy as np

ROOT = Path(__file__).resolve().parent.parent
OUT_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Audio"
OUT_DIR.mkdir(parents=True, exist_ok=True)

SR = 48000
DUR = 24.0
N = int(SR * DUR)


def fft_highpass(x: np.ndarray, cutoff_hz: float, order: int = 3) -> np.ndarray:
    """Zero-phase Butterworth-response highpass via NumPy rfft."""
    freqs = np.fft.rfftfreq(len(x), d=1.0 / SR)
    spec = np.fft.rfft(x)
    # H(f) = 1 / sqrt(1 + (fc / f)^(2*order))
    ratio = np.where(freqs > 1e-6, cutoff_hz / np.maximum(freqs, 1e-6), 1e9)
    gain = 1.0 / np.sqrt(1.0 + np.power(ratio, 2 * order))
    gain[0] = 0.0
    return np.fft.irfft(spec * gain, n=len(x))


def fft_bandpass(x: np.ndarray, low_hz: float, high_hz: float, order: int = 3) -> np.ndarray:
    """Zero-phase smooth Butterworth-response bandpass via NumPy rfft."""
    freqs = np.fft.rfftfreq(len(x), d=1.0 / SR)
    spec = np.fft.rfft(x)
    r_lo = np.where(freqs > 1e-6, low_hz / np.maximum(freqs, 1e-6), 1e9)
    r_hi = freqs / high_hz
    g_lo = 1.0 / np.sqrt(1.0 + np.power(r_lo, 2 * order))
    g_hi = 1.0 / np.sqrt(1.0 + np.power(r_hi, 2 * order))
    gain = g_lo * g_hi
    gain[0] = 0.0
    return np.fft.irfft(spec * gain, n=len(x))


def seamless_loop(x: np.ndarray, fade_sec: float = 2.0) -> np.ndarray:
    """Equal-power wrap-around crossfade guaranteeing 0-click seamless looping."""
    f = int(fade_sec * SR)
    body = x[: N]
    tail = x[N : N + f]
    t = np.linspace(0.0, np.pi * 0.5, f, dtype=np.float64)
    out = body.copy()
    out[:f] = body[:f] * np.sin(t) + tail * np.cos(t)
    return out


def master_and_write(name: str, sig: np.ndarray, target_rms_dbfs: float = -30.0):
    # Remove DC, high-pass sub-22Hz rumble, normalize RMS, soft-limit peak <= -4.5 dBTP
    sig = fft_highpass(sig, 22.0, order=2)
    rms = np.sqrt(np.mean(sig * sig) + 1e-12)
    gain = (10.0 ** (target_rms_dbfs / 20.0)) / rms
    sig = sig * gain
    ceil = 10.0 ** (-4.5 / 20.0)
    sig = np.tanh(sig / ceil) * ceil
    pcm = np.clip(sig * 32767.0, -32768, 32767).astype(np.int16)
    out_path = OUT_DIR / f"{name}.wav"
    with wave.open(str(out_path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    peak_db = 20.0 * np.log10(np.max(np.abs(pcm)) / 32768.0 + 1e-12)
    print(f"  [AUDIO 48kHz] {name}.wav  dur={DUR:.0f}s  peak={peak_db:.1f} dBFS")


def make_b1_mech_hum():
    rng = np.random.default_rng(3101)
    M = N + int(2.0 * SR)
    t = np.arange(M) / SR
    # 50Hz Vietnamese mains + 100Hz/150Hz harmonics + slow concrete pipe modulation
    mod = 1.0 + 0.08 * np.sin(2 * np.pi * t / 8.0) + 0.04 * np.sin(2 * np.pi * t / 3.0)
    hum = (
        0.55 * np.sin(2 * np.pi * 50.0 * t)
        + 0.34 * np.sin(2 * np.pi * 100.0 * t + 0.4)
        + 0.14 * np.sin(2 * np.pi * 150.0 * t + 1.1)
        + 0.06 * np.sin(2 * np.pi * 200.0 * t)
    ) * mod
    noise = rng.standard_normal(M)
    duct = fft_bandpass(noise, 40.0, 320.0, order=3) * 0.7
    master_and_write("B1_MechHum", seamless_loop(hum * 0.45 + duct * 0.55), target_rms_dbfs=-29.5)


def make_b1_morgue_compressor():
    rng = np.random.default_rng(3102)
    M = N + int(2.0 * SR)
    t = np.arange(M) / SR
    # Quiet refrigerator compressor cycle (subtle 12s surge) + tiled room air
    env = 0.65 + 0.35 * (0.5 + 0.5 * np.sin(2 * np.pi * t / 12.0))
    comp = (
        0.48 * np.sin(2 * np.pi * 98.5 * t)
        + 0.25 * np.sin(2 * np.pi * 197.0 * t + 0.7)
        + 0.12 * np.sin(2 * np.pi * 295.5 * t)
    ) * env
    noise = rng.standard_normal(M)
    air = fft_bandpass(noise, 140.0, 1100.0, order=3) * 0.45
    master_and_write("B1_MorgueCompressor", seamless_loop(comp * 0.40 + air * 0.60), target_rms_dbfs=-31.5)


def make_b1_pipe_drip():
    rng = np.random.default_rng(3103)
    M = N + int(2.0 * SR)
    bed = fft_bandpass(rng.standard_normal(M), 80.0, 620.0, order=2) * 0.16
    # Sparse resonant basement water drops with tiled/concrete echo tail
    pos = int(0.4 * SR)
    while pos < M - int(0.6 * SR):
        dur_d = int(0.045 * SR)
        td = np.arange(dur_d) / SR
        f0 = rng.uniform(780.0, 1450.0)
        f1 = f0 * rng.uniform(1.45, 1.85)
        phase = 2 * np.pi * (f0 * td + 0.5 * (f1 - f0) * (td ** 2) / 0.045)
        drip = np.sin(phase) * np.exp(-td * 95.0) * rng.uniform(0.35, 0.85)
        bed[pos : pos + dur_d] += drip
        # Faint concrete slap echo 95ms later
        e1 = pos + int(0.095 * SR)
        if e1 + dur_d < M:
            bed[e1 : e1 + dur_d] += drip * 0.32
        pos += int(rng.uniform(0.85, 2.95) * SR)
    master_and_write("B1_PipeDrip", seamless_loop(bed), target_rms_dbfs=-31.0)


def make_s1_breeze_wind():
    rng = np.random.default_rng(3104)
    M = N + int(2.0 * SR)
    t = np.arange(M) / SR
    gust = 0.55 + 0.45 * np.sin(2 * np.pi * t / 8.0 + 0.3) * np.cos(2 * np.pi * t / 12.0)
    raw = rng.standard_normal(M)
    low_wind = fft_bandpass(raw, 120.0, 680.0, order=3)
    # Soft masonry breeze-block resonance around 410 Hz & 620 Hz
    whistle = fft_bandpass(raw, 370.0, 460.0, order=3) * 0.38
    sig = (low_wind * 0.72 + whistle) * (0.60 + 0.40 * np.clip(gust, 0.0, 1.0))
    master_and_write("S1_BreezeWind", seamless_loop(sig), target_rms_dbfs=-30.5)


def make_archive_room_tone():
    rng = np.random.default_rng(3105)
    M = N + int(2.0 * SR)
    raw = rng.standard_normal(M)
    # Muffled steady roof rain + quiet dry archive air
    roof = fft_bandpass(raw, 90.0, 520.0, order=3)
    hiss = fft_bandpass(raw, 900.0, 2400.0, order=2) * 0.14
    master_and_write("Archive_RoomTone", seamless_loop(roof + hiss), target_rms_dbfs=-33.0)


def make_campus_wind_trees():
    rng = np.random.default_rng(3106)
    M = N + int(2.0 * SR)
    t = np.arange(M) / SR
    sway = 0.62 + 0.38 * np.sin(2 * np.pi * t / 6.0) * np.sin(2 * np.pi * t / 8.0 + 1.2)
    raw = rng.standard_normal(M)
    leaves = fft_bandpass(raw, 480.0, 3400.0, order=3)
    air = fft_bandpass(raw, 110.0, 440.0, order=2) * 0.45
    master_and_write("Campus_WindTrees", seamless_loop((leaves * 0.65 + air) * sway), target_rms_dbfs=-30.0)


def make_campus_distant_traffic():
    rng = np.random.default_rng(3107)
    M = N + int(2.0 * SR)
    t = np.arange(M) / SR
    raw = rng.standard_normal(M)
    bed = fft_bandpass(raw, 65.0, 580.0, order=3)
    # Two very distant wet-asphalt vehicle pass-bys over 24s
    pass_env = 0.72 + 0.38 * np.exp(-((t - 7.5) / 2.4) ** 2) + 0.30 * np.exp(-((t - 18.2) / 2.8) ** 2)
    master_and_write("Campus_DistantTraffic", seamless_loop(bed * pass_env), target_rms_dbfs=-32.0)


def make_kf_boiler_hum_b():
    rng = np.random.default_rng(3108)
    M = N + int(2.0 * SR)
    t = np.arange(M) / SR
    chug = 1.0 + 0.12 * np.sin(2 * np.pi * 4.2 * t)
    boiler = (
        0.52 * np.sin(2 * np.pi * 62.0 * t)
        + 0.32 * np.sin(2 * np.pi * 124.0 * t + 0.5)
        + 0.18 * np.sin(2 * np.pi * 186.0 * t)
    ) * chug
    steam = fft_bandpass(rng.standard_normal(M), 420.0, 2200.0, order=3) * 0.32
    master_and_write("KF_BoilerHum_B", seamless_loop(boiler * 0.52 + steam * 0.48), target_rms_dbfs=-29.0)


if __name__ == "__main__":
    print("=== Synthesizing Campus V2.0 48 kHz Spatial Ambience Loops ===")
    make_b1_mech_hum()
    make_b1_morgue_compressor()
    make_b1_pipe_drip()
    make_s1_breeze_wind()
    make_archive_room_tone()
    make_campus_wind_trees()
    make_campus_distant_traffic()
    make_kf_boiler_hum_b()
    print("=== Campus V2.0 Audio Synthesis Complete ===")
