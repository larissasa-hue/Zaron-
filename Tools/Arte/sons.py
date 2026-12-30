"""Sons e músicas do ZARON, feitos do zero por síntese. Precisa de numpy, scipy e ffmpeg.
Uso: python3 Tools/Arte/sons.py Assets/Zaron/Resources/Zaron/Sons [nomes...]"""
import numpy as np, subprocess, sys
from scipy.signal import butter, sosfilt, fftconvolve
SR = 44100; OUT = sys.argv[1]; ONLY = sys.argv[2:]; r = np.random.default_rng(8)
T = lambda s: np.arange(int(s * SR)) / SR
noise = lambda s: r.standard_normal(int(s * SR))
def filt(x, f, kind, o=2): return sosfilt(butter(o, np.array(f) / (SR / 2), kind, output='sos'), x, axis=0)
lp = lambda x, f, o=2: filt(x, f, 'low', o); hp = lambda x, f: filt(x, f, 'high'); bp = lambda x, a, b: filt(x, [a, b], 'band')
def env(n, a, d, h=0): t = np.arange(n) / SR; return np.clip(t / max(a, 1e-4), 0, 1) * np.exp(-np.clip(t - a - h, 0, None) * d)
def sweep(f): return np.sin(2 * np.pi * np.cumsum(f) / SR)
def saw(f): return 2 * np.mod(np.cumsum(f) / SR, 1) - 1
def mix(*l): n = max(int(a * SR) + len(x) for a, x in l); o = np.zeros(n); [o.__setitem__(slice(int(a * SR), int(a * SR) + len(x)), o[int(a * SR):int(a * SR) + len(x)] + x) for a, x in l]; return o
def fit(x, L): n = int(L * SR); return np.pad(x, (0, max(0, n - len(x))))[:n]
def room(x, L=.6, g=.25, f=4000): ir = lp(noise(L), f) * np.exp(-T(L) * 6.9 / L); w = fftconvolve(x, ir); w *= g * np.abs(x).max() / (np.abs(w).max() + 1e-9); w[:len(x)] += x; return w
def save(name, x, peak=.85, q=4):
    if ONLY and name not in ONLY: return
    x = np.asarray(x, float); x = x / np.abs(x).max() * peak; ch = 1 if x.ndim == 1 else 2
    if ch == 1: k = min(len(x), 300); x[-k:] *= np.linspace(1, 0, k)
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-f', 's16le', '-ar', str(SR), '-ac', str(ch), '-i', '-', '-c:a', 'libvorbis', '-q:a', str(q), f'{OUT}/{name}.ogg'], input=(x * 32767).astype('<i2').tobytes(), check=True); print(name, round(len(x) / SR, 1))
def metal(f, L, d=7): t = T(L); return sum(g * np.sin(2 * np.pi * f * m * t + r.random() * 6) * np.exp(-t * d * (1 + .25 * i)) for i, (m, g) in enumerate(((1, 1), (1.51, .7), (2.27, .8), (3.16, .6), (4.43, .5), (5.87, .35), (7.6, .25))))
def whoosh(L, a, b): t = T(L); e = np.sin(np.pi * np.clip(t / L, 0, 1)) ** 2; x = noise(L); return (lp(x, b) - lp(x, a)) * e
def boom(L=1.2, f=55): t = T(L); return sweep(f + 90 * np.exp(-t * 26)) * np.exp(-t * 4.2) * 1.4 + lp(noise(L), 1400) * np.exp(-t * 7) + lp(noise(L), 300) * np.exp(-t * 3)
def voice(L, f0, f1, form, rough=.3, breath=.3, wob=5, a=.05, d=4, hold=None):
    """Garganta: dente de serra tremido passando por formantes."""
    t = T(L); u = t / L; f = f0 + (f1 - f0) * u + f0 * .04 * np.sin(2 * np.pi * wob * t); jit = lp(r.standard_normal(len(t)), 60) * 6; g = saw(f * (1 + rough * .10 * jit)) * (1 - rough * .5 + rough * .5 * np.sign(np.sin(2 * np.pi * np.cumsum(f) / SR * .5))); g = g + breath * r.standard_normal(len(t)) * .5
    x = sum(k * bp(g, c * .86, c * 1.16) for c, k in form) + .25 * lp(g, form[0][0]); return x * env(len(t), a, d, L * .45 if hold is None else hold) * np.clip((L - t) / .08, 0, 1)
