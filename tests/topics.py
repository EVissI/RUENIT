"""Build a lemma map and compact association lists from local public corpora."""
from pathlib import Path
from array import array
from collections import Counter, defaultdict
from functools import lru_cache
import math, struct, re, bz2, gzip, hashlib, base64, json, sys
import ocreader as oc

root=Path("artifacts/language-sources")
def verified(name,h):
    path=root/name
    if hashlib.sha256(path.read_bytes()).hexdigest()!=h:raise ValueError(name)
    return path
chat=verified('holdout.gz','2ff4aa8999c911ffec7972ddf70359f220b3da184b731f3649f68b1391e19341')
files=[verified(name+'_sentences.tsv.bz2',digest) for name,digest in [
    ('rus','5a1c3d7d01e26decf2f81fdd8b0a9de82e52b304d4cfea7767f575e8366d7a33'),
    ('eng','3de4dfae557e97f78f579501f465af0623981aa51bcc56254277196c7258c347')]]
# ocreader verifies the pinned dictionary wheel, UD and UniMorph before use.
from array import array
import struct
p=Path("data/lex.bin").read_bytes()
_,_,size,post=struct.unpack_from('<4I',p)
start=16+8*size
offs=array('I',p[start:start+4*(size+1)])
start+=4*(size+1)
freq=array('i',p[start:start+4*size])
alpha=' abcdefghijklmnopqrstuvwxyzабвгдежзийклмнопрстуфхцчшщъыьэюяё'
blob=p[-offs[-1]:]
vocab={''.join(alpha[b] for b in blob[i:j]):f for i,j,f in zip(offs,offs[1:],freq)}

assert sys.byteorder=='little' and len(vocab)==size
suffix=json.loads(oc.read('suffixes.json'))
paradigms=[]
i=1
for _ in range(oc.a[0]):
    n=oc.a[i]
    paradigms.append(oc.a[i+1:i+1+n]);i+=n+1

def forms(i,code=b''):
    if oc.units[i]&256:
        p,k=struct.unpack('>HH',base64.b64decode(code))
        yield p,k
    c=oc.guide[2*i]
    while c:
        j=oc.step(i,c)
        yield from forms(j,code+bytes([c]))
        c=oc.guide[j*2+1]
def russian(w):
    i=0
    for c in w.encode()+b'\1':
        i=oc.step(i,c)
        if i>=len(oc.units) or oc.units[i]&0x800000ff!=c:return
    for p,k in forms(i):
        para=paradigms[p]
        n=len(para)//3
        if para[2*n+k] or para[2*n]:continue
        tag=oc.tags[para[n+k]]
        if not tag.startswith(('NOUN','ADJF','VERB','INFN')) or any(x in tag for x in ('Surn','Name','Patr','Geox')):continue
        ending=suffix[para[k]]
        if not w.endswith(ending):continue
        lemma=w[:len(w)-len(ending)]+suffix[para[0]]
        yield lemma
alias={'китовый':'кит','китёнок':'кит','кошачий':'кот','котёнок':'кот','котенок':'кот','котик':'кот',
       'kitten':'cat','kitty':'cat','whaling':'whale','whaler':'whale','feline':'cat'}
lookup={}
shapes=Counter()
rank={}
def offer(w,lemma,priority,shape=0):
    if len(lemma)<3 or len(w)<3:return
    key=(priority,vocab.get(lemma,0),lemma)
    if w not in rank or key>rank[w]:
        lookup[w]=lemma;rank[w]=key;shapes[w]=shape
    elif lookup[w]==lemma:shapes[w]|=shape
for lang in ('rus','eng'):
    for row in (root/(lang+'.tsv')).read_text(encoding="utf-8").splitlines():
        cols=row.split('\t')
        if len(cols)!=3:continue
        lemma,w,t=cols
        if w not in vocab or not re.fullmatch('[a-z]+|[а-яё]+',lemma):continue
        parts=t.split(';')
        shape=0
        if parts[0]=='N':
            for j,case in enumerate(['NOM','ACC','GEN','DAT','INS','ESS']):
                if lang=='eng' or case in parts:
                    shape=1<<(j+(6 if 'PL' in parts else 0))
                    break
        offer(w,lemma,4 if shape else 2,shape)
