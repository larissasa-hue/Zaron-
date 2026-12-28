"""Esculpe as feras que lutam ao lado do herói e desenha os retratos delas na última linha de Poderes.png.
Uso, na raiz do projeto: python3 Tools/Arte/feras.py Assets/Zaron/Resources/Zaron/Modelos [nomes]
Todas usam o esqueleto do dragão: braços = patas da frente, capa = cauda."""
import os, sys, numpy as np
from PIL import Image
here = os.path.dirname(os.path.abspath(__file__)); OUT_ = sys.argv[1]; pick = sys.argv[2:]; sys.argv = sys.argv[:2]
m_ = {'__name__': 'modelos'}; src = open(here + '/modelos.py').read(); exec(compile(src[:src.index('LO, HI = ')], 'modelos', 'exec'), m_); m_['ONLY'] = []; globals().update({k: v for k, v in m_.items() if not k.startswith('__')})
both_ = mirror

class Fera:
    """Medidas de um quadrúpede. Tudo em metros, com o focinho para +Z."""
    def __init__(s, high=.74, long=.86, wide=.13, chest=.17, waist=.115, leg=.062, neck=(.12, .30), head=(0, .24, .26), skull=.105, snout=(.19, .058), paw=.052, tail=(.62, .035, -.30), ear='wolf'):
        s.__dict__.update({k: v for k, v in locals().items() if k != 's'}); h, L, w = high, long, wide
        F, B = L * .42, -L * .52; s.F, s.B = F, B
        s.fr = ((w, h * .90, F), (w * 1.12, h * .54, F - .07), (w * 1.10, h * .13, F + .01)); s.bk = ((w * .95, h * .90, B), (w * 1.15, h * .56, B + .10), (w * 1.12, h * .13, B - .06))
        s.nk = (0, h * 1.02, F + neck[0]); s.hd = (0, h + head[1], F + head[2]); tl = tail[0]; s.t = [(0, h * .98, B - .10), (0, h * .98 + tail[2] * .22, B - .10 - tl * .33), (0, h * .98 + tail[2] * .62, B - .10 - tl * .68), (0, h * .98 + tail[2], B - .10 - tl)]
    def bones(s):
        sd = lambda v, g: (v[0] * g, v[1], v[2]); h = s.high
        BONES[:] = [('Quadril', -1, (0, h * .96, s.B)), ('Coluna', 0, (0, h * .98, (s.B + s.F) / 2)), ('Peito', 1, (0, h * .97, s.F - .05)), ('Pescoco', 2, s.nk), ('Cabeca', 3, s.hd)] + [(n + x, p, sd(s.fr[i], g)) for x, g, b in (('E', -1, 5), ('D', 1, 8)) for i, (n, p) in enumerate((('Braco', 2), ('Antebraco', b), ('Mao', b + 1)))] + [(n + x, p, sd(s.bk[i], g)) for x, g, b in (('E', -1, 11), ('D', 1, 14)) for i, (n, p) in enumerate((('Coxa', 0), ('Canela', b), ('Pe', b + 1)))] + [('Capa1', 0, s.t[0]), ('Capa2', 17, s.t[1]), ('Capa3', 18, s.t[2])]
        P = {b[0]: b[2] for b in BONES}; ENDS.clear(); ENDS.update({'Quadril': s.t[0], 'Coluna': P['Peito'], 'Peito': s.nk, 'Pescoco': s.hd, 'Cabeca': (0, s.hd[1] - .04, s.hd[2] + s.snout[0] + .06), 'Capa1': s.t[1], 'Capa2': s.t[2], 'Capa3': s.t[3]})
        for x in 'ED': ENDS.update({'Braco' + x: P['Antebraco' + x], 'Antebraco' + x: P['Mao' + x], 'Mao' + x: (P['Mao' + x][0], .02, s.F + .12), 'Coxa' + x: P['Canela' + x], 'Canela' + x: P['Pe' + x], 'Pe' + x: (P['Pe' + x][0], .02, s.B + .05)})
        BI.clear(); BI.update({b[0]: i for i, b in enumerate(BONES)})
    def body(s, k=.07, bulk=1.):
        h, l = s.high, s.leg; F, B = s.F, s.B; mid = (F + B) / 2
        t = [ell((0, h * .95, F - .06), (s.chest * .92, s.chest * 1.15, s.chest * 1.75)), ell((0, h * .97, mid), (s.waist * 1.06, s.waist * 1.16, s.long * .46)), ell((0, h * .97, B + .02), (s.waist * 1.10, s.waist * 1.18, s.waist * 1.9)), line([(0, h * .98, F - .02), s.nk, (0, s.hd[1] - .02, s.hd[2] - .06)], [s.chest * .80, s.chest * .66, s.skull * .80])]
        legs = mirror(U(S(.05, ell((s.fr[0][0], h * .82, F), (l * 1.35, h * .17, l * 1.75)), line(s.fr, [l * 1.25, l * .85, l * .66])), S(.05, ell((s.bk[0][0], h * .80, B + .03), (l * 1.45, h * .19, l * 2.1)), line([s.bk[0], s.bk[1], (s.bk[2][0], h * .30, B - .10), s.bk[2]], [l * 1.35, l * .92, l * .62, l * .62])))
        ) ; feet = mirror(U(*[S(.025, ell((x, s.paw * .62, z + .035), (s.paw * 1.05, s.paw * .66, s.paw * 1.35)), *[ell((x + d * s.paw, s.paw * .46, z + .035 + s.paw * 1.15), (s.paw * .36, s.paw * .42, s.paw * .55)) for d in (-.66, 0, .66)]) for x, z in ((s.fr[2][0], s.fr[2][2]), (s.bk[2][0], s.bk[2][2]))]))
        return S(k, *t, legs, feet)
    def tailf(s, tip=.012, r=None): r = r or s.tail[1]; return line(s.t, [r * 1.2, r * 1.1, r, tip])
    def headf(s, jaw=0.):
        x, y, z = s.hd; sn, sr = s.snout; k = s.skull
        up = S(.045, ell((0, y, z), (k * .92, k * .92, k * 1.12)), cap((0, y - k * .22, z + k * .55), (0, y - k * .42, z + k * .5 + sn), sr * 1.15, sr * .78), mirror(ell((k * .52, y - k * .28, z + k * .30), (k * .42, k * .46, k * .58)))); lo = S(.03, cap((0, y - k * .66, z + k * .25), (0, y - k * .86 - jaw, z + k * .38 + sn * .88), sr * .85, sr * .52), ell((0, y - k * .60, z + .01), (k * .55, k * .34, k * .5)))
        return cut(U(up, lo), box((0, y - k * .64 - jaw * .5, z + k * .5 + sn * .75), (sr * 1.6, .006 + jaw * .4, sn * .62), .003, rot(x=9)), .008)
    def eyes(s, r=.017, out=.50): return mirror(ell((s.skull * out, s.hd[1] + s.skull * .16, s.hd[2] + s.skull * .86), (r * 1.15, r * .8, r)))
    def nose(s): return ell((0, s.hd[1] - s.skull * .34, s.hd[2] + s.skull * .5 + s.snout[0] + s.snout[1] * .62), (s.snout[1] * .55, s.snout[1] * .42, s.snout[1] * .40))
    def teeth(s, n=4, big=.030):
        x, y, z = s.hd; k = s.skull; sn, sr = s.snout; e = z + k * .5 + sn
        return mirror(U(*[cap((sr * (.62 + .10 * i), y - k * .60, e - .008 - i * sn * .22), (sr * (.60 + .10 * i), y - k * .60 - big * (1 if i == 0 else .5), e - .004 - i * sn * .22), .0075 if i == 0 else .006, .0012) for i in range(n)]))
    def claws(s, l=.034): return mirror(U(*[cap((x + d * s.paw, s.paw * .42, z + .035 + s.paw * 1.55), (x + d * s.paw, .006, z + .035 + s.paw * 1.55 + l), .0095, .002) for x, z in ((s.fr[2][0], s.fr[2][2]), (s.bk[2][0], s.bk[2][2])) for d in (-.66, 0, .66)]))
    def box_(s): return (-.52, -.02, s.t[3][2] - .14), (.52, s.hd[1] + .42, s.hd[2] + s.snout[0] + .24)

