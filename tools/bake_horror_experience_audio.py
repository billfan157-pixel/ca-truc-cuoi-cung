"""CTCC DEC-V41-HORROR-EXP-01 — World-Class Horror Experience 48 kHz Audio Synthesis Pipeline.

100% original physical-modeling DSP synthesis via NumPy (zero third-party samples,
100% compliant with AR03 and DEC-VO-01: zero human voice / zero Minh monologue VO).
All 14 outputs are 48,000 Hz 16-bit PCM mono WAV, DC-removed, peak-limited <= -3.6 dBTP,
written directly to Prototype/Assets/CTCC/Art/Resources/CTCC/.

Stems:
  1. CTCC_Horror_InfrasoundBed.wav       (10.0s seamless loop — sub-perceptual architectural dread bed)
  2. CTCC_Horror_FluorescentStrain.wav   ( 8.0s seamless loop — 50 Hz Vietnam grid T8 ballast uncanny strain)
  3. CTCC_Horror_HeartPulse.wav          ( 4.0s seamless loop — muffled somatic heartbeat at 60 BPM base)
  4. CTCC_Horror_BreathSlow.wav          ( 9.6s seamless loop — non-vocal restrained breath in darkness)
  5. CTCC_Horror_BreathTense.wav         ( 6.4s seamless loop — non-vocal heightened aftermath/exertion breath)
  6. CTCC_Horror_DeadAirVacuum.wav       ( 2.2s one-shot     — pre-scare acoustic silence drop)
  7. CTCC_Horror_GlassReplyKnock.wav     ( 1.6s one-shot     — single hesitant tap back from inside dark glass)
  8. CTCC_Horror_DistantDoorLatch.wav    ( 1.9s one-shot     — far corridor door latch closing unseen)
  9. CTCC_Horror_CeilingPipeDrop.wav     ( 2.4s one-shot     — B1/corridor metallic pipe groan + hollow drips)
 10. CTCC_Horror_ShadowWhisperRoom.wav   ( 2.0s one-shot     — soft cloth/foot slide halting behind player)
 11. CTCC_Horror_EegDecisionHum.wav      ( 8.0s seamless loop — AS-05 firewall 68 Hz + distant monitor pulse)
 12. CTCC_Horror_SorrowResonance.wav     ( 5.2s one-shot     — fragile warm-minor harmonic bloom for empathy beats)
 13. CTCC_Horror_ThresholdCreak.wav      ( 1.8s one-shot     — doorframe/hinge breath on dark threshold hesitation)
 14. CTCC_Horror_SwitchClickGhost.wav    ( 1.1s one-shot     — distant bakelite switch snapping back behind player)
"""
from __future__ import annotations

import math
import wave
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
RES_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"
SR = 48000
MAX_PEAK = 10.0 ** (-3.6 / 20.0)


def _rng(seed: int) -> np.random.Generator:
    return np.random.default_rng(seed)


def _butter(data: np.ndarray, kind: str, cutoff, order: int = 3) -> np.ndarray:
    n = len(data)
    if n < 8:
        return data.copy()
    freqs = np.fft.rfftfreq(n, d=1.0 / SR)
    spec = np.fft.rfft(data)
    p = max(1, order) * 2
    if kind == "lowpass":
        fc = max(10.0, float(cutoff))
        h = 1.0 / np.sqrt(1.0 + (freqs / fc) ** p)
    elif kind == "highpass":
        fc = max(5.0, float(cutoff))
        h = 1.0 / np.sqrt(1.0 + (fc / np.maximum(freqs, 1e-6)) ** p)
        h[0] = 0.0
    else:
        f_lo, f_hi = float(cutoff[0]), float(cutoff[1])
        hp = 1.0 / np.sqrt(1.0 + (f_lo / np.maximum(freqs, 1e-6)) ** p)
        hp[0] = 0.0
        lp = 1.0 / np.sqrt(1.0 + (freqs / max(f_hi, f_lo + 10.0)) ** p)
        h = hp * lp
    return np.fft.irfft(spec * h, n=n)


