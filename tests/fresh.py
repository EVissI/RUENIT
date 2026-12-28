"""Independent regression sample for the released dictionary, using ranks 6001-20000."""
from pathlib import Path
import random,json,re

rng=random.Random(20261226)
en="qwertyuiop[]asdfghjkl;'zxcvbnm,."
ru="йцукенгшщзхъфывапролджэячсмитьбю"
rows=[]
for lang in ["ru","en"]:
    lexicon=Path(f"data/{lang}.txt").read_text(encoding="utf-8").splitlines()
    words=[line.split()[0] for line in lexicon[6000:20000]]
    words=[w for w in words if re.fullmatch("[a-zа-я]{5,12}",w) and len(set(w))>=4]
    for i,word in enumerate(rng.sample(words,300)):
        group=i//100
        expected=word
        if group==0:
            typed=word.translate(str.maketrans(en,ru) if lang=="en" else str.maketrans(ru,en))
        elif group==1:
            j=rng.choice([k for k in range(1,len(word)-1) if word[k]!=word[k+1]])
            typed=word[:j]+word[j+1]+word[j]+word[j+2:]
        else:
            typed=expected=[word,word.capitalize(),word+"@example.invalid","/"+word,word+"-v2"][i%5]
        rows.append(dict(group=group,lang=lang,hold=True,input=typed+" ",expected=expected+" "))
assert len(set(row["input"] for row in rows))==600
root=Path("artifacts/fresh")
(root/"tests").mkdir(parents=True,exist_ok=True)
(root/"fixtures").mkdir(exist_ok=True)
(root/"fixtures/cases.json").write_bytes(Path("fixtures/cases.json").read_bytes())
(root/"tests/sample.json").write_text(json.dumps(rows,ensure_ascii=False,indent=1),encoding="utf-8")
