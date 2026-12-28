"""Train only on earlier corpora and constructed domain cues."""
from pathlib import Path
import random,json,hashlib,collections,sys
base=Path('artifacts/real011')
def norm(s):return ' '.join(s.lower().split())
def prepare():
    rng=random.Random(8227)
    for filename,h in json.loads((base/'hold/plan.json').read_bytes())['sha256'].items():
        if filename.endswith('jsonl'):assert hashlib.sha256((base/'hold'/filename).read_bytes()).hexdigest()==h
    held={norm(json.loads(line)) for f in ('source','target') for line in (base/'hold'/(f+'.jsonl')).read_bytes().splitlines()}
    data=[]
    def add(label,s):
        if label!=None and 18<=len(s)<=1000 and norm(s) not in held:data.append([str(label),s])
    tag={'social_media':0,'subtitles':0,'news':4,'literature':4,'strategic_documents':2}
    for path in ('real090/input/MultidomainGold.json','real010/input/MultidomainGold.json'):
        for line in Path('artifacts',path).read_bytes().splitlines():
            r=json.loads(line)
            add(tag.get(r['domain']),r['source'])
    for filename in ['en_ewt','ru_gsd']:
        name=filename+'.conllu'
        raw=Path('artifacts/language-sources',name).read_bytes()
        assert hashlib.sha256(raw).hexdigest()==json.loads(Path('tests/sources.json').read_bytes())[name]['sha256']
        genre=''
        for s in raw.decode().splitlines():
            if s.startswith('# sent_id = '):genre=s.split(' = ')[1].split('-')[0]
            if s.startswith('# text = ') and rng.random()<.54:
                add(4 if filename=='ru_gsd' else {'weblog':4,'newsgroup':0,'answers':0,'email':2}.get(genre),s[9:])
    with Path('artifacts/real090/source.jsonl').open('rb') as f,Path('artifacts/real090/tags.jsonl').open('rb') as tags:
        for x,t in zip(f,tags,strict=True):
            if (b'GTC-EN' in t and rng.random()<.018 or b'GitHubTypoCorpusRu' in t):add(3,json.loads(x))
    # Short training prompts diversify the rare game and business cues.
    for category,parts in [
        (1,['ребят|сегодня|лол|ну что|почему|смотри','в рейде|наш танк|лут|на миде|фпс|хил|пинг|пати|дота|босс','снова|уже|просто|опять','пропал|лагает|в сети|не работает|готов|упал','!|??|лол|гг|афк|давай']),
        (1,['hey|we need|lets go|is your|our|yeah','tank|xp|loot|healer|raid|guild|respawn|boss|dps|fps|gg|dota|ranked','ready|here|in the game|too low|on the map|as usual','lol|wp|again|guys|afk|now']),
        (2,['добрый день|коллеги|уважаемые коллеги|прошу|направляем','подтвердите|документы|договор|согласование|заявку','по почте|в среду|к следующей встрече|до конца рабочего дня|во вложении']),
        (2,['dear team|please find|kindly|please review|regards','the attached|the new|the latest|my','invoice|payment|request|contract|agreement','for our next meeting|by tomorrow|as discussed|before the deadline'])]:
        for _ in range(600):add(category,' '.join(rng.choice(x.split('|')) for x in parts))
    rng.shuffle(data)
    print(collections.Counter(k for k,_ in data))
    (base/'train.jsonl').write_bytes(''.join(json.dumps(r)+'\n' for r in data).encode())
def train():
    sys.path.insert(0,'Train')
    from fit_natural import fit,np
    rows=np.fromfile(base/'styles.bin',dtype=np.uint8).reshape(-1,21)
    for i in range(5):fit(rows[:,1:],(rows[:,0]==i).astype(np.uint8),'style'+str(i),42,11)
if __name__=='__main__':(train if 'fit' in sys.argv else prepare)()
