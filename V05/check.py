import csv,hashlib,os
from pathlib import Path as P
os.chdir(P(__file__).resolve().parent)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
with open('checks.csv','w') as f:
 w=csv.writer(f)
 w.writerow(['stage','pass','fail','images_identical','audio_identical','trace_sha256','bytes','status'])
 for name in ['original','rebuilt','S1','S2','S3','S4a','S4','S5','S5b','Control','Candidate']:
  d=P(name)
  if not (d/'review.log').exists():continue
  out=next((d/'Logs').glob('Review*'))
  log=(d/'review.log').read_text()
  photos=list(out.glob('*.png'))
  same=sum(sha(p)==sha(P('freeze/Logs/Review04')/p.name) for p in photos)
  raw=out/'effects.raw'
  app=next((d/'Builds').glob('*.app'))
  files=sum(p.stat().st_size for p in app.rglob('*') if p.is_file())
  trace=out/'events.csv'
  status='crash' if 'Native Crash' in log else 'shutdown' if 'CodeReloadManager destroyed' in log else 'pending'
  w.writerow([name,log.count('PASS '),log.count('FAIL '),same,raw.exists() and sha(raw)==sha(P('freeze/Logs/Review04/effects.raw')),sha(trace) if trace.exists() else '',files,status])
  if (d/'bench.csv').exists():
   rows=list(csv.DictReader((d/'bench.csv').open()))
   a=[r for r in rows if int(r['scene'])==1 and int(r['frame'])<=57]
   print(name,'first three',sum(int(r['full']) for r in a)-1,sum(int(r['samples']) for r in a))
