import sys, re, os, pickle, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.dirname(__file__))
sys.stdout.reconfigure(encoding='utf-8')
import numpy as np
import emb as E
from veri import ILANLAR, PROFILLER, ciftler

CACHE = os.path.join(os.path.dirname(__file__), 'cache.pkl')
C = pickle.load(open(CACHE, 'rb')) if os.path.exists(CACHE) else {}
def vec(text, prefix):
    k = (prefix, text)
    if k not in C:
        e = E.tok.encode(prefix + text); ids = np.array([e.ids], dtype=np.int64); m = np.array([e.attention_mask], dtype=np.int64)
        feed = {'input_ids': ids, 'attention_mask': m}
        if 'token_type_ids' in E.names: feed['token_type_ids'] = np.zeros_like(ids)
        h = E.s.run(None, feed)[0][0]; v = (h * m[0][:, None]).sum(0) / m.sum(); C[k] = v / np.linalg.norm(v)
    return C[k]

Q0 = E.cfg['QueryPrefix']
Q_KONU = "Instruct: Given a research project announcement, retrieve student project descriptions about the same research topic\nQuery: "
Q_KONU_TR = "Instruct: Bir araştırma projesi ilanı verildiğinde, aynı araştırma konusundaki öğrenci projelerini bul\nQuery: "

PROSE = re.compile(r'(?<=(?<!\d)[.!?;])\s+')
PROSE_NOSEMI = re.compile(r'(?<=(?<!\d)[.!?])\s+')
def wc(s): return len(s.split())

def units_base(p):
    u = [p['hedef']] if p.get('hedef') else []
    u += [f"{t}. {s}" for t, s in p['projeler']]
    return u
def units_title(p, minw=2):
    return units_base(p) + [t for t, s in p['projeler'] if wc(t) >= minw]
def units_sent(p, rx=PROSE, minw=3):
    u = units_base(p)
    for t, s in p['projeler']:
        ss = [x.strip() for x in rx.split(s) if wc(x.strip()) >= minw]
        if len(ss) > 1: u += [f"{t}. {x}" for x in ss]
    return u
def units_sent6(p): return units_sent(p, PROSE_NOSEMI, 6)

def q_full(l, pre=Q0): t, d = l; return [(pre, f"{t}. {d}")]
def q_title(l, pre=Q0): t, d = l; return [(pre, f"{t}. {d}"), (pre, t)]
def q_win2(l, pre=Q0):
    t, d = l; ss = [x.strip() for x in re.split(r'(?<=[.!?;])\s+', d) if x.strip()]
    return [(pre, f"{t}. {d}")] + [(pre, f"{t}. {' '.join(ss[i:i+2])}") for i in range(len(ss) - 1)]
def q_first(l, pre=Q0):
    # başlık + ilk iki cümle (süre/yer cümleleri çoğunlukla sondadır)
    t, d = l; ss = [x.strip() for x in re.split(r'(?<=[.!?])\s+', d) if x.strip()]
    return [(pre, f"{t}. {' '.join(ss[:2])}")]

def scale(c, lo=0.30, hi=0.55): return min(1, max(0, (c - lo) / (hi - lo)))

def run(name, ufn, qfn, lo=0.30, hi=0.55, pp=""):
    res = []
    for pid, lid, k in ciftler():
        qs = [vec(tx, pre) for pre, tx in qfn(ILANLAR[lid])]
        us = [vec(u, pp) for u in ufn(PROFILLER[pid])]
        best = max(float(q @ u) for q in qs for u in us)
        res.append((pid, lid, k, best, scale(best, lo, hi)))
    return res

def auc(pos, neg):
    n = 0; t = 0
    for a in pos:
        for b in neg: t += 1; n += 1 if a > b else (0.5 if a == b else 0)
    return n / t

def rapor(name, res):
    g = {}
    for r in res: g.setdefault(r[2], []).append(r)
    a = [r[3] for r in g['aynı']]; z = g['zor aynı']; y = [r[3] for r in g['yakın']]; i = [r[3] for r in g['ilgisiz']]
    f = lambda L, th: sum(1 for r in L if r[4] >= th) / len(L)
    dv = next(r[4] for r in res if r[0] == 'S00' and r[1] == 'L01R')
    print(f"{name:34} | aynı ort {np.mean([r[4] for r in g['aynı']]):.2f} Orta+ {f(g['aynı'],0.45):4.0%} Güçlü {f(g['aynı'],0.75):4.0%}"
          f" | ZOR ort {np.mean([r[4] for r in z]):.2f} Orta+ {f(z,0.45):4.0%} Güçlü {f(z,0.75):4.0%}"
          f" | yakın ort {np.mean([r[4] for r in g['yakın']]):.2f} Orta+ {f(g['yakın'],0.45):4.0%}"
          f" | ilgisiz ort {np.mean([r[4] for r in g['ilgisiz']]):.3f} Orta+ {f(g['ilgisiz'],0.45):5.1%} ({sum(1 for r in g['ilgisiz'] if r[4]>=0.45)})"
          f" | AUC zor/ilgisiz {auc([r[3] for r in z],i):.3f} yakın/ilgisiz {auc(y,i):.3f} | gerçek DeepVerify {dv:.2f}")
    return res

if __name__ == '__main__':
    V = {
     'taban':               (units_base, q_full),
     'ad ayrıca':           (units_title, q_full),
     'cümle (şimdiki)':     (units_sent, q_full),
     'cümle ≥6, ; yok':     (units_sent6, q_full),
     'ilan başlığı ayrıca': (units_base, q_title),
     'ilan 2 cümle pencere':(units_base, q_win2),
     'ilan başlık+ilk 2':   (units_base, q_first),
     'talimat: konu (EN)':  (units_base, lambda l: q_full(l, Q_KONU)),
     'talimat: konu (TR)':  (units_base, lambda l: q_full(l, Q_KONU_TR)),
     'simetrik (talimatsız)':(units_base, lambda l: q_full(l, "")),
    }
    out = {}
    for n, (u, q) in V.items():
        out[n] = rapor(n, run(n, u, q))
    pickle.dump(C, open(CACHE, 'wb'))
    pickle.dump(out, open(os.path.join(os.path.dirname(__file__), 'sonuc.pkl'), 'wb'))
