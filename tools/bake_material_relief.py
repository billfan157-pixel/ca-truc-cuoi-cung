"""An Sinh surface relief. Run after the Cycles atlas export, before importing.

python tools/bake_material_relief.py --source output/cycles --only LOC03_WardBed
Use a fresh export or a read-only snapshot of the original atlas normals and
masks. Color is sampled only to classify a finish. Keep the original UVs, AO
rays, tangent bake and separate R/B gloss. All lengths below are in bake texels.
"""
import argparse
from pathlib import Path
from zlib import crc32

import numpy as np
from PIL import Image, PngImagePlugin

TEX = Path(__file__).resolve().parents[1] / "Prototype/Assets/CTCC/Art/Textures"
LARGE = {"CAMPUS2_RealArchKit", "CAMPUS2_RealMainInfra", "CAMPUS2_RealVN2005Ward",
         "LOC03_WardBed", "LOC03_WardBedLived", "LOC03_WardBedCaregiver", "LOC03_Ward102Bed"}
PACKED = LARGE | {
    "LOC02_CounterTop", "LOC02_CounterBody", "LOC02_DeskDrawer", "B1_MorgueColdBank",
    "B1_AutopsyTable", "LOC03_Curtain", "LOC03_BedsideCab", "LOC03_MedCabinet",
    "LOC03_IVStand", "LOC04_ServiceDoor",
    "HALL_Handrail", "HALL_HandrailShort", "LOC03_WardDoorFrame", "LOC03_WardDoorLeaf",
}
# Do not add grain to signage, moving ink, story evidence or already sculpted surfaces.
SKIP = {"LOC01_DirectoryBoard", "LOC01_KAGroundPrints", "LOC01_GatehousePrints",
        "LOC01_MotorbikeDecals", "LOC01_TreeBark", "LOC01_PorticoDetails", "HALL_FloorMap",
        "HALL_BladeSign", "STAFF_BedBoard", "LOC02_WallClock", "LOC02_Notices",
        "LOC02_RosterBoard", "LOC02_DutyBook", "LOC02_DeskProps", "LOC02_SpareBattery",
        "LOC02_Plant", "LOC03_Bed4Trace", "LOC03_Clipboard", "LOC03_StorePayoff",
        "LOC03_PatientBag", "LOC03_WashbasinMat", "LOC03_ThermosMug", "LOC04_XRayViewer"}
PREFIXES = ("B1_", "CAMPUS_", "CAMPUS2_", "HALL_", "LOC01_", "LOC02_", "LOC03_",
            "LOC04_", "LOC08_", "STAFF_", "UPPER_", "URBAN_")


def sat(x):
    return np.clip(x, 0, 1)


def smooth(a, b, v):
    t = sat((v - a) / (b - a))
    return t*t*(3 - 2*t)


def resize(a, w, h):
    return np.asarray(Image.fromarray(a).resize((w, h), Image.Resampling.BICUBIC))


