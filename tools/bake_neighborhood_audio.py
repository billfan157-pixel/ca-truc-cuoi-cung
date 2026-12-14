#!/usr/bin/env python3
"""An Sinh Surrounding Neighborhood — 48 kHz Spatial Urban Night Ambience Loops (DEC-WORLD-09).

Synthesizes 2 seamless 24-second 48 kHz mono 16-bit PCM ambient loops (100% original pure NumPy,
peak <= -4.5 dBTP, 0 third-party samples, AR03 clean):
  1. Urban_DistantTownNight_R.wav — Layer R (2012 abandoned monsoon night): soft rain pattering on
     distant shophouse tin awnings, wind humming through overhead street wires, faint distant
     provincial road hum, and occasional far-off low dog bark / night cricket pulse.
  2. Urban_HospitalStreetNight_B.wav — Layer B (2005 operational night shift): livelier provincial
     hospital avenue outside the gates with subtle distant passing scooter/car wash on damp tarmac,
     electrical pole transformer hum, and gentle night street breeze.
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
    freqs = np.fft.rfftfreq(len(x), d=1.0 / SR)
    spec = np.fft.rfft(x)
    ratio = np.where(freqs > 1e-6, cutoff_hz / np.maximum(freqs, 1e-6), 1e9)
    gain = 1.0 / np.sqrt(1.0 + np.power(ratio, 2 * order))
    gain[0] = 0.0
    return np.fft.irfft(spec * gain, n=len(x))


def fft_bandpass(x: np.ndarray, low_hz: float, high_hz: float, order: int = 3) -> np.ndarray:
    freqs = np.fft.rfftfreq(len(x), d=1.0 / SR)
    spec = np.fft.rfft(x)
    r_lo = np.where(freqs > 1e-6, low_hz / np.maximum(freqs, 1e-6), 1e9)
    r_hi = freqs / high_hz
    gain = (1.0 / np.sqrt(1.0 + np.power(r_lo, 2 * order))) * (1.0 / np.sqrt(1.0 + np.power(r_hi, 2 * order)))
    gain[0] = 0.0
    return np.fft.irfft(spec * gain, n=len(x))


def seamless_loop(x: np.ndarray, fade_sec: float = 2.0) -> np.ndarray:
    f = int(fade_sec * SR)
    body = x[:N]
    tail = x[N : N + f]
    t = np.linspace(0.0, np.pi * 0.5, f, dtype=np.float64)
    out = body.copy()
    out[:f] = body[:f] * np.sin(t) + tail * np.cos(t)
    return out


def master_and_write(name: str, sig: np.ndarray, target_rms_dbfs: float = -30.5):
    sig = fft_highpass(sig, 24.0, order=2)
    rms = np.sqrt(np.mean(sig * sig) + 1e-12)
    sig = sig * ((10.0 ** (target_rms_dbfs / 20.0)) / rms)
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
    print(f"  [URBAN AUDIO 48kHz] {name}.wav  dur={DUR:.0f}s  peak={peak_db:.1f} dBFS")


def make_distant_town_night_r():
    rng = np.random.default_rng(4201)
    M = N + int(2.0 * SR)
    t = np.arange(M) / SR

    # 1. Soft monsoon rain on distant tin awnings (broadband filtered noise + gentle swell)
    rain_bed = fft_bandpass(rng.standard_normal(M), 420.0, 4800.0, order=2) * (0.34 + 0.08 * np.sin(2 * np.pi * t / 12.0))
    # 2. Overhead street wire wind whistle (subtle slow-drifting narrow band around 290-360Hz)
    wire_mod = 0.5 + 0.5 * np.sin(2 * np.pi * t / 8.0 + 0.6)
    wire_wind = fft_bandpass(rng.standard_normal(M), 260.0, 440.0, order=4) * (0.28 * wire_mod)
    # 3. Very faint distant highway/town rumble (55-180Hz)
    town_rumble = fft_bandpass(rng.standard_normal(M), 48.0, 175.0, order=3) * 0.42
    # 4. Subtle tropical night cricket bed (distant 4.1-4.5kHz rhythmic pulse, very restrained)
    crick_env = np.clip(np.sin(2 * np.pi * 2.2 * t), 0.0, 1.0) ** 3 * (0.4 + 0.6 * np.sin(2 * np.pi * t / 24.0) ** 2)
    crickets = np.sin(2 * np.pi * 4280.0 * t + 0.4 * np.sin(2 * np.pi * 38.0 * t)) * crick_env * 0.025
    # 5. One single far-off passing wet-road vehicle swell around t=11s
    pass_env = np.exp(-((t - 11.2) / 2.6) ** 2)
    far_pass = fft_bandpass(rng.standard_normal(M), 160.0, 950.0, order=2) * pass_env * 0.30

    mix = rain_bed * 0.48 + wire_wind * 0.22 + town_rumble * 0.40 + crickets + far_pass * 0.35
    master_and_write("Urban_DistantTownNight_R", seamless_loop(mix), target_rms_dbfs=-31.5)


def make_hospital_street_night_b():
    rng = np.random.default_rng(4202)
    M = N + int(2.0 * SR)
    t = np.arange(M) / SR

    # 1. Warm provincial evening-to-night street air + subtle utility pole transformer hum (50/100Hz)
    air = fft_bandpass(rng.standard_normal(M), 90.0, 1400.0, order=2) * 0.36
    pole_hum = (0.52 * np.sin(2 * np.pi * 50.0 * t) + 0.26 * np.sin(2 * np.pi * 100.0 * t + 0.3)) * 0.06
    # 2. Two gentle distant passing underbone scooters / cars along South Avenue (t=5.5s & t=16.8s)
    veh = np.zeros(M, dtype=np.float64)
    for center, width, base_f, amp in ((5.4, 2.2, 118.0, 0.22), (16.6, 2.8, 86.0, 0.26)):
        env = np.exp(-((t - center) / width) ** 2)
        doppler = 1.0 - 0.07 * np.tanh((t - center) / 1.4)
        phase = 2 * np.pi * np.cumsum(base_f * doppler) / SR
        engine = (0.55 * np.sin(phase) + 0.32 * np.sin(2 * phase) + 0.14 * np.sin(3 * phase))
        tire = fft_bandpass(rng.standard_normal(M), 220.0, 1150.0, order=2)
        veh += env * amp * (engine * 0.42 + tire * 0.58)
    # 3. Gentle distant street foliage breeze
    breeze = fft_bandpass(rng.standard_normal(M), 350.0, 2600.0, order=2) * (0.16 + 0.08 * np.sin(2 * np.pi * t / 8.0))

    mix = air * 0.44 + pole_hum + veh * 0.55 + breeze * 0.32
    master_and_write("Urban_HospitalStreetNight_B", seamless_loop(mix), target_rms_dbfs=-30.5)


def main():
    print("=== Baking Neighborhood 48 kHz Spatial Ambience Loops (DEC-WORLD-09) ===")
    make_distant_town_night_r()
    make_hospital_street_night_b()
    print("[NEIGHBORHOOD AUDIO COMPLETE]")


if __name__ == "__main__":
    main()
