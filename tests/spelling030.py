"""Frozen synthetic splits. Run from repository root with Python 3.12."""
import random, re
from pathlib import Path

rng = random.Random(89033411)
out = Path("artifacts/spelling030")
out.mkdir(parents=True, exist_ok=True)
en = "qwertyuiop[]asdfghjkl;'zxcvbnm,.\x60"
ru = "йцукенгшщзхъфывапролджэячсмитьбюё"
rows = {"dev": [], "blind": []}
excluded = {"ru":set(), "en":set()}
def generate(rows,rng,lo):
    for lang, keys, other in [("ru", ru, en), ("en", en, ru)]:
        pattern = "[а-яё]{5,13}" if lang=="ru" else "[a-z]{5,13}"
        words = [line.split()[0] for line in Path(f"data/{lang}.txt").read_text(encoding="utf8").splitlines()[lo:50000]]
        words = [w for w in words if re.fullmatch(pattern,w) and len(set(w))>=4]
        rng.shuffle(words)
        used = excluded[lang]
        for split in rows:
            for kind in "swap missing extra neighbor distant repeat double triple title upper layout keep identifier".split():
                count = 0
                for w in words:
                    if w in used or len(w)<dict(double=8,triple=10).get(kind,5):
                        continue
                    i = rng.choice([j for j in range(len(w)-1) if w[j]!=w[j+1]])
                    j = rng.randrange(len(w))
                    a = rng.choice([x for x in keys if x.isalpha() and abs(keys.index(x)-keys.index(w[j]))>2])
                    near = [x for x in keys if x.isalpha() and abs(keys.index(x)-keys.index(w[j]))==1]
                    if not near:
                        continue
                    b = rng.choice(near)
                    s = w[:i]+w[i+1]+w[i]+w[i+2:]
                    t = w[:j]+b+w[j+1:]
                    if kind in ("double","triple"):
                        if abs(i-j)<3:
                            continue
                        s = s[:j]+b+s[j+1:]
                        if kind=="triple":
                            k = rng.choice([x for x in range(len(w)) if abs(x-i)>2 and abs(x-j)>1])
                            s = s[:k]+s[k+1:]
                    typed = dict(missing=w[:j]+w[j+1:],extra=w[:j]+a+w[j:],neighbor=t,
                                 distant=w[:j]+a+w[j+1:],repeat=w[:j]+w[j: j+1]+w[j:],
                                 layout=w.translate(str.maketrans(keys,other)),keep=w,identifier=s+"_42").get(kind,s)
                    used.add(w)
                    if kind=="identifier": w=typed
                    if kind=="title": w,typed=w.title(),typed.title()
                    if kind=="upper": w,typed=w.upper(),typed.upper()
                    rows[split].append(f"{lang}\t{kind}\t{typed}\t{w}\n")
                    count += 1
                    if count==120: break
                assert count==120
generate(rows,rng,26000)
rows["fresh"]=[]
generate({"fresh":rows["fresh"]}, random.Random(580276401), 6000)
for split, lines in rows.items():
    (out/f"{split}.tsv").write_bytes("".join(lines).encode())
