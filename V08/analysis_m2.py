from pathlib import Path
from statistics import mean,median
from math import ceil
from itertools import combinations
import json,csv,base64
root=Path(__file__).resolve().parent
out=root/'Output'
data=json.loads((out/'features.json').read_text())
seeds=[11,27,53,89,137,211]
titles=['原地百剑','满场乱挥','墙角速杀','拔刀速杀','正常清场']
names=['暮紫霞橙','碧海暖沙','钴蓝霜白','苔绿藤黄','寒江朱砂','烟雨焦金']
def groups(mode):
    return [[f'{mode}_P{p}_{s}' for s in seeds[:4 if mode=='A' else 6]] for p in range(5)]
assert set(data)=={k for m in 'AB' for row in groups(m) for k in row}
def eta(mode,feature):
    cells=[[data[k][feature] for k in row] for row in groups(mode)]
    def center(xs):return list(map(mean,zip(*xs)))
    def dist(x,y):return sum((a-b)**2 for a,b in zip(x,y))
    allcells=sum(cells,[])
    mu=center(allcells)
    total=sum(dist(x,mu) for x in allcells)
    def ratio(rows):return sum(len(row)*dist(center(row),mu) for row in rows)/total
    return ratio(cells),ratio(zip(*cells))
def spread(row):
    return mean(.5*sum(abs(x-y) for x,y in zip(data[a]['hues'],data[b]['hues'])) for a,b in combinations(row,2))
def pct(x):return f'{x*100:.1f}%'
def image(path):return 'data:image/png;base64,'+base64.b64encode(path.read_bytes()).decode()
def p95(x):return sorted(x)[ceil(len(x)*.95)-1]
if __name__=='__main__':
 print(eta('A','gray'),mean(spread(r) for r in groups('B')[1:]))
 for key in ['cpu','gpu','window','bake']:
    a=[d[key] for d in data.values()]
    print(key,median(a),p95(a),max(a))
 for r in groups('B'):
    print([('%d%d %.2f %.2f'%(data[k]['style'],data[k]['layout'],max(data[k]['hues']),data[k]['white'])) for k in r])
