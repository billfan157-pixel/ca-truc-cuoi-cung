"""AN01 Anchor Activation Cutscene Audio Synthesizer (48 kHz mono PCM 16-bit, <= -4.0 dBTP).

Pure NumPy + Python stdlib procedural sound design following tools/bake_ch01_walkthrough_audio.py
and Core 05 / AU01-AU05 mix discipline (100% original, AR03 clean, zero third-party samples).

Generates 4 bespoke transition cues in Prototype/Assets/CTCC/Art/Resources/CTCC/:
  1. AN01_AirVacuumR2B.wav      (1.75s) - Atmospheric room-pressure drop + gentle 68 Hz AS-05 EEG floor (T03)
  2. AN01_TubeIgnitionB.wav     (2.20s) - Single non-strobe T8 fluorescent starter click + 50/100 Hz ballast bloom (T03)
  3. AN01_BreakerCascadeB2R.wav (2.00s) - Distant north corridor breaker throw -> reception ballast sag -> desk lamp snap (T08 HE05)
  4. AN01_EchoDissolveT10.wav   (2.10s) - Soft B08 perceptual echo harmonic dissolution + distant hollow LOC04 corridor thump (T10)
"""

from __future__ import annotations

import wave
from pathlib import Path
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
OUT_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"
RATE = 48000
MAX_PEAK_DBTP = -4.0
RNG = np.random.default_rng(20261130)


def t_arr(sec: float) -> np.ndarray:
    return np.arange(round(sec * RATE), dtype=np.float64) / RATE


def band_noise(sec: float, low: float, high: float) -> np.ndarray:
    n = round(sec * RATE)
    freqs = np.fft.rfftfreq(n, 1.0 / RATE)
    w = (freqs ** 2 / (freqs ** 2 + low ** 2)) / (1.0 + (freqs / high) ** 4)
    spec = np.fft.rfft(RNG.normal(size=n)) * w
    out = np.fft.irfft(spec, n=n)
    return out / max(1e-6, float(np.std(out)))


def fft_highpass(sig: np.ndarray, cutoff_hz: float, order: int = 2) -> np.ndarray:
    n = len(sig)
    freqs = np.fft.rfftfreq(n, 1.0 / RATE)
    w = (freqs / cutoff_hz) ** (2 * order)
    w = np.sqrt(w / (1.0 + w))
    return np.fft.irfft(np.fft.rfft(sig) * w, n=n)


def fft_convolve(a: np.ndarray, b: np.ndarray) -> np.ndarray:
    n = 1
    target = len(a) + len(b) - 1
    while n < target:
        n <<= 1
    out = np.fft.irfft(np.fft.rfft(a, n) * np.fft.rfft(b, n), n=n)
    return out[: len(a)]


def add_room_tail(sig: np.ndarray, decay: float = 7.5, wet: float = 0.24, ir_sec: float = 0.65) -> np.ndarray:
    t = t_arr(ir_sec)
    ir = band_noise(ir_sec, 180, 2900) * np.exp(-t * decay) * (1.0 - np.exp(-t * 80.0))
    ir /= max(1e-6, float(np.linalg.norm(ir)))
    conv = fft_convolve(sig, ir)
    return sig * (1.0 - wet * 0.35) + conv * wet