def _early_room(sig: np.ndarray, delays_ms: list[float], gains: list[float], lp_hz: float = 3600.0) -> np.ndarray:
    out = sig.copy()
    wet = np.zeros_like(sig)
    for d_ms, g in zip(delays_ms, gains):
        d = int(d_ms * 0.001 * SR)
        if 0 < d < len(sig):
            wet[d:] += sig[:-d] * g
    if lp_hz < SR * 0.45:
        wet = _butter(wet, "lowpass", lp_hz, 2)
    return out + wet


def _diffuse_tail(sig: np.ndarray, rt60_s: float, lp_hz: float, seed: int) -> np.ndarray:
    rng = _rng(seed)
    ir_len = int(rt60_s * SR)
    t = np.arange(ir_len, dtype=np.float64) / SR
    ir = rng.standard_normal(ir_len) * np.exp(-6.91 * t / max(rt60_s, 0.08))
    ir = _butter(ir, "lowpass", lp_hz, 2)
    ir = _butter(ir, "highpass", 65.0, 2)
    n_fft = 1 << int(math.ceil(math.log2(len(sig) + ir_len)))
    conv = np.fft.irfft(np.fft.rfft(sig, n=n_fft) * np.fft.rfft(ir, n=n_fft), n=n_fft)[: len(sig)]
    norm = np.sqrt(np.mean(ir * ir) * SR) + 1e-9
    return conv / (norm * 4.5)


