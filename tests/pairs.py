"""Verify the public Tatoeba exports and compile anonymous frequency counts."""
import re, bz2, math, sys, hashlib
from array import array
from pathlib import Path
from collections import Counter
from functools import lru_cache

src=Path('artifacts/language-sources')
files={
'rus':('5a1c3d7d01e26decf2f81fdd8b0a9de82e52b304d4cfea7767f575e8366d7a33','1965eea010b026a1e43664ca85624559a892fea726276242a02e0ddb902103cd'),
'eng':('3de4dfae557e97f78f579501f465af0623981aa51bcc56254277196c7258c347','78882e1309849bc7e58f3a5e3528588a64d51eb868f670a0ad04e11cf4b4fc62')}
mask=(1<<56)-1
@lru_cache(None)
def key(s):
    k=14695981039346656037
    for c in s:k=((k^ord(c))*1099511628211)&mask
    return k
def mix(a,b):return ((a*1099511628211)^b)&mask
assert sys.byteorder=='little'
table=array('Q',[0])*(1<<22)
total=0
for lang,digests in files.items():
    paths=[src/(lang+'_sentences'+s+'.tsv.bz2') for s in ('','_detailed')]
    for path,digest in zip(paths,digests):
        if hashlib.sha256(path.read_bytes()).hexdigest()!=digest:raise ValueError(path)
    authors=set()
    counts=Counter()
    records=0
    with bz2.open(paths[0],'rt',encoding='utf8') as a,bz2.open(paths[1],'rt',encoding='utf8') as b:
        for x,y in zip(a,b,strict=True):
            line=x.strip('\r\n').split('\t')
            full=y.strip('\r\n').split('\t')
            if len(line)!=3 or len(full)!=6 or line!=full[:3] or line[1]!=lang or not line[0].isdigit():raise ValueError((lang,records,len(line),len(full)))
            records+=1
            if re.search(r'[@<>{}\\]|https?://',line[2]):continue
            authors.add(full[3])
            for s in re.split('[^a-zа-яё ]+',line[2].lower()):
                row=[key(w) for w in s.split() if len(w)<=32]
                counts.update(row)
                for i in range(1,len(row)):
                    counts[mix(row[i-1],row[i])]+=1
                    if i>=2:counts[mix(mix(row[i-2],row[i-1]),row[i])]+=1
    print(lang,records,len(counts),len(authors),flush=True)
    for k,n in counts.items():
        if n<2:continue
        pos=k&(len(table)-1)
        while table[pos] and table[pos]&mask!=k:pos=(pos+1)&(len(table)-1)
        table[pos]=k|(max(table[pos]>>56,min(255,round(10*math.log2(1+n))))<<56)
        total+=1
    del counts
    print(total,flush=True)
    assert total<len(table)*.8
    authors.discard(chr(92)+'N')
    Path('tests',lang+'-contributors.txt').write_bytes(('\n'.join(sorted(authors))+'\n').encode())
from compact import pack
Path('data/pairs.bin').write_bytes(pack(table))