OO = ((330, 1), (800, .7), (2300, .2)); AH = ((650, 1), (1080, .8), (2500, .35)); EH = ((480, 1), (1750, .6), (2500, .3)); BIG = ((190, 1), (430, .9), (900, .45), (2100, .2))

# ---------- combate ----------
def combat():
    for i in range(3): save(f'golpe{i + 1}', mix((0, whoosh(.24 + .03 * i, 500 + 90 * i, 3400 - 400 * i)), (.05, .10 * metal(1700 + 260 * i, .2, 18))), .6)
    for i in range(3): L = .30; t = T(L); save(f'acerto{i + 1}', mix((0, sweep(150 - 40 * i + 120 * np.exp(-t * 40)) * np.exp(-t * 20)), (0, bp(noise(.09), 500, 3200) * env(int(.09 * SR), .001, 45) * 1.6), (.02, lp(noise(.22), 900 + 200 * i) * env(int(.22 * SR), .01, 18) * (1 + np.sin(T(.22) * 260)) * .7)), .8)
    save('critico', room(mix((0, boom(.5, 70) * .8), (0, metal(900, .5, 9) * .35), (0, bp(noise(.12), 900, 5200) * env(int(.12 * SR), .001, 34) * 2)), .5, .3))
    save('raio', room(mix((0, hp(noise(.35), 1500) * env(int(.35 * SR), .001, 13) * (r.random(int(.35 * SR)) > .5)), (0, saw(np.linspace(900, 120, int(.25 * SR))) * env(int(.25 * SR), .002, 16) * .6)), .4, .3), .6)
    t = T(.7); save('fogo', lp(noise(.7), 1300) * env(len(t), .06, 5) * (1 + .5 * lp(noise(.7), 30) * 8) + lp(noise(.7), 260) * env(len(t), .03, 5) * 2, .75)
    save('explosao', room(np.tanh(boom(1.5, 48) * 1.6), 1.3, .35, 2200), .95)
    save('luz', room(sum(np.sin(2 * np.pi * f * T(.9)) * env(int(.9 * SR), .01 + .03 * i, 5) for i, f in enumerate((880, 1318, 1760, 2637))) + .15 * whoosh(.9, 2500, 9000), .9, .5), .55)
    save('gelo', room(sum(fit(mix((d, metal(2300 + 900 * r.random(), .8 - d, 10))), .8) for d in np.linspace(0, .28, 8)) * .4 + whoosh(.8, 1200, 7000) * .6, .7, .4), .6)
    save('fantasma', room(voice(.9, 420, 250, OO, .1, 1.2, 7, .12, 3), 1.2, .7), .55)
    save('impacto', room(np.tanh(mix((0, boom(.9, 42) * 1.8), (.02, lp(noise(.7), 700) * env(int(.7 * SR), .003, 8) * 1.4))), .9, .3, 1600), .95)
    save('esquiva', whoosh(.32, 250, 1900), .5); save('bater_asas', mix((0, whoosh(.42, 60, 700) * 2), (.42, whoosh(.36, 60, 600))), .7)
    for i in range(2): save(f'passo{i + 1}', mix((0, lp(noise(.10), 700 + 250 * i) * env(int(.10 * SR), .002, 48)), (.035, hp(noise(.06), 2400) * env(int(.06 * SR), .003, 60) * .10)), .4)
    save('sopro', lp(noise(1.7), 900) * env(int(1.7 * SR), .25, 2.2, .6) * (1 + .6 * lp(noise(1.7), 14) * 14) + bp(noise(1.7), 900, 3000) * env(int(1.7 * SR), .3, 2.6, .5) * .4, .8)

    save('queda_item', mix((0, metal(1450, .35, 12) * .6), (.05, metal(1900, .25, 18) * .4)), .5); save('queda_rara', room(mix((0, metal(1760, .9, 5)), (.09, metal(2349, 1.1, 4) * .9), (.18, metal(2960, 1.2, 4) * .7)), 1.0, .4), .7)
    save('queda_lendaria', room(mix((0, boom(.9, 60) * .7), (.02, metal(1174, 1.8, 2.4)), (.16, metal(1760, 1.8, 2.2) * .9), (.32, metal(2349, 2.0, 2) * .8), (.50, metal(3520, 1.8, 2.4) * .5)), 1.8, .5), .9)
    save('despedacar', room(mix(*[(.03 * i + .02 * r.random(), bp(noise(.07), 500 + 260 * i, 2600 + 300 * i) * env(int(.07 * SR), .001, 60)) for i in range(7)], (0, lp(noise(.25), 700) * env(int(.25 * SR), .002, 16) * 1.5)), .4, .25), .8)
    save('contagem', room(mix(*[(.55 * i, metal(392, 1.2, 5)) for i in range(4)], *[(.55 * i, .5 * boom(.4, 60)) for i in range(4)], (2.2, metal(196, 2.6, 1.6) * 1.5)), 2.0, .45), .85)

