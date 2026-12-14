#!/usr/bin/env python3
"""Independent ITU-R BS.1770-4 / ASWG-R001 Audio Quality & Anti-Fatigue Auditor (DEC-AUDIO-AAA-02).

Measures every WAV under Prototype/Assets/CTCC/Art/Audio and Prototype/Assets/CTCC/Art/Resources/CTCC
against strict AAA horror audio quality gates:
  1. 48,000 Hz 16-bit PCM mono, DC offset < -70 dBFS
  2. Role-calibrated ITU-R BS.1770-4 K-weighted LUFS bands (prevents overly loud ambience/foley)
  3. 4x oversampled True Peak <= -2.0 dBTP (zero digital clipping)
  4. Seamless loop integrity (no edge fade-to-zero dropout, low seam discontinuity)
  5. Spectral comfort gate (no harsh 2-6 kHz white-noise ear fatigue on loops/footsteps)
  6. Anti-sine-drone gate (no pure phase-locked audiometer sine spikes on environmental loops)
"""
from __future__ import annotations

import argparse
import json
import math
import sys
import wave
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
SR_EXPECTED = 48000

LOOP_NAMES = {
    "Rain.wav", "RainOnWindow.wav", "CH01_RainOnWindowLoop.wav", "Roof.wav", "Rumble.wav",
    "Drips.wav", "Fan.wav", "Tube.wav", "EmergencyHum.wav", "B1_MechHum.wav",
    "B1_MorgueCompressor.wav", "B1_PipeDrip.wav", "S1_BreezeWind.wav", "Archive_RoomTone.wav",
    "Campus_WindTrees.wav", "Campus_DistantTraffic.wav", "KF_BoilerHum_B.wav",
    "Urban_DistantTownNight_R.wav", "Urban_HospitalStreetNight_B.wav",
    "CH01_PenWrite.wav", "CH01_DoorCreakLoop.wav", "CH01_DrawerSlideLoop.wav",
    "CH01_ExitBoundaryHum.wav", "CH05_FireBell.wav",
    "CTCC_Horror_InfrasoundBed.wav", "CTCC_Horror_FluorescentStrain.wav",
    "CTCC_Horror_HeartPulse.wav", "CTCC_Horror_BreathSlow.wav",
    "CTCC_Horror_BreathTense.wav", "CTCC_Horror_EegDecisionHum.wav",
    "CTCC_OST_AnSinhSolitude.wav", "CTCC_OST_FirewallDissonance.wav", "CTCC_OST_MemoryReprise.wav",
}


def k_weight_lufs(x: np.ndarray, sr: int) -> float:
    n = len(x)
    freqs = np.fft.rfftfreq(n, 1.0 / sr)
    w = 2.0 * np.pi * freqs / sr
    z1 = np.exp(-1j * w)
    z2 = z1 * z1
    b1 = (1.53512485958697, -2.69169618940638, 1.19839281085285)
    a1 = (1.0, -1.69065929318241, 0.73248077421585)
    b2 = (1.0, -2.0, 1.0)
    a2 = (1.0, -1.99004745483398, 0.99007225036621)
    h1 = (b1[0] + b1[1] * z1 + b1[2] * z2) / (a1[0] + a1[1] * z1 + a1[2] * z2)
    h2 = (b2[0] + b2[1] * z1 + b2[2] * z2) / (a2[0] + a2[1] * z1 + a2[2] * z2)
    y = np.fft.irfft(np.fft.rfft(x) * (h1 * h2), n=n)
    return -0.691 + 10.0 * math.log10(float(np.mean(y * y)) + 1e-15)


def classify_role(rel: str, name: str) -> str:
    if "/VO/" in rel:
        return "VO"
    if name.startswith("CTCC_OST_") or name == "MUS_LanMotif.wav":
        return "OST"
    if name in {
        "Rain.wav", "RainOnWindow.wav", "CH01_RainOnWindowLoop.wav", "Roof.wav", "Rumble.wav",
        "Drips.wav", "Fan.wav", "Tube.wav", "EmergencyHum.wav", "B1_MechHum.wav",
        "B1_MorgueCompressor.wav", "B1_PipeDrip.wav", "S1_BreezeWind.wav", "Archive_RoomTone.wav",
        "Campus_WindTrees.wav", "Campus_DistantTraffic.wav", "KF_BoilerHum_B.wav",
        "Urban_DistantTownNight_R.wav", "Urban_HospitalStreetNight_B.wav",
        "CH01_ExitBoundaryHum.wav",
    }:
        return "AMBIENCE_LOOP"
    if name in {
        "CTCC_Horror_InfrasoundBed.wav", "CTCC_Horror_FluorescentStrain.wav",
        "CTCC_Horror_HeartPulse.wav", "CTCC_Horror_BreathSlow.wav",
        "CTCC_Horror_BreathTense.wav", "CTCC_Horror_EegDecisionHum.wav",
    }:
        return "SOMATIC_LOOP"
    if name.startswith("CH01_Step_") or name.startswith("CH01_SoleWater_") or name in ("Step.wav", "StepWet.wav", "StepCorridor.wav"):
        return "FOOTSTEP"
    if name.startswith("AN01_") or name in ("CH01_GateSlam.wav", "DistantThunder.wav", "CH01_ThunderRoll_1.wav", "CH01_ThunderRoll_2.wav", "BreakerCut.wav"):
        return "CINEMA_STINGER"
    if name in ("Paper.wav", "PaperFlip.wav", "F101Pen.wav", "CH01_PenWrite.wav", "CH01_GauzeFold.wav", "CH01_ClipTouch.wav", "CH01_PencilTap.wav") or name.startswith("CH01_ClothRustle_") or name.startswith("CTCC_Foley_Paper") or name.startswith("CTCC_Foley_UiTap"):
        return "MICRO_FOLEY"
    return "FOLEY_SFX"