ALL = ['Quadril', 'Coluna', 'Peito', 'Pescoco', 'Cabeca'] + [n + x for x in 'ED' for n in ('Braco', 'Antebraco', 'Mao', 'Coxa', 'Canela', 'Pe')] + ['Capa1', 'Capa2', 'Capa3']; BACK = ['Quadril', 'Coluna', 'Peito', 'Pescoco']; PAWS = ['MaoE', 'MaoD', 'PeE', 'PeD']
def fur(f, a=.016, along=2.2):
    """Tufos compridos na direção do corpo."""
    return lambda P: f(P) - a * np.clip(noise(P * A(3.2, 3.2, 1.1), along * 1.6, 2) + .15, -.3, 1) - .006 * noise(P * A(4, 4, 1.4), 5, 2)
def tufts(points, r, l, way): return U(*[cap(tuple(np.array(p) - np.array(way(i)) * .3), tuple(np.array(p) + np.array(way(i)) * l), r, .003) for i, p in enumerate(points)])
def shade(dark, light, h, k=5): return lambda V: np.array(dark) * (1 - np.clip((h - V[:, 1:2]) * k + .5, 0, 1)) + np.array(light) * np.clip((h - V[:, 1:2]) * k + .5, 0, 1)

def lobo():
    s = Fera(high=.80, long=.92, chest=.180, waist=.142, leg=.066, neck=(.14, .3), head=(0, .20, .32), skull=.108, snout=(.17, .058), tail=(.62, .068, -.36)); s.bones(); x, y, z = s.hd; h = s.high; r = np.random.default_rng(4); lo, hi = s.box_()
    mane = tufts([(np.sin(a) * .15, h * 1.02 + .13 * np.cos(a) + .05 * q, s.F - .10 + .20 * q) for q in (0, .5, 1) for a in np.linspace(-2.2, 2.2, 11)], .042, .13, lambda i: (np.sin(np.linspace(-2.2, 2.2, 11)[i % 11]) * .5, .35 * np.cos(np.linspace(-2.2, 2.2, 11)[i % 11]) - .2, -.9)); ridge = tufts([(0, h * 1.10, zz) for zz in np.linspace(s.F - .15, s.B, 8)], .035, .09, lambda i: (0, .35, -.9))
    ears = mirror(cut(cap((.062, y + .075, z - .02), (.088, y + .215, z - .045), .044, .006), ell((.082, y + .13, z + .012), (.022, .06, .024)), .01)); cheeks = mirror(tufts([(.085, y - .03, z - .01), (.08, y - .075, z - .02), (.088, y + .02, z - .04)], .035, .09, lambda i: (.55, -.25, -.7)))
    pelt = fur(S(.035, s.body(), s.headf(.016), mane, ridge, s.tailf(.010, .075), ears, cheeks)); g = shade((.42, .40, .42), (1.0, .93, .84), h * .80)
    return s, [Part('Cabelo', pelt, lo, hi, .0095, 13000, ALL, (.92, .90, .92), paint=lambda V: g(V) * np.where((V[:, 2:3] > z + .06) & (V[:, 1:2] < y - .02), 1.15, 1)), Part('Couro', s.nose(), lo, hi, .006, 200, 'Cabeca', (.16, .14, .15)), Part('Osso', s.teeth(), lo, hi, .0045, 700, 'Cabeca', (.95, .90, .80)), Part('Osso', s.claws(), lo, hi, .006, 800, PAWS, (.22, .20, .20)), Part('Osso', s.eyes(.0165), lo, hi, .0045, 240, 'Cabeca', (1, .62, .10), True)]