# ---------- criaturas e pessoas ----------
def voices():
    for i in range(3): save(f'oco{i + 1}', room(voice(.75 + .12 * i, 135 - 14 * i, 88, ((420 + 70 * i, 1), (980, .6), (2100, .3)), .9, .8, 9, .08, 3.4), .7, .35), .6)
    save('oco_ataque', voice(.45, 170, 240, AH, 1, .7, 14, .03, 6), .7); save('oco_morte', room(voice(1.1, 190, 60, AH, 1, .9, 8, .03, 2.4), .8, .4), .7)
    for i in range(2): save(f'bruto{i + 1}', room(voice(1.0, 74 - 10 * i, 52, BIG, .9, .5, 6, .10, 2.6), .7, .3, 2200), .8)
    save('bruto_ataque', room(voice(.8, 68, 105, BIG, 1, .5, 11, .06, 4), .6, .3, 2500), .85); save('bruto_morte', room(voice(1.6, 90, 36, BIG, 1, .7, 6, .04, 1.7), 1, .4, 2200), .85)
    save('chefe', room(np.tanh(mix((0, voice(2.4, 62, 44, BIG, 1, .6, 5, .20, 1.2)), (.08, voice(2.2, 93, 66, AH, .8, .8, 6, .25, 1.4) * .5)) * 3), 2.0, .5, 2400), .95)
    save('dragao', room(np.tanh(mix((0, voice(2.9, 70, 46, BIG, 1, .7, 7, .15, 1.0, 1.5)), (0, voice(2.6, 210, 120, AH, 1, 1.0, 13, .18, 1.2, 1.3) * .8), (.1, hp(voice(2.2, 640, 330, EH, 1, 1.2, 17, .2, 1.6, 1.1), 700) * .35)) * 4), 2.2, .5, 3200), .97)
    save('dragao_ataque', room(np.tanh(mix((0, voice(1.0, 88, 60, BIG, 1, .8, 10, .05, 3)), (0, voice(.9, 260, 150, AH, 1, 1, 15, .04, 3.4) * .7)) * 3), .9, .35), .9)
    save('dragao_choro', room(voice(2.4, 300, 170, OO, .15, .5, 4.5, .3, 1.4) + .5 * voice(2.4, 150, 86, OO, .2, .3, 4, .3, 1.4), 2.4, .7), .7)
    for n, f, form in (('m', 128, AH), ('f', 232, ((760, 1), (1250, .8), (2850, .35)))):
        save('ferido_' + n, voice(.32, f * 1.25, f * .85, form, .35, .35, 6, .01, 9), .7); save('esforco_' + n, voice(.24, f * 1.1, f * 1.3, form, .4, .4, 6, .01, 12), .55); save('morte_' + n, room(voice(1.3, f * 1.3, f * .6, form, .4, .6, 5, .02, 2.2), 1, .35), .75)
        base = {'m': 104, 'f': 205}[n]
        for i in range(4): save(f'fala_{n}{i + 1}', voice(.13 + .03 * (i % 2), base * (1 + .10 * i), base * (1.12 - .07 * i), (OO, AH, EH, ((400, 1), (1300, .7), (2400, .3)))[i], .10, .10, 5, .015, 8, .06), .5)
    for i in range(3): save(f'fala_g{i + 1}', room(voice(.24, 66 + 6 * i, 56, BIG if i % 2 else ((300, 1), (620, .8), (1700, .3)), .7, .3, 5, .02, 6, .10), .5, .35, 2500), .7)

