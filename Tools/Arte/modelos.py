"""Esculpe os modelos do ZARON com funções de distância e grava arquivos .bytes.
Uso: python3 modelos.py PASTA [nomes...]   Coordenadas do Unity: X direita, Y cima, Z frente, em metros."""
import sys, struct, zlib, numpy as np, fast_simplification
from skimage.measure import marching_cubes
from scipy.ndimage import map_coordinates

OUT = sys.argv[1]; ONLY = sys.argv[2:]
LAT = np.random.default_rng(5).random((32, 32, 32)).astype(np.float32)
A = lambda *v: np.array(v, np.float32)

# ---------- formas básicas ----------
def noise(P, f, oct=3):
    r = 0; a = .5; t = 0
    for i in range(oct):
        r = r + a * (map_coordinates(LAT, (P * f * 2 ** i + 7.3 * i).T, order=1, mode='grid-wrap') - .5) * 2; t += a; a *= .5
    return r / t
def ln(v): return np.sqrt((v * v).sum(-1))
def ell(c, r):
    c, r = A(*c), A(*r)
    def f(P):
        q = (P - c) / r; k = ln(q); g = ln(q / r); return k * (k - 1) / np.maximum(g, 1e-6)
    return f
def cap(a, b, ra, rb=None):
    a, b = A(*a), A(*b); rb = ra if rb is None else rb; d = b - a; L = max(float(d @ d), 1e-9)
    def f(P):
        t = np.clip((P - a) @ d / L, 0, 1); return ln(P - a - t[:, None] * d) - (ra + (rb - ra) * t)
    return f
def box(c, h, r=.01, R=None):
    c, h = A(*c), A(*h) - r
    def f(P):
        p = P - c
        if R is not None: p = p @ R
        q = np.abs(p) - h; return ln(np.maximum(q, 0)) + np.minimum(q.max(-1), 0) - r
    return f
def cyl(c, r, h, r2=None, e=.01):
    r2 = r if r2 is None else r2
    def f(P):
        p = P - A(*c); t = np.clip((p[:, 1] + h) / (2 * h), 0, 1); a = np.hypot(p[:, 0], p[:, 2]) - (r + (r2 - r) * t) + e; b = np.abs(p[:, 1]) - h + e
        return np.minimum(np.maximum(a, b), 0) + np.hypot(np.maximum(a, 0), np.maximum(b, 0)) - e
    return f
def torus(c, R, r, ax=1):
    o = [i for i in range(3) if i != ax]
    def f(P): p = P - A(*c); return np.hypot(np.hypot(p[:, o[0]], p[:, o[1]]) - R, p[:, ax]) - r
    return f
def rot(x=0, y=0, z=0):
    x, y, z = np.radians([x, y, z]); cx, sx, cy, sy, cz, sz = np.cos(x), np.sin(x), np.cos(y), np.sin(y), np.cos(z), np.sin(z)
    return (np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]]) @ np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])).astype(np.float32)
def U(*fs): return lambda P: np.minimum.reduce([f(P) for f in fs])
def S(k, *fs):
    def f(P):
        d = fs[0](P)
        for g in fs[1:]:
            e = g(P); h = np.maximum(k - np.abs(d - e), 0) / k; d = np.minimum(d, e) - h * h * k * .25
        return d
    return f
def cut(a, b, k=.006): return lambda P: -S(k, lambda Q: -a(Q), b)(P)      # a menos b
def both(a, *bs, k=.006): return lambda P: -S(k, lambda Q: -a(Q), *[(lambda Q, b=b: -b(Q)) for b in bs])(P)
def half(n, d): n = A(*n) / np.linalg.norm(n); return lambda P: P @ n - d   # dentro: P.n < d
def grow(f, r): return lambda P: f(P) - r
def shell(f, off, th): return lambda P: np.abs(f(P) - off) - th
def rough(f, amp, freq, o=3): return lambda P: f(P) + noise(P, freq, o) * amp
def mirror(f): return lambda P: f(P * np.sign(np.where(P[:, :1] == 0, 1, P[:, :1])) ** A(1, 0, 0))
def line(ps, rs): rs = rs if hasattr(rs, '__len__') else [rs] * len(ps); return U(*[cap(ps[i], ps[i + 1], rs[i], rs[i + 1]) for i in range(len(ps) - 1)])
def move(f, t, R=None): t = A(*t); return lambda P: f((P - t) @ R if R is not None else P - t)

# ---------- esqueleto humano ----------
s35, c35 = np.sin(np.radians(35)), np.cos(np.radians(35))
SH = (.20, 1.49, 0); EL = (.20 + .30 * s35, 1.49 - .30 * c35, 0); WR = (EL[0] + .27 * s35, EL[1] - .27 * c35, 0); HA = (WR[0] + .09 * s35, WR[1] - .09 * c35, 0)
def m(p): return (-p[0], p[1], p[2])
BONES = [('Quadril', -1, (0, .98, 0)), ('Coluna', 0, (0, 1.10, 0)), ('Peito', 1, (0, 1.28, 0)), ('Pescoco', 2, (0, 1.55, 0)), ('Cabeca', 3, (0, 1.64, .01)),
    ('BracoE', 2, m(SH)), ('AntebracoE', 5, m(EL)), ('MaoE', 6, m(WR)), ('BracoD', 2, SH), ('AntebracoD', 8, EL), ('MaoD', 9, WR),
    ('CoxaE', 0, (-.10, .94, 0)), ('CanelaE', 11, (-.12, .51, .01)), ('PeE', 12, (-.135, .09, -.01)),
    ('CoxaD', 0, (.10, .94, 0)), ('CanelaD', 14, (.12, .51, .01)), ('PeD', 15, (.135, .09, -.01)),
    ('Capa1', 2, (0, 1.46, -.12)), ('Capa2', 17, (0, 1.08, -.20)), ('Capa3', 18, (0, .68, -.26))]
BI = {b[0]: i for i, b in enumerate(BONES)}
ENDS = {'Quadril': (0, .90, 0), 'Coluna': (0, 1.28, 0), 'Peito': (0, 1.52, 0), 'Pescoco': (0, 1.64, .01), 'Cabeca': (0, 1.84, .02), 'BracoE': m(EL), 'AntebracoE': m(WR), 'MaoE': m(HA), 'BracoD': EL, 'AntebracoD': WR, 'MaoD': HA,
    'CoxaE': (-.12, .51, .01), 'CanelaE': (-.135, .09, -.01), 'PeE': (-.15, .03, .15), 'CoxaD': (.12, .51, .01), 'CanelaD': (.135, .09, -.01), 'PeD': (.15, .03, .15), 'Capa1': (0, 1.08, -.20), 'Capa2': (0, .68, -.26), 'Capa3': (0, .2, -.32)}
BODY = [b[0] for b in BONES[:17]]; CAPE = ['Capa1', 'Capa2', 'Capa3']; LEGS = ['Quadril', 'CoxaE', 'CoxaD', 'CanelaE', 'CanelaD']

TILE = dict(Aco=.55, Bronze=.7, Tecido=.45, Couro=.35, Pele=.9, Osso=.4, Madeira=.8, Pedra=2.0, Muro=3.0, Piso=4.5)

class Part:
    def __init__(s, mat, f, lo, hi, h, tris, bone=None, tint=(1, 1, 1), glow=False, paint=None):
        s.mat, s.f, s.lo, s.hi, s.h, s.tris, s.bone, s.tint, s.glow, s.paint = mat, f, A(*lo), A(*hi), h, tris, bone, tint, glow, paint

def evalf(f, P):
    return np.concatenate([f(P[i:i + 400000]) for i in range(0, len(P), 400000)]) if len(P) else np.zeros(0)

