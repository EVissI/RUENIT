"""Aggregate independent dialogue trees. Never include a test tree in counts."""
from pathlib import Path
import gzip, json, re, hashlib, math, sys
from array import array
from collections import Counter
src=Path('artifacts/language-sources/holdout.gz')
assert hashlib.sha256(src.read_bytes()).hexdigest()=='2ff4aa8999c911ffec7972ddf70359f220b3da184b731f3649f68b1391e19341'
def messages():
    with gzip.open(src) as f:
        for row in map(json.loads,f):
            if row['lang'] in ('ru','en') and row['role']=='assistant' and not row['deleted'] and not row['synthetic'] and row.get('review_result',True):
                yield row['message_tree_id'],' '.join(row['text'].lower().split())
excluded={tree for tree,s in messages() if 200<=len(s.split())<=300}
words=Counter();pairs=Counter()
for tree,s in messages():
    if tree in excluded or re.search(r'[@{}<>]|https?://',s):continue
    for part in re.split('[^a-zа-яё ]+',s):
        ws=part.split()
        words.update(ws)
        pairs.update(a+' '+b for a,b in zip(ws,ws[1:]))
rows={w:n for w,n in words.items() if n>=2 and 3<=len(w)<=32}
rows.update((w,n) for w,n in pairs.items() if n>=2)
print(len(excluded),len(rows),sum(words.values()))
size=1<<(int(len(rows)*1.5)).bit_length()
assert sys.byteorder=='little'
table=array('Q',[0])*size
for w,n in sorted(rows.items()):
    h=14695981039346656037
    for c in w:h=((h^ord(c))*1099511628211)&0xffffffffffffffff
    i=h&(size-1); k=h&0x00ffffffffffffff
    while table[i]:
        assert table[i]&0x00ffffffffffffff!=k
        i=(i+1)&(size-1)
    table[i]=k|(min(255,round(10*math.log2(n)))<<56)
from compact import pack
Path('data/dialogue.bin').write_bytes(pack(table))
print('bytes',len(table)*8)
