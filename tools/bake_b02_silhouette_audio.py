"""Synthesize 2 subtle 48 kHz spatial horror audio stems for CH01 B02 Reception Silhouette.

100% original procedural DSP via NumPy (BSD-3-Clause), zero third-party samples, AR03 clean,
zero Minh VO lines (DEC-VO-01 compliant). Mastered cleanly below -6.0 dBTP for psychological restraint:
  - CH01_B02_SilhouetteNotice.wav : whisper-soft acoustic room-pressure dip, cold glass resonance
                                    & barely-perceptible fabric stillness shift on slow head-turn.
  - CH01_B02_SilhouetteVanish.wav : muffled coat/fabric pivot behind dusty glass, single soft
                                    receding footstep, faint wooden chair micro-creak & air hush.
"""
from __future__ import annotations

import math
import wave
from pathlib import Path

import numpy as np

SR = 48000
ROOT = Path(__file__).resolve().parents[1]
OUT_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"


def fft_bandpass(x: np.ndarray, lo: float | None, hi: float | None, order: int = 4) -> np.ndarray:
    n = len(x)
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    spec = np.fft.rfft(x)
    h = np.ones_like(freqs)
    if lo is not None and lo > 0.0:
        h *= 1.0 / np.sqrt(1.0 + (lo / np.maximum(freqs, 1e-4)) ** (2 * order))
        h[0] = 0.0
    if hi is not None and hi < SR * 0.49:
        h *= 1.0 / np.sqrt(1.0 + (freqs / hi) ** (2 * order))
    return np.fft.irfft(spec * h, n=n)


def booth_reverb(x: np.ndarray, rt60: float = 0.85, wet: float = 0.34, seed: int = 307) -> np.ndarray:
    """Enclosed reception booth behind glass: tight early reflections + damped tile/wood tail."""
    rng = np.random.default_rng(seed)
    ir_len = int(SR * min(rt60 * 1.35, 1.6))
    t = np.arange(ir_len, dtype=np.float64) / SR
    ir = rng.standard_normal(ir_len) * np.exp(-6.91 * t / max(rt60, 0.15))
    ir = fft_bandpass(ir, 95.0, 3200.0, order=2)
    for ms, g in ((7, 0.46), (13, -0.35), (22, 0.27), (37, -0.19), (58, 0.13), (89, -0.09)):
        idx = int(ms * SR / 1000)
        if idx < ir_len:
            ir[idx] += g
    ir[0] = 1.0
    ir /= np.sqrt(np.sum(ir * ir) + 1e-12)
    n_fft = 1 << int(math.ceil(math.log2(len(x) + ir_len)))
    conv = np.fft.irfft(np.fft.rfft(x, n_fft) * np.fft.rfft(ir, n_fft), n=n_fft)[: len(x)]
    return (1.0 - wet) * x + wet * conv


