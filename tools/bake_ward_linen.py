"""Native 4096² seamless cotton for wards and stretcher linen (metre-scale repeat).
No photographic inputs. Thread pitch, jacquard-free warp/weft, residual press
creases and uneven dye share a common phase. Work in strips with a derivative apron.
"""
import argparse
from pathlib import Path

import numpy as np
from bake_material_relief import TEX, normal_rgb, save_png, sat, smooth


def bake(out):
    n = 4096
    color = np.empty((n,n,3), np.uint8)
    normal = np.empty_like(color)
    mask = np.empty((n,n,4), np.uint8)
    u = np.arange(n,dtype=np.float32)[None,:]*(2*np.pi/n)
    rng = np.random.default_rng(10507)
    # Irregular yarn thickness is fixed along each spool, continuous across repeats.
    yarn_x = rng.uniform(.8,1.19,1024).astype(np.float32)
    yarn_y = rng.uniform(.8,1.19,928).astype(np.float32)
    for row in range(0,n,128):
        v = (np.arange(row-1,row+129,dtype=np.float32)[:,None] % n)*(2*np.pi/n)
        # Twists of the warp and weft remain locked together at every crossing.
        warp = 1024*u+.64*np.sin(v*6+np.cos(3*u))+.33*np.cos(62*u+12*v)
        weft = 928*v+.86*np.sin(u*4+np.sin(7*v))+.39*np.cos(41*v+13*u)
        wx = np.cos(warp*.5)
        wy = np.cos(weft*.5)
        sx = wx*wx*yarn_x[np.rint(warp/(2*np.pi)).astype(int) % 1024]
        sy = wy*wy*yarn_y[np.rint(weft/(2*np.pi)).astype(int) % 928]
        over = .5+.5*wx*wy
        weave = sx*over+sy*(1-over)
        fibre = np.sin(warp*1.5+v*399)*over + np.cos(weft*1.5+u*313)*(1-over)
        # Broad bias tension and soft, interrupted folds, separate from the drape mesh.
        wash = .48*np.sin(3*u+v+np.sin(6*v))+.32*np.cos(9*v-u)+.20*np.sin(19*u+7*v)
        diagonal = 13*u-7*v+1.6*np.sin(4*v+u)+.7*np.cos(3*u-5*v)+.18*np.sin(37*u+8*v)
        break_line = np.cos(diagonal)
        pressure = smooth(-.45,.85,np.sin(2*u+3*v)+.48*np.cos(17*u-4*v))
        valley = np.exp(-9*(1-break_line))*pressure
        ridge = np.exp(-8*(1-np.cos(diagonal-.48)))*pressure
        crease = np.sin(51*v+8*u+3*wash+.75*np.cos(u*47+v*10))
        h = .44*weave+.052*fibre + 1.51*ridge-2.03*valley + .31*crease
        dx = .5*(np.roll(h,1,axis=1)-np.roll(h,-1,axis=1))
        dy = .5*(np.roll(h,-1,axis=0)-np.roll(h,1,axis=0))
        sl = slice(row, row+128)
        normal[sl] = normal_rgb(dx[1:-1],dy[1:-1])
        light = 19*(weave-.5)+3*fibre+4.2*wash+2.4*crease-6*valley
        for i, base in enumerate((194,199,181)):
            color[sl,:,i] = np.rint(base + light[1:-1]).clip(0,255).astype(np.uint8)
        mask[sl,:,0] = 0
        mask[sl,:,1] = 255*sat(.795+.137*weave[1:-1]-.08*valley[1:-1])
        mask[sl,:,2] = 255*sat(.46+.19*h[1:-1])
        mask[sl,:,3] = 255*sat(.061+.057*weave[1:-1]+.018*wash[1:-1]+.041*ridge[1:-1])
    for channel, data in (("Color",color),("Mask",mask),("Normal",normal)):
        save_png(out/("WardLinen_"+channel+".png"), data)


if __name__ == "__main__":
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--output", type=Path, default=TEX)
    output = ap.parse_args().output
    output.mkdir(exist_ok=True,parents=True)
    bake(output)