def _make_seamless_loop(sig: np.ndarray, xfade_sec: float = 0.65) -> np.ndarray:
    xf = min(int(xfade_sec * SR), len(sig) // 4)
    body = sig[:-xf].copy()
    tail = sig[-xf:]
    w = 0.5 - 0.5 * np.cos(np.linspace(0.0, math.pi, xf))
    body[:xf] = body[:xf] * w + tail * (1.0 - w)
    return body


def _write_wav(path: Path, data: np.ndarray, target_db: float = -5.0, hp_hz: float = 24.0, is_loop: bool = False) -> float:
    arr = np.asarray(data, dtype=np.float64)
    arr = arr - np.mean(arr)
    if hp_hz > 0:
        arr = _butter(arr, "highpass", hp_hz, 2)
    if not is_loop:
        fi = min(int(0.004 * SR), len(arr) // 8)
        fo = min(int(0.035 * SR), len(arr) // 5)
        if fi > 1:
            arr[:fi] *= np.linspace(0.0, 1.0, fi)
        if fo > 1:
            arr[-fo:] *= np.linspace(1.0, 0.0, fo)
    peak = float(np.max(np.abs(arr))) + 1e-12
    target_lin = min(MAX_PEAK, 10.0 ** (target_db / 20.0))
    arr = np.tanh((arr / peak) * 1.12) / math.tanh(1.12) * target_lin
    out_peak_db = 20.0 * math.log10(float(np.max(np.abs(arr))) + 1e-12)
    pcm = np.clip(np.round(arr * 32767.0), -32768, 32767).astype("<i2")
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    return out_peak_db


def synth_infrasound_bed() -> np.ndarray:
    dur = 10.75
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    rng = _rng(4101)
    # Slow architectural standing waves (36 / 53.5 / 72.5 Hz) with organic beating
    env1 = 0.72 + 0.28 * np.sin(2.0 * math.pi * 0.14 * t + 0.3)
    env2 = 0.65 + 0.35 * np.sin(2.0 * math.pi * 0.21 * t + 1.9)
    sub = (
        0.52 * np.sin(2.0 * math.pi * 36.2 * t + 0.15 * np.sin(2.0 * math.pi * 0.09 * t)) * env1
        + 0.36 * np.sin(2.0 * math.pi * 53.7 * t + 0.22 * np.sin(2.0 * math.pi * 0.13 * t)) * env2
        + 0.18 * np.sin(2.0 * math.pi * 72.1 * t + 1.1) * env1
        + 0.08 * np.sin(2.0 * math.pi * 108.5 * t) * (0.5 + 0.5 * np.cos(2.0 * math.pi * 0.17 * t))
    )
    # Cold corridor air draft texture
    air = _butter(rng.standard_normal(n), "bandpass", (95.0, 340.0), 3)
    air *= 0.22 * (0.75 + 0.25 * np.sin(2.0 * math.pi * 0.11 * t + 0.8))
    return _make_seamless_loop(sub + air, 0.75)


def synth_fluorescent_strain() -> np.ndarray:
    dur = 8.60
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    rng = _rng(4102)
    # Vietnam 50 Hz mains -> 100 Hz magnetic ballast hum + odd/even transformer overtones
    wobble = 1.0 + 0.16 * np.sin(2.0 * math.pi * 0.37 * t) + 0.09 * np.sin(2.0 * math.pi * 1.13 * t)
    hum = (
        0.48 * np.sin(2.0 * math.pi * 100.0 * t)
        + 0.34 * np.sin(2.0 * math.pi * 200.0 * t + 0.4)
        + 0.19 * np.sin(2.0 * math.pi * 300.0 * t + 1.2)
        + 0.11 * np.sin(2.0 * math.pi * 500.0 * t + 2.1)
        + 0.06 * np.sin(2.0 * math.pi * 700.0 * t)
    ) * wobble
    # Subtle detuned sideband creating uncanny unease
    detune = 0.14 * np.sin(2.0 * math.pi * 100.65 * t) + 0.08 * np.sin(2.0 * math.pi * 199.1 * t)
    # Rare delicate ballast filament crackles
    crackle = np.zeros(n, dtype=np.float64)
    for pos_s in [1.42, 3.88, 5.12, 6.95]:
        idx = int(pos_s * SR)
        m = int(0.085 * SR)
        if idx + m < n:
            lt = np.arange(m, dtype=np.float64) / SR
            burst = rng.standard_normal(m) * np.exp(-lt / 0.018) * (0.6 + 0.4 * np.sin(2.0 * math.pi * 100.0 * lt))
            crackle[idx : idx + m] += _butter(burst, "bandpass", (1100.0, 4200.0), 2) * 0.22
    sig = _butter(hum + detune, "lowpass", 1800.0, 2) + crackle
    return _make_seamless_loop(sig, 0.60)


def synth_heart_pulse() -> np.ndarray:
    # Exact 4.0s loop = 4 cardiac cycles (60 BPM base; runtime scales pitch smoothly)
    dur = 4.0
    n = int(dur * SR)
    out = np.zeros(n, dtype=np.float64)
    rng = _rng(4103)
    for beat in range(4):
        t0 = beat * 1.0 + 0.08
        for offset, f_start, f_end, decay, amp in [
            (0.00, 62.0, 34.0, 0.055, 1.00),  # S1 lub
            (0.24, 76.0, 42.0, 0.042, 0.68),  # S2 dub
        ]:
            idx = int((t0 + offset) * SR)
            m = int(0.26 * SR)
            if idx + m > n:
                continue
            lt = np.arange(m, dtype=np.float64) / SR
            phase = 2.0 * math.pi * (f_end * lt + (f_start - f_end) * decay * (1.0 - np.exp(-lt / decay)))
            attack = np.minimum(1.0, lt / 0.012)
            thud = np.sin(phase) * attack * np.exp(-lt / decay)
            # Soft vascular tissue noise
            tissue = _butter(rng.standard_normal(m), "bandpass", (32.0, 115.0), 2) * attack * np.exp(-lt / (decay * 1.2))
            out[idx : idx + m] += (thud * 0.85 + tissue * 0.35) * amp
    out = _butter(out, "lowpass", 155.0, 3)
    return out


def _synth_breath_cycle(rng: np.random.Generator, cycle_sec: float, inhale_sec: float, exhale_sec: float, intensity: float) -> np.ndarray:
    n = int(cycle_sec * SR)
    t = np.arange(n, dtype=np.float64) / SR
    # Strictly non-vocal turbulent airflow through nasal/oral cavity (zero pitch/voicing!)
    noise = rng.standard_normal(n)
    # Inhale: slightly higher nasal cavity band (650..2100 Hz)
    inh = np.zeros(n, dtype=np.float64)
    in_mask = (t >= 0.08) & (t < 0.08 + inhale_sec)
    u_in = (t[in_mask] - 0.08) / inhale_sec
    inh[in_mask] = np.sin(math.pi * u_in) ** 1.45
    inh_sig = _butter(noise, "bandpass", (620.0, 2100.0), 3) * inh * (0.68 * intensity)

    # Exhale: warmer softer lower band (320..1250 Hz) after brief hold
    ex_start = 0.08 + inhale_sec + (cycle_sec - inhale_sec - exhale_sec) * 0.25
    exh = np.zeros(n, dtype=np.float64)
    ex_mask = (t >= ex_start) & (t < ex_start + exhale_sec)
    u_ex = (t[ex_mask] - ex_start) / exhale_sec
    exh[ex_mask] = (np.sin(math.pi * u_ex) ** 1.15) * np.exp(-0.45 * u_ex)
    exh_sig = _butter(rng.standard_normal(n), "bandpass", (290.0, 1180.0), 3) * exh * (1.0 * intensity)
    return _butter(inh_sig + exh_sig, "lowpass", 2400.0, 2)


def synth_breath_slow() -> np.ndarray:
    rng = _rng(4104)
    c1 = _synth_breath_cycle(rng, 4.8, 1.55, 2.05, 0.85)
    c2 = _synth_breath_cycle(rng, 4.8, 1.65, 2.15, 0.92)
    return np.concatenate([c1, c2])


def synth_breath_tense() -> np.ndarray:
    rng = _rng(4105)
    c1 = _synth_breath_cycle(rng, 2.15, 0.72, 0.98, 1.00)
    c2 = _synth_breath_cycle(rng, 2.05, 0.68, 0.94, 0.95)
    c3 = _synth_breath_cycle(rng, 2.20, 0.74, 1.02, 1.05)
    return np.concatenate([c1, c2, c3])


def synth_dead_air_vacuum() -> np.ndarray:
    dur = 2.2
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    rng = _rng(4106)
    # Downward ear-pressure dip + vanishing room air
    freq = 165.0 * np.exp(-t * 1.45) + 42.0
    phase = 2.0 * math.pi * np.cumsum(freq) / SR
    env = np.minimum(1.0, t / 0.18) * np.exp(-t / 0.85)
    sweep = np.sin(phase) * env * 0.78
    air = _butter(rng.standard_normal(n), "bandpass", (180.0, 720.0), 2) * (1.0 - np.clip(t / 1.4, 0.0, 1.0)) ** 2 * 0.28
    # Faint tinnitus pressure ring vanishing softly
    ring = np.sin(2.0 * math.pi * 2480.0 * t) * np.exp(-((t - 0.55) / 0.35) ** 2) * 0.045
    return sweep + air + ring


def synth_glass_reply_knock() -> np.ndarray:
    dur = 1.6
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    rng = _rng(4107)
    sig = np.zeros(n, dtype=np.float64)
    # Single delicate, eerie knuckle tap on thick reception glass from INSIDE the dark booth
    t0 = 0.06
    idx = int(t0 * SR)
    m = int(0.35 * SR)
    lt = np.arange(m, dtype=np.float64) / SR
    modes = (
        0.55 * np.sin(2.0 * math.pi * 412.0 * lt) * np.exp(-lt / 0.032)
        + 0.42 * np.sin(2.0 * math.pi * 925.0 * lt + 0.5) * np.exp(-lt / 0.022)
        + 0.28 * np.sin(2.0 * math.pi * 1760.0 * lt + 1.1) * np.exp(-lt / 0.012)
        + 0.16 * np.sin(2.0 * math.pi * 2890.0 * lt) * np.exp(-lt / 0.007)
    )
    impact = _butter(rng.standard_normal(m), "bandpass", (350.0, 2600.0), 2) * np.exp(-lt / 0.006) * 0.45
    sig[idx : idx + m] += modes + impact
    # Muffled slightly by being on the far side of the glass pane + small booth tail
    sig = _butter(sig, "lowpass", 2450.0, 2)
    sig = _early_room(sig, [14.0, 29.0, 52.0, 88.0], [0.34, 0.24, 0.16, 0.09], 2000.0)
    return sig + _diffuse_tail(sig, 0.75, 1600.0, 41071) * 0.35


def synth_distant_door_latch() -> np.ndarray:
    dur = 1.9
    n = int(dur * SR)
    rng = _rng(4108)
    sig = np.zeros(n, dtype=np.float64)
    # Soft creak -> crisp metallic tongue click -> muted wood frame thud
    for t0, dur_s, freqs, decays, amp in [
        (0.05, 0.24, [240.0, 485.0, 790.0], [0.06, 0.04, 0.025], 0.25),
        (0.32, 0.18, [1420.0, 2680.0, 4150.0], [0.014, 0.009, 0.005], 0.65),
        (0.37, 0.28, [96.0, 184.0, 310.0], [0.048, 0.032, 0.018], 0.85),
    ]:
        idx = int(t0 * SR)
        m = int(dur_s * SR)
        lt = np.arange(m, dtype=np.float64) / SR
        part = np.zeros(m, dtype=np.float64)
        for f, d in zip(freqs, decays):
            part += np.sin(2.0 * math.pi * f * lt) * np.exp(-lt / d)
        part += _butter(rng.standard_normal(m), "bandpass", (220.0, 2800.0), 2) * np.exp(-lt / 0.015) * 0.3
        sig[idx : idx + m] += part * amp
    sig = _early_room(sig, [24.0, 58.0, 112.0, 185.0], [0.42, 0.30, 0.22, 0.14], 2600.0)
    return sig + _diffuse_tail(sig, 1.15, 2100.0, 41081) * 0.55


def synth_ceiling_pipe_drop() -> np.ndarray:
    dur = 2.4
    n = int(dur * SR)
    rng = _rng(4109)
    sig = np.zeros(n, dtype=np.float64)
    # Subtle metallic thermal pipe groan (0.05..0.95s)
    m1 = int(0.95 * SR)
    lt1 = np.arange(m1, dtype=np.float64) / SR
    groan = (
        0.40 * np.sin(2.0 * math.pi * (128.0 - 11.0 * lt1) * lt1)
        + 0.24 * np.sin(2.0 * math.pi * (257.0 - 20.0 * lt1) * lt1 + 0.7)
        + 0.12 * np.sin(2.0 * math.pi * 412.0 * lt1)
    ) * np.sin(math.pi * lt1 / 0.95) ** 1.3
    sig[int(0.05 * SR) : int(0.05 * SR) + m1] += groan * 0.55
    # Two hollow basement water drops with rising bubble chirp
    for t0, f0, f1, amp in [(1.08, 760.0, 1480.0, 0.78), (1.72, 820.0, 1590.0, 0.52)]:
        idx = int(t0 * SR)
        m = int(0.16 * SR)
        lt = np.arange(m, dtype=np.float64) / SR
        f = f0 + (f1 - f0) * (1.0 - np.exp(-lt / 0.024))
        drop = np.sin(2.0 * math.pi * np.cumsum(f) / SR) * np.exp(-lt / 0.022)
        sig[idx : idx + m] += drop * amp
    sig = _early_room(sig, [19.0, 47.0, 96.0, 154.0], [0.46, 0.34, 0.24, 0.16], 3000.0)
    return sig + _diffuse_tail(sig, 1.35, 2400.0, 41091) * 0.65


def synth_shadow_whisper_room() -> np.ndarray:
    dur = 2.0
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    rng = _rng(4110)
    # Soft fabric brush + 2 muffled bare-sole steps halting abruptly behind player (zero vocal!)
    cloth_env = np.exp(-((t - 0.38) / 0.22) ** 2) * 0.65
    cloth = _butter(rng.standard_normal(n), "bandpass", (520.0, 2650.0), 3) * cloth_env
    steps = np.zeros(n, dtype=np.float64)
    for t0, amp in [(0.52, 0.75), (0.96, 0.95)]:
        idx = int(t0 * SR)
        m = int(0.20 * SR)
        lt = np.arange(m, dtype=np.float64) / SR
        thump = np.sin(2.0 * math.pi * (88.0 - 24.0 * lt) * lt) * np.exp(-lt / 0.032)
        scuff = _butter(rng.standard_normal(m), "bandpass", (420.0, 1950.0), 2) * np.exp(-lt / 0.045) * 0.48
        steps[idx : idx + m] += (thump * 0.55 + scuff) * amp
    sig = _early_room(cloth + steps, [18.0, 41.0, 82.0], [0.35, 0.24, 0.14], 2400.0)
    return sig + _diffuse_tail(sig, 0.85, 1800.0, 41101) * 0.42


def synth_eeg_decision_hum() -> np.ndarray:
    dur = 8.0
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    # AS-05 firewall low 68 Hz hum + faint slow hospital monitor pulse every 2.0s (4 beats in 8.0s -> exact loop!)
    hum = (
        0.58 * np.sin(2.0 * math.pi * 68.0 * t)
        + 0.24 * np.sin(2.0 * math.pi * 136.0 * t + 0.5)
        + 0.10 * np.sin(2.0 * math.pi * 204.0 * t + 1.1)
    ) * (0.85 + 0.15 * np.sin(2.0 * math.pi * 0.25 * t))
    pulse = np.zeros(n, dtype=np.float64)
    for k in range(4):
        idx = int((k * 2.0 + 0.35) * SR)
        m = int(0.14 * SR)
        lt = np.arange(m, dtype=np.float64) / SR
        env = np.minimum(1.0, lt / 0.008) * np.exp(-lt / 0.032)
        pulse[idx : idx + m] += np.sin(2.0 * math.pi * 740.0 * lt) * env * 0.20
    return _butter(hum + pulse, "lowpass", 1450.0, 2)


def synth_sorrow_resonance() -> np.ndarray:
    dur = 5.2
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    # Warm-melancholic fragile acoustic resonance (D4 - A4 - F4 - E5 sparse bowed/felt-piano overtones)
    sig = np.zeros(n, dtype=np.float64)
    notes = [
        (0.08, 293.66, 2.8, 0.50),  # D4
        (0.55, 440.00, 2.5, 0.36),  # A4
        (1.18, 349.23, 2.6, 0.40),  # F4
        (1.92, 329.63, 2.4, 0.30),  # E4 (unresolved melancholy)
    ]
    for t0, freq, decay, amp in notes:
        idx = int(t0 * SR)
        m = n - idx
        lt = np.arange(m, dtype=np.float64) / SR
        attack = np.minimum(1.0, lt / 0.045)
        tone = (
            1.00 * np.sin(2.0 * math.pi * freq * lt) * np.exp(-lt / decay)
            + 0.32 * np.sin(2.0 * math.pi * freq * 2.0 * lt + 0.2) * np.exp(-lt / (decay * 0.55))
            + 0.10 * np.sin(2.0 * math.pi * freq * 3.0 * lt + 0.6) * np.exp(-lt / (decay * 0.32))
        ) * attack
        sig[idx:] += tone * amp
    sig = _butter(sig, "lowpass", 2200.0, 2)
    return sig + _diffuse_tail(sig, 2.1, 1850.0, 41121) * 0.75


def synth_threshold_creak() -> np.ndarray:
    dur = 1.8
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float64) / SR
    rng = _rng(4113)
    # Slow ironwood doorframe settle + thin draft through doorway gap
    f1 = 195.0 + 38.0 * np.sin(2.0 * math.pi * 0.85 * t)
    p1 = 2.0 * math.pi * np.cumsum(f1) / SR
    # Stick-slip impulse modulation
    slip = (0.5 + 0.5 * np.sin(2.0 * math.pi * 16.5 * t)) ** 2.2
    creak_env = np.exp(-((t - 0.55) / 0.28) ** 2)
    creak = (np.sin(p1) * 0.55 + np.sin(p1 * 2.03) * 0.28 + np.sin(p1 * 3.11) * 0.14) * slip * creak_env
    draft = _butter(rng.standard_normal(n), "bandpass", (240.0, 960.0), 3) * np.exp(-((t - 0.72) / 0.45) ** 2) * 0.32
    sig = _early_room(creak + draft, [16.0, 38.0, 74.0], [0.35, 0.24, 0.15], 2500.0)
    return sig + _diffuse_tail(sig, 0.9, 1900.0, 41131) * 0.40


def synth_switch_click_ghost() -> np.ndarray:
    dur = 1.1
    n = int(dur * SR)
    rng = _rng(4114)
    sig = np.zeros(n, dtype=np.float64)
    # Two-stage bakelite toggle snap (spring pre-click + crisp contact snap)
    for t0, freqs, amp in [
        (0.05, [1650.0, 3100.0], 0.42),
        (0.082, [920.0, 2150.0, 4300.0], 1.00),
    ]:
        idx = int(t0 * SR)
        m = int(0.09 * SR)
        lt = np.arange(m, dtype=np.float64) / SR
        part = sum(np.sin(2.0 * math.pi * f * lt) * np.exp(-lt / 0.008) for f in freqs)
        part += _butter(rng.standard_normal(m), "bandpass", (800.0, 5200.0), 2) * np.exp(-lt / 0.005) * 0.55
        sig[idx : idx + m] += part * amp
    sig = _early_room(sig, [21.0, 49.0, 98.0], [0.36, 0.24, 0.14], 3200.0)
    return sig + _diffuse_tail(sig, 0.75, 2200.0, 41141) * 0.45


def main() -> None:
    jobs = [
        ("CTCC_Horror_InfrasoundBed.wav", synth_infrasound_bed, -5.2, 22.0, True),
        ("CTCC_Horror_FluorescentStrain.wav", synth_fluorescent_strain, -6.4, 40.0, True),
        ("CTCC_Horror_HeartPulse.wav", synth_heart_pulse, -4.6, 24.0, True),
        ("CTCC_Horror_BreathSlow.wav", synth_breath_slow, -6.2, 85.0, True),
        ("CTCC_Horror_BreathTense.wav", synth_breath_tense, -5.4, 85.0, True),
        ("CTCC_Horror_DeadAirVacuum.wav", synth_dead_air_vacuum, -4.8, 24.0, False),
        ("CTCC_Horror_GlassReplyKnock.wav", synth_glass_reply_knock, -4.4, 45.0, False),
        ("CTCC_Horror_DistantDoorLatch.wav", synth_distant_door_latch, -4.6, 40.0, False),
        ("CTCC_Horror_CeilingPipeDrop.wav", synth_ceiling_pipe_drop, -4.8, 35.0, False),
        ("CTCC_Horror_ShadowWhisperRoom.wav", synth_shadow_whisper_room, -5.0, 45.0, False),
        ("CTCC_Horror_EegDecisionHum.wav", synth_eeg_decision_hum, -6.8, 30.0, True),
        ("CTCC_Horror_SorrowResonance.wav", synth_sorrow_resonance, -6.5, 45.0, False),
        ("CTCC_Horror_ThresholdCreak.wav", synth_threshold_creak, -5.0, 40.0, False),
        ("CTCC_Horror_SwitchClickGhost.wav", synth_switch_click_ghost, -4.6, 55.0, False),
    ]
    print(f"Synthesizing {len(jobs)} 48 kHz horror experience stems -> {RES_DIR}")
    for fname, fn, db, hp, is_loop in jobs:
        data = fn()
        out_path = RES_DIR / fname
        peak_db = _write_wav(out_path, data, target_db=db, hp_hz=hp, is_loop=is_loop)
        print(f"  [OK] {fname:36s} | {len(data)/SR:5.2f}s | 48000 Hz | peak={peak_db:6.2f} dBTP | loop={is_loop}")


if __name__ == "__main__":
    main()
