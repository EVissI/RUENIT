"""Build the portable little-endian index from the bundled CC BY-SA word lists."""
from array import array
from pathlib import Path
import math, re, sys

data=Path("data")
words=dict.fromkeys((data/"colloquial.txt").read_text(encoding="utf8").splitlines(),0)
for name in ("ru","en","extended","forms","morph","corpus"):
    for row in (data/(name+".txt")).read_text(encoding="utf8").splitlines():
        w,num=row.split()
        if re.fullmatch("(?:[a-z]+|[а-яё]+)",w):
            words[w]=max(words.get(w,0),int(num))
for w in ("helo","adress","пожалуста","здраствуйте","сдесь"):
    words.pop(w,None)
count=len(words)
for w in (data/"reserve.txt").read_text(encoding="utf8").splitlines():
    words.setdefault(w,-1)
alphabet="abcdefghijklmnopqrstuvwxyzабвгдеёжзийклмнопрстуфхцчшщъыьэюя"
# The sorted order must match ordinal comparison in the runtime.
alphabet="".join(sorted(alphabet))
codec=str.maketrans({c:chr(i+1) for i,c in enumerate(alphabet)})
assert sys.byteorder=="little" and array("I").itemsize==4
offset=array("I",[0])
freq=array("i")
masks=array("Q")
priors=array("b")
blob=bytearray()
buckets=[array("I") for _ in range(131072)]
for idx,w in enumerate(sorted(words)):
    f=words[w]
    freq.append(f)
    value=w.translate(codec).encode("ascii")
    blob.extend(value)
    offset.append(len(blob))
    priors.append(int(math.log10(max(f,25)/100)*12))
    masks.append(sum(1<<v for v in set(value)))
    if f<0 or not 3<=len(w)<=32: continue
    # Symmetric delete signatures over the first six letters.
    prefix=value[:6]
    for cut in range(-1,len(prefix)):
        h=0
        for j,c in enumerate(prefix):
            if j!=cut:h=(h*67+c)&65535
        buckets[h].append(idx)
    v=b"\x00\x00"+value+b"\xff\xff"
    for j in range(len(value)+2):
        buckets[65536+((v[j]*3721+v[j+1]*61+v[j+2])&65535)].append(idx)
heads=array("I",[0])
post=array("I")
for ids in buckets:
    post.extend(ids)
    heads.append(len(post))
with (data/"lex.bin").open("wb") as file:
    file.write(array("I",[0x30554e52,count,len(words),len(post)]))
    for block in (masks,offset,freq,heads,post,priors,blob):file.write(block)
    print(count,len(words),file.tell())