def cao():
    """Cão do Sino: esqueleto coberto de trapos, com um sininho no pescoço e brasa azul por dentro."""
    s = Fera(high=.76, long=.90, chest=.165, waist=.07, leg=.040, neck=(.13, .3), head=(0, .22, .30), skull=.105, snout=(.18, .054), tail=(.60, .022, -.10)); s.bones(); x, y, z = s.hd; h = s.high; lo, hi = s.box_(); F, B = s.F, s.B
    spine = U(*[S(.012, ell((0, h * 1.03 + .02 * np.sin(i * .5), zz), (.030, .032, .024)), cap((0, h * 1.03, zz), (0, h * 1.13, zz - .03), .012, .004)) for i, zz in enumerate(np.linspace(F + .02, B - .06, 13))]); ribs = mirror(U(*[line([(.01, h * 1.02, zz), (.105 - .008 * i, h * .97, zz - .015), (.125 - .010 * i, h * .83, zz - .02), (.05, h * .71 + .018 * i, zz + .01)], [.015, .015, .014, .009]) for i, zz in enumerate(np.linspace(F + .01, F - .34, 7))])); stern = cap((0, h * .72, F + .02), (0, h * .80, F - .28), .020, .012)
    legs = mirror(U(line([(.05, h * 1.0, F - .02), s.fr[0]], [.045, .038]), *[S(.012, cap(a, b, .019, .017), ell(a, (.034, .032, .034)), ell(b, (.030, .028, .030))) for a, b in ((s.fr[0], s.fr[1]), (s.fr[1], s.fr[2]), ((.04, h * .99, B), s.bk[0]), (s.bk[0], s.bk[1]), (s.bk[1], (s.bk[2][0], h * .30, B - .10)), ((s.bk[2][0], h * .30, B - .10), s.bk[2]))], *[line([(px, .09, pz), (px + d * .045, .045, pz + .055), (px + d * .055, .012, pz + .11)], [.020, .016, .005]) for px, pz in ((s.fr[2][0], s.fr[2][2]), (s.bk[2][0], s.bk[2][2])) for d in (-1, 0, 1)])); neck = U(*[ell((0, a, b), (.034, .036, .030)) for a, b in zip(np.linspace(h * 1.04, y - .02, 6), np.linspace(F + .04, z - .08, 6))]); tail = U(*[ell(tuple(np.array(s.t[0]) + (np.array(s.t[3]) - np.array(s.t[0])) * q), (.024 * (1.1 - q),) * 2 + (.030,)) for q in np.linspace(0, 1, 11)])
    k = s.skull; head = cut(s.headf(.030), U(mirror(ell((.056, y + .018, z + .072), (.034, .030, .040))), mirror(ell((.075, y - .035, z - .01), (.030, .045, .05))), ell((0, y - .040, z + .245), (.020, .018, .03))), .01); ears = mirror(cap((.05, y + .07, z - .03), (.085, y + .17, z - .07), .026, .004)); bones = rough(U(spine, ribs, stern, legs, neck, tail, head, ears), .004, 14)
    rag = lambda P: np.maximum.reduce([np.abs(ell((0, h * .94, (F + B) / 2 - .05), (.135, .125, .33))(P) + .010 * np.sin(P[:, 2] * 40)) - .008, -(P[:, 1] - h * (.80 + .05 * np.sin(P[:, 2] * 22) + .04 * np.sin(P[:, 2] * 51))), noise(P, 3.2, 2) - .22]) * .8; collar = U(move(torus((0, 0, 0), .056, .014), (0, h * 1.10, F + .13), rot(x=48)), cap((0, h * 1.03, F + .165), (0, h * .985, F + .19), .009)); bell = U(cut(S(.012, cyl((0, h * .955, F + .19), .040, .030, .020, e=.012), torus((0, h * .93, F + .19), .040, .008)), cyl((0, h * .905, F + .19), .028, .03), .004), ell((0, h * .925, F + .19), (.012, .014, .012)))
    core = lambda P: S(.05, ell((0, h * .90, F - .13), (.060, .062, .15)), ell((0, y - .01, z + .01), (.050, .040, .06)))(P) + .02 * noise(P, 9)
    return s, [Part('Osso', bones, lo, hi, .0085, 15000, ALL, (.82, .76, .66)), Part('Linho', rag, lo, hi, .010, 3000, BACK, (.20, .18, .26)), Part('Couro', collar, lo, hi, .007, 500, 'Pescoco', (.5, .30, .22)), Part('Bronze', bell, lo, hi, .005, 700, 'Pescoco', (1.6, 1.2, .7)), Part('Osso', s.teeth(5, .032), lo, hi, .0045, 800, 'Cabeca', (.9, .84, .7)), Part('Osso', core, lo, hi, .012, 700, ['Peito', 'Cabeca'], (.05, .32, .85), True), Part('Osso', mirror(ell((.055, y + .018, z + .070), (.020, .017, .020))), lo, hi, .005, 240, 'Cabeca', (.25, .75, 1), True)]

def leoa():
    s = Fera(high=.78, long=1.04, wide=.125, chest=.182, waist=.150, leg=.074, neck=(.15, .3), head=(0, .15, .33), skull=.132, snout=(.095, .078), paw=.062, tail=(.92, .024, -.30)); s.bones(); x, y, z = s.hd; h = s.high; lo, hi = s.box_()
    ears = mirror(cut(ell((.088, y + .095, z - .03), (.040, .044, .018)), ell((.088, y + .090, z - .012), (.026, .030, .016)), .006)); tuft = ell(s.t[3], (.036, .036, .075)); muscles = mirror(U(ell((.115, h * .86, s.F - .02), (.060, .125, .085)), ell((.110, h * .86, s.B + .03), (.062, .135, .110))))
    pelt = lambda P: S(.045, s.body(.08), s.headf(.014), s.tailf(.022), muscles, ears)(P) - .0035 * noise(P * A(3, 3, 1.2), 6, 2); g = shade((.95, .66, .36), (1.25, 1.08, .80), h * .68); fangs = mirror(cap((.040, y - .070, z + .150), (.037, y - .165, z + .150), .0125, .0015)); neckl = U(*[ell((.168 * np.sin(a), h * 1.01 + .150 * np.cos(a) - .01, s.F + .105 - .085 * np.cos(a)), (.021, .021, .021)) for a in np.linspace(0, 6.2, 17)])
    return s, [Part('Cabelo', pelt, lo, hi, .0095, 11500, ALL, (1, .70, .36), paint=lambda V: g(V) * (1 - .35 * np.clip((noise(V * A(1, 1, 1), 7, 1)[:, None] - .30) * 8, 0, 1) * (V[:, 1:2] > h * .55))), Part('Cabelo', fur(tuft, .01), lo, hi, .007, 500, 'Capa3', (.25, .15, .10)), Part('Couro', s.nose(), lo, hi, .006, 200, 'Cabeca', (.32, .15, .13)), Part('Osso', U(fangs, s.teeth(3, .016)), lo, hi, .0045, 900, 'Cabeca', (1, .95, .84)), Part('Osso', s.claws(), lo, hi, .006, 800, PAWS, (.25, .2, .18)), Part('Ouro', neckl, lo, hi, .006, 1500, ['Pescoco', 'Peito'], (1, .92, .8)), Part('Osso', s.eyes(.018, .56), lo, hi, .0045, 240, 'Cabeca', (.25, 1, .45), True)]