# ---------- objetos, cidade e tela ----------
def objects():
    save('moeda', mix((0, metal(2900, .30, 15) * .7), (.06, metal(3500, .34, 13) * .6), (.13, metal(3150, .30, 15) * .4)), .45)
    save('frasco', mix(*[(.09 * i, sweep(260 + 60 * i + 260 * np.linspace(0, 1, int(.075 * SR))) * np.hanning(int(.075 * SR))) for i in range(5)], (.5, metal(3300, .25, 20) * .2)), .6)
    save('material', mix((0, lp(noise(.10), 1500) * env(int(.10 * SR), .003, 40)), (.05, metal(620, .22, 24) * .35)), .55); save('flor', room(mix(*[(.05 * i, np.sin(2 * np.pi * f * T(.35)) * env(int(.35 * SR), .004, 12)) for i, f in enumerate((1046, 1318, 1568))]), .5, .4), .4)
    save('estilhaco', room(mix(*[(.045 * i, metal(f, .5, 11) * .5) for i, f in enumerate((1568, 2093, 2637, 3136))]), .8, .5), .45); save('lagrima', room(mix(*[(.14 * i, np.sin(2 * np.pi * f * T(1.4)) * env(int(1.4 * SR), .01, 3.2)) for i, f in enumerate((587, 880, 1174, 1760))]), 2.0, .7), .6)
    save('item', room(mix((0, metal(740, .5, 9) * .6), (.03, whoosh(.25, 1000, 6000) * .5)), .5, .3), .55); save('equipar', mix((0, metal(480, .3, 20)), (.09, metal(690, .35, 15)), (0, lp(noise(.15), 2000) * env(int(.15 * SR), .004, 25))), .5)
    save('clique', mix((0, bp(noise(.03), 900, 3500) * env(int(.03 * SR), .001, 160)), (0, np.sin(2 * np.pi * 330 * T(.05)) * env(int(.05 * SR), .001, 80) * .6)), .35); save('pagina', whoosh(.26, 1500, 7500) * (1 + .6 * np.sign(lp(noise(.26), 40))), .35)
    save('portal', room(sweep(np.linspace(110, 520, int(1.4 * SR)) + 22 * np.sin(T(1.4) * 50)) * np.hanning(int(1.4 * SR)) + .7 * whoosh(1.4, 400, 5000), 1.5, .6), .65)
    ch = lambda fs, L, d: sum(np.sin(2 * np.pi * f * T(L)) * env(int(L * SR), .02, d) + .3 * np.sin(4 * np.pi * f * T(L)) * env(int(L * SR), .02, d * 1.6) for f in fs)
    save('nivel', room(mix((0, ch((293.7, 440), 1.0, 3)), (.16, ch((349.2, 523.3), 1.0, 3)), (.32, ch((440, 587.3, 880), 2.0, 1.8))), 1.6, .5), .7); save('missao', room(mix((0, ch((392, 587.3), .8, 4)), (.18, ch((587.3, 784), 1.4, 2.5))), 1.2, .5), .55)
    save('forja', room(mix((0, metal(1250, .9, 6)), (0, boom(.2, 90) * .8), (.42, metal(1310, .9, 6) * .9), (.42, boom(.2, 90) * .7)), .8, .3), .7); save('ritual', room(ch((73.4, 110, 146.8), 3.0, .9) + .35 * voice(3.0, 110, 108, OO, .1, .4, 4, .6, .6, 1.4) * 4, 2.0, .6), .75)
    save('bau', room(mix((0, voice(.5, 160, 260, ((700, 1), (1500, .8)), 1, .2, 30, .05, 4) * .5), (.42, metal(900, .5, 9) * .4), (.42, boom(.25, 80) * .5)), .5, .3), .6); save('troca', mix((0, metal(2600, .3, 15) * .6), (.11, metal(3300, .3, 13) * .7), (.2, lp(noise(.12), 1800) * env(int(.12 * SR), .003, 30))), .5)
    save('sino', room(sum(g * np.sin(2 * np.pi * 98 * m * T(4)) * np.exp(-T(4) * d) for m, g, d in ((.5, .6, .6), (1, 1, .8), (1.19, .7, 1.1), (1.5, .5, 1.4), (2, .6, 1.8), (2.74, .35, 2.6), (4.1, .18, 4))), 2.0, .4), .85)
    save('carroca', room(sum(fit(mix((d, lp(noise(.12), 900) * env(int(.12 * SR), .003, 32))), 2.3) for d in np.arange(0, 2, .21)) + .4 * bp(noise(2.3), 150, 600) * np.hanning(int(2.3 * SR)), .4, .2), .6)

