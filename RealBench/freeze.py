"""Verify the frozen releases and publisher data. Write inputs before running either version."""
from pathlib import Path
from collections import Counter
import csv, gzip, hashlib, json, zipfile, sys

base=Path("artifacts/real090")
files=base/"input"
releases={
    "0.8.0":"a5565e7f1a69fdbdddf84618b9db835439889bbdd0b82eb59a1660b580adca8d",
    "0.9.0":"7067b82404c098ac3c0e1431e8dc4c094f47bbea1490b052411a5282d36d5ba2"
}
expected={
    "RUSpellRU.json":"e6435c9b0d0b78efea114856f9ba3ea7f89e3733d293e247edbb407b5f64d9c9",
    "MultidomainGold.json":"2c47560599de3ac3e2d644abd40d413c9d5480837ebbf9b7c4c2c064029427c0",
    "GitHubTypoCorpusRu.json":"d4164a611083ae915da2fe39b6e47cd6bff5bb3882a34518111fbce05147ac90",
    "TOEFL-Spell.tsv":"5c10e36886fdba25e4c78ace49c0ade6a97fe87ac1f1d9f7d50efac784eccb05",
    "gtc.jsonl.gz":"98219d275a49ad28fca832891876c255581b890d893b6d9c974ceb454ba2909d",
}
train=Path("artifacts/boost/input.tsv")
def sha(f):
    with f.open("rb") as stream:
        return hashlib.file_digest(stream,"sha256").hexdigest()
def dumps(s):
    return json.dumps(s,ensure_ascii=False,separators=(',',':'))+"\n"
def norm(s):
    return s.replace("\r\n","\n").replace("\r","\n")
def pairs():
    for name in list(expected)[:3]:
        with (files/name).open("rb") as src:
            for d in map(json.loads,src):
                yield name[:-5],d["domain"],d["source"],d["correction"]
    with (files/"TOEFL-Spell.tsv").open(encoding="utf-8-sig",newline="") as src:
        reader=csv.reader(src,delimiter='\t',quoting=csv.QUOTE_NONE)
        assert next(reader)==['Filename','OffsetSpan','Misspelling','Type','Correction']
        for _,_,x,tag,y in reader:
            yield 'TOEFL-Spell',tag,x,y
    with gzip.open(files/"gtc.jsonl.gz") as src:
        for record in map(json.loads,src):
            for e in record["edits"]:
                if e['src']['lang']=='eng' and e.get('is_typo') is True:
                    yield "GTC-EN","eng",e["src"]["text"],e["tgt"]["text"]
def inputs():
    counts=Counter()
    with (base/'source.jsonl').open('w',encoding='utf-8',newline='\n') as raw, \
         (base/'target.jsonl').open('w',encoding='utf-8',newline='\n') as gold, \
         (base/'tags.jsonl').open('w',encoding='utf-8',newline='\n') as tags:
        for name,domain,x,y in pairs():
            counts[name]+=1
            raw.write(dumps(norm(x)))
            gold.write(dumps(norm(y)))
            tags.write(dumps([name,domain]))
    assert [counts[k] for k in ('RUSpellRU','MultidomainGold','GitHubTypoCorpusRu','TOEFL-Spell')]==[2008,4107,868,6233]
    assert counts['GTC-EN']>200000
    return counts

def validate():
    assert sys.flags.optimize==0
    for name,digest in expected.items():
        assert sha(files/name)==digest,name
    hashes={}
    for v,h in releases.items():
        root=Path('artifacts/RUENIT-'+v)
        pack=Path(str(root)+'-win-x64.zip')
        assert sha(pack)==h,v
        with zipfile.ZipFile(pack) as z:
            names={'Core.dll'}|{f.relative_to(root).as_posix() for f in (root/'data').rglob('*') if f.is_file()}
            assert names=={i for i in z.namelist() if i=='Core.dll' or i.startswith('data/') and not i.endswith('/')}
            for i in sorted(names):
                assert z.read(i)==(root/i).read_bytes(),i
                hashes[v+'/'+i]=sha(root/i)
        for i in ('Core.dll','RealBench.dll'):
            hashes[v+'/runner/'+i]=sha(base/('r'+v)/i)
        assert hashes[v+'/Core.dll']==hashes[v+'/runner/Core.dll']
    assert sha(train)=='e83df37784273f0f16f7ec85f5c6a61678d213e29ee19fc1ffddef26d0b90177'
    return hashes

def manifest(counts):
    return dict(counts=counts,datasets=expected,archives=releases,products=validate(),training=sha(train),
                streams={f:sha(base/(f+'.jsonl')) for f in ('source','target','tags')},
                protocol={f:sha(Path('RealBench')/f) for f in ('Protocol.md','freeze.py','Program.cs','RealBench.csproj','metrics.py')})
def check():
    m=json.loads((base/'frozen.json').read_bytes())
    assert m==manifest(m['counts'])
    return m
if __name__=="__main__":
    if "--check" in sys.argv:
        print("Verified",check()["counts"])
    else:
        validate()
        counts=inputs()
        print(counts)
        with (base/'frozen.json').open('x',encoding='utf-8',newline='\n') as f:
            json.dump(manifest(counts),f,ensure_ascii=False,indent=2,sort_keys=True)
        print(sha(base/'frozen.json'))
