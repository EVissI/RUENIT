"""Learn to keep or replace a token, with or without one or two future words."""
from pathlib import Path
import random,re,sys
out=Path('artifacts/real012')
r=random.Random(631087)
def prepare():
    rows=[]
    def add(seq):
        a,b,w,c,d,y=seq
        if not (3<=len(w)<=17 and 3<=len(y)<=19 and re.fullmatch('[a-z]+|[а-яё]+',w+y)):return
        if r.random()<.54:c=d=''
        elif r.random()<.5:d=''
        rows.append('\t'.join([a,b,w,c,d,y]))
    for line in Path('artifacts/real010/train.tsv').read_text('utf8').splitlines():
        t=line.split('\t')
        if len(t)!=6:continue
        a,b,w,c,d,y=t
        add(t)
        if w!=y and r.random()<.32:add([a,b,y,c,d,y])
        if len(y)<5 or len(y)>16:continue
        if r.random()<(.72 if y[0]>'z' else .43):
            i=r.randrange(len(y)-1)
            if r.random()<.67:bad=y[:i]+y[i+2:]
            else:
                j=r.randrange(i+1,len(y))
                bad=y[:i]+y[i+1:j]+y[j+1:]
            add([a,b,bad,c,d,y])
        if r.random()<.27:
            i=r.randrange(len(y))
            bad=y[:i]+y[i+1:] if r.random()<.6 else y[:i]+y[i]+y[i:]
            add([a,b,bad,c,d,y])
    # Independent context windows and a second distribution of keyboard slips.
    for line in Path('artifacts/boost/input.tsv').open(encoding='utf8'):
        if r.random()>.108:continue
        a,b,_,c,d,y=line.rstrip('\n').split('\t')
        if len(y)<5 or len(y)>16:continue
        alphabet='йцукенгшщзхъфывапролджэячсмитьбюё' if y[0]>'z' else 'qwertyuiopasdfghjklzxcvbnm'
        if not set(y)<=set(alphabet):continue
        i=r.randrange(1,len(y)-1) if r.random()<.78 else r.randrange(len(y)-1)
        j=r.randrange(len(y)-1)
        k=r.randrange(12)
        def neighbor(ch):return alphabet[(alphabet.index(ch)+r.choice([-1,1]))%len(alphabet)]
        if k<3:w=y[:i]+y[i+2:]
        elif k==3:w=y[:i]+y[i+1:]
        elif k==4:w=y[:i]+neighbor(y[i])+y[i+1:]
        elif k==5:w=y[:i]+y[i]+y[i:]
        elif k==6:w=y[:i]+y[i:i+2][::-1]+y[i+2:]
        elif k==7:
            t=y[:i]+y[i+1:]
            w=t[:j]+neighbor(t[j])+t[j+1:]
        elif k==8:
            w=''.join(ch for idx,ch in enumerate(y) if idx not in (i,j))
        else:w=y
        add([a,b,w,c,d,y])
    r.shuffle(rows)
    print(len(rows))
    (out/'train.tsv').write_bytes(('\n'.join(rows)+'\n').encode())
def train():
    sys.path.insert(0,'Train')
    from fit_natural import fit,np
    data=np.memmap(out/'features.bin',dtype=np.uint8,mode='r').reshape(-1,68)
    idx=np.flatnonzero(data[:,4]==0)
    cut=idx[len(idx)*4//5]
    print('training',len(idx),len(data),cut,flush=True)
    model=fit(data[:cut,1:],data[:cut,0],'union',148,31)
    items=data[cut:]
    scores=model.predict(items[:,1:],raw_score=True,num_threads=5)
    groups=np.flatnonzero(items[:,4]==0)
    cases=[]
    for i,end in zip(groups,list(groups[1:])+[len(items)]):
        best=i+1+int(np.argmax(scores[i+1:end]))
        second=max(scores[i:best].max(),scores[best+1:end].max(initial=-1e9))
        meta=np.clip(np.floor(128+8*np.array([scores[best],scores[best]-second,scores[best]-scores[i]])),0,255)
        cases.append([*items[best],*meta])
    cases=np.array(cases,dtype=np.uint8)
    fit(cases[:,1:],cases[:,0],'decision',84,19)
if __name__=='__main__':(train if 'fit' in sys.argv else prepare)()
