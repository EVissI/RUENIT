from pathlib import Path
import sys,hashlib,random,re,json,collections
sys.path.insert(0,'RealBench')
from metrics import words,mark
base=Path('artifacts/real010')
src=base/'input'
dest=base/'blind'
dest.mkdir(exist_ok=True)
pins={
'aspell.dat':'0198fa5c343f82f0541ae39a0116b534e14bfadc54144377cadee2bd6d288988',
'holbrook-tagged.dat':'5d926496834461b15294181cefaa859444c85e19c65f4ba009374d28cbcfc37c',
'MultidomainGold.json':'e9317ef8b96b050df7dc9b6d40c921aca498b7cf6e41727fcbb21683baabe7c5',
'RUSpellRU.json':'fb0eee97d0a4c6fe5d807ffe3888554bc6e88396b2acec3272b11884dd57e90b',
'codespell.txt':'2b849e8d918d10d30dd53f6265cb09bb97181ba2a899bdacc3ef809e4650cabd'}
def read(name):
    b=(src/name).read_bytes()
    assert hashlib.sha256(b).hexdigest()==pins[name]
    return b.decode('utf-8-sig')
def norm(s):return s.replace('\r\n','\n').replace('\r','\n')
def key(s):return ' '.join(s.lower().split())
def blind():
    for row in map(json.loads,read('MultidomainGold.json').splitlines()):
        yield 'MultidomainGold',row['domain'],row['source'],row['correction']
    pattern=re.compile(r'<ERR targ=([^>]+)>\s*(.*?)\s*</ERR>',re.S)
    h=norm(read('holbrook-tagged.dat'))
    assert len(pattern.findall(h))==2600
    for part in re.split(r'\n\s*\n',h):
        if not part.strip():continue
        x=pattern.sub(lambda m:m[2],part).strip()
        y=pattern.sub(lambda m:m[2] if m[1]=='?' else m[1].replace('_',' '),part).strip()
        assert '<ERR' not in x
        yield 'Holbrook','passages',x,y
    for s in read('aspell.dat').splitlines():
        if s.startswith('$'):target=s[1:].replace('_',' ')
        else:yield 'Aspell','words',s.replace('_',' '),target

def edits(x,y):
    a=words(x.lower())
    for i,j,r in sorted(mark(a,words(y.lower()))):
        if j==i+1 and len(r)==1:yield a[i],r[0]
