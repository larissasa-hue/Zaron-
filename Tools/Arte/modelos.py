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
SH = (.20, 1.49, 0); EL = (SH[0] + .30 * s35, 1.49 - .30 * c35, 0); WR = (EL[0] + .27 * s35, EL[1] - .27 * c35, 0); HA = (WR[0] + .09 * s35, WR[1] - .09 * c35, 0)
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

def set_shoulder(x):
    """Muda a largura dos ombros do esqueleto para o próximo modelo."""
    global SH, EL, WR, HA
    d = x - SH[0]; SH, EL, WR, HA = [(q[0] + d, q[1], q[2]) for q in (SH, EL, WR, HA)]
    for n, q in (('Braco', SH), ('Antebraco', EL), ('Mao', WR)):
        for side, v in (('D', q), ('E', m(q))): i = BI[n + side]; BONES[i] = (BONES[i][0], BONES[i][1], v)
    for n, q in (('Braco', EL), ('Antebraco', WR), ('Mao', HA)): ENDS[n + 'D'] = q; ENDS[n + 'E'] = m(q)

TILE = dict(Aco=.55, Bronze=.7, Tecido=.45, Couro=.35, Pele=.9, PeleViva=.5, Ouro=.5, Linho=.45, Cabelo=.35, Osso=.4, Madeira=.8, Pedra=2.0, Muro=3.0, Piso=4.5, Lama=5.0, Basalto=5.0, Neve=5.0, Calcada=4.0, Escama=.8, Areia=5.0, Folhas=4.0)

class Part:
    def __init__(s, mat, f, lo, hi, h, tris, bone=None, tint=(1, 1, 1), glow=False, paint=None, snow=0):
        s.mat, s.f, s.lo, s.hi, s.h, s.tris, s.bone, s.tint, s.glow, s.paint, s.snow = mat, f, A(*lo), A(*hi), h, tris, bone, tint, glow, paint, snow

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
    if p.snow: w = np.clip((N[:, 1] - .45 + .3 * noise(V, 1.5)) * 4, 0, 1)[:, None] * p.snow; C[:, :3] = C[:, :3] * (1 - w) + w * A(.86, .92, 1.0) * ao[:, None]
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
    if bones:       # tudo que está na mão direita além dela mesma vira um modelo à parte
        held = [p for p in parts if p.bone == 'MaoD' and p.hi[2] > .5 or p.bone == 'MaoD' and p.lo[2] < -.15]
        if held:
            parts = [p for p in parts if p not in held]; w = A(*WR)
            save_raw('Arma' + name, [Part(p.mat, move(p.f, -w), p.lo - w, p.hi - w, p.h, p.tris, None, p.tint, p.glow, (lambda V, q=p.paint: q(V + w)) if p.paint else None) for p in held])
    save_raw(name, parts, bones)
def save_raw(name, parts, bones=False):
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
def rags(top, end, r0, r1, seed, amp=.16, sq=1.1, holes=True):
    def f(P):
        a = np.arctan2(P[:, 0], P[:, 2]); t = np.clip((top - P[:, 1]) / (top - end), 0, 1); r = np.hypot(P[:, 0] / sq, P[:, 2]); R = r0 + (r1 - r0) * t + .016 * np.sin(a * 9 + seed + 2 * np.sin(3 * a)) * t
        hole = .34 - noise(P + seed, 6) - .1 * t
        return np.maximum.reduce([np.abs(r - R) - .008, P[:, 1] - top, end + amp * (noise(np.stack([np.sin(a), a * 0, np.cos(a)], -1) + seed, 4) + .3) - P[:, 1], .05 * -hole if holes else -1 + 0 * t]) * .85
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

# ---------- conjuradores ----------
def face(c=(0, 1.70, .02), s=1.0, fem=False):
    """Cabeça humana simples: crânio, queixo, nariz, boca, órbitas e orelhas."""
    x, y, z = c; k = lambda a, b, d: (x + a * s, y + b * s, z + d * s); r = lambda *v: tuple(q * s for q in v)
    if fem:
        f = S(.06 * s, ell(k(0, .030, -.012), r(.073, .092, .092)), ell(k(0, -.040, .028), r(.052, .058, .058)), ell(k(0, -.088, .056), r(.016, .014, .016)))
        f = S(.030 * s, f, mirror(ell(k(.038, -.020, .062), r(.019, .016, .018))))
        f = S(.012 * s, f, cap(k(0, .014, .086), k(0, -.018, .0975), .0042 * s, .0070 * s), mirror(ell(k(.0065, -.020, .090), r(.0055, .005, .007))))
        f = cut(f, mirror(ell(k(.030, .012, .097), r(.019, .011, .012))), .014 * s)
        f = S(.005 * s, f, mirror(ell(k(.0065, -.0445, .0845), r(.0105, .0050, .008))), ell(k(0, -.0545, .0835), r(.0135, .0066, .009)))
        return U(cut(f, ell(k(0, -.0492, .093), r(.0165, .0011, .008)), .002), mirror(S(.01 * s, ell(k(.072, 0, -.008), r(.008, .022, .014)))))
    f = S(.05 * s, ell(k(0, .03, -.015), r(.074, .092, .092)), ell(k(0, -.045, .025), r(.056, .062, .062)), ell(k(0, -.092, .055), r(.024, .018, .022)))
    f = S(.018 * s, f, mirror(ell(k(.040, -.022, .062), r(.020, .014, .018))), mirror(ell(k(.030, .036, .076), r(.026, .008, .014))))
    f = S(.012 * s, f, cap(k(0, .022, .084), k(0, -.020, .106), .0065 * s, .011 * s), mirror(ell(k(.010, -.022, .092), r(.008, .007, .010))))
    f = cut(f, mirror(ell(k(.030, .014, .094), r(.017, .009, .016))), .012 * s)
    f = S(.006 * s, f, ell(k(0, -.047, .083), r(.021, .0055, .010)), ell(k(0, -.058, .081), r(.018, .006, .010)))
    return U(cut(f, ell(k(0, -.0525, .094), r(.020, .0018, .010)), .003), mirror(S(.01 * s, ell(k(.074, 0, -.008), r(.010, .026, .017)))))
def makeup(s=.95, y=1.70, z=.02):
    """Lábios e sombra nos olhos, pintados nos vértices."""
    def f(V):
        lip = np.clip(1.6 - np.hypot(V[:, 0] / (.0175 * s), (V[:, 1] - y + .0495 * s) / (.0105 * s)), 0, 1) * (V[:, 2] > z + .07 * s); eye = np.clip(1.5 - np.hypot((np.abs(V[:, 0]) - .030 * s) / (.021 * s), (V[:, 1] - y - .014 * s) / (.012 * s)), 0, 1) * (V[:, 2] > z + .04)
        c = np.ones((len(V), 3)); c = c + lip[:, None] * (np.array([.80, .28, .28]) - 1); return c * (1 - .72 * eye[:, None])
    return f
def eyes(color, c=(0, 1.70, .02), s=1.0): return Part('Osso', mirror(ell((c[0] + .030 * s, c[1] + .014 * s, c[2] + .079 * s), (.0125 * s, .0075 * s, .008 * s))), (-.07, c[1] - .03, c[2] + .05), (.07, c[1] + .05, c[2] + .12), .0035, 160, 'Cabeca', color, True)
def human(chest, waist, hip, ru=.045, rf=.038, rw=.030, bust=0):
    f = [ell((0, 1.37, 0), (chest, .17, chest * .66)), ell((0, 1.15, 0), (waist, .17, waist * .74)), ell((0, .97, 0), (hip, .13, hip * .74)), mirror(cap((.05, 1.50, 0), (SH[0] - .01, 1.485, 0), .048)), arm(ru, rf, rw), leg(.082, .055, .040), cap((0, 1.5, 0), (0, 1.63, .01), .046 if bust else .056), foot(.85)]
    if bust: f.append(mirror(ell((.068, 1.375, .078), (.062, .058, .055))))
    return S(.07, *f)
def grip_at(z): return (HA[0], HA[1] + .028, .01 + z)
def fingers(r=.036): return mirror(U(fist(WR, r), *[cap((HA[0] - .012 + .014 * i, HA[1] + .035 - .006 * i, .030), (HA[0] - .010 + .014 * i, HA[1] - .002 - .006 * i, .036), .0085) for i in range(3)]))
def hands(mat, tint, r=.036): return [Part(mat, fingers(r), (min(a, b), .85, -.1), (max(a, b), 1.1, .1), .006, 700, bn, tint) for a, b, bn in ((-.75, -.35, 'MaoE'), (.35, .75, 'MaoD'))]
def wide_sleeve(flare, tint, h=.011, cloth='Tecido'):
    f = mirror(lambda P: np.maximum(np.abs(cap((SH[0] + .05, 1.42, 0), (WR[0] - .02, WR[1] + .02, -.03), .075, flare)(P) + .018 * noise(P, 9)) - .009, np.maximum(-(P @ A(s35, -c35, 0)) + SH[0] * s35 - 1.44 * c35, (P @ A(s35, -c35, 0)) - (WR[0] * s35 - WR[1] * c35) + .03 + .04 * noise(P, 8))))
    return [Part(cloth, f, (min(a, b), .75, -.3), (max(a, b), 1.52, .3), h, 1700, ['Braco' + y, 'Antebraco' + y], tint) for a, b, y in ((-.8, -.12, 'E'), (.12, .8, 'D'))]
def trim(f, y, w=.018): return both(grow(f, .006), lambda P: np.abs(P[:, 1] - y) - w)

def mago():
    set_shoulder(.20); body = human(.165, .14, .155); navy = (.030, .035, .075); gold = (.9, .85, .8)
    robe = rags(1.12, .03, .150, .36, 3.3, .05, 1.1, False); over = both(rags(1.36, .10, .19, .33, 5.1, .10, 1.12, False), lambda P: .07 + .16 * np.clip(1.1 - P[:, 1], 0, 1) - np.abs(P[:, 0]) - (P[:, 2] < 0) * 9)
    mantle = lambda P: np.minimum.reduce([both(shell(ell((0, 1.44 - .05 * i, -.01), (.275 + .03 * i, .15, .185 + .02 * i)), 0, .009), half((0, -1, 0), -1.44 + .075 * i))(P) + .004 * np.sin(np.arctan2(P[:, 0], P[:, 2]) * 24) * (i == 2) for i in range(3)])
    hoodb = S(.06, ell((0, 1.75, -.03), (.135, .155, .155)), ell((0, 1.80, -.16), (.055, .06, .10)), ell((0, 1.56, -.03), (.17, .07, .15)))
    hood = both(shell(rough(hoodb, .012, 8), 0, .010), lambda P: -(ell((0, 1.72, .17), (.100, .15, .14))(P)), half((0, -1, 0), -1.53))
    def beard(P):
        t = np.clip((1.665 - P[:, 1]) / .36, 0, 1); w = .068 * (1 - t ** 1.6) + .006; z = .070 + .055 * t; q = np.hypot(P[:, 0] / w, (P[:, 2] - z) / (.042 * (1 - .6 * t)))
        return np.maximum((q - 1) * .03 + .006 * np.sin(P[:, 0] * 210 + 5 * noise(P * A(1, .3, 1), 8)), np.maximum(1.30 - P[:, 1], P[:, 1] - 1.675)) * .7
    must = mirror(line([(.004, 1.672, .118), (.030, 1.662, .108), (.050, 1.62, .098)], [.012, .012, .004])); brow = mirror(line([(.012, 1.733, .098), (.048, 1.742, .080)], [.009, .005]))
    belt = both(shell(ell((0, 1.06, 0), (.185, .3, .150)), 0, .012), lambda P: np.abs(P[:, 1] - 1.06) - .03)
    books = U(box((.19, .93, .06), (.035, .065, .050), .008, rot(y=25)), box((-.20, .96, .05), (.03, .045, .045), .012), *[cap((-.12 + .05 * i, 1.02, .145), (-.12 + .05 * i, .92 - .01 * (i % 2), .165), .014) for i in range(3)])
    # Cajado: três garras de aço seguram os cristais de fogo, gelo e raio.
    shaft = rough(line([grip_at(-1.02), grip_at(-.4), grip_at(.25), grip_at(.62)], [.017, .021, .020, .026]), .006, 12); gx, gy, _ = grip_at(0); claws = []; gems = []
    for i in range(3):
        a = i * 2.094 + .5; q = lambda r, z: (gx + r * np.cos(a), gy + r * np.sin(a), z); claws.append(line([q(.01, .58), q(.10, .68), q(.12, .80), q(.05, .92)], [.018, .015, .012, .004]))
        gems.append(ell(q(.058, .755), (.026, .026, .060)))
    gem = [Part('Osso', g, (gx - .12, gy - .12, .66), (gx + .12, gy + .12, .86), .006, 260, 'MaoD', c, True) for g, c in zip(gems, ((1, .16, .02), (.10, .50, 1), (.62, .28, 1)))]
    return [Part('Linho', S(.03, body, foot()), LO, HI, .015, 2200, BODY, (.05, .05, .07)), Part('Linho', robe, (-.5, -.02, -.45), (.5, 1.14, .45), .013, 3600, LEGS, navy, paint=dirt), Part('Linho', over, (-.45, 0, -.45), (.45, 1.4, .45), .012, 3800, LEGS + ['Coluna', 'Peito'], (.030, .065, .26), paint=dirt),
        Part('Linho', mantle, (-.4, 1.2, -.3), (.4, 1.62, .3), .010, 3600, 'Peito', (.022, .045, .185)), Part('Linho', hood, (-.25, 1.45, -.34), (.25, 1.98, .2), .010, 2400, 'Cabeca', (.022, .045, .185)), *wide_sleeve(.135, (.030, .065, .26), .011, 'Linho'),
        Part('Ouro', U(mirror(box((.075, 1.30, .178), (.012, .11, .006), .003, rot(x=-6))), ell((0, 1.47, .175), (.030, .036, .012)), trim_ring(1.06, .20, .163), torus((0, 1.545, -.01), .150, .012)), (-.25, 1.0, -.25), (.25, 1.6, .25), .008, 2000, 'Peito', gold),
        Part('PeleViva', S(.02, face(), cap((0, 1.56, 0), (0, 1.63, .01), .052)), (-.11, 1.52, -.12), (.11, 1.84, .16), .0055, 2600, 'Cabeca', (.95, .85, .80)), Part('Cabelo', U(beard, must, brow), (-.1, 1.28, .02), (.1, 1.77, .17), .0055, 2600, 'Cabeca', (.62, .62, .66)), eyes((.25, .55, 1)),
        Part('Couro', U(belt, books), (-.3, .8, -.25), (.3, 1.14, .25), .009, 1500, 'Quadril', (.9, .7, .55)), *hands('PeleViva', (.95, .85, .80)), Part('Madeira', shaft, (gx - .06, gy - .06, -1.05), (gx + .06, gy + .06, .70), .009, 1300, 'MaoD', (.9, .75, .65)), Part('Aco', U(*claws, *[torus((gx, gy, z), .026, .009, 2) for z in (.10, .20, .56)]), (gx - .16, gy - .16, .05), (gx + .16, gy + .16, .96), .007, 1500, 'MaoD', (.9, .85, .9)), *gem]
