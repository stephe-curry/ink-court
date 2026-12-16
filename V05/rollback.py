"""Make a separate editable Unity checkout at a checkpoint, preserving the working tree."""
from pathlib import Path as P
import sys,shutil,os
os.chdir(P(__file__).resolve().parent)
name=sys.argv[1]
assert name in ('04','S1','S2','S3','S4a','S4','S5','S5b')
d=P('restore')/name/'Game'
d.mkdir(parents=True)
for part in ['Packages','ProjectSettings']:
 shutil.copytree(P('freeze/Game')/part,d/part)
shutil.copytree(P('freeze/Game/Assets') if name=='04' else P(name)/'source',d/'Assets')
print(d.resolve())
