"""Independent whole-record check using regex separators, without the edit aligner."""
from collections import Counter,defaultdict
from contextlib import ExitStack
from pathlib import Path
import re, json
from freeze import sha,base,check

def normalize(s):
    return ' '.join(re.findall(r'[^\W\d_]+|\d+',s))

if __name__=='__main__':
    m=check()
    results=json.loads((base/'results.json').read_bytes())
    assert results['protocol']==sha(base/'frozen.json')
    names=['tags','source','target','source-0.8.0','source-0.9.0','target-0.8.0','target-0.9.0']
    for name in names[3:]:
        assert sha(base/(name+'.jsonl'))==results['predictions'][name]
    counters=defaultdict(Counter)
    changes=Counter()
    with ExitStack() as stack:
        src=[stack.enter_context((base/(s+'.jsonl')).open('rb')) for s in names]
        for lines in zip(*src,strict=True):
            (corpus,_),x,y,a,b,c,d=map(json.loads,lines)
            changes[corpus]+=a!=b
            for tag,h,z in [('080',a,c),('090',b,d)]:
                h=x if h is None else h
                z=y if z is None else z
                u,v=normalize(x),normalize(y)
                t=counters[corpus+'/'+tag]
                t['rows']+=1
                t['affected']+=u!=v
                t['recovered']+=u!=v and normalize(h)==v
                t['cleanChanged']+=normalize(z)!=v
                t['literalAll']+=h==y
                t['literalOK']+=x!=y and h==y
                t['cleanWords']+=len(v.split())
                t['changed']+=normalize(h)!=u
    for name,n in m['counts'].items():
        assert changes[name]==results['paired'][name]['anyOutput']
        for k in ('080','090'):
            sub=name+'/'+k
            assert counters[sub]['rows']==n
            for key,val in counters[sub].items():
                assert val==results['totals'][sub][key],(sub,key)
    print("All corpus counts, inputs, whole-record rates, outputs and release hashes verified.")
