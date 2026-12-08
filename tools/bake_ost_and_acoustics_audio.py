"""CTCC DEC-V43-AUDIO-UX-ID-01 — Minimal Vietnamese OST & Off-Screen Acoustic Horror 48 kHz Synthesis.

100% original physical-modeling DSP synthesis via NumPy (zero third-party samples,
100% compliant with AR03 and DEC-VO-01: zero human voice / zero Minh monologue VO).
All 8 outputs are 48,000 Hz 16-bit PCM mono WAV, DC-removed, peak-limited <= -4.0 dBTP,
written directly to Prototype/Assets/CTCC/Art/Resources/CTCC/.

Stems:
  1. CTCC_OST_AnSinhSolitude.wav       (24.0s seamless loop — sparse Vietnamese pentatonic felt-piano solitude)
  2. CTCC_OST_FirewallDissonance.wav   (20.0s seamless loop — cold institutional glass/cello micro-tension)
  3. CTCC_OST_MemoryReprise.wav        (20.0s seamless loop — tender Lan 5-note motif reprise for stillness & finale)
  4. CTCC_Acoustic_NextRoomChair.wav   ( 2.6s one-shot     — muffled wooden chair drag behind plaster wall)
  5. CTCC_Acoustic_NextRoomTap.wav     ( 2.2s one-shot     — three hesitant knuckle taps from adjoining room)
  6. CTCC_Acoustic_DistantWheelRoll.wav( 3.2s one-shot     — brief rusted gurney caster rolling unseen then stopping)
  7. CTCC_Acoustic_CeilingFootstep.wav ( 3.0s one-shot     — three slow muffled footsteps on concrete slab above)
  8. CTCC_Acoustic_PipeResonanceB1.wav ( 2.8s one-shot     — hollow cast-iron B1 water/solvent pipe resonance)
"""
from __future__ import annotations

import math
import wave
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
RES_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"
SR = 48000
MAX_PEAK = 10.0 ** (-4.0 / 20.0)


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


def _diffuse_reverb(sig: np.ndarray, rt60_s: float, lp_hz: float, seed: int, wet_gain: float = 0.36) -> np.ndarray:
    rng = _rng(seed)
    ir_len = int(rt60_s * SR)
    t = np.arange(ir_len, dtype=np.float64) / SR
    ir = rng.normal(0.0, 1.0, ir_len) * np.exp(-6.91 * t / max(0.12, rt60_s))
    ir = _butter(ir, "lowpass", lp_hz, 2)
    ir = _butter(ir, "highpass", 65.0, 2)
    # Early reflections typical of a concrete Vietnamese hospital corridor/ward
    for d_ms, g in [(14.0, 0.32), (29.0, 0.24), (47.0, 0.18), (73.0, 0.12)]:
        idx = int(d_ms * 0.001 * SR)
        if idx < ir_len:
            ir[idx] += g
    n_fft = 1 << int(math.ceil(math.log2(len(sig) + ir_len)))
    wet = np.fft.irfft(np.fft.rfft(sig, n_fft) * np.fft.rfft(ir, n_fft), n_fft)[:len(sig)]
    wet /= max(1e-6, np.sqrt(np.mean(ir * ir)) * 18.0)
    return sig + wet * wet_gain


def _seamless_loop(sig: np.ndarray, target_len: int, fade_s: float = 2.0) -> np.ndarray:
    fade_n = int(fade_s * SR)
    assert len(sig) >= target_len + fade_n
    body = sig[:target_len].copy()
    tail = sig[target_len:target_len + fade_n]
    # Equal-power crossfade tail seamlessly into beginning of loop
    w = np.linspace(0.0, 1.0, fade_n, dtype=np.float64)
    fade_in = np.sin(0.5 * math.pi * w)
    fade_out = np.cos(0.5 * math.pi * w)
    body[:fade_n] = body[:fade_n] * fade_in + tail * fade_out
    return body


