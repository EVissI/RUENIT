"""Build from local, pinned data only. No imports from the dictionary wheel."""
from pathlib import Path
from collections import Counter,defaultdict
from array import array
import math, json, zipfile, struct, hashlib, base64, bz2, re, sys
src=Path("artifacts/language-sources")
data=Path("data")
assert sys.byteorder=="little"
manifest=json.loads(Path("tests/sources.json").read_bytes())
for name,item in manifest.items():
    assert hashlib.sha256((src/name).read_bytes()).hexdigest()==item['sha256'],name

from ocreader import oc, units
(data/"oc.bin").write_bytes(units)
print(list(oc("написала")),list(oc("лиза")),flush=True)
assert any("femn" in s for s in oc("написала"))

def key(w):
    h=14695981039346656037
    for c in w:h=((h^ord(c))*1099511628211)&0xffffffffffffffff
    return h
def save(name,rows):
    pairs=sorted((key(w),v) for w,v in rows.items() if v)
    assert len(set(k for k,v in pairs))==len(pairs)
    with (data/(name+".bin")).open("wb") as f:
        array('Q',(k for k,v in pairs)).tofile(f)
        array('H',(v for k,v in pairs)).tofile(f)
    print(name,len(pairs),flush=True)

freq=Counter();grams=Counter()
for lang in ('rus','eng'):
    for row in bz2.open(src/(lang+'.bz2'),'rt',encoding='utf8'):
        for part in re.split('[^a-zа-яё ]+',row.split('\t')[2].lower()):
            ws=part.split();freq.update(ws)
            for i in range(1,len(ws)):
                grams[' '.join(ws[i-1:i+1])]+=1
                if i>=2:grams[' '.join(ws[i-2:i+1])]+=1
save("usage",{g:min(65535,v) for g,v in grams.items() if v>=2})
# Universal POS transition scores. Store no token strings from treebanks.
pos="X NOUN VERB ADJ ADV PRON ADP DET AUX PROPN PART NUM CCONJ SCONJ INTJ".split()
matrix=[]
for name in ('en_ewt','ru_gsd'):
    pairs=Counter();left=Counter();right=Counter();prev=None
    for row in (src/(name+'.conllu')).read_text(encoding="utf8").splitlines():
        r=row.split('\t')
        if not row:prev=None
        if not r[0].isdigit():continue
        p=r[3] if r[3] in pos else None
        if prev and p:
            pairs[prev,p]+=1;left[prev]+=1;right[p]+=1
        prev=p
    for x in pos:
        for y in pos:
            ratio=(pairs[x,y]+2)*sum(left.values())/((left[x]+30)*(right[y]+30))
            matrix.append(max(-10,min(12,round(math.log(ratio)*6))) if left[x]>50 and right[y]>50 else 0)
(data/'syntax.bin').write_bytes(array('b',matrix))
active={}
for name in ('ru','en','extended','forms','morph'):
    for row in (data/(name+'.txt')).read_text(encoding='utf8').splitlines():
        w,f=row.split();active[w]=max(active.get(w,0),int(f))
# bits 4..9: nominative subject M/F, past M/F, genitive, attested inflection
flags=defaultdict(int); classes=defaultdict(set)
extra={}
for lang in ('rus','eng'):
    for row in (src/(lang+'.tsv')).read_text(encoding="utf8").splitlines():
        r=row.split('\t')
        if len(r)!=3:continue
        lemma,w,t=r
        if not re.fullmatch('[a-z]{3,32}|[а-яё]{3,32}',w):continue
        if lemma not in active and w not in active and freq[w]<2:continue
        ts=t.split(';')
        p={'N':'NOUN','V':'VERB','ADJ':'ADJ','ADV':'ADV'}.get(ts[0])
        if not p:continue
        classes[w].add(p)
        if 'GEN' in ts:flags[w]|=256
        if len(w)>=6 and active.get(lemma,0)>=100 and w.startswith(lemma[:2]):flags[w]|=512
        if w not in active and active.get(lemma,0)>=3500 and len(w)>=6 and w.startswith(lemma[:3]):
            extra[w]=min(90,active[lemma]//150)
reserve=set((data/'reserve.txt').read_text(encoding="utf8").splitlines())
for w in set(active)|set(extra)|set(freq)|reserve:
    if not re.fullmatch('[а-яё]{1,32}',w):continue
    for tag in oc(w):
        p=tag.split(',')[0].split()[0]
        p={'NPRO':'PRON','INFN':'VERB','ADJF':'ADJ','ADJS':'ADJ','ADVB':'ADV','PREP':'ADP','PRCL':'PART'}.get(p,p)
        if p in pos:classes[w].add(p)
        if w in reserve and w not in active and len(w)>=6 and p in ('VERB','NOUN','ADJ') and not any(a in tag for a in ('Name','Surn','Geox','Patr','Orgn')):
            extra.setdefault(w,24)
        if p in ('PRON','NOUN') and 'nomn' in tag and 'sing' in tag:
            if 'masc' in tag:flags[w]|=16
            if 'femn' in tag:flags[w]|=32
        if p=='VERB' and 'past' in tag:
            if 'masc' in tag:flags[w]|=64
            if 'femn' in tag:flags[w]|=128
        if 'gent' in tag:flags[w]|=256
for p,ws in [('DET','the a an this these those my your his our their'),('ADP','of in at to by from on with for about'),('PRON','he she it they you we i me him them'),('AUX','am is are was were have has had will would should can')]:
    for w in ws.split():classes[w]={p}
for w,ps in classes.items():
    if len(ps)==1:flags[w]|=pos.index(next(iter(ps)))
    if w not in active and freq[w]>=3 and len(w)>=4:extra[w]=min(300,40*freq[w])
save("forms",flags)
print('extra',len(extra))
(data/'corpus.txt').write_bytes(''.join(f'{w} {extra[w]}\n' for w in sorted(extra)).encode())
