from pathlib import Path
import json,re,random
r=random.Random(137)
a="qwertyuiop[]asdfghjkl;'zxcvbnm,."
b="йцукенгшщзхъфывапролджэячсмитьбю"
rows=[]
for lang in ['en','ru']:
 words=[l.split()[0] for l in Path('data/'+lang+'.txt').read_text(encoding="utf8").splitlines()]
 pool=[w for w in words[:6000] if re.fullmatch('[a-zа-я]{6,11}',w) and len(set(w))>=5]
 r.shuffle(pool)
 for group in range(3):
  for i,w in enumerate(pool[group*50:group*50+50]):
   hold=i>=33
   if group==0: x=w.translate(str.maketrans(a,b) if lang=='en' else str.maketrans(b,a))
   elif group==1:
    j=next(j for j in range(len(w)-2,0,-1) if w[j]!=w[j+1]) if hold else next(j for j in range(len(w)-1) if w[j]!=w[j+1])
    x=w[:j]+w[j+1]+w[j]+w[j+2:] if hold else w[:j]+w[j]+w[j:]
   else: x=w=[w,'https://test.invalid/'+w,w+'42','@'+w,'Xx'+w+'x'][i%5]
   rows.append(dict(group=group,lang=lang,hold=hold,input=x+' ',expected=w+' '))
assert len(set(x['input'] for x in rows))==300
Path('tests/sample.json').write_text(json.dumps(rows,ensure_ascii=False,indent=1),encoding='utf8')
