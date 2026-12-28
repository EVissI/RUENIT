"""Aggregate text statistics from pinned training corpora. Do not use any test rows."""
import bz2, gzip, hashlib, re, json, math, sys
from pathlib import Path
from array import array
from collections import Counter
from functools import lru_cache

src=Path("artifacts/language-sources")
manifest=json.loads(Path("tests/sources.json").read_bytes())
chat=src/'holdout.gz'
assert hashlib.sha256(chat.read_bytes()).hexdigest()=='2ff4aa8999c911ffec7972ddf70359f220b3da184b731f3649f68b1391e19341'
def conversations():
    for row in map(json.loads,gzip.open(chat)):
        if row['lang'] in ('ru','en') and row['role']=='assistant' and not row['deleted'] and not row['synthetic'] and row.get('review_result',True):
            yield row['message_tree_id'],' '.join(row['text'].lower().split())
def lines():
    for lang in ['rus.bz2','eng.bz2']:
        path=src/lang
        assert hashlib.sha256(path.read_bytes()).hexdigest()==manifest[lang]['sha256']
        for row in bz2.open(path,'rt',encoding='utf8'):
            yield row.split('\t')[2].lower()
    excluded={tree for tree,s in conversations() if 200<=len(s.split())<=300}
    for tree,s in conversations():
        if tree not in excluded and not re.search(r'[@{}<>]|https?://',s):yield s

mask=(1<<56)-1
@lru_cache(None)
def key(s):
    k=14695981039346656037
    for c in s:k=((k^ord(c))*1099511628211)&mask
    return k
def mix(a,b):return ((a*1099511628211)^b)&mask
counts=Counter()
sequences=[]
for s in lines():
    for chunk in re.split('[^a-zа-яё ]+',s):
        if not chunk:continue
        row=[key(w) for w in chunk.split() if len(w)<=32]
        counts.update(row)
        if len(row)>1:sequences.append(row)
print(len(sequences),len(counts),flush=True)
for length in (2,3,8):
    pairs=Counter()
    for seq in sequences:
        for i,b in enumerate(seq):
            if length==8:
                if counts[b]<4 or counts[b]>8000:continue
                for a in seq[max(0,i-7):max(0,i-1)]:
                    if 4<=counts[a]<=8000:pairs[mix(a^999,b)]+=1
            elif length==2 and i:pairs[mix(seq[i-1],b)]+=1
            elif length==3 and i>=2:pairs[mix(mix(seq[i-2],seq[i-1]),b)]+=1
    counts.update({k:v for k,v in pairs.items() if v>=1+(length!=2)})
    print(length,len(counts),flush=True)
    del pairs
assert sys.byteorder=='little'
size=1<<(int(len(counts)*1.6)).bit_length()
table=array('Q',[0])*size
for k,n in counts.items():
    i=k&(size-1)
    while table[i]:i=(i+1)&(size-1)
    table[i]=k|(min(255,round(10*math.log2(1+n)))<<56)
from compact import pack
Path('data/window.bin').write_bytes(pack(table))
print('bytes',len(table)*8)