def trim_ring(y, rx, rz, r=.010): return lambda P: np.hypot((np.hypot(P[:, 0] / rx, P[:, 2] / rz) - 1) * min(rx, rz), P[:, 1] - y) - r

def long_hair(length, width, seed, back=-.10, braid=False):
    def f(P):
        t = np.clip((1.80 - P[:, 1]) / length, 0, 1); w = .085 + width * np.sin(np.clip(t * 1.5, 0, 1.57)); z = back - .035 * np.sin(t * 3.1); st = .008 * np.sin(P[:, 0] * 150 + seed + 6 * noise(P * A(1, .12, 1), 6)) + .012 * np.sin(P[:, 0] * 42 + seed + 3 * t)
        q = np.hypot(P[:, 0] / w, (P[:, 2] - z) / (.060 * (1 - .45 * t))); return np.maximum((q - 1) * .05 + st, np.maximum(1.80 - length + .07 * noise(P * A(1, 0, 0) + seed, 14) - P[:, 1], P[:, 1] - 1.80)) * .6
    crown = both(rough(shell(ell((0, 1.735, -.005), (.088, .103, .105)), .004, .011), .004, 26), lambda P: -(ell((0, 1.695, .13), (.066, .085, .085))(P)), half((0, -1, 0), -1.60))
    return U(crown, f)

def sacerdotisa():
    set_shoulder(.165); body = human(.138, .108, .152, .036, .031, .025, bust=1); ivory = (.74, .70, .62); red = (.22, .025, .03); gold = (1, .95, .9)
    gown = both(shell(body, .013, .009), half((0, -1, 0), -1.0), half((0, 1, 0), 1.475), lambda P: np.abs(P[:, 0]) - .205); skirt = rags(1.08, .02, .118, .34, 1.9, .03, 1.12, False)
    tab = both(rags(1.09, .12, .135, .345, 6.0, .03, 1.12, False), lambda P: np.abs(P[:, 0]) - .055 - .05 * np.clip(1.08 - P[:, 1], 0, 1)); edge = both(grow(tab, .004), lambda P: -(np.abs(P[:, 0]) - .043 - .05 * np.clip(1.08 - P[:, 1], 0, 1)))
    def cape(P):
        t = np.clip((1.50 - P[:, 1]) / 1.42, 0, 1); w = .15 + .24 * t ** .8; z = -.115 - .17 * t + .026 * t ** .5 * np.sin(P[:, 0] * 38 + 2 * noise(P * A(1, .3, 0), 3)) + .10 * (P[:, 0] / w) ** 2
        return np.maximum.reduce([np.abs(P[:, 2] - z) - .009, np.abs(P[:, 0]) - w, P[:, 1] - 1.51, .06 + .02 * noise(P * A(1, 0, 0), 9) - P[:, 1]]) * .8
    veil = both(shell(rough(S(.06, ell((0, 1.755, -.03), (.118, .130, .135)), ell((0, 1.58, -.08), (.16, .16, .10))), .010, 7), 0, .008), lambda P: -(ell((0, 1.69, .15), (.088, .150, .15))(P)), half((0, -1, 0), -1.46), lambda P: P[:, 2] - .06)
    sun = [torus((0, 1.80, -.085), .175, .009, 2), torus((0, 1.80, -.085), .125, .005, 2)] + [cap((.18 * np.sin(a), 1.80 + .18 * np.cos(a), -.085), (r * np.sin(a), 1.80 + r * np.cos(a), -.085), .008, .002) for a, r in [(i * np.pi / 8, .275 if i % 2 == 0 else .225) for i in range(-6, 7)]]
    diadem = U(both(trim_ring(1.775, .097, .112, .008), half((0, 0, -1), .02)), ell((0, 1.785, .108), (.011, .017, .007)), mirror(cap((.0, 1.775, .110), (.035, 1.80, .098), .005)))
    collar = U(both(shell(ell((0, 1.49, 0), (.17, .075, .125)), 0, .010), half((0, -1, 0), -1.485)), *[ell((.115 * np.sin(a), 1.475 - .035 * np.cos(a), .11 * np.cos(a)), (.011, .014, .009)) for a in np.linspace(-1.2, 1.2, 7)], ell((0, 1.415, .148), (.022, .028, .010)))
    pads = mirror(U(*[both(shell(ell((SH[0] + .018 + .022 * i, 1.525 - .030 * i, 0), (.085 - .006 * i, .055, .085 - .004 * i)), 0, .007), half((-.45, -.89, 0), -.45 * (SH[0] + .018 + .022 * i) - .89 * (1.525 - .030 * i) + .012)) for i in range(2)]))
    belt = U(trim_ring(1.085, .125, .098, .014), trim_ring(1.045, .140, .108, .008), ell((0, 1.07, .112), (.030, .036, .012)), mirror(cap((.03, 1.06, .115), (.045, .72, .20), .006)), mirror(ell((.046, .70, .205), (.013, .020, .010))))
    gx, gy, _ = grip_at(0); shaft = line([grip_at(-1.0), grip_at(.58)], [.013, .015]); head = [torus((gx, gy, .76), .105, .012, 0), torus((gx, gy, .76), .062, .006, 0), ell(grip_at(.56), (.026, .026, .035)), ell(grip_at(.10), (.022, .022, .014)), ell(grip_at(-.10), (.022, .022, .014)), ell(grip_at(-1.0), (.02, .02, .035))]
    head += [cap((gx, gy + .11 * np.sin(a), .76 + .11 * np.cos(a)), (gx, gy + r * np.sin(a), .76 + r * np.cos(a)), .009, .002) for a, r in [(i * np.pi / 6, .20 if i % 2 == 0 else .16) for i in range(12) if i != 6]]
    skin = (1.08, 1.0, .97)
    return [Part('PeleViva', S(.02, face(fem=True, s=.95), cap((0, 1.50, 0), (0, 1.63, .01), .041)), (-.1, 1.46, -.12), (.1, 1.83, .15), .0042, 4200, 'Cabeca', skin, paint=makeup()), eyes((1, .70, .25), s=.95), Part('Cabelo', long_hair(.78, .055, 2.0, -.085), (-.2, .95, -.2), (.2, 1.87, .13), .008, 4200, ['Cabeca', 'Peito', 'Capa1'], (.55, .30, .13)),
        Part('PeleViva', body, LO, HI, .013, 2600, BODY, skin), Part('Linho', gown, (-.25, .95, -.2), (.25, 1.5, .22), .009, 2800, ['Quadril', 'Coluna', 'Peito'], ivory), Part('Linho', skirt, (-.5, -.02, -.45), (.5, 1.1, .45), .012, 4200, LEGS, ivory, paint=dirt), Part('Linho', tab, (-.25, .05, -.45), (.25, 1.12, .45), .010, 2200, LEGS, red),
        Part('Ouro', edge, (-.25, .05, -.45), (.25, 1.12, .45), .009, 2200, LEGS, gold), Part('Linho', cape, (-.45, 0, -.45), (.45, 1.54, .05), .011, 4000, CAPE, red, paint=dirt), Part('Linho', veil, (-.22, 1.42, -.2), (.22, 1.92, .1), .009, 2400, 'Cabeca', (.72, .68, .60)), *wide_sleeve(.105, ivory, .010, 'Linho'),
        Part('Ouro', U(diadem, *sun), (-.3, 1.55, -.11), (.3, 2.1, .13), .006, 3600, 'Cabeca', gold), Part('Ouro', U(collar, belt), (-.2, .65, -.16), (.2, 1.58, .24), .007, 3400, ['Peito', 'Quadril'], gold), *[Part('Ouro', pads, (min(a, b), 1.42, -.12), (max(a, b), 1.62, .12), .007, 900, bn, gold) for a, b, bn in ((-.35, -.05, 'BracoE'), (.05, .35, 'BracoD'))],
        *hands('PeleViva', skin, .031), Part('Ouro', U(shaft, *head), (gx - .05, gy - .22, -1.05), (gx + .05, gy + .22, .98), .0065, 3600, 'MaoD', gold), Part('Osso', ell((gx, gy, .76), (.030, .036, .036)), (gx - .05, gy - .05, .7), (gx + .05, gy + .05, .82), .006, 300, 'MaoD', (1, .62, .20), True)]

def antlers(size, thin=1.0):
    q = lambda x, y, z: (.05 + x * size, 1.83 + y * size, -.02 + z * size); r = .015 * thin
    return mirror(U(line([q(0, 0, 0), q(.13, .10, -.05), q(.20, .26, -.06), q(.17, .43, .0), q(.10, .54, .05)], [r * 1.3, r * 1.1, r, r * .8, .003]), line([q(.13, .10, -.05), q(.17, .13, .07), q(.15, .21, .14)], [r, r * .8, .003]), line([q(.20, .26, -.06), q(.31, .33, -.03), q(.34, .45, .02)], [r, r * .8, .003]), line([q(.18, .36, -.03), q(.26, .47, .0), q(.27, .56, .03)], [r * .8, r * .6, .003])))
def beast_skull(c=(0, 1.775, .055), s=1.0):
    x, y, z = c; k = lambda a, b, d: (x + a * s, y + b * s, z + d * s); r = lambda *v: tuple(q * s for q in v)
    f = S(.04 * s, ell(k(0, .035, -.03), r(.090, .065, .085)), cap(k(0, .015, .04), k(0, -.030, .165), .044 * s, .024 * s), mirror(ell(k(.055, .010, .02), r(.030, .020, .040))))
    f = cut(f, U(mirror(ell(k(.052, .018, .062), r(.022, .020, .028))), mirror(ell(k(.012, -.022, .185), r(.009, .010, .022))), ell(k(0, -.055, -.02), r(.082, .06, .10))), .008)
    return U(f, *[mirror(cap(k(.026 + .004 * i, -.045, .145 - .024 * i), k(.027 + .004 * i, -.070 + .006 * i, .147 - .024 * i), .0055 * s, .002)) for i in range(4)])
def fur(f, amp=.016): return lambda P: f(P) + amp * np.sin(P[:, 0] * 70 + 9 * noise(P, 7)) * np.sin(P[:, 1] * 38 + P[:, 2] * 60 + 7 * noise(P + 5, 6)) * .5 + noise(P, 16) * amp * .8

def xama(fem):
    set_shoulder(.165 if fem else .205); teal = (.12, .85, .62); skin = (.80, .66, .58) if not fem else (.92, .76, .66)
    body = human(.138, .110, .152, .037, .032, .026, bust=1) if fem else S(.05, human(.178, .142, .155, .058, .046, .034), mirror(ell((.080, 1.40, .095), (.080, .058, .035))), *[mirror(ell((.036, 1.24 - .062 * i, .098), (.034, .028, .018))) for i in range(3)])
    head = S(.02, face(fem=fem, s=.95 if fem else 1.0), cap((0, 1.50, 0), (0, 1.63, .01), .043 if fem else .060))
    cloak = fur(S(.05, both(shell(ell((0, 1.45, -.03), (.29 if not fem else .245, .16, .21 if not fem else .185)), 0, .030), half((0, -1, 0), -1.40), lambda P: .115 - np.hypot(P[:, 0], np.minimum(P[:, 2] - .2, 0) * 1.6) - (P[:, 2] < -.02) * 9)))
    def cape(P):
        t = np.clip((1.45 - P[:, 1]) / 1.1, 0, 1); w = .17 + .18 * t ** .8; z = -.17 - .12 * t + .03 * t ** .5 * np.sin(P[:, 0] * 30 + 2 * noise(P * A(1, .3, 0), 3)) + .10 * (P[:, 0] / w) ** 2; end = .34 + .16 * noise(P * A(1, 0, 0) + 4, 13)
        return np.maximum.reduce([np.abs(P[:, 2] - z) - .014 - .006 * noise(P, 20), np.abs(P[:, 0]) - w, P[:, 1] - 1.46, end - P[:, 1]]) * .8
    kilt = rags(1.05, .42 if not fem else .20, .150, .26 if not fem else .29, 8.0, .16, 1.12)
    strips = both(rags(1.07, .16, .163, .30, 3.0, .10, 1.12), lambda P: .02 - np.abs(np.sin(np.arctan2(P[:, 0], P[:, 2]) * 4.5)) * .06 - .012)
    top = both(shell(body, .012, .009), half((0, -1, 0), -1.0), half((0, 1, 0), 1.45), lambda P: np.abs(P[:, 0]) - .185) if fem else both(shell(body, .012, .010), lambda P: np.abs(P[:, 0] * .72 + (P[:, 1] - 1.30) * .69) - .026, half((0, -1, 0), -1.02), half((0, 1, 0), 1.50))
    wraps = U(mirror(U(*[move(torus((0, 0, 0), .050 - .004 * i - (.012 if fem else 0), .010), tuple(np.array(EL) + (np.array(WR) - np.array(EL)) * (.35 + .15 * i)), rot(z=35)) for i in range(4)])), *[mirror(torus((.128, .20 + .045 * i, 0), .056 + .003 * i, .010)) for i in range(5)])
    R = .150 if not fem else .128; beads = U(*[ell((R * np.sin(a) * 1.05, 1.47 - .085 * np.cos(a) ** 2 * (a * a < 2.5), R * .80 * np.cos(a) + .02), (.013, .013, .013)) for a in np.linspace(-1.5, 1.5, 17)], *[cap((R * np.sin(a), 1.385, R * .82 * np.cos(a) + .035), (R * np.sin(a) * 1.05, 1.315 - .02 * np.cos(a * 3), R * .86 * np.cos(a) + .045), .010, .002) for a in np.linspace(-.7, .7, 7)], move(skull((0, 0, 0), .42, 0), (.0, 1.07, .165)), mirror(move(skull((0, 0, 0), .34, 0), (.115, 1.04, .125), rot(y=35))))
    feathers = U(*[mirror(ell((SH[0] + .05 + .018 * i, 1.55 - .02 * i, -.07 + .035 * i), (.010, .070, .016))) for i in range(4)])
    marks = [Part('Osso', both(shell(body, .003, .0045), g), (-.2, 1.0, 0), (.2, 1.5, .2), .006, 700, ['Coluna', 'Peito'], teal, True) for g in ([lambda P: np.minimum(np.abs(np.hypot(P[:, 0], P[:, 1] - 1.33) - .060) - .005, np.maximum(np.abs(np.abs(P[:, 0]) - .018) - .005, np.abs(P[:, 1] - 1.19) - .075)) + (P[:, 2] < .02) * 9.] if not fem else [])]
    gx, gy, _ = grip_at(0); shaft = rough(line([grip_at(-1.0), grip_at(-.3), grip_at(.3), grip_at(.66)], [.016, .021, .019, .023]), .010, 9); st = move(skull((0, 0, 0), .95, .01), (gx, gy, .78), rot(x=90))
    horns = U(*[line([(gx + sx * .05, gy, .84), (gx + sx * .13, gy, .90), (gx + sx * .15, gy, 1.02)], [.016, .012, .003]) for sx in (-1, 1)], *[cap((gx + sx * .03, gy - .02, .66), (gx + sx * .06, gy - .06, .48 - .04 * sx), .008, .004) for sx in (-1, 1)])
    hair = long_hair(.80, .050, 5.0, -.085) if fem else long_hair(.52, .045, 5.0, -.085); braids = mirror(U(*[ell((.092 + .010 * np.sin(i * .5), 1.62 - .034 * i, .045 + .010 * np.cos(i)), (.016, .021, .016)) for i in range(11 if fem else 7)]))
    return [Part('PeleViva', body, LO, HI, .011, 4200, BODY, skin), Part('PeleViva', head, (-.11, 1.46, -.12), (.11, 1.84, .16), .0042, 4200, 'Cabeca', skin, paint=makeup() if fem else None), eyes(teal, s=.95 if fem else 1.0), Part('Osso', U(beast_skull(s=.95 if fem else 1.08), antlers(.62 if fem else .85, .85 if fem else 1)), (-.42, 1.68, -.1), (.42, 2.35, .30), .0065, 5200, 'Cabeca', (.85, .77, .62)),
        Part('Cabelo', U(hair, braids), (-.2, .95, -.2), (.2, 1.87, .14), .008, 3600, ['Cabeca', 'Peito', 'Capa1'], (.10, .075, .06)), Part('Cabelo', cloak, (-.38, 1.32, -.3), (.38, 1.68, .26), .011, 4200, 'Peito', (.20, .145, .10)), Part('Cabelo', cape, (-.42, .15, -.42), (.42, 1.5, 0), .012, 3800, CAPE, (.17, .12, .085)),
        Part('Couro', U(kilt, top), (-.42, .1, -.4), (.42, 1.52, .4), .011, 4200, LEGS + ['Coluna', 'Peito'], (.85, .62, .48), paint=dirt), Part('Tecido', strips, (-.42, .1, -.4), (.42, 1.1, .4), .011, 2600, LEGS, (.055, .16, .13), paint=dirt), Part('Couro', U(wraps, foot(1.0)), LO, (.75, 1.35, .5), .010, 3200, BODY, (.7, .5, .4)),
        Part('Osso', beads, (-.2, .95, -.1), (.2, 1.52, .26), .006, 3000, ['Peito', 'Quadril'], (.85, .78, .65)), Part('Cabelo', feathers, (-.35, 1.4, -.12), (.35, 1.66, .08), .007, 900, 'Peito', (.05, .22, .18)), *marks,
        *hands('PeleViva', skin, .031 if fem else .040), Part('Madeira', shaft, (gx - .06, gy - .06, -1.05), (gx + .06, gy + .06, .72), .009, 1400, 'MaoD', (.8, .66, .55)), Part('Osso', U(st, horns), (gx - .2, gy - .16, .44), (gx + .2, gy + .16, 1.06), .0065, 2600, 'MaoD', (.85, .77, .62)),
        Part('Osso', mirror_at(gx, ell((gx + .031, gy + .078, .79), (.013, .013, .013))), (gx - .06, gy + .04, .75), (gx + .06, gy + .11, .83), .005, 200, 'MaoD', teal, True)]
