"""Build local data from verified FrequencyWords 2018 files. CC BY-SA 4.0."""
from pathlib import Path
import hashlib, re
source = {
    "ru": ("32dfd94138aea2667ec455dcc8512029e39bd4b8ea70b09410d569b69d511a30",105000,260000,"[а-яё]{3,32}"),
    "en": ("7fea67ab954e2c01df6c608c9826e594cf36f8823b3243554f88245fb75dc506",75000,160000,"[a-z]{3,32}"),
}
noise = set("""teh adn hte wierd recieve привеет спасбо привееет расказать очен здраствуй извени хоршо
definately becuase thier tomorow зделать спосибо writting definetely helloo""".split())
extra = []
reserve = []
for lang,(digest,limit,end,pattern) in source.items():
    # https://raw.githubusercontent.com/hermitdave/FrequencyWords/master/content/2018/{lang}/{lang}_full.txt
    raw = Path(f"artifacts/spelling/{lang}.full").read_bytes()
    if hashlib.sha256(raw).hexdigest()!=digest or not raw.startswith(Path(f"data/{lang}.txt").read_bytes()):
        raise ValueError(f"{lang} data mismatch")
    for i,line in enumerate(raw.decode().splitlines()[50000:end],50000):
        w,freq = line.split()
        if not re.fullmatch(pattern,w) or w in noise:
            continue
        if i<limit: extra.append(f"{w} {int(freq)}\n")
        else: reserve.append(w+"\n")
for name,rows in [("extended",extra),("reserve",reserve)]:
    Path(f"data/{name}.txt").write_bytes("".join(rows).encode())
    print(name,len(rows))
