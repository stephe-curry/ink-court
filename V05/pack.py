import secrets,shutil,json,hashlib,os
from pathlib import Path as P
os.chdir(P(__file__).resolve().parent)
dest=P('盲测')
dest.mkdir(exist_ok=True)
key=P('.揭盲/分组.json')
key.parent.mkdir(exist_ok=True)
players=['Control','Candidate']
secrets.SystemRandom().shuffle(players)
mapping={}
def hashes(app):return {str(f.relative_to(app)):hashlib.sha256(f.read_bytes()).hexdigest() for f in app.rglob('*') if f.is_file()}
for letter,version in zip('AB',players):
 d=P(version)
 s=(d/'review.log').read_text()
 assert s.count('PASS ')==68 and 'FAIL ' not in s and 'Native Crash' not in s
 assert (d/'exit.txt').read_text().strip().endswith('review 0')
 app=next((d/'Builds').glob('*.app'))
 target=dest/('庭院 '+letter+'.app')
 shutil.copytree(app,target,symlinks=True)
 assert hashes(app)==hashes(target) and os.access(target/'Contents/MacOS/InkCourt',os.X_OK)
 mapping[letter]=dict(source=version,sha256=hashes(target))
with key.open('x') as f:json.dump(mapping,f,ensure_ascii=False)
key.chmod(0o600)
print('Two anonymous players verified')
