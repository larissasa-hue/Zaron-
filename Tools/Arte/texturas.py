"""Gera as texturas do ZARON (cor, relevo e máscara metal/brilho). Uso: python3 texturas.py PASTA"""
import sys, numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates
from scipy.spatial import cKDTree

OUT = sys.argv[1]
rng = np.random.default_rng(11)

def fbm(n, beta=1.8, lo=2, hi=1e9, ax=1.0, ay=1.0):
    """Ruído fractal que se repete sem emenda, de 0 a 1."""
    f = np.fft.fftfreq(n) * n
    r = np.sqrt((f[:, None] * ay) ** 2 + (f[None] * ax) ** 2); r[0, 0] = 1
    s = np.fft.fft2(rng.standard_normal((n, n))) * r ** (-beta / 2 - .5) * (r >= lo) * (r <= hi)
    a = np.real(np.fft.ifft2(s)); a = (a - a.mean()) / a.std()
    return np.clip(a * .2 + .5, 0, 1)

def blur(a, s): return gaussian_filter(a, s, mode='wrap')
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): return a + (b - a) * t[..., None]
def col(*c): return np.array(c, float)

def cells(n, k, jitter=.8, sx=1, sy=1):
    """Células de Voronoi que se repetem: distância à borda e índice."""
    g = np.stack(np.meshgrid(np.arange(k * sx), np.arange(k * sy)), -1).reshape(-1, 2) + .5
    g = (g + (rng.random(g.shape) - .5) * jitter) / [k * sx, k * sy]
    pts = np.concatenate([g + [i, j] for i in (-1, 0, 1) for j in (-1, 0, 1)])
    y, x = np.mgrid[0:n, 0:n] / n
    d, i = cKDTree(pts).query(np.stack([x, y], -1).reshape(-1, 2), k=2)
    return (d[:, 1] - d[:, 0]).reshape(n, n), (i[:, 0] % len(g)).reshape(n, n), len(g)

def save(name, color, height, metal, smooth, strength):
    n = height.shape[0]
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength * n / 512
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength * n / 512
    # Linha 0 é o topo da imagem; o eixo V cresce para cima.
    nm = np.stack([-dx, dy, np.ones_like(dx)], -1); nm /= np.linalg.norm(nm, axis=-1, keepdims=True)
    b = lambda a: (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)
    cavity = np.clip(.75 + (height - blur(height, n / 60)) * 1.6, .35, 1.15)
    Image.fromarray(b(color * cavity[..., None])).save(f'{OUT}/{name}_cor.jpg', quality=90)
    Image.fromarray(b(nm * .5 + .5)).save(f'{OUT}/{name}_relevo.png')
    m = np.ones((n, n)) * metal; s = np.ones((n, n)) * smooth
    Image.fromarray(np.dstack([b(m), b(m), b(m), b(s)])).save(f'{OUT}/{name}_mascara.png')

def scratches(n, count, length):
    a = np.zeros((n, n))
    for _ in range(count):
        p = rng.random(2) * n; t = rng.normal(.6, .7); L = int(rng.exponential(length)) + 5
        s = np.arange(L); q = np.cos(s / L * np.pi - np.pi / 2) * rng.random()
        a[(p[1] + np.sin(t) * s).astype(int) % n, (p[0] + np.cos(t) * s).astype(int) % n] = q
    return a

def aco():
    n = 1024; big, mid, fine = fbm(n, 2.2), fbm(n, 1.6, 8), fbm(n, .6, 40)
    dents = step(.45, .8, blur(fbm(n, 1.2, 6, 30), 5)); scr = blur(scratches(n, 700, 70), .6)
    rust = step(.60, .80, big * .6 + mid * .4 + dents * .08)
    c = mix(col(.40, .40, .42) * (.72 + .5 * mid[..., None]), col(.23, .115, .06) * (.6 + .9 * fine[..., None]), rust * .85)
    c += scr[..., None] * .25
    save('Aco', c, .5 - dents * .07 - scr * .3 + fine * .03 + rust * fine * .22, .95 - rust * .85, .60 - rust * .42 - mid * .18 + scr * .1, 5)

