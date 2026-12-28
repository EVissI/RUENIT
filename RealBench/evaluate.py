"""Produce aggregate results without writing any corpus text into the report."""
from collections import Counter,defaultdict
from contextlib import ExitStack
from pathlib import Path
import hashlib, json
from freeze import base,train,check,sha,releases
from metrics import words,mark,kind,score

def stream(*names):
    with ExitStack() as stack:
        streams=[stack.enter_context((base/(s+'.jsonl')).open('rb')) for s in names]
        for row in zip(*streams,strict=True):
            yield tuple(map(json.loads,row))

def train_overlap():
    # Keep only candidate pairs from the evaluation data. Do not copy the training corpus.
    possible=set()
    for x,y in stream('source','target'):
        a,b=words(x),words(y)
        for i,j,r in mark(a,b):
            if j-i==1 and len(r)==1:
                possible.add((a[i].lower(),r[0].lower()))
    found=set()
    with train.open(encoding='utf-8') as f:
        for line in f:
            _,_,x,_,_,y=line.rstrip('\n').split('\t')
            if x!=y and (x,y) in possible:found.add((x,y))
    return found

def aggregate():
    manifest=check()
    seen=train_overlap()
    totals=defaultdict(Counter)
    paired=defaultdict(Counter)
    detail=defaultdict(lambda:defaultdict(Counter))
    unique=set()
    names=[s+'-'+v for s in ('source','target') for v in releases]
    lang={'GTC-EN':'EN','TOEFL-Spell':'EN'}
    for idx,((name,tag),x,y,o0,o1,c0,c1) in enumerate(stream('tags','source','target',*names),1):
        a,b=words(x),words(y)
        h0,h1=(x if o is None else o for o in (o0,o1))
        z0,z1=(y if o is None else o for o in (c0,c1))
        sa=score(x,y,h0,z0)
        sb=sa if h0==h1 and z0==z1 else score(x,y,h1,z1)
        dif=Counter(anyOutput=int(h0!=h1),wordsOutput=int(words(h0)!=words(h1)),
                    controlsDiffer=int(z0!=z1),more=int(sa['hits']<sb['hits']),
                    less=int(sa['hits']>sb['hits']),newExact=int(sa['recovered']<sb['recovered']),
                    lostExact=int(sa['recovered']>sb['recovered']),
                    newControlDamage=int(sa['cleanChanged']<sb['cleanChanged']),
                    avoidedControlDamage=int(sa['cleanChanged']>sb['cleanChanged']))
        ref=mark(a,b)
        pred0=mark(a,words(h0))
        pred1=pred0 if h0==h1 else mark(a,words(h1))
        dif['gained']=len((pred1-pred0)&ref)
        dif['lost']=len((pred0-pred1)&ref)
        dif['newWrong']=len((pred1-pred0)-ref)
        dif['avoidedWrong']=len((pred0-pred1)-ref)
        groups=[name]
        if name not in lang:groups.append('RU')
        if tag!=name and tag!='eng':groups.append(name+'/'+tag)
        key=(name,hashlib.sha256((x+'\x00'+y).encode()).digest())
        if key not in unique:
            groups.append(name+'/unique')
            unique.add(key)
        for group in groups:
            totals[group+'/080'].update(sa)
            totals[group+'/090'].update(sb)
            paired[group].update(dif)
        for e in ref:
            i,j,r=e
            k=kind(a,e)
            cats=[k]
            if k in ('missing','extra','transpose','substitute','two','3+'):
                cats+=['letter','inTrain' if (a[i].lower(),r[0].lower()) in seen else 'novel']
                if len(r[0])<=4:cats.append('short')
            for group in groups:
                for cat in cats:
                    ns=detail[group][cat]
                    ns['n']+=1
                    ns['080']+=int(e in pred0)
                    ns['090']+=int(e in pred1)
                    ns['gain']+=int(e in pred1 and e not in pred0)
                    ns['loss']+=int(e in pred0 and e not in pred1)
        if idx%50000==0:print('rows',idx,flush=True)
    assert idx==sum(manifest['counts'].values())
    for name,c in manifest['counts'].items():
        assert totals[name+'/080']['rows']==totals[name+'/090']['rows']==c
    for name,p in paired.items():
        l,r=totals[name+'/080'],totals[name+'/090']
        assert l['errors']==r['errors'] and r['hits']-l['hits']==p['gained']-p['lost']
        assert r['wrong']-l['wrong']==p['newWrong']-p['avoidedWrong']
        assert r['cleanChanged']-l['cleanChanged']==p['newControlDamage']-p['avoidedControlDamage']
        for field in ('errors','hits'):
            key='n' if field=='errors' else '090'
            assert sum(v[key] for t,v in detail[name].items() if t not in ('inTrain','novel','letter','short'))==r[field]
    output=dict(protocol=sha(base/'frozen.json'),predictions={f:sha(base/(f+'.jsonl')) for f in names},
                totals=totals,paired=paired,details=detail)
    (base/'results.json').write_text(json.dumps(output,indent=2,sort_keys=True),encoding='utf-8')

if __name__=='__main__':aggregate()