def soft_limit(x: np.ndarray, peak_db: float = -6.5) -> np.ndarray:
    x = x - np.mean(x)
    peak = np.max(np.abs(x)) + 1e-12
    target = 10.0 ** (peak_db / 20.0)
    y = np.tanh((x / peak) * 1.12) / math.tanh(1.12)
    y = y * (target / (np.max(np.abs(y)) + 1e-12))
    fade = min(int(0.015 * SR), len(y) // 8)
    if fade > 1:
        ramp = np.linspace(0.0, 1.0, fade)
        y[:fade] *= ramp
        y[-fade:] *= ramp[::-1]
    return y


def write_wav(name: str, samples: np.ndarray, peak_db: float) -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    y = soft_limit(samples, peak_db=peak_db)
    pcm = np.clip(np.round(y * 32767.0), -32768, 32767).astype(np.int16)
    out = OUT_DIR / name
    with wave.open(str(out), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    rms = 20.0 * math.log10(float(np.sqrt(np.mean(y * y))) + 1e-12)
    tp = 20.0 * math.log10(float(np.max(np.abs(y))) + 1e-12)
    print(f"  {name:36s} {len(y)/SR:4.2f}s | RMS {rms:6.2f} dBFS | Peak {tp:5.2f} dBTP")


def synth_silhouette_notice() -> np.ndarray:
    """Restrained 2.05s uncanny notice beat: muffled sub-pressure swell + delicate glass ring + cloth turn."""
    dur = 2.05
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(20260201)

    # 1. Subliminal 52 Hz -> 47 Hz enclosed-booth room pressure shift (felt more than heard)
    f_sub = 52.0 - 5.0 * (t / dur) ** 1.2
    sub_env = np.sin(np.pi * np.clip(t / dur, 0.0, 1.0)) ** 1.6
    sub = (0.58 * np.sin(2.0 * np.pi * np.cumsum(f_sub) / SR) +
           0.24 * np.sin(2.0 * np.pi * np.cumsum(f_sub * 1.505) / SR)) * sub_env * 0.42

    # 2. Delicate cold reception glass sympathetic hum (very faint high-mid glass air ring)
    glass_env = np.clip((t - 0.14) / 0.55, 0.0, 1.0) * np.exp(-1.65 * np.maximum(0.0, t - 0.55))
    glass = (
        0.18 * np.sin(2.0 * np.pi * 418.0 * t + 0.3 * np.sin(2.0 * np.pi * 1.1 * t))
        + 0.11 * np.sin(2.0 * np.pi * 629.0 * t)
        + 0.06 * np.sin(2.0 * np.pi * 941.0 * t)
    ) * glass_env * 0.24

    # 3. Barely-audible poplin collar / hair stillness brush as head turns slowly (0.25..1.10s)
    cloth_env = np.exp(-0.5 * ((t - 0.62) / 0.22) ** 2)
    cloth_raw = rng.standard_normal(n) * cloth_env
    cloth = fft_bandpass(cloth_raw, 420.0, 2100.0, order=3) * 0.38

    # 4. Soft distant air-draft hush behind glass
    hush = fft_bandpass(rng.standard_normal(n), 140.0, 720.0, order=2) * sub_env * 0.14

    mix = sub + booth_reverb(glass + cloth + hush, rt60=0.95, wet=0.40, seed=41)
    return fft_bandpass(mix, 36.0, 3800.0, order=2)


def synth_silhouette_vanish() -> np.ndarray:
    """Restrained 2.35s vanish foley behind glass: cloth pivot -> single soft receding step -> chair micro-creak -> hush."""
    dur = 2.35
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(20260202)

    # 1. Soft cotton coat/uniform turn brush (0.04..0.46s) — occluded behind glass (< 2.4 kHz)
    c1_env = np.exp(-0.5 * ((t - 0.20) / 0.095) ** 2) + 0.65 * np.exp(-0.5 * ((t - 0.36) / 0.11) ** 2)
    cloth = fft_bandpass(rng.standard_normal(n) * c1_env, 320.0, 2350.0, order=3) * 0.54

    # 2. Single muffled soft rubber-sole step retreating deeper into booth (0.34..0.62s)
    step_t = np.maximum(0.0, t - 0.36)
    step_hit = (t >= 0.36).astype(np.float64)
    heel = (
        np.sin(2.0 * np.pi * (86.0 * np.exp(-step_t * 14.0) + 46.0) * step_t)
        * np.exp(-step_t * 28.0)
        * step_hit
    )
    scuff_env = np.exp(-0.5 * ((t - 0.44) / 0.055) ** 2)
    scuff = fft_bandpass(rng.standard_normal(n) * scuff_env, 240.0, 1650.0, order=3)
    footstep = fft_bandpass(heel * 0.68 + scuff * 0.36, 55.0, 1700.0, order=2) * 0.72

    # 3. Faint second trailing step, much quieter & darker (0.74..0.96s) as figure dissolves into shadows
    s2_t = np.maximum(0.0, t - 0.74)
    s2_hit = (t >= 0.74).astype(np.float64)
    step2 = (
        np.sin(2.0 * np.pi * (72.0 * np.exp(-s2_t * 16.0) + 42.0) * s2_t)
        * np.exp(-s2_t * 32.0)
        * s2_hit
    ) * 0.28 + fft_bandpass(rng.standard_normal(n) * np.exp(-0.5 * ((t - 0.79) / 0.05) ** 2), 200.0, 1200.0, order=3) * 0.14

    # 4. Subtle wooden chair frame settling micro-creak behind desk (0.50..0.95s)
    creak_env = np.exp(-0.5 * ((t - 0.64) / 0.10) ** 2)
    f_creak = 215.0 + 48.0 * np.sin(2.0 * np.pi * 3.8 * t) - 32.0 * np.clip((t - 0.50) / 0.35, 0.0, 1.0)
    creak_ph = 2.0 * np.pi * np.cumsum(f_creak) / SR
    creak = (0.55 * np.sin(creak_ph) + 0.30 * np.sin(2.04 * creak_ph) + 0.15 * np.sin(3.11 * creak_ph))
    creak = fft_bandpass(creak * creak_env, 170.0, 1350.0, order=2) * 0.20

    # 5. Subtle tungsten filament sag + booth air hush settling into dead emptiness (0.18..2.15s)
    hush_env = np.clip((t - 0.15) / 0.30, 0.0, 1.0) * np.exp(-1.55 * np.maximum(0.0, t - 0.55))
    sub_drop = np.sin(2.0 * np.pi * np.cumsum(58.0 - 19.0 * np.clip(t / 1.4, 0.0, 1.0)) / SR) * hush_env * 0.28
    air = fft_bandpass(rng.standard_normal(n), 120.0, 920.0, order=2) * hush_env * 0.22

    dry = cloth + footstep + step2 + creak + air
    mix = sub_drop + booth_reverb(dry, rt60=0.88, wet=0.38, seed=42)
    return fft_bandpass(mix, 36.0, 3400.0, order=2)


def main() -> None:
    print("Baking CH01 B02 Reception Silhouette 48 kHz spatial horror audio stems:")
    write_wav("CH01_B02_SilhouetteNotice.wav", synth_silhouette_notice(), peak_db=-8.5)
    write_wav("CH01_B02_SilhouetteVanish.wav", synth_silhouette_vanish(), peak_db=-6.5)


if __name__ == "__main__":
    main()