def mirror_at(x, f): return U(f, lambda P: f(A(2 * x, 0, 0) + P * A(-1, 1, 1)))

def pickups():
    def ghost(P):
        t = np.clip((1.45 - P[:, 1]) / 1.35, 0, 1); a = np.arctan2(P[:, 0], P[:, 2] + .25 * t); r = np.hypot(P[:, 0], P[:, 2] + .30 * t ** 1.5); R = .13 + .16 * np.sin(np.clip(t * 2.2, 0, 1.57)) - .22 * np.clip(t - .55, 0, 1) + .022 * np.sin(a * 7 + t * 5) * t
        return np.maximum.reduce([r - R, P[:, 1] - 1.45, .12 + .30 * np.abs(noise(np.stack([np.sin(a), a * 0, np.cos(a)], -1), 3)) - P[:, 1]]) * .7
    hood_ = cut(S(.08, ghost, ell((0, 1.47, .02), (.15, .18, .16))), ell((0, 1.47, .16), (.090, .12, .11)), .02); arms_ = mirror(line([(.14, 1.28, .03), (.24, 1.12, .20), (.20, 1.10, .42)], [.055, .045, .018])); claws = mirror(U(*[line([(.20 + .02 * i, 1.10, .42), (.19 + .035 * i, 1.07, .52), (.18 + .03 * i, 1.01, .58)], [.011, .008, .002]) for i in (-1, 0, 1)]))
    grad = lambda V: (np.clip((V[:, 1:2] - .15) / 1.0, .10, 1) ** 1.3) * np.clip(.45 + noise(V, 5)[:, None] * 1.4, .15, 1)
    save('Fantasma', [Part('Osso', S(.04, hood_, arms_), (-.4, .05, -.6), (.4, 1.7, .5), .014, 3400, tint=(.05, .42, .32), glow=True, paint=grad), Part('Osso', U(move(skull((0, 0, 0), 1, .02), (0, 1.46, .02)), claws), (-.3, .95, -.15), (.3, 1.6, .6), .009, 2400, tint=(.18, .62, .48), glow=True, paint=lambda V: np.clip(.4 + (V[:, 2:3]) * 5, .12, 1))])
    r = np.random.default_rng(8); stems, buds = [], []
    for i in range(7): a = i * 2.4; d = .05 + .10 * r.random(); h = .20 + .16 * r.random(); top = (d * 1.7 * np.cos(a), h, d * 1.7 * np.sin(a)); stems.append(line([(d * .3 * np.cos(a), 0, d * .3 * np.sin(a)), (d * np.cos(a), h * .6, d * np.sin(a)), top], [.010, .007, .005])); buds.append(ell(top, (.022, .036, .022))); stems.append(ell((d * 1.2 * np.cos(a + .5), h * .35, d * 1.2 * np.sin(a + .5)), (.045, .008, .028)))
    save('Erva', [Part('Cabelo', U(*stems), (-.35, -.01, -.35), (.35, .45, .35), .008, 1500, tint=(.10, .20, .07)), Part('Osso', U(*buds), (-.35, .1, -.35), (.35, .45, .35), .008, 900, tint=(.75, .30, 1), glow=True)])
    def shard(c, h, w, tilt):
        def f(P): q = (P - A(*c)) @ tilt; k = np.maximum.reduce([np.abs(q[:, 0]) * .87 + np.abs(q[:, 2]) * .5, np.abs(q[:, 2])]); return np.maximum(k - w * np.clip((h - np.abs(q[:, 1])) / (h * .45), 0, 1), np.abs(q[:, 1]) - h) * .7
        return f
    save('Estilhaco', [Part('Osso', U(shard((0, .30, 0), .30, .085, rot(z=8)), shard((.11, .17, .03), .18, .05, rot(z=-28)), shard((-.10, .15, -.04), .16, .045, rot(z=30, x=10))), (-.28, -.02, -.2), (.28, .64, .2), .010, 1500, tint=(.22, .55, 1), glow=True, paint=lambda V: np.clip(.25 + V[:, 1:2] * 1.6 + noise(V, 9)[:, None] * .5, .12, 1))])
    case = U(box((0, .22, 0), (.42, .20, .26), .02)); lid = both(U(lambda P: np.maximum(np.hypot((P[:, 1] - .40) * 1.1, P[:, 2]) - .265, np.abs(P[:, 0]) - .42)), half((0, -1, 0), -.42))
    iron = U(*[box((x, .22, 0), (.028, .215, .275), .006) for x in (-.30, 0, .30)], *[both(lambda P, x=x: np.maximum(np.hypot((P[:, 1] - .40) * 1.1, P[:, 2]) - .282, np.abs(P[:, 0] - x) - .028), half((0, -1, 0), -.42)) for x in (-.30, 0, .30)], box((0, .40, .275), (.055, .065, .018), .006), box((0, .415, 0), (.435, .018, .275), .005))
    save('Bau', [Part('Madeira', U(case, lid), (-.5, -.02, -.35), (.5, .75, .35), .014, 2200, tint=(1.5, 1.25, 1.05)), Part('Aco', iron, (-.5, -.02, -.35), (.5, .75, .35), .010, 2400, tint=(.7, .62, .55))])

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

def floor(name, mat, wild):
    if ONLY and name not in ONLY: return
    E_ = 34 if wild else 18 if name == 'Chao' else 22; n = 171 if wild else 121; g = np.linspace(-E_, E_, n); town = name in ('ChaoNeve', 'ChaoCidade'); gx = np.linspace(-66, 22, 241) if town else g; gz = np.linspace(-44, 22, 181) if town else g; X, Z = np.meshgrid(gx, gz, indexing='ij'); P = np.stack([X, X * 0, Z], -1).reshape(-1, 3).astype(np.float32)
    P[:, 1] = noise(P, .35) * .035 + (np.clip(np.abs(P[:, [0, 2]]).max(1) - 26, 0, 9) ** 1.5 * .12 * (1 + noise(P, .3)) if wild else 0); N = np.stack([-(noise(P + A(.1, 0, 0), .35) - noise(P - A(.1, 0, 0), .35)) * .175, np.ones(len(P)), -(noise(P + A(0, 0, .1), .35) - noise(P - A(0, 0, .1), .35)) * .175], -1); N /= ln(N)[:, None]
    d = np.minimum.reduce([P[:, 0] + 66, 22 - P[:, 0], P[:, 2] + 44, 22 - P[:, 2]]) if town else E_ - np.abs(P[:, [0, 2]]).max(1); C = np.ones((len(P), 4)); c = (.62 + .5 * np.clip(noise(P, .22) * 1.5 + .5, 0, 1)) * np.clip(.35 + d * .35, 0, 1); C[:, :3] = c[:, None]
    red = np.clip((noise(P + 9, .45) - .22) * 5, 0, 1)[:, None] * (.75 if name == 'Chao' else 0); C[:, :3] = C[:, :3] * (1 - red) + C[:, :3] * A(.62, .13, .10) * red
    m_ = len(gz); i, j = np.meshgrid(np.arange(len(gx) - 1), np.arange(m_ - 1), indexing='ij'); a = (i * m_ + j).ravel(); I = np.concatenate([np.stack([a, a + 1, a + m_], -1), np.stack([a + 1, a + m_ + 1, a + m_], -1)])
    fn = np.cross(P[I[0, 1]] - P[I[0, 0]], P[I[0, 2]] - P[I[0, 0]]); assert fn[1] > 0
    b = bytearray(b'ZMSH') + struct.pack('<ii', 0, 1) + struct.pack('B', len(mat)) + mat.encode() + struct.pack('<ii', len(P), I.size)
    for v, t in ((P, '<f4'), (N, '<f4'), (P[:, [0, 2]] / TILE[mat], '<f4'), (np.clip(C, 0, 1) * 255, 'u1'), (np.zeros((len(P), 2)), 'u1'), (np.ones(len(P)), '<f4'), (I, '<i4')): b += v.astype(t).tobytes()
    open(f'{OUT}/{name}.bytes', 'wb').write(b); print(name, len(I))

# ---------- asas e machados ----------
def wing():
    """Asa direita. Origem na raiz, abre para +X."""
    arm_ = [(0, 0, 0), (.16, .24, -.08), (.42, .40, -.12), (.74, .34, -.10)]; fe = []
    def feather(a, b, w):
        a, b = A(*a), A(*b); d = b - a; L = float(ln(d)); d /= L; n = A(0, .05, 1); n = n - d * (n @ d); n /= ln(n); u = np.cross(d, n)
        def f(P):
            q = P - a; t = q @ d / L; c = q @ u; r = w * np.clip(4 * t + .25, 0, 1) * np.clip((1.02 - t) * 3.5, 0, 1) ** .6
            return np.maximum.reduce([np.abs(c) - r, np.abs(q @ n + 1.2 * c * c / max(w, 1e-3) * .2) - .007 - .004 * np.clip(1 - np.abs(c) / .008, 0, 1), -t * L, (t - 1.02) * L]) * .75
        return f
    for i in range(15):
        t = i / 14; k = t * 3; j = min(int(k), 2); p = np.array(arm_[j]) + (np.array(arm_[j + 1]) - np.array(arm_[j])) * (k - j); a = np.radians(-98 + 82 * t ** 1.5); L = .50 + .62 * np.sin(t * 2.4) + .16 * t
        fe.append(feather(p + (0, 0, .010 * (i % 2)), p + (L * np.cos(a), L * np.sin(a), -.05 - .05 * t), .050 + .012 * np.sin(t * 3)))
    for i in range(13):
        t = i / 12; k = t * 3; j = min(int(k), 2); p = np.array(arm_[j]) + (np.array(arm_[j + 1]) - np.array(arm_[j])) * (k - j); a = np.radians(-94 + 70 * t); L = .24 + .20 * np.sin(t * 2.6); fe.append(feather(p + (0, .01, .030), p + (L * np.cos(a), L * np.sin(a), .0), .042))
    return U(*fe), line(arm_, [.036, .032, .028, .016])
