"""Generate a periodic linear material data tile. No source photographs or colour texture."""
from pathlib import Path
import numpy as np
from PIL import Image

SIZE = 1024
TARGET = Path(__file__).resolve().parents[1] / "Prototype/Assets/CTCC/Art/Resources/AnSinhFinish.png"


def generate():
    rng = np.random.default_rng(71205)
    n = SIZE
    freq = np.fft.fftfreq(n)
    x2, y2 = freq[None, :] ** 2, freq[:, None] ** 2

    def band(low, high, aspect=1.0):
        # Periodic band-pass: elongated strokes of the float, pores and binder.
        rad = (x2 * aspect**2 + y2) * (n / high)**2
        power = np.exp(-rad) * (1.0 - np.exp(-rad * (high / low)**2))
        noise = np.fft.fft2(rng.standard_normal((n, n)))
        value = np.fft.ifft2(noise * power).real
        return value / value.std()

    fine = band(65, 380)
    medium = band(12, 92)
    mottling = band(3, 24)
    strokes = band(32, 135, 11)
    pits = np.clip((fine + medium * .46 - 1.65) * .84, 0, 1)
    pores = np.clip((medium + mottling * .4 - 1.9) * 1.36, 0, 1)
    relief = medium * .48 + strokes * .17 + fine * .13 - pores * 1.38 - pits * .87
    dx = np.roll(relief, 1, axis=1) - np.roll(relief, -1, axis=1)
    dy = np.roll(relief, -1, axis=0) - np.roll(relief, 1, axis=0)
    pigment = .54 + .08 * medium + .076 * mottling + .045 * fine + .045 * strokes - .44 * pores - .32 * pits

    # Wiped patches and small families of interrupted hairline scuffs.
    wear = .36 + band(4, 21) * .13 + band(26, 152, 3) * .067
    marks = np.zeros_like(wear)
    for _ in range(320):
        cx, cy = rng.uniform(0, n, 2)
        angle = rng.uniform(-np.pi, np.pi)
        a, b = np.cos(angle), np.sin(angle)
        length = rng.uniform(12, 132)
        curve = rng.uniform(-.08, .08)
        for _ in range(rng.integers(1, 5)):
            t = np.linspace(-.5, .5, int(length * 2))
            shift = rng.normal(0, 4) + curve * length * t**2
            x = np.rint(cx + a*length*t - b*shift).astype(int) % n
            y = np.rint(cy + b*length*t + a*shift).astype(int) % n
            value = rng.uniform(.28, .9) * (1 - 4*t**2) * np.clip(.7 + fine[y, x]*.21, 0, 1)
            np.maximum.at(marks, (y, x), value)
    packed = np.stack((.5 + dx * .32, .5 + dy * .32, pigment, wear + marks), axis=2)
    return np.rint(255 * np.clip(packed, 0, 1)).astype(np.uint8)


if __name__ == "__main__":
    Image.fromarray(generate()).save(TARGET)
    print(TARGET)
