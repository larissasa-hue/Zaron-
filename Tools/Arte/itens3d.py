"""Faz os modelos dos equipamentos (Item00 a Item38) com as mesmas formas das imagens da mochila (icones.py).
Uso, na raiz do projeto: python3 Tools/Arte/itens3d.py Assets/Zaron/Resources/Zaron/Modelos [números]
A ordem é a do Catalog: armas, armaduras, roupas, artefatos e lendários. As armas têm a origem no osso da mão."""
import os, sys, numpy as np
from multiprocessing import Pool
from PIL import Image
here = os.path.dirname(os.path.abspath(__file__)); OUT = sys.argv[1]; TEXTURES = os.path.join(OUT, '..', 'Texturas'); pick = [int(x) for x in sys.argv[2:]]
sys.argv = sys.argv[:2]; m_, i_ = {'__name__': 'modelos'}, {'__name__': 'icones', '__file__': here + '/icones.py'}
src = open(here + '/modelos.py').read(); exec(compile(src[:src.index('LO, HI = ')], 'modelos', 'exec'), m_); exec(compile(open(here + '/icones.py').read(), 'icones', 'exec'), i_)
m_['ONLY'] = []; Part, save_raw, WR, HA, A = m_['Part'], m_['save_raw'], m_['WR'], m_['HA'], m_['A']
MEAN = {}
def look(material):
    """Troca o material da imagem por uma textura do jogo com tinta por vértice."""
    c, kind, name = i_['full'](material)[:3]; c = np.array(c, float) ** 2.2
    if kind in (2, 3, 5): return 'Osso', tuple(np.clip(c * (1.0 if kind == 2 else .55) + .004, 0, 1)), kind != 3
    name = 'Linho' if kind == 4 else name or 'Aco'
    if name not in MEAN: MEAN[name] = ((np.asarray(Image.open(f'{TEXTURES}/{name}_cor.jpg').convert('RGB'), float) / 255) ** 2.2).mean((0, 1))
    return name, tuple(np.clip(c / MEAN[name] * (1.0 if kind == 1 else 1.15), .02, 1)), False
# Tamanho e altura do punho de cada arma, nas medidas da imagem.
HOLD = {0: (.66, -.72), 1: (.56, -.52), 2: (.64, -.72), 3: (.64, -.72), 4: (.64, -.62), 5: (.82, -.32), 6: (.84, -.12), 7: (.92, -.12), 28: (.70, -.62), 29: (.68, -.72), 30: (.66, -.72), 37: (.86, -.32)}
ox, oy = HA[0] - WR[0], HA[1] + .028 - WR[1]
def make(n):
    todo = i_['weapons'] + i_['armors'] + i_['cloths'] + i_['relics'] + i_['legends']; parts = todo[n] if n >= 0 else i_['rest'][0]; out = []; hand = n in HOLD
    if n < 0: v = i_['vial'](.48); parts = [(i_['both'](v, i_['half']((0, 1, 0), .16)), parts[0][1]), (i_['both'](v, i_['half']((0, -1, 0), -.17)), parts[1][1])] + parts[2:]
    if n == 26: parts = [(i_['grow'](f, .012 * i), m) for i, (f, m) in enumerate(parts[:4])]   # sem as veias: são finas demais para virar malha
    s, grip = HOLD[n] if hand else (.17 if n < 0 else .46 if n < 22 or 31 <= n < 35 else .27, 0)
    ax = np.arange(-1.3, 1.31, .045); G = np.stack(np.meshgrid(ax, ax, ax, indexing='ij'), -1).reshape(-1, 3).astype(np.float32)
    for f, material in parts:
        near = G[f(G) < .05]
        if not len(near): continue
        lo, hi = near.min(0) - .05, near.max(0) + .05; size = float((hi - lo).max()); h = float(np.clip(size / 120, .008, .016)); name, tint, light = look(material)
        if hand:   # a lâmina aponta para a frente e o fio fica para cima
            g = lambda P, f=f: f(np.stack([-(P[:, 1] - oy), (P[:, 2] - .01) + grip * s, -(P[:, 0] - ox)], -1) / s) * s
            a, b = np.array([ox - hi[2] * s, oy - hi[0] * s, (lo[1] - grip) * s + .01]), np.array([ox - lo[2] * s, oy - lo[0] * s, (hi[1] - grip) * s + .01])
        else: g = lambda P, f=f: f(P / s) * s; a, b = lo * s, hi * s
        solid = np.clip((np.sort(hi - lo)[1:].prod()) * 900, 220, 2600); out.append(Part(name, g, a, b, h * s, solid, tint=tint, glow=light))
    save_raw('Frasco' if n < 0 else 'Item%02d' % n, out)

if __name__ == '__main__':
    with Pool(2) as pool: list(pool.imap_unordered(make, pick or list(range(-1, 39))))