def urso():
    s = Fera(high=.98, long=1.12, wide=.21, chest=.30, waist=.255, leg=.115, neck=(.18, .3), head=(0, .06, .42), skull=.150, snout=(.135, .078), paw=.095, tail=(.18, .05, -.08)); s.bones(); x, y, z = s.hd; h = s.high; lo, hi = s.box_(); lo = (-.60, -.02, lo[2]); hi = (.60, hi[1], hi[2])
    hump = ell((0, h * 1.16, s.F - .12), (.22, .17, .25)); ears = mirror(ell((.115, y + .125, z - .05), (.048, .050, .028))); plates = U(*[move(facet(.115 * k), p, rot(z=a, x=b)) for p, k, a, b in [((0, h * 1.33, s.F - .20), 1.35, 0, 20), ((.13, h * 1.24, s.F - .05), 1.1, -28, 10), ((-.13, h * 1.24, s.F - .05), 1.1, 28, 10), ((0, h * 1.28, s.F + .02), .9, 0, -8), ((.11, h * 1.22, s.F - .38), 1.1, -25, 0), ((-.11, h * 1.22, s.F - .38), 1.1, 25, 0), ((0, h * 1.25, s.F - .52), 1.1, 0, 0), ((.10, h * 1.18, s.B + .12), .95, -20, 0), ((-.10, h * 1.18, s.B + .12), .95, 20, 0), ((0, h * 1.22, s.B - .02), .85, 0, 0)]])
    raw = S(.07, s.body(.12), s.headf(.022), hump, ears, s.tailf(.03)); pelt = fur(raw, .024, 1.8); cracks = lambda P: np.maximum.reduce([raw(P) - .012, np.abs(noise(P, 2.6, 2)) - .012, -(P[:, 1] - h * .35), P[:, 2] - z])
    return s, [Part('Cabelo', pelt, lo, hi, .013, 13500, ALL, (.30, .22, .20), paint=shade((.75, .75, .8), (1.15, 1, .95), h * .7)), Part('Basalto', rough(plates, .02, 7), lo, hi, .013, 3200, BACK, (.75, .62, .60)), Part('Osso', cracks, lo, hi, .0085, 6000, BACK + ['BracoE', 'BracoD', 'CoxaE', 'CoxaD', 'AntebracoE', 'AntebracoD'], (1, .26, .03), True, paint=lambda V: np.clip(.75 + .9 * noise(V, 4)[:, None], .25, 1)), Part('Couro', s.nose(), lo, hi, .008, 200, 'Cabeca', (.14, .12, .12)), Part('Osso', s.teeth(4, .044), lo, hi, .006, 700, 'Cabeca', (.95, .88, .76)), Part('Osso', s.claws(.075), lo, hi, .0085, 900, PAWS, (.32, .27, .24)), Part('Osso', s.eyes(.021), lo, hi, .006, 240, 'Cabeca', (1, .48, .06), True)]
def facet(r):
    d = np.array([(np.sin(a) * np.cos(b), np.sin(b), np.cos(a) * np.cos(b)) for b, n, o in ((.1, 5, .2), (.8, 5, .8), (-.7, 4, .3)) for a in np.arange(n) / n * 6.283 + o] + [(0, 1, 0)], np.float32); k = r * np.random.default_rng(int(r * 1e4)).uniform(.75, 1.1, len(d)); return lambda P: (P @ d.T - k).max(-1)

def salamandra():
    s = Fera(high=.36, long=.86, wide=.17, chest=.150, waist=.145, leg=.052, neck=(.12, .3), head=(0, .05, .26), skull=.135, snout=(.09, .105), paw=.055, tail=(1.0, .070, -.16)); s.bones(); x, y, z = s.hd; h = s.high; lo, hi = s.box_()
    s.fr = ((.13, h * .86, s.F), (.25, h * .72, s.F - .02), (.27, h * .16, s.F + .04)); s.bk = ((.12, h * .84, s.B), (.24, h * .70, s.B + .06), (.27, h * .16, s.B - .02)); s.bones()
    body = S(.09, ell((0, h * .92, s.F - .04), (.155, .125, .20)), ell((0, h * .92, (s.F + s.B) / 2), (.165, .130, .30)), ell((0, h * .92, s.B), (.140, .115, .17)), line([(0, h, s.F), s.nk, (0, y, z)], [.13, .12, .12]), mirror(U(line(s.fr, [.060, .048, .036]), line(s.bk, [.066, .052, .036]))), mirror(U(*[line([(px, .05, pz), (px + d * .065, .022, pz + .085 - abs(d) * .02)], [.030, .013]) for px, pz in ((.27, s.F + .04), (.27, s.B - .02)) for d in (-1, -.33, .33, 1)])))
    head = cut(S(.05, ell((0, y, z), (.150, .090, .150)), ell((0, y - .010, z + .10), (.125, .066, .110)), mirror(ell((.095, y + .070, z + .035), (.036, .036, .036)))), box((0, y - .028, z + .14), (.17, .005, .13), .002), .008); tail = lambda P: S(.04, s.tailf(.012, .085), lambda Q: np.maximum(np.abs(Q[:, 0]) - .012, np.maximum(np.abs(Q[:, 1] - np.interp(-Q[:, 2], [-s.t[0][2], -s.t[1][2], -s.t[2][2], -s.t[3][2]], [p[1] for p in s.t]) - .05) - .075 * np.clip(np.interp(-Q[:, 2], [-s.t[0][2], -s.t[1][2], -s.t[3][2]], [0, 1, .3]), 0, 1), np.maximum(Q[:, 2] - s.t[0][2], s.t[3][2] - Q[:, 2])))) (P)
    skin = lambda P: S(.05, body, head, tail)(P) - .004 * noise(P, 9); gills = mirror(U(*[line([(.115, y + .01 + .035 * i, z - .07), (.21, y + .05 + .055 * i, z - .13), (.29, y + .04 + .085 * i, z - .22)], [.020, .017, .005]) for i in range(3)])); fronds = mirror(U(*[cap((.13 + .16 * q, y + .02 + .035 * i + (.05 + .03 * i) * q, z - .08 - .13 * q), (.13 + .16 * q, y - .025 + .035 * i + (.05 + .03 * i) * q, z - .13 - .13 * q), .008, .002) for i in range(3) for q in np.linspace(.2, 1, 6)]))
    spots = lambda P: np.maximum.reduce([skin(P) - .0045, .24 - noise(P * A(1, 1, 1), 8.5, 1), -(P[:, 1] - h * .80)]); crest = U(*[cap((0, h * 1.12, zz), (0, h * 1.12 + .055 * np.sin(np.pi * (i + 1) / 10), zz - .035), .017, .003) for i, zz in enumerate(np.linspace(s.F, s.B, 9))])
    return s, [Part('PeleViva', U(skin, crest), lo, hi, .0092, 12500, ALL, (.16, .34, .30), paint=shade((.75, .85, .85), (1.8, 1.55, 1.0), h * .70, 9)), Part('PeleViva', U(gills, fronds), lo, hi, .0062, 3600, 'Cabeca', (.75, .16, .30)), Part('Osso', spots, lo, hi, .0095, 4200, ALL, (.05, .85, .55), True, paint=lambda V: np.clip(.55 + noise(V, 6)[:, None], .3, 1)), Part('Osso', mirror(ell((.108, y + .076, z + .050), (.028, .027, .028))), lo, hi, .006, 300, 'Cabeca', (1, .78, .15), True), Part('Couro', mirror(ell((.128, y + .078, z + .062), (.013, .022, .018))), lo, hi, .004, 200, 'Cabeca', (.03, .03, .03))]

