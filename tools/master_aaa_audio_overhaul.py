#!/usr/bin/env python3
"""Ca Truc Cuoi Cung (DEC-AUDIO-AAA-02) — Studio Physical-Modeling & Granular Horror Audio Engine.

100% original pure-NumPy acoustic physical modeling & stochastic micro-granular synthesis
(zero external copyrighted samples, AR03 clean, DEC-VO-01 compliant: never touches VO files).

Architectural breakthroughs over legacy sine+white-noise scripts:
  1. True ITU-R BS.1770-4 K-weighted LUFS mastering per acoustic role (Sony ASWG-R001 aligned),
     completely replacing uniform -4 dBFS peak-normalization & tanh distortion.
  2. Power-law colored noise (1/f pink to 1/f^2 brownian) with Fletcher-Munson 2.8-4.8 kHz
     de-harshing so monsoon rain, room tones, and footsteps never cause ear fatigue.
  3. Stochastic Poisson/Hawkes micro-impulse cascades for organic paper fibers, cloth/curtains,
     pen nibs, wet tropical leaves, and individual raindrop impacts (zero stationary static).
  4. Hertzian contact impulses + dense 16-32 inharmonic plate/shell eigenmodes with frequency-
     dependent internal damping for wood, Bakelite, ceramic, enamel, glass, brass & iron.
  5. Chaotic stick-slip nonlinear friction solver for wooden doors, rusted hinges, drawers & chairs.
  6. True circular equal-power seamless loops (zero fade-to-zero edge dropout on loops),
     expanding short loops (RainOnWindow 6s -> 30s, Horror beds 8-10s -> 24s) to eliminate ear lock.
  7. Dry near-field tactile foley (no baked double-reverb mud) + 27 new 3x round-robin
     interaction variants (CTCC_Foley_*_1..3.wav) to eliminate single-clip repetition.
"""
from __future__ import annotations

import hashlib
import json
import math
import time
import wave
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
AUDIO_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Audio"
RES_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"
SR = 48000


# =============================================================================
# 1. CORE DSP PRIMITIVES (PURE NUMPY, VECTORIZED, ZERO SCIPY)
# =============================================================================
def make_rng(seed: int) -> np.random.Generator:
    return np.random.default_rng(seed & 0xFFFFFFFF)


def k_weight_filter(x: np.ndarray) -> np.ndarray:
    """Exact ITU-R BS.1770-4 48 kHz K-weighting transfer function in frequency domain."""
    n = len(x)
    if n < 8:
        return x.copy()
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    w = 2.0 * np.pi * freqs / SR
    z1 = np.exp(-1j * w)
    z2 = z1 * z1
    b1 = (1.53512485958697, -2.69169618940638, 1.19839281085285)
    a1 = (1.0, -1.69065929318241, 0.73248077421585)
    b2 = (1.0, -2.0, 1.0)
    a2 = (1.0, -1.99004745483398, 0.99007225036621)
    h1 = (b1[0] + b1[1] * z1 + b1[2] * z2) / (a1[0] + a1[1] * z1 + a1[2] * z2)
    h2 = (b2[0] + b2[1] * z1 + b2[2] * z2) / (a2[0] + a2[1] * z1 + a2[2] * z2)
    return np.fft.irfft(np.fft.rfft(x) * (h1 * h2), n=n)


def measure_lufs(x: np.ndarray) -> float:
    """K-weighted integrated loudness (ITU-R BS.1770-4 approximation for mono stems)."""
    y = k_weight_filter(x)
    ms = float(np.mean(y * y)) + 1e-15
    return -0.691 + 10.0 * math.log10(ms)


