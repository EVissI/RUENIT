"""Case and agreement bitsets for the existing vocabulary."""
from ocreader import oc, data
from array import array
import re
def key(w):
    k=14695981039346656037
    for c in w:k=((k^ord(c))*1099511628211)&0xffffffffffffffff
    return k
forms={}
for name in ['ru','extended','morph','corpus','forms','reserve']:
    for line in (data/(name+'.txt')).read_text(encoding='utf-8').splitlines():
        w=line.split()[0]
        if w in forms or not re.fullmatch('[а-яё]{2,32}',w):continue
        value=0
        for tag in oc(w):
            if any(t in tag for t in ('Name','Surn','Geox','Patr','Orgn')):continue
            bits=set(re.split('[ ,]',tag))
            value|=sum(1<<j for j,t in enumerate('nomn gent datv accs ablt loct sing plur masc femn neut NOUN ADJF PRTF VERB INFN'.split()) if t in bits)
        forms[w]=value
rows=sorted((key(w),v) for w,v in forms.items() if v)
with (data/'agreement.bin').open('wb') as f:
    array('Q',(k for k,v in rows)).tofile(f)
    array('H',(v for k,v in rows)).tofile(f)
print(len(rows))

# Protect English base forms and inflections. No replacement is generated from a hash.
from ocreader import src
english=set()
for line in (src/'eng.tsv').read_text(encoding='utf-8').splitlines():
    for w in line.split('\t')[:2]:
        if re.fullmatch('[a-z]{6,32}',w):english.add(key(w))
(data/'english.bin').write_bytes(array('Q',sorted(english)))
print(len(english))
