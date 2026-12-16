from pathlib import Path as P
import hashlib, shutil,json
dst=P('V05/freeze')
def hashes(root):
 return {str(f.relative_to(root)):hashlib.sha256(f.read_bytes()).hexdigest() for d in items for f in ([root/d] if (root/d).is_file() else sorted((root/d).rglob('*'))) if f.is_file()}
items=[P(x) for x in ['Game/Assets','Game/Packages','Game/ProjectSettings','Art','文档','Builds/InkCourt04.app','Logs/Review04','Logs/build04.log','Logs/review04.log']]+list(P('.').glob('*.md'))+list(P('Builds').glob('*.mp4'))
file=dst/'sha256.json'
if not file.exists():
 for d in items:
  (dst/d).parent.mkdir(exist_ok=True,parents=True)
  (shutil.copytree if d.is_dir() else shutil.copy2)(d,dst/d)
 file.write_text(json.dumps(hashes(P('.')),ensure_ascii=False,indent=1))
h=json.loads(file.read_text())
assert h==hashes(dst)
live=hashes(P('.'))
diff=sorted(k for k in set(live)|set(h) if h.get(k)!=live.get(k))
assert all(k.startswith('Game/Assets/') or k=='README.md' for k in diff),diff
print(len(h),'frozen hashes verified. Working changes:',diff)
