"""Learn when previous auto edits helped. Labels never use the new evaluation."""
import sys,json,hashlib,random,re
from pathlib import Path
sys.path.insert(0,"RealBench")
from metrics import words,mark
base=Path("artifacts/real011")
def fit_model():
    sys.path.insert(0,'Train')
    from fit_natural import fit,np
    rows=np.fromfile(base/'policy.bin',dtype=np.uint8).reshape(-1,34)
    print(len(rows),rows[:,0].sum())
    fit(rows[:,1:],rows[:,0],'policy',72,19)
def prepare():
    old=Path("artifacts/real010/previous")
    pins=json.loads((old/'report.json').read_bytes())['sha256']
    def read(name):
        file=old/(name+'.jsonl')
        with file.open("rb") as f:assert hashlib.file_digest(f,'sha256').hexdigest()==pins[file.name]
        with file.open("rb") as f:yield from map(json.loads,f)
    randomizer=random.Random(31011)
    lines=[]
    valid=re.compile('[a-z]+|[а-яё]+')
    for ((name,_),x,y,actual,clean) in zip(*(read(k) for k in ('tags','source','target','source-0.10.0','target-0.10.0')),strict=True):
        if name=='GTC-EN' and randomizer.random()>.24:continue
        for input_text,predicted,control in ((x,actual,False),(y,clean,True)):
            if not predicted:continue
            u=words(input_text)
            gold=set() if control else mark(u,words(y))
            for e in mark(u,words(predicted)):
                i,j,r=e
                if len(r)!=1 or j!=i+1:continue
                a,b=u[i].lower(),r[0].lower()
                if not 3<=len(a)<=17 or not 2<=len(b)<=20 or a==b or not valid.fullmatch(a+b):continue
                prev=u[i-1].lower() if i else ''
                if not valid.fullmatch(prev):prev=''
                lines.append('\t'.join([str(int(e in gold)),prev,a,b]))
    randomizer.shuffle(lines)
    print('decisions',len(lines))
    (base/'policy.tsv').write_bytes(('\n'.join(lines)+'\n').encode())
if __name__=="__main__":(fit_model if 'fit' in sys.argv else prepare)()
