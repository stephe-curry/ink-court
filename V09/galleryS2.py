from pathlib import Path
from base64 import b64encode
import json
ui='invite 入宴红帖｜择本命剑意,hud 第三剑意｜叠层浮笺,gold 破财消灾｜一墨抵伤,loot 庭静拾遗｜三选一,route 手卷岔路｜词缀预告,market 纸马鬼市｜缺额与刷新,lot 摇签问命｜锁血预告,book 百物博古谱｜分类翻页,death 墨尽｜折戟庭前,win 宴散｜八院通关'
combat='kind1 焚纸客｜朱环蓄爆,kind2 影行客｜淡墨隐身,kind3 重甲纸偶｜浓墨厚袍,affix1 灯火易燃｜落地灯笼,affix2 晦月残影｜纸人淡隐,affix3 红轿冲阵｜朱砂长轨,sedan 红轿冲阵｜空轿横渡,affix4 连环纸祟｜焚纸混编,affix5 残墨疾风｜起剑, item25 折返飞刃｜回途,item29 蓄墨引雷｜雷落,item31 步步生莲｜留莲,item40 倾囊相授｜浮剑齐发'
def rows(src):
 return [('s2_'+k,v) for k,v in [r.strip().split(' ') for r in src.split(',')]]
scenes=[rows(ui),rows(combat),[('plum_P'+str(j),name) for j,name in enumerate(['原地百剑','满场乱挥','墙角速杀','拔刀速杀','正常实战'])]]
for group in scenes:
 for i,(name,label) in enumerate(group):
  data=Path(f'Output/{name}.png').read_bytes()
  group[i]=[label,'data:image/png;base64,'+b64encode(data).decode()]
html='''<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>无客喜宴 · 八院试剑</title>
<style>
*{box-sizing:border-box}body{margin:auto;max-width:1740px;padding:3vw 5vw 6vw;background:#f6f1e6;color:#272824;font:17px/1.65 'Songti SC',serif}header,nav,footer,aside,figcaption{display:flex;gap:18px;align-items:center;justify-content:space-between;flex-wrap:wrap}header{border-block:1px solid #a39b85;padding:22px 0}h1{font-weight:500;letter-spacing:.2em;font-size:clamp(28px,4vw,55px);margin:0}small,p{font-size:15px;letter-spacing:.12em;color:#696854}i{font-size:18px;letter-spacing:.12em;font-style:normal;background:#913b2d;color:#fff5df;vertical-align:middle;padding:8px}button,select{background:none;border:1px solid #bea986;font:inherit;padding:7px 14px;color:#643227;cursor:pointer}button:hover,.on{background:#81372b;color:#fff8eb}nav{justify-content:start;margin:26px 0}main{display:grid;grid-template-columns:1fr 1fr;gap:36px 22px}figure{margin:0}img{display:block;width:100%;cursor:zoom-in}figcaption{margin-top:10px;font-size:18px;gap:6px}aside{margin:25px 0}dialog{width:min(95vw,1540px);border:none;background:#f6f1e6;padding:10px}dialog::backdrop{background:#101311dc}dialog img{max-height:78vh;object-fit:contain;cursor:zoom-out}footer{padding:10px 8px 0}select{font-size:15px}article{border-top:1px solid #c0b89e;margin-top:35px;padding-top:12px;font-size:14px;color:#75614b}@media(max-width:850px){main{grid-template-columns:1fr}}
</style><header><div><small>无客喜宴　／　V09 · S2</small><h1>八院试剑 <i>验收</i></h1></div><small>实机图录　·　点击放大　·　方向键翻页</small></header>
<nav><button>壹　入宴与归途</button><button>贰　庭院与奇物</button><button>叁　墨梅盲测</button></nav><aside></aside><main></main><article>本地离线图录　／　Unity · Metal　　战斗与界面 1280 × 720　　册页 960 × 540</article>
<dialog><img><footer><button id="previous">← 前一幅</button><span></span><button id="next">后一幅 →</button><button id="exitView">收起 Esc</button></footer></dialog>
<script>
const data=DATA,main=document.querySelector('main'),dialog=document.querySelector('dialog'),bar=document.querySelector('aside'),nav=[...document.querySelectorAll('nav button')]
let mode=0,index=0,blind=true,guesses={},order=[]
function shuffle(){order=[...data[2]];for(let j=4;j>0;j--){let i=Math.floor(Math.random()*(j+1));[order[i],order[j]]=[order[j],order[i]]}guesses={};blind=true;draw(2)}
function caption(i){return mode===2&&blind?'册页 '+ '甲乙丙丁戊'[i]:group()[i][0]}
function group(){return mode===2?order:data[mode]}
function draw(n){
 mode=n;nav.forEach((b,i)=>b.classList.toggle('on',n===i));main.replaceChildren()
 bar.innerHTML=n===2?'<div>先看枝势与落花，再猜打法。<br><small>枝为走位，花为击杀，红蕊为暴击，焦折为受伤。</small></div><button id="reveal">'+(blind?'揭晓答案':'隐藏答案')+'</button><button id="mix">重新洗牌</button>':'<small>'+(n===0?'从红帖选剑到宴散，含单滴墨抵挡与两种结局。':'变体、庭院词缀与四件新质变。先看斗笠轮廓，再看预警与派生。')+'</small>'
 if(n===2){document.querySelector('#reveal').onclick=()=>{blind=!blind;draw(2)};document.querySelector('#mix').onclick=shuffle}
 group().forEach(([label,src],i)=>{
 const f=document.createElement('figure'),im=new Image(),cap=document.createElement('figcaption')
 im.src=src;im.alt=caption(i);im.onclick=()=>view(i);cap.textContent=String(i+1).padStart(2,'0')+'　'+caption(i)
 if(n===2){let s=document.createElement('select');s.add(new Option('猜一猜',''));data[2].forEach(([k])=>s.add(new Option(k,k)));s.value=guesses[i]||'';s.onchange=()=>guesses[i]=s.value;s.disabled=!blind;cap.append(s);if(!blind&&guesses[i])cap.append(guesses[i]===label?'猜中':'未中')}
 f.append(im,cap);main.append(f)
 })
}
function view(i){index=(i+group().length)%group().length;dialog.querySelector('img').src=group()[index][1];dialog.querySelector('span').textContent=caption(index);if(!dialog.open)dialog.showModal()}
nav.forEach((b,i)=>b.onclick=()=>draw(i));previous.onclick=()=>view(index-1);next.onclick=()=>view(index+1);exitView.onclick=dialog.querySelector('img').onclick=()=>dialog.close()
document.onkeydown=e=>{if(dialog.open&&e.key==='ArrowRight')view(index+1);if(dialog.open&&e.key==='ArrowLeft')view(index-1)}
shuffle();draw(0)
</script></html>'''
Path('S2验收对照.html').write_text(html.replace('DATA',json.dumps(scenes,ensure_ascii=False)))
