from pathlib import Path as P
import sys,shutil,os,subprocess as sp,hashlib
os.chdir(P(__file__).resolve().parent)
root=P.cwd()
unity=P('/Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents')
src=P('Game/Assets')
def patch(f,a,b):
 p=src/(f+'.cs')
 s=p.read_text()
 assert a in s,a
 p.write_text(s.replace(a,b))
def stage(d,release=False):
 d.mkdir()
 shutil.copytree('../Game/Assets',d/'source')
 shutil.copytree(d/'source',src,dirs_exist_ok=True)
 if release:
  (src/'Probe.cs').unlink(missing_ok=True)
  return
 shutil.copy('Probe.cs',src)
 shutil.copy('Probe.cs',d)
 if (src/'CourtWash.cs').exists():
  patch('Probe','    IEnumerator Audit(){',P('../V07/WashReview.txt').read_text()+'    IEnumerator Audit(){')
  patch('CourtWash','    public void Dispose()',"""    public string Stats(){
        int area=0,peak=0;
        var pixels=sheet.GetRawTextureData<byte>();
        foreach(byte v in pixels){if(v>32)area++;peak=Max(peak,v);}
        return $"{mass} area={area}/{pixels.Length} peak={peak}";
    }
    public void Dispose()""")
 patch('CourtUI','Directory.CreateDirectory(ReviewPath(""));','''Directory.CreateDirectory(ReviewPath(""));
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-bench")>=0){yield return Bench();Application.Quit();yield break;}''')
 patch('CourtUI','        Application.Quit();','        yield return Audit();\n        Application.Quit();')
 patch('Court','        AnimateHero(dt,walk);','''        long beginPose=System.Diagnostics.Stopwatch.GetTimestamp();
        AnimateHero(dt,walk);
        ticks+=System.Diagnostics.Stopwatch.GetTimestamp()-beginPose;''')
 patch('Court','        me.rig.CommitMeshes();','        long submit=System.Diagnostics.Stopwatch.GetTimestamp();me.rig.CommitMeshes();')
 patch('Court','        trail?.Redraw();','        trail?.Redraw();ticks+=System.Diagnostics.Stopwatch.GetTimestamp()-submit;')
 patch('Court','        CameraPose(dt);\n    }\n    void CameraPose','        CameraPose(dt);State(dt,walk);\n    }\n    void CameraPose')
 patch('Combat','float time=Lerp(start','sampleCount++;float time=Lerp(start')
 patch('Combat','trail.Add(ink,phase);','trail.Add(ink,phase);if(i==steps&&t<=cut.exit){gotTip=true;auditTip=tip;auditInk=ink;}')
 patch('Combat','me.rig.FollowThrough(', 'TipError();me.rig.FollowThrough(')
 patch('Combat','me.rig.Hero(','poses++;me.rig.Hero(')
 patch('Foley','        source.PlayOneShot','        trace?.WriteLine($"S,{frame},{kind},{attackIndex}");\n        source.PlayOneShot')
 if (src/'CourtWash.cs').exists():
  patch('CourtUI','        yield return Audit();','        yield return Audit();yield return WashReview();')
def build(d):
 sp.run([unity/'MacOS/Unity','-batchmode','-quit','-projectPath',root/'Game','-executeMethod','CourtBuild.Mac','-logFile',root/d/'build.log'],check=True,timeout=360)
 shutil.move('Builds',d/'Builds')
def play(d,mode):
 app=next((d/'Builds').glob('*.app'))
 log=root/d/(mode+'.log')
 args=['-inkClip'] if mode=='review' else ['-bench']+(['-syncTest'] if 'sync' in mode else [])
 r=sp.run([app/'Contents/MacOS/InkCourt','-inkReview',*args,'-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',log],timeout=140)
 s=log.read_text()
 print(d,mode,r.returncode,s.count('PASS '),[x for x in s.splitlines() if x.startswith(('FAIL','TRIPLE','BENCH'))],flush=True)
 (d/'exit.txt').open('a').write(f'{mode} {r.returncode}\n')
 assert 'FAIL ' not in s and 'Exception:' not in s
 out=next((d/'Logs').glob('Review*'))
 if mode!='review':
  (out/'bench.csv').rename(d/(mode+'.csv'))
 else:
  assert s.count('PASS ')>=68
  compare(d)
