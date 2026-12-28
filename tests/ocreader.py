"""Read the pinned dictionary wheel strictly as data."""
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

z=zipfile.ZipFile(src/next(k for k in manifest if k.endswith(".whl")))
def read(name):return z.read("pymorphy3_dicts_ru/data/"+name)
a=array("H",read("paradigms.array"))
par=[];i=1
for _ in range(a[0]):
    n=a[i]; i+=1
    par.append(a[i+n//3:i+2*n//3]);i+=n
assert i==len(a)
tags=json.loads(read("gramtab-opencorpora-int.json"))
raw=read("words.dawg")
n=struct.unpack_from("<I",raw)[0]
units=memoryview(raw)[4:4+4*n].cast("I")
guide=memoryview(raw)[8+4*n:]
assert len(guide)==2*n

def step(i,c):
    u=units[i]
    return i ^ ((u>>10)<<((u&512)>>6)) ^ c
def endings(i,s=b""):
    if units[i]&256:
        p,k=struct.unpack(">HH",base64.b64decode(s))
        yield tags[par[p][k]]
    c=guide[2*i]
    while c:
        j=step(i,c)
        yield from endings(j,s+bytes([c]))
        c=guide[j*2+1]
def oc(w):
    i=0
    for c in w.encode()+b"\1":
        i=step(i,c)
        if units[i]&0x800000ff!=c:return
    yield from endings(i)
