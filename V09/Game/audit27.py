from pathlib import Path
from collections import Counter
import hashlib,os,csv,subprocess,json,re,base64
os.chdir(Path(__file__).resolve().parent.parent)
out=Path('Output')
def digest(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()
app='Builds/InkCourt09_S27.app'
subprocess.run(['codesign','--verify','--deep','--strict',app],check=True)
assert digest(out/'s27-before.txt')==digest(out/'s27-after.txt')
gallery=Path('S27验收对照.html').read_bytes()
clip=out/'s27_showcase.mp4'
assert base64.b64encode(clip.read_bytes()) in gallery
probe=json.loads(subprocess.check_output(['ffprobe','-v','error','-show_streams','-of','json',clip]))
v,a=probe['streams']
assert (v['width'],v['height'],v['r_frame_rate'],v['nb_frames'])==(1280,720,'60/1','900')
assert v['codec_name']=='h264' and a['codec_name']=='aac'
for stream in [v,a]:assert abs(float(stream['duration'])-15)<.01
print("900 frames, AAC, embedded")
shots='impact_frame hitflash impasto_combo thunder_cleave cursive_chain seal_slam rend_slashes impasto_wall bird_burst vortex_impasto echo_deep sweep_impasto hud_eye route loot market'.split()
pictures=[out/('s27_'+s+'.png') for s in shots]
for f in pictures:
    raw=f.read_bytes()
    assert raw[16:24]==bytes.fromhex('00000500000002d0') and base64.b64encode(raw) in gallery,f
print('16 embedded PNGs')
def rows(f):
    with (out/f).open() as stream:return list(csv.DictReader(stream))
runs=rows('s27-runs.csv')
rooms=rows('s27-rooms.csv')
assert len(runs)==20 and len(rooms)==160
assert all(i['win']=='True' and i['markets']=='47' and 12<=int(i['items'])<=16 for i in runs)
assert all(1<=int(i['waves'])<=3 for i in rooms)
assert set(i['affix'] for i in rooms)=={'素墨初庭','狂草破卷','残墨疾风'}
assert all(i['ok']=='True' and int(i['peak'])<=48 for i in rows('StressS27/runs.csv'))
print('20 runs, 160 rooms, limits intact')
for test in ['review','stress','run','film']:
    raw=(out/(test+'S27.log')).read_text()
    assert 'Exception:' not in raw and 'Shader error' not in raw
    if test=='review': assert len(re.findall('^PASS ',raw,re.M))==67
    if test=='stress':assert all(('PASS %02d'%i) in raw.splitlines() for i in range(1,43))
    print(test,Counter(re.findall('^(PASS|FAIL) ',raw,re.M)))
files=pictures+[clip,Path(app+'/Contents/Resources/Data/Managed/Assembly-CSharp.dll'),Path('S27验收报告.md'),Path('S27验收对照.html')]
(out/'s27-delivery.sha256').write_text(''.join(f'{digest(f)}  {f}\n' for f in files))
