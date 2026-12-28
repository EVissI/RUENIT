"""CSpell software-terms, Street Side Software (MIT), revision 04b42068da706e029e7bb20539ccceace7d5216a."""
import hashlib,re
from pathlib import Path
src=Path('artifacts/real010/input/cspell')
pins={'coding-terms':'559764adc73104e13b69f85cc59a3039ee5b9e5b712d31fd2840e86ba0990e8f',
      'computing-acronyms':'d561a54ff81ebac98e2563f371ed6629768a57344e46907c18c8c06ce87d3d1e',
      'software-services':'4125c5bd54e9435111dcb3d9c4f00b2998f391ea6421aac057287e5d23c6ff1f',
      'software-terms':'0d3422b3b4a6ed3fc83cf38af67c665b97bb06f0db5db018f5478453cad12800',
      'software-tools':'ca8c70256dc3774b954bd9e81209bb71e559d7fe814a1922fbd8d80178100231'}
terms=set()
for k,digest in pins.items():
    data=(src/(k+'.txt')).read_bytes()
    assert hashlib.sha256(data).hexdigest()==digest
    for line in data.decode().splitlines():
        word=line.partition('#')[0].strip().lower()
        if re.fullmatch('[a-z]{3,24}',word):terms.add(word)
Path('data/technical.txt').write_bytes(('\n'.join(sorted(terms))+'\n').encode())
print(len(terms),'technical words')
