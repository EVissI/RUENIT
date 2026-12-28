"""Supplementary check for complete string overlap with local language resources."""
from pathlib import Path
from collections import Counter,defaultdict
import bz2,gzip,hashlib,json
from freeze import base,sha
from evaluate import stream

folder=Path('artifacts/language-sources')
files=json.loads(Path('tests/sources.json').read_bytes())
digests={key:files[key]['sha256'] for key in ('rus.bz2','eng.bz2','en_ewt.conllu','ru_gsd.conllu')}
digests.update({
    'rus_sentences.tsv.bz2':'5a1c3d7d01e26decf2f81fdd8b0a9de82e52b304d4cfea7767f575e8366d7a33',
    'eng_sentences.tsv.bz2':'3de4dfae557e97f78f579501f465af0623981aa51bcc56254277196c7258c347',
    'holdout.gz':'2ff4aa8999c911ffec7972ddf70359f220b3da184b731f3649f68b1391e19341'
})

def resources():
    for name,digest in digests.items():
        path=folder/name
        assert sha(path)==digest
        if name.endswith('.bz2'):
            with bz2.open(path,'rt',encoding='utf-8') as f:
                for s in f:yield s.split('\t')[2]
        elif name.endswith('.gz'):
            with gzip.open(path) as f:
                for row in map(json.loads,f):
                    if row['lang'] in ('ru','en'):yield row['text']
        else:
            with path.open(encoding='utf-8') as f:
                for s in f:
                    if s.startswith('# text = '):yield s[9:]

def digest(s):
    return hashlib.sha256(' '.join(s.lower().split()).encode()).digest()[:16]
wanted={digest(s) for x,y in stream('source','target') for s in (x,y)}
found=set()
for n,s in enumerate(resources(),1):
    h=digest(s)
    if h in wanted:found.add(h)
stats=defaultdict(Counter)
for (name,tag),x,y in stream('tags','source','target'):
    hits=stats[name]
    hits['raw']+=int(digest(x) in found)
    hits['target']+=int(digest(y) in found)
    hits['changedRaw']+=int(x!=y and digest(x) in found)
    hits['changedBoth']+=int(x!=y and digest(x) in found and digest(y) in found)
print(n,dict(stats))
(base/'overlap.json').write_text(json.dumps(dict(sources=digests,n=n,counts=stats),indent=2),encoding='utf-8')