# ---------- músicas em laço ----------
def loop(L, layers):
    """Soma as camadas dando a volta no fim, para o laço não ter emenda."""
    n = int(L * SR); o = np.zeros((n, 2))
    for at, x, g, p in layers:
        a = int(at * SR) % n; q = np.arange(len(x)) + a; q %= n
        np.add.at(o[:, 0], q, x * g * np.sqrt(1 - p)); np.add.at(o[:, 1], q, x * g * np.sqrt(p))
    wet = np.zeros_like(o)
    for c in (0, 1): ir = lp(noise(2.2), 3200) * np.exp(-T(2.2) * 2.8); w = fftconvolve(np.concatenate([o[:, c], o[:, c]]), ir)[n:2 * n]; wet[:, c] = w
    return np.tanh((o / np.abs(o).max() + .42 * wet / np.abs(wet).max()) * 1.15)
def pad(f, L, bright=900, choir=False):
    t = T(L); e = np.clip(t / (L * .3), 0, 1) * np.clip((L - t) / (L * .35), 0, 1); x = sum(saw(np.full(len(t), f * (1 + d)) * (1 + .002 * np.sin(2 * np.pi * (4.5 + i) * t))) for i, d in enumerate((-.004, 0, .005)))
    return e * (sum(k * bp(x, c * .88, c * 1.13) for c, k in OO) * 1.6 if choir else lp(x, bright))