def raposa(tails):
    """Raposa das Sombras: branca, com marcas acesas. Cada forma tem mais caudas, abertas em leque."""
    s = Fera(high=.60, long=.78, wide=.095, chest=.128, waist=.100, leg=.044, neck=(.11, .26), head=(0, .19, .26), skull=.092, snout=(.135, .038), paw=.038, tail=(.74, .070, .10)); s.t = [(0, .60, s.B - .08), (0, .70, s.B - .30), (0, .86, s.B - .52), (0, .98, s.B - .78)]; s.bones(); x, y, z = s.hd; h = s.high; lo, hi = s.box_(); lo, hi = (-1.0, -.02, s.B - 1.05), (1.0, 1.55, hi[2])
    base = np.array([0, .60, s.B - .06]); fan = np.linspace(-66, 66, tails) if tails > 1 else [0]; L, tip = [], []
    for i, a in enumerate(fan):
        a = np.radians(a); k = 1 - .10 * abs(np.sin(a)); up, out = np.cos(a), np.sin(a); pts = [base + (out * o * k, (u * (.35 + .65 * up)) * k, -b * k) for o, u, b in ((0, 0, 0), (.16, .10, .20), (.40, .30, .40), (.62, .56, .50), (.72, .80, .44))]
        L.append(S(.05, line([tuple(q) for q in pts], [.024, .056, .094, .086, .010]))); d = pts[4] - pts[3]; tip.append(cap(tuple(pts[3] + d * .25), tuple(pts[4] + d * .30), .074, .004))
    brush = U(*L); tips = U(*tip); ears = mirror(cut(cap((.050, y + .060, z - .02), (.082, y + .215, z - .045), .042, .005), ell((.068, y + .120, z + .008), (.021, .062, .022)), .008)); ruff = tufts([(np.sin(a) * .10, h * 1.02 + .085 * np.cos(a), s.F + .05) for a in np.linspace(-2.6, 2.6, 13)], .030, .085, lambda i: (np.sin(np.linspace(-2.6, 2.6, 13)[i]) * .5, -.3, -.6)); cheek = mirror(tufts([(.065, y - .03, z), (.062, y - .065, z - .01), (.068, y + .01, z - .02)], .026, .085, lambda i: (.6, -.25, -.6)))
    pelt = fur(S(.03, s.body(.055), s.headf(.010), ears, ruff, cheek), .010, 2.6); marks = lambda P: np.maximum.reduce([pelt(P) - .0045, np.minimum(np.abs(np.abs(P[:, 0]) - .030 - .35 * np.clip(P[:, 1] - y - .02, 0, 1)) - .006 + 9 * (P[:, 2] < z - .05), np.abs(np.abs(P[:, 0]) - .055 - .02 * np.sin(P[:, 2] * 24)) - .006 + 9 * (P[:, 1] < h * 1.02)), -(P[:, 1] - h * 1.02), (y - .035 - P[:, 1]) * (P[:, 2] > s.F + .16)])
    dark = lambda V: np.where(V[:, 1:2] < h * .42, A(.42, .40, .52), A(1, 1, 1)); T = 5200 + 1500 * tails
    return s, [Part('Linho', pelt, lo, hi, .0085, 11000, ALL, (1, 1, 1), paint=dark), Part('Linho', fur(brush, .024, 1.9), lo, hi, .0115, T, CAPE, (1, 1, 1)), Part('Osso', lambda P: tips(P) + .012 * noise(P, 7), lo, hi, .011, 700 * tails + 400, CAPE, (.16, .55, 1), True, paint=lambda V: np.clip(.6 + noise(V, 5)[:, None], .3, 1)), Part('Osso', marks, lo, hi, .007, 2600, ['Coluna', 'Quadril', 'Peito', 'Pescoco', 'Cabeca'], (.16, .55, 1), True),
        Part('Couro', s.nose(), lo, hi, .005, 160, 'Cabeca', (.10, .09, .10)), Part('Osso', s.teeth(3, .020), lo, hi, .004, 500, 'Cabeca', (1, .97, .9)), Part('Osso', s.claws(.022), lo, hi, .005, 600, PAWS, (.2, .2, .25)), Part('Osso', s.eyes(.0145), lo, hi, .004, 220, 'Cabeca', (1, .20, .16), True)]

def flames(points, r, l, lean=(0, .75, -.65)):
    """Labaredas em fila, para jubas e dorsos."""
    d = np.array(lean) / np.linalg.norm(lean); rnd = np.random.default_rng(5); q = []
    for p_ in points: k = rnd.uniform(.7, 1.25); w = np.array([rnd.uniform(-.25, .25), 0, 0]); p_ = np.array(p_); q.append(line([tuple(p_), tuple(p_ + (d + w) * l * k * .5), tuple(p_ + (d * 1.0 - w * .6) * l * k)], [r, r * .72, .004]))
    f = U(*q); return lambda P: f(P) + .010 * noise(P, 8)