def axes_wings():
    f, b = wing(); lo, hi = (-.2, -1.2, -.3), (1.95, .55, .12); g = lambda V: np.clip(.12 + .95 * np.clip(np.hypot(V[:, 0:1], V[:, 1:2] - .2) - .25, 0, 1) + .18 * noise(V, 6)[:, None], .05, 1)
    save('Asa1', [Part('Couro', f, lo, hi, .013, 8500, tint=(.42, .42, .48), paint=lambda V: np.clip(1.15 - .5 * np.hypot(V[:, 0:1], V[:, 1:2]), .35, 1)), Part('Osso', b, lo, hi, .012, 900, tint=(.55, .5, .45))])
    save('Asa2', [Part('Osso', f, lo, hi, .013, 8500, tint=(.03, .50, .42), glow=True, paint=g), Part('Osso', b, lo, hi, .012, 900, tint=(.8, .85, .8))])
    save('Asa3', [Part('Ouro', f, lo, hi, .013, 9500, tint=(1, .92, .85)), Part('Osso', both(grow(f, .003), lambda P: np.abs(noise(P * A(1, .35, 1), 5)) - .030), lo, hi, .012, 4000, tint=(.8, .20, .03), glow=True, paint=g), Part('Ouro', b, lo, hi, .012, 900)])
    # Machados: a origem é o osso da mão, como as armas dos heróis.
    ox, oy = HA[0] - WR[0], HA[1] + .028 - WR[1]; o = lambda x, y, z: (ox + x, oy + y, .01 + z)
    def blade(z0, reach, spread, th=.020, side=1):
        def f(P):
            y = (P[:, 1] - oy) * side; z = P[:, 2] - .01 - z0; e = reach - .9 * z * z / spread; t = np.clip(y / reach, 0, 1); half_ = spread * (.26 + .74 * t ** 1.7)
            return np.maximum.reduce([np.abs(P[:, 0] - ox) - th * (1 - .92 * t ** 2.5) - .002, y - e, .02 - y, np.abs(z) - half_, .075 - np.hypot(y - reach * .42, np.abs(z) - spread * .92)]) * .8
        return f
    haft = lambda z1, r=.019: rough(line([o(0, 0, -.62), o(0, 0, 0), o(0, 0, z1)], [r, r * 1.1, r * 1.05]), .003, 20); lo, hi = (ox - .12, oy - .5, -.75), (ox + .12, oy + .5, 1.35)
    ring_ = lambda *zs: U(*[torus(o(0, 0, z), .024, .010, 2) for z in zs]); wrap = lambda P: cap(o(0, 0, -.16), o(0, 0, .12), .024)(P) + .002 * np.sin(P[:, 2] * 240 + P[:, 1] * 90); spike = lambda z, l: cap(o(0, 0, z), o(0, 0, z + l), .026, .003)
    save('Machado1', [Part('Aco', U(blade(.78, .30, .20), cap(o(0, 0, .78), o(0, -.17, .74), .030, .004), spike(.86, .20), ring_(.62, .94, -.60), box(o(0, 0, .78), (.034, .045, .11), .01)), lo, hi, .0075, 3800, tint=(1, 1, 1.08)), Part('Madeira', haft(.95), lo, hi, .009, 900, tint=(.9, .75, .65)), Part('Couro', wrap, lo, hi, .007, 500, tint=(.8, .65, .55))])
    save('Machado2', [Part('Bronze', U(blade(.80, .34, .25), blade(.80, .30, .21, side=-1), spike(.90, .22), ring_(.52, .57, 1.0, -.60), box(o(0, 0, .80), (.040, .055, .14), .012), torus(o(0, .16, .80), .05, .010, 0)), lo, hi, .0075, 5200, tint=(1.3, 1.15, .95)), Part('Osso', U(*[box(o(sx * .021, .13 * sy, .80 + dz), (.003, .045, .006), .001, rot(x=30 * dz * 20)) for sx in (-1, 1) for sy in (-1, 1) for dz in (-.05, 0, .05)]), lo, hi, .006, 700, tint=(.25, .65, 1), glow=True), Part('Madeira', haft(.95), lo, hi, .009, 900, tint=(.55, .45, .42)), Part('Couro', wrap, lo, hi, .007, 500, tint=(.6, .45, .4))])
    big = U(blade(.82, .42, .31, .028), blade(.82, .34, .24, .026, -1)); crack = lambda P: np.maximum(grow(big, .0025)(P), np.abs(noise(P * A(.3, 1, 1), 5)) - .035)
    save('Machado3', [Part('Aco', U(rough(big, .008, 14), spike(.98, .28), *[cap(o(0, .06 * sg, .98), o(0, .20 * sg, 1.16), .024, .003) for sg in (-1, 1)], ring_(.46, .52, .58, -.58, -.62), box(o(0, 0, .82), (.050, .070, .17), .014)), lo, hi, .0075, 6500, tint=(.34, .30, .32)), Part('Osso', crack, lo, hi, .0075, 3600, tint=(1, .22, .02), glow=True, paint=lambda V: np.clip(.5 + noise(V, 8)[:, None], .2, 1)), Part('Osso', ell(o(0, 0, .82), (.062, .050, .050)), lo, hi, .008, 300, tint=(1, .34, .05), glow=True), Part('Aco', haft(.95, .022), lo, hi, .009, 900, tint=(.45, .4, .42)), Part('Couro', wrap, lo, hi, .007, 500, tint=(.45, .3, .28))])

# ---------- chefes novos ----------
def ysmera():
    set_shoulder(.18); body = human(.135, .100, .145, .034, .028, .022, bust=1); wet = (.40, .50, .46); weed = (.05, .11, .06)
    gown = rags(1.40, .0, .150, .46, 9.0, .10, 1.12); over = rags(1.06, .22, .160, .40, 2.0, .34, 1.12); veil = both(shell(rough(S(.08, ell((0, 1.755, -.01), (.120, .145, .140)), ell((0, 1.50, -.04), (.22, .20, .16))), .014, 6), 0, .008), lambda P: -(ell((0, 1.66, .17), (.075, .13, .12))(P)), lambda P: 1.22 + .22 * np.abs(noise(P * A(1, 0, 1), 9)) - P[:, 1])
    crown = U(*[line([(.105 * np.sin(a), 1.80, .115 * np.cos(a) - .01), (.17 * np.sin(a + .2), 1.95 + .05 * np.sin(i * 2.3), .18 * np.cos(a + .2) - .01), (.15 * np.sin(a - .15), 2.08 + .12 * np.sin(i * 1.7) ** 2, .16 * np.cos(a - .15) - .01), (.24 * np.sin(a + .1), 2.20 + .16 * np.sin(i * 1.7) ** 2, .24 * np.cos(a + .1) - .01)], [.020, .016, .011, .003]) for i, a in enumerate(np.arange(9) * 2 * np.pi / 9)], trim_ring(1.80, .108, .122, .014))
    strands = U(*[line([(.10 * np.sin(a), 1.76, .11 * np.cos(a) - .01), (.20 * np.sin(a), 1.42, .18 * np.cos(a) - .02), (.21 * np.sin(a + .2), 1.05 - .1 * np.sin(i * 3), .21 * np.cos(a + .2) - .03)], [.014, .016, .004]) for i, a in enumerate(np.linspace(1.0, 5.28, 15))])
    claws = mirror(U(fist(WR, .034), *[line([(WR[0] + .02 + .010 * i, WR[1] - .05, -.030 + .022 * i), (WR[0] + .06 + .006 * i, WR[1] - .15, -.040 + .030 * i), (WR[0] + .045, WR[1] - .27, -.030 + .040 * i)], [.013, .010, .002]) for i in range(4)]))
    rib = U(*[both(trim_ring(1.40 - .05 * i, .150 - .008 * i, .118 - .004 * i, .012), lambda P: .018 - np.abs(P[:, 0])) for i in range(5)]); gx, gy, _ = grip_at(0)
    staff_ = rough(line([grip_at(-1.0), grip_at(-.2), grip_at(.4), grip_at(.95), (gx + .02, gy + .16, 1.13), (gx + .02, gy + .24, .98)], [.024, .028, .026, .024, .018, .008]), .012, 9); cage = U(*[line([(gx + .0, gy + .24, .98), (gx + .075 * np.cos(a), gy + .24 + .075 * np.sin(a), .88), (gx, gy + .24, .74)], [.007, .009, .007]) for a in np.arange(5) * 1.2566], torus((gx, gy + .24, .88), .078, .008, 2))
    return [Part('Pele', S(.02, body, face(fem=True, s=.95)), LO, HI, .011, 5200, BODY, wet), eyes((.35, 1, .65), s=1.0), Part('Tecido', gown, (-.6, -.02, -.55), (.6, 1.44, .55), .014, 5200, LEGS + ['Coluna', 'Peito'], (.055, .085, .080), paint=dirt), Part('Tecido', over, (-.55, .05, -.5), (.55, 1.1, .5), .013, 3600, LEGS, weed), Part('Linho', veil, (-.32, 1.15, -.26), (.32, 1.95, .22), .010, 4200, ['Cabeca', 'Peito'], (.20, .27, .25)),
        Part('Madeira', crown, (-.35, 1.74, -.35), (.35, 2.42, .35), .008, 5200, 'Cabeca', (.75, .85, .70)), Part('Cabelo', strands, (-.3, .85, -.3), (.3, 1.82, .25), .008, 3600, ['Cabeca', 'Peito', 'Coluna'], weed), Part('Osso', rib, (-.2, 1.1, -.2), (.2, 1.5, .2), .007, 2200, 'Peito', (.75, .78, .65)), *wide_sleeve(.16, (.055, .085, .080)),
        *[Part('Pele', claws, (min(a, b), .65, -.12), (max(a, b), 1.1, .16), .006, 1700, bn, (.22, .28, .25)) for a, b, bn in ((-.78, -.35, 'MaoE'), (.35, .78, 'MaoD'))], Part('Madeira', staff_, (gx - .08, gy - .08, -1.05), (gx + .1, gy + .30, 1.2), .010, 2200, 'MaoD', (.7, .75, .6)), Part('Aco', cage, (gx - .1, gy + .1, .7), (gx + .1, gy + .36, 1.02), .006, 1400, 'MaoD', (.6, .65, .6)), Part('Osso', ell((gx, gy + .24, .87), (.045, .045, .055)), (gx - .06, gy + .18, .8), (gx + .06, gy + .30, .94), .006, 300, 'MaoD', (.30, 1, .55), True)]
def karduun():
    set_shoulder(.26); rock = S(.07, ell((0, 1.36, 0), (.27, .22, .19)), ell((0, 1.12, 0), (.18, .18, .145)), ell((0, .96, 0), (.21, .13, .16)), mirror(ell((.12, 1.42, .11), (.11, .08, .06))), mirror(cap((.06, 1.52, 0), (.26, 1.49, 0), .10)), arm(.098, .085, .070), leg(.125, .095, .080), cap((0, 1.5, 0), (0, 1.64, .02), .08), foot(1.25), mirror(fist(WR, .068)))
    plates = lambda P: rough(rock, .035, 5, 4)(P) + .018 * np.clip(.10 - np.abs(noise(P, 3.2)), 0, .1) * 10; core = grow(rock, -.017); molten = lambda V: np.clip(.45 + noise(V, 5)[:, None] * .9, .15, 1)
    horn = mirror(line([(.07, 1.82, .02), (.20, 1.90, .02), (.28, 2.04, .08), (.25, 2.20, .16)], [.045, .038, .026, .003])); helm = S(.03, ell((0, 1.74, .02), (.115, .135, .125)), box((0, 1.65, .08), (.070, .055, .070), .02)); helm = cut(helm, U(mirror(box((.045, 1.745, .14), (.032, .010, .06), .003, rot(z=-14))), *[box((-.045 + .03 * i, 1.64, .16), (.006, .032, .05), .002) for i in range(4)]))
    paul = lambda P: np.minimum.reduce([both(shell(ell((.31 + .035 * i, 1.55 - .06 * i, 0), (.17 - .014 * i, .12, .17 - .012 * i)), 0, .014), half((-.45, -.88, 0), -.45 * (.31 + .035 * i) - .88 * (1.55 - .06 * i) + .03))(P) for i in range(4)] + [cap((.33 + .06 * j, 1.65 - .04 * j, .07 * k), (.40 + .10 * j, 1.86 - .06 * j, .11 * k), .032, .004)(P) for j in (0, 1) for k in (-1, 0, 1)])
    belt = U(trim_ring(1.02, .235, .185, .030), box((0, 1.0, .19), (.075, .065, .025), .012), *[both(shell(ell((0, .90, 0), (.26, .3, .21)), 0, .012), lambda P, c=c: np.abs(np.arctan2(P[:, 0], P[:, 2]) - c) - .28, half((0, 1, 0), 1.0), half((0, -1, 0), -.62)) for c in (-2.4, -1.5, -.62, .62, 1.5, 2.4)]); flames = lambda P: np.maximum(np.hypot(P[:, 0], P[:, 2] + .02) - .075 * np.clip((2.10 - P[:, 1]) / .25, 0, 1) - .02 * np.sin(P[:, 1] * 40 + np.arctan2(P[:, 0], P[:, 2]) * 3) * .5, np.maximum(1.80 - P[:, 1], P[:, 1] - 2.10)) * .6
    gx, gy, _ = grip_at(0); wr = A(*WR); axe = [q for q in KAXE()]
    return [Part('Basalto', plates, LO, (.8, 2.0, .5), .013, 9500, BODY, (1.5, 1.35, 1.3)), Part('Osso', core, LO, (.8, 2.0, .5), .014, 5200, BODY, (1, .17, .015), True, molten), Part('Aco', U(helm, horn), (-.35, 1.55, -.15), (.35, 2.25, .25), .008, 4200, 'Cabeca', (.42, .38, .38)), eyes((1, .5, .08), (0, 1.735, .05), 1.45), Part('Osso', flames, (-.12, 1.78, -.14), (.12, 2.12, .1), .008, 800, 'Cabeca', (1, .30, .03), True),
        *[Part('Aco', mirror(paul), (min(a, b), 1.2, -.24), (max(a, b), 1.9, .24), .010, 3000, bn, (.42, .38, .38)) for a, b, bn in ((-.66, -.04, 'BracoE'), (.04, .66, 'BracoD'))], Part('Aco', belt, (-.32, .58, -.28), (.32, 1.08, .28), .010, 2800, 'Quadril', (.45, .40, .38)), Part('Bronze', U(*[torus((0, 1.36, .19), .075, .014, 2), *[cap((.075 * np.cos(a), 1.36 + .075 * np.sin(a), .19), (.12 * np.cos(a), 1.36 + .12 * np.sin(a), .19), .012, .003) for a in np.arange(8) * np.pi / 4]]), (-.15, 1.2, .14), (.15, 1.52, .24), .007, 1400, 'Peito', (1.3, 1.1, .9)),
        Part('Aco', move(axe[0], wr), wr + A(-.14, -.55, -.7), wr + A(.3, .55, 1.3), .010, 4200, 'MaoD', (.36, .32, .33)), Part('Osso', move(axe[1], wr), wr + A(-.14, -.55, -.7), wr + A(.3, .55, 1.3), .009, 3200, 'MaoD', (1, .22, .02), True)]
def KAXE():
    ox, oy = HA[0] - WR[0], HA[1] + .028 - WR[1]
    def blade(z0, reach, spread, th, side):
        def f(P):
            y = (P[:, 1] - oy) * side; z = P[:, 2] - .01 - z0; e = reach - .9 * z * z / spread; t = np.clip(y / reach, 0, 1); return np.maximum.reduce([np.abs(P[:, 0] - ox) - th * (1 - .92 * t ** 2.5) - .002, y - e, .02 - y, np.abs(z) - spread * (.26 + .74 * t ** 1.7)]) * .8
        return f
    b = U(blade(.88, .46, .34, .034, 1), blade(.88, .40, .28, .032, -1)); return U(rough(b, .010, 12), cap((ox, oy, -.6), (ox, oy, 1.1), .028)), (lambda P: np.maximum(grow(b, .003)(P), np.abs(noise(P * A(.3, 1, 1), 4.5)) - .04))