def measure_true_peak_db(sig: np.ndarray) -> float:
    n = len(sig)
    spec = np.fft.rfft(sig)
    os_n = n * 4
    os_spec = np.zeros(os_n // 2 + 1, dtype=np.complex128)
    os_spec[: len(spec)] = spec * 4.0
    upsampled = np.fft.irfft(os_spec, n=os_n)
    pk = float(np.max(np.abs(upsampled)))
    return 20.0 * float(np.log10(max(pk, 1e-9)))


def write_master(path: Path, sig: np.ndarray, target_rms_db: float) -> None:
    sig = fft_highpass(sig - float(np.mean(sig)), 32.0, order=2)
    fi = min(int(0.008 * RATE), len(sig) // 10)
    fo = min(int(0.045 * RATE), len(sig) // 5)
    if fi > 1:
        sig[:fi] *= np.linspace(0.0, 1.0, fi)
    if fo > 1:
        sig[-fo:] *= np.linspace(1.0, 0.0, fo)

    rms = float(np.sqrt(np.mean(sig * sig)))
    cur_rms_db = 20.0 * float(np.log10(max(rms, 1e-9)))
    sig = sig * (10.0 ** ((target_rms_db - cur_rms_db) / 20.0))

    tp_db = measure_true_peak_db(sig)
    if tp_db > MAX_PEAK_DBTP:
        sig *= 10.0 ** ((MAX_PEAK_DBTP - tp_db) / 20.0)
        tp_db = measure_true_peak_db(sig)

    sig = np.clip(sig, -0.98, 0.98)
    pcm = np.round(sig * 32767.0).astype("<i2")
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(RATE)
        wf.writeframes(pcm.tobytes())
    final_rms_db = 20.0 * float(np.log10(max(float(np.sqrt(np.mean((pcm / 32768.0) ** 2))), 1e-9)))
    print(f"Wrote {path.name}: {len(pcm)/RATE:.2f}s | RMS {final_rms_db:.2f} dBFS | TP {tp_db:.2f} dBTP")


def make_air_vacuum_r2b() -> np.ndarray:
    """T03 pre-threshold compression: room air pressure seals inward + gentle 68 Hz AS-05 EEG undertone."""
    sec = 1.75
    t = t_arr(sec)

    # Smooth pressure-seal envelope swelling to t=1.35s then cutting cleanly into the 220ms vacuum
    rise = np.clip(t / 1.25, 0.0, 1.0) ** 1.45
    cut = np.where(t < 1.38, 1.0, np.exp(-(t - 1.38) * 18.0))
    env = rise * cut

    # Subtle physiological 68 Hz AS-05 EEG resonant floor (warm, never ear-piercing)
    mod = 0.88 + 0.12 * np.sin(2.0 * np.pi * 0.85 * t)
    eeg = (
        np.sin(2.0 * np.pi * 68.0 * t) * 0.56
        + np.sin(2.0 * np.pi * 136.0 * t + 0.4) * 0.18
        + np.sin(2.0 * np.pi * 102.0 * t + 1.1) * 0.09
    ) * mod * env

    # Sweeping downward enclosed-room air draw (low-mid filtered noise crossfading into low bass)
    n_mid = band_noise(sec, 160.0, 620.0) * (1.0 - 0.65 * rise) * 0.24
    n_low = band_noise(sec, 48.0, 185.0) * (0.35 + 0.65 * rise) * 0.42
    air = (n_mid + n_low) * env

    # Tiny dry paper-air hush right as the page crests at t=1.12s
    crest = np.exp(-((t - 1.12) / 0.14) ** 2) * band_noise(sec, 500.0, 1950.0) * 0.10

    sig = eeg + air + crest
    return add_room_tail(sig, decay=11.0, wet=0.14, ir_sec=0.45)


def make_tube_ignition_b() -> np.ndarray:
    """T03 single non-strobe T8 fluorescent ignition (50 Hz VN mains) + secondary distant hall starter tick."""
    sec = 2.20
    t = t_arr(sec)
    sig = np.zeros_like(t)

    # 1. Crisp bimetallic starter relay click at t=0.025s (reception overhead T8)
    dt1 = np.maximum(0.0, t - 0.025)
    m1 = t >= 0.025
    click1 = (
        np.sin(2.0 * np.pi * 1680.0 * dt1) * np.exp(-dt1 * 185.0) * 0.55
        + np.sin(2.0 * np.pi * 3420.0 * dt1) * np.exp(-dt1 * 260.0) * 0.34
        + band_noise(sec, 1200.0, 4800.0) * np.exp(-dt1 * 165.0) * 0.48
    ) * m1
    sig += click1

    # 2. Monotonic magnetic ballast surge & 50/100 Hz laminated-core hum rising cleanly from t=0.05s
    dt_hum = np.maximum(0.0, t - 0.045)
    m_hum = t >= 0.045
    attack = (1.0 - np.exp(-dt_hum * 5.8)) * m_hum
    surge = 1.0 + 0.52 * np.exp(-dt_hum * 4.2)  # initial cold-choke surge settling into steady hum
    tail_fade = np.where(t < 1.35, 1.0, np.exp(-(t - 1.35) * 1.95))
    hum = (
        np.sin(2.0 * np.pi * 50.0 * t) * 0.22
        + np.sin(2.0 * np.pi * 100.0 * t + 0.25) * 0.48
        + np.sin(2.0 * np.pi * 200.0 * t + 0.7) * 0.18
        + np.sin(2.0 * np.pi * 300.0 * t + 1.3) * 0.09
        + np.sin(2.0 * np.pi * 500.0 * t) * 0.045
    ) * attack * surge * tail_fade
    # Subtle glass-tube ionized gas hiss settling down
    tube_gas = band_noise(sec, 1600.0, 5200.0) * np.exp(-dt_hum * 3.8) * m_hum * 0.08
    sig += hum + tube_gas

    # 3. Secondary softer distant waiting-hall T8 starter click at t=0.31s (spatial depth cascade)
    dt2 = np.maximum(0.0, t - 0.31)
    m2 = t >= 0.31
    click2 = (
        np.sin(2.0 * np.pi * 1380.0 * dt2) * np.exp(-dt2 * 160.0) * 0.22
        + band_noise(sec, 900.0, 2900.0) * np.exp(-dt2 * 140.0) * 0.20
    ) * m2
    sig += click2

    return add_room_tail(sig, decay=6.8, wet=0.28, ir_sec=0.70)


def make_breaker_cascade_b2r() -> np.ndarray:
    """T08 (HE05) reverse power failure: distant corridor breaker -> reception ballast sag -> desk lamp snap."""
    sec = 2.00
    t = t_arr(sec)
    sig = np.zeros_like(t)

    # 1. t=0.03s: Heavy north-corridor breaker throw (low structural thump + steel latch)
    dt1 = np.maximum(0.0, t - 0.03)
    m1 = t >= 0.03
    breaker = (
        np.sin(2.0 * np.pi * (78.0 - 24.0 * np.minimum(1.0, dt1 * 6.0)) * dt1) * np.exp(-dt1 * 18.0) * 0.78
        + np.sin(2.0 * np.pi * 310.0 * dt1) * np.exp(-dt1 * 55.0) * 0.32
        + band_noise(sec, 650.0, 2600.0) * np.exp(-dt1 * 88.0) * 0.44
    ) * m1
    sig += add_room_tail(breaker, decay=5.5, wet=0.38, ir_sec=0.80)

    # 2. t=0.36..0.72s: Reception overhead T8 ballast dying sag (100 Hz -> 56 Hz downward pitch glide)
    dt2 = np.maximum(0.0, t - 0.36)
    m2 = (t >= 0.36) & (t < 0.78)
    u2 = np.clip(dt2 / 0.36, 0.0, 1.0)
    inst_freq = 100.0 - 44.0 * (u2 ** 1.35)
    phase = 2.0 * np.pi * np.cumsum(inst_freq) / RATE
    sag_env = np.sin(np.clip(dt2 / 0.04, 0.0, 1.0) * np.pi * 0.5) * np.exp(-dt2 * 5.2) * m2
    sag = (
        np.sin(phase) * 0.44
        + np.sin(phase * 2.0 + 0.5) * 0.22
        + np.sin(phase * 3.0 + 1.1) * 0.10
        + band_noise(sec, 280.0, 1400.0) * 0.14
    ) * sag_env
    sig += sag

    # 3. t=0.70s: Close-mic tactile desk-lamp rocker switch snap off
    dt3 = np.maximum(0.0, t - 0.70)
    m3 = t >= 0.70
    lamp_snap = (
        np.sin(2.0 * np.pi * 1950.0 * dt3) * np.exp(-dt3 * 220.0) * 0.48
        + np.sin(2.0 * np.pi * 3800.0 * dt3) * np.exp(-dt3 * 310.0) * 0.28
        + band_noise(sec, 1400.0, 5600.0) * np.exp(-dt3 * 210.0) * 0.40
    ) * m3
    sig += lamp_snap

    # 4. t=0.74..1.75s: Deep receding dark-room sub-resonance (settling into pre-rain quiet pocket)
    dt4 = np.maximum(0.0, t - 0.74)
    m4 = t >= 0.74
    sub_drop = np.sin(2.0 * np.pi * (56.0 - 12.0 * np.minimum(1.0, dt4 / 0.8)) * dt4) * np.exp(-dt4 * 2.6) * 0.28 * m4
    sig += sub_drop

    return add_room_tail(sig, decay=8.5, wet=0.16, ir_sec=0.55)


def make_echo_dissolve_t10() -> np.ndarray:
    """T10 B08->CH02: subtle perceptual echo harmonic fade + one distant hollow corridor resonance toward LOC04."""
    sec = 2.10
    t = t_arr(sec)

    # 1. t=0.00..1.35s: Glass/paper perceptual resonance withdrawing gently downward into the ledger
    env1 = np.sin(np.clip(t / 0.22, 0.0, 1.0) * np.pi * 0.5) * np.exp(-np.maximum(0.0, t - 0.25) * 2.35)
    # Soft open-fifth clinical glass resonance (D4 293.66 Hz + A4 440 Hz, never mimicking Lan's 5-note melody!)
    chime = (
        np.sin(2.0 * np.pi * 293.66 * t) * 0.22
        + np.sin(2.0 * np.pi * 440.0 * t + 0.6) * 0.14 * np.exp(-t * 1.4)
        + np.sin(2.0 * np.pi * 146.83 * t + 0.2) * 0.24
    ) * env1
    whisper_air = band_noise(sec, 420.0, 1800.0) * env1 * 0.18
    part1 = add_room_tail(chime + whisper_air, decay=6.2, wet=0.30, ir_sec=0.65)

    # 2. t=1.28..2.05s: Single distant hollow acoustic thump from north LOC04 direction (NO keys, NO slippers!)
    dt2 = np.maximum(0.0, t - 1.28)
    m2 = t >= 1.28
    distant = (
        np.sin(2.0 * np.pi * 112.0 * dt2) * np.exp(-dt2 * 14.0) * 0.36
        + np.sin(2.0 * np.pi * 218.0 * dt2) * np.exp(-dt2 * 22.0) * 0.18
        + band_noise(sec, 140.0, 620.0) * np.exp(-dt2 * 16.0) * 0.24
    ) * m2
    part2 = add_room_tail(distant, decay=3.8, wet=0.52, ir_sec=0.85)

    return part1 + part2


def main() -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    write_master(OUT_DIR / "AN01_AirVacuumR2B.wav", make_air_vacuum_r2b(), target_rms_db=-21.0)
    write_master(OUT_DIR / "AN01_TubeIgnitionB.wav", make_tube_ignition_b(), target_rms_db=-18.5)
    write_master(OUT_DIR / "AN01_BreakerCascadeB2R.wav", make_breaker_cascade_b2r(), target_rms_db=-16.8)
    write_master(OUT_DIR / "AN01_EchoDissolveT10.wav", make_echo_dissolve_t10(), target_rms_db=-20.5)
    print("AN01 anchor audio synthesis complete.")


if __name__ == "__main__":
    main()