def build(p, scene):
    n = np.ceil((p.hi - p.lo) / p.h).astype(int) + 1
    ax = [p.lo[i] + np.arange(n[i]) * p.h for i in range(3)]
    G = np.stack(np.meshgrid(*ax, indexing='ij'), -1).reshape(-1, 3).astype(np.float32)
    D = evalf(p.f, G).reshape(n)
    if D.min() > 0: raise SystemExit(f'vazio {p.mat} {p.bone}')
    D = np.pad(D, 1, constant_values=p.h)
    V, F, _, _ = marching_cubes(D, 0); V = (V - 1) * p.h + p.lo
    if len(F) > p.tris: V, F = fast_simplification.simplify(V.astype(np.float32), F.astype(np.int32), target_count=int(p.tris), agg=4)
    V = V.astype(np.float32); e = p.h * .6
    N = np.stack([evalf(p.f, V + A(*(e * (i == k) for k in range(3)))) - evalf(p.f, V - A(*(e * (i == k) for k in range(3)))) for i in range(3)], -1)
    N /= np.maximum(ln(N), 1e-6)[:, None]
    fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
    F = F[ln(fn) > 1e-12]; fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
    if (fn * N[F].mean(1)).sum() < 0: F = F[:, ::-1]; fn = -fn
    # Escurecimento nos vãos, calculado sobre o modelo inteiro.
    k = 1.0 if p.h < .03 else 3.0; ao = np.ones(len(V))
    if not p.glow:
        for d, w in ((.02, .30), (.05, .30), (.11, .25), (.2, .2)):
            ao -= w * np.clip(1 - evalf(scene, V + N * d * k) / (d * k), 0, 1)
    ao = np.clip(ao, .12, 1)
    C = np.ones((len(V), 4)); C[:, :3] = np.array(p.tint) * (1 if p.glow else (ao * (.88 + .24 * (noise(V, 4) + .5)))[:, None])
    if p.paint: C[:, :3] *= p.paint(V)
    C[:, 3] = 0 if p.glow else 1
    # Textura projetada pelo eixo dominante de cada triângulo.
    axis = np.abs(fn).argmax(1); key = F * 3 + axis[:, None]; uq, inv = np.unique(key, return_inverse=True); vi, va = uq // 3, uq % 3
    P = V[vi]; t = TILE[p.mat]; sg = np.sign(N[vi][np.arange(len(vi)), va]); sg[sg == 0] = 1
    uv = np.where((va == 0)[:, None], np.stack([P[:, 2] * -sg, P[:, 1]], -1), np.where((va == 1)[:, None], P[:, [0, 2]], np.stack([P[:, 0] * sg, P[:, 1]], -1))) / t
    B = np.zeros((len(vi), 2), np.uint8); W = np.ones(len(vi), np.float32)
    if isinstance(p.bone, str): B[:] = BI[p.bone]
    elif p.bone:
        ds = np.stack([np.maximum(cap(BONES[BI[b]][2], ENDS[b], 0)(P), .012) for b in p.bone], -1); o = np.argsort(ds, 1)[:, :2]; q = np.take_along_axis(ds, o, 1) ** -4.0
        B = np.array([BI[b] for b in p.bone], np.uint8)[o]; W = (q[:, 0] / q.sum(1)).astype(np.float32)
    return P, N[vi], uv, (np.clip(C[vi], 0, 1) * 255 + .5).astype(np.uint8), B, W, inv.reshape(-1, 3)

