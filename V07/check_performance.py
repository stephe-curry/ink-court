import csv,math,os
from pathlib import Path as P
os.chdir(P(__file__).resolve().parent.parent)
for version in ('Test06','Test07'):
 d=P('V05')/version
 files=list(d.glob('benchWash*.csv')) or [d/'bench.csv']
 rows=[r for f in files for r in csv.DictReader(f.open()) if int(r['frame'])>=5]
 def values(field):return sorted(float(r[field]) for r in rows)
 print(version,len(rows),'feed us',round(sum(values('feed_ticks'))/len(rows)/10,2),'peak',int(max(values('unity_bytes'))))
 t=[];g=[]
 for f in files:
  path=f.with_suffix('.hud')
  if not path.exists():continue
  for line in [l for l in path.read_text().splitlines() if 'metal-HUD: ' in l][3:13]:
   cols=line.split('metal-HUD: ')[1].split(',')[3:]
   for x,y in zip(cols[0::2],cols[1::2]):
    try:x,y=float(x),float(y)
    except ValueError:continue
    t.append(x);g.append(y)
 if t:print('n',len(t),'long',sum(x>25 for x in t),'P95/P99/GPU95',*[sorted(a)[math.ceil(len(a)*q)-1] for a,q in ((t,.95),(t,.99),(g,.95))])