# ---------- moradores ----------
def villager(fem):
    set_shoulder(.165 if fem else .205); body = human(.138, .112, .155, .038, .033, .026, bust=1) if fem else human(.180, .165, .165, .060, .052, .038); skin = (1.0, .88, .80) if fem else (.90, .74, .66)
    head = S(.02, face(fem=fem, s=.95 if fem else 1.0), cap((0, 1.50, 0), (0, 1.63, .01), .042 if fem else .058)); cl = (.10, .13, .075) if fem else (.16, .13, .10)
    shirt = both(shell(rough(body, .008, 8), .014, .010), half((0, -1, 0), -.95), half((0, 1, 0), 1.50), lambda P: np.abs(P[:, 0]) - (.42 if not fem else .60)); skirt = rags(1.06, .03 if fem else .55, .150, .36 if fem else .23, 4.0, .04, 1.12); apron = both(rags(1.42 if not fem else 1.05, .40, .178 if not fem else .160, .27 if not fem else .30, 1.0, .03, 1.1), lambda P: np.abs(P[:, 0]) - .15, half((0, 0, -1), 0))
    if fem: hair = U(long_hair(.42, .035, 3.0, -.085), ell((0, 1.80, -.10), (.055, .055, .05))); extra = Part('Tecido', both(shell(ell((0, 1.45, -.01), (.235, .13, .165)), 0, .011), half((0, -1, 0), -1.40)), (-.3, 1.3, -.22), (.3, 1.62, .2), .010, 2000, 'Peito', (.22, .10, .05))
    else:
        beard = lambda P: np.maximum(ell((0, 1.625, .070), (.066, .085, .052))(P) + .006 * np.sin(P[:, 0] * 200 + 4 * noise(P, 8)), P[:, 1] - 1.672) * .8; hair = U(beard, both(rough(shell(ell((0, 1.735, -.012), (.082, .098, .100)), .003, .009), .004, 26), half((0, 0, 1), .045), half((0, -1, 0), -1.66))); extra = Part('Aco', U(mirror(both(shell(cap(EL, WR, .070, .058), 0, .009), half((0, 1, 0), 1.22)))), (-.75, .95, -.12), (.75, 1.3, .12), .009, 1500, BODY, (.5, .45, .42))
    return [Part('PeleViva', body, LO, HI, .013, 3200, BODY, skin), Part('PeleViva', head, (-.11, 1.46, -.12), (.11, 1.84, .16), .0045, 3600, 'Cabeca', skin, paint=makeup() if fem else None), Part('Osso', mirror(ell((.030 * (.95 if fem else 1), 1.7137, .096), (.0085, .0065, .006))), (-.06, 1.69, .07), (.06, 1.74, .13), .0035, 160, 'Cabeca', (.10, .08, .07)), Part('Cabelo', hair, (-.16, 1.3, -.2), (.16, 1.88, .15), .007, 2800, ['Cabeca', 'Peito'], (.20, .10, .05) if fem else (.13, .10, .085)),
        Part('Tecido', shirt, (-.62, .9, -.25), (.62, 1.55, .25), .011, 3200, BODY, cl), Part('Tecido', skirt, (-.45, 0, -.4), (.45, 1.1, .4), .012, 3000, LEGS, (.13, .055, .04) if fem else (.07, .06, .055), paint=dirt), Part('Couro', U(apron, foot(1.0), leg(.0, .0, .0) if False else foot(1.0)), (-.3, -.02, -.2), (.3, 1.45, .4), .011, 2200, LEGS + ['Coluna', 'Peito', 'PeE', 'PeD'], (.75, .55, .42)), extra]

# ---------- lugares ----------
def places():
    R1 = lambda f, a=.03, q=2.2: rough(f, a, q, 4); r = np.random.default_rng(12)
    def limb_tree(seed, h, leaf=False):
        g = np.random.default_rng(seed); seg = []
        def grow_(p, d, L, rad, k):
            q = p + d * L; mid = (p + q) / 2 + (g.random(3) - .5) * L * .22; seg.append(line([p, mid, q], [rad, rad * .86, rad * .70]))
            if k == 0: return
            for i in range(2 + (g.random() < .45)): n = d + (g.random(3) - .5) * 1.7 + np.array([0, .16, 0]); n /= np.linalg.norm(n); grow_(q, n, L * (.62 + .18 * g.random()), rad * .64, k - 1)
        grow_(np.array([0, 0, 0.]), np.array([.10, 1, .05]) / 1.01, h * .34, .19, 4)
        for i in range(6): a = i * 1.05; seg.append(line([(0, .35, 0), (.32 * np.cos(a), .08, .32 * np.sin(a)), (.75 * np.cos(a + .2), -.04, .75 * np.sin(a + .2))], [.12, .09, .02]))
        return rough(U(*seg), .03, 5)
    for i, sd in enumerate((3, 9)): save(f'Arvore{i + 1}', [Part('Madeira', limb_tree(sd, 5.2), (-2.6, -.05, -2.6), (2.6, 5.6, 2.6), .042, 6500, tint=(.95, .9, .85))])
    save('Rochedo', [Part('Pedra', R1(U(ell((0, .5, 0), (1.1, .9, .9)), box((.5, .4, .3), (.6, .5, .5), .1, rot(20, 30, 10)), box((-.6, .3, -.2), (.55, .45, .5), .1, rot(-15, 60, 5))), .16, 1.3), (-1.7, -.02, -1.5), (1.7, 1.7, 1.5), .05, 3000)])
    save('Menir', [Part('Pedra', R1(box((0, 1.3, 0), (.42, 1.35, .28), .08, rot(z=4)), .07, 1.8), (-.8, -.02, -.6), (.8, 2.9, .6), .035, 2400), Part('Osso', both(grow(R1(box((0, 1.3, 0), (.42, 1.35, .28), .08, rot(z=4)), .07, 1.8), .006), lambda P: np.minimum.reduce([np.abs(np.hypot(P[:, 0] + .02, P[:, 1] - 1.75) - .16) - .018, np.maximum(np.abs(P[:, 0] + .01) - .015, np.abs(P[:, 1] - 1.25) - .32), np.maximum(np.abs(np.abs(P[:, 0] + .01) - (P[:, 1] - .95)) - .018, np.abs(P[:, 1] - 1.05) - .10)]) + (P[:, 2] > -.1) * 9.), (-.5, .7, -.5), (.5, 2.1, 0), .014, 1800, tint=(.10, .80, .42), glow=True)])
    ms = [((0, 0), .42, .20), ((.26, .10), .28, .14), ((-.20, .18), .22, .12), ((.10, -.24), .18, .10), ((-.26, -.12), .30, .13)]
    save('Cogumelos', [Part('Osso', U(*[cap((x, 0, z), (x * 1.08, h, z * 1.08), .035, .025) for (x, z), h, w in ms]), (-.5, -.02, -.5), (.5, .5, .5), .012, 1200, tint=(.6, .7, .6)), Part('Osso', U(*[both(ell((x * 1.08, h - .02, z * 1.08), (w, w * .62, w)), half((0, -1, 0), -h + .01), k=.02) for (x, z), h, w in ms]), (-.55, .1, -.55), (.55, .6, .55), .013, 2000, tint=(.10, .70, .50), glow=True, paint=lambda V: np.clip(.18 + noise(V, 14)[:, None] * 1.3 + .2, .06, 1))])
    hexes = []; g = np.random.default_rng(2)
    for i in range(-3, 4):
        for j in range(-3, 4):
            x, z = i * .46 + (j % 2) * .23, j * .40; d = np.hypot(x, z)
            if d < 1.35: hexes.append((x, z, max(.25, (2.9 - 1.7 * d) * (.7 + .6 * g.random()))))
    def hexcol(P):
        d = np.full(len(P), 9.)
        for x, z, h in hexes: q = np.abs(P[:, [0, 2]] - A(x, z)); d = np.minimum(d, np.maximum(np.maximum(q[:, 0] * .866 + q[:, 1] * .5, q[:, 1]) - .215, P[:, 1] - h))
        return d
    save('Colunas', [Part('Basalto', R1(hexcol, .02, 4), (-1.7, -.02, -1.6), (1.7, 3.6, 1.6), .042, 6000, tint=(1.5, 1.4, 1.4))]); save('ColunasBaixas', [Part('Basalto', R1(both(hexcol, lambda P: P[:, 1] - .75 - .4 * noise(P * A(1, 0, 1), .9)), .02, 4), (-1.7, -.02, -1.6), (1.7, 1.3, 1.6), .042, 3600, tint=(1.5, 1.4, 1.4))])
    edge_ = lambda P: np.hypot(P[:, 0] / 1.25, P[:, 2]) - 1.35 - .5 * noise(P * A(1, 0, 1), .8)
    save('Lava', [Part('Osso', lambda P: np.maximum(edge_(P) * .8, np.abs(P[:, 1] - .03 - .03 * noise(P * A(1, 0, 1), 2.5)) - .035), (-2.4, -.08, -2.2), (2.4, .16, 2.2), .05, 4500, tint=(1, .24, .02), glow=True, paint=lambda V: np.clip(np.abs(noise(V * A(1, 0, 1), 2.2))[:, None] * 5 - .12, .015, 1)), Part('Basalto', R1(lambda P: np.maximum(np.abs(edge_(P)) * .8 - .16, P[:, 1] - .20 - .1 * noise(P, 3)), .06, 3), (-2.8, -.05, -2.5), (2.8, .45, 2.5), .05, 4500, tint=(1.4, 1.3, 1.3))])
    ring = lambda P: np.hypot(np.hypot(P[:, 0], P[:, 1] - 1.95) - 1.55, P[:, 2]) - .27; gate = U(both(ring, half((0, -1, 0), -.10)), *[box((1.55 * np.sin(a), 1.95 + 1.55 * np.cos(a), 0), (.17, .30, .34), .03, rot(z=-np.degrees(a))) for a in np.arange(-5, 6) * .52], box((0, .12, 0), (2.1, .14, 1.1), .04), box((0, .32, 0), (1.6, .12, .8), .04), mirror(box((1.55, .85, 0), (.34, .6, .42), .05)))
    save('Portal', [Part('Pedra', R1(gate, .03, 3), (-2.3, -.02, -1.3), (2.3, 4.1, 1.3), .045, 9000), Part('Osso', U(*[box((1.55 * np.sin(a), 1.95 + 1.55 * np.cos(a), -.345), (.028, .10, .012), .004, rot(z=-np.degrees(a) + 20 * (-1) ** i)) for i, a in enumerate(np.arange(-5, 6) * .52)]), (-1.9, .8, -.4), (1.9, 3.8, -.3), .016, 1500, tint=(.30, .65, 1), glow=True), Part('Osso', lambda P: np.maximum(np.hypot(P[:, 0], P[:, 1] - 1.95) - 1.32, np.abs(P[:, 2] - .05 * noise(P, 2)) - .03), (-1.4, .5, -.12), (1.4, 3.4, .12), .045, 3500, tint=(.10, .35, .95), glow=True, paint=lambda V: np.clip(.10 + .9 * np.abs(np.sin(np.arctan2(V[:, 0], V[:, 1] - 1.95) * 3 + np.hypot(V[:, 0], V[:, 1] - 1.95) * 7 + 3 * noise(V, 1.5))) ** 3, .03, 1)[:, None])])
    def house(seed, w, d, h, snow):
        g = np.random.default_rng(seed); R = rot; roof_h = 1.9; wall = box((0, h / 2, 0), (w, h / 2, d), .02); gable = both(lambda P: np.maximum((P[:, 1] - h) + (np.abs(P[:, 0]) - w) * roof_h / w, 0 * P[:, 0] + h - .05 - P[:, 1]) * .7, lambda P: np.abs(P[:, 2]) - d)
        beams = U(*[box((sx * w, h / 2, sz * d), (.10, h / 2 + .02, .10), .015) for sx in (-1, 1) for sz in (-1, 1)], *[box((0, y, sz * d), (w + .06, .085, .09), .012) for y in (h * .52, h - .04) for sz in (-1, 1)], *[box((sx * w, y, 0), (.09, .085, d + .06), .012) for y in (h * .52, h - .04) for sx in (-1, 1)], *[box((x, h * .76, sz * d), (.065, h * .25, .08), .01) for x in (-w * .5, 0, w * .5) for sz in (-1, 1)], *[box((sx * w * .68, h * .26, -d), (.06, h * .30, .08), .01, R(z=30 * sx)) for sx in (-1, 1)], *[box((sx * w, h * .3, z), (.08, h * .28, .06), .01, R(x=28 * sx)) for z in (-d * .5, d * .5) for sx in (-1, 1)], *[box((0, h + roof_h * .5, sz * d), (.07, roof_h * .5, .08), .01) for sz in (-1, 1)])
        ang = np.degrees(np.arctan2(roof_h, w)); L = np.hypot(roof_h, w) / 2 + .32
        def roof(P):
            q = P * A(1, 1, 1); x = np.abs(q[:, 0]); n = (np.sin(np.radians(ang)), np.cos(np.radians(ang))); c = (x - w / 2) * n[0] + (q[:, 1] - h - roof_h / 2) * n[1]; t = (x - w / 2) * n[1] - (q[:, 1] - h - roof_h / 2) * n[0]; row = np.floor(t / .24); tile = .035 * (t / .24 - row) + .018 * np.abs(np.sin((q[:, 2] + .13 * (row % 2)) * np.pi / .26))
            return np.maximum.reduce([np.abs(c - .06) - .055 - tile, np.abs(t) - L, np.abs(q[:, 2]) - d - .35]) * .8
        door = U(box((0, .95, -d - .03), (.48, .95, .06), .02), *[box((x, .95, -d - .10), (.015, .93, .02), .004) for x in (-.24, 0, .24)]); chim = box((w * .55, h + roof_h * .75, d * .4), (.30, 1.0, .30), .03); win = [(sx * w * .60, h * .34) for sx in (-1, 1)] + [(sx * w * .26, h * .76) for sx in (-1, 1)]
        glow_ = U(*[box((x, y, -d - .035), (.24, .30, .03), .008) for x, y in win]); bars = U(*[box((x, y, -d - .075), (.018, .31, .012), .003) for x, y in win], *[box((x, y, -d - .075), (.25, .018, .012), .003) for x, y in win], *[both(box((x, y, -d - .06), (.30, .36, .035), .008), lambda P, x=x, y=y: -np.maximum(np.abs(P[:, 0] - x) - .245, np.abs(P[:, 1] - y) - .305)) for x, y in win]); base_ = box((0, .22, 0), (w + .12, .26, d + .12), .04); ext = ((-w - .6, -.05, -d - .5), (w + .6, h + roof_h + 1.0, d + .5))
        cover = [Part('Neve', both(move(roof, (0, .11, 0)), lambda P: .02 * noise(P, 4)), *ext, .05, 4200)] if snow else []
        return cover + [Part('Linho', R1(U(wall, gable), .03, 1.5), *ext, .06, 2600, tint=(.44, .38, .30), paint=lambda V: np.clip(.45 + V[:, 1:2] * .22, .45, 1)), Part('Madeira', U(beams, door, bars), *ext, .032, 8500, tint=(.85, .72, .62), snow=snow), Part('Pedra', R1(U(base_, chim), .03, 3), *ext, .05, 2200, snow=snow), Part('Madeira', roof, *ext, .05, 9000, tint=(.62, .46, .42), snow=snow), Part('Osso', glow_, (-w, .4, -d - .1), (w, h, -d + .02), .03, 700, tint=(1, .48, .12), glow=True, paint=lambda V: np.clip(.35 + .5 * noise(V, 2)[:, None] + .1, .15, .8))]
    save('Casa1', house(1, 2.2, 2.6, 3.4, 0)); save('Casa2', house(2, 2.9, 2.2, 4.4, 0)); save('CasaNeve1', house(3, 2.2, 2.6, 3.4, 1)); save('CasaNeve2', house(4, 2.9, 2.2, 4.4, 1))
    lamp = U(cap((0, 0, 0), (0, 2.7, 0), .055, .045), cyl((0, .10, 0), .16, .12), line([(0, 2.65, 0), (.12, 2.85, 0), (.38, 2.88, 0)], [.035, .03, .025]), cap((.38, 2.88, 0), (.38, 2.72, 0), .012), *[cap((.38 + .10 * np.cos(a), 2.32, .10 * np.sin(a)), (.38 + .10 * np.cos(a), 2.64, .10 * np.sin(a)), .010) for a in np.arange(4) * 1.571 + .78], cyl((.38, 2.68, 0), .15, .035, .05), cyl((.38, 2.31, 0), .12, .02))
    save('Poste', [Part('Aco', lamp, (-.25, -.02, -.25), (.6, 2.95, .25), .018, 2800, tint=(.42, .38, .36)), Part('Osso', ell((.38, 2.47, 0), (.065, .11, .065)), (.25, 2.3, -.12), (.5, 2.65, .12), .014, 400, tint=(1, .50, .12), glow=True)])
    well = U(both(cut(cyl((0, .45, 0), .95, .47, e=.05), cyl((0, .65, 0), .68, .5), .03), lambda P: P[:, 1] - .92), cyl((0, .05, 0), 1.15, .08)); posts = U(mirror(box((.85, 1.35, 0), (.075, 1.0, .075), .015)), cap((-.95, 1.75, 0), (.95, 1.75, 0), .055), *[box((0, 2.58 - .0, sg * .42), (1.15, .035, .52), .01, rot(x=sg * 38)) for sg in (-1, 1)], cap((0, 1.75, 0), (0, 1.15, 0), .014), cyl((0, 1.05, 0), .13, .13, .16)); water = cyl((0, .42, 0), .70, .02)
    save('Poco', [Part('Pedra', R1(well, .04, 3), (-1.3, -.05, -1.3), (1.3, 1.05, 1.3), .035, 4200), Part('Madeira', posts, (-1.25, .3, -1.0), (1.25, 3.1, 1.0), .024, 3600, tint=(.9, .75, .65)), Part('Pedra', water, (-.8, .35, -.8), (.8, .5, .8), .04, 300, tint=(.04, .07, .10))])
    anv = S(.05, box((0, .84, 0), (.36, .10, .13), .03), cap((-.30, .86, 0), (-.66, .90, 0), .085, .012), box((0, .68, 0), (.15, .12, .10), .02), box((0, .56, 0), (.24, .05, .16), .02)); stump = R1(cyl((0, .25, 0), .36, .27, .33), .02, 5); oven = cut(R1(U(box((1.7, .75, .3), (.75, .75, .65), .05), box((1.7, 2.0, .45), (.42, .8, .40), .05)), .04, 3), U(both(ell((1.7, .85, -.45), (.48, .55, .55)), half((0, -1, 0), -.62))), .03); rack = U(*[cap((-1.35 + .22 * i, .1, .3), (-1.35 + .22 * i, 1.5 - .1 * (i % 2), .55), .018) for i in range(4)], *[ell((-1.35 + .22 * i, 1.55 - .1 * (i % 2), .56), (.07, .12, .018)) for i in range(4)])
    save('Forja', [Part('Aco', U(anv, rack), (-1.6, .0, -.3), (.6, 1.8, .7), .018, 4200, tint=(.7, .66, .66)), Part('Madeira', U(stump, box((-1.0, .95, .58), (.62, .05, .06), .01), *[box((-1.0 + sx * .6, .7, .62), (.05, .7, .05), .01) for sx in (-1, 1)]), (-1.8, -.02, -.5), (.6, 1.5, .8), .025, 2200, tint=(.9, .75, .65)), Part('Pedra', oven, (.8, -.02, -.5), (2.6, 2.9, 1.1), .04, 5200), Part('Osso', rough(ell((1.7, .66, -.10), (.42, .10, .36)), .05, 9), (1.2, .5, -.5), (2.2, .85, .4), .024, 900, tint=(1, .20, .02), glow=True, paint=lambda V: np.clip(.35 + noise(V, 11) * 2.2 + .4, .08, 1)[:, None])])
    stall = U(*[box((sx * 1.15, 1.1, sz * .65), (.05, 1.1, .05), .01) for sx in (-1, 1) for sz in (-1, 1)], box((0, .85, -.2), (1.2, .045, .55), .01), box((0, .42, -.7), (1.2, .40, .03), .01), *[box((-.8 + .8 * i, .28, .25), (.28, .26, .24), .02) for i in range(3)]); cloth_ = lambda P: np.maximum.reduce([np.abs(P[:, 1] - 2.25 + .16 * (P[:, 2]) + .05 * np.sin(P[:, 0] * 5.4) ** 2) - .018, np.abs(P[:, 0]) - 1.35, np.abs(P[:, 2]) - .95]) * .8; goods = U(*[ell((-1.0 + .18 * i, .95 + .02 * (i % 3), -.3 + .16 * (i % 3)), (.075, .07 + .03 * (i % 2), .075)) for i in range(12)])
    save('Barraca', [Part('Madeira', stall, (-1.4, -.02, -1.0), (1.4, 2.3, 1.0), .026, 3600, tint=(1.0, .85, .72)), Part('Linho', cloth_, (-1.45, 1.9, -1.05), (1.45, 2.5, 1.05), .026, 2600, paint=lambda V: np.where(np.sin(V[:, 0:1] * 11.5) > 0, A(.42, .06, .05), A(.62, .55, .42))), Part('Couro', goods, (-1.2, .85, -.45), (1.2, 1.1, .2), .018, 2200, tint=(1.6, .9, .5), paint=lambda V: np.where(np.sin(V[:, 0:1] * 17) > 0, A(1, .6, .5), A(.6, 1, .5)))])