pulse = lambda V: np.clip(.6 + noise(V, 5)[:, None], .25, 1)
def tint(parts, mats, k, glow=None):
    for q in parts:
        if q.glow and glow is not None and q.tris > 250: q.tint = glow
        elif q.mat in mats: q.tint = tuple(np.clip(np.array(q.tint) * k, 0, 1))
    return parts
def cao4():
    """Arauto dos Mortos: fogo azul no dorso, coroa de chifres e mandíbula maior."""
    s, p = cao(); x, y, z = s.hd; h = s.high; lo, hi = s.box_(); hi = (hi[0], hi[1] + .25, hi[2]); pts = [(0, h * 1.08, q) for q in np.linspace(s.F + .02, s.B - .05, 13)] + [(sx * .03, y - .02 + .05 * i, z - .10 - .05 * i) for i in range(3) for sx in (-1, 1)]
    horns = mirror(U(line([(.05, y + .08, z - .02), (.12, y + .18, z - .08), (.13, y + .30, z - .05)], [.024, .018, .002]), line([(.03, y + .09, z + .02), (.06, y + .19, z), (.05, y + .27, z + .03)], [.018, .013, .002])))
    return s, tint(p, ('Osso',), 1.08) + [Part('Osso', flames(pts, .040, .20), lo, hi, .0105, 5200, BACK + ['Cabeca'], (.06, .38, 1), True, paint=pulse), Part('Osso', horns, lo, hi, .007, 1200, 'Cabeca', (.30, .27, .30))]
def lobo4():
    """Lobo do Eclipse: pelo de noite, gelo no dorso e luas acesas no flanco."""
    s, p = lobo(); x, y, z = s.hd; h = s.high; lo, hi = s.box_(); hi = (hi[0], hi[1] + .15, hi[2]); ice = U(*[cap((sx * .05 * (i % 2), h * 1.05, q), (sx * (.05 + .10 * (i % 2)), h * 1.05 + .16 + .07 * np.sin(i * 1.9), q - .10), .034, .002) for i, q in enumerate(np.linspace(s.F - .02, s.B, 10)) for sx in (-1, 1)]); pelt = p[0].f
    moon = lambda P: np.maximum(pelt(P) - .006, np.minimum.reduce([np.maximum(np.hypot(P[:, 1] - cy, P[:, 2] - cz) - cr, cr * .82 - np.hypot(P[:, 1] - cy - cr * .28, P[:, 2] - cz - cr * .28)) for cy, cz, cr in ((h * .94, s.F - .05, .085), (h * .96, s.F - .28, .060), (h * .95, s.B + .02, .078))]))
    fang = mirror(cap((.034, y - .065, z + .205), (.030, y - .155, z + .215), .0105, .0012)); return s, tint(p, ('Cabelo',), .30, (.55, .80, 1)) + [Part('Osso', ice, lo, hi, .009, 3200, BACK, (.22, .55, .95), True, paint=lambda V: np.clip((V[:, 1:2] - h) * 5, .15, 1)), Part('Osso', moon, lo, hi, .008, 2600, ALL, (.55, .80, 1), True), Part('Osso', fang, lo, hi, .0045, 400, 'Cabeca', (.95, .92, .85))]
def salamandra4():
    """Mãe das Águas: cristas de jade e guelras em leque."""
    s, p = salamandra(); x, y, z = s.hd; h = s.high; lo, hi = s.box_(); hi = (hi[0], hi[1] + .1, hi[2]); jade = U(*[move(lambda P, k=k: np.maximum(np.abs(P[:, 0]) * .9 + np.abs(P[:, 2]) * .9 - .050 * k * np.clip((.24 * k - P[:, 1]) / (.12 * k), 0, 1), -P[:, 1] - .04) * .7, (sx * .055 * (i % 2), h * 1.12, q), rot(x=-22, z=-16 * sx * (i % 2))) for i, (q, k) in enumerate(zip(np.linspace(s.F + .02, s.B - .10, 9), (.7, .9, 1.1, 1.25, 1.3, 1.2, 1.05, .85, .65))) for sx in (-1, 1)])
    fan = mirror(U(*[line([(.115, y + .02 + .03 * i, z - .08), (.24, y + .10 + .075 * i, z - .13), (.33, y + .20 + .11 * i, z - .20)], [.017, .013, .004]) for i in range(4)])); web = mirror(lambda P: np.maximum.reduce([np.abs(P[:, 2] - (z - .08 - .5 * (P[:, 0] - .11))) - .006, .11 - P[:, 0], P[:, 0] - .31, P[:, 1] - (y + .10 + 1.55 * (P[:, 0] - .11)), (y - .01 + .75 * (P[:, 0] - .11)) - P[:, 1]]) * .7)
    return s, tint(p, ('PeleViva',), (.8, 1.35, 1.25), (.10, 1, .75)) + [Part('Osso', jade, lo, hi, .009, 4200, BACK + ['Capa1'], (.05, .75, .45), True, paint=lambda V: np.clip((V[:, 1:2] - h * .95) * 5, .12, 1)), Part('PeleViva', U(fan, web), lo, hi, .0065, 3600, 'Cabeca', (.95, .30, .35))]
def leoa4():
    """Rainha das Dunas: juba de raios de sol, coroa e braceletes."""
    s, p = leoa(); x, y, z = s.hd; h = s.high; lo, hi = s.box_(); lo = (-.52, -.02, lo[2]); hi = (.52, hi[1] + .12, hi[2]); rays = [(.115 * np.sin(a), y + .115 * np.cos(a) - .01, z - .09) for a in np.linspace(-2.75, 2.75, 19)]
    mane = U(*[cap(q, tuple(np.array(q) + np.array([np.sin(a) * (.24 + .05 * (i % 2)), np.cos(a) * (.24 + .05 * (i % 2)), -.13])), .034, .003) for i, (q, a) in enumerate(zip(rays, np.linspace(-2.75, 2.75, 19)))]); under = tufts([(.125 * np.sin(a), h * 1.05 + .13 * np.cos(a), s.F + .02) for a in np.linspace(-2.8, 2.8, 17)], .042, .17, lambda i: (np.sin(np.linspace(-2.8, 2.8, 17)[i]) * .8, np.cos(np.linspace(-2.8, 2.8, 17)[i]) * .6, -.6)); crown = U(*[cap((.075 * np.sin(a), y + .105 - .02 * abs(np.sin(a)), z + .03 + .05 * np.cos(a)), (.090 * np.sin(a), y + .185 + .035 * np.cos(a * 2), z + .02 + .055 * np.cos(a)), .013, .002) for a in np.linspace(-1.5, 1.5, 7)]); cuffs = mirror(U(*[move(torus((0, 0, 0), .070, .015), (q[2][0], .20, q[2][2] - .015)) for q in (s.fr, s.bk)]))
    return s, tint(p, (), 1, (1, .75, .15)) + [Part('Osso', mane, lo, hi, .009, 4200, 'Cabeca', (1, .50, .06), True, paint=lambda V: np.clip(1.25 - 3.2 * np.hypot(V[:, 0:1], V[:, 1:2] - y), .22, 1)), Part('Cabelo', fur(under, .01), lo, hi, .010, 3800, ['Pescoco', 'Peito'], (.55, .26, .10)), Part('Ouro', crown, lo, hi, .006, 1200, 'Cabeca', (1, .9, .75)), Part('Ouro', cuffs, lo, hi, .008, 1400, PAWS, (1, .9, .75))]