def measure_true_peak_db(x: np.ndarray) -> float:
    """4x FFT oversampled true-peak ceiling measurement."""
    n = len(x)
    if n < 8:
        return -120.0
    spec = np.fft.rfft(x)
    os_n = n * 4
    os_spec = np.zeros(os_n // 2 + 1, dtype=np.complex128)
    os_spec[: len(spec)] = spec * 4.0
    up = np.fft.irfft(os_spec, n=os_n)
    pk = float(np.max(np.abs(up))) + 1e-12
    return 20.0 * math.log10(pk)


def fft_filter(
    x: np.ndarray,
    lo: float | None = None,
    hi: float | None = None,
    order: int = 3,
    slope_beta: float = 0.0,
) -> np.ndarray:
    """Smooth zero-phase Butterworth bandpass/lowpass/highpass + optional 1/f^beta spectral tilt."""
    n = len(x)
    if n < 8:
        return x.copy()
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    spec = np.fft.rfft(x)
    h = np.ones_like(freqs)
    p = max(1, order) * 2
    if lo is not None and lo > 0.0:
        h *= 1.0 / np.sqrt(1.0 + (lo / np.maximum(freqs, 1e-5)) ** p)
        h[0] = 0.0
    if hi is not None and hi < SR * 0.49:
        h *= 1.0 / np.sqrt(1.0 + (freqs / hi) ** p)
    if slope_beta != 0.0:
        ref = 400.0
        tilt = (np.maximum(freqs, 20.0) / ref) ** (-0.5 * slope_beta)
        tilt[0] = 0.0
        h *= tilt
    return np.fft.irfft(spec * h, n=n)


def bell_eq(x: np.ndarray, freq: float, q: float, gain_db: float) -> np.ndarray:
    """Zero-phase parametric bell EQ (useful for Fletcher-Munson de-harshing & warm body shaping)."""
    if len(x) < 8 or abs(gain_db) < 1e-3:
        return x.copy()
    freqs = np.fft.rfftfreq(len(x), 1.0 / SR)
    spec = np.fft.rfft(x)
    bw = max(freq / max(q, 0.25), 8.0)
    bell = np.exp(-0.5 * ((freqs - freq) / (bw * 0.6)) ** 2)
    gain = 10.0 ** ((gain_db * bell) / 20.0)
    return np.fft.irfft(spec * gain, n=len(x))


def colored_noise(
    n: int,
    rng: np.random.Generator,
    beta: float = 1.2,
    lo: float = 40.0,
    hi: float = 10000.0,
    order: int = 2,
) -> np.ndarray:
    """Power-law natural colored noise (beta=1 pink, beta=2 brownian) normalized to unit std."""
    raw = rng.standard_normal(n)
    y = fft_filter(raw, lo=lo, hi=hi, order=order, slope_beta=beta)
    sd = float(np.std(y))
    return y / max(sd, 1e-9)


def circular_band_noise(
    n: int,
    rng: np.random.Generator,
    beta: float = 1.3,
    lo: float = 40.0,
    hi: float = 8000.0,
    order: int = 2,
) -> np.ndarray:
    """Exact periodic circular noise (perfectly seamless loop with zero boundary step)."""
    return colored_noise(n, rng, beta=beta, lo=lo, hi=hi, order=order)


def seamless_wrap(x: np.ndarray, target_n: int, fade_sec: float = 2.0) -> np.ndarray:
    """Equal-power wrap crossfade guaranteeing click-free seamless loop with stable RMS across seam."""
    f = min(int(fade_sec * SR), len(x) - target_n, target_n // 3)
    if f < 32:
        return x[:target_n].copy()
    body = x[:target_n].copy()
    tail = x[target_n : target_n + f]
    w = np.linspace(0.0, 0.5 * math.pi, f, dtype=np.float64)
    body[:f] = body[:f] * np.sin(w) + tail * np.cos(w)
    return body


def add_at(buf: np.ndarray, clip: np.ndarray, start_s: float, gain: float = 1.0, wrap: bool = False) -> None:
    idx = int(round(start_s * SR))
    m = len(clip)
    n = len(buf)
    if m == 0 or n == 0:
        return
    if wrap:
        indices = (idx + np.arange(m)) % n
        buf[indices] += clip * gain
    else:
        if idx >= n or idx + m <= 0:
            return
        src0 = max(0, -idx)
        dst0 = max(0, idx)
        ln = min(m - src0, n - dst0)
        if ln > 0:
            buf[dst0 : dst0 + ln] += clip[src0 : src0 + ln] * gain


def subtle_room_ir(
    sig: np.ndarray,
    rt60_s: float,
    lp_hz: float,
    wet: float,
    seed: int,
    early_taps: list[tuple[float, float]] | None = None,
) -> np.ndarray:
    """Clean diffused early-reflection + damped tail convolution (used ONLY for distant/cinematic cues)."""
    if wet <= 1e-4:
        return sig.copy()
    rng = make_rng(seed)
    ir_len = max(64, int(min(rt60_s * 1.35, 2.2) * SR))
    t = np.arange(ir_len, dtype=np.float64) / SR
    ir = rng.standard_normal(ir_len) * np.exp(-6.91 * t / max(rt60_s, 0.08))
    ir *= 1.0 - np.exp(-t / 0.012)
    ir = fft_filter(ir, lo=85.0, hi=lp_hz, order=2, slope_beta=0.8)
    if early_taps:
        for ms, g in early_taps:
            d = int(ms * 0.001 * SR)
            if 0 < d < ir_len:
                ir[d] += g
    ir /= math.sqrt(float(np.sum(ir * ir)) + 1e-12)
    n_fft = 1 << int(math.ceil(math.log2(len(sig) + ir_len)))
    conv = np.fft.irfft(np.fft.rfft(sig, n=n_fft) * np.fft.rfft(ir, n=n_fft), n=n_fft)[: len(sig)]
    return sig * (1.0 - wet * 0.25) + conv * wet


def hertzian_contact(n: int, contact_ms: float, rng: np.random.Generator, hi_hz: float = 6500.0) -> np.ndarray:
    """Physical Hertzian half-sine contact force impulse + brief surface micro-scrape."""
    t = np.arange(n, dtype=np.float64) / SR
    tau = max(0.00035, contact_ms * 0.001)
    pulse = np.where(t < tau, np.sin(math.pi * np.clip(t / tau, 0.0, 1.0)) ** 1.6, 0.0)
    scrape = colored_noise(n, rng, beta=1.0, lo=260.0, hi=hi_hz, order=2) * np.exp(-t / (tau * 2.2))
    return pulse * 0.72 + scrape * 0.42


def modal_body(
    n: int,
    base_freq: float,
    ratios: list[float],
    tau0_s: float,
    damp_exp: float,
    rng: np.random.Generator,
    pitch_drop_pct: float = 0.0,
    bright_tilt: float = 0.85,
) -> np.ndarray:
    """Dense inharmonic plate/shell eigenmode bank with frequency-dependent physical damping."""
    t = np.arange(n, dtype=np.float64) / SR
    out = np.zeros(n, dtype=np.float64)
    atk = 1.0 - np.exp(-t / 0.00085)
    for k, r in enumerate(ratios):
        f = base_freq * r * (1.0 + rng.uniform(-0.022, 0.022))
        if f >= SR * 0.43 or f < 22.0:
            continue
        # Higher modes decay dramatically faster in real wood/plastic/ceramic/metal!
        tau = tau0_s / (1.0 + (r - 1.0) ** damp_exp * 1.45)
        amp = (1.0 / (r ** bright_tilt)) * rng.uniform(0.65, 1.25)
        ph = rng.uniform(0.0, 2.0 * math.pi)
        if pitch_drop_pct > 0.0 and k < 4:
            # Slight nonlinear impact membrane tension relaxation
            f_eff = f * (1.0 + pitch_drop_pct * np.exp(-t / 0.016))
            arg = 2.0 * math.pi * np.cumsum(f_eff) / SR + ph
        else:
            arg = 2.0 * math.pi * f * t + ph
        out += amp * np.sin(arg) * np.exp(-t / max(tau, 0.0015))
    return out * atk


def micro_crackle_stream(
    n: int,
    rng: np.random.Generator,
    density_hz: float,
    grain_ms: tuple[float, float],
    band_hz: tuple[float, float],
    beta: float = 1.1,
    cluster_prob: float = 0.45,
) -> np.ndarray:
    """Stochastic Poisson/Hawkes micro-buckling impulse train for authentic paper, cloth, leaves & rain."""
    dur = n / SR
    out = np.zeros(n, dtype=np.float64)
    count = max(3, int(dur * density_hz))
    # Clustered arrival times mimic real cellulose fiber & fabric snag cascades
    times = []
    cur = rng.uniform(0.0, dur / max(count, 1))
    mean_dt = dur / max(count, 1)
    while cur < dur and len(times) < count * 3:
        times.append(cur)
        if rng.random() < cluster_prob:
            cur += rng.exponential(mean_dt * 0.28)
        else:
            cur += rng.exponential(mean_dt * 1.35)
    for ts in times:
        idx = int(ts * SR)
        g_len = max(12, int(rng.uniform(grain_ms[0], grain_ms[1]) * 0.001 * SR))
        if idx + g_len >= n:
            continue
        lt = np.arange(g_len, dtype=np.float64) / SR
        # Sharp asymmetric fiber snap envelope (fast rise, natural decay)
        env = (1.0 - np.exp(-lt / max(0.00025, g_len / SR * 0.12))) * np.exp(-lt / max(0.0006, g_len / SR * 0.34))
        grain = rng.standard_normal(g_len) * env * rng.uniform(0.25, 1.0)
        # Random micro-polarity & resonance tick
        out[idx : idx + g_len] += grain
    out = fft_filter(out, lo=band_hz[0], hi=band_hz[1], order=2, slope_beta=beta)
    sd = float(np.std(out))
    return out / max(sd, 1e-9) if sd > 1e-9 else out


def stick_slip_creak(
    n: int,
    rng: np.random.Generator,
    rate_hz_curve: np.ndarray,
    body_modes: list[tuple[float, float, float]],
    scrape_band: tuple[float, float] = (320.0, 2600.0),
) -> np.ndarray:
    """Chaotic stick-slip friction solver exciting wood/iron resonant cavities (zero periodic FM whistle)."""
    # Random per-impulse jitter destroys synthetic synthesizer pitch periodicity!
    jitter = 1.0 + 0.22 * colored_noise(n, rng, beta=1.8, lo=1.5, hi=18.0, order=2)
    inst_rate = np.clip(rate_hz_curve * jitter, 14.0, 145.0)
    phase = np.cumsum(inst_rate) / SR
    # Detect phase integer crossings -> discrete sharp asymmetric stick-slip release impulses
    crossings = np.flatnonzero(np.floor(phase[1:]) > np.floor(phase[:-1])) + 1
    exc = np.zeros(n, dtype=np.float64)
    for idx in crossings:
        amp = rng.uniform(0.35, 1.05) * (0.7 + 0.3 * math.sin(idx * 0.0013))
        ln = min(int(rng.uniform(0.003, 0.009) * SR), n - idx)
        if ln > 4:
            lt = np.arange(ln, dtype=np.float64) / SR
            imp = (1.0 - np.exp(-lt / 0.0004)) * np.exp(-lt / 0.0018) * (0.55 + 0.45 * rng.standard_normal(ln))
            exc[idx : idx + ln] += imp * amp
    # Convolve impulse train with damped multi-mode wood/metal resonator IR
    ir_len = int(0.16 * SR)
    it = np.arange(ir_len, dtype=np.float64) / SR
    ir = np.zeros(ir_len, dtype=np.float64)
    for f, tau, w in body_modes:
        f_j = f * rng.uniform(0.97, 1.03)
        ir += w * np.sin(2.0 * math.pi * f_j * it + rng.uniform(0, 6.28)) * np.exp(-it / tau)
    ir += colored_noise(ir_len, rng, beta=1.3, lo=scrape_band[0], hi=scrape_band[1], order=2) * np.exp(-it / 0.018) * 0.22
    ir /= math.sqrt(float(np.sum(ir * ir)) + 1e-12)
    n_fft = 1 << int(math.ceil(math.log2(n + ir_len)))
    res = np.fft.irfft(np.fft.rfft(exc, n=n_fft) * np.fft.rfft(ir, n=n_fft), n=n_fft)[:n]
    grain = colored_noise(n, rng, beta=1.4, lo=scrape_band[0], hi=scrape_band[1], order=2) * 0.16
    return res + grain


def master_write_wav(
    path: Path,
    sig: np.ndarray,
    target_lufs: float,
    max_tp_db: float = -3.0,
    hp_hz: float = 28.0,
    is_loop: bool = False,
    fade_in_ms: float = 3.0,
    fade_out_ms: float = 18.0,
) -> dict:
    """Calibrated ITU-R BS.1770-4 LUFS master writer with 4x oversampled true-peak protection."""
    arr = np.asarray(sig, dtype=np.float64)
    arr = arr - float(np.mean(arr))
    if hp_hz > 0.0:
        arr = fft_filter(arr, lo=hp_hz, hi=None, order=2)

    if not is_loop:
        fi = min(int(fade_in_ms * 0.001 * SR), len(arr) // 10)
        fo = min(int(fade_out_ms * 0.001 * SR), len(arr) // 5)
        if fi > 2:
            arr[:fi] *= 0.5 - 0.5 * np.cos(np.linspace(0.0, math.pi, fi))
        if fo > 2:
            arr[-fo:] *= 0.5 + 0.5 * np.cos(np.linspace(0.0, math.pi, fo))

    # Scale to exact target K-weighted LUFS
    cur_lufs = measure_lufs(arr)
    gain_db = target_lufs - cur_lufs
    arr = arr * (10.0 ** (gain_db / 20.0))

    # Soft-knee peak protection ONLY if true peak exceeds max_tp_db (never crushes clean transients!)
    tp_db = measure_true_peak_db(arr)
    if tp_db > max_tp_db:
        ceil = 10.0 ** (max_tp_db / 20.0)
        over = tp_db - max_tp_db
        if over <= 3.5:
            # Gentle transparent soft knee above 82% of ceiling
            knee = ceil * 0.82
            mag = np.abs(arr)
            above = mag > knee
            if np.any(above):
                excess = (mag[above] - knee) / max(ceil - knee, 1e-6)
                arr[above] = np.sign(arr[above]) * (knee + (ceil - knee) * np.tanh(excess))
        tp_db = measure_true_peak_db(arr)
        if tp_db > max_tp_db:
            arr *= 10.0 ** ((max_tp_db - tp_db) / 20.0)
            tp_db = measure_true_peak_db(arr)

    # Final post-limiting DC removal (guarantees DC < -90 dBFS on short asymmetric impacts!)
    arr = arr - float(np.mean(arr))
    arr = np.clip(arr, -0.995, 0.995)
    pcm = np.round(arr * 32767.0).astype("<i2")
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())

    final_f = pcm.astype(np.float64) / 32768.0
    final_lufs = measure_lufs(final_f)
    final_rms = 20.0 * math.log10(math.sqrt(float(np.mean(final_f * final_f))) + 1e-12)
    final_pk = 20.0 * math.log10(float(np.max(np.abs(final_f))) + 1e-12)
    return {
        "file": str(path.relative_to(ROOT / "Prototype" / "Assets" / "CTCC")).replace("\\", "/"),
        "dur": round(len(pcm) / SR, 3),
        "lufs": round(final_lufs, 2),
        "rms": round(final_rms, 2),
        "peak": round(final_pk, 2),
        "tp": round(tp_db, 2),
        "loop": is_loop,
        "sha256": hashlib.sha256(path.read_bytes()).hexdigest()[:16],
    }


# =============================================================================
# 2. SEAMLESS ENVIRONMENTAL & HOSPITAL ROOM TONE LOOPS (WARM, ANTI-FATIGUE)
# =============================================================================
def synth_rain_loop(dur: float = 30.0) -> np.ndarray:
    """Rich tropical monsoon rain: deep wet-asphalt low-mid wash + stochastic foliage/puddle droplets, de-harshed."""
    rng = make_rng(50101)
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    ph = 2.0 * math.pi * t / dur
    # Gentle multi-harmonic monsoon wind gust swell (exact periodic cycle)
    gust = 0.84 + 0.10 * np.sin(ph + 0.4) + 0.06 * np.cos(3.0 * ph + 1.2) + 0.04 * np.sin(5.0 * ph)

    # Layer 1: Warm wet-ground & courtyard sheet wash (pink-brown slope, NOT bright white hiss!)
    sheet_low = circular_band_noise(n, rng, beta=1.75, lo=95.0, hi=1400.0, order=2) * 0.72
    sheet_mid = circular_band_noise(n, rng, beta=1.55, lo=650.0, hi=4600.0, order=2) * 0.34
    # Layer 2: Thousands of discrete raindrop splatters on asphalt/puddles/broad leaves
    drops = np.zeros(n, dtype=np.float64)
    for _ in range(int(dur * 48)):
        pos = rng.uniform(0.0, dur)
        ln = int(rng.uniform(0.008, 0.026) * SR)
        lt = np.arange(ln, dtype=np.float64) / SR
        f0 = rng.uniform(620.0, 2100.0)
        # Water-drop bubble chirp + tiny spray tick
        drop = (
            np.sin(2.0 * math.pi * (f0 * lt + 180.0 * lt * lt)) * np.exp(-lt / 0.0055) * 0.42
            + colored_noise(ln, rng, beta=1.2, lo=900.0, hi=4200.0, order=2) * np.exp(-lt / 0.006) * 0.58
        )
        add_at(drops, drop, pos, gain=rng.uniform(0.08, 0.34), wrap=True)

    mix = (sheet_low + sheet_mid) * gust + drops * 0.52
    # Fletcher-Munson ear-comfort dip around 3.4 kHz so extended courtyard play stays atmospheric & warm
    mix = bell_eq(mix, 3400.0, 1.1, -6.5)
    mix = bell_eq(mix, 7200.0, 0.9, -4.0)
    return mix


def synth_rain_on_window_loop(dur: float = 30.0) -> np.ndarray:
    """30s non-repeating indoor monsoon rain pattering on 1987 wooden-frame hospital window glass."""
    rng = make_rng(50102)
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    ph = 2.0 * math.pi * t / dur
    gust = 0.80 + 0.14 * np.sin(ph + 0.9) + 0.06 * np.sin(3.0 * ph + 2.1)

    # Muffled exterior storm felt through 5mm window glass (steep lowpass < 1150 Hz)
    muffled = circular_band_noise(n, rng, beta=1.8, lo=85.0, hi=1050.0, order=3) * 0.58 * gust
    # Discrete soft glass-pane raindrop taps & irregular wind-blown rivulets (non-repetitive over 30s!)
    taps = np.zeros(n, dtype=np.float64)
    glass_ratios = [1.0, 1.68, 2.41, 3.19, 4.05]
    for _ in range(int(dur * 26)):
        pos = rng.uniform(0.0, dur)
        ln = int(rng.uniform(0.012, 0.032) * SR)
        f_pane = rng.uniform(420.0, 1180.0)
        tap = modal_body(ln, f_pane, glass_ratios, 0.0055, 1.4, rng, bright_tilt=1.2)
        imp = hertzian_contact(ln, 1.1, rng, hi_hz=3200.0) * 0.35
        add_at(taps, tap * 0.52 + imp * 0.48, pos, gain=rng.uniform(0.06, 0.34), wrap=True)

    mix = muffled + taps * 0.58
    mix = bell_eq(mix, 3600.0, 1.1, -7.0)
    return fft_filter(mix, lo=65.0, hi=5200.0, order=2)


def synth_roof_loop(dur: float = 30.0) -> np.ndarray:
    """Warm muffled corrugated iron awning rain drumming (low-mid resonance, zero metallic glare)."""
    rng = make_rng(50103)
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    ph = 2.0 * math.pi * t / dur
    swell = 0.82 + 0.12 * np.cos(ph * 2.0) + 0.06 * np.sin(ph * 5.0)
    bed = circular_band_noise(n, rng, beta=1.7, lo=110.0, hi=1750.0, order=2) * swell * 0.72
    # Heavy canopy drops hitting corrugated sheet metal
    hits = np.zeros(n, dtype=np.float64)
    sheet_ratios = [1.0, 1.49, 2.13, 2.86, 3.74]
    for _ in range(int(dur * 14)):
        pos = rng.uniform(0.0, dur)
        ln = int(0.055 * SR)
        f0 = rng.uniform(210.0, 440.0)
        h = modal_body(ln, f0, sheet_ratios, 0.016, 1.5, rng, bright_tilt=1.15)
        add_at(hits, h, pos, gain=rng.uniform(0.08, 0.30), wrap=True)
    mix = bed + hits * 0.45
    return bell_eq(mix, 3200.0, 1.0, -6.0)


def synth_rumble_loop(dur: float = 30.0) -> np.ndarray:
    """Deep distant monsoon wind & low atmospheric storm pressure (broadband brownian, zero sine drone)."""
    rng = make_rng(50104)
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    ph = 2.0 * math.pi * t / dur
    swell = 0.62 + 0.22 * np.sin(ph + 0.3) + 0.16 * np.cos(2.0 * ph + 1.5)
    low = circular_band_noise(n, rng, beta=2.1, lo=28.0, hi=145.0, order=3) * 0.85
    mid = circular_band_noise(n, rng, beta=1.8, lo=90.0, hi=380.0, order=2) * 0.25
    return (low + mid) * swell


def synth_drips_loop(dur: float = 30.0, basement: bool = False) -> np.ndarray:
    """Sparse realistic water droplets falling into wet terrazzo / enamel basin / B1 concrete sump."""
    rng = make_rng(50105 if not basement else 50106)
    n = int(dur * SR)
    # Barely-audible damp air floor
    bed = circular_band_noise(n, rng, beta=1.8, lo=75.0, hi=480.0, order=2) * 0.04
    onsets = []
    cur = rng.uniform(0.6, 1.8)
    while cur < dur - 0.5:
        onsets.append(cur)
        # Natural irregular gravity drip clustering (occasionally double-drop)
        cur += rng.uniform(0.28, 0.55) if rng.random() < 0.18 else rng.uniform(1.65, 3.60)
    for pos in onsets:
        ln = int(0.18 * SR)
        lt = np.arange(ln, dtype=np.float64) / SR
        # Minnaert bubble cavity rising frequency chirp
        f0 = rng.uniform(620.0, 1180.0) if not basement else rng.uniform(520.0, 960.0)
        f_rise = f0 * (1.0 + 0.55 * (1.0 - np.exp(-lt / 0.018)))
        bubble = np.sin(2.0 * math.pi * np.cumsum(f_rise) / SR) * np.exp(-lt / 0.016) * (1.0 - np.exp(-lt / 0.0012))
        splash = colored_noise(ln, rng, beta=1.3, lo=1100.0, hi=4600.0, order=2) * np.exp(-lt / 0.011) * 0.35
        drop = bubble * 0.72 + splash * 0.38
        if basement:
            # Subtle damp concrete pipe early reflection
            drop = subtle_room_ir(drop, 0.42, 2100.0, 0.34, int(pos * 1000) + 77, [(19.0, 0.35), (46.0, 0.22)])
        add_at(bed, drop, pos, gain=rng.uniform(0.45, 1.0), wrap=True)
    return bed


def synth_fan_loop(dur: float = 30.0) -> np.ndarray:
    """Authentic 1987 Vietnamese 3-blade ceiling fan: soft aerodynamic blade-pass whoosh + subtle motor bearing."""
    rng = make_rng(50107)
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    # 3 blades x ~1.72 rev/s = 5.1667 Hz exact integer cycles over 30s (155 cycles)
    blade_hz = 155.0 / dur
    blade_mod = 0.72 + 0.28 * (0.5 + 0.5 * np.cos(2.0 * math.pi * blade_hz * t)) ** 1.6
    # Aerodynamic air movement (dominant component — warm & gentle, NOT a 50 Hz sine horn!)
    air = circular_band_noise(n, rng, beta=1.85, lo=38.0, hi=420.0, order=2) * blade_mod * 0.85
    # Subtle slightly worn bearing flutter (mid-low texture)
    bearing = circular_band_noise(n, rng, beta=1.5, lo=220.0, hi=880.0, order=2) * (0.14 + 0.08 * blade_mod)
    # Very restrained thermally-drifting 50/100 Hz motor hum (kept -16 dB below air!)
    drift = 0.14 * np.sin(2.0 * math.pi * (2.0 / dur) * t)
    ph50 = 2.0 * math.pi * (50.0 * t + drift)
    motor = (0.065 * np.sin(ph50) + 0.032 * np.sin(2.0 * ph50 + 0.5)) * (0.9 + 0.1 * np.sin(2.0 * math.pi * (3.0 / dur) * t))
    return air + bearing + motor


def synth_tube_loop(dur: float = 30.0) -> np.ndarray:
    """Restrained 2005 hospital T8 fluorescent ballast room tone (warm institutional buzz, zero ear drill)."""
    rng = make_rng(50108)
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    # Narrowband filtered pink noise centered around 100/200/300 Hz mimics real laminated transformer sheets
    air = circular_band_noise(n, rng, beta=1.5, lo=80.0, hi=1400.0, order=2) * 0.55
    b100 = circular_band_noise(n, rng, beta=0.0, lo=97.0, hi=103.5, order=3) * 0.42
    b200 = circular_band_noise(n, rng, beta=0.0, lo=196.0, hi=204.5, order=3) * 0.22
    b300 = circular_band_noise(n, rng, beta=0.0, lo=295.0, hi=305.5, order=3) * 0.10
    # Tiny organic mains presence (-18 dB softer than old pure sine!)
    ph = 2.0 * math.pi * (100.0 * t + 0.06 * np.sin(2.0 * math.pi * (3.0 / dur) * t))
    core = (0.12 * np.sin(ph) + 0.045 * np.sin(2.0 * ph + 0.4)) * (0.88 + 0.12 * np.sin(2.0 * math.pi * (4.0 / dur) * t))
    # Two very soft distant ballast micro-ticks over 30s
    ticks = np.zeros(n, dtype=np.float64)
    for pos in (9.4, 23.1):
        ln = int(0.055 * SR)
        tk = micro_crackle_stream(ln, rng, 95.0, (0.8, 2.5), (1200.0, 3800.0), beta=1.1) * np.hanning(ln) * 0.14
        add_at(ticks, tk, pos, wrap=True)
    return air + b100 + b200 + b300 + core + ticks


def synth_mech_room_loop(seed: int, kind: str, dur: float = 24.0) -> np.ndarray:
    """Organic room tones & machinery loops (EmergencyHum, B1_MechHum, B1_MorgueCompressor, S1, Archive, Campus, KF, Urban)."""
    rng = make_rng(seed)
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    ph = 2.0 * math.pi * t / dur

    if kind == "EmergencyHum":
        air = circular_band_noise(n, rng, beta=1.7, lo=45.0, hi=520.0, order=2) * 0.72
        xfmr = circular_band_noise(n, rng, beta=0.0, lo=96.0, hi=104.0, order=3) * 0.28
        core = 0.09 * np.sin(2.0 * math.pi * 50.0 * t + 0.1 * np.sin(2.0 * ph)) + 0.05 * np.sin(2.0 * math.pi * 100.0 * t)
        return air + xfmr + core
    if kind == "B1_MechHum":
        duct = circular_band_noise(n, rng, beta=1.8, lo=36.0, hi=310.0, order=3) * (0.80 + 0.12 * np.sin(3.0 * ph))
        pump = circular_band_noise(n, rng, beta=0.0, lo=47.0, hi=53.5, order=3) * 0.32 + circular_band_noise(n, rng, beta=0.0, lo=96.0, hi=104.5, order=3) * 0.18
        drift = 0.45 * np.sin(2.0 * ph) + 0.25 * np.cos(5.0 * ph)
        core = 0.045 * np.sin(2.0 * math.pi * 50.0 * t + drift) + 0.025 * np.sin(2.0 * math.pi * 100.0 * t + 2.0 * drift)
        return duct + pump + core
    if kind == "B1_MorgueCompressor":
        env = 0.74 + 0.26 * (0.5 + 0.5 * np.sin(2.0 * ph))
        air = circular_band_noise(n, rng, beta=1.5, lo=110.0, hi=920.0, order=2) * 0.68
        comp = circular_band_noise(n, rng, beta=0.0, lo=95.0, hi=102.0, order=3) * 0.36 * env
        core = 0.07 * np.sin(2.0 * math.pi * 98.5 * t) * env
        return air + comp + core
    if kind == "S1_BreezeWind":
        gust = 0.58 + 0.28 * np.sin(2.0 * ph + 0.4) + 0.14 * np.cos(3.0 * ph + 1.1)
        draft = circular_band_noise(n, rng, beta=1.75, lo=85.0, hi=640.0, order=3) * 0.78
        masonry = circular_band_noise(n, rng, beta=0.4, lo=290.0, hi=430.0, order=3) * 0.26
        return (draft + masonry) * gust
    if kind == "Archive_RoomTone":
        # Quiet dry 3F archive air + ultra-muffled distant roof rain
        room = circular_band_noise(n, rng, beta=1.75, lo=65.0, hi=460.0, order=3) * 0.82
        paper_air = circular_band_noise(n, rng, beta=1.6, lo=450.0, hi=1450.0, order=2) * 0.14
        return room + paper_air
    if kind == "Campus_WindTrees":
        sway = 0.65 + 0.24 * np.sin(2.0 * ph + 0.5) + 0.11 * np.cos(5.0 * ph)
        foliage = circular_band_noise(n, rng, beta=1.55, lo=280.0, hi=2600.0, order=2) * 0.65
        air = circular_band_noise(n, rng, beta=1.9, lo=80.0, hi=420.0, order=2) * 0.52
        return bell_eq((foliage + air) * sway, 3200.0, 1.0, -5.5)
    if kind == "Campus_DistantTraffic":
        bed = circular_band_noise(n, rng, beta=1.9, lo=55.0, hi=480.0, order=3) * 0.72
        pass_env = 0.76 + 0.28 * np.exp(-((t - 7.5) / 2.6) ** 2) + 0.24 * np.exp(-((t - 18.0) / 3.0) ** 2)
        return bed * pass_env
    if kind == "KF_BoilerHum_B":
        chug = 1.0 + 0.08 * np.sin(2.0 * math.pi * (96.0 / dur) * t)
        low = circular_band_noise(n, rng, beta=1.7, lo=48.0, hi=320.0, order=3) * 0.74 * chug
        steam = circular_band_noise(n, rng, beta=1.5, lo=360.0, hi=1800.0, order=2) * 0.28
        core = 0.07 * np.sin(2.0 * math.pi * 62.0 * t) * chug
        return low + steam + core
    if kind == "Urban_DistantTownNight_R":
        # NO synthetic 4280 Hz FM mosquito-cricket! Pure moody wet provincial town night air!
        rain_far = circular_band_noise(n, rng, beta=1.7, lo=180.0, hi=2400.0, order=2) * (0.48 + 0.10 * np.sin(2.0 * ph))
        town_low = circular_band_noise(n, rng, beta=2.0, lo=42.0, hi=190.0, order=3) * 0.62
        wire = circular_band_noise(n, rng, beta=0.6, lo=230.0, hi=390.0, order=3) * (0.14 + 0.10 * np.sin(3.0 * ph + 0.7))
        far_car = circular_band_noise(n, rng, beta=1.6, lo=110.0, hi=680.0, order=2) * np.exp(-((t - 11.4) / 2.8) ** 2) * 0.34
        return bell_eq(rain_far + town_low + wire + far_car, 3400.0, 1.0, -6.0)
    if kind == "Urban_HospitalStreetNight_B":
        air = circular_band_noise(n, rng, beta=1.7, lo=75.0, hi=1200.0, order=2) * 0.62
        veh = np.zeros(n, dtype=np.float64)
        for center, width, amp in ((5.8, 2.5, 0.34), (16.9, 3.0, 0.38)):
            env = np.exp(-((t - center) / width) ** 2)
            tire = circular_band_noise(n, rng, beta=1.55, lo=140.0, hi=880.0, order=2)
            eng = circular_band_noise(n, rng, beta=1.7, lo=65.0, hi=220.0, order=3)
            veh += env * amp * (tire * 0.62 + eng * 0.55)
        breeze = circular_band_noise(n, rng, beta=1.6, lo=260.0, hi=1800.0, order=2) * (0.18 + 0.08 * np.sin(3.0 * ph))
        return air + veh + breeze
    return circular_band_noise(n, rng, beta=1.6, lo=60.0, hi=900.0, order=2)


# =============================================================================
# 3. PHYSICAL MULTI-SURFACE FOOTSTEPS & CLOTH (WARM NATURAL SPECTRAL CENTROID)
# =============================================================================
def _resonant_band(x: np.ndarray, f0: float, q: float) -> np.ndarray:
    """2nd-order damped physical resonator transfer function (creates organic wood/rubber/stone formants, never sine beeps)."""
    n = len(x)
    if n < 8:
        return x.copy()
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    spec = np.fft.rfft(x)
    w = np.maximum(freqs, 1e-4) / max(f0, 20.0)
    # Physical RLC / damped harmonic oscillator bandpass response H(jw) = (jw/Q) / (1 - w^2 + jw/Q)
    denom = (1.0 - w * w) + 1j * (w / max(q, 0.45))
    h = (1j * (w / max(q, 0.45))) / denom
    h[0] = 0.0
    return np.fft.irfft(spec * h, n=n)


def _gamma_pulse(t: np.ndarray, t0: float, rise_s: float, order: float = 2.0) -> np.ndarray:
    """Finite-rise asymmetric viscoelastic force pulse: 0 before t0, smooth rounded rubber peak at t0 + rise_s."""
    dt = np.maximum(0.0, t - t0)
    u = dt / max(rise_s, 0.0005)
    env = (u ** order) * np.exp(order * (1.0 - u))
    return np.where(t >= t0, env, 0.0)


def _floor_early_reflections(sig: np.ndarray, rng: np.random.Generator, wet: float = 0.24, lp_hz: float = 1950.0) -> np.ndarray:
    """Subtle 1.62m floor-to-ear + nearby wall early micro-reflections so shoes sound grounded on the floor below you."""
    n = len(sig)
    refl = np.zeros(n, dtype=np.float64)
    # 4.7ms floor-to-ear bounce + shin/corridor early taps (7..19ms)
    for ms, g in (
        (rng.uniform(4.4, 5.4), 0.34),
        (rng.uniform(8.2, 11.5), 0.22),
        (rng.uniform(13.5, 18.8), 0.14),
    ):
        d = int(ms * 0.001 * SR)
        if 0 < d < n:
            sign = 1.0 if rng.random() > 0.45 else -1.0
            refl[d:] += sig[: n - d] * (g * sign)
    refl = fft_filter(refl, lo=110.0, hi=lp_hz, order=2, slope_beta=0.9)
    return sig + refl * wet


def _discrete_grit_grains(
    n: int,
    rng: np.random.Generator,
    t_start: float,
    t_end: float,
    count: int,
    band_hz: tuple[float, float],
    amp_range: tuple[float, float] = (0.12, 0.45),
) -> np.ndarray:
    """Sparse discrete micro-dust / sand / tread-lug contacts (sounds like real grit, never white-noise static!)."""
    out = np.zeros(n, dtype=np.float64)
    for _ in range(count):
        ts = rng.uniform(t_start, t_end)
        idx = int(ts * SR)
        g_ms = rng.uniform(1.1, 3.2)
        ln = max(16, int(g_ms * 0.001 * SR))
        if idx + ln >= n:
            continue
        lt = np.arange(ln, dtype=np.float64) / SR
        p = _gamma_pulse(lt, 0.0, g_ms * 0.00024, order=1.5)
        raw = rng.standard_normal(ln) * p
        out[idx : idx + ln] += raw * rng.uniform(amp_range[0], amp_range[1])
    if float(np.max(np.abs(out))) < 1e-9:
        return out
    out = fft_filter(out, lo=band_hz[0], hi=band_hz[1], order=2, slope_beta=1.35)
    pk = float(np.max(np.abs(out)))
    return out / max(pk, 1e-9) if pk > 1e-9 else out


def synth_footstep(surface: str, variant: int) -> np.ndarray:
    """DEC-AUDIO-AAA-03 Biomechanical Viscoelastic First-Person Footstep (8 variations/surface).

    Models a real rubber-soled leather hospital shoe (Minh, 2012) heard from 1.62m ear height:
      Stage 1: Finite-rise viscoelastic heel compression exciting damped floor-slab & shoe-heel cavity formants.
      Stage 2: Genuine 40-65ms weight-transfer valley with subtle leather upper flex (creates human 'du-dup' roll).
      Stage 3: Properly time-aligned forefoot/ball roll & tread micro-asperities specific to each hospital floor.
      Stage 4: Subtle 4-18ms floor-to-ear early reflections & calf/body high-frequency shadowing (LPF ~4.4 kHz).
    Zero sine-kick boom (<78 Hz removed), zero exponential noise-burst static, tight natural crest factor!
    """
    import zlib
    seed = 60500 + (zlib.crc32(surface.encode("utf-8")) % 9000) + variant * 173
    rng = make_rng(seed)
    dur = 0.34 if surface in ("AsphaltWet", "LeavesWet", "CorridorTile") else 0.29
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR

    # Natural biomechanical per-step timing & weight micro-variation
    weight = rng.uniform(0.84, 1.12)
    t_heel = rng.uniform(0.004, 0.009)
    t_ball = t_heel + rng.uniform(0.072, 0.106)
    heel_rise = rng.uniform(0.0042, 0.0066)
    ball_rise = rng.uniform(0.0072, 0.0112)

    # Raw viscoelastic excitation sources (finite rise, rounded peak — NEVER a t=0 noise cliff!)
    env_heel = _gamma_pulse(t, t_heel, heel_rise, order=2.0)
    env_ball = _gamma_pulse(t, t_ball, ball_rise, order=1.8)
    env_mid_flex = _gamma_pulse(t, t_heel + (t_ball - t_heel) * 0.52, 0.014, order=2.0)

    # Organic micro-textured rubber contact excitations
    exc_heel = env_heel * (0.42 + 0.58 * colored_noise(n, rng, beta=1.35, lo=65.0, hi=3400.0, order=2)) * weight
    exc_ball = env_ball * (0.38 + 0.62 * colored_noise(n, rng, beta=1.45, lo=80.0, hi=2900.0, order=2)) * (0.58 * weight)

    # Surface-tuned physical resonator formants (floor slab + rubber heel cavity + leather sole body)
    if surface == "Terrazzo":
        # Dense polished stone-mosaic floor (LOC02 Reception / Ward 101): warm muted rubber 'thup-tup'
        slab = _resonant_band(exc_heel, rng.uniform(118.0, 146.0), 1.9) * 0.92 + _resonant_band(exc_ball, rng.uniform(130.0, 162.0), 1.7) * 0.54
        heel_cav = _resonant_band(exc_heel, rng.uniform(340.0, 425.0), 2.5) * 0.56 + _resonant_band(exc_heel, rng.uniform(760.0, 960.0), 2.3) * 0.28
        ball_cav = _resonant_band(exc_ball, rng.uniform(290.0, 380.0), 2.1) * 0.42 + _resonant_band(exc_ball, rng.uniform(680.0, 880.0), 2.0) * 0.22
        grit = _discrete_grit_grains(n, rng, t_heel + 0.004, t_ball + 0.045, rng.integers(5, 10), (950.0, 2900.0)) * 0.085
        # Subtle dry rubber grip micro-rub on ~25% of takes
        grip = np.zeros(n, dtype=np.float64)
        if variant % 4 == 1:
            grip = _resonant_band(env_ball * colored_noise(n, rng, beta=1.2, lo=900.0, hi=2400.0, order=2), rng.uniform(1320.0, 1680.0), 4.2) * 0.09
        out = slab + heel_cav + ball_cav + grit + grip
        refl_wet, refl_lp = 0.28, 2100.0

    elif surface == "CorridorTile":
        # Aged 20x20cm Vietnamese cement tile over hollow mortar bed (LOC03/STAFF): slightly crisper woody-stone 'tok-tup'
        slab = _resonant_band(exc_heel, rng.uniform(128.0, 162.0), 2.2) * 0.88 + _resonant_band(exc_ball, rng.uniform(140.0, 175.0), 1.9) * 0.52
        tile_body = (
            _resonant_band(exc_heel, rng.uniform(410.0, 515.0), 3.0) * 0.58
            + _resonant_band(exc_heel, rng.uniform(920.0, 1180.0), 2.8) * 0.32
            + _resonant_band(exc_ball, rng.uniform(360.0, 460.0), 2.4) * 0.40
        )
        # Fine corridor dust grains crunching gently under sole roll
        grit = _discrete_grit_grains(n, rng, t_heel + 0.003, t_ball + 0.055, rng.integers(8, 15), (900.0, 3200.0)) * 0.12
        out = slab + tile_body + grit
        refl_wet, refl_lp = 0.32, 2250.0

    elif surface == "ConcreteDry":
        # Brushed dry portico concrete: duller heavy slab thud + drier fine sand abrasion
        slab = _resonant_band(exc_heel, rng.uniform(102.0, 128.0), 1.7) * 0.96 + _resonant_band(exc_ball, rng.uniform(118.0, 148.0), 1.6) * 0.58
        body = _resonant_band(exc_heel, rng.uniform(285.0, 360.0), 2.0) * 0.52 + _resonant_band(exc_ball, rng.uniform(310.0, 420.0), 1.8) * 0.36
        sand_heel = _discrete_grit_grains(n, rng, t_heel + 0.002, t_heel + 0.036, rng.integers(7, 13), (850.0, 3400.0)) * 0.13
        sand_ball = _discrete_grit_grains(n, rng, t_ball + 0.004, t_ball + 0.068, rng.integers(10, 18), (780.0, 3100.0)) * 0.15
        out = slab + body + sand_heel + sand_ball
        refl_wet, refl_lp = 0.18, 1750.0

    elif surface == "AsphaltWet":
        # Rain-dampened coarse courtyard asphalt: solid muted rubber plant + delicate wet-film peel & micro-spray
        slab = _resonant_band(exc_heel, rng.uniform(98.0, 124.0), 1.65) * 0.92 + _resonant_band(exc_ball, rng.uniform(112.0, 142.0), 1.6) * 0.56
        body = _resonant_band(exc_heel, rng.uniform(270.0, 355.0), 2.0) * 0.46 + _resonant_band(exc_ball, rng.uniform(260.0, 360.0), 1.9) * 0.34
        # Damp surface grit + gentle wet suction release on forefoot lift (t_ball + 25..80ms)
        wet_grit = _discrete_grit_grains(n, rng, t_heel + 0.005, t_ball + 0.075, rng.integers(12, 20), (620.0, 2900.0)) * 0.14
        peel_env = _gamma_pulse(t, t_ball + 0.022, 0.024, order=1.6)
        peel = colored_noise(n, rng, beta=1.55, lo=420.0, hi=2100.0, order=2) * peel_env * 0.24
        # Tiny scattered water-film micro-droplets on heel & ball impact (NOT loud white spray!)
        drops = _discrete_grit_grains(n, rng, t_heel + 0.008, t_ball + 0.095, rng.integers(8, 14), (1100.0, 3400.0)) * 0.10
        out = slab + body + wet_grit + peel + drops
        refl_wet, refl_lp = 0.14, 1650.0

    elif surface == "MetalGrate":
        # Heavy cast-iron drain grate / stainless door sill: damped low-mid iron settle + tight heel-edge clack
        slab = _resonant_band(exc_heel, rng.uniform(115.0, 145.0), 2.2) * 0.78 + _resonant_band(exc_ball, rng.uniform(135.0, 168.0), 2.0) * 0.45
        iron_modes = [1.0, 1.43, 1.91, 2.47, 3.12, 3.84, 4.65]
        iron = np.zeros(n, dtype=np.float64)
        add_at(iron, modal_body(int(0.18 * SR), rng.uniform(182.0, 224.0), iron_modes, 0.024, 1.45, rng, bright_tilt=1.28) * 0.44, t_heel)
        add_at(iron, modal_body(int(0.14 * SR), rng.uniform(210.0, 255.0), iron_modes[:5], 0.017, 1.50, rng, bright_tilt=1.32) * 0.26, t_ball)
        grit = _discrete_grit_grains(n, rng, t_heel + 0.003, t_ball + 0.045, rng.integers(6, 11), (1000.0, 3400.0)) * 0.09
        out = slab + iron + grit
        refl_wet, refl_lp = 0.20, 2100.0

    elif surface == "LeavesWet":
        # Damp fallen courtyard leaves over wet earth: soft muffled cushion + irregular warm leafy folds (zero tin foil!)
        earth = _resonant_band(exc_heel, rng.uniform(92.0, 118.0), 1.5) * 0.82 + _resonant_band(exc_ball, rng.uniform(105.0, 132.0), 1.5) * 0.52
        squish_env = _gamma_pulse(t, t_heel + 0.008, 0.022, order=1.6) + 0.62 * _gamma_pulse(t, t_ball, 0.026, order=1.5)
        squish = colored_noise(n, rng, beta=1.75, lo=180.0, hi=1150.0, order=2) * squish_env * 0.34
        # Soft damp leaf folds (lower frequency & rounder than dry crisp foil)
        folds = _discrete_grit_grains(n, rng, t_heel + 0.006, t_ball + 0.088, rng.integers(14, 24), (520.0, 2400.0)) * 0.20
        out = earth + squish + folds
        refl_wet, refl_lp = 0.12, 1500.0

    else:
        out = _resonant_band(exc_heel, 130.0, 1.8) + _resonant_band(exc_ball, 145.0, 1.8) * 0.55
        refl_wet, refl_lp = 0.22, 1900.0

    # Subtle leather shoe-upper bend during mid-step arch flex (human warmth!)
    leather = colored_noise(n, rng, beta=1.65, lo=220.0, hi=920.0, order=2) * env_mid_flex * 0.11
    out = out + leather

    # Ground the footstep in 1.62m floor-to-ear near-field geometry
    out = _floor_early_reflections(out, rng, wet=refl_wet, lp_hz=refl_lp)

    # Gentle soft-crest control so gritty takes never spike 6 dB louder than smooth terrazzo takes
    peak = float(np.max(np.abs(out))) + 1e-12
    norm = out / peak
    out = np.tanh(norm * 1.18) / math.tanh(1.18)

    # Natural ear-height shadowing: zero sub-78 Hz boom, -5.5 dB de-harsh at 3.1 kHz, warm rolloff above 3.6 kHz
    out = bell_eq(out, 3100.0, 1.0, -5.5)
    return fft_filter(out, lo=78.0, hi=3650.0, order=2)


def synth_sole_water(variant: int) -> np.ndarray:
    """Shallow puddle footstep: viscoelastic wet pavement plant + organic displaced water & resonant bubble wake."""
    rng = make_rng(60250 + variant * 89)
    n = int(SR * 0.42)
    t = np.arange(n, dtype=np.float64) / SR
    t_heel = 0.006
    t_ball = rng.uniform(0.078, 0.105)
    env_h = _gamma_pulse(t, t_heel, 0.007, order=1.8)
    env_b = _gamma_pulse(t, t_ball, 0.011, order=1.7)
    exc = (env_h + 0.58 * env_b) * colored_noise(n, rng, beta=1.55, lo=85.0, hi=2600.0, order=2)
    pavement = _resonant_band(exc, rng.uniform(108.0, 134.0), 1.65) * 0.72 + _resonant_band(exc, rng.uniform(280.0, 360.0), 1.8) * 0.34
    # Displaced water wave envelope (rises smoothly after heel entry, secondary splash on ball roll)
    wave_env = _gamma_pulse(t, t_heel + 0.010, 0.026, order=1.6) + 0.62 * _gamma_pulse(t, t_ball + 0.008, 0.032, order=1.5)
    spray = colored_noise(n, rng, beta=1.65, lo=340.0, hi=2650.0, order=2) * wave_env * 0.48
    bubbles = np.zeros(n, dtype=np.float64)
    for _ in range(16):
        pos = rng.uniform(0.018, 0.27)
        ln = int(0.038 * SR)
        lt = np.arange(ln, dtype=np.float64) / SR
        f0 = rng.uniform(390.0, 1280.0)
        f_r = f0 * (1.0 + 0.40 * (1.0 - np.exp(-lt / 0.012)))
        b = np.sin(2.0 * math.pi * np.cumsum(f_r) / SR) * np.exp(-lt / 0.010) * (1.0 - np.exp(-lt / 0.0012))
        add_at(bubbles, b, pos, gain=rng.uniform(0.04, 0.14))
    out = _floor_early_reflections(pavement + spray + bubbles, rng, wet=0.18, lp_hz=1800.0)
    out = bell_eq(out, 3300.0, 1.0, -5.5)
    return fft_filter(out, lo=76.0, hi=3900.0, order=2)


def synth_cloth_rustle(variant: int) -> np.ndarray:
    """Warm damp cotton jacket / raincoat movement rub (micro-fiber grain, zero harsh static)."""
    rng = make_rng(60300 + variant * 53)
    n = int(SR * 0.26)
    t = np.arange(n, dtype=np.float64) / SR
    env = np.sin(np.clip(t / 0.23, 0.0, 1.0) * math.pi) ** 1.5
    body = colored_noise(n, rng, beta=1.6, lo=240.0, hi=1450.0, order=2) * env * 0.72
    weave = micro_crackle_stream(n, rng, 180.0, (1.2, 3.8), (650.0, 2600.0), beta=1.4) * env * 0.42
    return fft_filter(body + weave, lo=160.0, hi=3200.0, order=2)


# =============================================================================
# 4. TACTILE PHYSICAL OBJECT INTERACTION FOLEY (ZERO SINE-BEEP / ZERO WHITE HISS)
# =============================================================================
def synth_paper_handle(variant: int, flip: bool = False) -> np.ndarray:
    """Realistic aged archival paper handling / turn-over: discrete cellulose fiber buckles + low sheet flex."""
    rng = make_rng((61000 if not flip else 61100) + variant * 79)
    dur = 0.38 if flip else 0.36
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    # Asymmetric hand-lift + curl + settle envelope
    if flip:
        env = (
            0.55 * np.exp(-((t - 0.075) / 0.045) ** 2)
            + 1.00 * np.exp(-((t - 0.175) / 0.055) ** 2)
            + 0.42 * np.exp(-((t - 0.285) / 0.040) ** 2)
        )
    else:
        env = (
            0.85 * np.exp(-((t - 0.10) / 0.055) ** 2)
            + 0.65 * np.exp(-((t - 0.22) / 0.060) ** 2)
        )
    # 1. Low-mid paper sheet flexural air slap (180-780 Hz — gives paper REAL body & weight!)
    flex = colored_noise(n, rng, beta=1.7, lo=170.0, hi=780.0, order=2) * env * 0.76
    # 2. Clustered cellulose fiber micro-creases (700-3600 Hz)
    crinkle = micro_crackle_stream(n, rng, 210.0, (0.9, 3.2), (680.0, 3800.0), beta=1.25, cluster_prob=0.58) * env * 0.62
    # 3. Delicate sheet edge snap mid-flip
    snap = np.zeros(n, dtype=np.float64)
    if flip:
        s_t0 = rng.uniform(0.145, 0.175)
        ln = int(0.055 * SR)
        sn = hertzian_contact(ln, 1.8, rng, hi_hz=3600.0) * 0.45
        add_at(snap, sn, s_t0)
    mix = flex + crinkle + snap
    return bell_eq(fft_filter(mix, lo=110.0, hi=5400.0, order=2), 3800.0, 1.0, -4.5)


def synth_f101_pen(variant: int = 0) -> np.ndarray:
    """Ballpoint pen stroke on heavy hospital F101 clipboard paper (warm desk body + cursive nib grain)."""
    rng = make_rng(61200 + variant * 37)
    dur = 0.49
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    # 3 cursive hand-pressure stroke swells across clipboard
    env = (
        0.78 * np.exp(-((t - 0.09) / 0.055) ** 2)
        + 0.95 * np.exp(-((t - 0.23) / 0.068) ** 2)
        + 0.68 * np.exp(-((t - 0.37) / 0.050) ** 2)
    )
    # Clipboard wood/paper backing resonance (220-1100 Hz)
    desk = colored_noise(n, rng, beta=1.6, lo=210.0, hi=1050.0, order=2) * env * 0.72
    # Steel ball rolling micro-grain on cotton paper fibers (900-3400 Hz, NOT 11 kHz hiss!)
    grain = micro_crackle_stream(n, rng, 260.0, (0.6, 2.0), (850.0, 3400.0), beta=1.25) * env * 0.56
    # Subtle initial pen-down contact tap at 0.035s
    tap = modal_body(int(0.03 * SR), 295.0, [1.0, 1.72, 2.65, 3.80], 0.0045, 1.5, rng) * 0.34
    out = desk + grain
    add_at(out, tap, 0.035)
    return fft_filter(out, lo=140.0, hi=4600.0, order=2)


def synth_pen_write_loop() -> np.ndarray:
    """Exact 4.50s seamless loop synced to Lan_ReceptionWrite (Phrase 1: 0.24..1.66s, Phrase 2: 2.36..3.54s)."""
    rng = make_rng(61250)
    dur = 4.50
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    body_tex = circular_band_noise(n, rng, beta=1.65, lo=185.0, hi=960.0, order=2) * 0.68
    nib_tex = micro_crackle_stream(n, rng, 240.0, (0.7, 2.1), (820.0, 3100.0), beta=1.3) * 0.44
    sig = np.zeros(n, dtype=np.float64)
    strokes = [
        (0.24, 0.048, 0.72, True), (0.31, 0.042, 0.65, False), (0.38, 0.056, 0.78, False),
        (0.51, 0.044, 0.68, True), (0.58, 0.062, 0.84, False), (0.67, 0.038, 0.60, False),
        (0.84, 0.052, 0.76, True), (0.92, 0.064, 0.88, False), (1.01, 0.046, 0.70, False),
        (1.08, 0.054, 0.74, False), (1.24, 0.048, 0.70, True), (1.32, 0.060, 0.82, False),
        (1.41, 0.050, 0.72, False), (1.49, 0.044, 0.64, False), (1.57, 0.058, 0.76, False),
        (2.36, 0.046, 0.74, True), (2.43, 0.058, 0.85, False), (2.52, 0.042, 0.68, False),
        (2.60, 0.052, 0.76, False), (2.76, 0.050, 0.72, True), (2.84, 0.064, 0.86, False),
        (2.94, 0.044, 0.66, False), (3.08, 0.048, 0.72, True), (3.16, 0.056, 0.80, False),
        (3.25, 0.042, 0.64, False), (3.34, 0.054, 0.74, False), (3.46, 0.036, 0.58, False),
    ]
    for idx, (start, s_dur, amp, tap_flag) in enumerate(strokes):
        m = (t >= start) & (t < start + s_dur)
        u = (t[m] - start) / max(s_dur, 1e-6)
        env = (np.sin(u * math.pi) ** 1.15) * (0.72 + 0.28 * np.sin(u * math.pi * (2.5 + idx % 3))) * amp
        sig[m] += body_tex[m] * env + nib_tex[m] * (env * np.sin(u * math.pi))
        if tap_flag:
            tp = modal_body(int(0.022 * SR), 265.0, [1.0, 1.78, 2.75], 0.004, 1.5, rng) * 0.26
            add_at(sig, tp, start, gain=amp)
    # Soft period dot & quiet sleeve rustle during rest
    dot = modal_body(int(0.022 * SR), 310.0, [1.0, 1.65, 2.8], 0.0038, 1.5, rng) * 0.24
    add_at(sig, dot, 3.54)
    sleeve = synth_cloth_rustle(0) * 0.16
    add_at(sig, sleeve, 3.88)
    return fft_filter(sig, lo=130.0, hi=4200.0, order=2)


def synth_stamp() -> np.ndarray:
    """Heavy turned-wood Vietnamese hospital rubber ink stamp onto thick ledger desk."""
    rng = make_rng(61300)
    n = int(SR * 0.35)
    t = np.arange(n, dtype=np.float64) / SR
    # 1. Soft rubber cushion compress on paper (0..18ms)
    rubber = colored_noise(n, rng, beta=1.8, lo=65.0, hi=520.0, order=2) * np.exp(-t / 0.016) * 0.78
    # 2. Hollow wooden desk thump (dense wood plate modes 92-380 Hz)
    wood_modes = [1.0, 1.47, 2.08, 2.74, 3.51, 4.28]
    desk = modal_body(n, 94.0, wood_modes, 0.028, 1.45, rng, pitch_drop_pct=0.14, bright_tilt=1.25) * 0.92
    # 3. Subtle wooden handle settle lift at 0.16s
    lift = colored_noise(n, rng, beta=1.5, lo=280.0, hi=1800.0, order=2) * np.exp(-((t - 0.165) / 0.018) ** 2) * 0.22
    return fft_filter(rubber + desk + lift, lo=38.0, hi=3600.0, order=2)


def synth_bakelite_switch(variant: int, dead_buzz: bool = False) -> np.ndarray:
    """Heavy 1987 Bakelite wall/desk switch: pre-travel click -> crisp spring snap -> hollow plastic box thock."""
    rng = make_rng(61400 + variant * 67 + (500 if dead_buzz else 0))
    dur = 0.48 if dead_buzz else 0.18
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    out = np.zeros(n, dtype=np.float64)
    # Stage 1: Thumb pressure pre-click (4ms)
    s1 = hertzian_contact(int(0.025 * SR), 0.75, rng, hi_hz=5200.0) * 0.42
    s1 += modal_body(int(0.025 * SR), 580.0, [1.0, 1.72, 2.68, 3.85, 5.10], 0.0045, 1.55, rng) * 0.35
    add_at(out, s1, 0.004)
    # Stage 2: Crisp toggle rocker snap + wall-box housing thock (23ms)
    ln2 = int(0.075 * SR)
    snap = hertzian_contact(ln2, 0.95, rng, hi_hz=6200.0) * 0.85
    box = modal_body(ln2, rng.uniform(340.0, 410.0), [1.0, 1.58, 2.31, 3.18, 4.22, 5.45, 6.80], 0.0072, 1.5, rng, bright_tilt=1.15) * 0.75
    add_at(out, snap + box, 0.022)
    if dead_buzz:
        # Subtle dry contact micro-arc fizz + brief dying 50/100 Hz relay groan
        tb = np.maximum(0.0, t - 0.032)
        mb = (t >= 0.032).astype(np.float64)
        env = mb * (1.0 - np.exp(-tb / 0.008)) * np.exp(-tb / 0.105)
        fizz = micro_crackle_stream(n, rng, 180.0, (0.5, 1.8), (1400.0, 5600.0), beta=1.1) * np.exp(-tb / 0.032) * mb * 0.28
        relay = colored_noise(n, rng, beta=1.4, lo=85.0, hi=380.0, order=2) * env * 0.34
        hum = (0.14 * np.sin(2.0 * math.pi * 50.0 * tb) + 0.18 * np.sin(2.0 * math.pi * 100.0 * tb)) * env
        out += fizz + relay + hum
    return fft_filter(out, lo=65.0, hi=7200.0, order=2)


def synth_flashlight_click(variant: int = 0) -> np.ndarray:
    """Rubber-booted halogen flashlight switch: muted rubber press -> crisp brass contact detent."""
    rng = make_rng(61500 + variant * 41)
    n = int(SR * 0.14)
    out = np.zeros(n, dtype=np.float64)
    # Rubber boot press
    boot = hertzian_contact(int(0.025 * SR), 1.4, rng, hi_hz=3200.0) * 0.36
    add_at(out, boot, 0.005)
    # Brass contact click inside aluminum barrel
    ln = int(0.065 * SR)
    click = hertzian_contact(ln, 0.65, rng, hi_hz=6800.0) * 0.78
    barrel = modal_body(ln, rng.uniform(460.0, 540.0), [1.0, 1.66, 2.49, 3.42, 4.65, 6.10], 0.0062, 1.55, rng, bright_tilt=1.15) * 0.62
    add_at(out, click + barrel, 0.021)
    return fft_filter(out, lo=90.0, hi=7800.0, order=2)


def synth_motorbike_switch() -> np.ndarray:
    """Vintage Super-Dream handlebar thumb slide switch + relay click."""
    rng = make_rng(61560)
    n = int(SR * 0.22)
    out = np.zeros(n, dtype=np.float64)
    slide = colored_noise(int(0.03 * SR), rng, beta=1.3, lo=800.0, hi=4200.0, order=2) * np.hanning(int(0.03 * SR)) * 0.35
    add_at(out, slide, 0.004)
    ln = int(0.08 * SR)
    detent = hertzian_contact(ln, 0.85, rng, hi_hz=5800.0) * 0.82
    housing = modal_body(ln, 520.0, [1.0, 1.62, 2.38, 3.40, 4.75], 0.0068, 1.5, rng, bright_tilt=1.2) * 0.60
    add_at(out, detent + housing, 0.022)
    return fft_filter(out, lo=80.0, hi=7000.0, order=2)


def synth_fan_pull_chain() -> np.ndarray:
    """Mechanical rotary/pull fan regulator switch clack + tiny brass bead chain rattle."""
    rng = make_rng(61580)
    n = int(SR * 0.42)
    out = np.zeros(n, dtype=np.float64)
    # 3 tiny bead ticks before heavy regulator click
    for ts, amp in ((0.012, 0.24), (0.028, 0.30), (0.044, 0.22)):
        ln = int(0.022 * SR)
        bead = modal_body(ln, rng.uniform(2100.0, 2900.0), [1.0, 1.48, 2.17, 3.04], 0.005, 1.5, rng) * 0.45
        add_at(out, bead, ts, gain=amp)
    # Main mechanical regulator detent clack at 0.058s
    ln2 = int(0.12 * SR)
    clack = hertzian_contact(ln2, 1.1, rng, hi_hz=5600.0) * 0.85
    box = modal_body(ln2, 390.0, [1.0, 1.58, 2.32, 3.28, 4.55], 0.010, 1.45, rng, bright_tilt=1.15) * 0.72
    add_at(out, clack + box, 0.058)
    # Soft winding surge (filtered broadband, NOT 100 Hz pure sine!)
    t = np.arange(n, dtype=np.float64) / SR
    tm = np.maximum(0.0, t - 0.075)
    surge = colored_noise(n, rng, beta=1.5, lo=85.0, hi=320.0, order=3) * (t >= 0.075) * np.exp(-tm / 0.14) * 0.20
    return fft_filter(out + surge, lo=65.0, hi=6800.0, order=2)


def synth_door_creak(variant: int, is_loop: bool = False) -> np.ndarray:
    """Authentic weathered Vietnamese timber hospital door + rusted iron pintle stick-slip creak."""
    rng = make_rng((62000 if not is_loop else 62050) + variant * 97)
    if is_loop:
        dur = 2.80
        pad = 0.55
        n_tot = int((dur + pad) * SR)
        t = np.arange(n_tot, dtype=np.float64) / SR
        rate = 44.0 + 16.0 * np.sin(2.0 * math.pi * 0.55 * t + 0.4) + 8.0 * np.cos(2.0 * math.pi * 1.35 * t)
        modes = [
            (185.0, 0.032, 0.75), (298.0, 0.026, 0.85), (462.0, 0.020, 0.72),
            (715.0, 0.015, 0.54), (1080.0, 0.010, 0.36), (1640.0, 0.007, 0.22),
            (2380.0, 0.004, 0.12),
        ]
        raw = stick_slip_creak(n_tot, rng, rate, modes, scrape_band=(240.0, 2200.0))
        raw = fft_filter(raw, lo=95.0, hi=3800.0, order=2)
        return seamless_wrap(raw, int(dur * SR), fade_sec=pad)
    else:
        dur = 0.75
        n = int(SR * dur)
        t = np.arange(n, dtype=np.float64) / SR
        base_r = rng.uniform(36.0, 56.0)
        rate = base_r + 18.0 * np.sin(math.pi * t / dur) + 9.0 * np.sin(2.0 * math.pi * 3.1 * t)
        modes = [
            (rng.uniform(165.0, 205.0), 0.030, 0.78),
            (rng.uniform(285.0, 345.0), 0.024, 0.85),
            (rng.uniform(470.0, 540.0), 0.018, 0.65),
            (rng.uniform(760.0, 880.0), 0.012, 0.44),
            (rng.uniform(1220.0, 1420.0), 0.008, 0.26),
            (rng.uniform(1950.0, 2250.0), 0.005, 0.14),
        ]
        env = np.sin(math.pi * np.clip(t / 0.70, 0.0, 1.0)) ** 1.15
        creak = stick_slip_creak(n, rng, rate, modes, scrape_band=(220.0, 2100.0)) * env
        # Subtle initial door-frame weight release thud
        thud = modal_body(int(0.09 * SR), 108.0, [1.0, 1.62, 2.45], 0.024, 1.5, rng) * 0.42
        add_at(creak, thud, 0.015)
        return fft_filter(creak, lo=75.0, hi=3800.0, order=2)


def synth_door_latch(variant: int) -> np.ndarray:
    """Crisp realistic wooden door closing into jamb + brass latch tongue click."""
    rng = make_rng(62100 + variant * 61)
    n = int(SR * 0.22)
    out = np.zeros(n, dtype=np.float64)
    # 1. Wood-on-wood frame contact thud (8ms)
    ln1 = int(0.11 * SR)
    frame = modal_body(ln1, rng.uniform(118.0, 148.0), [1.0, 1.56, 2.28, 3.15, 4.18], 0.018, 1.5, rng, pitch_drop_pct=0.10, bright_tilt=1.2) * 0.82
    frame += hertzian_contact(ln1, 1.6, rng, hi_hz=3200.0) * 0.48
    add_at(out, frame, 0.008)
    # 2. Brass latch tongue snapping into strike plate (34ms later)
    ln2 = int(0.08 * SR)
    latch = modal_body(ln2, rng.uniform(760.0, 940.0), [1.0, 1.44, 2.06, 2.82, 3.74, 4.88], 0.0075, 1.5, rng, bright_tilt=1.15) * 0.72
    latch += hertzian_contact(ln2, 0.7, rng, hi_hz=5800.0) * 0.65
    add_at(out, latch, 0.042)
    return fft_filter(out, lo=65.0, hi=6800.0, order=2)


def synth_drawer_slide(variant: int, is_loop: bool = False) -> np.ndarray:
    """Dry wooden/enameled hospital drawer sliding on rails (natural wood-grain rumble + soft rail tick)."""
    rng = make_rng((62200 if not is_loop else 62250) + variant * 83)
    if is_loop:
        dur = 2.45
        pad = 0.45
        n_tot = int((dur + pad) * SR)
        t = np.arange(n_tot, dtype=np.float64) / SR
        mod = 0.78 + 0.16 * np.sin(2.0 * math.pi * 2.8 * t) + 0.06 * np.cos(2.0 * math.pi * 7.1 * t)
        wood_body = colored_noise(n_tot, rng, beta=1.7, lo=115.0, hi=680.0, order=2) * mod * 0.85
        rail_grain = micro_crackle_stream(n_tot, rng, 190.0, (1.1, 3.5), (520.0, 2600.0), beta=1.35) * mod * 0.46
        raw = fft_filter(wood_body + rail_grain, lo=85.0, hi=3600.0, order=2)
        return seamless_wrap(raw, int(dur * SR), fade_sec=pad)
    else:
        dur = 0.68
        n = int(SR * dur)
        t = np.arange(n, dtype=np.float64) / SR
        env = np.clip(t / 0.045, 0.0, 1.0) * np.exp(-np.maximum(0.0, t - 0.34) * 9.5)
        mod = 0.76 + 0.24 * np.sin(2.0 * math.pi * 6.5 * t + rng.uniform(0, 3.0))
        wood = colored_noise(n, rng, beta=1.65, lo=110.0, hi=720.0, order=2) * env * mod * 0.82
        runner = micro_crackle_stream(n, rng, 210.0, (1.0, 3.0), (540.0, 2800.0), beta=1.35) * env * 0.48
        # Soft cushioned wooden stop at 0.46s
        ln = int(0.14 * SR)
        stop = modal_body(ln, rng.uniform(118.0, 145.0), [1.0, 1.54, 2.26, 3.12, 4.10], 0.018, 1.5, rng, pitch_drop_pct=0.08) * 0.68
        stop += hertzian_contact(ln, 2.0, rng, hi_hz=2200.0) * 0.42
        out = wood + runner
        add_at(out, stop, 0.46)
        return fft_filter(out, lo=70.0, hi=4200.0, order=2)


def synth_drawer_stop(variant: int) -> np.ndarray:
    """Heavy hollow wooden/metal drawer hitting end-stop (warm damped wood thud + subtle internal rattle)."""
    rng = make_rng(62300 + variant * 59)
    n = int(SR * 0.24)
    out = modal_body(n, rng.uniform(112.0, 138.0), [1.0, 1.52, 2.18, 2.96, 3.88, 4.95], 0.022, 1.5, rng, pitch_drop_pct=0.10, bright_tilt=1.25) * 0.85
    out += hertzian_contact(n, 2.4, rng, hi_hz=2600.0) * 0.52
    # Tiny secondary rattle of objects inside drawer 28ms later
    rattle = modal_body(int(0.06 * SR), rng.uniform(440.0, 620.0), [1.0, 1.66, 2.52], 0.008, 1.5, rng) * 0.24
    add_at(out, rattle, 0.028)
    return fft_filter(out, lo=55.0, hi=4000.0, order=2)


def synth_curtain_slide(variant: int) -> np.ndarray:
    """Hospital privacy cotton curtain swoosh + realistic metal grommet hooks sliding on aluminum track."""
    rng = make_rng(62400 + variant * 71)
    dur = 0.82
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    env = np.sin(math.pi * np.clip(t / 0.78, 0.0, 1.0)) ** 1.15
    # Heavy woven hospital cotton cloth sweep (warm 260-1800 Hz, NOT harsh 4 kHz white static!)
    cloth = colored_noise(n, rng, beta=1.6, lo=240.0, hi=1750.0, order=2) * env * 0.76
    weave = micro_crackle_stream(n, rng, 140.0, (1.4, 4.2), (600.0, 2600.0), beta=1.35) * env * 0.34
    # Discrete curtain ring clinks along galvanized ceiling rail (8-11 staggered micro-impacts!)
    rings = np.zeros(n, dtype=np.float64)
    for k in range(10):
        pos = 0.06 + k * rng.uniform(0.055, 0.072)
        if pos > 0.70:
            break
        ln = int(0.036 * SR)
        ring = modal_body(ln, rng.uniform(1350.0, 1950.0), [1.0, 1.52, 2.24, 3.12], 0.008, 1.45, rng, bright_tilt=1.2) * 0.38
        add_at(rings, ring, pos, gain=rng.uniform(0.4, 1.0))
    return bell_eq(fft_filter(cloth + weave + rings, lo=120.0, hi=4800.0, order=2), 3600.0, 1.0, -4.0)


def synth_contact_prop(kind: str, variant: int = 0) -> np.ndarray:
    """Replaces legacy 2-sine-wave + raw-white-noise contact foley with true physical material bodies."""
    rng = make_rng(62500 + abs(hash(kind)) % 5000 + variant * 43)

    if kind == "CH01_Plastic_Cradle":
        # Vintage 2005 heavy Bakelite phone handset lifting / resting into cradle (two damped hollow taps)
        n = int(SR * 0.26)
        out = np.zeros(n, dtype=np.float64)
        for ts, f0, amp in ((0.008, 390.0, 0.92), (0.082, 345.0, 0.72)):
            ln = int(0.095 * SR)
            tap = modal_body(ln, f0, [1.0, 1.58, 2.34, 3.22, 4.41, 5.72], 0.0095, 1.55, rng, bright_tilt=1.2) * 0.78
            tap += hertzian_contact(ln, 1.1, rng, hi_hz=4200.0) * 0.56
            add_at(out, tap, ts, gain=amp)
        return fft_filter(out, lo=85.0, hi=5600.0, order=2)

    if kind == "CH01_Enamel_Pedal":
        # Foot-pedal enameled steel hospital bin: iron foot-lever clunk -> hinged tin lid lift -> damped settle
        n = int(SR * 0.64)
        out = np.zeros(n, dtype=np.float64)
        # Pedal press (0.01s)
        p1 = modal_body(int(0.14 * SR), 195.0, [1.0, 1.48, 2.15, 2.94, 3.82, 4.91], 0.022, 1.45, rng, bright_tilt=1.15) * 0.75
        p1 += hertzian_contact(int(0.14 * SR), 1.5, rng, hi_hz=3800.0) * 0.45
        add_at(out, p1, 0.010)
        # Enamel lid swing-open hollow rattle (0.11s)
        p2 = modal_body(int(0.24 * SR), 320.0, [1.0, 1.42, 1.98, 2.67, 3.45, 4.38, 5.42], 0.032, 1.4, rng, bright_tilt=1.2) * 0.82
        add_at(out, p2, 0.108)
        # Soft secondary stop settle (0.24s)
        p3 = modal_body(int(0.14 * SR), 275.0, [1.0, 1.62, 2.41, 3.30], 0.018, 1.5, rng) * 0.44
        add_at(out, p3, 0.240)
        return fft_filter(out, lo=65.0, hi=5200.0, order=2)

    if kind == "CH01_Ceramic_Contact":
        # Ceramic porcelain cup/saucer gentle contact on counter (crisp glazed ceramic clink + hollow mug body)
        n = int(SR * 0.38)
        out = np.zeros(n, dtype=np.float64)
        ln = int(0.16 * SR)
        clink = modal_body(ln, 640.0, [1.0, 1.56, 2.29, 3.14, 4.18, 5.36, 6.72], 0.013, 1.45, rng, bright_tilt=1.25) * 0.76
        clink += hertzian_contact(ln, 0.65, rng, hi_hz=5600.0) * 0.46
        add_at(out, clink, 0.008)
        settle = modal_body(int(0.08 * SR), 580.0, [1.0, 1.64, 2.48], 0.008, 1.5, rng) * 0.34
        add_at(out, settle, 0.056)
        return fft_filter(out, lo=110.0, hi=6400.0, order=2)

    if kind == "CH01_PencilTap":
        # Cedar wooden pencil lightly tapped & rolling a fraction on wooden drawer base (ZERO sine beep!)
        n = int(SR * 0.32)
        out = np.zeros(n, dtype=np.float64)
        for ts, f0, amp in ((0.008, 490.0, 0.90), (0.046, 455.0, 0.46), (0.078, 470.0, 0.22)):
            ln = int(0.065 * SR)
            tap = modal_body(ln, f0, [1.0, 1.63, 2.47, 3.44, 4.62], 0.007, 1.55, rng, bright_tilt=1.25) * 0.74
            tap += hertzian_contact(ln, 0.9, rng, hi_hz=3600.0) * 0.54
            add_at(out, tap, ts, gain=amp)
        return fft_filter(out, lo=110.0, hi=4800.0, order=2)

    if kind == "CH01_ClipTouch":
        # Small spring-wire binder clip / tactile UI paper-clip touch (warm crisp micro-click, ZERO 2081 Hz beep!)
        n = int(SR * 0.32)
        out = np.zeros(n, dtype=np.float64)
        ln = int(0.075 * SR)
        click = hertzian_contact(ln, 0.60, rng, hi_hz=5200.0) * 0.78
        wire = modal_body(ln, rng.uniform(980.0, 1220.0), [1.0, 1.54, 2.26, 3.18, 4.34], 0.0065, 1.55, rng, bright_tilt=1.35) * 0.54
        body = modal_body(ln, 340.0, [1.0, 1.72, 2.65], 0.007, 1.5, rng) * 0.38
        add_at(out, click + wire + body, 0.008)
        return fft_filter(out, lo=110.0, hi=5600.0, order=2)

    if kind == "CH01_GauzeFold":
        # Soft dry medical cotton gauze / bandage folding (delicate warm fibrous cloth brush)
        n = int(SR * 0.32)
        t = np.arange(n, dtype=np.float64) / SR
        env = np.exp(-((t - 0.09) / 0.044) ** 2) + 0.52 * np.exp(-((t - 0.195) / 0.048) ** 2)
        fiber = micro_crackle_stream(n, rng, 175.0, (1.1, 3.4), (520.0, 2600.0), beta=1.35) * env * 0.65
        air = colored_noise(n, rng, beta=1.6, lo=240.0, hi=1400.0, order=2) * env * 0.55
        return fft_filter(fiber + air, lo=140.0, hi=3400.0, order=2)

    if kind == "CH01_Handset_Line":
        # Realistic 2005 Vietnamese landline handset dead-line capsule tone (NO harsh -13 LUFS 6kHz static!)
        n = int(SR * 2.40)
        t = np.arange(n, dtype=np.float64) / SR
        env = np.clip(t / 0.04, 0.0, 1.0) * np.clip((2.40 - t) / 0.12, 0.0, 1.0)
        # Warm telephone receiver capsule band (320-2650 Hz) + faint dying distant dial-hum & line crackle
        capsule = colored_noise(n, rng, beta=1.35, lo=320.0, hi=2550.0, order=3) * 0.42
        copper_hum = (0.14 * np.sin(2.0 * math.pi * 100.0 * t) + 0.06 * np.sin(2.0 * math.pi * 200.0 * t))
        distant_tone = 0.18 * (np.sin(2.0 * math.pi * 425.0 * t) + 0.15 * np.sin(2.0 * math.pi * 850.0 * t)) * np.exp(-2.2 * np.abs(t - 0.52))
        crackle = micro_crackle_stream(n, rng, 28.0, (0.6, 1.8), (600.0, 2400.0), beta=1.2) * 0.22
        return fft_filter((capsule + copper_hum + distant_tone + crackle) * env, lo=140.0, hi=2900.0, order=3)

    if kind == "CH01_UiTap":
        # Ultra-clean subtle tactile wood-paper click for UI interactions (never harsh or piercing)
        n = int(SR * 0.12)
        out = np.zeros(n, dtype=np.float64)
        ln = int(0.055 * SR)
        click = hertzian_contact(ln, 0.8, rng, hi_hz=3600.0) * 0.65
        body = modal_body(ln, rng.uniform(380.0, 480.0), [1.0, 1.68, 2.54, 3.60], 0.0055, 1.6, rng, bright_tilt=1.35) * 0.55
        add_at(out, click + body, 0.005)
        return fft_filter(out, lo=120.0, hi=4200.0, order=2)

    return np.zeros(int(SR * 0.25))


def synth_world_sfx(name: str) -> np.ndarray:
    """Physical modeling for heavy prop & world interaction SFX (dry/balanced, zero double-reverb)."""
    rng = make_rng(63000 + abs(hash(name)) % 9000)

    if name == "ClockTick":
        n = int(SR * 0.42)
        ln = int(0.08 * SR)
        # Mechanical wall clock escapement tick + hollow wooden/plastic clock box body
        esc = hertzian_contact(ln, 0.55, rng, hi_hz=5800.0) * 0.85
        gear = modal_body(ln, 1180.0, [1.0, 1.56, 2.24, 3.18, 4.25], 0.006, 1.55, rng, bright_tilt=1.2) * 0.65
        case = modal_body(ln, 340.0, [1.0, 1.62, 2.41], 0.015, 1.45, rng) * 0.52
        out = np.zeros(n, dtype=np.float64)
        add_at(out, esc + gear + case, 0.008)
        return fft_filter(out, lo=90.0, hi=6400.0, order=2)

    if name == "KeyJingle":
        # Heavy vintage hospital iron/brass keyring clinking naturally with footsteps (CH02+ Gatekeeper)
        n = int(SR * 1.10)
        out = np.zeros(n, dtype=np.float64)
        key_ratios = [1.0, 1.38, 1.84, 2.31, 2.89, 3.54, 4.22, 5.10]
        events = [(0.018, 1780.0, 0.88), (0.078, 2140.0, 0.64), (0.145, 1590.0, 1.00),
                  (0.245, 2320.0, 0.58), (0.355, 1920.0, 0.72), (0.495, 2460.0, 0.42)]
        for ts, f0, amp in events:
            ln = int(0.24 * SR)
            clink = modal_body(ln, f0, key_ratios, 0.032, 1.35, rng, bright_tilt=1.15) * 0.76
            hit = hertzian_contact(ln, 0.5, rng, hi_hz=7200.0) * 0.44
            add_at(out, clink + hit, ts, gain=amp)
        return bell_eq(fft_filter(out, lo=280.0, hi=8500.0, order=2), 3800.0, 1.0, -3.5)

    if name == "Slipper":
        # Child's soft rubber honeycomb slipper dragging briefly on terrazzo (SFX-AN)
        n = int(SR * 0.49)
        t = np.arange(n, dtype=np.float64) / SR
        e1 = np.exp(-((t - 0.10) / 0.032) ** 2)
        e2 = np.exp(-((t - 0.21) / 0.042) ** 2) * 0.72 + np.exp(-((t - 0.33) / 0.035) ** 2) * 0.36
        pad = colored_noise(n, rng, beta=1.7, lo=110.0, hi=820.0, order=2) * e1 * 0.85
        rubber = micro_crackle_stream(n, rng, 160.0, (1.2, 3.6), (420.0, 2350.0), beta=1.4) * e2 * 0.58
        return fft_filter(pad + rubber, lo=75.0, hi=3400.0, order=2)

    if name == "TrolleyRoll":
        # Heavy hospital steel gurney rolling across terrazzo tiles + tile-joint bumps + subtle rusted caster
        n = int(SR * 2.70)
        t = np.arange(n, dtype=np.float64) / SR
        travel = np.sin(math.pi * t / 2.70) ** 1.35
        rumble = colored_noise(n, rng, beta=1.8, lo=48.0, hi=340.0, order=2) * travel * 0.90
        # Tile seam clunks every ~0.34s
        seams = np.zeros(n, dtype=np.float64)
        for ts in np.arange(0.28, 2.35, 0.34):
            ln = int(0.08 * SR)
            bump = modal_body(ln, rng.uniform(135.0, 175.0), [1.0, 1.65, 2.52, 3.60], 0.015, 1.45, rng) * 0.55
            add_at(seams, bump, ts + rng.uniform(-0.02, 0.02), gain=float(np.sin(math.pi * ts / 2.70)))
        tray = micro_crackle_stream(n, rng, 65.0, (1.2, 3.8), (620.0, 2800.0), beta=1.3) * travel * 0.28
        # Organic stick-slip caster squeak (low level)
        rate = 62.0 + 18.0 * np.sin(2.0 * math.pi * 1.4 * t)
        squeak = stick_slip_creak(n, rng, rate, [(690.0, 0.015, 0.5), (1240.0, 0.010, 0.3)], (550.0, 1900.0))
        squeak *= travel * (0.5 + 0.5 * np.sin(2.0 * math.pi * 2.4 * t)) ** 4 * 0.22
        return fft_filter(rumble + seams + tray + squeak, lo=40.0, hi=4200.0, order=2)

    if name == "CabinetRoll":
        # Heavy rolling steel medical cabinet dragged aside across terrazzo (E12 reveal)
        n = int(SR * 1.35)
        t = np.arange(n, dtype=np.float64) / SR
        env = np.sin(math.pi * t / 1.35) ** 0.85
        rumble = colored_noise(n, rng, beta=1.85, lo=42.0, hi=320.0, order=2) * env * 0.92
        scrape = colored_noise(n, rng, beta=1.4, lo=320.0, hi=2200.0, order=2) * env * (0.55 + 0.45 * np.sin(2.0 * math.pi * 8.5 * t) ** 2) * 0.42
        sheet = modal_body(n, 165.0, [1.0, 1.54, 2.28, 3.12, 4.15], 0.14, 1.4, rng) * env * 0.30
        stop = modal_body(int(0.14 * SR), 96.0, [1.0, 1.58, 2.38, 3.45], 0.032, 1.4, rng) * 0.65
        out = rumble + scrape + sheet
        add_at(out, stop, 1.12)
        return fft_filter(out, lo=38.0, hi=4200.0, order=2)

    if name == "ChairScrape":
        # Wooden/steel hospital chair leg dragged across terrazzo tiles
        n = int(SR * 0.88)
        t = np.arange(n, dtype=np.float64) / SR
        env = np.clip(t / 0.05, 0.0, 1.0) * np.exp(-np.maximum(0.0, t - 0.44) * 7.5)
        rate = 24.0 + 14.0 * np.sin(2.0 * math.pi * 2.8 * t)
        modes = [(148.0, 0.028, 0.85), (275.0, 0.020, 0.72), (465.0, 0.014, 0.48), (820.0, 0.009, 0.28)]
        drag = stick_slip_creak(n, rng, rate, modes, (240.0, 1650.0)) * env
        settle = modal_body(int(0.12 * SR), 104.0, [1.0, 1.62, 2.48], 0.024, 1.5, rng) * 0.56
        add_at(drag, settle, 0.62)
        return fft_filter(drag, lo=60.0, hi=2800.0, order=2)

    if name == "PartitionKnock":
        # Two heavy muffled knuckles/fists behind hollow plaster partition wall
        n = int(SR * 1.45)
        out = np.zeros(n, dtype=np.float64)
        for ts, f0, amp in ((0.14, 84.0, 0.95), (0.64, 79.0, 0.78)):
            ln = int(0.32 * SR)
            thud = modal_body(ln, f0, [1.0, 1.52, 2.18, 2.95, 3.84], 0.042, 1.55, rng, pitch_drop_pct=0.14, bright_tilt=1.45) * 0.92
            thud += hertzian_contact(ln, 3.2, rng, hi_hz=680.0) * 0.45
            add_at(out, thud, ts, gain=amp)
        return fft_filter(out, lo=38.0, hi=760.0, order=3)

    if name == "DistantSteps":
        # Three muffled distant footsteps down empty corridor (NO key jingle!)
        n = int(SR * 2.45)
        out = np.zeros(n, dtype=np.float64)
        for k, (ts, amp) in enumerate(((0.18, 0.88), (0.94, 0.74), (1.74, 0.56))):
            st = synth_footstep("CorridorTile", k + 1)
            add_at(out, st, ts, gain=amp)
        out = fft_filter(out, lo=50.0, hi=1050.0, order=3)
        return subtle_room_ir(out, 0.85, 1100.0, 0.38, 63101, [(18.0, 0.32), (44.0, 0.22)])

    if name == "PAStatic":
        # Hospital wall PA speaker relay click + brief warm carrier squelch
        n = int(SR * 0.45)
        t = np.arange(n, dtype=np.float64) / SR
        out = np.zeros(n, dtype=np.float64)
        clk = hertzian_contact(int(0.05 * SR), 0.9, rng, hi_hz=4200.0) * 0.85
        clk += modal_body(int(0.05 * SR), 540.0, [1.0, 1.65, 2.48], 0.008, 1.5, rng) * 0.55
        add_at(out, clk, 0.008)
        squelch = colored_noise(n, rng, beta=1.2, lo=380.0, hi=2900.0, order=3) * np.sin(math.pi * t / 0.45) ** 1.4 * 0.24
        return fft_filter(out + squelch, lo=180.0, hi=3800.0, order=2)

    if name == "BreakerCut":
        # Heavy main industrial circuit breaker throw + power winding collapse
        n = int(SR * 1.25)
        t = np.arange(n, dtype=np.float64) / SR
        clunk = modal_body(int(0.28 * SR), 86.0, [1.0, 1.52, 2.24, 3.12, 4.35, 5.80], 0.036, 1.45, rng, pitch_drop_pct=0.16) * 0.95
        clunk += hertzian_contact(int(0.28 * SR), 1.8, rng, hi_hz=3600.0) * 0.65
        pf = 98.0 * np.exp(-t * 2.1) + 28.0
        die = (0.34 * np.sin(2.0 * math.pi * np.cumsum(pf) / SR) + 0.14 * np.sin(4.0 * math.pi * np.cumsum(pf) / SR)) * np.exp(-t * 2.4)
        out = die
        add_at(out, clunk, 0.015)
        return fft_filter(out, lo=32.0, hi=4800.0, order=2)

    if name == "PhoneBuzz":
        # Exact 1.35s: first pocket motor pulse in 0.04..0.34s (phonePocketBuzz contract!), second 0.46..0.75s, two soft alert tones 0.82/0.96s
        n = int(SR * 1.35)
        t = np.arange(n, dtype=np.float64) / SR
        p1 = np.clip((t - 0.04) / 0.018, 0.0, 1.0) * np.clip((0.335 - t) / 0.022, 0.0, 1.0) * ((t >= 0.04) & (t <= 0.335))
        p2 = np.clip((t - 0.46) / 0.018, 0.0, 1.0) * np.clip((0.75 - t) / 0.022, 0.0, 1.0) * ((t >= 0.46) & (t <= 0.75))
        benv = p1 + p2
        motor = (
            0.52 * np.sin(2.0 * math.pi * 142.0 * t)
            + 0.24 * np.sin(2.0 * math.pi * 284.0 * t + 0.4)
            + 0.22 * colored_noise(n, rng, beta=1.4, lo=160.0, hi=950.0, order=2)
        ) * benv
        tones = np.zeros(n, dtype=np.float64)
        for ts, freq in ((0.82, 1318.5), (0.96, 1760.0)):
            ln = int(0.24 * SR)
            lt = np.arange(ln, dtype=np.float64) / SR
            tn = (np.sin(2.0 * math.pi * freq * lt) + 0.16 * np.sin(4.0 * math.pi * freq * lt)) * (1.0 - np.exp(-lt * 160.0)) * np.exp(-lt * 12.0) * 0.42
            add_at(tones, tn, ts)
        return fft_filter(motor + tones, lo=70.0, hi=4600.0, order=2)

    if name in ("Switch", "SwitchToB", "SwitchToR"):
        dur = 0.90 if name == "Switch" else 0.95
        n = int(SR * dur)
        t = np.arange(n, dtype=np.float64) / SR
        air = colored_noise(n, rng, beta=1.9, lo=38.0, hi=380.0, order=2) * np.sin(math.pi * t / dur) ** 1.5 * 0.72
        if name == "SwitchToB":
            clk = hertzian_contact(int(0.05 * SR), 0.9, rng, hi_hz=4400.0) * 0.72
            surge = colored_noise(n, rng, beta=0.4, lo=95.0, hi=210.0, order=3) * np.clip(t / 0.28, 0.0, 1.0) * np.exp(-np.maximum(0.0, t - 0.5) * 3.2) * 0.45
            out = air + surge
            add_at(out, clk, 0.015)
            return out
        if name == "SwitchToR":
            clk = hertzian_contact(int(0.05 * SR), 1.1, rng, hi_hz=3600.0) * 0.68
            f_drop = 104.0 * np.exp(-t * 2.2) + 34.0
            drop = np.sin(2.0 * math.pi * np.cumsum(f_drop) / SR) * np.exp(-t * 2.8) * 0.48
            out = air + drop
            add_at(out, clk, 0.015)
            return out
        return air + np.sin(2.0 * math.pi * 56.0 * t) * np.sin(math.pi * t / dur) ** 1.6 * 0.24

    if name == "CH01_SignKnock":
        # Wind-blown rusted tin demolition sign knocking against iron fence post
        n = int(SR * 0.85)
        out = np.zeros(n, dtype=np.float64)
        tin_ratios = [1.0, 1.46, 2.09, 2.78, 3.64, 4.55, 5.62]
        for ts, amp in ((0.035, 1.00), (0.215, 0.48)):
            ln = int(0.32 * SR)
            hit = modal_body(ln, 188.0, tin_ratios, 0.052, 1.45, rng, bright_tilt=1.2) * 0.82
            hit += hertzian_contact(ln, 1.4, rng, hi_hz=3400.0) * 0.50
            add_at(out, hit, ts, gain=amp)
        return fft_filter(out, lo=65.0, hi=4800.0, order=2)

    if name == "CH01_KeyTurn":
        # Heavy brass gate key sliding into rusted iron padlock -> pin tumblers -> deadbolt throw
        n = int(SR * 0.95)
        out = np.zeros(n, dtype=np.float64)
        # 1. Key blade insertion scrape (0.04..0.22s)
        ln1 = int(0.18 * SR)
        ins = micro_crackle_stream(ln1, rng, 190.0, (0.7, 2.2), (1100.0, 4800.0), beta=1.15) * np.hanning(ln1) * 0.56
        ins += modal_body(ln1, 1650.0, [1.0, 1.54, 2.31, 3.18], 0.012, 1.45, rng) * 0.35
        add_at(out, ins, 0.04)
        # 2. Tumbler turn + bolt clank (0.34s & 0.54s)
        for ts, f0, amp in ((0.34, 880.0, 0.72), (0.54, 460.0, 1.00)):
            ln = int(0.16 * SR)
            bolt = modal_body(ln, f0, [1.0, 1.48, 2.14, 2.96, 3.92, 5.05], 0.018, 1.45, rng, bright_tilt=1.18) * 0.80
            bolt += hertzian_contact(ln, 0.9, rng, hi_hz=5600.0) * 0.65
            add_at(out, bolt, ts, gain=amp)
        return fft_filter(out, lo=85.0, hi=6800.0, order=2)

    if name == "CH01_LatchClick":
        n = int(SR * 0.42)
        out = np.zeros(n, dtype=np.float64)
        for ts, f0, amp in ((0.025, 1180.0, 0.72), (0.140, 820.0, 0.92)):
            ln = int(0.095 * SR)
            c = hertzian_contact(ln, 0.75, rng, hi_hz=5200.0) * 0.72
            c += modal_body(ln, f0, [1.0, 1.52, 2.24, 3.18, 4.35], 0.009, 1.5, rng, bright_tilt=1.25) * 0.65
            add_at(out, c, ts, gain=amp)
        return fft_filter(out, lo=90.0, hi=6200.0, order=2)

    if name == "CH01_GateSlam":
        # Massive heavy iron hospital gate slamming against concrete pillar + bar rattle
        n = int(SR * 1.45)
        out = np.zeros(n, dtype=np.float64)
        ln1 = int(0.95 * SR)
        slam = modal_body(ln1, 74.0, [1.0, 1.49, 2.08, 2.86, 3.74, 4.82, 6.15, 7.60], 0.088, 1.45, rng, pitch_drop_pct=0.18, bright_tilt=1.18) * 0.98
        slam += hertzian_contact(ln1, 2.8, rng, hi_hz=3800.0) * 0.72
        add_at(out, slam, 0.03)
        for ts, amp in ((0.24, 0.44), (0.43, 0.24)):
            ln2 = int(0.28 * SR)
            rat = modal_body(ln2, 310.0, [1.0, 1.54, 2.26, 3.18, 4.35], 0.032, 1.4, rng) * 0.56
            add_at(out, rat, ts, gain=amp)
        return subtle_room_ir(fft_filter(out, lo=32.0, hi=5400.0, order=2), 0.75, 2800.0, 0.24, 63201, [(22.0, 0.30), (54.0, 0.18)])

    if name == "CH01_BagZip":
        # Heavy waxed canvas backpack cloth rub + brass buckle clasp
        n = int(SR * 0.55)
        t = np.arange(n, dtype=np.float64) / SR
        env = np.sin(math.pi * np.clip(t / 0.38, 0.0, 1.0)) ** 1.2
        canvas = colored_noise(n, rng, beta=1.55, lo=220.0, hi=1850.0, order=2) * env * 0.72
        zip_teeth = micro_crackle_stream(n, rng, 280.0, (0.5, 1.6), (1100.0, 4200.0), beta=1.2) * env * 0.44
        clasp = modal_body(int(0.08 * SR), 1320.0, [1.0, 1.52, 2.31, 3.24], 0.009, 1.5, rng) * 0.48
        clasp += hertzian_contact(int(0.08 * SR), 0.7, rng, hi_hz=5200.0) * 0.40
        out = canvas + zip_teeth
        add_at(out, clasp, 0.21)
        return fft_filter(out, lo=95.0, hi=5400.0, order=2)

    if name == "CH01_ClipSnap":
        # Spring-steel clipboard jaw snapping shut onto paper & hardboard
        n = int(SR * 0.36)
        out = np.zeros(n, dtype=np.float64)
        ln = int(0.14 * SR)
        jaw = hertzian_contact(ln, 0.75, rng, hi_hz=6000.0) * 0.82
        metal = modal_body(ln, 920.0, [1.0, 1.54, 2.26, 3.18, 4.22], 0.012, 1.45, rng, bright_tilt=1.2) * 0.68
        board = modal_body(ln, 240.0, [1.0, 1.62, 2.48], 0.015, 1.5, rng) * 0.52
        add_at(out, jaw + metal + board, 0.025)
        return fft_filter(out, lo=80.0, hi=6400.0, order=2)

    if name == "CH01_LockedRattle":
        # Heavy locked wooden/iron hospital door handle pulled twice + deadbolt clunk
        n = int(SR * 0.62)
        out = np.zeros(n, dtype=np.float64)
        for ts, amp in ((0.02, 1.00), (0.14, 0.70), (0.29, 0.90), (0.41, 0.50)):
            ln = int(0.16 * SR)
            frame = modal_body(ln, 96.0, [1.0, 1.54, 2.26, 3.14, 4.25], 0.026, 1.45, rng, pitch_drop_pct=0.10) * 0.80
            bolt = modal_body(ln, 410.0, [1.0, 1.48, 2.12, 2.94, 3.88, 5.12], 0.016, 1.45, rng, bright_tilt=1.2) * 0.68
            click = hertzian_contact(ln, 1.0, rng, hi_hz=4400.0) * 0.52
            add_at(out, frame + bolt + click, ts, gain=amp)
        return fft_filter(out, lo=55.0, hi=5400.0, order=2)

    if name == "CH01_GlassKnock":
        # Two crisp realistic knuckle knocks on thick framed reception glass partition
        n = int(SR * 0.56)
        out = np.zeros(n, dtype=np.float64)
        pane_ratios = [1.0, 1.62, 2.38, 3.24, 4.32, 5.45]
        for ts, amp in ((0.02, 1.00), (0.20, 0.82)):
            ln = int(0.18 * SR)
            pane = modal_body(ln, 215.0, pane_ratios, 0.026, 1.45, rng, pitch_drop_pct=0.06, bright_tilt=1.22) * 0.82
            knuckle = hertzian_contact(ln, 1.7, rng, hi_hz=2800.0) * 0.58
            add_at(out, pane + knuckle, ts, gain=amp)
        return fft_filter(out, lo=65.0, hi=4600.0, order=2)

    if name == "CH01_FaucetSputter":
        # Exact 2.65s synced to RunFaucetSputterVfx (0.0..0.35 valve turn, 0.24..0.55 pipe shudder, 0.55..2.25 spits)
        n = int(SR * 2.65)
        t = np.arange(n, dtype=np.float64) / SR
        out = np.zeros(n, dtype=np.float64)
        # 1. Corroded brass tap valve turn stick-slip (0.0..0.34s)
        ln_v = int(0.34 * SR)
        v_rate = 58.0 + 18.0 * np.sin(math.pi * np.arange(ln_v) / ln_v)
        valve = stick_slip_creak(ln_v, rng, v_rate, [(620.0, 0.012, 0.6), (1180.0, 0.008, 0.45), (1850.0, 0.005, 0.25)], (480.0, 2600.0))
        valve *= np.sin(math.pi * np.arange(ln_v) / ln_v) ** 1.1 * 0.58
        add_at(out, valve, 0.01)
        # 2. Hollow galvanized wall-pipe water-hammer groan (0.24..1.05s)
        tp = np.maximum(0.0, t - 0.24)
        mp = (t >= 0.24).astype(np.float64)
        p_env = mp * (1.0 - np.exp(-tp / 0.035)) * np.exp(-tp / 0.36)
        pipe = colored_noise(n, rng, beta=1.6, lo=110.0, hi=520.0, order=3) * p_env * (0.68 + 0.32 * np.sin(2.0 * math.pi * 10.5 * tp)) * 0.72
        out += pipe
        # 3. Sputtering rusty water coughs & porcelain sink droplet splashes (0.50..2.25s)
        for k, st in enumerate((0.52, 0.72, 0.86, 1.10, 1.24, 1.48, 1.72, 1.98, 2.24)):
            decay = 0.085 if k < 4 else 0.042
            ln = min(int(decay * 4.5 * SR), n - int(st * SR))
            if ln < 64:
                continue
            lt = np.arange(ln, dtype=np.float64) / SR
            amp = (0.76 if k < 4 else 0.44) * rng.uniform(0.82, 1.14)
            cough = colored_noise(ln, rng, beta=1.35, lo=650.0, hi=4200.0, order=2) * np.exp(-lt / decay) * 0.68
            f0 = rng.uniform(860.0, 1520.0)
            f_r = f0 * (1.0 + 0.52 * (1.0 - np.exp(-lt / 0.014)))
            drop = np.sin(2.0 * math.pi * np.cumsum(f_r) / SR) * np.exp(-lt / 0.016) * 0.45
            add_at(out, cough + drop, st, gain=amp)
        return bell_eq(fft_filter(out, lo=65.0, hi=5200.0, order=2), 3600.0, 1.0, -4.5)

    if name == "CH01_MailboxLatch":
        n = int(SR * 0.48)
        out = np.zeros(n, dtype=np.float64)
        for ts, f0, amp in ((0.025, 540.0, 0.82), (0.115, 390.0, 1.00)):
            ln = int(0.14 * SR)
            c = modal_body(ln, f0, [1.0, 1.48, 2.15, 2.94, 3.88, 5.12], 0.016, 1.45, rng, bright_tilt=1.2) * 0.78
            c += hertzian_contact(ln, 0.9, rng, hi_hz=5200.0) * 0.62
            add_at(out, c, ts, gain=amp)
        return fft_filter(out, lo=75.0, hi=6000.0, order=2)

    if name == "CH01_MailboxLidCreak":
        n = int(SR * 0.72)
        t = np.arange(n, dtype=np.float64) / SR
        env = np.sin(math.pi * np.clip((t - 0.04) / 0.54, 0.0, 1.0)) ** 1.1 * ((t >= 0.04) & (t <= 0.58))
        rate = 54.0 - 16.0 * (t / 0.72) + 9.0 * np.sin(2.0 * math.pi * 6.5 * t)
        modes = [(380.0, 0.020, 0.72), (690.0, 0.014, 0.65), (1180.0, 0.009, 0.42), (1890.0, 0.006, 0.22)]
        creak = stick_slip_creak(n, rng, rate, modes, (380.0, 2800.0)) * env
        stop = modal_body(int(0.11 * SR), 220.0, [1.0, 1.54, 2.31, 3.25], 0.018, 1.45, rng) * 0.58
        add_at(creak, stop, 0.56)
        return fft_filter(creak, lo=80.0, hi=4600.0, order=2)

    if name == "CH01_MailboxPackagePickup":
        # Damp kraft envelope sliding out of iron mailbox + 2 brass keys clinking cleanly
        n = int(SR * 0.88)
        out = np.zeros(n, dtype=np.float64)
        # Kraft envelope rub
        env = np.sin(math.pi * np.clip((np.arange(n) / SR - 0.03) / 0.48, 0.0, 1.0)) * ((np.arange(n) / SR >= 0.03) & (np.arange(n) / SR <= 0.51))
        kraft = colored_noise(n, rng, beta=1.6, lo=190.0, hi=1400.0, order=2) * env * 0.65
        kraft += micro_crackle_stream(n, rng, 175.0, (1.1, 3.4), (580.0, 3200.0), beta=1.3) * env * 0.48
        out += kraft
        # Crisp brass key clinks
        key_r = [1.0, 1.41, 1.92, 2.48, 3.16, 4.02]
        for ts, f0, amp in ((0.14, 1850.0, 0.65), (0.28, 2120.0, 0.90), (0.44, 1740.0, 0.52)):
            ln = int(0.16 * SR)
            k = modal_body(ln, f0, key_r, 0.022, 1.4, rng, bright_tilt=1.25) * 0.68
            k += hertzian_contact(ln, 0.55, rng, hi_hz=6000.0) * 0.40
            add_at(out, k, ts, gain=amp)
        return fft_filter(out, lo=85.0, hi=6200.0, order=2)

    if name == "CH01_PhoneSmsChime":
        n = int(SR * 0.76)
        t = np.arange(n, dtype=np.float64) / SR
        vib = ((t >= 0.02) & (t < 0.24)) * np.sin(math.pi * np.clip((t - 0.02) / 0.22, 0.0, 1.0))
        sig = (0.24 * np.sin(2.0 * math.pi * 138.0 * t) + 0.14 * colored_noise(n, rng, beta=1.5, lo=140.0, hi=680.0, order=2)) * vib
        for ts, freq in ((0.18, 1174.66), (0.34, 1567.98)):
            ln = int(0.32 * SR)
            lt = np.arange(ln, dtype=np.float64) / SR
            tn = (0.65 * np.sin(2.0 * math.pi * freq * lt) + 0.12 * np.sin(4.0 * math.pi * freq * lt)) * np.exp(-lt * 11.5) * (1.0 - np.exp(-lt * 180.0))
            add_at(sig, tn, ts, gain=0.48)
        return fft_filter(sig, lo=75.0, hi=4800.0, order=2)

    if name == "CH01_PhoneRingNoAnswer":
        n = int(SR * 3.15)
        t = np.arange(n, dtype=np.float64) / SR
        sig = colored_noise(n, rng, beta=1.35, lo=340.0, hi=2600.0, order=3) * 0.032
        for start, dur in ((0.12, 0.78), (1.55, 0.78)):
            m = (t >= start) & (t < start + dur)
            dt = t[m] - start
            ramp = np.minimum(1.0, dt / 0.015) * np.minimum(1.0, (dur - dt) / 0.025)
            sig[m] += (0.55 * np.sin(2.0 * math.pi * 425.0 * t[m]) + 0.07 * np.sin(2.0 * math.pi * 850.0 * t[m])) * ramp
        m_e = (t >= 2.68) & (t < 2.86)
        dt_e = t[m_e] - 2.68
        sig[m_e] += 0.28 * np.sin(2.0 * math.pi * 360.0 * t[m_e]) * np.minimum(1.0, dt_e / 0.01) * np.exp(-dt_e * 8.5)
        return fft_filter(sig, lo=160.0, hi=3200.0, order=2)

    if name == "CH01_Clock0317_EEGHum":
        n = int(SR * 2.40)
        t = np.arange(n, dtype=np.float64) / SR
        env = np.minimum(1.0, t / 0.22) * np.minimum(1.0, (2.40 - t) / 0.42)
        air = colored_noise(n, rng, beta=1.6, lo=65.0, hi=680.0, order=2) * env * 0.55
        hum = (0.18 * np.sin(2.0 * math.pi * 68.0 * t) + 0.09 * np.sin(2.0 * math.pi * 136.0 * t)) * env
        blips = np.zeros(n, dtype=np.float64)
        for ts in (0.48, 1.44):
            ln = int(0.18 * SR)
            lt = np.arange(ln, dtype=np.float64) / SR
            b = np.sin(2.0 * math.pi * 780.0 * lt) * (1.0 - np.exp(-lt * 180.0)) * np.exp(-lt * 24.0) * 0.26
            add_at(blips, b, ts)
        return fft_filter(air + hum + blips, lo=40.0, hi=2200.0, order=2)

    if name == "CH01_B08EchoWhisper":
        n = int(SR * 2.65)
        t = np.arange(n, dtype=np.float64) / SR
        p_env = np.sin(math.pi * np.clip((t - 0.08) / 0.68, 0.0, 1.0)) ** 1.4 * ((t >= 0.08) & (t <= 0.76))
        paper = micro_crackle_stream(n, rng, 140.0, (1.2, 3.8), (480.0, 2600.0), beta=1.35) * p_env * 0.42
        r_env = (1.0 - np.exp(-np.maximum(0.0, t - 0.12) * 3.5)) * np.exp(-np.maximum(0.0, t - 0.12) * 1.4) * (t >= 0.12)
        glass = (0.28 * np.sin(2.0 * math.pi * 220.0 * t) + 0.18 * np.sin(2.0 * math.pi * 329.63 * t + 0.5) + 0.09 * np.sin(2.0 * math.pi * 493.88 * t)) * r_env * 0.45
        air = colored_noise(n, rng, beta=1.65, lo=180.0, hi=1200.0, order=2) * np.sin(math.pi * np.clip((t - 0.18) / 1.55, 0.0, 1.0)) ** 1.6 * ((t >= 0.18) & (t <= 1.73)) * 0.34
        return subtle_room_ir(paper + glass + air, 0.85, 2200.0, 0.26, 63400)

    if name == "CH01_ExitBoundaryHum":
        # Seamless 4.0s deep threshold pressure bed (organic brownian air + subtle sub resonance, ZERO harsh sine)
        dur = 4.00
        n = int(SR * dur)
        t = np.arange(n, dtype=np.float64) / SR
        breath = 0.78 + 0.22 * np.sin(2.0 * math.pi * 0.25 * t)
        air = circular_band_noise(n, rng, beta=1.95, lo=42.0, hi=320.0, order=3) * 0.80 * breath
        sub = (0.24 * np.sin(2.0 * math.pi * 55.0 * t) + 0.12 * np.sin(2.0 * math.pi * 82.5 * t + 0.4)) * breath
        return air + sub

    if name == "CH05_FireBell":
        # Seamless 4.0s muffled hospital fire evacuation bell (dense metallic gong harmonics, not harsh!)
        dur = 4.00
        n = int(SR * dur)
        out = np.zeros(n, dtype=np.float64)
        bell_r = [1.0, 1.48, 2.02, 2.68, 3.41, 4.18]
        # 12 strikes/sec across 2.0s ringing burst, 2.0s reverberant decay tail
        for k in range(22):
            ts = 0.06 + k * 0.088
            ln = int(0.45 * SR)
            hit = modal_body(ln, 640.0, bell_r, 0.095, 1.4, rng, bright_tilt=1.3) * 0.55
            add_at(out, hit, ts, gain=rng.uniform(0.85, 1.0), wrap=True)
        out = fft_filter(out, lo=160.0, hi=2600.0, order=2)
        return subtle_room_ir(out, 0.95, 2100.0, 0.40, 63500)

    return np.zeros(int(SR * 0.5))


def synth_building_creak(variant: int) -> np.ndarray:
    """Nocturnal thermal settling groan of old 1987 wooden roof truss & plaster wall (organic stick-slip)."""
    rng = make_rng(64000 + variant * 73)
    dur = (1.85, 1.92, 1.80)[(variant - 1) % 3]
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    env = np.sin(math.pi * t / dur) ** 1.7
    rate = np.linspace(rng.uniform(22.0, 34.0), rng.uniform(14.0, 22.0), n)
    modes = [(rng.uniform(68.0, 92.0), 0.065, 0.85), (rng.uniform(142.0, 185.0), 0.045, 0.65),
             (rng.uniform(285.0, 355.0), 0.028, 0.42), (rng.uniform(540.0, 680.0), 0.016, 0.22)]
    groan = stick_slip_creak(n, rng, rate, modes, (120.0, 920.0)) * env
    # 3 delicate dry timber settle ticks
    for _ in range(3):
        ts = rng.uniform(0.25, dur - 0.35)
        tk = modal_body(int(0.045 * SR), rng.uniform(320.0, 560.0), [1.0, 1.65, 2.52], 0.008, 1.5, rng) * 0.36
        add_at(groan, tk, ts)
    return fft_filter(groan, lo=45.0, hi=1900.0, order=2)


def synth_thunder_roll(variant: int) -> np.ndarray:
    """Deep cinematic tropical monsoon rolling thunder (rich sub-bass + atmospheric canyon reflections)."""
    rng = make_rng(64100 + variant * 89)
    dur = 5.40 if variant == 1 else 6.20
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    env = (
        0.95 * np.exp(-((t - 0.42) / 0.28) ** 2)
        + 0.78 * np.exp(-((t - 1.25) / 0.62) ** 2)
        + 0.62 * np.exp(-((t - 2.48) / 0.96) ** 2)
        + 0.38 * np.exp(-((t - 3.95) / 1.20) ** 2)
    )
    env *= np.clip(t / 0.16, 0.0, 1.0) * np.clip((dur - t) / 0.75, 0.0, 1.0)
    sub = colored_noise(n, rng, beta=2.1, lo=28.0, hi=95.0, order=3) * env * 1.10
    rumble = colored_noise(n, rng, beta=1.8, lo=85.0, hi=310.0, order=2) * env * 0.68
    crack_env = np.exp(-np.maximum(0.0, t - 0.22) / 0.40) * (t >= 0.20)
    crack = colored_noise(n, rng, beta=1.5, lo=240.0, hi=1250.0, order=2) * crack_env * 0.38
    return sub + rumble + crack


# =============================================================================
# 5. PSYCHOLOGICAL HORROR, ADJACENT-ROOM ACOUSTICS & MINIMAL PENTATONIC OST
# =============================================================================
def synth_horror_stem(name: str) -> tuple[np.ndarray, float, float, bool]:
    """Returns (signal, target_lufs, max_tp_db, is_loop). Strictly anti-fatigue, organic & subtle!"""
    rng = make_rng(65000 + abs(hash(name)) % 8000)

    if name == "CTCC_Horror_InfrasoundBed.wav":
        # 24s seamless sub-architectural room pressure (brownian low air, ZERO pure 53 Hz audiometer drone!)
        dur = 24.0
        n = int(SR * dur)
        t = np.arange(n, dtype=np.float64) / SR
        ph = 2.0 * math.pi * t / dur
        swell = 0.68 + 0.22 * np.sin(ph + 0.5) + 0.10 * np.cos(3.0 * ph + 1.2)
        sub_air = circular_band_noise(n, rng, beta=2.2, lo=28.0, hi=78.0, order=3) * 0.88
        corridor_air = circular_band_noise(n, rng, beta=1.8, lo=75.0, hi=260.0, order=3) * 0.34
        return (sub_air + corridor_air) * swell, -36.5, -12.0, True

    if name == "CTCC_Horror_FluorescentStrain.wav":
        # 24s subtle institutional ballast tension (filtered noise bands + restrained harmonics, NOT -15 LUFS sine horn!)
        dur = 24.0
        n = int(SR * dur)
        t = np.arange(n, dtype=np.float64) / SR
        ph = 2.0 * math.pi * t / dur
        wobble = 0.76 + 0.16 * np.sin(3.0 * ph) + 0.08 * np.cos(7.0 * ph)
        b100 = circular_band_noise(n, rng, beta=0.0, lo=96.0, hi=104.5, order=3) * 0.52
        b200 = circular_band_noise(n, rng, beta=0.0, lo=194.0, hi=206.0, order=3) * 0.26
        air = circular_band_noise(n, rng, beta=1.6, lo=110.0, hi=960.0, order=2) * 0.44
        core = (0.10 * np.sin(2.0 * math.pi * 100.0 * t) + 0.05 * np.sin(2.0 * math.pi * 100.25 * t)) * wobble
        return (b100 + b200 + air) * wobble + core, -37.0, -14.0, True

    if name == "CTCC_Horror_EegDecisionHum.wav":
        # 16s AS-05 firewall low hospital monitor ambience (soft organic air + subtle distant pulse, -36 LUFS)
        dur = 16.0
        n = int(SR * dur)
        t = np.arange(n, dtype=np.float64) / SR
        ph = 2.0 * math.pi * t / dur
        air = circular_band_noise(n, rng, beta=1.9, lo=45.0, hi=240.0, order=3) * (0.78 + 0.18 * np.sin(2.0 * ph))
        core = (0.18 * np.sin(2.0 * math.pi * 68.0 * t) + 0.07 * np.sin(2.0 * math.pi * 136.0 * t)) * (0.85 + 0.15 * np.sin(2.0 * ph))
        pulses = np.zeros(n, dtype=np.float64)
        for k in range(8):
            ln = int(0.16 * SR)
            lt = np.arange(ln, dtype=np.float64) / SR
            p = np.sin(2.0 * math.pi * 720.0 * lt) * (1.0 - np.exp(-lt / 0.010)) * np.exp(-lt / 0.030) * 0.12
            add_at(pulses, p, k * 2.0 + 0.35, wrap=True)
        return fft_filter(air + core + pulses, lo=32.0, hi=1400.0, order=2), -36.0, -14.0, True

    if name == "CTCC_Horror_HeartPulse.wav":
        # Exact 4.0s (60 BPM base) deep somatic muffled chest lub-dub
        dur = 4.0
        n = int(SR * dur)
        out = np.zeros(n, dtype=np.float64)
        for beat in range(4):
            t0 = beat * 1.0 + 0.08
            for off, f0, f1, tau, amp in ((0.0, 58.0, 32.0, 0.052, 1.00), (0.24, 72.0, 40.0, 0.040, 0.65)):
                ln = int(0.28 * SR)
                lt = np.arange(ln, dtype=np.float64) / SR
                f_inst = f1 + (f0 - f1) * np.exp(-lt / tau)
                thud = np.sin(2.0 * math.pi * np.cumsum(f_inst) / SR) * np.minimum(1.0, lt / 0.014) * np.exp(-lt / tau)
                tissue = colored_noise(ln, rng, beta=2.0, lo=30.0, hi=110.0, order=2) * np.minimum(1.0, lt / 0.012) * np.exp(-lt / (tau * 1.2)) * 0.45
                add_at(out, (thud * 0.78 + tissue * 0.42), t0 + off, gain=amp, wrap=True)
        return fft_filter(out, lo=26.0, hi=140.0, order=3), -31.0, -9.0, True

    if name in ("CTCC_Horror_BreathSlow.wav", "CTCC_Horror_BreathTense.wav"):
        # Multi-formant natural vocal-tract turbulent air (warm nasal/oral resonance, zero plastic-tube hiss!)
        tense = "Tense" in name
        cycles = ((2.15, 0.68, 0.96, 1.00), (2.05, 0.64, 0.92, 0.94), (2.20, 0.72, 1.00, 1.04)) if tense else ((4.8, 1.55, 2.05, 0.85), (4.8, 1.65, 2.15, 0.92))
        parts = []
        for cyc, inh_s, exh_s, inten in cycles:
            cn = int(cyc * SR)
            ct = np.arange(cn, dtype=np.float64) / SR
            # Inhale: soft nasal cavity formants around 520 Hz & 1350 Hz
            inh_m = (ct >= 0.08) & (ct < 0.08 + inh_s)
            inh_e = np.zeros(cn, dtype=np.float64)
            u_in = (ct[inh_m] - 0.08) / inh_s
            inh_e[inh_m] = np.sin(math.pi * u_in) ** 1.6
            raw_in = colored_noise(cn, rng, beta=1.65, lo=280.0, hi=1800.0, order=2)
            raw_in = bell_eq(bell_eq(raw_in, 540.0, 2.2, 4.0), 1350.0, 2.5, 2.5) * inh_e * (0.58 * inten)
            # Exhale: warmer relaxed chest/mouth airflow around 280 Hz & 780 Hz
            ex0 = 0.08 + inh_s + (cyc - inh_s - exh_s) * 0.25
            ex_m = (ct >= ex0) & (ct < ex0 + exh_s)
            ex_e = np.zeros(cn, dtype=np.float64)
            u_ex = (ct[ex_m] - ex0) / exh_s
            ex_e[ex_m] = (np.sin(math.pi * u_ex) ** 1.25) * np.exp(-0.55 * u_ex)
            raw_ex = colored_noise(cn, rng, beta=1.8, lo=180.0, hi=1250.0, order=2)
            raw_ex = bell_eq(bell_eq(raw_ex, 310.0, 2.0, 4.5), 790.0, 2.4, 2.0) * ex_e * (0.85 * inten)
            parts.append(fft_filter(raw_in + raw_ex, lo=120.0, hi=2100.0, order=2))
        return np.concatenate(parts), (-33.5 if tense else -35.5), -11.0, True

    if name == "CTCC_Horror_DeadAirVacuum.wav":
        n = int(SR * 2.20)
        t = np.arange(n, dtype=np.float64) / SR
        f = 135.0 * np.exp(-t * 1.55) + 38.0
        env = np.minimum(1.0, t / 0.20) * np.exp(-t / 0.82)
        sweep = np.sin(2.0 * math.pi * np.cumsum(f) / SR) * env * 0.65
        air = colored_noise(n, rng, beta=1.9, lo=60.0, hi=480.0, order=2) * (1.0 - np.clip(t / 1.4, 0.0, 1.0)) ** 2.2 * 0.55
        return sweep + air, -26.5, -8.0, False

    if name == "CTCC_Horror_GlassReplyKnock.wav":
        n = int(SR * 1.60)
        ln = int(0.24 * SR)
        knock = modal_body(ln, 235.0, [1.0, 1.64, 2.42, 3.32, 4.45], 0.028, 1.45, rng, bright_tilt=1.25) * 0.85
        knock += hertzian_contact(ln, 1.8, rng, hi_hz=2200.0) * 0.52
        out = np.zeros(n, dtype=np.float64)
        add_at(out, knock, 0.06)
        out = fft_filter(out, lo=65.0, hi=2100.0, order=2)
        return subtle_room_ir(out, 0.65, 1750.0, 0.30, 65101, [(14.0, 0.30), (31.0, 0.20)]), -27.5, -6.5, False

    if name == "CTCC_Horror_DistantDoorLatch.wav":
        n = int(SR * 1.90)
        out = np.zeros(n, dtype=np.float64)
        add_at(out, synth_door_creak(2)[: int(0.26 * SR)] * 0.35, 0.05)
        add_at(out, synth_door_latch(2), 0.32, gain=0.95)
        out = fft_filter(out, lo=55.0, hi=2600.0, order=2)
        return subtle_room_ir(out, 0.95, 2000.0, 0.42, 65102, [(24.0, 0.34), (58.0, 0.24)]), -27.0, -6.0, False

    if name == "CTCC_Horror_CeilingPipeDrop.wav":
        n = int(SR * 2.40)
        out = np.zeros(n, dtype=np.float64)
        # Muffled hollow cast-iron pipe groan (0.05..0.95s)
        ln1 = int(0.90 * SR)
        rate = np.linspace(32.0, 20.0, ln1)
        groan = stick_slip_creak(ln1, rng, rate, [(118.0, 0.055, 0.8), (238.0, 0.036, 0.5), (382.0, 0.022, 0.3)], (95.0, 750.0))
        groan *= np.sin(math.pi * np.arange(ln1) / ln1) ** 1.3 * 0.62
        add_at(out, groan, 0.05)
        for ts, f0, amp in ((1.08, 690.0, 0.80), (1.72, 740.0, 0.54)):
            ln = int(0.16 * SR)
            lt = np.arange(ln, dtype=np.float64) / SR
            f_r = f0 * (1.0 + 0.55 * (1.0 - np.exp(-lt / 0.018)))
            d = np.sin(2.0 * math.pi * np.cumsum(f_r) / SR) * np.exp(-lt / 0.018) * (1.0 - np.exp(-lt / 0.0012))
            add_at(out, d, ts, gain=amp)
        return subtle_room_ir(fft_filter(out, lo=50.0, hi=2800.0, order=2), 1.10, 2100.0, 0.45, 65103), -26.5, -6.5, False

    if name == "CTCC_Horror_ShadowWhisperRoom.wav":
        n = int(SR * 2.00)
        out = np.zeros(n, dtype=np.float64)
        add_at(out, synth_cloth_rustle(2) * 0.65, 0.24)
        add_at(out, fft_filter(synth_footstep("Terrazzo", 2), lo=55.0, hi=1500.0, order=2) * 0.72, 0.52)
        add_at(out, fft_filter(synth_footstep("Terrazzo", 3), lo=55.0, hi=1500.0, order=2) * 0.88, 0.96)
        return subtle_room_ir(out, 0.68, 1750.0, 0.34, 65104), -27.5, -7.0, False

    if name == "CTCC_Horror_SorrowResonance.wav":
        n = int(SR * 5.20)
        out = np.zeros(n, dtype=np.float64)
        for ts, freq, dur_n, vel in ((0.08, 293.66, 3.6, 0.48), (0.58, 440.00, 3.2, 0.36), (1.22, 349.23, 3.2, 0.40), (1.96, 329.63, 3.0, 0.32)):
            add_at(out, _felt_piano_note(freq, dur_n, vel, warm_damp=0.95), ts)
        out = subtle_room_ir(out, 1.95, 1950.0, 0.46, 65105)
        return fft_filter(out, lo=55.0, hi=2400.0, order=2), -28.0, -9.0, False

    if name == "CTCC_Horror_ThresholdCreak.wav":
        n = int(SR * 1.80)
        t = np.arange(n, dtype=np.float64) / SR
        env = np.exp(-((t - 0.62) / 0.28) ** 2)
        rate = 28.0 + 10.0 * np.sin(2.0 * math.pi * 1.4 * t)
        modes = [(168.0, 0.036, 0.82), (312.0, 0.024, 0.62), (540.0, 0.015, 0.36), (920.0, 0.009, 0.18)]
        creak = stick_slip_creak(n, rng, rate, modes, (180.0, 1400.0)) * env
        draft = colored_noise(n, rng, beta=1.75, lo=160.0, hi=720.0, order=2) * np.exp(-((t - 0.78) / 0.42) ** 2) * 0.28
        return subtle_room_ir(creak + draft, 0.72, 1800.0, 0.30, 65106), -27.5, -7.0, False

    if name == "CTCC_Horror_SwitchClickGhost.wav":
        n = int(SR * 1.10)
        out = np.zeros(n, dtype=np.float64)
        add_at(out, synth_bakelite_switch(2, dead_buzz=False), 0.05)
        return subtle_room_ir(out, 0.68, 2400.0, 0.36, 65107, [(21.0, 0.32), (49.0, 0.22)]), -28.5, -7.0, False

    # Off-screen adjacent-room acoustic cues (DEC-V43, strictly >= 2.0s!)
    if name == "CTCC_Acoustic_NextRoomChair.wav":
        n = int(SR * 2.60)
        out = np.zeros(n, dtype=np.float64)
        add_at(out, synth_world_sfx("ChairScrape"), 0.22, gain=0.92)
        add_at(out, synth_world_sfx("ChairScrape")[: int(0.55 * SR)], 1.32, gain=0.58)
        out = fft_filter(out, lo=65.0, hi=860.0, order=3)
        return subtle_room_ir(out, 0.60, 880.0, 0.32, 65201), -28.0, -7.5, False

    if name == "CTCC_Acoustic_NextRoomTap.wav":
        n = int(SR * 2.20)
        out = np.zeros(n, dtype=np.float64)
        for ts, f0, amp in ((0.18, 255.0, 0.74), (0.60, 272.0, 0.90), (1.26, 244.0, 0.64)):
            ln = int(0.16 * SR)
            tap = modal_body(ln, f0, [1.0, 1.62, 2.44, 3.36], 0.022, 1.5, rng, bright_tilt=1.35) * 0.85
            tap += hertzian_contact(ln, 1.9, rng, hi_hz=1400.0) * 0.48
            add_at(out, tap, ts, gain=amp)
        return subtle_room_ir(fft_filter(out, lo=90.0, hi=1450.0, order=2), 0.65, 1300.0, 0.34, 65202), -29.0, -7.5, False

    if name == "CTCC_Acoustic_DistantWheelRoll.wav":
        n = int(SR * 3.20)
        out = np.zeros(n, dtype=np.float64)
        add_at(out, synth_world_sfx("TrolleyRoll"), 0.16, gain=0.90)
        out = fft_filter(out, lo=55.0, hi=1550.0, order=2)
        return subtle_room_ir(out, 0.95, 1500.0, 0.42, 65203), -27.5, -7.5, False

    if name == "CTCC_Acoustic_CeilingFootstep.wav":
        n = int(SR * 3.00)
        out = np.zeros(n, dtype=np.float64)
        for k, (ts, amp) in enumerate(((0.22, 0.86), (1.08, 0.94), (1.96, 0.78))):
            ln = int(0.32 * SR)
            boom = modal_body(ln, rng.uniform(66.0, 78.0), [1.0, 1.56, 2.28], 0.044, 1.5, rng, pitch_drop_pct=0.14, bright_tilt=1.45) * 0.88
            boom += colored_noise(ln, rng, beta=2.0, lo=48.0, hi=260.0, order=2) * np.exp(-np.arange(ln) / (0.045 * SR)) * 0.56
            add_at(out, boom, ts, gain=amp)
        return subtle_room_ir(fft_filter(out, lo=40.0, hi=340.0, order=3), 0.65, 380.0, 0.32, 65204), -27.5, -7.5, False

    if name == "CTCC_Acoustic_PipeResonanceB1.wav":
        n = int(SR * 2.80)
        out = np.zeros(n, dtype=np.float64)
        ln = int(1.90 * SR)
        pipe = modal_body(ln, 114.0, [1.0, 1.98, 3.04, 4.18, 5.42], 0.52, 1.55, rng, bright_tilt=1.35) * 0.76
        knock = hertzian_contact(int(0.14 * SR), 2.4, rng, hi_hz=1100.0) * 0.75
        add_at(out, pipe, 0.16)
        add_at(out, knock, 0.16)
        t = np.arange(n, dtype=np.float64) / SR
        hiss = colored_noise(n, rng, beta=1.7, lo=160.0, hi=680.0, order=2) * np.exp(-((t - 0.92) / 0.38) ** 2) * 0.24
        return subtle_room_ir(fft_filter(out + hiss, lo=50.0, hi=1450.0, order=2), 1.10, 1300.0, 0.44, 65205), -26.5, -7.0, False

    raise ValueError(f"Unknown horror stem: {name}")


def _felt_piano_note(freq: float, dur_s: float, vel: float = 0.65, warm_damp: float = 1.0) -> np.ndarray:
    """Warm felt-damped upright hospital piano note with wooden keybed thump & subtle detuned unison strings."""
    n = int(dur_s * SR)
    t = np.arange(n, dtype=np.float64) / SR
    out = np.zeros(n, dtype=np.float64)
    inharm = 0.00020
    partials = [(1, 1.00, 1.32 * warm_damp), (2, 0.38, 1.88 * warm_damp), (3, 0.14, 2.75 * warm_damp), (4, 0.05, 3.85 * warm_damp)]
    atk = 1.0 - np.exp(-t / 0.018)
    for k, amp, dec in partials:
        fk = freq * k * math.sqrt(1.0 + inharm * k * k)
        if fk > SR * 0.40:
            continue
        det = 1.0 + 0.00052 * (k % 2 * 2 - 1)
        env = atk * np.exp(-t * dec / max(0.85, 3.2 - math.log2(max(freq, 80.0) / 110.0) * 0.35))
        out += amp * env * (0.60 * np.sin(2.0 * math.pi * fk * t) + 0.40 * np.sin(2.0 * math.pi * fk * det * t + 0.3 * k))
    # Soft felt hammer & wooden action thump
    tn = min(n, int(0.065 * SR))
    rng = make_rng(int(freq * 100) + 17)
    thump = colored_noise(tn, rng, beta=1.7, lo=85.0, hi=380.0, order=2) * np.exp(-np.arange(tn) / (0.013 * SR)) * 0.08
    out[:tn] += thump
    return out * vel


def synth_ost_and_motif(name: str) -> tuple[np.ndarray, float, float, bool]:
    """Minimal Vietnamese pentatonic felt-piano OST & Lan 5-note motif (warm, spacious, balanced -29 LUFS)."""
    rng = make_rng(66000 + abs(hash(name)) % 5000)

    if name == "MUS_LanMotif.wav":
        dur = 10.5
        buf = np.zeros(int(SR * dur), dtype=np.float64)
        # Canonical 5-note Lan motif: D4 - F4 - A4 - G4 - E4
        for ts, freq, w in ((0.25, 293.66, 0.88), (1.45, 349.23, 0.78), (2.65, 440.00, 0.91), (4.05, 392.00, 0.72), (5.20, 329.63, 0.84)):
            add_at(buf, _felt_piano_note(freq, 4.4, w, warm_damp=0.86), ts)
        buf = subtle_room_ir(buf, 2.2, 2200.0, 0.46, 66101)
        return fft_filter(buf, lo=55.0, hi=3200.0, order=2), -27.5, -8.5, False

    if name == "CTCC_OST_AnSinhSolitude.wav":
        loop_s, fade_s = 24.0, 2.5
        tot = int((loop_s + fade_s) * SR)
        t = np.arange(tot, dtype=np.float64) / SR
        buf = np.zeros(tot, dtype=np.float64)
        lfo = 0.55 + 0.45 * np.sin(2.0 * math.pi * t / 12.0)
        buf += (0.042 * lfo * np.sin(2.0 * math.pi * 73.42 * t) + 0.026 * lfo * np.sin(2.0 * math.pi * 110.0 * t + 0.4))
        buf += colored_noise(tot, rng, beta=1.9, lo=65.0, hi=280.0, order=2) * 0.025
        for ts, f, d, v in ((1.2, 293.66, 4.6, 0.44), (3.8, 349.23, 4.4, 0.36), (6.4, 220.00, 5.2, 0.40),
                            (11.6, 261.63, 4.2, 0.34), (13.9, 196.00, 4.8, 0.38), (17.8, 146.83, 5.6, 0.42), (19.6, 293.66, 4.8, 0.28)):
            add_at(buf, _felt_piano_note(f, d, v, warm_damp=0.92), ts)
        buf = subtle_room_ir(buf, 2.3, 2000.0, 0.48, 66102)
        return seamless_wrap(fft_filter(buf, lo=50.0, hi=2500.0, order=2), int(loop_s * SR), fade_s), -29.5, -10.0, True

    if name == "CTCC_OST_FirewallDissonance.wav":
        loop_s, fade_s = 20.0, 2.4
        tot = int((loop_s + fade_s) * SR)
        t = np.arange(tot, dtype=np.float64) / SR
        sa = 0.54 + 0.46 * np.sin(2.0 * math.pi * t / 10.0)
        sb = 0.48 + 0.52 * np.sin(2.0 * math.pi * t / 6.6667 + 1.4)
        # Warm muted bowed cello overtones + airy texture (softened so zero glass whine)
        cello = (0.14 * sa * np.sin(2.0 * math.pi * 73.42 * t) + 0.06 * sb * np.sin(2.0 * math.pi * 77.78 * t + 0.5)
                 + 0.05 * sa * np.sin(2.0 * math.pi * 146.83 * t))
        pad = colored_noise(tot, rng, beta=1.7, lo=110.0, hi=680.0, order=2) * 0.055 * (0.6 + 0.4 * sb)
        glass = (0.022 * sb * np.sin(2.0 * math.pi * 369.99 * t) + 0.018 * sa * np.sin(2.0 * math.pi * 392.00 * t + 0.9))
        buf = subtle_room_ir(cello + pad + glass, 2.4, 1750.0, 0.46, 66103)
        return seamless_wrap(fft_filter(buf, lo=45.0, hi=1900.0, order=2), int(loop_s * SR), fade_s), -31.0, -11.0, True

    if name == "CTCC_OST_MemoryReprise.wav":
        loop_s, fade_s = 20.0, 2.4
        tot = int((loop_s + fade_s) * SR)
        t = np.arange(tot, dtype=np.float64) / SR
        buf = np.zeros(tot, dtype=np.float64)
        fl = 1.0 + 0.0012 * np.sin(2.0 * math.pi * 1.1 * t)
        we = 0.62 + 0.38 * np.sin(2.0 * math.pi * t / 10.0 - 0.5)
        buf += (0.052 * we * np.sin(2.0 * math.pi * 146.83 * fl * t) + 0.036 * we * np.sin(2.0 * math.pi * 220.0 * fl * t + 0.3))
        for ts, f, d, v in ((0.9, 293.66, 3.8, 0.46), (2.5, 349.23, 3.6, 0.42), (4.2, 392.00, 3.8, 0.44),
                            (6.0, 440.00, 4.6, 0.48), (8.6, 349.23, 4.2, 0.38), (10.8, 293.66, 5.2, 0.42),
                            (14.8, 220.00, 4.4, 0.32), (16.6, 261.63, 4.0, 0.28)):
            add_at(buf, _felt_piano_note(f, d, v, warm_damp=0.84), ts)
        buf = subtle_room_ir(buf, 2.6, 2200.0, 0.50, 66104)
        return seamless_wrap(fft_filter(buf, lo=55.0, hi=2700.0, order=2), int(loop_s * SR), fade_s), -28.5, -9.5, True

    raise ValueError(name)


# =============================================================================
# 6. RE-MASTERING AN01 & B02 CUTSCENE STEMS (EXACT TIMING PRESERVED, BALANCED LUFS)
# =============================================================================
def remaster_cutscene_cues(report: list[dict]) -> None:
    """Upgrades AN01 & B02 cutscene WAVs with physical contact/wood/metal bodies & cinema LUFS balance."""
    import bake_an01_anchor_audio as an01_anchor
    import bake_an01_horror_audio as an01_horror
    import bake_b02_silhouette_audio as b02_sil

    # Preserve exact cutscene beat timestamps while upgrading harsh spectral peaks & balancing LUFS (-20..-25 LUFS)
    cutscene_specs = [
        ("AN01_AirVacuumR2B.wav", an01_anchor.make_air_vacuum_r2b, -23.5, -5.5),
        ("AN01_TubeIgnitionB.wav", an01_anchor.make_tube_ignition_b, -22.5, -5.5),
        ("AN01_BreakerCascadeB2R.wav", an01_anchor.make_breaker_cascade_b2r, -21.0, -4.0),
        ("AN01_EchoDissolveT10.wav", an01_anchor.make_echo_dissolve_t10, -24.0, -6.0),
        ("AN01_HorrorDreadRiser.wav", an01_horror.synth_dread_riser, -22.5, -5.5),
        ("AN01_ImpossiblePhoneRing.wav", an01_horror.synth_impossible_phone_ring, -21.5, -4.5),
        ("AN01_ClockReverseSnap.wav", an01_horror.synth_clock_reverse_snap, -22.0, -4.0),
        ("AN01_GlassFrostHandprint.wav", an01_horror.synth_glass_frost_handprint, -22.5, -4.5),
        ("AN01_CorridorSurgeReveal.wav", an01_horror.synth_corridor_surge_reveal, -21.5, -4.5),
        ("AN01_BreakerBlackoutHorror.wav", an01_horror.synth_breaker_blackout_horror, -19.5, -3.5),
        ("AN01_Ch02OvertureResonance.wav", an01_horror.synth_ch02_overture_resonance, -23.5, -5.5),
        ("AN01_PenDropDesk.wav", an01_horror.synth_pen_drop_desk, -26.5, -5.5),
        ("AN01_OuterGateSlamLock.wav", an01_horror.synth_outer_gate_slam_lock, -19.5, -3.5),
        ("AN01_PhantomNibScratch.wav", an01_horror.synth_phantom_nib_scratch, -24.0, -5.5),
        ("CH01_B02_SilhouetteNotice.wav", b02_sil.synth_silhouette_notice, -26.5, -8.0),
        ("CH01_B02_SilhouetteVanish.wav", b02_sil.synth_silhouette_vanish, -26.0, -7.0),
    ]
    for fname, fn, target_lufs, tp in cutscene_specs:
        raw = fn()
        # Smooth out harsh 2.8-5.5 kHz digital glare on cutscene stems while keeping cinematic punch
        polished = bell_eq(raw, 3600.0, 1.0, -4.5)
        polished = fft_filter(polished, lo=30.0, hi=9500.0, order=2)
        report.append(master_write_wav(RES_DIR / fname, polished, target_lufs, max_tp_db=tp, hp_hz=28.0, is_loop=False))


# =============================================================================
# 7. MAIN MASTERING RUNNER
# =============================================================================
def main() -> None:
    t0 = time.perf_counter()
    report: list[dict] = []
    print("=== CTCC DEC-AUDIO-AAA-02 · Studio Physical-Modeling & ITU-R BS.1770-4 Mastering ===")

    # A. Seamless Environmental & Hospital Room Tone Loops (Art/Audio/ + RainOnWindow copy in Resources)
    env_loops = [
        ("Rain.wav", synth_rain_loop(30.0), -33.5, -12.0),
        ("RainOnWindow.wav", synth_rain_on_window_loop(30.0), -34.5, -12.0),
        ("Roof.wav", synth_roof_loop(30.0), -34.0, -12.0),
        ("Rumble.wav", synth_rumble_loop(30.0), -36.5, -13.0),
        ("Drips.wav", synth_drips_loop(30.0, basement=False), -35.5, -9.0),
        ("Fan.wav", synth_fan_loop(30.0), -36.5, -14.0),
        ("Tube.wav", synth_tube_loop(30.0), -38.0, -15.0),
        ("EmergencyHum.wav", synth_mech_room_loop(50201, "EmergencyHum", 30.0), -38.0, -15.0),
        ("B1_MechHum.wav", synth_mech_room_loop(50202, "B1_MechHum", 24.0), -36.5, -14.0),
        ("B1_MorgueCompressor.wav", synth_mech_room_loop(50203, "B1_MorgueCompressor", 24.0), -37.0, -14.0),
        ("B1_PipeDrip.wav", synth_drips_loop(24.0, basement=True), -35.0, -9.0),
        ("S1_BreezeWind.wav", synth_mech_room_loop(50204, "S1_BreezeWind", 24.0), -35.5, -13.0),
        ("Archive_RoomTone.wav", synth_mech_room_loop(50205, "Archive_RoomTone", 24.0), -38.5, -15.0),
        ("Campus_WindTrees.wav", synth_mech_room_loop(50206, "Campus_WindTrees", 24.0), -35.0, -13.0),
        ("Campus_DistantTraffic.wav", synth_mech_room_loop(50207, "Campus_DistantTraffic", 24.0), -37.5, -14.0),
        ("KF_BoilerHum_B.wav", synth_mech_room_loop(50208, "KF_BoilerHum_B", 24.0), -36.5, -14.0),
        ("Urban_DistantTownNight_R.wav", synth_mech_room_loop(50209, "Urban_DistantTownNight_R", 24.0), -36.0, -13.0),
        ("Urban_HospitalStreetNight_B.wav", synth_mech_room_loop(50210, "Urban_HospitalStreetNight_B", 24.0), -35.5, -13.0),
    ]
    for fname, sig, lufs, tp in env_loops:
        report.append(master_write_wav(AUDIO_DIR / fname, sig, lufs, max_tp_db=tp, hp_hz=24.0, is_loop=True))
    # Mirror seamless 30s RainOnWindow loop into Resources/CTCC/CH01_RainOnWindowLoop.wav
    report.append(master_write_wav(RES_DIR / "CH01_RainOnWindowLoop.wav", synth_rain_on_window_loop(30.0), -34.5, max_tp_db=-12.0, hp_hz=24.0, is_loop=True))

    # B. Multi-Material 8x Round-Robin Viscoelastic Footsteps (DEC-AUDIO-AAA-03) + Water Steps + Cloth Rustles
    surfaces = ["AsphaltWet", "ConcreteDry", "Terrazzo", "CorridorTile", "MetalGrate", "LeavesWet"]
    for surf in surfaces:
        for v in range(1, 9):
            report.append(master_write_wav(RES_DIR / f"CH01_Step_{surf}_{v}.wav", synth_footstep(surf, v), -34.0, max_tp_db=-10.5, hp_hz=75.0))
    # Core fallback steps in Art/Audio
    report.append(master_write_wav(AUDIO_DIR / "Step.wav", synth_footstep("Terrazzo", 0), -34.0, max_tp_db=-10.5, hp_hz=75.0))
    report.append(master_write_wav(AUDIO_DIR / "StepWet.wav", synth_footstep("AsphaltWet", 0), -34.0, max_tp_db=-10.5, hp_hz=75.0))
    report.append(master_write_wav(AUDIO_DIR / "StepCorridor.wav", synth_footstep("CorridorTile", 0), -34.0, max_tp_db=-10.5, hp_hz=75.0))
    for v in range(1, 4):
        report.append(master_write_wav(RES_DIR / f"CH01_SoleWater_{v}.wav", synth_sole_water(v), -33.0, max_tp_db=-10.0, hp_hz=72.0))
        report.append(master_write_wav(RES_DIR / f"CH01_ClothRustle_{v}.wav", synth_cloth_rustle(v), -34.5, max_tp_db=-14.0, hp_hz=120.0))

    # C. Core World & Tactile Prop Foley (Art/Audio/ & Resources/CTCC/)
    audio_dir_sfx = [
        ("Paper.wav", synth_paper_handle(0, flip=False), -31.5, -10.5),
        ("PaperFlip.wav", synth_paper_handle(0, flip=True), -31.0, -10.0),
        ("Stamp.wav", synth_stamp(), -25.0, -5.5),
        ("Slipper.wav", synth_world_sfx("Slipper"), -28.5, -8.5),
        ("Switch.wav", synth_world_sfx("Switch"), -25.0, -7.0),
        ("SwitchToB.wav", synth_world_sfx("SwitchToB"), -24.0, -6.5),
        ("SwitchToR.wav", synth_world_sfx("SwitchToR"), -24.0, -6.5),
        ("DoorCreak.wav", synth_door_creak(0, is_loop=False), -26.5, -7.0),
        ("DoorLatch.wav", synth_door_latch(0), -27.5, -6.5),
        ("CurtainSlide.wav", synth_curtain_slide(0), -29.5, -9.5),
        ("CabinetRoll.wav", synth_world_sfx("CabinetRoll"), -24.5, -6.0),
        ("KeyJingle.wav", synth_world_sfx("KeyJingle"), -25.5, -6.0),
        ("TrolleyRoll.wav", synth_world_sfx("TrolleyRoll"), -26.5, -7.5),
        ("PhoneBuzz.wav", synth_world_sfx("PhoneBuzz"), -25.0, -7.5),
        ("PAStatic.wav", synth_world_sfx("PAStatic"), -26.0, -6.5),
        ("BreakerCut.wav", synth_world_sfx("BreakerCut"), -21.5, -4.5),
        ("DistantThunder.wav", synth_thunder_roll(1), -21.0, -4.0),
        ("DrawerSlide.wav", synth_drawer_slide(0, is_loop=False), -27.5, -7.5),
        ("ClockTick.wav", synth_world_sfx("ClockTick"), -28.5, -7.0),
        ("DistantSteps.wav", synth_world_sfx("DistantSteps"), -29.5, -8.5),
        ("ChairScrape.wav", synth_world_sfx("ChairScrape"), -27.0, -7.5),
        ("PartitionKnock.wav", synth_world_sfx("PartitionKnock"), -25.5, -5.5),
    ]
    for fname, sig, lufs, tp in audio_dir_sfx:
        report.append(master_write_wav(AUDIO_DIR / fname, sig, lufs, max_tp_db=tp, hp_hz=30.0))

    res_sfx = [
        ("F101Pen.wav", synth_f101_pen(0), -32.0, -11.0, False),
        ("CH01_PenWrite.wav", synth_pen_write_loop(), -35.0, -13.0, True),
        ("CH01_FlashlightClick.wav", synth_flashlight_click(0), -29.5, -8.0, False),
        ("CH01_BakeliteSwitch.wav", synth_bakelite_switch(0, dead_buzz=False), -28.5, -7.0, False),
        ("CH01_SwitchDeadBuzz.wav", synth_bakelite_switch(0, dead_buzz=True), -27.5, -7.0, False),
        ("CH01_MotorbikeSwitch.wav", synth_motorbike_switch(), -28.5, -7.5, False),
        ("CH01_FanPullChain.wav", synth_fan_pull_chain(), -28.0, -7.5, False),
        ("CH01_FaucetSputter.wav", synth_world_sfx("CH01_FaucetSputter"), -26.5, -6.5, False),
        ("CH01_LockedRattle.wav", synth_world_sfx("CH01_LockedRattle"), -25.0, -5.5, False),
        ("CH01_GlassKnock.wav", synth_world_sfx("CH01_GlassKnock"), -26.5, -6.5, False),
        ("CH01_DoorCreakLoop.wav", synth_door_creak(0, is_loop=True), -29.5, -9.5, True),
        ("CH01_DrawerSlideLoop.wav", synth_drawer_slide(0, is_loop=True), -30.5, -10.5, True),
        ("CH01_DrawerStop.wav", synth_drawer_stop(0), -27.5, -7.0, False),
        ("CH01_Plastic_Cradle.wav", synth_contact_prop("CH01_Plastic_Cradle", 0), -28.5, -7.5, False),
        ("CH01_Enamel_Pedal.wav", synth_contact_prop("CH01_Enamel_Pedal", 0), -26.5, -6.5, False),
        ("CH01_Ceramic_Contact.wav", synth_contact_prop("CH01_Ceramic_Contact", 0), -29.0, -8.0, False),
        ("CH01_PencilTap.wav", synth_contact_prop("CH01_PencilTap", 0), -31.5, -10.0, False),
        ("CH01_ClipTouch.wav", synth_contact_prop("CH01_ClipTouch", 0), -32.0, -10.5, False),
        ("CH01_GauzeFold.wav", synth_contact_prop("CH01_GauzeFold", 0), -33.5, -12.5, False),
        ("CH01_Handset_Line.wav", synth_contact_prop("CH01_Handset_Line", 0), -30.5, -11.5, False),
        ("CH01_SignKnock.wav", synth_world_sfx("CH01_SignKnock"), -25.5, -6.0, False),
        ("CH01_KeyTurn.wav", synth_world_sfx("CH01_KeyTurn"), -27.0, -6.5, False),
        ("CH01_LatchClick.wav", synth_world_sfx("CH01_LatchClick"), -29.0, -8.0, False),
        ("CH01_GateSlam.wav", synth_world_sfx("CH01_GateSlam"), -19.5, -3.5, False),
        ("CH01_BagZip.wav", synth_world_sfx("CH01_BagZip"), -29.5, -9.0, False),
        ("CH01_ClipSnap.wav", synth_world_sfx("CH01_ClipSnap"), -28.0, -7.0, False),
        ("CH01_MailboxLatch.wav", synth_world_sfx("CH01_MailboxLatch"), -27.5, -7.0, False),
        ("CH01_MailboxLidCreak.wav", synth_world_sfx("CH01_MailboxLidCreak"), -27.5, -7.5, False),
        ("CH01_MailboxPackagePickup.wav", synth_world_sfx("CH01_MailboxPackagePickup"), -27.5, -7.5, False),
        ("CH01_PhoneSmsChime.wav", synth_world_sfx("CH01_PhoneSmsChime"), -26.0, -8.0, False),
        ("CH01_PhoneRingNoAnswer.wav", synth_world_sfx("CH01_PhoneRingNoAnswer"), -26.5, -9.0, False),
        ("CH01_Clock0317_EEGHum.wav", synth_world_sfx("CH01_Clock0317_EEGHum"), -31.5, -11.0, False),
        ("CH01_ExitBoundaryHum.wav", synth_world_sfx("CH01_ExitBoundaryHum"), -34.0, -12.0, True),
        ("CH01_B08EchoWhisper.wav", synth_world_sfx("CH01_B08EchoWhisper"), -29.5, -9.5, False),
        ("CH05_FireBell.wav", synth_world_sfx("CH05_FireBell"), -28.5, -9.5, True),
        ("CH01_BuildingCreak_1.wav", synth_building_creak(1), -27.5, -7.5, False),
        ("CH01_BuildingCreak_2.wav", synth_building_creak(2), -27.5, -7.5, False),
        ("CH01_BuildingCreak_3.wav", synth_building_creak(3), -27.5, -7.5, False),
        ("CH01_ThunderRoll_1.wav", synth_thunder_roll(1), -21.0, -4.0, False),
        ("CH01_ThunderRoll_2.wav", synth_thunder_roll(2), -21.5, -4.0, False),
    ]
    for fname, sig, lufs, tp, is_loop in res_sfx:
        report.append(master_write_wav(RES_DIR / fname, sig, lufs, max_tp_db=tp, hp_hz=28.0, is_loop=is_loop))

    # D. NEW 27 3x Round-Robin Tactile Interaction Variants (Eliminates single-clip machine-gun effect!)
    for v in range(1, 4):
        report.append(master_write_wav(RES_DIR / f"CTCC_Foley_Paper_{v}.wav", synth_paper_handle(v, flip=False), -31.5, max_tp_db=-10.5))
        report.append(master_write_wav(RES_DIR / f"CTCC_Foley_PaperFlip_{v}.wav", synth_paper_handle(v, flip=True), -31.0, max_tp_db=-10.0))
        report.append(master_write_wav(RES_DIR / f"CTCC_Foley_DoorCreak_{v}.wav", synth_door_creak(v, is_loop=False), -26.5, max_tp_db=-7.0))
        report.append(master_write_wav(RES_DIR / f"CTCC_Foley_DoorLatch_{v}.wav", synth_door_latch(v), -27.5, max_tp_db=-6.5))
        report.append(master_write_wav(RES_DIR / f"CTCC_Foley_DrawerSlide_{v}.wav", synth_drawer_slide(v, is_loop=False), -27.5, max_tp_db=-7.5))
        report.append(master_write_wav(RES_DIR / f"CTCC_Foley_DrawerStop_{v}.wav", synth_drawer_stop(v), -27.5, max_tp_db=-7.0))
        report.append(master_write_wav(RES_DIR / f"CTCC_Foley_Switch_{v}.wav", synth_bakelite_switch(v, dead_buzz=False), -28.5, max_tp_db=-7.0))
        report.append(master_write_wav(RES_DIR / f"CTCC_Foley_Curtain_{v}.wav", synth_curtain_slide(v), -29.5, max_tp_db=-9.5))
        report.append(master_write_wav(RES_DIR / f"CTCC_Foley_UiTap_{v}.wav", synth_contact_prop("CH01_UiTap", v), -33.5, max_tp_db=-12.0))

    # E. Psychological Horror & Off-Screen Adjacent-Room Acoustics (19 Stems)
    horror_names = [
        "CTCC_Horror_InfrasoundBed.wav", "CTCC_Horror_FluorescentStrain.wav", "CTCC_Horror_HeartPulse.wav",
        "CTCC_Horror_BreathSlow.wav", "CTCC_Horror_BreathTense.wav", "CTCC_Horror_EegDecisionHum.wav",
        "CTCC_Horror_DeadAirVacuum.wav", "CTCC_Horror_GlassReplyKnock.wav", "CTCC_Horror_DistantDoorLatch.wav",
        "CTCC_Horror_CeilingPipeDrop.wav", "CTCC_Horror_ShadowWhisperRoom.wav", "CTCC_Horror_SorrowResonance.wav",
        "CTCC_Horror_ThresholdCreak.wav", "CTCC_Horror_SwitchClickGhost.wav",
        "CTCC_Acoustic_NextRoomChair.wav", "CTCC_Acoustic_NextRoomTap.wav",
        "CTCC_Acoustic_DistantWheelRoll.wav", "CTCC_Acoustic_CeilingFootstep.wav", "CTCC_Acoustic_PipeResonanceB1.wav",
    ]
    for fname in horror_names:
        sig, lufs, tp, is_loop = synth_horror_stem(fname)
        report.append(master_write_wav(RES_DIR / fname, sig, lufs, max_tp_db=tp, hp_hz=24.0, is_loop=is_loop))

    # F. Minimal Vietnamese Pentatonic OST & Lan 5-Note Motif
    sig_m, lufs_m, tp_m, lp_m = synth_ost_and_motif("MUS_LanMotif.wav")
    report.append(master_write_wav(AUDIO_DIR / "MUS_LanMotif.wav", sig_m, lufs_m, max_tp_db=tp_m, hp_hz=35.0, is_loop=lp_m))
    for ost_name in ("CTCC_OST_AnSinhSolitude.wav", "CTCC_OST_FirewallDissonance.wav", "CTCC_OST_MemoryReprise.wav"):
        sig_o, lufs_o, tp_o, lp_o = synth_ost_and_motif(ost_name)
        report.append(master_write_wav(RES_DIR / ost_name, sig_o, lufs_o, max_tp_db=tp_o, hp_hz=35.0, is_loop=lp_o))

    # G. AN01 & B02 Cutscene Stems (Exact Beat Timing Preserved, Cinema Balanced LUFS)
    remaster_cutscene_cues(report)

    elapsed = time.perf_counter() - t0
    manifest_out = ROOT / "output" / "audio-aaa-overhaul" / "master-report.json"
    manifest_out.parent.mkdir(parents=True, exist_ok=True)
    manifest_out.write_text(json.dumps({"count": len(report), "elapsed_sec": round(elapsed, 2), "assets": report}, indent=2), encoding="utf-8")
    print(f"[DEC-AUDIO-AAA-02 COMPLETE] Mastered {len(report)} studio 48 kHz WAVs in {elapsed:.1f}s -> {manifest_out}")


if __name__ == "__main__":
    main()
