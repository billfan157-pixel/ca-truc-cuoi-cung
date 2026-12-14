"""CTCC Chapter 1 AAA Spatial Horror Audio Synthesis & 48 kHz Mastering Pipeline.

100% original physical-modeling DSP synthesis via NumPy & SciPy (zero external or
copyrighted samples — fully compliant with AR03 and DEC-VO-01: zero Minh monologue VO).
All outputs are 48,000 Hz 16-bit PCM WAV, DC-removed, peak-limited <= -3.5 dBTP.

Generates / upgrades:
  A. Upgrades all legacy <48 kHz WAVs in Prototype/Assets/CTCC/Art/Audio/ and
     Prototype/Assets/CTCC/Art/Resources/CTCC/ to crisp 48 kHz mastered stems
     (upgrading key gameplay cues with richer physical modeling & harmonic air).
  B. 4x round-robin multi-material 48 kHz footsteps (24 WAVs + 3 cloth rustles):
     AsphaltWet, ConcreteDry, Terrazzo, CorridorTile, MetalGrate, LeavesWet.
  C. Tactile world interaction & horror atmosphere 48 kHz cues:
     CH01_FlashlightClick, CH01_BakeliteSwitch, CH01_SwitchDeadBuzz,
     CH01_FaucetSputter, CH01_LockedRattle, CH01_GlassKnock, CH01_FanPullChain,
     CH01_MotorbikeSwitch, CH01_DoorCreakLoop, CH01_DrawerSlideLoop,
     CH01_RainOnWindowLoop, CH01_BuildingCreak_1..3, CH01_ThunderRoll_1..2.
"""
from __future__ import annotations

import math
import wave
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
AUDIO_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Audio"
RES_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"
SR = 48000
MAX_PEAK = 10.0 ** (-3.6 / 20.0)  # -3.6 dBTP ceiling


def _rng(seed: int) -> np.random.Generator:
    return np.random.default_rng(seed)


def _butter(data: np.ndarray, kind: str, cutoff, order: int = 3) -> np.ndarray:
    """Zero-phase FFT Butterworth magnitude filter in pure NumPy (clean linear phase, zero ringing!)."""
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
    else:  # bandpass
        f_lo, f_hi = float(cutoff[0]), float(cutoff[1])
        hp = 1.0 / np.sqrt(1.0 + (f_lo / np.maximum(freqs, 1e-6)) ** p)
        hp[0] = 0.0
        lp = 1.0 / np.sqrt(1.0 + (freqs / max(f_hi, f_lo + 10.0)) ** p)
        h = hp * lp
    return np.fft.irfft(spec * h, n=n)


def _peak_eq(data: np.ndarray, freq: float, q: float, gain_db: float) -> np.ndarray:
    """Zero-phase parametric bell EQ in pure NumPy frequency domain."""
    n = len(data)
    if n < 8 or abs(gain_db) < 1e-3:
        return data.copy()
    freqs = np.fft.rfftfreq(n, d=1.0 / SR)
    spec = np.fft.rfft(data)
    bw = freq / max(q, 0.25)
    bell = np.exp(-0.5 * ((freqs - freq) / max(bw * 0.65, 1.0)) ** 2)
    gain = 10.0 ** ((gain_db * bell) / 20.0)
    return np.fft.irfft(spec * gain, n=n)


def _read_wav(path: Path) -> tuple[int, np.ndarray]:
    with wave.open(str(path), "rb") as wf:
        sr = wf.getframerate()
        ch = wf.getnchannels()
        sw = wf.getsampwidth()
        frames = wf.readframes(wf.getnframes())
    if sw == 2:
        x = np.frombuffer(frames, dtype=np.int16).astype(np.float64) / 32768.0
    elif sw == 4:
        x = np.frombuffer(frames, dtype=np.int32).astype(np.float64) / 2147483648.0
    else:
        raise ValueError(f"Unsupported sample width {sw} in {path}")
    if ch > 1:
        x = x.reshape(-1, ch)
    return sr, x


