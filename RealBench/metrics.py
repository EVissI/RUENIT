"""Word edits in source coordinates. No access to predictions during reference alignment."""
import re
from collections import Counter

token=re.compile(r'[^\W\d_]+|\d+')
def words(s):
    return tuple(token.findall(s))

def edits(a,b):
    if a==b:return set()
    k=0
    while k<min(len(a),len(b)) and a[k]==b[k]:k+=1
    i,j=len(a),len(b)
    while min(i,j)>k and a[i-1]==b[j-1]:
        i-=1
        j-=1
    x,y=a[k:i],b[k:j]
    n,m=len(x),len(y)
    if n<=1 or m<=1:return {(k,i,y)}
    d=[list(range(m+1))]
    for p,s in enumerate(x,1):
        row=[p]
        prev=d[-1]
        for q,t in enumerate(y,1):
            row.append(min(prev[q-1]+(s!=t),prev[q]+1,row[-1]+1))
        d.append(row)
    steps=[]
    while n or m:
        if n and m and x[n-1]==y[m-1]:
            n-=1
            m-=1
            op='='
        elif n and m and d[n][m]==d[n-1][m-1]+1:
            n-=1
            m-=1
            op='R'
        elif n and d[n][m]==d[n-1][m]+1:
            n-=1
            op='D'
        else:
            assert m and d[n][m]==d[n][m-1]+1
            m-=1
            op='I'
        steps.append((op,n,m))
    out=set()
    active=False
    for op,n,m in [*reversed(steps),('=',len(x),len(y))]:
        if active and (op=='=' or op=='R' and replaced):
            out.add((k+start,k+n,y[begin:m]))
            active=False
        if op!='=':
            if not active:
                active=True
                replaced=False
                start,begin=n,m
            replaced|=op=='R'
    return out

def apply(src,changes):
    out=[]
    prev=0
    for i,j,target in sorted(changes):
        assert prev<=i<=j<=len(src)
        out.extend(src[prev:i])
        out.extend(target)
        prev=j
    return tuple(out)+src[prev:]

def distance(a,b):
    # Optimal string alignment with adjacent transpositions.
    prev=list(range(len(b)+1))
    for i,s in enumerate(a,1):
        row=[i]
        for j,t in enumerate(b,1):
            cost=min(prev[j]+1,row[-1]+1,prev[j-1]+(s!=t))
            if i>=2 and j>=2 and a[i-2]==t and b[j-2]==s:
                cost=min(cost,older[j-2]+1)
            row.append(cost)
        older,prev=prev,row
    return prev[-1]
def kind(a,edit):
    i,j,r=edit
    if j-i!=1 or len(r)!=1:return 'span'
    s,t=a[i].lower(),r[0].lower()
    if s==t:return 'case'
    s,t=s.replace('ё','е'),t.replace('ё','е')
    if s==t:return 'yo'
    if not (re.fullmatch('[a-z]+',s+t) or re.fullmatch('[а-я]+',s+t)):return 'other'
    if abs(len(s)-len(t))>2:return '3+'
    dist=distance(s,t)
    if dist>=3:return '3+'
    if dist==2:return 'two'
    if len(s)<len(t):return 'missing'
    if len(s)>len(t):return 'extra'
    return 'transpose' if sum(u!=v for u,v in zip(s,t))==2 else 'substitute'

def mark(a,b):
    changes=edits(a,b)
    assert apply(a,changes)==b
    return changes
def score(x,y,h,c):
    a,b,p,q=map(words,(x,y,h,c))
    ref=mark(a,b)
    pred=mark(a,p)
    control=mark(b,q)
    tp=len(ref&pred)
    return Counter(rows=1,errors=len(ref),actions=len(pred),hits=tp,wrong=len(pred)-tp,
                   affected=int(bool(ref)),recovered=int(bool(ref) and b==p),literalNeed=int(x!=y),
                   literalOK=int(x!=y and h==y),literalAll=int(h==y),
                   cleanChanged=int(bool(control)),cleanEdits=len(control),cleanWords=len(b),
                   unchangedInput=int(not ref),harmedInput=int(not ref and bool(pred)),
                   changed=int(bool(pred)),better=int(len(mark(p,b))<len(ref)),
                   worse=int(len(mark(p,b))>len(ref)))
if __name__=="__main__":
    from itertools import product
    samples=[t for n in range(6) for t in product('ab',repeat=n)]
    for a in samples:
        for b in samples:
            assert apply(a,edits(a,b))==b
    assert edits(words('a b c d'),words('a x y d'))=={(1,2,('x',)),(2,3,('y',))}
    assert edits(words('ab z'),words('a b z'))=={(0,1,('a','b'))}
    assert edits(words('x c d y'),words('x cd y'))=={(1,3,('cd',))}
    assert kind(('a',),(0,1,('ba',)))=='missing'
    assert kind(('ab',),(0,1,('ba',)))=='transpose'
    assert kind(('abcd',),(0,1,('dcba',)))=='3+'
    assert kind(('abc',),(0,1,('bacd',)))=='two'
    assert kind(('ё',),(0,1,('Е',)))=='yo'
    assert score('a b','a c','a d','a c')['wrong']==1
    print(len(samples)**2,"alignments verified")
