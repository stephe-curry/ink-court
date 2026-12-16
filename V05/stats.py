from pathlib import Path as P
import math,csv,sys,os
os.chdir(P(__file__).resolve().parent)
def quant(a,q):return sorted(a)[math.ceil(q*len(a))-1]
def summary(p):
 rows=list(csv.DictReader(p.open()))
 for k,name in enumerate(['idle','swing','crowd','turn','charge','end','all']):
  a=[r for r in rows if (k==6 or int(r['scene'])==k) and int(r['frame'])>=5]
  v=lambda field:[float(r[field]) for r in a]
  t=v('interval_ms')
  yield [p.parent.name,p.stem,name,len(t),*[round(quant(t,q),3) for q in [.5,.95,.99]],sum(i>25 for i in t),round(sum(v('feed_ticks'))/len(t)/10,2),round(sum(v('pose_ticks'))/len(t)/10,2),int(sum(v('alloc'))) or "NA",int(max(v('gc'))-min(v('gc'))),int(max(v('unity_bytes')))]
with open('metrics.csv','w') as f:
 w=csv.writer(f)
 w.writerow('stage,run,scene,n,p50_ms,p95_ms,p99_ms,gt25,mean_feed_us,mean_hero_us,feed_alloc_bytes,collections,peak_unity_bytes'.split(','))
 for p in sorted(P('.').glob('*/bench*.csv')):
  for r in summary(p):
   w.writerow(r)
   if r[2] in ['all','swing']:print(*r)
with open('metal.csv','w') as f:
 w=csv.writer(f)
 w.writerow('stage,run,n,p50,p95,p99,gt25,gpu95,gpuMax'.split(','))
 for p in sorted(P('.').glob('*/*.hud')):
  data=[l.split('metal-HUD: ')[1].split(',')[3:] for l in p.read_text().splitlines() if 'metal-HUD: ' in l][3:13]
  t,g=[],[]
  for a in data:
   for i in range(0,len(a)-1,2):
    try:x,y=float(a[i]),float(a[i+1])
    except ValueError:break
    t.append(x);g.append(y)
  if t:w.writerow([p.parent.name,p.stem,len(t),*[quant(t,q) for q in [.5,.95,.99]],sum(x>25 for x in t),quant(g,.95),max(g)])
