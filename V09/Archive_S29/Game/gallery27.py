from pathlib import Path
from base64 import b64encode
import os
os.chdir(Path(__file__).resolve().parent.parent)
def data(f):
    return b64encode(Path(f).read_bytes()).decode()
names=[
('impact_frame','完美拔刀 · 黑纸灼白',''),('hitflash','一剑 · 灼白与朱砂',''),('impasto_combo','三连 · 朱砂刮锋',''),
('thunder_cleave','破墨惊雷 · 断卷','item29'),('cursive_chain','笔走龙蛇 · 牵丝','ace39'),('seal_slam','画龙点睛 · 落印','ace34'),('rend_slashes','刃后凝墨 · 乱锋','ace41'),('impasto_wall','排山倒海 · 浪墙','ace20'),('bird_burst','惊鸟 · 出画',''),('vortex_impasto','风卷残云 · 天青','ace05'),('echo_deep','一纸分身 · 浓墨','item40'),('sweep_impasto','狂草破卷 · 横扫','sweep'),
('hud_eye','点睛 · 纸签','ace34'),('route','手卷岔路 · 三择','route'),('loot','卷中拾遗 · 印文','loot'),('market','画中市集 · 整备','market')]
html="""<!doctype html><html lang=zh-CN><meta charset=utf-8><meta name=viewport content="width=device-width, initial-scale=1"><title>入画录 · 刀脊与墨骨</title>
<style>
*{box-sizing:border-box}body{background:#f5f0e5;color:#292721;font:17px/1.65 "Songti SC",serif;margin:0 auto;padding:3vw;max-width:1630px;border-top:6px solid #71311f}
header,nav{display:flex;align-items:center;gap:1.3em;flex-wrap:wrap}h1{font-size:42px;letter-spacing:.21em;margin:0}small{color:#815332;letter-spacing:.12em}p{margin:.4em 0 1em}nav{border-block:1px solid #cabc9e;padding:12px 0;gap:6px;position:sticky;top:0;background:#f5f0e5f7;z-index:2}
button{cursor:pointer;border:none;font:inherit;color:inherit;background:transparent;padding:.35em 1em}button[aria-pressed=true],button:hover{background:#852e20;color:#fff7e4}
video{width:100%;max-height:72vh;background:#1a1916;display:block}article{margin:22px 0}section{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:20px;margin:24px 0}figure{margin:0}img{width:100%;display:block;cursor:zoom-in}figcaption{padding:6px 0;border-bottom:1px solid #ccbda3}dialog{background:#181714;color:white;padding:10px;max-width:98vw;border:0}dialog::backdrop{background:#191711e6}dialog img{max-height:83vh;object-fit:contain;cursor:zoom-out}dialog button{float:right}button:focus-visible,img:focus-visible{outline:3px solid #26608a}
@media(max-width:760px){section{grid-template-columns:1fr}body{font-size:15px}button{padding:.3em .45em}}
</style>
<header><h1>入画录</h1><small>卷九　·　S2.7　 /　刀脊与墨骨</small></header>
<p>实机定格　·　点击查看原图，方向键翻页。演示包含高反差闪屏，请按需播放。游戏内按 V 可关闭震动与闪屏。</p>
<nav><button>十五秒实战</button><button>影响帧与狂草</button><button>宋卷与印文</button><button>前后对照</button></nav>
<main><article><video controls loop playsinline preload=metadata src="data:video/mp4;base64,"""+data('Output/s27_showcase.mp4')+""""></video><p>五段导演实录　 /　连斩　·　风卷　·　惊雷　·　凝墨　·　惊鸟　　1280 × 720　60 fps</p></article>"""
seen=set()
def figure(key,name,ver):
    source='Output/s27_' if ver=='2.7' else 'Archive_S26/Output/s26_'
    uid="art"+ver[-1]+key
    attr=f'data-copy="{uid}"' if uid in seen else f'id="{uid}" src="data:image/png;base64,{data(source+key+".png")}"'
    seen.add(uid)
    return f'<figure><img tabindex=0 alt="{name}" {attr}><figcaption><small>S{ver}　</small>{name}</figcaption></figure>'
for group in [names[:12],names[12:]]:
    html+='<article hidden><section>'+''.join(figure(k,n,'2.7') for k,n,_ in group)+'</section></article>'
html+='<article hidden><p>左为 S2.6 归档，右为 S2.7。按同一招式或界面对照，触发时刻与站位可能不同。</p>'
for k,n,old in names:
    if old:html+='<section>'+figure(old,n.split(' · ')[0],'2.6')+figure(k,n,'2.7')+'</section>'
html+="""</article></main><dialog><img alt="放大"><button>关闭 ×</button><span></span></dialog>
<script>
const all=s=>[...document.querySelectorAll(s)],d=document.querySelector('dialog'),v=document.querySelector('video')
all('img[data-copy]').forEach(a=>a.src=document.getElementById(a.dataset.copy).src)
let shots=[],idx=0
function tab(i){v.pause();all('article').forEach((a,j)=>a.hidden=i!==j);all('nav button').forEach((b,j)=>b.setAttribute('aria-pressed',j===i));shots=all('article:not([hidden]) img');window.scrollTo(0,0)}
function zoom(i){idx=(i+shots.length)%shots.length;const a=shots[idx];d.querySelector('img').src=a.src;d.querySelector('span').textContent=a.nextElementSibling.textContent;if(!d.open)d.showModal()}
all('nav button').forEach((b,i)=>b.onclick=()=>tab(i));all('main img').forEach(a=>{a.onclick=()=>zoom(shots.indexOf(a));a.onkeydown=e=>{if(e.key==='Enter')a.click()}})
d.onclick=()=>d.close();d.onkeydown=e=>{if(e.key==='ArrowRight')zoom(idx+1);if(e.key==='ArrowLeft')zoom(idx-1)};tab(0)
</script></html>"""
Path('S27验收对照.html').write_text(html)

