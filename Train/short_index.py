"""Index two-letter deletions of five and six letter dictionary entries."""
from pathlib import Path
import struct,itertools
d=Path("data/lex.bin").read_bytes()
magic,count,size,posts=struct.unpack_from("<4siii",d)
assert magic==b'RNU0' and size<1<<24
offset=16+8*size
blob=offset+4*(size+1)+4*size+131073*4+posts*4+size
slots=[bytearray() for _ in range(1<<17)]
for i in range(size):
 a,b=struct.unpack_from('<ii',d,offset+4*i)
 if b-a not in (5,6):continue
 w=d[blob+a:blob+b]
 ids=set()
 for j,k in itertools.combinations(range(len(w)),2):
  h=0
  for c in w[:j]+w[j+1:k]+w[k+1:]:h=h*64+c
  ids.add((h*2654435761&0xffffffff)>>15)
 for key in ids:slots[key]+=i.to_bytes(3,'little')
counts=list(itertools.accumulate((len(s) for s in slots),initial=0))
out=struct.pack('<4si',b'RGS1',size)+struct.pack('<%di'%len(counts),*counts)+b''.join(slots)
Path('data/short.bin').write_bytes(out)
print(len(out))