def urso4():
    """Montanha Viva: chifres de rocha e um vulcão no dorso."""
    s, p = urso(); x, y, z = s.hd; h = s.high; lo, hi = s.box_(); lo = (-.75, -.02, lo[2]); hi = (.75, hi[1] + .75, hi[2]); horns = mirror(line([(.10, y + .11, z - .02), (.27, y + .17, z - .02), (.38, y + .31, z + .10), (.34, y + .44, z + .22)], [.062, .055, .038, .004])); peak = cut(cap((0, h * 1.18, s.F - .30), (0, h * 1.78, s.F - .36), .34, .15), cap((0, h * 1.62, s.F - .35), (0, h * 2.0, s.F - .36), .06, .15), .02); rocks = U(*[move(facet(.135 + .01 * (i % 3)), (sx * (.20 + .03 * (i % 2)), h * 1.13 - .03 * i, s.F - .02 - .24 * i), rot(z=-30 * sx)) for i in range(4) for sx in (-1, 1)])
    lava = U(rough(ell((0, h * 1.70, s.F - .355), (.105, .05, .105)), .03, 8), *[line([(.10 * np.sin(a), h * 1.74, s.F - .36 + .10 * np.cos(a)), (.24 * np.sin(a + .2), h * 1.50, s.F - .34 + .24 * np.cos(a + .2)), (.35 * np.sin(a - .1), h * 1.26, s.F - .32 + .33 * np.cos(a - .1))], [.030, .036, .018]) for a in (.4, 1.9, 3.3, 4.7, 5.6)])
    return s, tint(p, ('Cabelo',), .55) + [Part('Basalto', rough(U(horns, peak, rocks), .025, 6), lo, hi, .0135, 6800, BACK + ['Cabeca'], (.80, .66, .62)), Part('Osso', lava, lo, hi, .0125, 3200, BACK, (1, .30, .04), True, paint=pulse), Part('Osso', flames([(0, h * 1.74, s.F - .36), (.05, h * 1.72, s.F - .33), (-.05, h * 1.72, s.F - .39)], .055, .24, (0, 1, -.1)), lo, hi, .012, 1200, 'Peito', (1, .45, .08), True)]

def stage(base, last, n, keep, blend):
    """Forma do meio: o corpo da primeira, parte dos enfeites da última e a cor a caminho."""
    def make():
        s, first = base(); s, full = last(); k = len(first); parts = []
        for a, b in zip(first, full[:k]): b.tint = tuple(np.array(a.tint) * (1 - blend) + np.array(b.tint) * blend); parts.append(b)
        for i, clip in keep.items():
            q = full[k + i]
            if clip: q.f = (lambda P, f=q.f, c=clip(s): np.maximum(f(P), c(P)))
            parts.append(q)
        return s, parts
    return make
low = lambda s: lambda P: np.minimum(P[:, 1] - s.high * 1.32, s.F + .10 - P[:, 2])            # sem o pico do vulcão
cao2, cao3 = stage(cao, cao4, 2, {1: None}, .35), stage(cao, cao4, 3, {1: None, 0: lambda s: lambda P: P[:, 2] - s.F + .10}, .7)
lobo2, lobo3 = stage(lobo, lobo4, 2, {2: None}, .35), stage(lobo, lobo4, 3, {2: None, 1: None}, .7)
salamandra2, salamandra3 = stage(salamandra, salamandra4, 2, {1: None}, .3), stage(salamandra, salamandra4, 3, {1: None, 0: lambda s: lambda P: (s.F + s.B) / 2 - P[:, 2]}, .7)
leoa2, leoa3 = stage(leoa, leoa4, 2, {1: None, 3: None}, .3), stage(leoa, leoa4, 3, {1: None, 2: None, 3: None}, .8)
urso2, urso3 = stage(urso, urso4, 2, {0: lambda s: lambda P: s.hd[2] - .16 - P[:, 2]}, .4), stage(urso, urso4, 3, {0: low, 1: low}, .8)