def bronze():
    n = 1024; big, mid, fine = fbm(n, 2.2), fbm(n, 1.5, 8), fbm(n, .6, 40)
    ver = step(.50, .66, big * .55 + mid * .45); scr = blur(scratches(n, 300, 60), .6)
    c = mix(col(.40, .25, .11) * (.65 + .6 * mid[..., None]), col(.13, .27, .23) * (.6 + .8 * fine[..., None]), ver * .9)
    save('Bronze', c + scr[..., None] * .15, .5 + ver * fine * .4 - scr * .3 + mid * .15, .9 - ver * .8, .55 - ver * .35 - mid * .15, 5)

def tecido():
    n = 512; y, x = np.mgrid[0:n, 0:n] / n; k = 64
    a = np.sin(x * k * 2 * np.pi); b = np.sin(y * k * 2 * np.pi)
    weave = np.where(np.sign(np.sin(x * k * np.pi)) * np.sign(np.sin(y * k * np.pi)) > 0, np.abs(a), np.abs(b))
    folds, dirt = fbm(n, 2.4, 2, 12), fbm(n, 1.6)
    c = (.62 + .25 * weave + .25 * (dirt - .5))[..., None] * col(1, .97, .93)
    c = mix(c, c * col(.45, .38, .32), step(.55, .8, dirt) * .8)
    save('Tecido', c, weave * .16 + folds * .9, 0, .12, 6)

def couro():
    n = 512; e, i, m = cells(n, 34); big, fine = fbm(n, 2), fbm(n, .8, 30)
    grain = step(0, .012, e); wear = step(.55, .75, big)
    c = mix(col(.17, .095, .055) * (.7 + .6 * big[..., None]), col(.36, .22, .13), wear * grain * .7)
    save('Couro', c, grain * .35 + fine * .12 + big * .3, 0, .38 - wear * .1 - fine * .1, 5)

def pele():
    n = 1024; big, mid, fine = fbm(n, 2.2), fbm(n, 1.4, 10), fbm(n, .7, 50)
    vein = np.exp(-((fbm(n, 1.7, 5, 60) - .5) / .012) ** 2); vein = blur(vein, 1.5)
    e, _, _ = cells(n, 110); wr = step(0, .004, e)
    sore = step(.62, .76, mid * .6 + big * .4)
    c = mix(col(.42, .37, .31), col(.30, .31, .25), step(.35, .7, big)) * (.75 + .45 * fine[..., None])
    c = mix(c, col(.20, .13, .16), vein * .55); c = mix(c, col(.24, .055, .04), sore * .85)
    save('Pele', c, .4 + wr * .035 + vein * .16 + fine * .06 - sore * .20 + mid * .16, 0, .34 + sore * .32 - fine * .1, 5)

def osso():
    n = 512; big, st, fine = fbm(n, 2), fbm(n, 1.3, 6, ax=.25, ay=2), fbm(n, .7, 40)
    crack = np.exp(-((fbm(n, 1.5, 4, 50) - .5) / .010) ** 2)
    c = mix(col(.60, .53, .40), col(.28, .20, .12), step(.42, .72, big * .6 + st * .4)) * (.8 + .3 * fine[..., None])
    c = mix(c, col(.12, .08, .05), crack * .7)
    save('Osso', c, .5 + st * .3 - crack * .5 + fine * .1, 0, .33, 5)

def madeira():
    n = 512; y, x = np.mgrid[0:n, 0:n] / n; w = fbm(n, 2.2, 2, 10)
    ring = .5 + .5 * np.sin((y * 14 + w * 5) * 2 * np.pi); st = fbm(n, 1.1, 8, ax=.12, ay=2.2)
    crack = step(.66, .74, st)
    c = mix(col(.24, .155, .095), col(.12, .075, .045), np.clip(ring * .5 + st * .6 - .1, 0, 1)); c = mix(c, col(.03, .02, .015), crack)
    save('Madeira', c, ring * .15 + st * .3 - crack * .5, 0, .2, 6)