def _felt_piano_note(freq: float, dur_s: float, vel: float = 0.65, warm_damp: float = 1.0) -> np.ndarray:
    """Physical-modeling felt-damped upright hospital piano note (warm, slightly aged)."""
    n = int(dur_s * SR)
    t = np.arange(n, dtype=np.float64) / SR
    out = np.zeros(n, dtype=np.float64)
    # Slight upright-piano inharmonicity B and warm felt roll-off on upper partials
    inharm = 0.00018
    partials = [
        (1, 1.00, 1.35 * warm_damp),
        (2, 0.42, 1.85 * warm_damp),
        (3, 0.17, 2.60 * warm_damp),
        (4, 0.065, 3.60 * warm_damp),
        (5, 0.025, 4.90 * warm_damp),
    ]
    attack = 1.0 - np.exp(-t / 0.016)
    for k, amp, decay_rate in partials:
        fk = freq * k * math.sqrt(1.0 + inharm * k * k)
        if fk > SR * 0.42:
            continue
        # Subtle twin-string slight detune (vintage hospital upright)
        detune = 1.0 + 0.00045 * (k % 2 * 2 - 1)
        env = attack * np.exp(-t * decay_rate / max(0.8, 3.2 - math.log2(max(freq, 80.0) / 110.0) * 0.35))
        out += amp * env * (0.62 * np.sin(2.0 * math.pi * fk * t) + 0.38 * np.sin(2.0 * math.pi * fk * detune * t + 0.3 * k))
    # Soft felt-hammer thump on attack
    thump_n = min(n, int(0.065 * SR))
    rng = _rng(int(freq * 100))
    thump = _butter(rng.normal(0.0, 1.0, thump_n), "bandpass", (90.0, 420.0), 2)
    thump *= np.exp(-np.arange(thump_n) / (0.012 * SR)) * 0.075
    out[:thump_n] += thump
    return out * vel


def _add_at(buf: np.ndarray, clip: np.ndarray, start_s: float) -> None:
    idx = int(start_s * SR)
    if idx >= len(buf):
        return
    end = min(len(buf), idx + len(clip))
    buf[idx:end] += clip[:end - idx]