def compare(d):
 out=next((d/'Logs').glob('Review*'))
 def digest(f):return hashlib.sha256(f.read_bytes()).hexdigest()
 dif=[]
 with (d/'hashes.csv').open('w') as w:
  for f in sorted(P('original/Logs/Review04').glob('*')):
   a,b=digest(f),digest(out/f.name)
   if a!=b:dif.append(f.name)
   w.write(f'{f.name},{a},{b}\n')
 print(d,len(dif),'changed',dif[:3],flush=True)
 if out.name=='Review07':
  assert digest(out/'effects.raw')==digest(P('Play06/Logs/Review06/effects.raw'))
  if d.name=='Play07':
   assert all(digest(out/f.name)==digest(f) for f in P('Test07/Logs/Review07').glob('*.png') if f.name.startswith(('frame','turn','strike','recoil')))
 elif (out.parent/'Review06').exists() and d.name!='V06':
  assert 'effects.raw' in dif and (out/'effects.raw').stat().st_size==529200
  if d.name=='Play06':
   assert all(digest(out/f.name)==digest(f) for f in P('Test06/Logs/Review06').glob('*') if f.suffix in ('.png','.raw'))
 else:assert 'effects.raw' not in dif
 if d.name in ('S5b','Candidate'):
  assert all(digest(out/f.name)==digest(f) for f in P('S5/Logs/Review05').glob('*.png'))
 if d.name in ('Control','rebuilt','S1','S2'):assert not dif
 if (out/'events.csv').exists():
  assert digest(out/'events.csv')==digest(P('S1/Logs/Review05/events.csv'))
def hud(d,tag):
 with (d/(tag+'.hud')).open('w') as f:
  stream=sp.Popen(['/usr/bin/log','stream','--style','compact','--level','debug','--predicate','process == "InkCourt" AND eventMessage CONTAINS "HUD"'],stdout=f)
  try:
   os.environ.update(MTL_HUD_ENABLED="1",MTL_HUD_LOG_ENABLED="1")
   play(d,tag)
  finally:
   stream.terminate();stream.wait()
   os.environ.pop('MTL_HUD_ENABLED');os.environ.pop('MTL_HUD_LOG_ENABLED')
if __name__=='__main__':
 d=P(sys.argv[1])
 if not d.name.isascii() or not d.name.isalnum() or d.name!=str(d) or d.name in ('freeze','Game','Builds','original','rebuilt') and sys.argv[2:]!=['compare']:
  raise ValueError('Use a fresh alphanumeric run name')
 for cmd in sys.argv[2:]:
  if cmd in ('stage','release'):stage(d,cmd=='release')
  elif cmd.startswith('copy='):
   seed=cmd.split('=')[1]
   if seed not in ('S1','S2','S3','S4a','S4','S5','S5b','Control','Candidate','original','rebuilt'):raise ValueError(seed)
   d.mkdir()
   shutil.copytree(P(seed)/'Builds',d/'Builds',symlinks=True)
  elif cmd=='build':build(d)
  elif cmd=='sign':
   if d.name not in ('Control','Candidate','Play06','Play07'):raise ValueError(d)
   app=next((d/'Builds').glob('*.app'))
   sp.run(['codesign','--force','--deep','--sign','-',app],check=True)
   sp.run(['codesign','--verify','--deep','--strict',app],check=True)
  elif cmd=='compare':compare(d)
  elif cmd=='sync':
   for i in range(4):hud(d,'bench'+('sync' if i in [1,2] else 'base')+str(i))
  elif cmd=='washbench':
   for i,name in enumerate(('Test06','Test07','Test07','Test06')):
    hud(P(name),'benchWash'+d.name+str(i))
  elif cmd=='paired':
   for i in range(4):hud(d if i in [1,2] else P('S1'),'benchPair'+d.name+str(i))
  elif cmd=='blind':
   d.mkdir()
   for rel in ['Assets','Packages','ProjectSettings']:
    shutil.copytree(P('freeze/Game' if d.name=='Control' else '../Game')/rel,P('Game')/rel,dirs_exist_ok=True)
   for f in ['Probe.cs','Probe.cs.meta']+(['CourtArm.cs','CourtArm.cs.meta'] if d.name=='Control' else []):
    (src/f).unlink(missing_ok=True)
   patch('Court','    void ResetRoom(){','    void ResetRoom(){\n        if(!review){Random.InitState(27);clock=0;}')
   if d.name=='Control':
    patch('CourtUI','Review04','Review05')
    patch('Editor/CourtBuild','InkCourt04','InkCourt05')
   shutil.copytree(src,d/'source')
  elif cmd=='review' or cmd.startswith('bench') and cmd.isalnum():play(d,cmd)
  else:raise ValueError(cmd)
