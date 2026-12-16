from pathlib import Path as P
import json,hashlib,re,os
os.chdir(P(__file__).resolve().parent.parent)
def sha(f):return hashlib.sha256(f.read_bytes()).hexdigest()
for k,h in json.loads(P('V07/基线/sha256.json').read_text()).items():
 assert sha(P('V07/基线')/k)==h
 if k.startswith('V05/'):assert sha(P(k))==h
test=P('V05/Test07/Logs/Review07')
s=P('V05/Test07/review.log').read_text()
assert 'FAIL ' not in s and 'Exception:' not in s
assert sha(test/'events.csv')==sha(P('V05/Test06/Logs/Review06/events.csv'))
assert sha(test/'effects.raw')==sha(P('V05/Play06/Logs/Review06/effects.raw'))
print(s.count('PASS '),'checks')
for line in s.splitlines():
 if line.startswith(('WASH','FINISH','CLEAN')):
  area,size,peak=map(int,re.search(r'area=(\d+)/(\d+) peak=(\d+)',line).groups())
  print(line,round(100*area/size,2),'%')
assert (test/'finish.png').exists()