FERAS = {'FeraCao2': cao2, 'FeraCao3': cao3, 'FeraLobo2': lobo2, 'FeraLobo3': lobo3, 'FeraSalamandra2': salamandra2, 'FeraSalamandra3': salamandra3, 'FeraLeoa2': leoa2, 'FeraLeoa3': leoa3, 'FeraUrso2': urso2, 'FeraUrso3': urso3, 'FeraCao4': cao4, 'FeraLobo4': lobo4, 'FeraSalamandra4': salamandra4, 'FeraLeoa4': leoa4, 'FeraUrso4': urso4, 'FeraRaposa1': lambda: raposa(1), 'FeraRaposa2': lambda: raposa(3), 'FeraRaposa3': lambda: raposa(5), 'FeraRaposa4': lambda: raposa(7), 'FeraCao': cao, 'FeraLobo': lobo, 'FeraSalamandra': salamandra, 'FeraLeoa': leoa, 'FeraUrso': urso}
if __name__ == '__main__':
    m_['OUT'] = OUT_
    if pick == ['retratos']:
        sys.argv = ['x', os.path.join(OUT_, '..', 'Texturas')]; g = {'__name__': 'icones', '__file__': here + '/icones.py'}; exec(compile(open(here + '/icones.py').read(), 'icones', 'exec'), g); C = g['CELL']; path = sys.argv[1] + '/Poderes.png'; sheet = np.asarray(Image.open(path)).copy()
        kind = {'Neve': (0, 'Neve', 2.2, .7), 'Cabelo': (0, 'Cabelo', 2.6, .62), 'Pele': (0, None, 1, .55), 'PeleViva': (0, None, 1, .32), 'Couro': (0, 'Couro', 2, .4), 'Osso': (0, 'Osso', 1.5, .5), 'Linho': (4, 'Linho', 2, .9), 'Bronze': (1, 'Bronze', 1, .35), 'Ouro': (1, 'Ouro', 1, .3), 'Basalto': (0, 'Pedra', 1, .8), 'Escama': (0, 'Escama', 1.6, .4)}
        back = [(.03, .08, .20), (.10, .11, .13), (.02, .17, .11), (.24, .15, .05), (.26, .06, .02), (.14, .05, .20), (.05, .06, .16), (.07, .05, .22)]
        mean = lambda n: ((np.asarray(Image.open(f'{sys.argv[1]}/{n}_cor.jpg').convert('RGB'), float) / 255) ** 2.2).mean((0, 1))
        def portrait(s, parts, size):
            c = np.array([0, s.hd[1] - .035, s.hd[2] - .03], np.float32); out = []
            if size > .7: c = np.array([0, .74, -.32], np.float32)
            for q in parts:
                k, name, rep, ro = kind[q.mat]; t = np.clip(np.array(q.tint) * (1 if q.glow else mean(q.mat) * 1.7), 0, 1) ** (1 / 2.2); out.append(((lambda P, f=q.f: f(P * size + c) / size), (tuple(t), 2) if q.glow else (tuple(t), k, name, rep, ro)))
            return g['draw'](out, (4, -24 if size > .7 else -38, 0), 1.0)
        jobs = [(f(), z) for f, z in ((cao, .37), (lobo, .40), (salamandra, .36), (leoa, .36), (urso, .46))]; jobs.append((None, 0)); jobs += [(raposa(1), .34), (raposa(7), .72)]
        for i, (made, size) in enumerate(jobs):
            if made is None:   # dragonete, com as peças do dragão
                got = []; g2 = {'__name__': 'modelos'}; exec(compile(src[:src.index('FLOORS = ')], 'modelos', 'exec'), g2); g2['save'] = lambda n, parts, b=False: got.extend(parts); g2['dragon'](); d = type('D', (), {'hd': (0, 1.86, 1.10)})(); img = portrait(d, got, .56)
            else: img = portrait(made[0], made[1], size)
            y, x = np.mgrid[-1:1:C * 1j, -1:1:C * 1j]; b = np.array(back[i]) * (1.6 * np.clip(1.15 - np.hypot(x, y), 0, 1) ** 1.3)[..., None] + .012; b = np.clip(b, 0, 1) ** (1 / 2.2); a = img[..., 3:] / 255.
            sheet[3 * C:, i * C:(i + 1) * C] = np.dstack([(img[..., :3] / 255. * a + b * (1 - a)) * 255, np.full((C, C), 255)]).clip(0, 255).astype(np.uint8)
        Image.fromarray(sheet).save(path); print('retratos')
        # Folha das transformações: uma fera por linha, uma forma por coluna, corpo inteiro.
        got = []; g2 = {'__name__': 'modelos'}; exec(compile(src[:src.index('FLOORS = ')], 'modelos', 'exec'), g2); g2['save'] = lambda n, parts, b=False: got.extend(parts) if n in ('Dragao', 'AsaDragao') and n == 'Dragao' else None; g2['dragon']()
        rows = [[FERAS[f'Fera{n}{k}'] for k in ('', 2, 3, 4)] for n in ('Cao', 'Lobo', 'Salamandra', 'Leoa', 'Urso')] + [[None] * 4, [FERAS[f'FeraRaposa{k}'] for k in (1, 2, 3, 4)]]; Z = 224; out = np.zeros((7 * Z, 4 * Z, 4), np.uint8)
        scales = [A(.62, .50, .85), A(.50, .66, 1), A(.90, .45, 1.2), A(1.35, .85, .45)]
        for i, row in enumerate(rows):
            size, c = ((.74, (0, .62, -.06)), (.80, (0, .60, -.08)), (.78, (0, .30, -.22)), (.88, (0, .60, -.14)), (1.06, (0, .92, -.02)), (1.95, (0, 1.20, -.4)), (.84, (0, .74, -.32)))[i]; c = np.array(c, np.float32)
            for j, f in enumerate(row):
                parts = got if f is None else f()[1]; todo = []
                for q in parts:
                    k, name, rep, ro = kind[q.mat]; t = np.array(q.tint) * (1 if q.glow else np.clip(mean(q.mat) * (.6 if q.mat == 'Cabelo' else 1.25), 0, .7))
                    if f is None: t = t * scales[j] * 3.2
                    t = np.clip(t, 0, 1) ** (1 / 2.2); todo.append(((lambda P, f=q.f, l=q.lo, h_=q.hi, thin=.006 * (i == 2 and q.glow): np.maximum(f(P * size + c) + thin, np.maximum(l - P * size - c, P * size + c - h_).max(-1)) / size), (tuple(t), 2) if q.glow else (tuple(t), k, name, rep, ro)))
                img = np.asarray(Image.fromarray(g['draw'](todo, (10, -48, 0), 1.0)).resize((Z, Z), Image.LANCZOS)); y, x = np.mgrid[-1:1:Z * 1j, -1:1:Z * 1j]; b = np.array(back[i if i < 6 else 6]) * ((.8 + .55 * j) * np.clip(1.15 - np.hypot(x, y), 0, 1) ** 1.3)[..., None] + .012; b = np.clip(b, 0, 1) ** (1 / 2.2); a = img[..., 3:] / 255.
                out[i * Z:(i + 1) * Z, j * Z:(j + 1) * Z] = np.dstack([(img[..., :3] / 255. * a + b * (1 - a)) * 255, np.full((Z, Z), 255)]).clip(0, 255).astype(np.uint8)
            print(i, flush=True)
        Image.fromarray(out).save(sys.argv[1] + '/Feras.png'); sys.exit()
    for n, f in FERAS.items():
        if pick and n not in pick: continue
        m_['save_raw'](n, f()[1], True)