def low(a, pitch):
    n, m = a.shape
    return resize(resize(a, max(2, m//pitch), max(2, n//pitch)), m, n)


def field(rng, n, x, y=None):
    """Bicubic random knots with independent warp and weft pitches."""
    knots = rng.standard_normal((max(2, round(n/(y or x))), max(2, round(n/x))), dtype=np.float32)
    return resize(knots, n, n)


def save_png(path, array):
    # Avoid a second application to a post-processed export.
    meta = PngImagePlugin.PngInfo()
    meta.add_text("CTCC", "relief-v1")
    Image.fromarray(array).save(path, compress_level=3, pnginfo=meta)


def normal_rgb(dx, dy):
    inv = 127.5 / np.sqrt(1 + dx*dx + dy*dy)
    out = np.empty((*dx.shape, 3), np.uint8)
    out[:,:,0] = np.clip(128 + dx*inv, 0, 255)
    out[:,:,1] = np.clip(128 + dy*inv, 0, 255)
    out[:,:,2] = np.minimum(255, 128 + inv)
    return out


def finishes(key, rgb, mask):
    # No relief in unoccupied UV islands. Cycles dilates the true edge colors.
    valid = smooth(.006, .04, rgb.max(2))
    metal = smooth(.19, .63, mask[:,:,0])
    matte = 1 - smooth(.16, .39, mask[:,:,3])
    dielectric = (1-metal)*valid
    textile = np.zeros_like(valid)
    if any(k in key for k in ("WardBed", "Curtain", "Linen", "WardLife", "VN2005Ward",
                              "Stretcher", "SoapAndTowel", "Chair", "BedsideThings", "Ambulance")):
        textile = matte * dielectric
    warm = smooth(.025, .12, rgb[:,:,0]-rgb[:,:,2])
    timber = np.zeros_like(valid)
    if any(k in key for k in ("Door", "Desk", "Cab", "Counter", "Drawer", "Rack", "Admin",
                              "Arch", "Bench", "House", "Office", "Stair", "Shelf", "Shophouse",
                              "Briefing", "LabBench", "Archive", "Handrail", "KF_Bay", "WardLife")):
        timber = warm * (dielectric-textile)
    mineral = np.zeros_like(valid)
    if any(k in key for k in ("Arch", "Ground", "Facade", "Breeze", "Curb", "Bench", "Planter",
                              "Steps", "Canopy", "Chimney", "Pilaster", "House", "Collective", "Bay")):
        mineral = (dielectric-textile-timber) * (1-smooth(.3,.62,mask[:,:,3]))
    return valid, metal, textile, timber, mineral


def height_field(key, rng, rgb, m):
    """Layer waviness, finish-specific damage, embossed joints and local depressions."""
    n = len(m)
    valid, metal, cloth, wood, stone = finishes(key, rgb, m)
    fine = field(rng, n, 2.4)
    mid = field(rng, n, 8)
    broad = field(rng, n, 31)
    # Rolled enamel: shallow orange peel with pitting concentrated in worn patches.
    pits = smooth(1.16, 2.05, fine*.75 + mid*.48 + broad*.23)
    enamel = mid*.36 + broad*.68 + fine*.088 - pits*.49
    # Brushed stock and pressed steel. Keep factory flats and sharp highlights.
    brush = field(rng, n, 2.0, 39)
    scuff = field(rng, n, 27, 2.4)
    steel = .21*mid + .39*broad + .102*brush - .29*smooth(1.23,2.25, scuff+.31*mid)
    h = enamel + metal * (steel-enamel)
    if stone.max() > 0:
        render = mid*.57 + broad*.88 + fine*.17 - .58*pits
        render += .33*smooth(-.25,.11,mid+broad*.53+fine*.17)
        h += stone*(render-enamel)
    if wood.max() > 0:
        x = np.arange(n, dtype=np.float32)[None,:]
        rings = np.sin(x*.52 + field(rng,n,31,117)*2.6 + mid*.12)
        grain = field(rng, n, 3.1, 53)
        timber = .17*rings + grain*.23 + broad*.57 + mid*.21 - smooth(.55,1.,rings)*.14
        timber -= smooth(1.32,2.17,brush + grain*.64)*.37
        h += wood*(timber-enamel)
    if cloth.max() > 0:
        x = np.arange(n, dtype=np.float32)[None,:]
        y = x.T
        sweep = field(rng,n,16,75)
        # Gathered ridges with asymmetric crests; plain weave fades in the mip chain.
        phase = x*.093 + y*.028 + 1.67*broad + .45*sweep
        fold = np.sin(phase) + .34*np.sin(phase*2+.8)
        tension = smooth(-.9,.8,field(rng,n,71))
        weave = np.sin(x*1.64+.31*mid)*np.sin(y*1.49+.27*sweep)
        fabric = 1.28*fold*(.34+.66*tension) + .52*sweep + .38*mid + .155*weave + .06*fine
        h += cloth*(fabric-enamel)
    # Dark AO is a contact cue only. Do not emboss printed color or the atlas border.
    ao = m[:,:,1]
    joint = low(metal, 3)
    bead = 4*joint*(1-joint)*smooth(.15,.44,low(ao,3)) * (1-cloth)
    h += .54*bead*(1+.22*fine) - .86*sat(low(ao, 7) - ao)
    # Feather changes of finish and clamp steep slopes after composing with the original.
    return h, valid, metal, cloth, wood, stone


def print_islands(mask):
    # hero_lib._print_material uses a dielectric sheet with roughness 0.78.
    # Only protect uniform patches. A single texel with the same gloss is
    # common in paint or stone. Include matching edge texels one block out.
    ink = (mask[:,:,0] == 0) & (np.rint(mask[:,:,3]*255) == 56)
    blocks = ink.reshape(len(mask)//8, 8, -1, 8).all(axis=(1,3))
    if not blocks.any():
        return None
    padded = np.pad(blocks, 1)
    border = np.logical_or.reduce([padded[i:i+len(blocks), j:j+len(blocks)]
                                    for i in range(3) for j in range(3)])
    return ink & border.repeat(8, axis=0).repeat(8, axis=1)


def bake(key, src, dst, rng):
    def load(suffix):
        p = src / (key+suffix+".png")
        if not p.exists() and suffix in ("B_Color","B_Mask") and key not in PACKED:
            p = TEX / p.name
        if not p.exists() and suffix == "B_Color":
            p = TEX / p.name
        with Image.open(p) as im:
            if im.info.get("CTCC"):
                raise ValueError(f"Expected a fresh Cycles input: {p}")
            return np.asarray(im, np.float32) / 255

    base = load("_Normal")[:,:,:3]*2-1
    m = load("B_Mask")
    rgb = load("B_Color")[:,:,:3]
    n = len(m)
    if n % 8 or m.shape != (n,n,4) or rgb.shape != base.shape or base.shape != (n,n,3):
        raise ValueError("Unmatched atlas channels: " + key)
    h, valid, metal, cloth, wood, stone = height_field(key, rng, rgb, m)
    del rgb
    ink = print_islands(m)
    if ink is not None:
        valid[ink] = 0
    if key in ("LOC03_WardSink", "CAMPUS2_IntWashSink"):
        # Glazed porcelain keeps a broad, continuous highlight when wet.
        valid *= 1-.74*smooth(.45, .72, m[:,:,3])*(1-metal)
    if key in PACKED:
        # Signed convexity from local mean curvature. Keep ray-traced AO and
        # metal untouched outside the relief footprint, never replace R with B.
        curve = np.clip((h-low(h,4))*.67 + (h-low(h,11))*.24, -1, 1)*valid
        cavity = sat(-curve)
        crest = sat(curve)
        for layer in ("B", "R"):
            mask = m.copy() if layer == "B" else load("R_Mask")
            if mask[:,:,2].max() > 0:
                raise ValueError("Mask blue is in use: " + key)
            mask[:,:,1] *= 1-cavity*(.21 if layer=="R" else .13)
            mask[:,:,2] = sat(.50+.20*h)*valid
            if ink is not None:
                mask[ink, 2] = .50
            wear = (crest*.12-cavity*.19)*(1-.52*cloth)
            mask[:,:,3] = np.clip(mask[:,:,3]+wear*(1 if layer=="R" else .59),.04,.96)
            save_png(dst/(key+layer+"_Mask.png"), np.rint(mask*255).astype(np.uint8))
            del mask
        del curve, cavity, crest, wear
    # Image rows run down, Unity tangent +V runs up. Compose partial derivatives,
    # retaining bevels baked in Cycles even along mirrored shell boundaries.
    dy, dx = np.gradient(h)
    z = np.maximum(base[:,:,2],.24)
    dx = base[:,:,0]/z - valid*np.clip(dx,-.56,.56)
    dy = base[:,:,1]/z + valid*np.clip(dy,-.56,.56)
    del m, base, z, h
    if key in LARGE:
        # Synthesize the final frequency band at 4096. Two noise bands, a brushed
        # lay and crossed threads share the same UV lattice as the 2K control maps.
        size = 4096
        dx, dy = resize(dx,size,size), resize(dy,size,size)
        peak = resize(valid*(.051 + .046*stone + .021*wood - .022*metal),size,size)
        fine = field(rng,size,1.72)*peak
        del peak
        fine += field(rng,size,1.6,28)*resize(.073*metal,size,size)
        if cloth.max() > 0:
            x = np.arange(size,dtype=np.float32)[None,:]
            fine += resize(.086*cloth,size,size)*np.sin(x*1.79)*np.sin(x.T*1.67)
        if ink is not None:
            # Keep the Cycles fibre bump. Prevent high frequency bristle and
            # weave slopes bleeding onto the printed pixels at the 4K boundary.
            allowed = ~ink.repeat(2,axis=0).repeat(2,axis=1)
        else:
            allowed = 1
        dy = dy + np.gradient(fine,axis=0)*allowed
        dx = dx - np.gradient(fine,axis=1)*allowed
        del fine
    save_png(dst/(key+"_Normal.png"), normal_rgb(dx,dy))


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--source", type=Path, required=True)
    ap.add_argument("--output", type=Path, default=TEX)
    ap.add_argument("--only", nargs="+")
    args = ap.parse_args()
    if args.source.resolve() == args.output.resolve():
        ap.error("Keep the Cycles exports separate from the finished maps")
    args.output.mkdir(exist_ok=True, parents=True)
    keys = args.only or sorted(p.stem[:-7] for p in args.source.glob("*_Normal.png")
                               if p.name.startswith(PREFIXES) and p.stem[:-7] not in SKIP)
    if not keys:
        ap.error("No Cycles normals found")
    for i, key in enumerate(keys):
        if key in SKIP or not key.startswith(PREFIXES):
            ap.error("Unsupported finish: " + key)
        bake(key, args.source, args.output, np.random.default_rng(crc32(key.encode())))
        print(f"{i+1}/{len(keys)} {key}", flush=True)


if __name__ == "__main__":
    main()