if __name__=='__main__':
    old=set()
    with Path('artifacts/real090/source.jsonl').open('rb') as f:
        for x in map(json.loads,f):old.add(key(x))
    seen=set()
    held=set()
    counts=collections.Counter()
    with (dest/'source.jsonl').open('wb') as a,(dest/'target.jsonl').open('wb') as b,(dest/'tags.jsonl').open('wb') as c:
        for name,tag,x,y in blind():
            line=key(x)
            if line in old or line in seen:
                counts[name+' excluded']+=1
                continue
            seen.add(line)
            counts[name]+=1
            held.update(edits(x,y))
            for f,v in [(a,norm(x)),(b,norm(y)),(c,[name,tag])]:
                f.write((json.dumps(v,ensure_ascii=False)+'\n').encode())
    freeze=dict(pins=pins,counts=counts,sha256={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in dest.glob('*.jsonl') if p.stem in ['source','target','tags']})
    frozen=json.dumps(freeze,sort_keys=True,indent=2).encode()
    file=dest/'protocol.json'
    if file.exists():assert file.read_bytes()==frozen
    else:file.write_bytes(frozen)
    print(counts,hashlib.sha256(frozen).hexdigest())
    # No held-out pairs flow into candidate ranking or language statistics.
    def keep(x,y):
        return x!=y and (x,y) not in held and re.fullmatch('[a-z]+|[а-яё]+',x+y) and 3<=len(x)<=17 and 3<=len(y)<=20
    lines=[]
    controls=[]
    with (base/'development.jsonl').open('wb') as dev:
        for d in map(json.loads,read('RUSpellRU.json').splitlines()):
            x,y=d['source'],d['correction']
            if key(x) in seen or key(x) in old:continue
            if int(hashlib.sha256(key(x).encode()).hexdigest()[:6],16)%4==0:
                dev.write((json.dumps([x,y],ensure_ascii=False)+'\n').encode())
                continue
            controls.append(y)
            a=words(x.lower())
            for i,j,r in sorted(mark(a,words(y.lower()))):
                if j==i+1 and len(r)==1 and keep(a[i],r[0]):
                    lines.append(('\t'.join([*(['']*2+list(a[:i]))[-2:],a[i],*(list(a[j:])+['',''])[:2],r[0]])))
    print('human RU',len(lines))
    with (base/'development-en.jsonl').open('wb') as dev:
        for s in read('codespell.txt').splitlines():
            x,y=s.split('->',1)
            if not keep(x,y):continue
            if int(hashlib.sha256(x.encode()).hexdigest()[:6],16)%12==0:
                dev.write((json.dumps([x,y])+'\n').encode())
            else:lines.append('\t\t'+x+'\t\t\t'+y)
    print('paired rows',len(lines))
    (base/'human.tsv').write_bytes(('\n'.join(lines)+'\n').encode())
    rng=random.Random(10193)
    queries=[]
    with Path('artifacts/boost/input.tsv').open(encoding='utf8') as f:
        for row in f:
            if rng.random()>.037:continue
            l,p,x,r,t,y=row.rstrip('\n').split('\t')
            if not (4<=len(y)<=15 and 3<=len(x)<=17):continue
            if rng.random()<.54:
                x=y
                for _ in range(rng.choices([1,2,3],weights=[5,5,1])[0]):
                    pos=rng.randrange(len(x))
                    chars='abcdefghijklmnopqrstuvwxyz' if y[0]<='z' else 'абвгдежзийклмнопрстуфхцчшщъыьэюя'
                    z=rng.choice(chars)
                    op=rng.randrange(5)
                    if op==0:x=x[:pos]+x[pos+1:]
                    if op==1:x=x[:pos]+z+x[pos:]
                    if op==2:x=x[:pos]+x[pos:pos+2][::-1]+x[pos+2:]
                    if op==3:x=x[:pos]+z+x[pos+1:]
                    if op==4:x=x[:pos]+x[pos]+x[pos:]
            if x==y or keep(x,y):queries.append('\t'.join((l,p,x,r,t,y)))
    table=collections.Counter()
    for line in lines:
        _,_,x,_,_,y=line.split('\t')
        i=0
        while i<min(len(x),len(y)) and x[i]==y[i]:i+=1
        j=0
        while j<min(len(x),len(y))-i and x[-1-j]==y[-1-j]:j+=1
        s,t=x[i:len(x)-j],y[i:len(y)-j]
        if max(len(s),len(t))==1:table[s,t]+=1
    import math
    alphabet=" abcdefghijklmnopqrstuvwxyzабвгдежзийклмнопрстуфхцчшщъыьэюяё"
    conf=bytearray(4096)
    for (s,t),n in table.items():
        conf[alphabet.index(s or ' ')*64+alphabet.index(t or ' ')]=min(255,round(math.log2(n+1)*20))
    Path('data/errors.bin').write_bytes(conf)
    source=Path('artifacts/language-sources')
    for lang in ['en_ewt','ru_gsd']:
        name=lang+'.conllu'
        assert hashlib.sha256((source/name).read_bytes()).hexdigest()==json.loads(Path('tests/sources.json').read_bytes())[name]['sha256']
        controls.extend(line[9:] for line in (source/name).read_text(encoding="utf-8").splitlines() if line.startswith('# text = '))
    for s in controls:
        if key(s) in seen:continue
        row=words(s.lower())
        for j,w in enumerate(row):
            if 3<=len(w)<=17 and re.fullmatch('[a-z]+|[а-яё]+',w) and rng.random()<.25:
                queries.append('\t'.join([*(['']*2+list(row[:j]))[-2:],w,*(list(row[j+1:])+['',''])[:2],w]))
    queries.extend(lines)
    rng.shuffle(queries)
    (base/'train.tsv').write_bytes(('\n'.join(queries)+'\n').encode())
    print('total',len(queries))