def _save_wav(name: str, data: np.ndarray, target_peak_db: float = -4.5) -> tuple[Path, float, float]:
    RES_DIR.mkdir(parents=True, exist_ok=True)
    x = np.asarray(data, dtype=np.float64)
    x = x - np.mean(x)
    # Soft safety tanh ceiling then exact peak normalization
    peak = float(np.max(np.abs(x))) if len(x) else 1.0
    if peak > 1e-9:
        desired = min(MAX_PEAK, 10.0 ** (target_peak_db / 20.0))
        x = x * (desired / peak)
    x = np.clip(x, -MAX_PEAK, MAX_PEAK)
    pcm = np.round(x * 32767.0).astype("<i2")
    out_path = RES_DIR / name
    with wave.open(str(out_path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    rms_db = 20.0 * math.log10(max(1e-9, float(np.sqrt(np.mean(x * x)))))
    peak_db = 20.0 * math.log10(max(1e-9, float(np.max(np.abs(x)))))
    return out_path, peak_db, rms_db


def bake_ost_solitude() -> np.ndarray:
    """24.0s seamless loop: sparse Vietnamese Oan/Nam pentatonic felt-piano solitude (D3-F3-G3-A3-C4-D4)."""
    loop_s = 24.0
    fade_s = 2.5
    total_n = int((loop_s + fade_s) * SR)
    t = np.arange(total_n, dtype=np.float64) / SR
    buf = np.zeros(total_n, dtype=np.float64)

    # Whisper-quiet wooden resonance pad in D2 + A2 (barely audible breath beneath silence)
    lfo1 = 0.55 + 0.45 * np.sin(2.0 * math.pi * t / 12.0)
    lfo2 = 0.50 + 0.50 * np.cos(2.0 * math.pi * t / 8.0 + 0.7)
    pad = (
        0.048 * lfo1 * np.sin(2.0 * math.pi * 73.42 * t)
        + 0.032 * lfo2 * np.sin(2.0 * math.pi * 110.00 * t + 0.4)
        + 0.018 * lfo1 * np.sin(2.0 * math.pi * 146.83 * t + 1.1)
    )
    buf += pad

    # Sparse felt-piano motif fragments with generous silences (echoing Lan's 5-note motif)
    notes = [
        (1.2, 293.66, 4.6, 0.44),   # D4
        (3.8, 349.23, 4.4, 0.36),   # F4
        (6.4, 220.00, 5.2, 0.40),   # A3
        (11.6, 261.63, 4.2, 0.34),  # C4
        (13.9, 196.00, 4.8, 0.38),  # G3
        (17.8, 146.83, 5.6, 0.42),  # D3
        (19.6, 293.66, 4.8, 0.28),  # D4 ghost echo
    ]
    for start_s, f, dur, vel in notes:
        _add_at(buf, _felt_piano_note(f, dur, vel, warm_damp=0.92), start_s)

    buf = _diffuse_reverb(buf, rt60_s=2.4, lp_hz=2100.0, seed=4301, wet_gain=0.48)
    buf = _butter(buf, "bandpass", (55.0, 2600.0), 2)
    return _seamless_loop(buf, int(loop_s * SR), fade_s=fade_s)


def bake_ost_firewall_dissonance() -> np.ndarray:
    """20.0s seamless loop: cold institutional Layer B / D_zone glass-harmonica & muted cello micro-tension."""
    loop_s = 20.0
    fade_s = 2.4
    total_n = int((loop_s + fade_s) * SR)
    t = np.arange(total_n, dtype=np.float64) / SR
    rng = _rng(4302)

    # Slow breathing envelopes synced to loop period so loop seam stays invisible
    swell_a = 0.52 + 0.48 * np.sin(2.0 * math.pi * t / 10.0)
    swell_b = 0.45 + 0.55 * np.sin(2.0 * math.pi * t / 6.6667 + 1.4)

    # Low bowed cello D2 + Eb2 semitone friction (quiet institutional dread)
    cello = (
        0.16 * swell_a * np.sin(2.0 * math.pi * 73.42 * t)
        + 0.08 * swell_b * np.sin(2.0 * math.pi * 77.78 * t + 0.5)
        + 0.06 * swell_a * np.sin(2.0 * math.pi * 146.83 * t)
    )
    # Cold glass-harmonica upper beating pair (F#4=369.99 Hz vs G4=392.00 Hz, ultra-gentle)
    glass = (
        0.042 * swell_b * np.sin(2.0 * math.pi * 369.99 * t)
        + 0.036 * (1.0 - 0.5 * swell_a) * np.sin(2.0 * math.pi * 392.00 * t + 0.9)
        + 0.015 * swell_a * np.sin(2.0 * math.pi * 587.33 * t)
    )
    # Faint filtered institutional air texture
    air = _butter(rng.normal(0.0, 1.0, total_n), "bandpass", (240.0, 920.0), 2) * 0.035 * (0.6 + 0.4 * swell_b)

    buf = cello + glass + air
    buf = _diffuse_reverb(buf, rt60_s=2.6, lp_hz=1850.0, seed=4303, wet_gain=0.44)
    buf = _butter(buf, "bandpass", (48.0, 2200.0), 2)
    return _seamless_loop(buf, int(loop_s * SR), fade_s=fade_s)


def bake_ost_memory_reprise() -> np.ndarray:
    """20.0s seamless loop: fragile Lan 5-note Vietnamese pentatonic motif reprise for stillness & CH05 finale."""
    loop_s = 20.0
    fade_s = 2.4
    total_n = int((loop_s + fade_s) * SR)
    t = np.arange(total_n, dtype=np.float64) / SR
    buf = np.zeros(total_n, dtype=np.float64)

    # Warm vintage tape-drifted fifth harmony (D3 + A3 + F3)
    flutter = 1.0 + 0.0014 * np.sin(2.0 * math.pi * 1.15 * t)
    warm_env = 0.62 + 0.38 * np.sin(2.0 * math.pi * t / 10.0 - 0.5)
    pad = (
        0.062 * warm_env * np.sin(2.0 * math.pi * 146.83 * flutter * t)
        + 0.045 * warm_env * np.sin(2.0 * math.pi * 220.00 * flutter * t + 0.3)
        + 0.028 * (1.0 - 0.35 * warm_env) * np.sin(2.0 * math.pi * 174.61 * flutter * t + 0.9)
    )
    buf += pad

    # Lan's 5-note Vietnamese pentatonic signature phrase: D4 - F4 - G4 - A4 - F4 -> D4
    melody = [
        (0.9, 293.66, 3.8, 0.46),   # D4 (1)
        (2.5, 349.23, 3.6, 0.42),   # F4 (2)
        (4.2, 392.00, 3.8, 0.44),   # G4 (3)
        (6.0, 440.00, 4.6, 0.48),   # A4 (4)
        (8.6, 349.23, 4.2, 0.38),   # F4 (5)
        (10.8, 293.66, 5.2, 0.42),  # D4 resolve
        (14.8, 220.00, 4.4, 0.32),  # A3 tender sigh
        (16.6, 261.63, 4.0, 0.28),  # C4 suspension
    ]
    for start_s, f, dur, vel in melody:
        _add_at(buf, _felt_piano_note(f, dur, vel, warm_damp=0.82), start_s)

    buf = _diffuse_reverb(buf, rt60_s=2.8, lp_hz=2350.0, seed=4304, wet_gain=0.52)
    buf = _butter(buf, "bandpass", (60.0, 2900.0), 2)
    return _seamless_loop(buf, int(loop_s * SR), fade_s=fade_s)


def bake_next_room_chair() -> np.ndarray:
    """2.6s one-shot: muffled wooden chair leg dragged slowly behind plaster wall."""
    dur_s = 2.6
    n = int(dur_s * SR)
    t = np.arange(n, dtype=np.float64) / SR
    rng = _rng(4305)
    sig = np.zeros(n, dtype=np.float64)

    # Two slow stick-slip scrapes (0.25..1.15s, then brief stop, then 1.38..1.85s settle)
    for t0, t1, f_base, amp in [(0.24, 1.12, 168.0, 0.85), (1.36, 1.84, 152.0, 0.58)]:
        mask = (t >= t0) & (t <= t1)
        lt = (t[mask] - t0) / (t1 - t0)
        env = np.sin(math.pi * lt) ** 0.75
        # Stick-slip micro-chatter around 18-26 Hz modulating wood body resonances
        chatter = 0.55 + 0.45 * np.sin(2.0 * math.pi * (21.0 + 5.0 * lt) * (t[mask] - t0))
        grit = _butter(rng.normal(0.0, 1.0, int(np.sum(mask))), "bandpass", (130.0, 780.0), 2)
        modal = (
            0.52 * np.sin(2.0 * math.pi * (f_base + 14.0 * lt) * (t[mask] - t0))
            + 0.34 * np.sin(2.0 * math.pi * (f_base * 1.88) * (t[mask] - t0) + 0.6)
            + 0.22 * np.sin(2.0 * math.pi * (f_base * 2.74) * (t[mask] - t0) + 1.2)
        )
        sig[mask] += env * chatter * (0.48 * modal + 0.82 * grit) * amp

    # Soft final wooden leg thud at 1.88s
    thud_idx = int(1.88 * SR)
    thud_len = int(0.14 * SR)
    th_t = np.arange(thud_len, dtype=np.float64) / SR
    thud = np.exp(-th_t / 0.028) * (np.sin(2.0 * math.pi * 112.0 * th_t) + 0.5 * np.sin(2.0 * math.pi * 185.0 * th_t))
    sig[thud_idx:thud_idx + thud_len] += thud * 0.45

    sig = _diffuse_reverb(sig, rt60_s=0.65, lp_hz=920.0, seed=4306, wet_gain=0.35)
    # Wall-transmission muffled coloration (sounds genuinely next door!)
    sig = _butter(sig, "bandpass", (75.0, 980.0), 3)
    fade_out = np.linspace(1.0, 0.0, int(0.25 * SR))
    sig[-len(fade_out):] *= fade_out
    return sig


def bake_next_room_tap() -> np.ndarray:
    """2.2s one-shot: three hesitant knuckle/fingernail taps on glass/plaster from next room."""
    dur_s = 2.2
    n = int(dur_s * SR)
    rng = _rng(4307)
    sig = np.zeros(n, dtype=np.float64)

    for tap_s, f_body, f_ring, amp in [(0.18, 290.0, 740.0, 0.72), (0.60, 305.0, 765.0, 0.88), (1.26, 280.0, 710.0, 0.64)]:
        idx = int(tap_s * SR)
        klen = int(0.18 * SR)
        kt = np.arange(klen, dtype=np.float64) / SR
        click = _butter(rng.normal(0.0, 1.0, klen), "bandpass", (320.0, 1650.0), 2) * np.exp(-kt / 0.009)
        body = (
            np.sin(2.0 * math.pi * f_body * kt) * np.exp(-kt / 0.026)
            + 0.48 * np.sin(2.0 * math.pi * f_ring * kt + 0.4) * np.exp(-kt / 0.017)
        )
        sig[idx:idx + klen] += (body * 0.85 + click * 0.65) * amp

    sig = _diffuse_reverb(sig, rt60_s=0.72, lp_hz=1400.0, seed=4308, wet_gain=0.38)
    sig = _butter(sig, "bandpass", (110.0, 1750.0), 2)
    fade_out = np.linspace(1.0, 0.0, int(0.20 * SR))
    sig[-len(fade_out):] *= fade_out
    return sig


def bake_distant_wheel_roll() -> np.ndarray:
    """3.2s one-shot: brief rusted steel gurney caster rolling unseen then halting abruptly."""
    dur_s = 3.2
    n = int(dur_s * SR)
    t = np.arange(n, dtype=np.float64) / SR
    rng = _rng(4309)
    sig = np.zeros(n, dtype=np.float64)

    # Roll from 0.20s to 2.25s with periodic tile-joint clicks and high rusted axle squeak
    mask = (t >= 0.20) & (t <= 2.25)
    lt = t[mask] - 0.20
    dur = 2.05
    env = np.sin(math.pi * (lt / dur)) ** 0.55
    # Low wheel rumble across terrazzo seams
    rumble = _butter(rng.normal(0.0, 1.0, len(lt)), "bandpass", (65.0, 380.0), 2)
    # Periodic terrazzo tile seam bumps (every ~0.34s)
    seams = 1.0 + 0.55 * (np.maximum(0.0, np.cos(2.0 * math.pi * lt / 0.34)) ** 10.0)
    # Faint rusted caster squeak (FM-modulated around 1480 -> 1320 Hz as wheel slows)
    squeak_f = 1480.0 - 165.0 * (lt / dur) + 32.0 * np.sin(2.0 * math.pi * 2.9 * lt)
    squeak_phase = np.cumsum(2.0 * math.pi * squeak_f / SR)
    squeak_pulse = np.maximum(0.0, np.sin(2.0 * math.pi * 2.9 * lt)) ** 2.2
    squeak = np.sin(squeak_phase) * squeak_pulse * 0.22
    sig[mask] += env * (rumble * seams * 0.85 + squeak)

    # Abrupt metallic caster stop click at 2.24s
    stop_idx = int(2.24 * SR)
    slen = int(0.16 * SR)
    st = np.arange(slen, dtype=np.float64) / SR
    stop_click = (
        np.sin(2.0 * math.pi * 420.0 * st) * np.exp(-st / 0.022)
        + 0.45 * np.sin(2.0 * math.pi * 980.0 * st) * np.exp(-st / 0.014)
    )
    sig[stop_idx:stop_idx + slen] += stop_click * 0.32

    sig = _diffuse_reverb(sig, rt60_s=1.15, lp_hz=1900.0, seed=4310, wet_gain=0.46)
    sig = _butter(sig, "bandpass", (60.0, 2100.0), 2)
    fade_out = np.linspace(1.0, 0.0, int(0.28 * SR))
    sig[-len(fade_out):] *= fade_out
    return sig


def bake_ceiling_footstep() -> np.ndarray:
    """3.0s one-shot: three slow muffled footsteps walking on concrete slab directly overhead."""
    dur_s = 3.0
    n = int(dur_s * SR)
    rng = _rng(4311)
    sig = np.zeros(n, dtype=np.float64)

    for step_s, amp, f0 in [(0.22, 0.85, 76.0), (1.08, 0.92, 72.0), (1.96, 0.78, 79.0)]:
        idx = int(step_s * SR)
        slen = int(0.32 * SR)
        st = np.arange(slen, dtype=np.float64) / SR
        # Heel-strike low concrete structural boom + slight sole settle 85 ms later
        heel = (
            np.sin(2.0 * math.pi * f0 * st) * np.exp(-st / 0.048)
            + 0.55 * np.sin(2.0 * math.pi * (f0 * 1.68) * st) * np.exp(-st / 0.028)
        )
        grit = _butter(rng.normal(0.0, 1.0, slen), "bandpass", (55.0, 280.0), 2) * np.exp(-st / 0.055)
        sig[idx:idx + slen] += (heel * 0.78 + grit * 0.65) * amp
        toe_idx = idx + int(0.095 * SR)
        tlen = int(0.18 * SR)
        tt = np.arange(tlen, dtype=np.float64) / SR
        toe = np.sin(2.0 * math.pi * (f0 * 1.15) * tt) * np.exp(-tt / 0.032)
        sig[toe_idx:toe_idx + tlen] += toe * amp * 0.34

    sig = _diffuse_reverb(sig, rt60_s=0.75, lp_hz=420.0, seed=4312, wet_gain=0.35)
    sig = _butter(sig, "bandpass", (42.0, 360.0), 3)
    fade_out = np.linspace(1.0, 0.0, int(0.24 * SR))
    sig[-len(fade_out):] *= fade_out
    return sig


def bake_pipe_resonance_b1() -> np.ndarray:
    """2.8s one-shot: deep hollow cast-iron water/solvent pipe resonance in B1 basement."""
    dur_s = 2.8
    n = int(dur_s * SR)
    t = np.arange(n, dtype=np.float64) / SR
    rng = _rng(4313)

    # Water-hammer excitation impulse at 0.16s followed by hollow pipe ringing & receding pressure groan
    idx = int(0.16 * SR)
    lt = np.maximum(0.0, t - 0.16)
    active = (t >= 0.16).astype(np.float64)
    atk = 1.0 - np.exp(-lt / 0.012)
    ring = active * atk * (
        0.58 * np.sin(2.0 * math.pi * 116.0 * lt) * np.exp(-lt / 0.85)
        + 0.36 * np.sin(2.0 * math.pi * 234.5 * lt + 0.5) * np.exp(-lt / 0.62)
        + 0.22 * np.sin(2.0 * math.pi * 356.0 * lt + 1.1) * np.exp(-lt / 0.42)
        + 0.14 * np.sin(2.0 * math.pi * 518.0 * lt + 1.8) * np.exp(-lt / 0.24)
    )
    # Initial metallic knock + hollow air rush inside pipe
    knock_n = int(0.14 * SR)
    kt = np.arange(knock_n, dtype=np.float64) / SR
    knock = _butter(rng.normal(0.0, 1.0, knock_n), "bandpass", (180.0, 1100.0), 2) * np.exp(-kt / 0.018) * 0.72
    sig = ring
    sig[idx:idx + knock_n] += knock

    # Pressure hiss inside pipe 0.45..1.65s
    hiss_env = np.exp(-((t - 0.92) / 0.38) ** 2) * 0.22
    hiss = _butter(rng.normal(0.0, 1.0, n), "bandpass", (210.0, 740.0), 2) * hiss_env
    sig += hiss

    sig = _diffuse_reverb(sig, rt60_s=1.35, lp_hz=1450.0, seed=4314, wet_gain=0.52)
    sig = _butter(sig, "bandpass", (55.0, 1650.0), 2)
    fade_out = np.linspace(1.0, 0.0, int(0.28 * SR))
    sig[-len(fade_out):] *= fade_out
    return sig


def main() -> None:
    jobs = [
        ("CTCC_OST_AnSinhSolitude.wav", bake_ost_solitude, -5.8),
        ("CTCC_OST_FirewallDissonance.wav", bake_ost_firewall_dissonance, -5.6),
        ("CTCC_OST_MemoryReprise.wav", bake_ost_memory_reprise, -5.4),
        ("CTCC_Acoustic_NextRoomChair.wav", bake_next_room_chair, -5.0),
        ("CTCC_Acoustic_NextRoomTap.wav", bake_next_room_tap, -4.8),
        ("CTCC_Acoustic_DistantWheelRoll.wav", bake_distant_wheel_roll, -4.8),
        ("CTCC_Acoustic_CeilingFootstep.wav", bake_ceiling_footstep, -4.6),
        ("CTCC_Acoustic_PipeResonanceB1.wav", bake_pipe_resonance_b1, -4.6),
    ]
    print(f"Baking {len(jobs)} DEC-V43-AUDIO-UX-ID-01 48 kHz WAV stems into {RES_DIR}...")
    for name, fn, peak_db in jobs:
        sig = fn()
        out_path, pk, rms = _save_wav(name, sig, target_peak_db=peak_db)
        dur = len(sig) / SR
        print(f"  [OK] {out_path.name:36s} dur={dur:5.2f}s peak={pk:6.2f} dBFS rms={rms:6.2f} dBFS")
    print("Done.")


if __name__ == "__main__":
    main()