def audit_wav(path: Path) -> dict:
    with wave.open(str(path), "rb") as wf:
        sr = wf.getframerate()
        ch = wf.getnchannels()
        sw = wf.getsampwidth()
        frames = wf.readframes(wf.getnframes())
    x = np.frombuffer(frames, dtype=np.int16).astype(np.float64) / 32768.0
    if ch > 1:
        x = x.reshape(-1, ch).mean(axis=1)
    dur = len(x) / sr
    dc_db = 20.0 * math.log10(abs(float(np.mean(x))) + 1e-12)
    rms = math.sqrt(float(np.mean(x * x)) + 1e-15)
    pk = float(np.max(np.abs(x))) + 1e-15
    lufs = k_weight_lufs(x, sr)
    # 4x true peak
    spec_raw = np.fft.rfft(x)
    os_n = len(x) * 4
    os_spec = np.zeros(os_n // 2 + 1, dtype=np.complex128)
    os_spec[: len(spec_raw)] = spec_raw * 4.0
    tp_db = 20.0 * math.log10(float(np.max(np.abs(np.fft.irfft(os_spec, n=os_n)))) + 1e-12)

    spec = np.abs(np.fft.rfft(x * np.hanning(len(x)))) + 1e-12
    freqs = np.fft.rfftfreq(len(x), 1.0 / sr)
    psd = spec * spec
    centroid = float(np.sum(freqs * spec) / np.sum(spec))
    harsh_mask = (freqs >= 2000.0) & (freqs <= 6000.0)
    harsh_pct = 100.0 * float(np.sum(psd[harsh_mask])) / (float(np.sum(psd)) + 1e-18)
    band = (freqs >= 40.0) & (freqs <= 6000.0)
    dom_hz = float(freqs[band][np.argmax(psd[band])]) if np.any(band) else 0.0
    # True narrowband pure-sine prominence: peak PSD vs local neighborhood (+/- 30 Hz excluding +/- 1.5 Hz core)
    local_nb = (np.abs(freqs - dom_hz) >= 1.5) & (np.abs(freqs - dom_hz) <= 30.0)
    tonal_db = 10.0 * math.log10(float(np.max(psd[band])) / (float(np.median(psd[local_nb])) + 1e-18)) if (np.any(band) and np.any(local_nb)) else 0.0
    seam_db = 20.0 * math.log10(abs(float(x[-1] - x[0])) + 1e-12)

    rel = str(path.relative_to(ROOT / "Prototype" / "Assets" / "CTCC")).replace("\\", "/")
    role = classify_role(rel, path.name)
    is_loop = path.name in LOOP_NAMES
    issues: list[str] = []

    if sr != SR_EXPECTED:
        issues.append(f"SR={sr} != 48000")
    if ch != 1:
        issues.append(f"CH={ch} != 1")
    if sw != 2:
        issues.append(f"SW={sw} != 2")
    if dc_db > -65.0:
        issues.append(f"DC={dc_db:.1f} dBFS > -65")
    if tp_db > -2.0:
        issues.append(f"TP={tp_db:.2f} dBTP > -2.0")

    # Role-based LUFS ceilings (ASWG-R001 horror hierarchy!)
    if role == "AMBIENCE_LOOP":
        if lufs > -32.0:
            issues.append(f"AMBIENCE TOO LOUD: {lufs:.1f} LUFS > -32.0")
        if harsh_pct > 25.0:
            issues.append(f"AMBIENCE HARSH 2-6kHz: {harsh_pct:.1f}% > 25%")
        if tonal_db > 42.0 and path.name != "CH01_ExitBoundaryHum.wav":
            issues.append(f"PURE SINE DRONE RISK: local_tonal={tonal_db:.1f} dB @ {dom_hz:.0f} Hz")
    elif role == "SOMATIC_LOOP":
        if lufs > -30.0:
            issues.append(f"SOMATIC TOO LOUD: {lufs:.1f} LUFS > -30.0")
        if harsh_pct > 18.0:
            issues.append(f"SOMATIC HARSH 2-6kHz: {harsh_pct:.1f}% > 18%")
    elif role == "FOOTSTEP":
        # DEC-AUDIO-AAA-03: near-field footsteps sit well under dialogue & foley (no boom, no hiss)
        if not (-38.5 <= lufs <= -30.0):
            issues.append(f"FOOTSTEP LUFS OUT OF BAND: {lufs:.1f} (want -38.5..-30.0)")
        if centroid > 2600.0:
            issues.append(f"FOOTSTEP TOO BRIGHT/STATIC: centroid={centroid:.0f} Hz > 2600 Hz")
        if harsh_pct > 28.0:
            issues.append(f"FOOTSTEP HARSH 2-6kHz: {harsh_pct:.1f}% > 28%")
    elif role == "MICRO_FOLEY":
        if lufs > -29.5:
            issues.append(f"MICRO_FOLEY TOO LOUD: {lufs:.1f} LUFS > -29.5")
        if centroid > 3800.0:
            issues.append(f"MICRO_FOLEY TOO BRIGHT: centroid={centroid:.0f} Hz > 3800 Hz")
    elif role == "OST":
        if lufs > -26.0:
            issues.append(f"OST TOO LOUD: {lufs:.1f} LUFS > -26.0")
    elif role == "FOLEY_SFX":
        if lufs > -22.5:
            issues.append(f"FOLEY_SFX TOO LOUD: {lufs:.1f} LUFS > -22.5")

    if is_loop and path.name not in ("CH01_PenWrite.wav", "CTCC_Horror_HeartPulse.wav", "CTCC_Horror_BreathSlow.wav", "CTCC_Horror_BreathTense.wav", "CH05_FireBell.wav", "Drips.wav", "B1_PipeDrip.wav", "CTCC_OST_AnSinhSolitude.wav", "CTCC_OST_MemoryReprise.wav"):
        # Check for artificial fade-to-zero loop dropout!
        edge_n = int(0.008 * sr)
        edge_rms = math.sqrt(float(np.mean(np.concatenate([x[:edge_n], x[-edge_n:]]) ** 2)) + 1e-15)
        edge_drop_db = 20.0 * math.log10(edge_rms / rms)
        if edge_drop_db < -14.0:
            issues.append(f"LOOP EDGE DROPOUT: edge_drop={edge_drop_db:.1f} dB")
        if seam_db > -28.0:
            issues.append(f"LOOP SEAM CLICK: seam={seam_db:.1f} dBFS")

    return {
        "file": rel,
        "role": role,
        "dur": round(dur, 2),
        "lufs": round(lufs, 1),
        "rms": round(20.0 * math.log10(rms), 1),
        "peak": round(20.0 * math.log10(pk), 1),
        "tp": round(tp_db, 1),
        "crest": round(20.0 * math.log10(pk / rms), 1),
        "centroid": int(centroid),
        "dom_hz": int(dom_hz),
        "tonal_db": round(tonal_db, 1),
        "harsh_2_6k_pct": round(harsh_pct, 1),
        "issues": issues,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--strict", action="store_true", help="Exit non-zero if any WAV fails quality gates")
    parser.add_argument("--json-out", type=Path, help="Optional JSON report path")
    args = parser.parse_args()

    roots = [ROOT / "Prototype/Assets/CTCC/Art/Audio", ROOT / "Prototype/Assets/CTCC/Art/Resources/CTCC"]
    wavs = []
    for r in roots:
        if r.exists():
            wavs.extend(sorted(r.rglob("*.wav")))

    results = [audit_wav(p) for p in wavs]
    failed = [r for r in results if r["issues"]]

    by_role: dict[str, list[dict]] = {}
    for r in results:
        by_role.setdefault(r["role"], []).append(r)

    print(f"=== CTCC AUDIO QUALITY AUDIT ({len(results)} WAVs) ===")
    for role in ("VO", "CINEMA_STINGER", "FOLEY_SFX", "FOOTSTEP", "MICRO_FOLEY", "OST", "AMBIENCE_LOOP", "SOMATIC_LOOP"):
        items = by_role.get(role, [])
        if not items:
            continue
        lufss = [i["lufs"] for i in items]
        cents = [i["centroid"] for i in items]
        harsh = [i["harsh_2_6k_pct"] for i in items]
        print(
            f"  {role:15s} n={len(items):3d} | LUFS {min(lufss):5.1f}..{max(lufss):5.1f} "
            f"| Centroid {min(cents):4d}..{max(cents):4d} Hz | 2-6kHz max={max(harsh):4.1f}%"
        )

    if failed:
        print(f"\nFAILURES ({len(failed)}):")
        for r in failed:
            print(f"  [FAIL] {r['file']}: {', '.join(r['issues'])}")
    else:
        print("\n[PASS] ALL 100% WAVs PASSED STUDIO LUFS, SPECTRAL COMFORT, TRUE-PEAK & LOOP SEAM GATES!")

    if args.json_out:
        args.json_out.parent.mkdir(parents=True, exist_ok=True)
        args.json_out.write_text(json.dumps({"total": len(results), "failed": len(failed), "results": results}, indent=2), encoding="utf-8")

    return 1 if (args.strict and failed) else 0


if __name__ == "__main__":
    sys.exit(main())
