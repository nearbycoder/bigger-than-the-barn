# Puts the tiles Bloodshot painted (build/tex) into the sheets the game loads. It only places channels and makes pictures to check by.
import sys, os, numpy as np
from PIL import Image
R = sys.argv[1]; T = R + "/build/tex"; A = R + "/game/Assets/Art"; D = 512
L = "metal planks bark leaf grass dirt gravel rock snow plaster brick cobble ashlar fieldstone thatch rooftile cloth fur feather leather wicker scales wheat moss_rock".split()
def rd(f, w, h, c): return np.fromfile(f"{T}/{f}", np.uint8).reshape(h, w, c)
def put(im, name): im.save(f"{A}/.{name}.tmp", "PNG", compress_level=6); os.replace(f"{A}/.{name}.tmp", f"{A}/{name}")
for kind, name in (("surface", "Surface.png"), ("bump", "Bump.png")):
    s = np.zeros((4 * D, 6 * D, 4), np.uint8); s[...] = (128, 128, 128 if kind == "surface" else 255, 200)
    for i, n in enumerate(L):
        if os.path.exists(f"{T}/{n}.{kind}"): s[i // 6 * D:i // 6 * D + D, i % 6 * D:i % 6 * D + D] = rd(f"{n}.{kind}", D, D, 4)
    put(Image.fromarray(s), name)
for f, w, h, c, name in (("noise.rgba", D, D, 4, "Noise.png"), ("caustics.grey", D, D, 1, "Caustics.png"), ("water.rgb", D, D, 3, "Water.png"), ("env.rgb", 1024, 512, 3, "Env.png")):
    if os.path.exists(f"{T}/{f}"): a = rd(f, w, h, c); put(Image.fromarray(a[..., 0] if c == 1 else a), name)