def save(name, parts, bones=False):
    if ONLY and name not in ONLY: return
    scene = U(*[p.f for p in parts]); mats = {}
    for p in parts: mats.setdefault(p.mat, []).append(build(p, scene))
    b = bytearray(b'ZMSH'); st = lambda s: struct.pack('B', len(s)) + s.encode()
    bl = BONES if bones else []; b += struct.pack('<i', len(bl))
    for n, q, pos in bl: b += st(n) + struct.pack('<i3f', q, *pos)
    b += struct.pack('<i', len(mats)); T = VN = 0
    for mat, L in mats.items():
        off = np.cumsum([0] + [len(l[0]) for l in L]); cat = lambda i: np.concatenate([l[i] for l in L])
        I = np.concatenate([l[6] + o for l, o in zip(L, off)]); b += st(mat) + struct.pack('<ii', off[-1], I.size)
        for i, t in ((0, '<f4'), (1, '<f4'), (2, '<f4'), (3, 'u1'), (4, 'u1'), (5, '<f4')): b += cat(i).astype(t).tobytes()
        b += I.astype('<i4').tobytes(); T += len(I); VN += off[-1]
    open(f'{OUT}/{name}.bytes', 'wb').write(b); print(name, 'tris', T, 'verts', VN, 'KB', len(b) // 1024, flush=True)

LO, HI = (-.75, -.02, -.5), (.75, 2.15, .5)
def arm(ru, rf, rw): return mirror(U(S(.04, cap(SH, EL, ru, rf), cap(EL, WR, rf, rw))))
def leg(rt, rk, ra): return mirror(S(.05, cap((.10, .94, 0), (.12, .51, .01), rt, rk), cap((.12, .51, .01), (.135, .09, -.01), rk * 1.02, ra), ell((.125, .36, -.03), (rk * .95, .13, rk * .95))))
def fist(p, r=.043): return S(.02, ell((p[0], p[1] - .055, .005), (r * .9, r * 1.25, r * 1.05)), cap((p[0], p[1] - .03, .035), (p[0], p[1] - .07, .055), .014))
def foot(w=1): return mirror(S(.05, ell((.14, .05, .05), (.052 * w, .05, .135)), cap((.135, .12, -.01), (.137, .05, -.02), .048 * w, .05 * w)))
def dirt(V): return np.clip(.45 + V[:, 1:2] * .8, .45, 1)

# ---------- herói ----------
def hero():
    torso = S(.10, ell((0, 1.36, 0), (.185, .19, .125)), ell((0, 1.14, 0), (.145, .17, .105)), ell((0, .97, 0), (.165, .12, .12)), mirror(cap((.08, 1.50, 0), (.19, 1.49, 0), .062)))
    cloth = rough(S(.05, torso, arm(.062, .05, .04), leg(.09, .062, .045), cap((0, 1.5, 0), (0, 1.62, 0), .06)), .008, 9)
    def skirt(P):
        a = np.arctan2(P[:, 0], P[:, 2]); t = np.clip((1.0 - P[:, 1]) / .5, 0, 1); r = np.hypot(P[:, 0] / 1.15, P[:, 2]); R = .135 + .10 * t + .013 * np.sin(a * 11 + 2 * np.sin(a * 2)) * t
        end = .46 + noise(P * A(1, .2, 1), 9) * .10; gap = .035 + .05 * t - np.abs(P[:, 0])      # aberto nos lados
        side = np.where(np.abs(P[:, 2]) < .02 + .09 * t, .02, -1)
        return np.maximum.reduce([np.abs(r - R) - .008, P[:, 1] - 1.02, end - P[:, 1], side])
    chest = both(shell(torso, .022, .010), half((0, 1, 0), 1.50), half((0, -1, 0), -1.17), lambda P: np.abs(P[:, 0]) - .165 - .3 * np.maximum(1.42 - P[:, 1], 0))
    ridge = lambda P: chest(P) - .010 * np.exp(-(P[:, 0] / .022) ** 2) * (P[:, 2] > 0) - .006 * np.exp(-((P[:, 1] - 1.30 - .10 * np.abs(P[:, 0]) / .2) / .010) ** 2)
    fauld = U(*[both(shell(torso, .026 + .008 * i, .008), half((0, 1, 0), 1.175 - .05 * i), half((0, -1, 0), -1.105 + .05 * i)) for i in range(4)])
    gorget = both(U(shell(cap((0, 1.45, .005), (0, 1.60, .01), .10, .082), 0, .009), torus((0, 1.585, .01), .088, .012)), half((0, -1, 0), -1.47), half((0, 1, 0), 1.60))
    def pauldron(P):
        Q = P * A(1, 1, 1); d = np.full(len(P), 9.)
        for i in range(4):
            c = (.225 + .034 * i, 1.525 - .050 * i, 0); q = .012 * (3 - i); e = both(shell(ell(c, (.100 + q, .080 + q * .6, .098 + q)), 0, .007), half((-.42, -.90, 0), -.42 * c[0] - .90 * c[1] + .012), k=.008)
            d = np.minimum(d, e(Q))
        rim = both(torus((0, 0, 0), .1, .01), half((0, 0, 0.0001), 9)); return d
    spike_ = U(*[cap((.24 + .03 * i, 1.615 - .012 * i, -.055 + .055 * i), (.29 + .05 * i, 1.70 - .02 * i, -.09 + .08 * i), .018, .003) for i in range(3)])
    lerp = lambda a, b, t: tuple(np.array(a) + (np.array(b) - np.array(a)) * t)
    vam = both(shell(cap(lerp(EL, WR, .1), lerp(EL, WR, .95), .062, .048), 0, .009), half((s35, -c35, 0), np.dot(lerp(EL, WR, .93), (s35, -c35, 0))), half((-s35, c35, 0), -np.dot(lerp(EL, WR, .14), (s35, -c35, 0))))
    cuff = U(*[torus((0, 0, 0), .058 - .008 * i, .008) for i in range(1)])
    Rz = rot(z=35); bands = U(*[move(torus((0, 0, 0), r, .008), lerp(EL, WR, t), Rz) for t, r in ((.16, .062), (.55, .056), (.92, .050))])
    elbow = S(.02, ell(EL, (.062, .058, .066)), cap(EL, (EL[0] + .05, EL[1] + .03, -.05), .02, .004))
    gaunt = U(fist(WR, .050), *[cap((WR[0] - .02 + .02 * i, WR[1] - .045 - .008 * i, .035), (WR[0] - .015 + .02 * i, WR[1] - .085 - .008 * i, .045), .013) for i in range(3)])
    greave = mirror(both(S(.02, shell(cap((.12, .47, .008), (.135, .12, -.005), .076, .058), 0, .009), cap((.125, .45, .078), (.137, .14, .052), .012)), half((0, 1, 0), .46), half((0, -1, 0), -.12)))
    knee = mirror(S(.02, ell((.12, .515, .035), (.066, .07, .06)), cap((.12, .53, .08), (.12, .60, .10), .022, .005), cap((.16, .52, .02), (.205, .53, .0), .03, .012)))
    cuisse = mirror(both(shell(cap((.10, .88, .005), (.118, .56, .01), .102, .078), 0, .008), half((0, 1, 0), .80), half((0, -1, 0), -.60), half((0, 0, -1), .035)))
    sab = both(grow(foot(1.05), .012), half((0, 1, 0), .13)); sabL = lambda P: sab(P) + .004 * np.sin(P[:, 2] * 150)
    helm = S(.02, both(ell((0, 1.735, .015), (.098, .135, .118)), half((0, -1, 0), -1.64)), ell((0, 1.665, .05), (.07, .06, .075)))
    helm = cut(helm, U(mirror(box((.042, 1.735, .13), (.030, .0085, .05), .003, rot(z=-8))), *[mirror(box((.012 + .016 * i, 1.665 - .004 * i, .13), (.0035, .025, .05), .001)) for i in range(3)]))
    helm = S(.012, helm, line([(0, 1.80, .125), (0, 1.735, .142), (0, 1.63, .125)], [.008, .013, .006]))
    hoodb = S(.05, ell((0, 1.745, -.02), (.135, .16, .15)), ell((0, 1.79, -.11), (.07, .08, .09)), ell((0, 1.56, -.02), (.18, .08, .14)))
    hood = both(shell(rough(hoodb, .012, 8), 0, .010), lambda P: -(ell((0, 1.73, .17), (.105, .16, .13))(P)), half((0, -1, 0), -1.52))
    def cape(P):
        t = np.clip((1.52 - P[:, 1]) / 1.35, 0, 1); w = .19 + .22 * t ** .8; z = -.135 - .14 * t - .05 * np.cos(np.clip(P[:, 0] / w, -1, 1) * np.pi / 2) + .035 * t ** .6 * np.sin(P[:, 0] * 34 + 3 * noise(P * A(1, .4, 0), 3)) + .10 * (P[:, 0] / w) ** 2
        end = .14 + .10 * noise(P * A(1, 0, 0) + A(0, 3, 0), 12) + .35 * np.maximum(0, noise(P * A(1, .15, 0), 7) - .35)
        return np.maximum.reduce([np.abs(P[:, 2] - z) - .010, np.abs(P[:, 0]) - w, P[:, 1] - 1.53, end - P[:, 1]]) * .8
    belt = both(shell(ell((0, 1.0, 0), (.185, .3, .145)), 0, .012), lambda P: np.abs(P[:, 1] - 1.0) - .026)
    strap = both(shell(torso, .036, .007), lambda P: np.abs((P[:, 0] * .72 + (P[:, 1] - 1.33) * .69)) - .022, half((0, -1, 0), -1.0), half((0, 1, 0), 1.52))
    pouch = U(box((.16, .95, .10), (.045, .055, .03), .015, rot(y=40)), box((-.19, .96, .02), (.03, .065, .05), .015), cap((-.13, .94, -.13), (-.16, .80, -.15), .02))
    boots = S(.03, foot(), mirror(cap((.128, .40, .008), (.135, .10, -.01), .066, .05)))
    # Espada na mão direita, apontando para a frente em repouso.
    hx, hy = HA[0], HA[1] + .028; o = lambda x, y, z: (hx + x, hy + y, .01 + z)
    blade = lambda P: np.maximum.reduce([(np.abs(P[:, 0] - hx) / .020 + np.abs(P[:, 1] - hy) / (.044 * np.clip((1.22 - P[:, 2]) / .22, 0, 1) ** .6 * (1 - .22 * np.clip(P[:, 2], 0, 1)) + 1e-4) - 1) * .012, P[:, 2] - 1.215, .10 - P[:, 2]])
    bladef = lambda P: np.maximum(blade(P) + noise(P, 40, 1) * .0012, -cap(o(-.022, 0, .1), o(-.022, 0, .8), .012)(P))
    guard = S(.02, cap(o(0, 0, .10), o(0, .14, .13), .019, .013), cap(o(0, 0, .10), o(0, -.14, .13), .019, .013), ell(o(0, 0, .10), (.03, .045, .03)), ell(o(0, .15, .135), (.02, .022, .02)), ell(o(0, -.15, .135), (.02, .022, .02)))
    grip = lambda P: cap(o(0, 0, -.15), o(0, 0, .08), .019)(P) + .002 * np.sin(P[:, 2] * 260 + P[:, 1] * 80)
    steel = (.95, .97, 1.05); dark = (.62, .63, .70)
    return [Part('Tecido', cloth, LO, HI, .014, 3600, BODY, (.10, .085, .085)),
        Part('Tecido', skirt, (-.4, .3, -.4), (.4, 1.05, .4), .011, 2600, LEGS, (.075, .02, .024), paint=dirt),
        Part('Tecido', hood, (-.25, 1.45, -.3), (.25, 1.95, .25), .010, 2200, 'Cabeca', (.10, .016, .020)),
        Part('Tecido', cape, (-.5, 0, -.5), (.5, 1.56, .05), .012, 4200, CAPE, (.125, .017, .022), paint=dirt),
        Part('Aco', ridge, (-.3, 1.1, -.25), (.3, 1.55, .25), .009, 2400, 'Peito', steel), Part('Aco', fauld, (-.3, .9, -.25), (.3, 1.2, .25), .009, 1700, 'Quadril', dark),
        Part('Aco', gorget, (-.16, 1.42, -.16), (.16, 1.65, .16), .008, 900, 'Peito', dark), Part('Aco', mirror(U(pauldron, spike_)), (-.5, 1.25, -.2), (.0, 1.75, .2), .008, 2000, 'BracoE', steel), Part('Aco', mirror(U(pauldron, spike_)), (0, 1.25, -.2), (.5, 1.75, .2), .008, 2000, 'BracoD', steel),
        *[Part('Aco', mirror(U(vam, bands, elbow)), (min(a, b), .95, -.12), (max(a, b), 1.4, .12), .008, 1200, bn, dark) for a, b, bn in ((-.7, -.25, 'AntebracoE'), (.25, .7, 'AntebracoD'))],
        *[Part('Aco', mirror(gaunt), (min(a, b), .85, -.12), (max(a, b), 1.06, .12), .007, 700, bn, dark) for a, b, bn in ((-.75, -.4, 'MaoE'), (.4, .75, 'MaoD'))],
        *[Part('Aco', U(greave, knee), (min(a, b), .08, -.15), (max(a, b), .65, .2), .008, 1300, bn, steel) for a, b, bn in ((-.26, 0, 'CanelaE'), (0, .26, 'CanelaD'))],
        *[Part('Aco', cuisse, (min(a, b), .55, -.15), (max(a, b), .85, .2), .009, 700, bn, dark) for a, b, bn in ((-.26, 0, 'CoxaE'), (0, .26, 'CoxaD'))],
        *[Part('Aco', sabL, (min(a, b), -.02, -.12), (max(a, b), .16, .24), .008, 700, bn, dark) for a, b, bn in ((-.26, 0, 'PeE'), (0, .26, 'PeD'))],
        Part('Aco', helm, (-.15, 1.58, -.15), (.15, 1.9, .2), .006, 2200, 'Cabeca', (.5, .5, .55)), Part('Aco', U(bladef, guard), (hx - .06, hy - .2, .05), (hx + .06, hy + .2, 1.24), .006, 2400, 'MaoD', (1.0, 1.0, 1.1)),
        Part('Couro', U(belt, strap, pouch), (-.3, .75, -.25), (.3, 1.55, .25), .009, 2000, ['Quadril', 'Coluna', 'Peito'], (.9, .8, .7)), Part('Couro', U(grip, ell(o(0, 0, -.17), (.026, .026, .026))), (hx - .05, hy - .05, -.22), (hx + .05, hy + .05, .12), .006, 400, 'MaoD', (.6, .5, .45)),
        Part('Bronze', U(box((0, 1.0, .155), (.035, .034, .012), .006), ell((0, 1.42, .165), (.022, .028, .014))), (-.06, .93, .12), (.06, 1.47, .2), .006, 400, 'Peito', (1.1, 1, .9)),
        Part('Osso', mirror(ell((.040, 1.734, .108), (.016, .007, .010))), (-.08, 1.71, .08), (.08, 1.76, .14), .004, 160, 'Cabeca', (1, .45, .12), True),
        Part('Osso', U(*[box(o(-.017, .004 * (-1) ** i, .2 + .11 * i), (.004, .014, .022), .002, rot(x=35 * (-1) ** i)) for i in range(5)]), (hx - .03, hy - .04, .12), (hx, hy + .04, .72), .005, 300, 'MaoD', (1, .30, .05), True)]

# ---------- Oco ----------
def skull(c, s=1, jaw=.03):
    x, y, z = c; k = lambda a, b, d: (x + a * s, y + b * s, z + d * s); r = lambda *v: tuple(q * s for q in v)
    f = S(.03 * s, ell(k(0, .035, -.02), r(.075, .083, .095)), ell(k(0, -.02, .045), r(.052, .055, .045)), mirror(ell(k(.045, -.015, .035), r(.022, .016, .03))) if x == 0 else ell(k(0, 0, 0), r(.05, .05, .05)))
    j = S(.02 * s, cap(k(-.045, -.045, 0), k(-.022, -.085 - jaw, .062), .013 * s), cap(k(.045, -.045, 0), k(.022, -.085 - jaw, .062), .013 * s), cap(k(-.022, -.085 - jaw, .062), k(.022, -.085 - jaw, .062), .016 * s))
    holes = U(ell(k(.031, .008, .078), r(.021, .019, .03)), ell(k(-.031, .008, .078), r(.021, .019, .03)), ell(k(0, -.024, .092), r(.010, .015, .02)))
    teeth = U(*[cap(k(-.028 + .008 * i, -.058, .078 - .012 * ((i - 3.5) / 3.5) ** 2), k(-.028 + .008 * i, -.074, .077 - .012 * ((i - 3.5) / 3.5) ** 2), .0042 * s) for i in range(8)])
    return U(cut(U(f, j), holes, .008), teeth)
def rags(top, end, r0, r1, seed, amp=.16, sq=1.1):
    def f(P):
        a = np.arctan2(P[:, 0], P[:, 2]); t = np.clip((top - P[:, 1]) / (top - end), 0, 1); r = np.hypot(P[:, 0] / sq, P[:, 2]); R = r0 + (r1 - r0) * t + .016 * np.sin(a * 9 + seed + 2 * np.sin(3 * a)) * t
        hole = .34 - noise(P + seed, 6) - .1 * t
        return np.maximum.reduce([np.abs(r - R) - .008, P[:, 1] - top, end + amp * (noise(np.stack([np.sin(a), a * 0, np.cos(a)], -1) + seed, 4) + .3) - P[:, 1], .05 * -hole]) * .85
    return f
def hollow():
    ribs = U(*[mirror(line([(.012, 1.46 - .043 * i - .035, .112 - .006 * i), (.085, 1.45 - .043 * i - .025, .092), (.132 - .004 * i, 1.46 - .043 * i, .01), (.10, 1.475 - .043 * i, -.075), (.015, 1.485 - .043 * i, -.10)], .0125)) for i in range(6)])
    spine = U(*[ell((0, 1.0 + .052 * i, -.098 + .02 * np.sin(i * .5)), (.022, .02, .028)) for i in range(11)])
    core = S(.05, ell((0, 1.36, -.005), (.125, .15, .083)), ell((0, 1.12, -.03), (.075, .15, .055)), ell((0, .96, 0), (.13, .075, .085)), mirror(cap((.03, 1.49, .03), (.19, 1.49, 0), .024)), mirror(ell((.10, 1.41, -.075), (.055, .075, .02))), cap((0, 1.48, -.02), (0, 1.62, .0), .036))
    limbs = U(S(.03, arm(.032, .026, .021), mirror(ell(SH, (.045, .045, .042))), mirror(ell(EL, (.036, .036, .036)))), S(.03, mirror(U(cap((.10, .93, 0), (.12, .51, .01), .056, .035), cap((.12, .51, .01), (.135, .09, -.01), .037, .024))), mirror(ell((.12, .515, .02), (.043, .045, .043)))), foot(.72))
    def hand(P):
        d = [ell((WR[0] + .02, WR[1] - .035, 0), (.024, .04, .034))(P)]
        for i in range(4):
            z = -.030 + .02 * i; d.append(line([(WR[0] + .035, WR[1] - .065, z), (WR[0] + .06, WR[1] - .115, z * 1.4 + .01), (WR[0] + .055, WR[1] - .165, z * 1.5 + .03)], [.010, .009, .003])(P))
        d.append(line([(WR[0] + .01, WR[1] - .03, .03), (WR[0] + .01, WR[1] - .08, .06), (WR[0] + .015, WR[1] - .12, .065)], [.010, .008, .003])(P)); return np.minimum.reduce(d)
    body = rough(S(.022, core, ribs, spine, limbs, mirror(hand)), .006, 14)
    sk = rough(skull((0, 1.70, .035), 1.08, .025), .003, 30)
    shoulder = both(shell(rough(ell((-.215, 1.51, 0), (.10, .08, .10)), .01, 12), 0, .009), half((.5, -.8, 0), -.107 - 1.208 + .02))
    iron = U(shoulder, both(shell(cap(m(EL), m(WR), .048, .038), 0, .009), half((0, 1, 0), 1.20), half((0, -1, 0), -1.08)), torus((0, 1.56, 0), .072, .014))
    return [Part('Pele', body, (-.75, -.02, -.25), (.75, 1.66, .3), .0095, 6400, BODY, (1.0, .95, .9), paint=lambda V: np.where((np.abs(V[:, 0:1]) > .5) | (V[:, 1:2] < .12), .45, 1) * A(1, .95, .92)),
        Part('Osso', sk, (-.13, 1.5, -.13), (.13, 1.87, .2), .006, 2200, 'Cabeca', (.95, .88, .75)),
        Part('Tecido', U(rags(1.03, .50, .115, .19, 1.7), both(shell(core, .016, .008), lambda P: .1 * (.05 - noise(P, 5)), half((0, -1, 0), -1.0), half((.5, 1, 0), 1.42))), (-.35, .3, -.35), (.35, 1.6, .35), .011, 2200, ['Quadril', 'Coluna', 'Peito', 'CoxaE', 'CoxaD'], (.17, .14, .11), paint=dirt),
        Part('Aco', iron, (-.75, .95, -.2), (.2, 1.65, .2), .009, 1000, ['Peito', 'BracoE', 'AntebracoE'], (.5, .42, .38)),
        Part('Osso', mirror(ell((.034, 1.708, .098), (.011, .010, .008))), (-.07, 1.68, .07), (.07, 1.74, .13), .004, 140, 'Cabeca', (1, .38, .06), True)]

# ---------- Penitente ----------
def chain(a, b, sag, n):
    fs = []
    for i in range(n):
        t = (i + .5) / n; p = np.array(a) * (1 - t) + np.array(b) * t; p[1] -= sag * 4 * t * (1 - t); d = np.array(b) - np.array(a); d[1] -= sag * 4 * (1 - 2 * t); d /= np.linalg.norm(d); u = np.cross(d, (0, 0, 1) if i % 2 else (0, 1, .3)); u /= np.linalg.norm(u) + 1e-6; h = np.linalg.norm(np.array(b) - a) / n * .72; w = u * .017
        q = [p - d * h - w, p + d * h - w, p + d * h + w, p - d * h + w]; fs += [cap(q[j], q[(j + 1) % 4], .0075) for j in range(4)]
    return U(*fs)
def maul(o, L, head):
    return cap(o(0, 0, -.35), o(0, 0, L), .021)
def penitent():
    big = S(.09, ell((0, 1.36, .0), (.25, .22, .175)), ell((0, 1.12, .06), (.21, .20, .185)), ell((0, .96, 0), (.20, .13, .15)), mirror(ell((.10, 1.40, .115), (.10, .075, .06))), mirror(cap((.06, 1.56, -.02), (.21, 1.50, 0), .085)), arm(.092, .072, .050), mirror(ell((.27, 1.40, .01), (.075, .095, .08))), mirror(ell((.43, 1.18, .01), (.058, .085, .062))), leg(.125, .085, .06), cap((0, 1.5, 0), (0, 1.64, .02), .085), foot(1.15))
    body = rough(S(.03, big, mirror(fist(WR, .058))), .010, 10)
    scars = lambda P: body(P) + .006 * np.exp(-((np.sin(P[:, 0] * 30 + P[:, 1] * 18) - .97) / .05) ** 2)
    mask = cut(both(rough(cyl((0, 1.74, .03), .118, .135, .105, .02), .004, 14), half((0, 0, -1), .11)), U(mirror(box((.045, 1.765, .14), (.028, .008, .05), .002)), *[box((-.04 + .02 * i, 1.67, .15), (.005, .028, .05), .001) for i in range(5)]))
    mask = U(mask, torus((0, 1.62, .03), .125, .016), box((0, 1.74, .135), (.013, .13, .012), .004), box((0, 1.80, .135), (.10, .012, .010), .004), *[ell((.118 * np.sin(a), 1.62, .03 + .118 * np.cos(a)), (.02, .02, .02)) for a in np.linspace(0, 6.28, 9)[:-1]])
    yoke = rough(box((0, 1.585, -.125), (.56, .062, .062), .012), .012, 9)
    irons = U(*[mirror(box((x, 1.585, -.125), (.022, .072, .072), .008)) for x in (.24, .50)], chain((-.50, 1.53, -.10), (.50, 1.53, -.10), .32, 26), chain((-.19, 1.50, .14), (.20, 1.02, .19), -.05, 13), chain((.19, 1.50, .14), (-.20, 1.02, .19), -.05, 13), mirror(chain((.50, 1.52, -.12), (.52, 1.05, -.10), .02, 10)))
    cuffs = mirror(U(move(torus((0, 0, 0), .062, .018), WR, rot(z=35)), torus((.135, .15, -.005), .075, .018)))
    hx, hy = HA[0], HA[1] + .028; o = lambda x, y, z: (hx + x, hy + y, .01 + z)
    head = U(rough(box(o(0, 0, .80), (.10, .19, .10), .02), .008, 14), *[box(o(0, y, .80), (.112, .022, .112), .006) for y in (-.15, .15)], *[cap(o(sx * .04, y, .80 + sz * .04), o(sx * .04, y * 1.28, .80 + sz * .04), .022, .004) for y in (-.19, .19) for sx in (-1, 1) for sz in (-1, 1)])
    robe = rags(1.05, .28, .205, .33, 4.2, .14, 1.12)
    return [Part('Pele', scars, (-.8, -.02, -.3), (.8, 1.7, .35), .013, 5600, BODY, (.92, .72, .66), paint=lambda V: (.75 + .25 * np.clip(noise(V, 3) * 3 + 1, 0, 1))[:, None] * A(1, .92, .9)),
        Part('Aco', mask, (-.17, 1.55, -.14), (.17, 1.92, .2), .007, 2600, 'Cabeca', (.55, .46, .42)), Part('Aco', irons, (-.62, .85, -.24), (.62, 1.68, .26), .0085, 6500, 'Peito', (.55, .48, .45)),
        *[Part('Aco', cuffs, (min(a, b), y0, -.12), (max(a, b), y1, .12), .009, 500, bn, (.5, .45, .42)) for a, b, y0, y1, bn in ((-.65, -.4, .95, 1.13, 'AntebracoE'), (.4, .65, .95, 1.13, 'AntebracoD'), (-.25, 0, .1, .2, 'CanelaE'), (0, .25, .1, .2, 'CanelaD'))],
        Part('Aco', head, (hx - .15, hy - .30, .65), (hx + .15, hy + .30, .96), .010, 1600, 'MaoD', (.6, .55, .52)), Part('Madeira', cap(o(0, 0, -.35), o(0, 0, .72), .023, .025), (hx - .05, hy - .05, -.4), (hx + .05, hy + .05, .78), .009, 400, 'MaoD', (.9, .8, .7)),
        Part('Madeira', yoke, (-.6, 1.48, -.22), (.6, 1.68, -.03), .011, 1200, 'Peito', (1.2, 1.05, .95)), Part('Tecido', robe, (-.5, .15, -.45), (.5, 1.08, .45), .013, 2600, LEGS, (.11, .028, .025), paint=dirt),
        Part('Couro', both(shell(big, .014, .014), lambda P: np.abs(P[:, 1] - 1.03) - .045), (-.35, .95, -.35), (.35, 1.1, .4), .011, 700, 'Quadril', (.8, .65, .55)),
        Part('Osso', mirror(ell((.045, 1.765, .115), (.017, .008, .008))), (-.09, 1.74, .09), (.09, 1.79, .15), .005, 140, 'Cabeca', (1, .10, .04), True)]

# ---------- Vharok, o Sino Partido ----------
def bell(c, s, thick, crack=True):
    x, y, z = c
    def prof(P):
        q = (P - A(x, y, z)) / s; r = np.hypot(q[:, 0], q[:, 2]); h = q[:, 1]
        R = np.interp(h, [-1, -.86, -.6, 0, .55, .82, .95, 1.0], [1.0, .86, .70, .60, .54, .42, .22, .0]); d = (r - R) * .8
        d = np.maximum(np.abs(d) - thick / s, np.maximum(-h - 1, h - 1.0)); d -= .035 * np.exp(-((h + .72) / .035) ** 2) + .03 * np.exp(-((h - .40) / .025) ** 2) + .03 * np.exp(-((h - .50) / .025) ** 2) + .02 * np.exp(-((h + .60) / .02) ** 2)
        return d * s * .8
    if not crack: return prof
    def f(P):
        q = (P - A(x, y, z)) / s; a = np.arctan2(q[:, 0], q[:, 2]); w = .10 * (.9 - q[:, 1]) * .55; zig = .55 + .16 * np.sin(q[:, 1] * 9) + .07 * np.sin(q[:, 1] * 23); bite = ell((x + .55 * s, y - 1.0 * s, z + .65 * s), (.42 * s, .5 * s, .42 * s))
        cr = np.maximum(np.abs(a - zig) - w, q[:, 1] - .55) * .5 * s; return np.maximum(np.maximum(prof(P), -cr), -bite(P))
    return f
def vharok():
    tor = S(.09, ell((0, 1.36, 0), (.21, .20, .14)), ell((0, 1.12, 0), (.15, .18, .115)), ell((0, .96, 0), (.17, .12, .13)), arm(.066, .052, .04), mirror(cap((.06, 1.52, 0), (.20, 1.49, 0), .07)), leg(.09, .06, .045), foot())
    cloth = rough(tor, .008, 9)
    robe = rags(1.10, .02, .165, .40, 2.4, .10, 1.1); over = rags(1.03, .42, .20, .34, 7.1, .28, 1.12)
    sleeves = mirror(lambda P: np.maximum(np.abs(cap((.27, 1.38, 0), (.50, 1.05, -.03), .085, .17)(P) + .02 * noise(P, 9)) - .010, np.maximum(-(P @ A(s35, -c35, 0)) - .92, P @ A(s35, -c35, 0) + .60 + .09 * noise(P, 8))))
    collar = both(shell(ell((0, 1.50, 0), (.30, .13, .22)), 0, .012), half((0, -1, 0), -1.50)); mant = U(collar, *[both(shell(tor, .03 + .012 * i, .010), half((0, 1, 0), 1.50 - .085 * i), half((0, -1, 0), -1.40 + .085 * i), lambda P: np.abs(P[:, 0]) - .20) for i in range(4)], torus((0, 1.56, 0), .12, .022))
    paul = lambda P: np.minimum.reduce([both(shell(ell((.25 + .035 * i, 1.55 - .055 * i, 0), (.145 - .012 * i, .10, .145 - .010 * i)), 0, .010), half((-.45, -.88, 0), -.45 * (.25 + .035 * i) - .88 * (1.55 - .055 * i) + .03))(P) for i in range(4)] + [cap((.27 + .05 * j, 1.63 - .03 * j, .06 * k), (.32 + .10 * j, 1.80 - .06 * j, .10 * k), .024, .003)(P) for j in (0, 1) for k in (-1, 0, 1)])
    helmet = rough(bell((0, 1.80, .02), .245, .013), .004, 16); crown = U(torus((0, 2.075, .02), .035, .014, 2), cyl((0, 2.04, .02), .04, .02))
    void = ell((0, 1.72, .02), (.115, .14, .115))
    halo = []; 
    for i in range(11):
        if i in (2, 3, 7): continue
        a0, a1 = i * 2 * np.pi / 11 + .04, (i + 1) * 2 * np.pi / 11 - .04; pt = lambda a, r: (r * np.sin(a), 1.90 + r * np.cos(a), -.21 + (.05 if i in (1, 8) else 0))
        halo.append(line([pt(a, .40) for a in np.linspace(a0, a1, 4)], .014)); halo.append(line([pt(a, .455) for a in np.linspace(a0, a1, 4)], .008)); am = (a0 + a1) / 2; halo.append(cap(pt(am, .40), pt(am, .60 if i % 2 else .53), .016, .003))
    halo.append(cap((0, 1.45, -.14), (0, 1.52, -.21), .02)); halo += [mirror(cap((.0, 1.48, -.17), (.40 * np.sin(1.75), 1.90 + .40 * np.cos(1.75), -.21), .012))]
    hx, hy = HA[0], HA[1] + .028; o = lambda x, y, z: (hx + x, hy + y, .01 + z)
    clap = S(.03, ell(o(0, 0, 1.02), (.125, .125, .135)), cap(o(0, 0, .70), o(0, 0, .95), .035, .06), cap(o(0, 0, 1.1), o(0, 0, 1.22), .045, .03)); clap = U(clap, torus(o(0, 0, 1.02), .125, .014, 2), *[torus(o(0, 0, z), .034, .012, 2) for z in (.12, .45, .70)])
    hands = mirror(U(fist(WR, .046), move(torus((0, 0, 0), .048, .014), WR, rot(z=35))))
    chains = U(chain((-.24, 1.46, .17), (.24, 1.46, .17), .16, 15), chain((-.26, 1.44, .15), (.26, 1.44, .15), .30, 19), mirror(chain((.19, 1.05, .14), (.24, .62, .24), 0, 9)))
    little = mirror(bell((.24, .57, .245), .05, .008, False)); bz = (1.05, .95, .85)
    return [Part('Tecido', cloth, LO, HI, .015, 2600, BODY, (.07, .06, .08)), Part('Tecido', robe, (-.55, -.02, -.5), (.55, 1.12, .5), .014, 4200, LEGS, (.055, .045, .08), paint=dirt), Part('Tecido', over, (-.45, .2, -.45), (.45, 1.06, .45), .013, 2800, LEGS, (.17, .03, .035), paint=dirt),
        *[Part('Tecido', sleeves, (min(a, b), .75, -.3), (max(a, b), 1.5, .3), .012, 1300, [x + y for x in ('Braco', 'Antebraco')], (.055, .045, .08)) for a, b, y in ((-.8, -.15, 'E'), (.15, .8, 'D'))],
        Part('Aco', mant, (-.36, 1.05, -.28), (.36, 1.68, .28), .010, 3600, 'Peito', (.55, .52, .58)), Part('Aco', chains, (-.32, .55, .05), (.32, 1.5, .3), .0085, 3600, ['Peito', 'Quadril'], (.6, .55, .5)),
        *[Part('Bronze', mirror(paul), (min(a, b), 1.25, -.2), (max(a, b), 1.85, .2), .009, 2600, bn, bz) for a, b, bn in ((-.55, -.02, 'BracoE'), (.02, .55, 'BracoD'))],
        Part('Bronze', U(helmet, crown), (-.28, 1.53, -.26), (.28, 2.13, .3), .0075, 6500, 'Cabeca', bz), Part('Bronze', U(*halo), (-.65, 1.4, -.27), (.65, 2.55, -.1), .009, 4200, 'Peito', (1.25, 1.1, .85)),
        *[Part('Aco', hands, (min(a, b), .85, -.1), (max(a, b), 1.1, .1), .008, 700, bn, (.45, .43, .48)) for a, b, bn in ((-.7, -.42, 'MaoE'), (.42, .7, 'MaoD'))],
        Part('Bronze', clap, (hx - .16, hy - .16, .05), (hx + .16, hy + .16, 1.27), .010, 2600, 'MaoD', bz), Part('Madeira', cap(o(0, 0, -.45), o(0, 0, .75), .022), (hx - .05, hy - .05, -.5), (hx + .05, hy + .05, .78), .009, 400, 'MaoD', (.6, .5, .5)),
        Part('Bronze', little, (-.31, .5, .17), (.31, .64, .32), .007, 1200, 'Quadril', bz), Part('Tecido', void, (-.14, 1.55, -.12), (.14, 1.9, .16), .012, 500, 'Cabeca', (.01, .01, .015)),
        Part('Osso', U(ell((.052, 1.735, .125), (.022, .011, .012)), ell((-.040, 1.70, .13), (.018, .010, .012)), ell((.075, 1.665, .10), (.012, .008, .012))), (-.07, 1.64, .09), (.1, 1.76, .16), .005, 260, 'Cabeca', (.25, .65, 1), True)]

# ---------- cenário ----------
def env():
    R1 = lambda f, a=.03, q=2.2: rough(f, a, q, 4)
    shafts = lambda h: U(cyl((0, h, 0), .40, h, e=.02), *[cyl((.40 * np.cos(a), h, .40 * np.sin(a)), .13, h, e=.02) for a in np.arange(8) * np.pi / 4])
    base = U(box((0, .16, 0), (.78, .16, .78), .03), cyl((0, .40, 0), .70, .09, e=.03), cyl((0, .55, 0), .62, .07, .58, e=.03))
    ring = lambda y: torus((0, y, 0), .53, .07); cap_ = lambda y: U(cyl((0, y, 0), .56, .16, .74, e=.03), box((0, y + .24, 0), (.82, .09, .82), .03))
    pil = lambda h, f: [Part('Pedra', f, (-.95, -.02, -.95), (.95, h + .1, .95), .035, 5200, paint=lambda V: np.clip(.55 + V[:, 1:2] * .35, .5, 1))]
    save('Pilar', pil(5.2, R1(U(shafts(2.4), base, ring(3.0), cap_(4.75)), .02)))
    save('PilarQuebrado', pil(3.4, both(R1(U(shafts(1.6), base, ring(2.2)), .03), lambda P: P[:, 1] - 2.3 - .8 * noise(P * A(1, 0, 1), .9) - .5 * P[:, 0], k=.05)))
    save('PilarToco', pil(1.7, both(R1(U(shafts(.8), base), .03), lambda P: P[:, 1] - 1.1 - .6 * noise(P * A(1, 0, 1) + 3, .9) + .4 * P[:, 2], k=.05)))
    def arch(w, y0, ys, deep):      # ogiva
        def f(P): x = np.abs(P[:, 0]); y = np.maximum(P[:, 1] - ys, 0); return np.maximum.reduce([np.hypot(x + w * .55, y) - w * 1.55, y0 - P[:, 1], -P[:, 2] + deep])
        return f
    wall = box((0, 3.5, 0), (3.02, 3.5, .45), .02); inn, win = arch(1.45, .55, 3.0, -.12), arch(.95, 1.9, 3.2, -9)
    mull = U(box((0, 3.0, -.12), (.07, 1.6, .08), .02), torus((0, 4.05, -.12), .36, .06, 2), mirror(cap((.0, 3.55, -.12), (.62, 4.15, -.12), .05)), box((0, 3.0, -.12), (.95, .05, .06), .02))
    trim = lambda P: np.maximum(np.abs(arch(1.52, .45, 3.0, -9)(P)) - .10, np.abs(P[:, 2] + .42) - .14)
    face = lambda f: (lambda P: f(P * A(1, 1, -1)))      # detalhes voltados para o lado de dentro (-Z)
    holes = lambda P: np.minimum(arch(1.45, .55, 3.0, .12)(P * A(1, 1, -1)), win(P))
    save('Parede', [Part('Muro', both(rough(cut(wall, holes, .02), .035, 1.6), lambda P: P[:, 1] - 6.5 - .9 * noise(P * A(1, 0, 0), .8), k=.04), (-3.05, -.02, -.6), (3.05, 7.1, .55), .06, 3800, paint=lambda V: np.clip(.4 + V[:, 1:2] * .3, .4, 1)),
        Part('Pedra', R1(U(trim, both(mull, half((.35, 1, 0), 4.3)), box((0, .28, -.52), (3.02, .28, .12), .04), box((0, 5.75, -.50), (3.02, .13, .12), .04), mirror(box((3.0, 2.8, -.62), (.34, 2.8, .26), .04)), mirror(box((3.0, .4, -.66), (.42, .4, .34), .04))), .02), (-3.45, -.02, -1.05), (3.45, 6.0, .1), .05, 6500)])
    save('MuroBaixo', [Part('Muro', both(rough(box((0, .7, 0), (3.02, .7, .40), .03), .04, 1.6), lambda P: P[:, 1] - .62 - .45 * noise(P * A(1, 0, .4), .7), k=.05), (-3.05, -.02, -.5), (3.05, 1.45, .5), .045, 2000)])
    robe = lambda P: (np.hypot(P[:, 0] / 1.15, P[:, 2]) - np.interp(P[:, 1], [.0, .9, 1.9, 2.3, 2.6], [.72, .50, .38, .46, .40]) - .045 * np.sin(np.arctan2(P[:, 0], P[:, 2]) * 13 + 2 * noise(P, 1)) * np.clip(1.6 - P[:, 1], 0, 1)) * .7
    fig = S(.08, both(robe, half((0, 1, 0), 2.62), half((0, -1, 0), 0)), mirror(cap((.42, 2.45, 0), (.52, 1.95, .22), .15, .13)), mirror(cap((.52, 1.95, .22), (.06, 1.75, .52), .12, .08)), ell((0, 2.6, 0), (.5, .2, .3)), cap((0, 2.6, 0), (.03, 2.82, .03), .15))
    fig = both(fig, half((.25, 1, .1), 2.80)); sw = U(box((0, .98, .58), (.075, .95, .03), .012), box((0, 1.72, .58), (.34, .045, .05), .015), cap((0, 1.72, .58), (0, 2.02, .58), .035), ell((0, 2.06, .58), (.07, .07, .07)))
    wings = mirror(U(*[cap((.28, 2.35 - .1 * i, -.28), (1.05 - .10 * i, 3.2 - .42 * i, -.50), .10, .03) for i in range(5)]))
    ped = U(box((0, -.45, 0), (1.05, .45, 1.0), .04), box((0, -.05, 0), (1.18, .08, 1.12), .03), box((0, -.86, 0), (1.18, .09, 1.12), .03))
    save('Estatua', [Part('Pedra', move(R1(U(fig, sw, both(wings, half((-1, .3, 0), 1.6))), .02, 3), (0, .95, 0)), (-1.3, -.02, -1.2), (1.3, 4.4, 1.2), .032, 12000), Part('Pedra', move(R1(ped, .02), (0, .95, 0)), (-1.3, -.02, -1.2), (1.3, 1.05, 1.2), .04, 1600)])
    hd = skull((0, 0, 0), 1); face_ = S(.12, ell((0, .62, 0), (.50, .62, .55)), ell((0, .55, .48), (.09, .20, .12)), mirror(ell((.2, .78, .42), (.14, .05, .12)))); face_ = cut(face_, mirror(ell((.2, .67, .55), (.12, .06, .10))), .05); hair = shell(rough(ell((0, .70, -.08), (.56, .62, .56)), .08, 4), 0, .06)
    save('CabecaCaida', [Part('Pedra', move(R1(U(face_, both(hair, half((0, .3, 1), .35))), .025, 3), (0, .12, 0), rot(z=68)), (-1.3, -.02, -.8), (.8, 1.2, .9), .032, 5000)])
    g1 = U(both(box((0, .62, 0), (.42, .72, .10), .03), arch(.42, -1, .85, -9), k=.03), box((0, .08, 0), (.55, .10, .22), .03)); g1 = cut(g1, U(torus((0, .85, .10), .17, .022, 2), box((0, .72, .10), (.022, .34, .02), .004), box((0, .85, .10), (.16, .02, .02), .004)), .01)
    g2 = U(box((0, .75, 0), (.10, .85, .08), .03), box((0, 1.12, 0), (.42, .10, .08), .03), torus((0, 1.12, 0), .27, .06, 2), box((0, .1, 0), (.40, .14, .24), .04))
    save('Lapide', [Part('Pedra', R1(g1, .025, 3), (-.65, -.05, -.35), (.65, 1.45, .35), .022, 2200)]); save('Cruz', [Part('Pedra', both(R1(g2, .025, 3), half((-1, .6, 0), .98)), (-.65, -.05, -.35), (.65, 1.7, .35), .022, 2400)])
    r = np.random.default_rng(3); rub = []
    for i in range(20): d = r.random() ** .7 * 1.0; a = r.random() * 6.3; s = (.09 + .20 * r.random()) * (1.25 - d * .6); rub.append(box((d * np.cos(a), s * .6 + .22 * max(0, .6 - d), d * np.sin(a)), (s, s * .7, s * .85), .02, rot(*(r.random(3) * 60 - 30))))
    save('Escombro', [Part('Pedra', R1(U(*rub), .04, 3), (-1.4, -.02, -1.4), (1.4, .85, 1.4), .032, 4200)])
    bowl = both(shell(ell((0, 1.12, 0), (.42, .30, .42)), 0, .022), half((0, 1, 0), 1.10)); legs = U(*[line([(.36 * np.cos(a), 1.05, .36 * np.sin(a)), (.16 * np.cos(a), .60, .16 * np.sin(a)), (.40 * np.cos(a), .03, .40 * np.sin(a))], [.028, .024, .035]) for a in np.arange(3) * 2.094]); spikes = U(*[cap((.42 * np.cos(a), 1.08, .42 * np.sin(a)), (.50 * np.cos(a), 1.28, .50 * np.sin(a)), .02, .004) for a in np.arange(8) * np.pi / 4])
    coal = lambda P: np.maximum(np.maximum(ell((0, 1.04, 0), (.36, .14, .36))(P) + .06 * noise(P, 9), -1), .92 - P[:, 1])
    save('Braseiro', [Part('Aco', U(bowl, legs, spikes, torus((0, 1.10, 0), .42, .026), torus((0, .60, 0), .17, .02)), (-.6, -.02, -.6), (.6, 1.32, .6), .016, 4200, tint=(.5, .42, .38)), Part('Osso', coal, (-.45, .85, -.45), (.45, 1.25, .45), .022, 900, tint=(.55, .075, .008), glow=True, paint=lambda V: np.clip(.35 + noise(V, 11) * 2.2 + .5, .08, 1)[:, None])])
    bones_ = [skull((0, 0, 0), 1.25, 0)]; pile = [move(bones_[0], (.0, .20, .12), rot(x=-15, y=20)), move(bones_[0], (.26, .09, -.05), rot(z=70, y=-40)), move(bones_[0], (-.25, .10, .05), rot(z=-30, y=-60)), move(bones_[0], (.05, .13, -.25), rot(x=20, y=160))]
    for i in range(26): a, b, d = r.random() * 6.3, r.random() * 6.3, r.random() * .45; c = np.array([d * np.cos(b), .025 + .10 * max(0, .4 - d) * 2 * r.random(), d * np.sin(b)]); v = np.array([np.cos(a), (r.random() - .5) * .3, np.sin(a)]) * .17; pile.append(S(.02, cap(c - v, c + v, .013), ell(c - v, (.025, .022, .025)), ell(c + v, (.025, .022, .025))))
    save('Ossos', [Part('Osso', U(*pile), (-.75, -.02, -.75), (.75, .42, .75), .013, 6500, tint=(.8, .72, .6))])
    cs = [(0, .34, 0, .055), (.13, .22, .05, .05), (-.12, .27, .06, .045), (.03, .15, .15, .05), (-.05, .19, -.13, .045), (.16, .12, -.10, .05)]; wax = S(.05, *[cyl((x, h / 2, z), rr, h / 2, rr * .9, e=.012) for x, h, z, rr in cs], ell((.02, 0, .02), (.28, .035, .26)))
    save('Velas', [Part('Osso', rough(wax, .008, 14), (-.35, -.01, -.35), (.35, .42, .35), .011, 2200, tint=(1.0, .82, .55)), Part('Osso', U(*[ell((x, h + .045, z), (.014, .038, .014)) for x, h, z, _ in cs]), (-.3, .1, -.3), (.3, .5, .3), .008, 700, tint=(1, .55, .15), glow=True)])
    tomb = U(box((0, .38, 0), (.62, .38, 1.15), .03), box((0, .06, 0), (.74, .08, 1.27), .03)); tomb = cut(tomb, U(*[mirror(box((.64, .42, z), (.05, .22, .22), .02)) for z in (-.75, -.25, .25, .75)]), .01); lid = move(U(box((0, 0, 0), (.70, .08, 1.22), .03), S(.06, ell((0, .10, .05), (.26, .13, .75)), ell((0, .13, .90), (.13, .12, .15)), mirror(cap((.22, .13, .55), (.02, .22, .30), .06)))), (.10, .84, .0), rot(y=7))
    save('Tumulo', [Part('Pedra', R1(U(tomb, lid), .015, 4), (-1.0, -.02, -1.45), (1.0, 1.15, 1.45), .028, 6000)])
    save('Altar', [Part('Pedra', R1(U(box((0, .15, 0), (4.0, .15, 2.0), .04), box((0, .42, .2), (3.0, .14, 1.4), .04)), .02), (-4.1, -.02, -2.1), (4.1, .62, 2.1), .05, 3000)])
    # Equipamentos no chão
    hx, hy = HA[0], HA[1] + .028
    save('ItemEspada', [Part('Aco', lambda P: ITEM(P), (-.2, -.06, -.65), (.2, .06, .75), .007, 1800), Part('Couro', cap((0, 0, -.55), (0, 0, -.33), .019), (-.05, -.05, -.6), (.05, .05, -.3), .007, 300)])
    t = S(.10, ell((0, .24, 0), (.185, .19, .125)), ell((0, .02, 0), (.145, .17, .105))); save('ItemCouraca', [Part('Aco', both(shell(t, .02, .012), half((0, 1, 0), .38), half((0, -1, 0), .06), k=.01), (-.28, -.1, -.2), (.28, .45, .2), .010, 2200)])
    save('Frasco', [Part('Osso', S(.03, ell((0, .11, 0), (.09, .10, .09)), cyl((0, .23, 0), .03, .06)), (-.12, -.01, -.12), (.12, .3, .12), .009, 700, tint=(.20, .006, .008), glow=True), Part('Madeira', cyl((0, .31, 0), .028, .03), (-.05, .26, -.05), (.05, .36, .05), .008, 200)])
    save('Moedas', [Part('Bronze', U(*[move(cyl((0, 0, 0), .055, .008, e=.003), (.13 * np.cos(i * 2.4) * (i / 12) ** .5, .012 + .015 * (12 - i) / 4, .13 * np.sin(i * 2.4) * (i / 12) ** .5), rot(x=(i * 37) % 30 - 15, z=(i * 53) % 30 - 15)) for i in range(12)]), (-.22, -.02, -.22), (.22, .12, .22), .007, 1400, tint=(2.0, 1.45, .55))])
def ITEM(P):
    b = (np.abs(P[:, 1]) / .016 + np.abs(P[:, 0]) / (.042 * np.clip((.70 - P[:, 2]) / .2, 0, 1) ** .6 + 1e-4) - 1) * .011
    return np.minimum(np.maximum.reduce([b, P[:, 2] - .695, -.32 - P[:, 2]]), np.minimum(cap((-.15, 0, -.30), (.15, 0, -.30), .018)(P), ell((0, 0, -.58), (.028, .028, .028))(P)))

def floor():
    if ONLY and 'Chao' not in ONLY: return
    n = 121; g = np.linspace(-18, 18, n); X, Z = np.meshgrid(g, g, indexing='ij'); P = np.stack([X, X * 0, Z], -1).reshape(-1, 3).astype(np.float32)
    P[:, 1] = noise(P, .35) * .035; N = np.stack([-(noise(P + A(.1, 0, 0), .35) - noise(P - A(.1, 0, 0), .35)) * .175, np.ones(len(P)), -(noise(P + A(0, 0, .1), .35) - noise(P - A(0, 0, .1), .35)) * .175], -1); N /= ln(N)[:, None]
    d = 18 - np.abs(P[:, [0, 2]]).max(1); C = np.ones((len(P), 4)); c = (.62 + .5 * np.clip(noise(P, .22) * 1.5 + .5, 0, 1)) * np.clip(.35 + d * .35, 0, 1); C[:, :3] = c[:, None]
    red = np.clip((noise(P + 9, .45) - .22) * 5, 0, 1)[:, None] * .75; C[:, :3] = C[:, :3] * (1 - red) + C[:, :3] * A(.62, .13, .10) * red
    i, j = np.meshgrid(np.arange(n - 1), np.arange(n - 1), indexing='ij'); a = (i * n + j).ravel(); I = np.concatenate([np.stack([a, a + 1, a + n], -1), np.stack([a + 1, a + n + 1, a + n], -1)])
    fn = np.cross(P[I[0, 1]] - P[I[0, 0]], P[I[0, 2]] - P[I[0, 0]]); assert fn[1] > 0
    b = bytearray(b'ZMSH') + struct.pack('<ii', 0, 1) + struct.pack('B', 4) + b'Piso' + struct.pack('<ii', len(P), I.size)
    for v, t in ((P, '<f4'), (N, '<f4'), (P[:, [0, 2]] / 4.5, '<f4'), (np.clip(C, 0, 1) * 255, 'u1'), (np.zeros((len(P), 2)), 'u1'), (np.ones(len(P)), '<f4'), (I, '<i4')): b += v.astype(t).tobytes()
    open(f'{OUT}/Chao.bytes', 'wb').write(b); print('Chao', len(I))

for n, f in (('Heroi', hero), ('Oco', hollow), ('Penitente', penitent), ('Vharok', vharok)):
    if not ONLY or n in ONLY: save(n, f(), True)
floor()
if not ONLY or not set(ONLY) <= {'Heroi', 'Oco', 'Penitente', 'Vharok', 'Chao'}: env()
