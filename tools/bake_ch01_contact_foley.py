"""Rebuild project-authored contact foley. Units are seconds and hertz; no external recordings."""
from pathlib import Path
import wave

import numpy as np

RATE = 48000
DEST = Path(__file__).resolve().parents[1] / "Prototype/Assets/CTCC/Art/Resources/CTCC"


def save(name, signal, peak):
    # A short edge taper prevents clicks when Unity pitches the mono voice.
    fade = np.linspace(0, 1, int(.002 * RATE))
    signal[:len(fade)] *= fade
    signal[-len(fade):] *= fade[::-1]
    pcm = np.rint(signal * (peak * 32767 / np.max(np.abs(signal)))).astype("<i2")
    with wave.open(str(DEST / (name + ".wav")), "wb") as out:
        out.setparams((1, 2, RATE, len(pcm), "NONE", "not compressed"))
        out.writeframes(pcm.tobytes())


def sole_in_water(seed):
    rng = np.random.default_rng(seed)
    t = np.arange(int(.42 * RATE)) / RATE
    # Heel load on pavement, water displaced sideways, then a shorter toe release.
    pressure = np.sin(2 * np.pi * (66 * t + 1.15 * (1 - np.exp(-30*t)))) * np.exp(-30*t)
    noise = rng.standard_normal(len(t))
    grain = np.convolve(noise, np.ones(11) / 11, "same") - np.convolve(noise, np.ones(63) / 63, "same")
    spray = grain * (1 - np.exp(-120*t)) * np.exp(-18*t)
    step = .72 * pressure + 1.50 * spray
    for onset in np.sort(rng.uniform(.024, .26, 23)):
        age = np.maximum(t - onset, 0)
        hz = rng.uniform(520, 2150)
        # Differently sized air cavities oscillate briefly as the sole leaves the film.
        phase = 2*np.pi*hz*(age - .0032 * (1 - np.exp(-65*age)))
        step += rng.uniform(.042, .16) * np.sin(phase) * np.exp(-age*rng.uniform(85, 170)) * (1-np.exp(-750*age))
    return step


def drawer_stop():
    rng = np.random.default_rng(1903)
    t = np.arange(int(.24 * RATE)) / RATE
    signal = np.zeros_like(t)
    for f, weight, decay in [(139, .60, 41), (319, .34, 65), (527, .17, 76), (1840, .064, 63)]:
        signal += weight * np.sin(2*np.pi*f*t) * np.exp(-decay*t)
    tap = np.maximum(t - .031, 0)
    signal += .22 * np.sin(2*np.pi*710*tap) * np.exp(-130*tap)
    return signal + .16 * rng.standard_normal(len(t)) * np.exp(-205*t)


def handled_props():
    t = np.arange(int(.32 * RATE)) / RATE
    noise = np.random.default_rng(801).standard_normal(len(t))
    # A short wooden tap and a softer rebound. The wire ear rings higher than the pencil.
    pencil = (.75*np.sin(2*np.pi*680*t) + .30*np.sin(2*np.pi*1410*t)) * np.exp(-103*t)
    rebound = np.maximum(t-.037, 0)
    pencil += .19*np.sin(2*np.pi*590*rebound)*np.exp(-110*rebound) + .18*noise*np.exp(-285*t)
    clip = (.58*np.sin(2*np.pi*2080*t)*np.exp(-60*t) + .25*np.sin(2*np.pi*3183*t)*np.exp(-103*t))
    clip += .19*noise*np.exp(-240*t)
    fibres = np.convolve(noise, np.ones(5)/5, "same") - np.convolve(noise, np.ones(35)/35, "same")
    gauze = fibres * (np.exp(-((t-.081)/.038)**2) + .44*np.exp(-((t-.191)/.047)**2))
    return (("PencilTap", pencil, .45), ("ClipTouch", clip, .38), ("GauzeFold", gauze, .31))


if __name__ == "__main__":
    for i, seed in enumerate((1701, 1702, 1703), start=1):
        save(f"CH01_SoleWater_{i}", sole_in_water(seed), .67)
    save("CH01_DrawerStop", drawer_stop(), .57)
    for name, signal, peak in handled_props():
        save("CH01_" + name, signal, peak)

