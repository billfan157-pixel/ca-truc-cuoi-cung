"""Synthesize 10 original 48 kHz cinema horror audio stems for AN01 Director's Cut v3.0 (DEC-V37-AN01-03).

100% original procedural DSP via NumPy (BSD-3-Clause), zero external samples, AR03 clean,
zero Minh VO lines (DEC-VO-01 compliant). Mastered cleanly to true peak <= -3.2 dBTP.

Upgrades in v3.0:
  - AN01_BreakerBlackoutHorror.wav : 4 escalating electrical arc 'BỤP — XÈO' explosions (far reverb -> close dry) + 45 Hz sub-bass drop
  - AN01_GlassFrostHandprint.wav   : Freezing breath + damp palm press + eerie fingernail-on-wet-glass drag screech + heartbeat
  - AN01_Ch02OvertureResonance.wav : Distant weak Emergency buzzer flicker + hollow metallic corridor knocks + CH02 sub-bed
  - AN01_PenDropDesk.wav      [NEW]: Crisp ballpoint pen drop clack-clack-roll onto wooden desk after 2s dead silence
  - AN01_OuterGateSlamLock.wav[NEW]: Heavy rusted iron outer gate slamming shut in monsoon rain + resonant iron latch lock
  - AN01_PhantomNibScratch.wav[NEW]: Unseen steel pen nib scratching & tearing paper as crimson ink bleeds across '0'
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


def hospital_reverb(x: np.ndarray, rt60: float = 1.15, wet: float = 0.36, seed: int = 101) -> np.ndarray:
    rng = np.random.default_rng(seed)
    ir_len = int(SR * min(rt60 * 1.4, 2.2))
    t = np.arange(ir_len, dtype=np.float64) / SR
    ir = rng.standard_normal(ir_len) * np.exp(-6.91 * t / max(rt60, 0.15))
    ir = fft_bandpass(ir, 110.0, 5200.0, order=2)
    for ms, g in ((14, 0.42), (29, -0.34), (47, 0.28), (73, -0.22), (108, 0.17), (156, -0.12)):
        idx = int(ms * SR / 1000)
        if idx < ir_len:
            ir[idx] += g
    ir[0] = 1.0
    ir /= np.sqrt(np.sum(ir * ir) + 1e-12)
    n_fft = 1 << int(math.ceil(math.log2(len(x) + ir_len)))
    conv = np.fft.irfft(np.fft.rfft(x, n_fft) * np.fft.rfft(ir, n_fft), n=n_fft)[: len(x)]
    return (1.0 - wet) * x + wet * conv


def soft_limit(x: np.ndarray, peak_db: float = -3.6) -> np.ndarray:
    x = x - np.mean(x)
    peak = np.max(np.abs(x)) + 1e-12
    target = 10.0 ** (peak_db / 20.0)
    y = np.tanh((x / peak) * 1.18) / math.tanh(1.18)
    y = y * (target / (np.max(np.abs(y)) + 1e-12))
    fade = min(int(0.008 * SR), len(y) // 10)
    if fade > 1:
        ramp = np.linspace(0.0, 1.0, fade)
        y[:fade] *= ramp
        y[-fade:] *= ramp[::-1]
    return y


def write_wav(name: str, samples: np.ndarray, peak_db: float = -3.8) -> None:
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
    print(f"  {name:34s} {len(y)/SR:4.2f}s | RMS {rms:6.2f} dBFS | Peak {tp:5.2f} dBTP")


def synth_dread_riser() -> np.ndarray:
    dur = 5.20
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(11)
    env = np.clip(t / 4.4, 0.0, 1.0) ** 1.45 * np.clip((dur - t) / 0.35, 0.0, 1.0)
    f_sub = 34.0 + 18.0 * (t / dur) ** 1.6
    ph1 = 2.0 * np.pi * np.cumsum(f_sub) / SR
    ph2 = 2.0 * np.pi * np.cumsum(f_sub * 1.018 + 0.6) / SR
    sub = (0.62 * np.sin(ph1) + 0.38 * np.sin(ph2)) * env
    bow_env = np.clip((t - 1.1) / 3.4, 0.0, 1.0) ** 1.8 * np.clip((dur - t) / 0.28, 0.0, 1.0)
    bow = np.zeros(n)
    for base_f, drift, amp in ((311.0, 14.0, 0.14), (329.5, -11.0, 0.11), (628.0, 29.0, 0.08), (947.0, -24.0, 0.05)):
        f_inst = base_f + drift * np.sin(2.0 * np.pi * 0.27 * t + base_f * 0.01) + 9.0 * (t / dur)
        bow += amp * np.sin(2.0 * np.pi * np.cumsum(f_inst) / SR)
    bow = fft_bandpass(bow * bow_env, 240.0, 2400.0, order=2)
    air = fft_bandpass(rng.standard_normal(n), 180.0, 950.0, order=2) * (0.14 * env)
    return sub * 0.72 + hospital_reverb(bow + air, rt60=1.35, wet=0.45, seed=12) * 0.68


def synth_impossible_phone_ring() -> np.ndarray:
    dur = 2.60
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(22)

    def bell_burst(start_s: float, end_s: float) -> np.ndarray:
        out = np.zeros(n)
        strike_dt = 1.0 / 19.5
        s_t = start_s
        idx_k = 0
        while s_t < end_s:
            i0 = int(s_t * SR)
            blen = min(int(0.11 * SR), n - i0)
            if blen <= 0:
                break
            lt = np.arange(blen, dtype=np.float64) / SR
            f_shift = 1.0 if (idx_k % 2 == 0) else 1.045
            ring = (
                0.55 * np.sin(2 * np.pi * 1165 * f_shift * lt) * np.exp(-lt * 26.0)
                + 0.45 * np.sin(2 * np.pi * 1510 * f_shift * lt) * np.exp(-lt * 30.0)
                + 0.34 * np.sin(2 * np.pi * 2690 * f_shift * lt) * np.exp(-lt * 42.0)
                + 0.22 * np.sin(2 * np.pi * 3940 * f_shift * lt) * np.exp(-lt * 55.0)
                + 0.26 * np.sin(2 * np.pi * 540 * lt) * np.exp(-lt * 65.0)
            )
            ring += fft_bandpass(rng.standard_normal(blen), 1400.0, 6200.0, order=2) * np.exp(-lt * 150.0) * 0.22
            out[i0 : i0 + blen] += ring
            s_t += strike_dt
            idx_k += 1
        return out

    raw = bell_burst(0.06, 1.12) + bell_burst(1.66, 1.97)
    rev = hospital_reverb(raw, rt60=1.25, wet=0.44, seed=23)
    cut_i = int(1.985 * SR)
    choke = np.ones(n)
    choke_len = int(0.012 * SR)
    choke[cut_i : cut_i + choke_len] = np.linspace(1.0, 0.06, choke_len)
    choke[cut_i + choke_len :] = 0.06
    rev *= choke

    clack_len = min(int(0.09 * SR), n - cut_i)
    lt = np.arange(clack_len, dtype=np.float64) / SR
    clack = (
        fft_bandpass(rng.standard_normal(clack_len), 600.0, 4800.0, order=2) * np.exp(-lt * 88.0) * 0.72
        + np.sin(2 * np.pi * 240.0 * lt) * np.exp(-lt * 55.0) * 0.44
    )
    rev[cut_i : cut_i + clack_len] += clack
    tail_i = int(2.02 * SR)
    if tail_i < n:
        tt = np.arange(n - tail_i, dtype=np.float64) / SR
        dead_line = (
            fft_bandpass(rng.standard_normal(n - tail_i), 900.0, 3200.0, order=2) * 0.032
            + 0.018 * np.sin(2 * np.pi * 50.0 * tt)
        ) * np.clip(tt / 0.04, 0.0, 1.0) * np.clip((dur - 2.02 - tt) / 0.14, 0.0, 1.0)
        rev[tail_i:] += dead_line
    return rev


def synth_clock_reverse_snap() -> np.ndarray:
    dur = 2.70
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(33)
    y = np.zeros(n)
    click_times = [0.12, 0.34, 0.54, 0.72, 0.87, 1.00, 1.11, 1.20, 1.28, 1.35, 1.41, 1.46, 1.51, 1.56, 1.61, 1.66, 1.72, 1.79]
    for k, ct in enumerate(click_times):
        i0 = int(ct * SR)
        cl = min(int(0.045 * SR), n - i0)
        lt = np.arange(cl, dtype=np.float64) / SR
        pitch = 1650.0 + k * 75.0
        tick = (
            fft_bandpass(rng.standard_normal(cl), 1200.0, 6800.0, order=2) * np.exp(-lt * 140.0) * 0.48
            + np.sin(2 * np.pi * pitch * lt) * np.exp(-lt * 110.0) * 0.34
            + np.sin(2 * np.pi * 420.0 * lt) * np.exp(-lt * 90.0) * 0.24
        ) * (0.45 + 0.55 * (k / len(click_times)))
        y[i0 : i0 + cl] += tick
    whine_env = np.clip((t - 0.35) / 1.3, 0.0, 1.0) * (t < 1.92)
    f_whine = 580.0 + 460.0 * np.clip((t - 0.35) / 1.55, 0.0, 1.0) ** 1.7
    y += 0.08 * np.sin(2 * np.pi * np.cumsum(f_whine) / SR) * whine_env

    s0 = int(1.93 * SR)
    sl = min(int(0.65 * SR), n - s0)
    lt = np.arange(sl, dtype=np.float64) / SR
    slam = (
        0.95 * np.sin(2 * np.pi * (95.0 * np.exp(-lt * 18.0) + 42.0) * lt) * np.exp(-lt * 11.0)
        + 0.72 * fft_bandpass(rng.standard_normal(sl), 800.0, 7500.0, order=2) * np.exp(-lt * 95.0)
        + 0.48 * np.sin(2 * np.pi * 2140.0 * lt) * np.exp(-lt * 48.0)
        + 0.28 * np.sin(2 * np.pi * 3420.0 * lt) * np.exp(-lt * 60.0)
    )
    y[s0 : s0 + sl] += slam
    eeg_env = np.clip((t - 1.95) / 0.18, 0.0, 1.0) * np.clip((dur - t) / 0.25, 0.0, 1.0)
    eeg = (0.16 * np.sin(2 * np.pi * 68.0 * t) + 0.055 * np.sin(2 * np.pi * 1020.0 * t)) * eeg_env
    return hospital_reverb(y, rt60=0.95, wet=0.35, seed=34) + eeg


def synth_glass_frost_handprint() -> np.ndarray:
    """3.4s: Intimate freezing breath right against glass + wet palm thump + fingernail-on-glass drag screech + heartbeat."""
    dur = 3.40
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(44)

    # Intimate icy exhale directly onto glass pane (0.10..1.45s)
    breath_env = np.clip((t - 0.08) / 0.35, 0.0, 1.0) * np.clip((1.65 - t) / 0.55, 0.0, 1.0)
    breath = (
        fft_bandpass(rng.standard_normal(n), 950.0, 4200.0, order=2) * 0.28
        + fft_bandpass(rng.standard_normal(n), 280.0, 760.0, order=2) * 0.18
    ) * breath_env

    # Crystalline frost crackle shimmer blooming across glass
    frost_env = np.clip((t - 0.18) / 0.85, 0.0, 1.0) * np.clip((dur - t) / 0.55, 0.0, 1.0)
    frost = fft_bandpass(rng.standard_normal(n), 2400.0, 7800.0, order=2) * (0.15 * frost_env)

    # Wet palm slap + glass pane membrane resonance at t = 0.72s
    p0 = int(0.72 * SR)
    pl = min(int(2.45 * SR), n - p0)
    lt = np.arange(pl, dtype=np.float64) / SR
    palm_thud = (
        0.78 * np.sin(2 * np.pi * (128.0 * np.exp(-lt * 16.0) + 52.0) * lt) * np.exp(-lt * 13.0)
        + 0.42 * np.sin(2 * np.pi * 285.0 * lt) * np.exp(-lt * 22.0)
        + 0.28 * fft_bandpass(rng.standard_normal(pl), 250.0, 1900.0, order=2) * np.exp(-lt * 34.0)
    )

    # Eerie wet fingertip & fingernail stick-slip drag downward across freezing glass (t = 1.05..3.05s -> lt = 0.33..2.33s)!
    drag_env = np.clip((lt - 0.32) / 0.18, 0.0, 1.0) * np.clip((2.32 - lt) / 0.25, 0.0, 1.0)
    # Stick-slip amplitude flutter (7..11 Hz micro-chatter of damp skin & nails sliding on glass!)
    stick_slip = 0.55 + 0.45 * np.sin(2 * np.pi * (8.5 * lt + 1.4 * np.sin(2 * np.pi * 1.6 * lt)))
    f_nail1 = 1580.0 - 260.0 * (lt / 2.4) + 55.0 * np.sin(2 * np.pi * 7.2 * lt)
    f_nail2 = 2940.0 - 410.0 * (lt / 2.4) - 68.0 * np.cos(2 * np.pi * 9.8 * lt)
    drag = (
        0.16 * np.sin(2 * np.pi * np.cumsum(f_nail1) / SR)
        + 0.09 * np.sin(2 * np.pi * np.cumsum(f_nail2) / SR)
        + 0.13 * fft_bandpass(rng.standard_normal(pl), 1100.0, 4600.0, order=2)
    ) * drag_env * stick_slip

    # Deep chest heartbeat double-thump
    hb = np.zeros(n)
    for ht, amp in ((0.74, 0.56), (1.08, 0.44), (1.88, 0.36)):
        i0 = int(ht * SR)
        hl = min(int(0.28 * SR), n - i0)
        ht_arr = np.arange(hl, dtype=np.float64) / SR
        hb[i0 : i0 + hl] += amp * np.sin(2 * np.pi * (58.0 * np.exp(-ht_arr * 9.0) + 34.0) * ht_arr) * np.exp(-ht_arr * 12.0)

    mix = breath + frost + hb
    mix[p0 : p0 + pl] += palm_thud + drag
    return hospital_reverb(mix, rt60=0.75, wet=0.26, seed=45)


def synth_corridor_surge_reveal() -> np.ndarray:
    dur = 3.20
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(55)
    y = np.zeros(n)
    for st, gain, bright in ((0.18, 0.34, 2400.0), (0.68, 0.56, 3600.0), (1.16, 0.78, 5200.0), (2.36, 0.65, 4400.0)):
        i0 = int(st * SR)
        bl = min(int(0.55 * SR), n - i0)
        lt = np.arange(bl, dtype=np.float64) / SR
        relay = (
            fft_bandpass(rng.standard_normal(bl), 400.0, bright, order=2) * np.exp(-lt * 65.0) * 0.62
            + np.sin(2 * np.pi * 100.0 * lt) * (1.0 - np.exp(-lt * 30.0)) * np.exp(-lt * 2.5) * 0.25
            + np.sin(2 * np.pi * 300.0 * lt) * np.exp(-lt * 9.0) * 0.14
        ) * gain
        y[i0 : i0 + bl] += relay

    sc_start, sc_end = 1.18, 2.24
    sc_mask = np.clip((t - sc_start) / 0.14, 0.0, 1.0) * np.clip((sc_end - t) / 0.04, 0.0, 1.0)
    chord = (
        0.38 * np.sin(2 * np.pi * 55.0 * t)
        + 0.26 * np.sin(2 * np.pi * 233.08 * t + 0.6 * np.sin(2 * np.pi * 2.4 * t))
        + 0.24 * np.sin(2 * np.pi * 246.94 * t)
        + 0.16 * np.sin(2 * np.pi * 659.25 * t)
        + 0.12 * np.sin(2 * np.pi * 932.33 * t)
    )
    chord = fft_bandpass(chord, 42.0, 3400.0, order=2) * sc_mask * 0.62
    f0 = int(2.25 * SR)
    fl = min(int(0.14 * SR), n - f0)
    lt = np.arange(fl, dtype=np.float64) / SR
    y[f0 : f0 + fl] += fft_bandpass(rng.standard_normal(fl), 900.0, 6200.0, order=2) * np.exp(-lt * 85.0) * 0.55
    return hospital_reverb(y + chord, rt60=1.30, wet=0.40, seed=56)


def synth_breaker_blackout_horror() -> np.ndarray:
    """5.6s: 4 escalating electrical arc 'BỤP — XÈO' corridor tube explosions (far reverb -> close crisp) + 45 Hz sub-bass drop."""
    dur = 5.60
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(66)
    dry_acc = np.zeros(n)
    wet_acc = np.zeros(n)

    # 4 escalating tube blowouts: (time_s, gain, hi_cutoff, wet_ratio)
    # Matching exact Act 2 Shot 2 & Shot 3 timestamps: 0.35s (far), 1.35s (mid-far), 2.35s (mid-near), 3.45s (FINAL DESK ARC!)
    blows = [
        (0.35, 0.44, 2400.0, 0.78),
        (1.35, 0.64, 4200.0, 0.56),
        (2.35, 0.84, 6800.0, 0.35),
        (3.45, 1.00, 11500.0, 0.18),
    ]
    for idx, (st, gain, cutoff, wet_r) in enumerate(blows):
        i0 = int(st * SR)
        bl = min(int(1.25 * SR), n - i0)
        lt = np.arange(bl, dtype=np.float64) / SR
        # 'BỤP': Heavy breaker slam + low pop
        pop = (
            0.92 * np.sin(2 * np.pi * (125.0 * np.exp(-lt * 16.0) + 42.0) * lt) * np.exp(-lt * 8.5)
            + 0.68 * fft_bandpass(rng.standard_normal(bl), 160.0, cutoff, order=2) * np.exp(-lt * 32.0)
            + 0.34 * np.sin(2 * np.pi * (580.0 + idx * 65.0) * lt) * np.exp(-lt * 52.0)
        )
        # 'XÈO': High-voltage electrical arc crackle + sputtering molten spark hiss!
        arc_env = np.clip(lt / 0.012, 0.0, 1.0) * np.exp(-lt * (5.2 if idx < 3 else 3.4))
        arc_buzz = (0.36 * np.sign(np.sin(2 * np.pi * 100.0 * lt)) + 0.24 * np.sin(2 * np.pi * 300.0 * lt)) * arc_env
        sparks = fft_bandpass(rng.standard_normal(bl), 1800.0, min(cutoff * 1.2, 13000.0), order=2)
        # Random micro-popping spark impulses
        spark_gate = (rng.random(bl) > 0.965).astype(np.float64)
        spark_burst = np.convolve(spark_gate, np.exp(-np.arange(160) / 28.0), mode="same")
        sizzle = (sparks * (0.42 + 0.78 * spark_burst) + arc_buzz * 0.45) * arc_env
        hit = (pop + sizzle * 0.85) * gain
        dry_acc[i0 : i0 + bl] += hit * (1.0 - wet_r)
        wet_acc[i0 : i0 + bl] += hit * wet_r

    # Deep 45 Hz sub-bass reality drop right on the final arc flash at t = 3.48s!
    sub_env = np.clip((t - 3.46) / 0.06, 0.0, 1.0) * np.exp(-np.maximum(t - 3.46, 0.0) * 1.15)
    f_drop = 58.0 * np.exp(-np.maximum(t - 3.46, 0.0) * 1.4) + 38.0
    sub_drop = 0.78 * np.sin(2 * np.pi * np.cumsum(f_drop) / SR) * sub_env

    # Dying tungsten desk-lamp filament hum fading out (3.65..5.10s)
    hum_env = np.clip((t - 3.60) / 0.12, 0.0, 1.0) * np.clip((5.25 - t) / 1.45, 0.0, 1.0)
    hum = 0.14 * np.sin(2 * np.pi * 100.0 * t) * hum_env

    return dry_acc + hospital_reverb(wet_acc, rt60=1.55, wet=0.68, seed=67) + sub_drop + hum


def synth_pen_drop_desk() -> np.ndarray:
    """1.2s: Crisp ballpoint pen dropping onto wooden desk after 2s dead silence (impact + 3 quick micro-bounces + roll)."""
    dur = 1.20
    n = int(SR * dur)
    rng = np.random.default_rng(81)
    y = np.zeros(n)
    bounces = [(0.04, 1.00), (0.17, 0.56), (0.26, 0.28), (0.33, 0.14)]
    for bt, amp in bounces:
        i0 = int(bt * SR)
        bl = min(int(0.12 * SR), n - i0)
        lt = np.arange(bl, dtype=np.float64) / SR
        clack = (
            0.70 * fft_bandpass(rng.standard_normal(bl), 900.0, 6800.0, order=2) * np.exp(-lt * 135.0)
            + 0.48 * np.sin(2 * np.pi * 1420.0 * lt) * np.exp(-lt * 95.0)
            + 0.34 * np.sin(2 * np.pi * 2860.0 * lt) * np.exp(-lt * 115.0)
            + 0.28 * np.sin(2 * np.pi * 310.0 * lt) * np.exp(-lt * 52.0)  # wooden tabletop resonance
        ) * amp
        y[i0 : i0 + bl] += clack
    # Subtle 0.45s faceted plastic barrel roll across wood
    r0 = int(0.35 * SR)
    rl = min(int(0.55 * SR), n - r0)
    lt = np.arange(rl, dtype=np.float64) / SR
    roll_env = np.clip(lt / 0.06, 0.0, 1.0) * np.exp(-lt * 3.8)
    roll = fft_bandpass(rng.standard_normal(rl), 420.0, 2600.0, order=2) * (0.14 + 0.10 * np.sin(2 * np.pi * 22.0 * lt)) * roll_env
    y[r0 : r0 + rl] += roll
    return hospital_reverb(y, rt60=0.82, wet=0.34, seed=82)


def synth_outer_gate_slam_lock() -> np.ndarray:
    """2.6s: Heavy rusted iron hospital gate creaking swiftly in rain -> violent IRON SLAM + heavy lock bolt clank!"""
    dur = 2.60
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(91)
    y = np.zeros(n)

    # 0.08..0.68s: Rusted iron hinge accelerating swing groan
    cr_env = np.clip((t - 0.06) / 0.14, 0.0, 1.0) * np.clip((0.72 - t) / 0.06, 0.0, 1.0)
    f_cr = 235.0 + 145.0 * np.clip((t - 0.06) / 0.66, 0.0, 1.0) ** 1.4 + 14.0 * np.sin(2 * np.pi * 11.0 * t)
    creak = (
        0.24 * np.sin(2 * np.pi * np.cumsum(f_cr) / SR)
        + 0.18 * np.sin(2 * np.pi * np.cumsum(f_cr * 2.41) / SR)
        + 0.12 * fft_bandpass(rng.standard_normal(n), 450.0, 2400.0, order=2)
    ) * cr_env
    y += creak

    # 0.72s: VIOLENT IRON GATE SLAM against concrete/steel pillar!
    s0 = int(0.72 * SR)
    sl = min(int(1.65 * SR), n - s0)
    lt = np.arange(sl, dtype=np.float64) / SR
    slam = (
        0.95 * np.sin(2 * np.pi * (92.0 * np.exp(-lt * 13.0) + 34.0) * lt) * np.exp(-lt * 5.2)
        + 0.72 * fft_bandpass(rng.standard_normal(sl), 140.0, 4800.0, order=2) * np.exp(-lt * 18.0)
        + 0.42 * np.sin(2 * np.pi * 218.0 * lt) * np.exp(-lt * 8.5)
        + 0.34 * np.sin(2 * np.pi * 516.0 * lt) * np.exp(-lt * 11.0)
        + 0.26 * np.sin(2 * np.pi * 1190.0 * lt) * np.exp(-lt * 16.0)
    )
    y[s0 : s0 + sl] += slam

    # 0.94s: Heavy iron bolt/latch clanking locked shut (double metallic snap)
    for bt, amp in ((0.94, 0.72), (1.06, 0.48)):
        i0 = int(bt * SR)
        bl = min(int(0.32 * SR), n - i0)
        lt = np.arange(bl, dtype=np.float64) / SR
        latch = (
            0.65 * fft_bandpass(rng.standard_normal(bl), 1100.0, 6800.0, order=2) * np.exp(-lt * 68.0)
            + 0.52 * np.sin(2 * np.pi * 885.0 * lt) * np.exp(-lt * 24.0)
            + 0.38 * np.sin(2 * np.pi * 2140.0 * lt) * np.exp(-lt * 34.0)
        ) * amp
        y[i0 : i0 + bl] += latch

    # Wet night courtyard rain tail
    rain = fft_bandpass(rng.standard_normal(n), 700.0, 5600.0, order=2) * 0.08
    return hospital_reverb(y, rt60=1.55, wet=0.46, seed=92) + rain


def synth_phantom_nib_scratch() -> np.ndarray:
    """3.8s: Unseen steel fountain-pen nib viciously scratching & tearing paper across '0' + wet ink soak dread."""
    dur = 3.80
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(104)
    y = np.zeros(n)

    # 3 distinct aggressive unseen pen slashes across paper (slash 1: 0.35..1.10s, slash 2: 1.35..2.05s, tear: 2.35..3.20s)
    strokes = [
        (0.32, 0.78, 1.00, 2900.0),
        (1.32, 0.72, 0.92, 3400.0),
        (2.30, 0.88, 0.86, 2300.0),
    ]
    for st, slen, amp, center_f in strokes:
        i0 = int(st * SR)
        bl = min(int(slen * SR), n - i0)
        lt = np.arange(bl, dtype=np.float64) / SR
        u = lt / max(slen, 0.05)
        env = np.clip(u / 0.08, 0.0, 1.0) * np.clip((1.0 - u) / 0.14, 0.0, 1.0)
        # Paper grain friction modulated by nib pressure jitter
        jitter = 0.55 + 0.45 * np.sin(2 * np.pi * (28.0 * lt + 1.8 * np.sin(2 * np.pi * 6.0 * lt)))
        scratch = fft_bandpass(rng.standard_normal(bl), 1400.0, 8200.0, order=2) * 0.68
        # Steel nib resonance whine & tiny paper fiber tear snags
        nib_ring = (
            0.22 * np.sin(2 * np.pi * (center_f - 420.0 * u) * lt)
            + 0.16 * np.sin(2 * np.pi * (center_f * 1.62 + 180.0 * np.sin(2 * np.pi * 14.0 * lt)) * lt)
        )
        # Paper fiber rip transient mid-stroke on stroke #3!
        tear = 0.0
        if st > 2.0:
            tear_env = np.exp(-((lt - 0.38) ** 2) / (2.0 * 0.055 ** 2))
            tear = fft_bandpass(rng.standard_normal(bl), 550.0, 5200.0, order=2) * tear_env * 0.95
        y[i0 : i0 + bl] += ((scratch + nib_ring) * jitter * env + tear) * amp

    # Deep claustrophobic wet-ink tension undertone (44 Hz + subtle damp rustle)
    bed_env = np.clip(t / 0.45, 0.0, 1.0) * np.clip((dur - t) / 0.45, 0.0, 1.0)
    bed = 0.24 * np.sin(2 * np.pi * 44.0 * t) * bed_env
    return hospital_reverb(y, rt60=0.52, wet=0.22, seed=105) + bed


def synth_ch02_overture_resonance() -> np.ndarray:
    """4.2s: Distant dying Emergency alarm pulse + hollow metallic corridor knocks + deep CH02 invitation sub-bass."""
    dur = 4.20
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(77)
    y = np.zeros(n)

    # 3 distant weak flickering Emergency red-light buzzer pulses synced with the 3 red corridor flashes!
    for pt in (0.45, 1.45, 2.45):
        i0 = int(pt * SR)
        bl = min(int(0.42 * SR), n - i0)
        lt = np.arange(bl, dtype=np.float64) / SR
        penv = np.clip(lt / 0.04, 0.0, 1.0) * np.clip((0.42 - lt) / 0.10, 0.0, 1.0)
        buzz = (
            0.22 * np.sin(2 * np.pi * 440.0 * lt)
            + 0.14 * np.sin(2 * np.pi * 880.0 * lt)
            + 0.10 * np.sin(2 * np.pi * 100.0 * lt)
        ) * penv
        y[i0 : i0 + bl] += fft_bandpass(buzz, 280.0, 1900.0, order=2)

    # 2 hollow metallic pipe/gurney knocks echoing deep down the dark corridor pulling player into CH02
    for kt, gain in ((1.15, 0.65), (2.78, 0.85)):
        i0 = int(kt * SR)
        cl = min(int(0.85 * SR), n - i0)
        lt = np.arange(cl, dtype=np.float64) / SR
        clunk = (
            0.68 * np.sin(2 * np.pi * 142.0 * lt) * np.exp(-lt * 7.2)
            + 0.44 * np.sin(2 * np.pi * 412.0 * lt) * np.exp(-lt * 13.0)
            + 0.36 * fft_bandpass(rng.standard_normal(cl), 240.0, 1600.0, order=2) * np.exp(-lt * 20.0)
        ) * gain
        y[i0 : i0 + cl] += clunk

    bed_env = np.clip(t / 0.5, 0.0, 1.0) * np.clip((dur - t) / 0.65, 0.0, 1.0)
    bed = 0.46 * np.sin(2 * np.pi * 46.0 * t) * bed_env
    return hospital_reverb(y, rt60=1.75, wet=0.62, seed=78) + bed


def synth_ledger_pickup_damp() -> np.ndarray:
    """2.40s: Heavy damp cloth-bound ledger peeling off dusty terrazzo counter + thick archival pages shifting."""
    dur = 2.40
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(148)
    y = np.zeros(n)

    # 1) Subtle cloth sleeve brush + fingertip contact onto damp cloth binding (0.08..0.48s)
    touch_env = np.clip((t - 0.08) / 0.14, 0.0, 1.0) * np.clip((0.52 - t) / 0.16, 0.0, 1.0)
    y += fft_bandpass(rng.standard_normal(n), 420.0, 2200.0, order=2) * touch_env * 0.28

    # 2) Damp cover peeling slightly off gritty ceramic/terrazzo counter (0.38..0.98s)
    peel_env = np.clip((t - 0.36) / 0.18, 0.0, 1.0) * np.clip((1.02 - t) / 0.24, 0.0, 1.0)
    grit_mod = 0.55 + 0.45 * np.sin(2.0 * np.pi * (17.0 * t + 1.1 * np.sin(2.0 * np.pi * 3.8 * t)))
    peel = (
        fft_bandpass(rng.standard_normal(n), 280.0, 1450.0, order=2) * 0.48
        + fft_bandpass(rng.standard_normal(n), 1600.0, 5200.0, order=2) * 0.22
    ) * peel_env * grit_mod
    y += peel

    # 3) Heavy spine creak + thick damp paper settling as Minh tilts book up to read (0.95..2.05s)
    creak_env = np.clip((t - 0.90) / 0.22, 0.0, 1.0) * np.clip((1.95 - t) / 0.42, 0.0, 1.0)
    spine = (
        0.16 * np.sin(2.0 * np.pi * (210.0 + 35.0 * np.sin(2.0 * np.pi * 2.2 * t)) * t)
        + 0.42 * fft_bandpass(rng.standard_normal(n), 780.0, 3900.0, order=2)
    ) * creak_env * (0.60 + 0.40 * np.sin(2.0 * np.pi * 6.5 * t))
    y += spine
    return hospital_reverb(y, rt60=0.62, wet=0.22, seed=149)


def synth_as05_firewall_onset() -> np.ndarray:
    """5.40s: Restrained clinical AS-05 neurological firewall onset (SFX-EEG 64 Hz + 4.5 Hz theta pulse + ear vacuum, 0 jumpscare)."""
    dur = 5.40
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(152)

    # Smooth exponential pressure climb from 0.0s to peak at 4.85s, cleanly clipped as eyelids shut!
    rise = np.clip(t / 4.65, 0.0, 1.0) ** 1.45
    tail_cut = np.clip((dur - t) / 0.22, 0.0, 1.0)
    env = rise * tail_cut

    # Sub-cranial 64 Hz EEG hum + slow 4.5 Hz theta interference beating (non-harsh, warm-dark low end)
    theta_pulse = 0.72 + 0.28 * np.sin(2.0 * np.pi * (3.6 + 1.8 * rise) * t)
    f_core = 62.0 + 7.5 * (rise ** 1.3)
    ph_core = 2.0 * np.pi * np.cumsum(f_core) / SR
    ph_detune = 2.0 * np.pi * np.cumsum(f_core + 4.5) / SR
    eeg_sub = (0.58 * np.sin(ph_core) + 0.34 * np.sin(ph_detune) + 0.16 * np.sin(2.0 * ph_core)) * env * theta_pulse

    # Distant clinical EEG/cathode monitor harmonic (1020 Hz, very soft & smooth — AU04 ear-safe!)
    mon_env = np.clip((t - 0.85) / 2.8, 0.0, 1.0) ** 1.4 * tail_cut
    mon_f = 1018.0 + 16.0 * np.sin(2.0 * np.pi * 0.45 * t) - 24.0 * (rise ** 2)
    mon = 0.068 * np.sin(2.0 * np.pi * np.cumsum(mon_f) / SR) * mon_env

    # Muffled inner-ear blood-pressure vacuum rush (narrow low-mid band)
    vacuum = fft_bandpass(rng.standard_normal(n), 95.0, 420.0, order=3) * (0.28 * env * theta_pulse)

    # Subtle cold condensation shimmer tail around 2.4..4.4s (when mist/handprint glints on glass periphery)
    mist_env = np.clip((t - 2.30) / 0.55, 0.0, 1.0) * np.clip((4.55 - t) / 0.75, 0.0, 1.0)
    mist = fft_bandpass(rng.standard_normal(n), 1400.0, 4600.0, order=2) * (0.095 * mist_env)

    return eeg_sub * 0.78 + mon + vacuum + hospital_reverb(mist, rt60=0.90, wet=0.35, seed=153)


def synth_ledger_drop_counter_brace() -> np.ndarray:
    """2.10s: Dropped ledger heavy thud + two desperate palms slapping/bracing counter edge + non-verbal ragged gasp."""
    dur = 2.10
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    rng = np.random.default_rng(160)
    y = np.zeros(n)

    # 1) Ledger slips and drops flat onto counter at t = 0.12s (low woody/paper thump + page slap)
    i0 = int(0.12 * SR)
    l0 = min(int(0.42 * SR), n - i0)
    lt0 = np.arange(l0, dtype=np.float64) / SR
    book_thud = (
        0.78 * np.sin(2.0 * np.pi * (118.0 * np.exp(-lt0 * 14.0) + 54.0) * lt0) * np.exp(-lt0 * 12.0)
        + 0.45 * fft_bandpass(rng.standard_normal(l0), 220.0, 2600.0, order=2) * np.exp(-lt0 * 32.0)
        + 0.22 * fft_bandpass(rng.standard_normal(l0), 1800.0, 5800.0, order=2) * np.exp(-lt0 * 48.0)
    )
    y[i0 : i0 + l0] += book_thud

    # 2) Two palms slap/brace counter edge tightly at t = 0.36s (left) & t = 0.42s (right) + jacket cloth shift
    for pt, amp, pitch_f in ((0.36, 0.72, 146.0), (0.42, 0.64, 134.0)):
        ip = int(pt * SR)
        lp = min(int(0.28 * SR), n - ip)
        lt = np.arange(lp, dtype=np.float64) / SR
        palm = (
            0.70 * np.sin(2.0 * np.pi * (pitch_f * np.exp(-lt * 20.0) + 62.0) * lt) * np.exp(-lt * 19.0)
            + 0.55 * fft_bandpass(rng.standard_normal(lp), 180.0, 1850.0, order=2) * np.exp(-lt * 44.0)
            + 0.18 * fft_bandpass(rng.standard_normal(lp), 1600.0, 4200.0, order=2) * np.exp(-lt * 70.0)
        ) * amp
        y[ip : ip + lp] += palm

    # 3) Non-verbal shaky breath catch / sharp inhale + heavy exhale as Minh steadies himself (0.58..1.85s)
    inhale_env = np.clip((t - 0.56) / 0.14, 0.0, 1.0) * np.clip((1.06 - t) / 0.18, 0.0, 1.0)
    exhale_env = np.clip((t - 1.18) / 0.16, 0.0, 1.0) * np.clip((1.92 - t) / 0.34, 0.0, 1.0)
    inhale = fft_bandpass(rng.standard_normal(n), 680.0, 2900.0, order=2) * inhale_env * 0.24
    exhale = (
        fft_bandpass(rng.standard_normal(n), 380.0, 1750.0, order=2) * 0.20
        + fft_bandpass(rng.standard_normal(n), 180.0, 520.0, order=2) * 0.14
    ) * exhale_env
    # Close muffled chest heartbeat thump right as eyelids close
    hb = np.zeros(n)
    for ht, ha in ((0.78, 0.42), (1.12, 0.34)):
        ih = int(ht * SR)
        lh = min(int(0.24 * SR), n - ih)
        lth = np.arange(lh, dtype=np.float64) / SR
        hb[ih : ih + lh] += ha * np.sin(2.0 * np.pi * (56.0 * np.exp(-lth * 10.0) + 34.0) * lth) * np.exp(-lth * 13.0)

    return hospital_reverb(y, rt60=0.72, wet=0.25, seed=161) + inhale + exhale + hb


def synth_pen_set_quiet() -> np.ndarray:
    """0.85s: Lan calmly setting her ballpoint pen down onto the open duty ledger (deliberate, quiet, non-violent)."""
    dur = 0.85
    n = int(SR * dur)
    rng = np.random.default_rng(170)
    y = np.zeros(n)
    # Soft initial barrel touch on paper (0.14s) + tiny gentle settle tick (0.24s)
    for t0, amp, f0 in ((0.14, 0.82, 1680.0), (0.24, 0.38, 1840.0), (0.31, 0.14, 1960.0)):
        i0 = int(t0 * SR)
        bl = min(int(0.11 * SR), n - i0)
        lt = np.arange(bl, dtype=np.float64) / SR
        click = (
            0.52 * np.sin(2.0 * np.pi * f0 * lt) * np.exp(-lt * 115.0)
            + 0.36 * np.sin(2.0 * np.pi * (f0 * 1.92) * lt) * np.exp(-lt * 150.0)
            + 0.45 * fft_bandpass(rng.standard_normal(bl), 900.0, 5800.0, order=2) * np.exp(-lt * 130.0)
            + 0.25 * np.sin(2.0 * np.pi * 240.0 * lt) * np.exp(-lt * 45.0)
        ) * amp
        y[i0 : i0 + bl] += click
    return hospital_reverb(y, rt60=0.58, wet=0.26, seed=171)


def main() -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    print("Synthesizing 14 AN01 AAA 48 kHz horror audio stems (v3.0 + DEC-V48-AN01-AAA-01)...")
    write_wav("AN01_HorrorDreadRiser.wav", synth_dread_riser(), peak_db=-4.0)
    write_wav("AN01_ImpossiblePhoneRing.wav", synth_impossible_phone_ring(), peak_db=-3.4)
    write_wav("AN01_ClockReverseSnap.wav", synth_clock_reverse_snap(), peak_db=-3.4)
    write_wav("AN01_GlassFrostHandprint.wav", synth_glass_frost_handprint(), peak_db=-3.6)
    write_wav("AN01_CorridorSurgeReveal.wav", synth_corridor_surge_reveal(), peak_db=-3.4)
    write_wav("AN01_BreakerBlackoutHorror.wav", synth_breaker_blackout_horror(), peak_db=-3.3)
    write_wav("AN01_Ch02OvertureResonance.wav", synth_ch02_overture_resonance(), peak_db=-3.6)
    write_wav("AN01_PenDropDesk.wav", synth_pen_drop_desk(), peak_db=-3.6)
    write_wav("AN01_OuterGateSlamLock.wav", synth_outer_gate_slam_lock(), peak_db=-3.3)
    write_wav("AN01_PhantomNibScratch.wav", synth_phantom_nib_scratch(), peak_db=-3.5)
    write_wav("AN01_LedgerPickupDamp.wav", synth_ledger_pickup_damp(), peak_db=-4.0)
    write_wav("AN01_As05FirewallOnset.wav", synth_as05_firewall_onset(), peak_db=-4.2)
    write_wav("AN01_LedgerDropCounterBrace.wav", synth_ledger_drop_counter_brace(), peak_db=-3.6)
    write_wav("AN01_PenSetQuiet.wav", synth_pen_set_quiet(), peak_db=-4.4)
    print("Done: 14/14 48 kHz stems generated cleanly.")


if __name__ == "__main__":
    main()
