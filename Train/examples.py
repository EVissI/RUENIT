"""Offline training queries. No News Commentary data or acceptance outputs."""
from pathlib import Path
import bz2, gzip, hashlib, json, random, re
from collections import Counter

root=Path('artifacts/language-sources')
out=Path('artifacts/boost')
out.mkdir(exist_ok=True,parents=True)
rng=random.Random(800414)
counts=Counter()
def verified(name,digest):
    p=root/name
    if hashlib.sha256(p.read_bytes()).hexdigest()!=digest:raise ValueError(name)
    return p
def sentences(lang):
    info=json.loads(Path('tests/sources.json').read_bytes())
    name='ru_gsd.conllu' if lang=='rus' else 'en_ewt.conllu'
    for s in verified(name,info[name]['sha256']).read_text(encoding="utf-8").splitlines():
        if s.startswith('# text = '):yield s[9:]
    chat=verified('holdout.gz','2ff4aa8999c911ffec7972ddf70359f220b3da184b731f3649f68b1391e19341')
    for row in map(json.loads,gzip.open(chat)):
        if row['lang']==lang[:2] and row['role']=='assistant' and not row['deleted'] and not row['synthetic'] and row.get('review_result',True) and 200<=len(row['text'].split())<=300:
            yield row['text']
    digest='5a1c3d7d01e26decf2f81fdd8b0a9de82e52b304d4cfea7767f575e8366d7a33' if lang=='rus' else '3de4dfae557e97f78f579501f465af0623981aa51bcc56254277196c7258c347'
    for row in bz2.open(verified(lang+'_sentences.tsv.bz2',digest),'rt',encoding='utf-8'):
        if rng.random()<.30:yield row.split('\t')[2]
with (out/'input.tsv').open('w',encoding='utf8',newline='\n') as f:
    for lang in ('rus','eng'):
        keys='йцукенгшщзхъ фывапролджэ ячсмитьбю ё' if lang=='rus' else 'qwertyuiop asdfghjkl zxcvbnm'
        letters=keys.replace(' ','')
        vocab=Counter()
        def write(w,left='',prev='',right='',after=''):
            n=len(w)
            i=rng.randrange(n) if rng.random()<.5 or n<3 else rng.randrange(1,n-1)
            p=keys.index(w[i])
            near=[a for a in keys[max(0,p-1):p+2] if a!=' ' and a!=w[i]]
            c=rng.choice(near or letters)
            k=rng.randrange(18)
            if k<4 or n<4 and rng.random()<.87:t=w
            elif k<7:t=w[:i]+w[i+1:]
            elif k<9:t=w[:i]+w[i]*2+w[i+1:]
            elif k<11:
                i=min(i,n-2)
                t=w[:i]+w[i+1]+w[i]+w[i+2:]
            elif k==11:t=w[:i]+c+w[i:]
            elif k<=13:t=w[:i]+c+w[i+1:]
            else:
                j=i+1 if i+1<n and rng.random()<.46 else (i+rng.randrange(1,n))%n
                t=''.join(c if z==i else a for z,a in enumerate(w) if z!=j)
            if t!=w and len(t)<3:t=w
            if rng.random()<.37:left=prev=''
            if rng.random()<.53:right=after=''
            elif rng.random()<.4:after=''
            counts[lang,t!=w]+=1
            f.write('\t'.join((left,prev,t,right,after,w))+'\n')
        for s in sentences(lang):
            if re.search(r'[@<>{}\\]|https?://',s):continue
            for part in re.split('[^'+letters+' ]+',s.lower()):
                seq=part.split()
                for i,w in enumerate(seq):
                    if not 3<=len(w)<=16 or vocab[w]>5000 or any(len(v)>24 for v in seq[max(0,i-2):i+3]):continue
                    vocab[w]+=1
                    write(w,seq[i-2] if i>1 else '',seq[i-1] if i else '',seq[i+1] if i+1<len(seq) else '',seq[i+2] if i+2<len(seq) else '')
            if counts[lang,True]>=590000:break
        pool=[s.split()[0] for s in Path('data',lang[:2]+'.txt').read_text(encoding='utf8').splitlines() if 3<=len(s.split()[0])<=16 and set(s.split()[0])<=set(letters)]
        for i in range(190000):write(rng.choice(pool))
        for i in range(95000):
            w=rng.choice(pool)
            if len(w)>4:f.write('\t\t'+w+'\t\t\t'+w+'\n')
        print(counts,flush=True)