def market():
    """Tendas com mercadoria própria e materiais que os monstros soltam."""
    legs = U(*[box((sx * 1.15, 1.1, sz * .65), (.05, 1.1, .05), .01) for sx in (-1, 1) for sz in (-1, 1)], box((0, .85, -.2), (1.2, .045, .55), .01), box((0, .42, -.7), (1.2, .40, .03), .01), *[box((-.8 + .8 * i, .28, .25), (.28, .26, .24), .02) for i in range(3)], box((0, 2.18, -.70), (.62, .17, .025), .01))
    cloth_ = lambda P: np.maximum.reduce([np.abs(P[:, 1] - 2.25 + .16 * P[:, 2] + .05 * np.sin(P[:, 0] * 5.4) ** 2) - .018, np.abs(P[:, 0]) - 1.35, np.abs(P[:, 2]) - .95]) * .8; lo, hi = (-1.45, .8, -1.05), (1.45, 1.75, .45); r = np.random.default_rng(6)
    def tent(name, c1, c2, goods): save(name, [Part('Madeira', legs, (-1.4, -.02, -1.0), (1.4, 2.4, 1.0), .024, 4200, tint=(1.0, .85, .72)), Part('Linho', cloth_, (-1.45, 1.9, -1.05), (1.45, 2.5, 1.05), .026, 2600, paint=lambda V: np.where(np.sin(V[:, 0:1] * 11.5) > 0, A(*c1), A(*c2)))] + goods)
    flask = lambda x, z, s, k: Part('Osso', move(S(.03, ell((0, .09, 0), (.075, .085, .075)), cyl((0, .19, 0), .024, .06)), (x, .89, z)), (x - .1, .88, z - .1), (x + .1, 1.16, z + .1), .011, 420, tint=k, glow=True)
    cols = ((.30, .012, .012), (.02, .20, .30), (.05, .28, .06), (.26, .06, .34), (.36, .16, .02))
    tent('TendaPocoes', (.05, .16, .10), (.50, .46, .32), [flask(-1.0 + .29 * i, -.48 + .26 * (i % 2), 1, cols[i % 5]) for i in range(8)] + [Part('Aco', both(shell(ell((.75, 1.02, .12), (.22, .18, .22)), 0, .018), half((0, 1, 0), 1.08)), (.45, .8, -.15), (1.0, 1.15, .4), .014, 900, tint=(.5, .45, .42)), Part('Osso', cyl((.75, 1.04, .12), .19, .015), (.5, 1.0, -.1), (1.0, 1.08, .35), .012, 300, tint=(.05, .42, .12), glow=True)])
    blades = U(*[move(lambda P: ITEM(P @ rot(y=90)), (-.55 + .5 * i, .93, -.42 + .20 * i), rot(y=25 * i - 20)) for i in range(2)]); rings_ = U(*[torus((.35 + .16 * i, .91, -.52), .05, .012) for i in range(5)], *[move(torus((0, 0, 0), .11, .012, 2), (-.9 + .28 * i, 1.12, .12), rot(x=-12)) for i in range(3)], *[cap((-.9 + .28 * i, .9, .16), (-.9 + .28 * i, 1.0, .14), .02) for i in range(3)])
    tent('TendaArtefatos', (.17, .05, .26), (.52, .40, .20), [Part('Aco', blades, lo, hi, .010, 2600), Part('Ouro', rings_, lo, hi, .009, 2600), Part('Osso', U(*[ell((-.9 + .28 * i, 1.0, .10), (.03, .04, .02)) for i in range(3)], *[ell((.35 + .16 * i, .955, -.52), (.02, .02, .02)) for i in range(5)], ell((.62, 1.02, .05), (.13, .13, .13))), lo, hi, .009, 1200, tint=(.12, .35, .75), glow=True)])
    ingot = lambda c, yaw: box(c, (.13, .045, .055), .012, rot(y=yaw)); ore = U(*[ingot((-1.0 + .16 * (i % 3), .93 + .09 * (i // 3), -.42), 90) for i in range(6)]); hides = U(*[move(cyl((0, 0, 0), .075, .26, e=.02), (.0 + .17 * (i % 3), .95 + .12 * (i // 3), -.30), rot(x=90)) for i in range(5)]); bs = U(*[S(.02, cap((.62 + .10 * i, .92, -.52), (.72 + .08 * i, .95, -.12), .016), ell((.62 + .10 * i, .92, -.52), (.03, .026, .03)), ell((.72 + .08 * i, .95, -.12), (.03, .026, .03))) for i in range(5)])
    tent('TendaMateriais', (.30, .15, .05), (.55, .47, .35), [Part('Aco', ore, lo, hi, .010, 1500, tint=(.6, .58, .62)), Part('Couro', hides, lo, hi, .012, 1500, tint=(1.6, 1.2, .9)), Part('Osso', bs, lo, hi, .010, 1500), Part('Osso', U(*[ell((-.45 + .14 * i, .93, -.62), (.04, .06, .04)) for i in range(3)]), lo, hi, .01, 400, tint=(.2, .5, 1), glow=True)])
    save('MatFerro', [Part('Aco', U(box((0, .05, 0), (.19, .05, .075), .015), box((.02, .15, .0), (.19, .05, .075), .015, rot(y=70))), (-.3, -.01, -.3), (.3, .25, .3), .010, 500, tint=(.62, .60, .66))]); save('MatCouro', [Part('Couro', U(move(cyl((0, 0, 0), .10, .24, e=.02), (0, .10, 0), rot(x=90)), torus((0, .10, .1), .104, .012, 2), torus((0, .10, -.1), .104, .012, 2)), (-.15, -.01, -.3), (.15, .24, .3), .010, 700, tint=(1.6, 1.2, .9))])
    save('MatOsso', [Part('Osso', S(.03, cap((-.17, .05, -.04), (.17, .06, .06), .026), *[ell((sx * .18, .055, sx * .05 + sz * .03), (.040, .036, .036)) for sx in (-1, 1) for sz in (-1, 1)]), (-.26, -.01, -.16), (.26, .13, .18), .008, 600)]); save('MatEssencia', [Part('Osso', rough(S(.05, ell((0, .16, 0), (.09, .10, .09)), cap((0, .2, 0), (.03, .36, .02), .05, .008)), .02, 9), (-.16, .0, -.16), (.16, .42, .16), .010, 700, tint=(.34, .05, .62), glow=True, paint=lambda V: np.clip(.3 + V[:, 1:2] * 2, .2, 1))])

# ---------- reino dos dragões, bosque e deserto ----------
def dragon():
    """Quadrúpede com o mesmo número de ossos dos humanos: braços = patas da frente, capa = cauda."""
    global BONES, ENDS
    old = BONES[:], dict(ENDS); q = lambda n, p, v: (n, p, v); sd = lambda v, s: (v[0] * s, v[1], v[2]); fr = ((.25, 1.0, .34), (.34, .60, .24), (.35, .13, .36)); bk = ((.24, .95, -.52), (.36, .55, -.36), (.35, .13, -.60))
    BONES[:] = [q('Quadril', -1, (0, 1.0, -.55)), q('Coluna', 0, (0, 1.05, -.15)), q('Peito', 1, (0, 1.12, .28)), q('Pescoco', 2, (0, 1.36, .62)), q('Cabeca', 3, (0, 1.86, 1.02))] + [q(n + sfx, p, sd(fr[i], g)) for sfx, g, base in (('E', -1, 5), ('D', 1, 8)) for i, (n, p) in enumerate((('Braco', 2), ('Antebraco', base), ('Mao', base + 1)))] + [q(n + sfx, p, sd(bk[i], g)) for sfx, g, base in (('E', -1, 11), ('D', 1, 14)) for i, (n, p) in enumerate((('Coxa', 0), ('Canela', base), ('Pe', base + 1)))] + [q('Capa1', 0, (0, .98, -.86)), q('Capa2', 17, (0, .84, -1.42)), q('Capa3', 18, (0, .62, -2.0))]
    P_ = {b[0]: b[2] for b in BONES}; ENDS.update({'Quadril': P_['Capa1'], 'Coluna': P_['Peito'], 'Peito': P_['Pescoco'], 'Pescoco': P_['Cabeca'], 'Cabeca': (0, 1.80, 1.55), 'Capa1': P_['Capa2'], 'Capa2': P_['Capa3'], 'Capa3': (0, .45, -2.75)})
    for sfx in 'ED': ENDS.update({'Braco' + sfx: P_['Antebraco' + sfx], 'Antebraco' + sfx: P_['Mao' + sfx], 'Mao' + sfx: (P_['Mao' + sfx][0], .04, .58), 'Coxa' + sfx: P_['Canela' + sfx], 'Canela' + sfx: P_['Pe' + sfx], 'Pe' + sfx: (P_['Pe' + sfx][0], .04, -.38)})
    neck = [(0, 1.14, .30), (0, 1.38, .60), (0, 1.66, .74), (0, 1.88, .94)]; tail = [(0, 1.0, -.60), (0, .96, -.90), (0, .84, -1.42), (0, .64, -2.0), (0, .50, -2.45), (0, .50, -2.85)]
    legs = mirror(U(line([fr[0], fr[1], fr[2]], [.150, .095, .070]), ell((.27, .92, .32), (.15, .22, .17)), line([bk[0], bk[1], bk[2]], [.175, .105, .070]), ell((.27, .86, -.48), (.16, .25, .22)))); toes = mirror(U(*[line([(x, .11, z), (x + dx, .06, z + .13), (x + dx * 1.6, .015, z + .24)], [.048, .040, .010]) for (x, _, z) in (fr[2], bk[2]) for dx in (-.07, 0, .07)]))
    skull_ = S(.06, ell((0, 1.90, 1.02), (.125, .115, .17)), cap((0, 1.88, 1.12), (0, 1.82, 1.46), .095, .062), mirror(ell((.075, 1.95, 1.10), (.05, .035, .10))), mirror(ell((.035, 1.875, 1.47), (.028, .022, .035)))); jaw = S(.03, cap((0, 1.80, 1.04), (0, 1.735, 1.40), .075, .042), ell((0, 1.73, 1.40), (.048, .030, .05)))
    skull_ = cut(U(skull_, jaw), U(mirror(ell((.098, 1.925, 1.135), (.030, .022, .036))), box((0, 1.795, 1.36), (.12, .012, .20), .004, rot(x=10))), .01)
    body = S(.10, ell((0, 1.06, .16), (.29, .30, .42)), ell((0, 1.02, -.28), (.25, .25, .42)), ell((0, .99, -.55), (.23, .23, .28)), line(neck, [.20, .155, .125, .11]), line(tail, [.20, .175, .125, .075, .045, .02]), legs, toes); belly = lambda P: body(P) - .012 * np.clip(np.sin(P[:, 2] * 46 - P[:, 1] * 20), 0, 1) * np.clip(-(P[:, 1] - 1.0 - .55 * np.clip(P[:, 2] - .4, 0, 1)) * 6, 0, 1) * (np.abs(P[:, 0]) < .16)
    full = rough(S(.05, belly, skull_), .007, 9)
    spikes = []; path = neck[::-1] + [(0, 1.10, -.15)] + tail; cum = np.linspace(0, len(path) - 1.001, 26)
    for i, u_ in enumerate(cum): j = int(u_); p = np.array(path[j]) + (np.array(path[j + 1]) - np.array(path[j])) * (u_ - j); r = [.11, .125, .155, .20, .30, .20, .175, .125, .075, .045, .02][min(j, 10)]; h = .17 * np.sin(np.pi * (i + 3) / 31) ** .7; spikes.append(cap(p + (0, r * .8, 0), p + (0, r * .8 + h, -.10), .030, .003))
    horns = mirror(U(line([(.07, 1.97, .96), (.14, 2.08, .80), (.17, 2.12, .58), (.14, 2.20, .40)], [.042, .035, .024, .003]), line([(.11, 1.88, .94), (.20, 1.88, .80), (.24, 1.92, .66)], [.026, .018, .003]), line([(.10, 1.80, .98), (.17, 1.74, .88), (.20, 1.73, .76)], [.020, .014, .003]))); teeth = mirror(U(*[cap((.070 - .010 * i, 1.812 - .012 * i, 1.24 + .06 * i), (.068 - .010 * i, 1.765 - .012 * i, 1.25 + .06 * i), .011, .002) for i in range(5)])); claws = mirror(U(*[cap((x + dx * 1.45, .03, z + .20), (x + dx * 1.8, .005, z + .30), .018, .002) for (x, _, z) in (fr[2], bk[2]) for dx in (-.07, 0, .07)])); fin = both(lambda P: np.maximum(np.abs(P[:, 1] - .50 - .03 * np.sin(P[:, 0] * 9)) - .014, np.hypot(P[:, 0] / .26, (P[:, 2] + 2.86) / .20) * .2 - .2), half((0, 0, 1), -2.70))
    tears = mirror(line([(.120, 1.905, 1.140), (.116, 1.86, 1.165), (.098, 1.80, 1.185), (.088, 1.755, 1.20)], [.008, .013, .010, .016])); lo, hi = (-.62, -.02, -3.1), (.62, 2.28, 1.62)
    save('Dragao', [Part('Escama', full, lo, hi, .018, 15000, BODY + CAPE, (.62, .50, .52), paint=lambda V: np.where(((V[:, 1:2] < 1.0 + .55 * np.clip(V[:, 2:3] - .4, 0, 1)) & (np.abs(V[:, 0:1]) < .15) & (V[:, 1:2] > .7)), A(1.5, 1.3, 1.05), A(1, 1, 1))), Part('Osso', U(*spikes, fin), lo, hi, .015, 4200, ['Quadril', 'Coluna', 'Peito', 'Pescoco'] + CAPE, (.50, .42, .38)), Part('Osso', U(horns, teeth), (-.3, 1.6, .3), (.3, 2.28, 1.6), .008, 2800, 'Cabeca', (.70, .60, .48)), Part('Osso', claws, lo, hi, .012, 1200, ['MaoE', 'MaoD', 'PeE', 'PeD'], (.35, .3, .27)),
        Part('Osso', mirror(ell((.094, 1.925, 1.137), (.022, .017, .028))), (-.14, 1.88, 1.08), (.14, 1.97, 1.2), .006, 240, 'Cabeca', (1, .55, .08), True), Part('Osso', tears, (-.16, 1.70, 1.08), (.16, 1.94, 1.26), .006, 500, 'Cabeca', (.20, .75, 1), True)], True)
    BONES[:] = old[0]; ENDS.clear(); ENDS.update(old[1])
def bat_wing():
    R0, E0, W0 = (0, 0, 0), (.42, .42, -.06), (.86, .66, -.04); tips = [(1.95, .62, -.16), (1.86, -.02, -.20), (1.42, -.50, -.18), (.86, -.74, -.14), (.16, -.62, -.06)]
    def tri(a, b, c):
        a, b, c = [np.array(v[:2]) for v in (a, b, c)]; m_ = (a + b + c) / 3; E = []
        for u, v in ((a, b), (b, c), (c, a)): n = np.array([v[1] - u[1], u[0] - v[0]]); n = n / np.linalg.norm(n); n = -n if (m_ - u) @ n > 0 else n; E.append((n, u))
        return lambda P: np.maximum.reduce([(P[:, :2] - u) @ n for n, u in E])
    hubs = [W0, W0, W0, E0]; tris = [tri(hubs[i], tips[i], tips[i + 1]) for i in range(4)] + [tri(W0, E0, tips[3]), tri(E0, R0, tips[4])]
    scal = [(np.array(tips[i][:2]) + np.array(tips[i + 1][:2])) / 2 + np.array([.10, -.16]) * (1 if i < 3 else .6) for i in range(4)]; rad = [.36, .34, .30, .32]
    flat = lambda P: np.maximum(np.minimum.reduce([t(P) for t in tris]), np.maximum.reduce([r - np.hypot(P[:, 0] - c[0], P[:, 1] - c[1]) for c, r in zip(scal, rad)])); z = lambda P: -.10 * np.clip(P[:, 0], 0, 2) + .035 * np.sin(P[:, 0] * 7 - P[:, 1] * 5)
    mem = lambda P: np.maximum(flat(P), np.abs(P[:, 2] - z(P)) - .011) * .8; bones = U(line([R0, E0, W0], [.060, .046, .036]), *[line([W0, tuple((np.array(W0) + np.array(t)) / 2 + (.03, .07, -.01)), t], [.028, .020, .005]) for t in tips[:3]], line([E0, tips[3]], [.024, .006]), cap(W0, (.92, .86, .06), .024, .003))
    return mem, bones
def kingdom():
    dragon(); mem, bo = bat_wing(); lo, hi = (-.12, -.85, -.42), (2.05, .95, .15)
    save('AsaDragao', [Part('Couro', mem, lo, hi, .016, 7000, tint=(.95, .50, .48), paint=lambda V: np.clip(1.25 - .35 * V[:, 0:1], .5, 1.3)), Part('Escama', bo, lo, hi, .014, 2600, tint=(.62, .50, .52))])
    save('Asa4', [Part('Couro', mem, lo, hi, .016, 7000, tint=(.42, .55, .95), paint=lambda V: np.clip(1.2 - .3 * V[:, 0:1], .5, 1.2)), Part('Ouro', bo, lo, hi, .014, 2600), Part('Osso', lambda P: np.maximum(grow(mem, .003)(P), np.abs(noise(P * A(1, 1, .2), 4)) - .035), lo, hi, .014, 5200, tint=(.12, .62, 1), glow=True)])
    ox, oy = HA[0] - WR[0], HA[1] + .028 - WR[1]; o = lambda x, y, z: (ox + x, oy + y, .01 + z); lo, hi = (ox - .14, oy - .5, -.75), (ox + .14, oy + .56, 1.4)
    def fang(side, reach, spread):
        def f(P): y = (P[:, 1] - oy) * side; z = P[:, 2] - .01 - .84; t = np.clip(y / reach, 0, 1); return np.maximum.reduce([np.abs(P[:, 0] - ox) - .026 * (1 - .92 * t ** 2.2) - .002, y - reach + .55 * np.abs(z) ** 1.6 / spread, .02 - y, np.abs(z - .22 * t * t) - spread * (.24 + .60 * t ** 1.4)]) * .75
        return f
    bl = U(fang(1, .46, .32), fang(-1, .30, .22)); save('Machado4', [Part('Escama', U(line([o(0, 0, -.62), o(0, 0, .95)], .022), ell(o(0, 0, .84), (.055, .075, .15))), lo, hi, .009, 2200, tint=(.7, .55, .6)), Part('Aco', bl, lo, hi, .0075, 5200, tint=(.75, .85, 1.15)), Part('Osso', lambda P: np.maximum(grow(bl, .003)(P), np.abs(noise(P * A(.3, 1, 1), 5)) - .035), lo, hi, .0075, 3200, tint=(.12, .62, 1), glow=True), Part('Osso', U(cap(o(0, 0, .98), o(0, .05, 1.32), .034, .003), *[cap(o(0, -.04, z), o(0, -.13, z + .06), .018, .003) for z in (.45, .53, .61)]), lo, hi, .009, 900, tint=(.8, .7, .55)), Part('Osso', ell(o(0, 0, .84), (.066, .045, .06)), lo, hi, .008, 300, tint=(.20, .75, 1), glow=True)])
    save('MatLagrima', [Part('Osso', S(.06, ell((0, .17, 0), (.105, .12, .105)), cap((0, .22, 0), (0, .46, 0), .07, .004)), (-.15, .0, -.15), (.15, .5, .15), .010, 900, tint=(.14, .62, 1), glow=True, paint=lambda V: np.clip(.25 + V[:, 1:2] * 2.2, .2, 1))])
    egg = lambda P: ell((0, .42, 0), (.31, .43, .31))(P) + .018 * np.sin(np.arctan2(P[:, 0], P[:, 2]) * 9 + P[:, 1] * 16) * np.sin(P[:, 1] * 26); nest = rough(U(*[torus((0, .06 + .06 * i, 0), .62 - .05 * i, .09) for i in range(3)]), .05, 6)
    save('Ovo', [Part('Escama', egg, (-.4, -.02, -.4), (.4, .9, .4), .018, 2600, tint=(1.3, .55, .45)), Part('Osso', nest, (-.85, -.05, -.85), (.85, .35, .85), .03, 2600, tint=(.45, .38, .3))])
    ribs = U(*[mirror(line([(.10, 1.95 - .05 * abs(i), i * .62), (.85 - .05 * abs(i), 1.75, i * .62 + .05), (1.12 - .08 * abs(i), .95, i * .62 + .10), (.80 - .06 * abs(i), .10, i * .62 + .16)], [.10, .085, .07, .03])) for i in range(-3, 4)], line([(0, 1.7, -2.3), (0, 2.0, -1.2), (0, 2.02, 0), (0, 1.95, 1.2), (0, 1.7, 2.3)], [.09, .14, .15, .14, .09]))
    save('Costelas', [Part('Osso', rough(ribs, .03, 3), (-1.4, -.05, -2.5), (1.4, 2.3, 2.5), .045, 6500, tint=(.95, .88, .75))])
    ob = lambda P: np.maximum.reduce([np.abs(P[:, 0]) - .42 + .055 * P[:, 1], np.abs(P[:, 2]) - .42 + .055 * P[:, 1], P[:, 1] - 4.2 + 1.6 * np.maximum(np.abs(P[:, 0]), np.abs(P[:, 2])), -P[:, 1]]) * .9; gl = lambda P: np.maximum(grow(ob, .008)(P), np.minimum(np.abs(np.mod(P[:, 1], .62) - .31) - .035, np.abs(np.abs(P[:, 0]) - .10) - .02) + (P[:, 2] > -.1) * 9.)
    save('Obelisco', [Part('Pedra', rough(U(ob, box((0, .15, 0), (.75, .16, .75), .03)), .025, 2.5, 4), (-.85, -.02, -.85), (.85, 4.4, .85), .035, 3600, tint=(1.7, 1.35, .95)), Part('Osso', gl, (-.5, .5, -.6), (.5, 3.4, 0), .018, 2600, tint=(1, .52, .10), glow=True)])
    def pine(P): r = np.hypot(P[:, 0], P[:, 2]); a = np.arctan2(P[:, 0], P[:, 2]); u_ = np.mod(6.2 - P[:, 1], .72) / .72; R = (6.4 - P[:, 1]) * .30 * (.45 + .55 * u_) + .10 * np.sin(a * 9 + np.floor((6.2 - P[:, 1]) / .72) * 2) * u_; return np.maximum(r - R, np.maximum(1.1 - P[:, 1], P[:, 1] - 6.15)) * .55
    save('Pinheiro', [Part('Folhas', rough(pine, .10, 4), (-2.0, 1.0, -2.0), (2.0, 6.5, 2.0), .07, 6500, tint=(.28, .80, .46)), Part('Madeira', line([(0, -.1, 0), (0, 2.5, 0)], [.20, .13]), (-.3, -.05, -.3), (.3, 2.6, .3), .05, 500)])
    ban = lambda P: np.maximum.reduce([np.abs(P[:, 2] + .05 * np.sin(P[:, 0] * 7 + P[:, 1] * 2)) - .016, np.abs(P[:, 0]) - .55, P[:, 1] - 3.6, .95 + .40 * np.abs(P[:, 0]) / .55 - P[:, 1]]) * .8; em = lambda P: np.maximum(grow(ban, .006)(P), np.minimum(np.abs(np.hypot(P[:, 0], P[:, 1] - 2.5) - .30) - .035, np.maximum(np.abs(np.abs(P[:, 0]) - .5 * (2.75 - P[:, 1])) - .04, np.abs(P[:, 1] - 2.48) - .22)))
    save('Estandarte', [Part('Linho', ban, (-.65, .5, -.15), (.65, 3.7, .15), .028, 3000, tint=(.30, .03, .035)), Part('Ouro', em, (-.65, 1.5, -.15), (.65, 3.2, .15), .016, 2600), Part('Madeira', U(cap((0, 0, .06), (0, 4.0, .06), .05), cap((-.7, 3.62, .03), (.7, 3.62, .03), .035)), (-.8, -.02, -.1), (.8, 4.1, .2), .025, 1200), Part('Ouro', ell((0, 4.05, .06), (.08, .12, .08)), (-.1, 3.9, -.05), (.1, 4.2, .2), .015, 300)])
    wh = lambda x, z, r: move(U(torus((0, 0, 0), r, .05), ell((0, 0, 0), (.10, .10, .10)), *[cap((0, 0, 0), (r * np.cos(a), 0, r * np.sin(a)), .028) for a in np.arange(0, 6.2, .785)]), (x, r + .04, z), rot(z=90)); lo, hi = (-1.3, -.05, -2.9), (1.3, 3.0, 1.8)
    save('Carroca', [Part('Madeira', rough(U(box((0, .92, 0), (.82, .06, 1.45), .01), box((.84, 1.2, 0), (.04, .28, 1.45), .01), box((-.84, 1.2, 0), (.04, .28, 1.45), .01), box((0, 1.2, 1.45), (.82, .28, .04), .01), cap((.35, .85, -1.4), (.35, .55, -2.8), .045), cap((-.35, .85, -1.4), (-.35, .55, -2.8), .045), box((0, 1.25, -1.3), (.7, .05, .2), .01), *[wh(x, z, r) for x in (-1.0, 1.0) for z, r in ((-.95, .48), (.95, .60))]), .012, 6), lo, hi, .032, 9000), Part('Linho', lambda P: np.maximum(np.abs(np.hypot(P[:, 0] / .9, (P[:, 1] - 1.45) / (1.25 + .05 * np.cos(P[:, 2] * 9))) - 1) * .9 - .018, np.maximum(np.abs(P[:, 2] - .15) - 1.3, 1.45 - P[:, 1])), lo, hi, .035, 3600, tint=(.80, .70, .55)), Part('Couro', U(ell((-.4, 1.15, .6), (.32, .28, .36)), ell((.35, 1.12, .1), (.30, .26, .34)), ell((0, 1.1, -.5), (.26, .22, .28))), lo, hi, .03, 1200)])
    tw = lambda x, z, r, h: U(cyl((x, h / 2, z), r, h / 2, e=.05), cut(cyl((x, h + .35, z), r + .28, .55, e=.03), U(cyl((x, h + .75, z), r - .1, .7), *[box((x, h + .85, z), (r + .6, .3, .16), .01, rot(y=a)) for a in (0, 60, 120)])))
    wall = U(tw(-4.6, 0, 1.5, 7.5), tw(4.6, 0, 1.5, 7.5), tw(-1.9, 2.4, 1.2, 10.5), tw(2.1, 2.6, 1.0, 9.2), box((0, 2.4, .2), (4.4, 2.4, .7), .04), *[box((x, 5.1, .2), (.34, .35, .72), .02) for x in np.arange(-3.6, 3.7, .9)], box((0, 3.6, 3), (3.4, 3.6, 2), .05)); gate = U(box((0, 1.1, -.4), (1.25, 1.15, 1), .01), both(cyl((0, 2.2, -.4), 1.25, 1.2, e=.01) if False else lambda P: np.maximum(np.hypot(P[:, 0], P[:, 1] - 2.2) - 1.25, np.abs(P[:, 2] + .4) - 1), half((0, -1, 0), -2.1)))
    wins = [(-4.6, 4.8, -1.5), (4.6, 4.8, -1.5), (-4.6, 6.6, -1.5), (4.6, 6.6, -1.5), (-1.9, 8.0, 1.2), (2.1, 7.2, 1.6), (-1.9, 9.6, 1.2)]
    lo, hi = (-6.6, -.05, -2.0), (6.6, 12.0, 5.2); save('Castelo', [Part('Pedra', rough(cut(wall, U(gate, *[box(w, (.18, .45, .30), .01) for w in wins]), .02), .05, 1.4, 4), lo, hi, .11, 17000, tint=(1.05, .98, .95)), Part('Aco', U(*[cap((x, 0, -.10), (x, 3.4, -.10), .045) for x in np.arange(-1.1, 1.2, .37)], *[cap((-1.2, y, -.10), (1.2, y, -.10), .04) for y in (.6, 1.3, 2.0, 2.7)]), (-1.4, -.02, -.3), (1.4, 3.6, .1), .04, 2200), Part('Osso', U(*[box((x, y, z + .20), (.16, .42, .05), .01) for x, y, z in wins]), lo, hi, .05, 500, tint=(1, .58, .18), glow=True)])
    # mobiliário da cidade
    lo, hi = (-1.9, -.03, -1.9), (1.9, 3.3, 1.9); oct_ = lambda R, h0, h1: lambda P: np.maximum.reduce([np.abs(P[:, 0]) - R, np.abs(P[:, 2]) - R, (np.abs(P[:, 0]) + np.abs(P[:, 2])) * .7071 - R, P[:, 1] - h1, h0 - P[:, 1]])
    save('Fonte', [Part('Pedra', rough(U(cut(oct_(1.75, -.1, .62), oct_(1.45, .22, 1.), .03), oct_(1.85, .50, .64) if False else torus((0, .60, 0), 1.72, .07), cyl((0, .7, 0), .26, .75, .20, e=.04), cut(cyl((0, 1.45, 0), .30, .16, .82, e=.04), cyl((0, 1.62, 0), .72, .10, .74), .02), cyl((0, 1.9, 0), .13, .45, .10, e=.03), cut(cyl((0, 2.35, 0), .14, .10, .40, e=.03), cyl((0, 2.46, 0), .32, .07), .02), ell((0, 2.72, 0), (.13, .22, .13))), .02, 4), lo, hi, .032, 11000, tint=(1.15, 1.1, 1.05)),
        Part('Aco', U(rough(oct_(1.47, .30, .46), .012, 5), cyl((0, 1.56, 0), .72, .02), cyl((0, 2.42, 0), .31, .02), *[line([(r0 * np.cos(a), y0, r0 * np.sin(a)), ((r0 + .10) * np.cos(a), y0 - .12, (r0 + .10) * np.sin(a)), ((r0 + .17) * np.cos(a), y1, (r0 + .17) * np.sin(a))], [.028, .022, .012]) for r0, y0, y1 in ((.36, 2.44, 1.56), (.78, 1.60, .42)) for a in np.arange(.2, 6.4, 1.0472)]), lo, hi, .028, 6500, tint=(.55, .80, 1.05))])
    barrel = lambda x, z, h=.92, r=.34: lambda P: np.maximum(np.hypot(P[:, 0] - x, P[:, 2] - z) - r * (.80 + .20 * np.cos((P[:, 1] / h - .5) * 2.4)) + .008 * (np.abs(np.sin(np.arctan2(P[:, 0] - x, P[:, 2] - z) * 9)) < .12), np.maximum(P[:, 1] - h, -P[:, 1])) * .85; hoop = lambda x, z, h=.92, r=.34: U(*[torus((x, h * k, z), r * (.80 + .20 * np.cos((k - .5) * 2.4)) + .004, .020) for k in (.14, .32, .68, .86)])
    lo, hi = (-1.3, -.03, -.9), (1.35, 1.5, .95); save('Barris', [Part('Madeira', U(barrel(-.55, .1), barrel(.12, -.28), barrel(-.15, .52, .78, .29), cut(box((.86, .36, .10), (.36, .36, .36), .015), U(*[box((.86, y, .10), (.5, .012, .5), .001) for y in (.18, .36, .54)]), .008), box((.80, .92, .14), (.24, .20, .24), .012, rot(y=20))), lo, hi, .022, 8500), Part('Aco', U(hoop(-.55, .1), hoop(.12, -.28), hoop(-.15, .52, .78, .29)), lo, hi, .016, 3600, tint=(.45, .42, .42)), Part('Linho', S(.06, ell((.52, .20, .70), (.26, .22, .20)), ell((.60, .44, .70), (.09, .09, .08))), lo, hi, .022, 900, tint=(.62, .50, .34))])
    lo, hi = (-1.1, -.03, -.4), (1.1, 1.1, .4); save('Banco', [Part('Madeira', U(*[box((0, .46, z), (.95, .028, .075), .012) for z in (-.20, -.02, .16)], *[box((0, y, .27 + .04 * i), (.95, .07, .022), .012, rot(x=10)) for i, y in enumerate((.68, .88))]), lo, hi, .016, 2600), Part('Aco', mirror(U(line([(.82, 0, -.26), (.82, .42, -.22), (.82, .43, .20), (.82, .98, .32)], .030), line([(.82, .0, .30), (.82, .43, .20)], .030), line([(.82, .42, -.24), (.82, .64, -.20), (.82, .66, .22)], .024))), lo, hi, .014, 2400, tint=(.35, .35, .38))])
    lo, hi = (-1.25, -.03, -.75), (1.25, 1.3, .75); bush = rough(U(*[ell((x, .58 + .10 * np.sin(x * 9), z), (.36, .32, .32)) for x, z in ((-.7, .1), (-.2, -.12), (.3, .10), (.75, -.05))]), .16, 5); save('Canteiro', [Part('Pedra', rough(cut(box((0, .22, 0), (1.12, .24, .58), .04), box((0, .42, 0), (.96, .20, .42), .02), .02), .02, 4), lo, hi, .028, 2600), Part('Folhas', bush, lo, hi, .032, 5200, tint=(.75, 1.35, .70)), Part('Osso', U(*[ell((x, y, z), (.05, .04, .05)) for x, y, z in np.random.default_rng(3).uniform((-.9, .84, -.3), (.9, 1.0, .25), (16, 3))]), lo, hi, .018, 1400, tint=(.62, .22, .60))])
    # tendas de armas, armaduras, roupas e objetos místicos
    legs = U(*[box((sx * 1.15, 1.1, sz * .65), (.05, 1.1, .05), .01) for sx in (-1, 1) for sz in (-1, 1)], box((0, .85, -.2), (1.2, .045, .55), .01), box((0, .42, -.7), (1.2, .40, .03), .01), box((0, 1.55, .62), (1.15, .04, .03), .01)); cloth_ = lambda P: np.maximum.reduce([np.abs(P[:, 1] - 2.25 + .16 * P[:, 2] + .05 * np.sin(P[:, 0] * 5.4) ** 2) - .018, np.abs(P[:, 0]) - 1.35, np.abs(P[:, 2]) - .95]) * .8; lo, hi = (-1.45, .6, -1.05), (1.45, 1.95, .85)
    def tent(name, c1, c2, goods): save(name, [Part('Madeira', legs, (-1.4, -.02, -1.0), (1.4, 2.4, 1.0), .024, 4200, tint=(1.0, .85, .72)), Part('Linho', cloth_, (-1.45, 1.9, -1.05), (1.45, 2.5, 1.05), .026, 2600, paint=lambda V: np.where(np.sin(V[:, 0:1] * 11.5) > 0, A(*c1), A(*c2)))] + goods)
    sw = U(*[move(ITEM, (-.95 + .30 * i, 1.30, .56), rot(x=90)) for i in range(4)], *[move(lambda P: ITEM(P @ rot(y=90)), (.25, .93, -.45 + .24 * i), rot(y=12 * i)) for i in range(2)]); ax = U(*[S(.02, cap((.45 + .32 * i, .75, .56), (.45 + .32 * i, 1.75, .56), .018), both(ell((.45 + .32 * i, 1.62, .56), (.16, .12, .02)), half((0, 0, 1), 9))) for i in range(3)])
    tent('TendaArmas', (.28, .04, .03), (.10, .09, .10), [Part('Aco', U(sw, ax), lo, hi, .010, 7500, tint=(.95, .95, 1.05))])
    t = S(.10, ell((0, .24, 0), (.185, .19, .125)), ell((0, .02, 0), (.145, .17, .105))); cu = both(shell(t, .02, .012), half((0, 1, 0), .38), half((0, -1, 0), .06), k=.01); hm = cut(ell((0, .13, 0), (.12, .16, .14)), U(box((0, .13, -.13), (.09, .014, .05), .004), box((0, .03, 0), (.2, .03, .2), .001)), .01)
    tent('TendaArmaduras', (.10, .14, .22), (.40, .37, .32), [Part('Aco', U(*[move(cu, (-.75 + .75 * i, 1.0, -.30)) for i in range(3)], *[move(hm, (-.38 + .75 * i, .88, -.42)) for i in range(2)]), lo, hi, .012, 6500, tint=(.9, .9, 1.0))])
    fold = lambda c, k: Part('Linho', rough(U(*[box((c, .92 + .062 * j, -.34), (.17, .028, .17), .02) for j in range(3)]), .01, 9), lo, hi, .014, 900, tint=k); hang = lambda c, k: Part('Linho', lambda P: np.maximum.reduce([np.abs(P[:, 2] - .55 - .03 * np.sin(P[:, 0] * 26)) - .014, np.abs(P[:, 0] - c) - .22 - .10 * (1.55 - P[:, 1]), P[:, 1] - 1.55, .72 - P[:, 1]]) * .8, lo, hi, .016, 1200, tint=k)
    tent('TendaRoupas', (.36, .10, .28), (.60, .50, .38), [fold(-.85, (.30, .04, .05)), fold(-.40, (.05, .10, .30)), fold(.05, (.55, .50, .42)), fold(.50, (.06, .20, .10)), hang(-.75, (.10, .05, .20)), hang(-.1, (.34, .05, .05)), hang(.6, (.06, .13, .28))])
    scr = Part('Linho', U(*[move(cyl((0, 0, 0), .045, .16, e=.01), (-.95 + .16 * i, .94, -.42), rot(z=90, y=70)) for i in range(4)]), lo, hi, .012, 900, tint=(.70, .58, .36)); orb = lambda c, r, k: Part('Osso', ell(c, (r, r, r)), lo, hi, .012, 420, tint=k, glow=True); sk = Part('Osso', move(skull((0, 0, 0), 1.0, 0), (.85, 1.02, -.30), rot(y=170)), (.6, .8, -.6), (1.1, 1.25, 0), .009, 1600); bls = Part('Bronze', U(*[move(bell((0, 0, 0), .10, .010, False), (.05 + .28 * i, 1.0, -.42)) for i in range(2)]), lo, hi, .010, 1400, tint=(1.2, 1.05, .9))
    tent('TendaMistica', (.08, .05, .20), (.10, .26, .30), [scr, orb((-.25, 1.04, -.15), .12, (.45, .10, .85)), orb((.45, 1.0, .05), .09, (.08, .65, .45)), orb((-.75, 1.0, .05), .08, (.9, .35, .06)), sk, bls])

FLOORS = (('Chao', 'Piso', 0), ('ChaoLama', 'Lama', 1), ('ChaoBasalto', 'Basalto', 1), ('ChaoNeve', 'Neve', 0), ('ChaoCidade', 'Calcada', 0), ('ChaoAreia', 'Areia', 1), ('ChaoBosque', 'Folhas', 1))

CHARS = {'Heroi', 'Oco', 'Penitente', 'Vharok', 'Mago', 'Sacerdotisa', 'XamaM', 'XamaF', 'Ysmera', 'Karduun', 'Ferreiro', 'Alquimista'}
for n, f in (('Mago', mago), ('Sacerdotisa', sacerdotisa), ('XamaM', lambda: xama(False)), ('XamaF', lambda: xama(True)), ('Ysmera', ysmera), ('Karduun', karduun), ('Ferreiro', lambda: villager(False)), ('Alquimista', lambda: villager(True))):
    if not ONLY or n in ONLY: save(n, f(), True)
set_shoulder(.20)
for n, f in (('Heroi', hero), ('Oco', hollow), ('Penitente', penitent), ('Vharok', vharok)):
    if not ONLY or n in ONLY: save(n, f(), True)
for q in FLOORS: floor(*q)
if not ONLY or not set(ONLY) <= CHARS | {q[0] for q in FLOORS}: env(); pickups(); axes_wings(); places(); market(); kingdom()