def pedra():
    n = 1024; big, mid, fine = fbm(n, 2.1), fbm(n, 1.5, 6), fbm(n, .7, 40)
    pits = step(.60, .74, fbm(n, 1, 16, 90)); crack = np.exp(-((fbm(n, 1.9, 3, 80) - .5) / .005) ** 2) * step(.5, .62, big)
    moss = step(.60, .76, fbm(n, 1.8))
    c = mix(col(.36, .345, .33), col(.24, .225, .22), big) * (.75 + .5 * fine[..., None])
    c = mix(c, col(.13, .15, .075) * (.6 + .8 * fine[..., None]), moss * .55); c = mix(c, col(.06, .055, .05), np.clip(pits * .5 + crack, 0, 1))
    save('Pedra', c, .5 + mid * .5 + fine * .16 - pits * .3 - crack * .5, 0, .22 - fine * .1, 6)

def stones(n, edge, idx, count, gap, name, wet):
    big, mid, fine = fbm(n, 2.1), fbm(n, 1.5, 8), fbm(n, .7, 40)
    warp = (fbm(n, 1.2, 10) - .5) * gap * 1.2
    body = step(gap * .5, gap * 1.9, edge + warp); top = step(gap * .5, gap * 5, edge + warp)
    tone = rng.random(count)[idx]; hue = rng.random(count)[idx]; lift = rng.random(count)[idx]
    crack = np.exp(-((fbm(n, 1.9, 3, 90) - .5) / .0045) ** 2) * step(.45, .6, fbm(n, 2)) * body
    chips = step(.62, .72, fbm(n, 1.1, 14, 90)) * body
    c = mix(col(.31, .295, .285), col(.33, .27, .225), hue) * (.62 + .55 * tone[..., None]) * (.78 + .45 * fine[..., None])
    c = mix(c, c * .62, step(.5, .75, big)); mud = col(.075, .062, .050) * (.6 + .8 * fine[..., None])
    c = mix(mud, c, body); c = mix(c, mud, np.clip(crack + chips * .35, 0, 1))
    h = body * .25 + top * .28 + lift * .16 * body + mid * .20 + fine * .06 - crack * .25 - chips * .12
    puddle = step(.64, .74, fbm(n, 2.6)) * wet; h = h * (1 - puddle * .8) + .55 * puddle * .8
    save(name, c * (1 - .35 * puddle[..., None]), h, 0, .16 + .08 * top + puddle * .40, 6)

def blocks(n, rows, per, jitter):
    y, x = np.mgrid[0:n, 0:n] / n; edge = np.zeros((n, n)); idx = np.zeros((n, n), int); base = 0
    for r in range(rows):
        cuts = np.sort((np.arange(per) + (r % 2) * .5 + (rng.random(per) - .5) * jitter) / per % 1)
        m = (y * rows).astype(int) == r; xs = x[m]; k = np.searchsorted(cuts, xs)
        d = np.min([np.abs((xs - c + .5) % 1 - .5) for c in cuts], 0); v = (y[m] * rows) % 1
        edge[m] = np.minimum(d, np.minimum(v, 1 - v) / rows); idx[m] = base + k % per; base += per
    return edge, idx, base

def piso():
    n = 1024; e, i, c = blocks(n, 4, 3, .45); stones(n, e, i, c, .006, 'Piso', 1)
def muro():
    n = 1024; e, i, c = blocks(n, 8, 4, .4); stones(n, e, i, c, .005, 'Muro', .25)

def fogo():
    n = 128; y, x = np.mgrid[0:n, 0:n] / n * 2 - 1; r = np.sqrt(x * x + y * y)
    a = step(1, 0, r) ** 1.5 * np.clip(.55 + 1.1 * (fbm(n, 1.6) - .25), 0, 1)
    Image.fromarray(np.dstack([np.full((n, n), 255, np.uint8)] * 3 + [(np.clip(a, 0, 1) * 255).astype(np.uint8)])).save(f'{OUT}/Nevoa.png')

for f in (aco, bronze, tecido, couro, pele, osso, madeira, pedra, piso, muro, fogo): f(); print(f.__name__)
