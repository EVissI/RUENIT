"""Post hoc case/yo sensitivity check. Predictions and primary scores stay unchanged."""
import json
from collections import Counter,defaultdict
from freeze import base,sha
from evaluate import stream
from metrics import words,mark

def fold(s):
    return s.lower().replace("ё","е")
if __name__=="__main__":
    primary=json.loads((base/'results.json').read_bytes())
    for name,h in primary['predictions'].items():
        assert sha(base/(name+'.jsonl'))==h
    rows=defaultdict(Counter)
    for (name,tag),x,y,a,b,c,d in stream('tags','source','target','source-0.8.0','source-0.9.0','target-0.8.0','target-0.9.0'):
        raw=words(fold(x))
        goal=words(fold(y))
        ref=mark(raw,goal)
        for v,h,z in [('080',a,c),('090',b,d)]:
            if v=='080' or a!=b or c!=d:
                pred=set() if h is None else mark(raw,words(fold(h)))
                control=set() if z is None else mark(goal,words(fold(z)))
                onlyCase=0
                if z is not None:
                    gy=words(y)
                    for i,j,r in mark(gy,words(z)):
                        if j-i==1 and len(r)==1 and gy[i].lower()==r[0].lower():onlyCase+=1
                counts=Counter(rows=1,errors=len(ref),actions=len(pred),hits=len(pred&ref),
                               cleanEdits=len(control),cleanChanged=bool(control),caseOnly=onlyCase)
            rows[name+'/'+v].update(counts)
            if name in ('RUSpellRU','MultidomainGold','GitHubTypoCorpusRu'):rows['RU/'+v].update(counts)
    for k,r in rows.items():
        assert r['rows']==primary['totals'][k]['rows']
        print(k,r['hits'],r['errors'],r['actions'],r['caseOnly'],r['cleanEdits'],'%.3f %.3f'%(r['hits']*100/r['errors'],r['hits']*100/r['actions']))
    (base/'sensitivity.json').write_text(json.dumps(rows,indent=2,sort_keys=True),encoding='utf-8')
