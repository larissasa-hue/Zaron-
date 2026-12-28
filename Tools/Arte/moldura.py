"""Desenha as molduras das janelas, dos botões e dos quadros da mochila.
Uso, na raiz do projeto: python3 Tools/Arte/moldura.py Assets/Zaron/Resources/Zaron/Texturas"""
import sys, numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as blur
OUT = sys.argv[1]; R = np.random.default_rng(7)
def grain(h, w, s): n = blur(R.standard_normal((h, w)), s, mode='wrap'); return n / n.std()
def shade(H, k): gy, gx = np.gradient(H * k); n = np.dstack([-gx, -gy, np.ones_like(H)]); return n / np.linalg.norm(n, axis=-1, keepdims=True)
def lit(n, p): L = np.array([-.45, -.70, .55]); L = L / np.linalg.norm(L); h = L + [0, 0, 1]; h = h / np.linalg.norm(h); return np.clip(n @ L, 0, 1), np.clip(n @ h, 0, 1) ** p
def frame(name, W, H, rim, corner, plain=False, gray=False):
    y, x = np.mgrid[0:H, 0:W].astype(float); ex, ey = np.minimum(x, W - 1 - x), np.minimum(y, H - 1 - y); d = np.minimum(ex, ey)
    # Cantos cortados, como chapa de ferro.
    cut_ = (ex + ey) / 1.414 - corner * .55; d = np.minimum(d, cut_); al = np.clip(d + .5, 0, 1)
    t = d / rim; hgt = np.where(t < 1, np.sin(np.clip(t, 0, 1) * np.pi) ** .7 * rim * .42, 0) + np.exp(-((d - rim * 1.45) / (rim * .13)) ** 2) * rim * .16
    metal = (t < 1) | (np.abs(d - rim * 1.45) < rim * .22)
    if not plain:   # rebite e chapa em cada canto
        r = np.hypot(ex - corner * .95, ey - corner * .95); plate = np.clip(corner * .80 - r, 0, 3) ; hgt = np.maximum(hgt, plate * 1.4 + np.sqrt(np.clip((corner * .34) ** 2 - r ** 2, 0, None)) * .75 - 2.2 * np.exp(-((r - corner * .56) / 2.2) ** 2)); metal |= r < corner * .80
    hgt = hgt + metal * grain(H, W, 1.2) * .16 + metal * grain(H, W, 5) * .30; n = shade(blur(hgt, .7), 1.0); dif, sp = lit(n, 22)
    old = np.clip(.5 + .32 * grain(H, W, 14) + .16 * grain(H, W, 3), 0, 1)[..., None]
    base = np.array([.80, .80, .80]) if gray else np.array([.66, .47, .24]) * old + np.array([.24, .20, .17]) * (1 - old)
    M = base * (.16 + .95 * dif[..., None]) + (np.array([1, 1, 1]) if gray else np.array([1, .86, .62])) * sp[..., None] * .55
    # Fundo: couro escuro, mais claro no meio e com sombra da moldura.
    g = grain(H, W, 1.6) * .30 + grain(H, W, 5) * .45 + grain(H, W, 30) * .5; gn, _ = lit(shade(g, .22), 10); fall = np.clip((d - rim) / (rim * 3.2), 0, 1)[..., None] ** .7
    bg = np.array([.052, .045, .046]) * (1 + .15 * grain(H, W, 30)[..., None]) * (.55 + .9 * gn[..., None]) * (.25 + .85 * fall)
    if plain and not gray: bg = bg * np.array([1.5, 1.25, 1.15]) * (1.25 - .55 * (y / H))[..., None]
    C = np.where(metal[..., None], M, bg); a = al if not plain or gray else np.where(d < rim, 1, .97) * al
    Image.fromarray((np.clip(np.dstack([C, a]), 0, 1) * 255 + .5).astype(np.uint8)).save(f'{OUT}/{name}.png'); print(name, W, H)
frame('Moldura', 1024, 1024, 13, 30); frame('Botao', 256, 128, 8, 11, True); frame('Quadro', 256, 256, 9, 9, True, True)