def _resample_fft(x: np.ndarray, src_sr: int, dst_sr: int) -> np.ndarray:
    """Exact band-limited Fourier resampling (zero aliasing, preserves crisp transients!)."""
    n_in = len(x)
    n_out = max(1, int(round(n_in * dst_sr / float(src_sr))))
    spec_in = np.fft.rfft(x)
    spec_out = np.zeros(n_out // 2 + 1, dtype=np.complex128)
    k = min(len(spec_in), len(spec_out))
    spec_out[:k] = spec_in[:k] * (n_out / float(n_in))
    return np.fft.irfft(spec_out, n=n_out)


def _modal_ring(n: int, freqs: list[float], decays: list[float], amps: list[float],
                rng: np.random.Generator, jitter: float = 0.01) -> np.ndarray:
    t = np.arange(n, dtype=np.float64) / SR
    out = np.zeros(n, dtype=np.float64)
    for f, d, a in zip(freqs, decays, amps):
        f_j = f * (1.0 + rng.uniform(-jitter, jitter))
        ph = rng.uniform(0, 2.0 * math.pi)
        out += a * np.sin(2.0 * math.pi * f_j * t + ph) * np.exp(-t / max(d, 0.002))
    return out


def _early_room(sig: np.ndarray, delays_ms: list[float], gains: list[float], lp_hz: float = 4200.0) -> np.ndarray:
    out = sig.copy()
    wet = np.zeros_like(sig)
    for d_ms, g in zip(delays_ms, gains):
        d = int(d_ms * 0.001 * SR)
        if 0 < d < len(sig):
            wet[d:] += sig[:-d] * g
    if lp_hz < SR * 0.45:
        wet = _butter(wet, "lowpass", lp_hz, 2)
    return out + wet


def _make_seamless_loop(sig: np.ndarray, xfade_sec: float = 0.45) -> np.ndarray:
    xf = min(int(xfade_sec * SR), len(sig) // 4)
    body = sig[:-xf].copy()
    tail = sig[-xf:]
    w = 0.5 - 0.5 * np.cos(np.linspace(0.0, math.pi, xf))
    body[:xf] = body[:xf] * w + tail * (1.0 - w)
    return body


def _write_wav(path: Path, data: np.ndarray, target_db: float = -4.2, stereo: bool = False) -> None:
    arr = np.asarray(data, dtype=np.float64)
    if arr.ndim == 1:
        arr = arr - np.mean(arr)
        # Gentle 25 Hz subsonic DC-block
        arr = _butter(arr, "highpass", 25.0, 2)
        fade_in = min(int(0.0025 * SR), len(arr) // 8)
        fade_out = min(int(0.008 * SR), len(arr) // 6)
        if fade_in > 1:
            arr[:fade_in] *= np.linspace(0.0, 1.0, fade_in)
        if fade_out > 1:
            arr[-fade_out:] *= np.linspace(1.0, 0.0, fade_out)
        peak = float(np.max(np.abs(arr))) + 1e-12
        target_lin = min(MAX_PEAK, 10.0 ** (target_db / 20.0))
        arr = np.tanh((arr / peak) * 1.15) / math.tanh(1.15) * target_lin
        if stereo:
            arr = np.stack([arr, arr], axis=-1)
    else:
        for ch in range(arr.shape[1]):
            arr[:, ch] -= np.mean(arr[:, ch])
            arr[:, ch] = _butter(arr[:, ch], "highpass", 25.0, 2)
        peak = float(np.max(np.abs(arr))) + 1e-12
        target_lin = min(MAX_PEAK, 10.0 ** (target_db / 20.0))
        arr = np.tanh((arr / peak) * 1.12) / math.tanh(1.12) * target_lin

    pcm = np.clip(np.round(arr * 32767.0), -32768, 32767).astype(np.int16)
    path.parent.mkdir(parents=True, exist_ok=True)
    n_ch = 1 if pcm.ndim == 1 else pcm.shape[1]
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(n_ch)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())


def resample_and_master_to_48k(path: Path, brighten_db: float = 1.6, target_db: float = -4.5) -> bool:
    """High-precision Fourier band-limited upsample + spectral air polish for any legacy <48 kHz WAV."""
    sr, x = _read_wav(path)
    if sr == SR:
        return False
    if x.ndim == 1:
        y = _resample_fft(x, sr, SR)
        if brighten_db != 0.0:
            y = _peak_eq(y, 3800.0, 1.1, brighten_db)
            y = _peak_eq(y, 110.0, 0.9, 1.0)
        _write_wav(path, y, target_db=target_db, stereo=False)
    else:
        chans = []
        for c in range(x.shape[1]):
            yc = _resample_fft(x[:, c], sr, SR)
            if brighten_db != 0.0:
                yc = _peak_eq(yc, 3800.0, 1.1, brighten_db)
            chans.append(yc)
        _write_wav(path, np.stack(chans, axis=-1), target_db=target_db, stereo=True)
    return True


# ---------------------------------------------------------------------------
# 1. MULTI-MATERIAL 48 kHz FOOTSTEPS (Heel-Strike + Toe-Roll + Surface Micro-Texture)
# ---------------------------------------------------------------------------
def synth_footstep(surface: str, variant: int) -> np.ndarray:
    rng = _rng(31000 + abs(hash(surface)) % 9000 + variant * 73)
    dur = 0.34 if surface in ("AsphaltWet", "LeavesWet", "CorridorTile") else 0.28
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    out = np.zeros(n, dtype=np.float64)

    # Slight natural heel-to-toe timing offset (42-68ms)
    toe_off = int(rng.uniform(0.042, 0.068) * SR)

    # Low sole thump body (universal rubber-leather shoe impact)
    heel_f = rng.uniform(76.0, 102.0)
    heel = np.sin(2.0 * math.pi * heel_f * t * np.exp(-t * 14.0)) * np.exp(-t / 0.019)
    heel += _butter(rng.standard_normal(n), "bandpass", [95, 420], 2) * np.exp(-t / 0.015) * 0.65

    toe_t = np.maximum(0.0, t - toe_off / SR)
    toe_mask = (t >= toe_off / SR).astype(np.float64)
    toe = _butter(rng.standard_normal(n), "bandpass", [220, 1100], 2) * np.exp(-toe_t / 0.022) * toe_mask * 0.45

    if surface == "AsphaltWet":
        # Gritty wet aggregate crunch + delicate monsoon surface film splash + rubber suction release
        grit = _butter(rng.standard_normal(n), "bandpass", [1800, 7200], 2) * np.exp(-t / 0.026) * 0.55
        splash_env = np.exp(-np.maximum(0.0, t - 0.010) / 0.058) * (t >= 0.008)
        splash = _butter(rng.standard_normal(n), "bandpass", [2400, 11500], 2) * splash_env * 0.48
        suction = _butter(rng.standard_normal(n), "bandpass", [850, 2600], 2) * np.exp(-toe_t / 0.042) * toe_mask * 0.38
        out = heel * 0.85 + toe * 0.55 + grit + splash + suction
    elif surface == "ConcreteDry":
        # Dry sandy hospital portico concrete: sharp grit scrape + firmer dense stone transient
        slap = _butter(rng.standard_normal(n), "bandpass", [700, 3200], 2) * np.exp(-t / 0.010) * 0.72
        sand = _butter(rng.standard_normal(n), "bandpass", [3400, 9600], 2) * np.exp(-toe_t / 0.028) * toe_mask * 0.36
        out = heel * 0.95 + slap + toe * 0.65 + sand
    elif surface == "Terrazzo":
        # Smooth polished Vietnamese hospital terrazzo lobby: clean hard heel tap + subtle rubber squeak-less grip
        tap = _modal_ring(n, [620, 1280, 2450], [0.009, 0.006, 0.004], [0.55, 0.38, 0.24], rng, 0.06)
        scuff = _butter(rng.standard_normal(n), "bandpass", [1600, 5200], 2) * np.exp(-toe_t / 0.018) * toe_mask * 0.28
        out = heel * 0.88 + tap * 0.62 + toe * 0.50 + scuff
        out = _early_room(out, [11.0, 23.5, 38.0], [0.16, 0.11, 0.07], 3600.0)
    elif surface == "CorridorTile":
        # Hollow aged ceramic corridor/ward tile with crisp slapback reflection
        clack = _modal_ring(n, [480, 980, 1940, 3420], [0.012, 0.008, 0.005, 0.003], [0.52, 0.44, 0.30, 0.18], rng, 0.05)
        dust = _butter(rng.standard_normal(n), "bandpass", [2600, 8200], 2) * np.exp(-t / 0.018) * 0.24
        out = heel * 0.92 + clack * 0.72 + toe * 0.55 + dust
        out = _early_room(out, [9.5, 19.2, 33.4, 52.0], [0.22, 0.16, 0.11, 0.07], 4400.0)
    elif surface == "MetalGrate":
        # Cast-iron storm drain grate / brass door sill threshold metallic clunk
        iron = _modal_ring(n, [235, 495, 865, 1480, 2390], [0.055, 0.038, 0.026, 0.016, 0.010],
                           [0.65, 0.52, 0.36, 0.25, 0.16], rng, 0.04)
        scrape = _butter(rng.standard_normal(n), "bandpass", [1800, 6800], 2) * np.exp(-t / 0.020) * 0.42
        out = heel * 0.75 + iron * 0.78 + scrape + toe * 0.35
    elif surface == "LeavesWet":
        # Soggy tropical almond (lá bàng) leaves: wet paper-like crinkle + muffled damp cushion
        crinkle = np.zeros(n, dtype=np.float64)
        for _ in range(9):
            idx = int(rng.uniform(0.004, 0.145) * SR)
            ln = min(int(rng.uniform(0.008, 0.024) * SR), n - idx)
            if ln > 4:
                burst = _butter(rng.standard_normal(ln), "bandpass", [2100, 9200], 2)
                crinkle[idx:idx + ln] += burst * np.hanning(ln) * rng.uniform(0.25, 0.65)
        squish = _butter(rng.standard_normal(n), "bandpass", [450, 2400], 2) * np.exp(-t / 0.052) * 0.45
        out = heel * 0.55 + crinkle * 0.85 + squish + toe * 0.30
    else:
        out = heel + toe

    return out


def synth_cloth_rustle(variant: int) -> np.ndarray:
    rng = _rng(32100 + variant * 41)
    n = int(SR * 0.26)
    t = np.arange(n, dtype=np.float64) / SR
    noise = rng.standard_normal(n)
    env = np.sin(np.clip(t / 0.22, 0.0, 1.0) * math.pi) ** 1.6
    # Subtle damp nylon/cotton jacket rub
    mid = _butter(noise, "bandpass", [750, 3200], 2) * env * 0.60
    air = _butter(rng.standard_normal(n), "bandpass", [3600, 8800], 2) * env * 0.32
    return mid + air


# ---------------------------------------------------------------------------
# 2. TACTILE OBJECT INTERACTIONS & MECHANICS (48 kHz)
# ---------------------------------------------------------------------------
def synth_flashlight_click() -> np.ndarray:
    """Heavy industrial rubber-booted flashlight tail/side switch: crisp plastic detent + brass spring snap."""
    rng = _rng(33001)
    n = int(SR * 0.14)
    t = np.arange(n, dtype=np.float64) / SR
    # Pre-detent thumb press at 6ms, crisp contact snap at 24ms
    s1 = _modal_ring(n, [1450, 3100, 5600], [0.004, 0.0025, 0.0018], [0.45, 0.42, 0.25], rng)
    s1 *= np.exp(-((t - 0.006) ** 2) / (2 * 0.003 ** 2))
    t2 = np.maximum(0.0, t - 0.022)
    m2 = (t >= 0.022).astype(np.float64)
    snap = _modal_ring(n, [920, 2480, 4850, 7900], [0.008, 0.005, 0.003, 0.002], [0.65, 0.78, 0.55, 0.30], rng)
    snap_noise = _butter(rng.standard_normal(n), "bandpass", [2200, 9500], 2) * np.exp(-t2 / 0.006) * m2
    body = np.sin(2.0 * math.pi * 240.0 * t2) * np.exp(-t2 / 0.011) * m2 * 0.42
    return s1 * 0.5 + (snap * np.exp(-t2 / 0.012) * m2 + snap_noise * 0.72 + body)


def synth_bakelite_switch(dead_buzz: bool = False) -> np.ndarray:
    """1987 Vietnamese wall-mounted Bakelite toggle switch (crisp double-click; optional dead 50 Hz arc fizz in R)."""
    rng = _rng(33010 + (1 if dead_buzz else 0))
    dur = 0.48 if dead_buzz else 0.18
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    # Heavy hollow Bakelite housing snap + wall-box resonance
    snap1 = _modal_ring(n, [410, 1180, 2950, 5800], [0.012, 0.007, 0.004, 0.002], [0.75, 0.85, 0.62, 0.35], rng)
    burst1 = _butter(rng.standard_normal(n), "bandpass", [1400, 8200], 2) * np.exp(-t / 0.007)
    t2 = np.maximum(0.0, t - 0.024)
    m2 = (t >= 0.024).astype(np.float64)
    snap2 = _modal_ring(n, [520, 1640, 3820], [0.010, 0.006, 0.003], [0.62, 0.74, 0.48], rng) * m2 * np.exp(-t2 / 0.014)
    sig = snap1 * 0.65 + burst1 * 0.55 + snap2 * 0.82
    if dead_buzz:
        # Brief dying 50 Hz mains ballast buzz + tiny dry relay contact spark
        tb = np.maximum(0.0, t - 0.032)
        mb = (t >= 0.032).astype(np.float64)
        env = mb * (1.0 - np.exp(-tb / 0.008)) * np.exp(-tb / 0.115)
        hum = (np.sin(2.0 * math.pi * 50.0 * tb) * 0.45
               + np.sin(2.0 * math.pi * 100.0 * tb) * 0.65
               + np.sin(2.0 * math.pi * 150.0 * tb) * 0.40
               + np.sin(2.0 * math.pi * 300.0 * tb) * 0.25) * env
        spark = _butter(rng.standard_normal(n), "bandpass", [3200, 12000], 2) * np.exp(-tb / 0.028) * mb * 0.42
        sig += hum * 0.42 + spark
    return _early_room(sig, [8.5, 19.0], [0.16, 0.09], 3800.0)


def synth_faucet_sputter() -> np.ndarray:
    """Rusted Room 101 brass tap handle turn -> iron pipe knock/groan -> erratic spitting water trickle into ceramic basin."""
    rng = _rng(33020)
    dur = 2.65
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    out = np.zeros(n, dtype=np.float64)

    # 0.00 - 0.35s: dry corroded brass valve squeak & wrenching friction
    turn_env = np.sin(np.clip(t / 0.32, 0.0, 1.0) * math.pi) ** 1.4
    squeak_f = 1620.0 + 340.0 * np.sin(2.0 * math.pi * 7.5 * t)
    squeak = np.sin(2.0 * math.pi * np.cumsum(squeak_f) / SR) * turn_env * 0.24
    grit = _butter(rng.standard_normal(n), "bandpass", [900, 4200], 2) * turn_env * 0.30
    out += squeak + grit

    # 0.24 - 1.15s: hollow galvanized wall-pipe shudder & low air-hammer groan
    tp = np.maximum(0.0, t - 0.24)
    mp = (t >= 0.24).astype(np.float64)
    pipe_env = mp * (1.0 - np.exp(-tp / 0.04)) * np.exp(-tp / 0.42)
    pipe_mod = 0.65 + 0.35 * np.sin(2.0 * math.pi * 11.5 * tp)
    pipe = (_butter(rng.standard_normal(n), "bandpass", [130, 560], 3) * 0.72
            + np.sin(2.0 * math.pi * 168.0 * tp) * 0.35
            + np.sin(2.0 * math.pi * 312.0 * tp) * 0.22) * pipe_env * pipe_mod
    out += pipe * 0.65

    # 0.55 - 2.35s: sputtering rusty water coughs & porcelain basin drops
    spit_times = [0.58, 0.76, 0.88, 1.12, 1.24, 1.48, 1.72, 1.98, 2.24]
    for k, st in enumerate(spit_times):
        idx = int(st * SR)
        decay = 0.09 if k < 4 else 0.045
        ln = min(int((decay * 4.5) * SR), n - idx)
        if ln <= 16:
            continue
        lt = np.arange(ln, dtype=np.float64) / SR
        amp = (0.72 if k < 4 else 0.42) * rng.uniform(0.8, 1.15)
        splash = _butter(rng.standard_normal(ln), "bandpass", [1600, 9600], 2) * np.exp(-lt / decay) * amp
        # Resonant water-droplet chirp hitting ceramic sink!
        f_drop = rng.uniform(1150.0, 2150.0)
        chirp = np.sin(2.0 * math.pi * (f_drop * lt + 1800.0 * lt * lt)) * np.exp(-lt / 0.022) * amp * 0.52
        out[idx:idx + ln] += splash * 0.62 + chirp * 0.58

    return _early_room(out, [7.2, 16.5, 29.0], [0.22, 0.14, 0.08], 4600.0)


def synth_locked_rattle() -> np.ndarray:
    """Heavy locked hospital door handle pull & double deadbolt rattle."""
    rng = _rng(33030)
    n = int(SR * 0.62)
    t = np.arange(n, dtype=np.float64) / SR
    out = np.zeros(n, dtype=np.float64)
    hits = [(0.02, 1.0), (0.14, 0.72), (0.29, 0.92), (0.41, 0.52)]
    for ht, amp in hits:
        idx = int(ht * SR)
        ln = n - idx
        lt = np.arange(ln, dtype=np.float64) / SR
        # Heavy wooden/iron frame thud + steel latch bolt clank
        thud = np.sin(2.0 * math.pi * 84.0 * lt * np.exp(-lt * 10.0)) * np.exp(-lt / 0.032) * 0.78
        bolt = _modal_ring(ln, [340, 790, 1680, 3250], [0.030, 0.018, 0.011, 0.006],
                           [0.62, 0.55, 0.44, 0.28], rng, 0.05)
        scrape = _butter(rng.standard_normal(ln), "bandpass", [1200, 5600], 2) * np.exp(-lt / 0.015) * 0.45
        out[idx:] += (thud + bolt * 0.74 + scrape) * amp
    return _early_room(out, [12.0, 26.0, 44.0], [0.20, 0.13, 0.08], 3400.0)


def synth_glass_knock() -> np.ndarray:
    """Two-knuckle hollow knock on framed reception partition glass."""
    rng = _rng(33040)
    n = int(SR * 0.56)
    out = np.zeros(n, dtype=np.float64)
    for ht, amp in [(0.02, 1.0), (0.20, 0.84)]:
        idx = int(ht * SR)
        ln = n - idx
        lt = np.arange(ln, dtype=np.float64) / SR
        # Tempered glass pane low panel thump + crisp glass ring + wood frame buzz
        pane = _modal_ring(ln, [185, 442, 918, 1740, 2980], [0.042, 0.028, 0.019, 0.011, 0.007],
                           [0.72, 0.65, 0.48, 0.30, 0.16], rng, 0.03)
        knuckle = _butter(rng.standard_normal(ln), "bandpass", [400, 2200], 2) * np.exp(-lt / 0.008) * 0.52
        out[idx:] += (pane * 0.80 + knuckle) * amp
    return _early_room(out, [10.0, 21.5, 36.0], [0.18, 0.12, 0.07], 4000.0)


def synth_fan_pull_chain() -> np.ndarray:
    """Mechanical brass pull-switch click + brief ceiling/wall fan relay hum."""
    rng = _rng(33050)
    n = int(SR * 0.42)
    t = np.arange(n, dtype=np.float64) / SR
    # Tiny metallic chain jingle before crisp pull-switch snap at 55ms
    jingle = _modal_ring(n, [4100, 6250, 8400], [0.022, 0.015, 0.010], [0.22, 0.18, 0.14], rng)
    jingle *= np.exp(-t / 0.045)
    t2 = np.maximum(0.0, t - 0.055)
    m2 = (t >= 0.055).astype(np.float64)
    clack = _modal_ring(n, [680, 1890, 4120], [0.011, 0.006, 0.003], [0.75, 0.82, 0.45], rng) * m2 * np.exp(-t2 / 0.016)
    motor = (np.sin(2.0 * math.pi * 100.0 * t2) * 0.3 + np.sin(2.0 * math.pi * 200.0 * t2) * 0.18) * m2 * np.exp(-t2 / 0.18)
    return jingle + clack + motor * 0.35


def synth_motorbike_switch() -> np.ndarray:
    """Vintage Super-Dream handlebar headlamp slide switch + mechanical relay clack."""
    rng = _rng(33060)
    n = int(SR * 0.22)
    t = np.arange(n, dtype=np.float64) / SR
    slide = _butter(rng.standard_normal(n), "bandpass", [1800, 6400], 2) * np.exp(-t / 0.012) * 0.42
    t2 = np.maximum(0.0, t - 0.018)
    m2 = (t >= 0.018).astype(np.float64)
    detent = _modal_ring(n, [840, 2150, 4420, 6900], [0.009, 0.006, 0.004, 0.002], [0.72, 0.84, 0.56, 0.28], rng)
    return slide + detent * m2 * np.exp(-t2 / 0.015)


# ---------------------------------------------------------------------------
# 3. CONTINUOUS ANALOG DRAG LOOPS & HORROR ATMOSPHERE (48 kHz SEAMLESS)
# ---------------------------------------------------------------------------
def synth_door_creak_loop() -> np.ndarray:
    """Seamless 2.8s velocity-modulatable rusty iron/timber hinge stick-slip creak loop."""
    rng = _rng(34001)
    dur = 3.25
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    # Organic stick-slip impulse train (varying 38-68 Hz friction pulses exciting metallic hinge formants)
    rate = 48.0 + 14.0 * np.sin(2.0 * math.pi * 0.65 * t) + 7.0 * np.sin(2.0 * math.pi * 1.45 * t + 1.1)
    phase = np.cumsum(rate) / SR
    pulses = np.maximum(0.0, np.sin(2.0 * math.pi * phase)) ** 6.0
    exc = pulses * (0.65 + 0.35 * rng.standard_normal(n))
    # Iron pintle + hollow wooden door cavity formants
    c1 = _butter(exc, "bandpass", [260, 420], 3) * 0.90
    c2 = _butter(exc, "bandpass", [640, 960], 3) * 0.72
    c3 = _butter(exc, "bandpass", [1480, 2350], 3) * 0.46
    c4 = _butter(rng.standard_normal(n), "bandpass", [320, 1200], 2) * 0.14
    return _make_seamless_loop(c1 + c2 + c3 + c4, 0.45)


def synth_drawer_slide_loop() -> np.ndarray:
    """Seamless 2.4s wood-on-wood runner friction loop for analog drawer pulling."""
    rng = _rng(34010)
    dur = 2.85
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    w = rng.standard_normal(n)
    grain_mod = 0.76 + 0.24 * np.sin(2.0 * math.pi * 4.2 * t + 0.4 * np.sin(2.0 * math.pi * 1.3 * t))
    wood_body = _butter(w, "bandpass", [180, 780], 2) * grain_mod * 0.85
    wood_scrape = _butter(rng.standard_normal(n), "bandpass", [950, 3400], 2) * grain_mod * 0.55
    grit = _butter(rng.standard_normal(n), "bandpass", [3600, 7800], 2) * 0.18
    return _make_seamless_loop(wood_body + wood_scrape + grit, 0.40)


def synth_rain_on_window_loop() -> np.ndarray:
    """Seamless 6.0s cozy-yet-eerie indoor monsoon rain pattering against 1987 timber-sash window glass."""
    rng = _rng(34020)
    dur = 6.6
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    # Soft muffled exterior storm bed filtered through glass (band 120..2200 Hz)
    bed = _butter(rng.standard_normal(n), "bandpass", [130, 1850], 2) * 0.34
    gust = 0.82 + 0.18 * np.sin(2.0 * math.pi * (t / 6.0) + 0.5)
    out = bed * gust
    # Hundreds of individual soft glass-pane raindrop taps & trickle streaks!
    for _ in range(360):
        idx = int(rng.uniform(0.0, dur - 0.06) * SR)
        ln = int(rng.uniform(0.008, 0.026) * SR)
        lt = np.arange(ln, dtype=np.float64) / SR
        f = rng.uniform(900.0, 3600.0)
        amp = rng.uniform(0.04, 0.26)
        tap = (np.sin(2.0 * math.pi * f * lt) * 0.45 + rng.standard_normal(ln) * 0.55) * np.exp(-lt / 0.0055)
        tap = _butter(tap, "bandpass", [650, 4800], 2) if ln > 24 else tap
        out[idx:idx + ln] += tap * amp
    return _make_seamless_loop(out, 0.60)


def synth_building_creak(variant: int) -> np.ndarray:
    """Subtle nocturnal thermal settling groan of an abandoned 1987 Vietnamese hospital timber/iron roof."""
    rng = _rng(34030 + variant * 29)
    dur = rng.uniform(1.6, 2.4)
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    env = np.sin(np.clip(t / dur, 0.0, 1.0) * math.pi) ** 1.8
    # Slow pitch-sagging structural groan
    f0 = rng.uniform(62.0, 118.0)
    f_sweep = f0 * (1.0 - 0.24 * (t / dur) + 0.06 * np.sin(2.0 * math.pi * 1.9 * t))
    ph = np.cumsum(f_sweep) / SR
    groan = (np.sin(2.0 * math.pi * ph) * 0.5 + np.sin(2.0 * math.pi * ph * 2.02) * 0.35
             + np.sin(2.0 * math.pi * ph * 3.07) * 0.20) * env
    # Subtle dry timber crack ticks
    ticks = np.zeros(n, dtype=np.float64)
    for _ in range(4):
        idx = int(rng.uniform(0.2, dur - 0.3) * SR)
        ln = min(int(0.018 * SR), n - idx)
        ticks[idx:idx + ln] += _butter(rng.standard_normal(ln), "bandpass", [800, 3200], 2) * np.exp(-np.arange(ln) / (0.004 * SR)) * 0.45
    sig = _butter(groan, "lowpass", 650.0, 2) * 0.72 + ticks * 0.55
    return _early_room(sig, [18.0, 41.0, 74.0], [0.25, 0.16, 0.10], 2400.0)


def synth_thunder_roll(variant: int) -> np.ndarray:
    """Deep cinematic 48 kHz rolling tropical monsoon thunder (low sub rumble + mid crackle tail)."""
    rng = _rng(34050 + variant * 53)
    dur = 5.4 if variant == 1 else 6.2
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float64) / SR
    # Multi-burst atmospheric echo envelope (initial distant crack -> rolling sub-bass swells!)
    env = (
        0.95 * np.exp(-((t - 0.38) / 0.26) ** 2)
        + 0.78 * np.exp(-((t - 1.15) / 0.58) ** 2)
        + 0.62 * np.exp(-((t - 2.35) / 0.92) ** 2)
        + 0.36 * np.exp(-((t - 3.85) / 1.15) ** 2)
    )
    env *= np.clip(t / 0.14, 0.0, 1.0) * np.clip((dur - t) / 0.65, 0.0, 1.0)
    w = rng.standard_normal(n)
    sub = _butter(w, "bandpass", [28, 92], 3) * env * 1.15
    rumble = _butter(rng.standard_normal(n), "bandpass", [85, 290], 2) * env * 0.72
    crack_env = np.exp(-np.maximum(0.0, t - 0.18) / 0.42) * (t >= 0.16)
    crack = _butter(rng.standard_normal(n), "bandpass", [280, 1450], 2) * crack_env * 0.42
    return sub + rumble + crack


def main() -> None:
    """Delegate directly to the calibrated ITU-R BS.1770-4 physical-modeling audio engine (DEC-AUDIO-AAA-02)."""
    import master_aaa_audio_overhaul

    master_aaa_audio_overhaul.main()


def _legacy_main_disabled() -> None:
    # A. Upgrade ALL legacy <48 kHz WAVs across Art/Audio and Resources/CTCC!
    upgraded = 0
    for folder in (AUDIO_DIR, RES_DIR):
        for wav_path in sorted(folder.glob("*.wav")):
            if wav_path.name == "DistantThunder.wav":
                # Replace thin 32 kHz DistantThunder with rich 48 kHz cinematic rolling thunder!
                _write_wav(wav_path, synth_thunder_roll(1), target_db=-3.8)
                upgraded += 1
                print(f"[48k RE-SYNTH] {wav_path.name}")
                continue
            if wav_path.name == "Step.wav":
                _write_wav(wav_path, synth_footstep("Terrazzo", 0), target_db=-4.8)
                upgraded += 1
                print(f"[48k RE-SYNTH] {wav_path.name}")
                continue
            if wav_path.name == "StepWet.wav":
                _write_wav(wav_path, synth_footstep("AsphaltWet", 0), target_db=-4.5)
                upgraded += 1
                print(f"[48k RE-SYNTH] {wav_path.name}")
                continue
            if wav_path.name == "StepCorridor.wav":
                _write_wav(wav_path, synth_footstep("CorridorTile", 0), target_db=-4.6)
                upgraded += 1
                print(f"[48k RE-SYNTH] {wav_path.name}")
                continue
            if resample_and_master_to_48k(wav_path, brighten_db=1.5, target_db=-4.4):
                upgraded += 1
                print(f"[48k UPGRADE]  {wav_path.relative_to(ROOT)}")

    # B. Multi-Material 4x Round-Robin 48 kHz Footsteps + Cloth Rustles
    surfaces = ["AsphaltWet", "ConcreteDry", "Terrazzo", "CorridorTile", "MetalGrate", "LeavesWet"]
    created = 0
    for surf in surfaces:
        for v in range(1, 5):
            out_path = RES_DIR / f"CH01_Step_{surf}_{v}.wav"
            _write_wav(out_path, synth_footstep(surf, v), target_db=-4.6)
            created += 1
    for v in range(1, 4):
        _write_wav(RES_DIR / f"CH01_ClothRustle_{v}.wav", synth_cloth_rustle(v), target_db=-10.0)
        created += 1

    # C. Tactile Object Interactions & Horror Atmosphere 48 kHz Cues
    cues = {
        "CH01_FlashlightClick.wav": (synth_flashlight_click(), -4.0),
        "CH01_BakeliteSwitch.wav": (synth_bakelite_switch(dead_buzz=False), -4.0),
        "CH01_SwitchDeadBuzz.wav": (synth_bakelite_switch(dead_buzz=True), -4.2),
        "CH01_FaucetSputter.wav": (synth_faucet_sputter(), -4.2),
        "CH01_LockedRattle.wav": (synth_locked_rattle(), -3.8),
        "CH01_GlassKnock.wav": (synth_glass_knock(), -4.2),
        "CH01_FanPullChain.wav": (synth_fan_pull_chain(), -4.6),
        "CH01_MotorbikeSwitch.wav": (synth_motorbike_switch(), -4.4),
        "CH01_DoorCreakLoop.wav": (synth_door_creak_loop(), -5.5),
        "CH01_DrawerSlideLoop.wav": (synth_drawer_slide_loop(), -5.5),
        "CH01_RainOnWindowLoop.wav": (synth_rain_on_window_loop(), -6.2),
        "CH01_BuildingCreak_1.wav": (synth_building_creak(1), -5.0),
        "CH01_BuildingCreak_2.wav": (synth_building_creak(2), -5.0),
        "CH01_BuildingCreak_3.wav": (synth_building_creak(3), -5.0),
        "CH01_ThunderRoll_1.wav": (synth_thunder_roll(1), -3.8),
        "CH01_ThunderRoll_2.wav": (synth_thunder_roll(2), -3.8),
    }
    for fname, (sig, db) in cues.items():
        _write_wav(RES_DIR / fname, sig, target_db=db)
        created += 1

    # Also copy CH01_RainOnWindowLoop.wav into AUDIO_DIR so BuildAudio AddLoop("RainOnWindow", ...) loads directly!
    _write_wav(AUDIO_DIR / "RainOnWindow.wav", synth_rain_on_window_loop(), target_db=-6.2)
    created += 1

    print(f"[CH01 AAA AUDIO COMPLETE] Upgraded {upgraded} legacy clips to 48 kHz; generated {created} new 48 kHz studio WAVs.")


if __name__ == "__main__":
    main()