def pluck(f, L=2.2, d=2.4): t = T(L); return sum(np.sin(2 * np.pi * f * k * t) * np.exp(-t * d * (.6 + .5 * k)) / k ** 1.3 for k in range(1, 7))
def flute(f, L): t = T(L); return (np.sin(2 * np.pi * f * t + .35 * np.sin(2 * np.pi * 5 * t) * np.clip(t - .3, 0, 1)) + .25 * np.sin(4 * np.pi * f * t) + .05 * bp(noise(L), f, f * 3 if f * 3 < 9000 else 9000)) * np.clip(t / .12, 0, 1) * np.clip((L - t) / .25, 0, 1)
def drum(f=62, L=.9, s=1): t = T(L); return sweep(f + 70 * np.exp(-t * 24)) * np.exp(-t * 6) + lp(noise(L), 1500) * np.exp(-t * 38) * .5 * s
def bell(f, L=4): t = T(L); return sum(g * np.sin(2 * np.pi * f * m * t) * np.exp(-t * d) for m, g, d in ((.5, .4, .7), (1, 1, 1), (1.19, .5, 1.5), (2, .4, 2.4), (2.74, .2, 3.4)))
N = lambda k: 146.83 * 2 ** (k / 12) # 0 = ré
def music():
    # Cidade: alaúde calmo e flauta em ré menor.
    L = []; ch = [(0, 3, 7), (-4, 0, 3), (-2, 2, 5), (-5, 2, 7), (0, 3, 7), (5, 8, 12), (-4, 0, 3), (-5, -1, 2)]; mel = [12, 15, 14, 10, 8, 7, 10, 12, 14, 15, 17, 15, 12, 10, 8, 7]
    for i, c in enumerate(ch):
        [L.append((i * 4, pad(N(k - 12), 5.5, 500), .10, .3 + .2 * j)) for j, k in enumerate(c)]
        for j, k in enumerate((0, 1, 2, 1, 3, 2, 1, 2)): L.append((i * 4 + j * .5, pluck(N(c[k] if k < 3 else c[0] + 12)), .16, .35 + .3 * (j % 2)))
        for j in range(2): L.append((i * 4 + j * 2 + (.5 if i % 2 else 0), flute(N(mel[i * 2 + j]), 1.7), .10, .6))
    save('musica_cidade', loop(32, L), .7, 3)
    # Neve: sinos e coro.
    L = []; ch = [(0, 7, 15), (-4, 3, 12), (3, 10, 19), (-2, 5, 14)] * 2
    for i, c in enumerate(ch): [L.append((i * 4, pad(N(k - 12), 5.8, 700, j == 1), .16, .25 + .25 * j)) for j, k in enumerate(c)]; [L.append((i * 4 + d, bell(N(c[j % 3] + 24), 3.5), .06, .2 + .2 * j)) for j, d in enumerate((0, 1.5, 2.25, 3))]
    save('musica_neve', loop(32, L), .65, 3)
    # Reino dos dragões: marcha lenta, metais e tambores.
    L = []; ch = [(0, 7, 12), (0, 7, 15), (-4, 3, 8), (-2, 5, 10), (0, 7, 12), (3, 10, 15), (-5, 2, 7), (-5, -1, 7)]; mel = [(0, 1.5), (3, .5), (7, 2), (8, 1.5), (7, .5), (3, 2), (2, 1.5), (3, .5), (5, 2), (7, 1.5), (5, .5), (2, 2)]
    for i, c in enumerate(ch): [L.append((i * 4, pad(N(k - 24 if j == 0 else k - 12), 5, 800), .17, .3 + .2 * j)) for j, k in enumerate(c)]; [L.append((i * 4 + d, drum(52 if d in (0, 2) else 84), g, .5)) for d, g in ((0, .55), (1.5, .25), (2, .45), (3, .25), (3.5, .30))]
    at = 0
    for rep in range(2):
        for k, d in mel: L.append((at, pad(N(k + (0 if rep == 0 else 12)), d * 2 + .5, 1500), .15, .55)); at += d
    save('musica_reino', loop(32, L), .75, 3)
    # Campo: bordão, sinos longe e batida baixa.
    L = []; roots = [0, 0, 3, -2, 0, -4, -2, -5]; mel = [12, 15, 14, 7, 10, 8, 5, 7]
    for i, k in enumerate(roots):
        [L.append((i * 4, pad(N(k - 24 + m), 5.6, 600, m == 19), g, .3 + .1 * (m % 5))) for m, g in ((0, .28), (7, .14), (12, .11), (19, .13))]; L.append((i * 4, bell(N(mel[i]), 5), .10, .3 if i % 2 else .7)); L.append((i * 4 + 2.5, bell(N(mel[(i * 3) % 8] + 12), 3), .04, .5))
        [L.append((i * 4 + d, drum(50, 1.1, .3), g, .5)) for d, g in ((0, .35), (.5, .20), (2, .28))]
    save('musica_campo', loop(32, L), .7, 3)
    # Chefe: tambores rápidos, coro e cordas em ostinato.
    L = []; roots = [0, 0, -4, 1, 0, 3, -4, 1]
    for i, k in enumerate(roots):
        a = i * 3; [L.append((a, pad(N(k - 12 + m), 4, 900, m == 12), g, .3 + .1 * (m % 5))) for m, g in ((-12, .30), (0, .16), (7, .12), (12, .28))]
        for j in range(12): L.append((a + j * .25, lp(saw(np.full(int(.22 * SR), N(k - 12 + (0, 0, 7, 0, 3, 0, 7, 0, 8, 7, 3, 2)[j]))), 1300) * env(int(.22 * SR), .005, 14), .20, .35 + .3 * (j % 2)))
        for d, f, g in ((0, 48, .8), (.5, 60, .4), (.75, 60, .5), (1.25, 78, .4), (1.5, 48, .8), (2, 60, .5), (2.25, 78, .45), (2.5, 78, .5), (2.75, 90, .55)): L.append((a + d, drum(f), g, .4 + .2 * (f > 60)))
        if i % 2 == 0: L.append((a, bell(N(0), 4), .16, .5))
    save('musica_chefe', loop(24, L), .8, 3)
    # Ambientes.
    n = 16 * SR
    def wrap(x, k=SR * 2): y = x[k:].copy(); u = np.linspace(0, 1, k); y[-k:] = y[-k:] * np.sqrt(1 - u) + x[:k] * np.sqrt(u); return y
    def st(f): return np.stack([wrap(f()) for _ in (0, 1)], 1)
    slow = lambda f: np.interp(np.arange(n + SR * 2), np.linspace(0, n + SR * 2, f), r.random(f))
    save('amb_vento', st(lambda: bp(r.standard_normal(n + SR * 2), 180, 700) * (.25 + slow(18) ** 2) + .15 * bp(r.standard_normal(n + SR * 2), 900, 1400) * slow(24) ** 3), .5, 2)
    def frogs():
        x = lp(r.standard_normal(n + SR * 2), 500) * .06
        for _ in range(26): L_ = .10 + .12 * r.random(); f = 170 + 380 * r.random(); y = sweep(np.full(int(L_ * SR), f)) * np.hanning(int(L_ * SR)) * np.sign(np.sin(T(L_) * 2 * np.pi * 32)) * r.random(); a = r.integers(0, n); x[a:a + len(y)] += lp(y, 1500) * .3
        for _ in range(40): y = np.sin(2 * np.pi * 4300 * T(.05)) * np.hanning(len(T(.05))) * .05; a = r.integers(0, n); x[a:a + len(y)] += y
        return x
    save('amb_brejo', st(frogs), .5, 2); save('amb_fogo', st(lambda: lp(r.standard_normal(n + SR * 2), 160) * (.5 + slow(30)) + (r.random(n + SR * 2) > .9997) * r.standard_normal(n + SR * 2) * 1.2), .5, 2)