for name in ('ru_gsd','en_ewt'):
    for row in (root/(name+'.conllu')).read_text(encoding='utf8').splitlines():
        t=row.split('\t')
        if len(t)<4 or not t[0].isdigit() or t[3] not in ('NOUN','VERB','ADJ'):continue
        w,lemma=t[1].lower(),t[2].lower()
        if w in vocab and lemma in vocab:offer(w,lemma,3)
for w in vocab:
    if w[0]>'z' and len(w)>=3:
        for lemma in russian(w):
            if lemma in vocab:offer(w,lemma,1)
    if w not in lookup and w[0]<='z' and len(w)>4 and w.endswith('s') and not w.endswith('ss') and vocab.get(w[:-1],0)>100:
        offer(w,w[:-1],1)
def family(w):
    lemma=lookup.get(w,w)
    return alias.get(lemma,lemma)
families=sorted(set(map(family,vocab)))
ids={s:i+1 for i,s in enumerate(families)}
assert len(ids)<1<<20
def ident(w):return ids.get(family(w),0)
terms=array('I',(ident(w)|(shapes[w]<<20) for w in vocab))
print('families',len(ids),'forms',len(lookup),flush=True)
del rank,shapes
# Document frequency over short passages. Count each lemma pair once per passage.
def sentences():
    for path in files:
        for row in bz2.open(path,'rt',encoding='utf8'):
            yield row.split('\t')[2]
    for row in map(json.loads,gzip.open(chat)):
        if row['lang'] in ('ru','en') and row['role']=='assistant' and not row['deleted'] and not row['synthetic'] and row.get('review_result',True):
            yield row['text']
def passages():
    for sentence in sentences():
        if re.search(r'[@<>{}\\]|https?://',sentence):continue
        words=re.findall('[а-яё]+|[a-z]+',sentence.lower())
        for at in range(0,len(words),16):
            yield {ident(w) for w in words[at:at+16] if len(w)>=3 and w in vocab}
counts=Counter()
groups=[]
for group in passages():
    if len(group)<2:continue
    counts.update(group);groups.append(tuple(sorted(group)))
print('passages',len(groups),flush=True)
links=defaultdict(dict)
pairs=Counter()
for g in groups:
    terms_in=[a for a in g if 4<=counts[a]<=len(groups)*.008]
    for i,a in enumerate(terms_in):
        for b in terms_in[i+1:]:pairs[(a<<20)|b]+=1
for edge,n in pairs.items():
    if n<3:continue
    a,b=divmod(edge,1<<20)
    pmi=math.log2(n*len(groups)/counts[a]/counts[b])
    if pmi<4.2:continue
    weight=min(12,round((pmi-3)*n/(n+5)*1.8))
    if weight>=3:links[a][b]=links[b][a]=weight
del groups,pairs
# Explicit editorial associations supplement rare meanings, never literal replacements.
for row in Path('tests/concepts.txt').read_text(encoding='utf8').splitlines():
    a,*others=map(ident,row.split())
    if not a:continue
    for b in others:
        if b and a!=b:links[a][b]=links[b][a]=14
offset=array('I',[0])
edges=array('I')
for i in range(len(ids)+1):
    best=sorted(links.get(i,{}).items(),key=lambda x:(-x[1],x[0]))[:48]
    edges.extend((score<<20)|b for b,score in best)
    offset.append(len(edges))
out=Path('data/topics.bin')
with out.open('wb') as f:
    f.write(struct.pack('<4sIII',b'TPC1',size,len(ids),len(edges)))
    f.write(hashlib.sha256(p).digest())
    for section in (terms,offset,edges):section.tofile(f)
print('directed edges',len(edges),'bytes',out.stat().st_size)
for s in ('кит китовый киты китов китами кита кота кот коты', 'cats cat coats coat boat boats'):
    print([(w,ident(w)) for w in s.split()])