def beasts():
    # Uivo: sobe, segura e cai, com um segundo lobo longe.
    def howl(f, L): t = T(L); u = t / L; c = np.interp(u, [0, .18, .62, 1], [f * .62, f, f * .97, f * .70]) * (1 + .010 * np.sin(2 * np.pi * 5.2 * t)); return (np.sin(2 * np.pi * np.cumsum(c) / SR) + .42 * np.sin(4 * np.pi * np.cumsum(c) / SR) + .16 * np.sin(6 * np.pi * np.cumsum(c) / SR) + .10 * bp(noise(L), 500, 1500)) * np.interp(u, [0, .12, .7, 1], [0, 1, .8, 0])
    save('uivo', room(mix((0, howl(520, 2.2)), (.5, .25 * howl(640, 2.0))), 2.2, .7), .7)
    save('rosnado', room(np.tanh(voice(1.1, 78, 62, ((280, 1), (760, .7), (1500, .35)), 1, .8, 23, .10, 2.4, .5) * 2.4), .5, .25, 2600), .75)
    n = 20 * SR; t = np.arange(n + 2 * SR) / SR; low = sum(g * np.sin(2 * np.pi * f * t * (1 + .0006 * np.sin(2 * np.pi * .07 * t + i))) for i, (f, g) in enumerate(((36.7, 1), (55, .7), (73.4, .5), (77.8, .35), (110, .2))))
    choir = sum(np.sin(2 * np.pi * f * t + 2.5 * np.sin(2 * np.pi * (4.1 + .3 * i) * t) * .02 * f / 100) * np.clip(np.sin(2 * np.pi * t / 20 * (1 + i % 2) + i * 1.7), 0, 1) ** 2 for i, f in enumerate((146.8, 155.6, 220, 233.1, 293.7))); breath = lp(r.standard_normal(len(t)), 420) * (np.sin(2 * np.pi * t / 5) * .5 + .5) ** 3
    beat = np.zeros(len(t)); b = boom(1.4, 40)
    for k in range(10): beat[int(k * 2 * SR):int(k * 2 * SR) + len(b)] += b[:len(beat) - int(k * 2 * SR)] * (1 if k % 5 == 0 else .35)
    x = low * .5 + room(choir, 2.0, .8)[:len(t)] * .28 + breath * .7 + beat * .55; k = 2 * SR; y = x[k:].copy(); u = np.linspace(0, 1, k); y[-k:] = y[-k:] * np.sqrt(1 - u) + x[:k] * np.sqrt(u); save('musica_trevas', np.stack([y, np.roll(y, 700)], 1), .8, 3)
    save('mordida', mix((0, voice(.22, 170, 110, AH, 1, .8, 20, .01, 12) * .7), (.07, bp(noise(.05), 900, 4200) * env(int(.05 * SR), .001, 80) * 1.4), (.075, lp(noise(.12), 500) * env(int(.12 * SR), .001, 34) * 1.6)), .7)
    save('fera_feliz', room(mix((0, voice(.26, 420, 640, OO, .3, .4, 6, .02, 9)), (.30, voice(.34, 470, 380, OO, .3, .4, 6, .03, 7)), (.1, .35 * voice(.8, 58, 52, BIG, 1, .4, 22, .1, 2))), .5, .3), .6)
combat(); voices(); objects(); music(); beasts()
