from pathlib import Path
import base64,json,statistics,csv,math
out=Path('Output')
art=Path('ArtPack')
images={}
def src(p):
 k=str(p)
 if k not in images:images[k]='data:image/png;base64,'+base64.b64encode(p.read_bytes()).decode()
 return k
def new(k):return src(out/('s26_'+k+'.png'))
def old(k):return src(Path('Archive_S25/Output')/('s25_'+k+'.png'))
pairs=[
('item40','倾囊相授 → 一纸分身','同一开剑位置。观察两侧墨影独立朝向与斩痕。'),
('affix1','灯火易燃 → 朱砂墨池','三处落点保留，池心以暗朱限定破墨位置。'),
('sedan','红轿冲阵 → 狂草破卷','双轨下的横扫巨锋。斗笠轮廓应完整。'),
('item29','蓄墨引雷 → 破墨惊雷','竖向雷带改为命中处的交叉干锋与赤金线。'),
('loot','卷中拾遗','同一拾遗场景。扩池后随机候选会变，核对专属印文与叠层。'),
('market','画中市集','同一组槽位与余铜。绝世双框、珍品白文、凡品素墨。'),
('book','百物博古谱','留意身法条目，逐件核对不同的两字印。'),
('route','手卷岔路','比较长木杆与折边、短玉轴端饰。'),
('invite','开卷择剑','保留三剑意原画，压低彩度并透出纸色。'),
('lot','问命签筒','核对签筒与暖纸的衔接，以及锁血提示。')]
aces=[('05','风卷残云','风丝向刀口收束'),('20','排山倒海','撞人后的二次击飞'),('39','笔走龙蛇','四人牵丝，随步拉伸'),('41','刃后凝墨','收剑时群痕齐爆'),('42','大墨泼纸','连片湿墨传导'),('17','醉草入魔','一墨残血回旋'),('34','画龙点睛','倒下处朱瞳显现')]
ui=[('invite','开卷择剑'),('hud','叠层浮笺'),('loot','卷中拾遗'),('route','手卷岔路'),('market','画中市集'),('lot','问命签筒'),('book','百物博古谱'),('gold','破财消灾'),('win','此卷已清'),('death','墨尽出画')]+[('seals'+str(i),'四十二印　·　'+str(i+1)+' / 4') for i in range(4)]
combat=[('melee','第五卷 · 交锋'),('finale','第八卷 · 精英混编'),('affix3','狂草破卷 · 起笔'),('poolburst','朱砂墨池 · 爆燃'),('kind1','焚纸客 · 朱环'),('wet','湿墨 · 未引爆'),('item31','步步生莲'),('item25','折返飞刃')]
groups=[[[n,d,old(k),new('sweep' if k=='sedan' else k)] for k,n,d in pairs],[[i+'　'+n,d,new('ace'+i)] for i,n,d in aces],
[['十二敌 · 纸蝶化劫','固定残血前排。观察左侧双轨与右侧蝶群。',src(out/'StressS26/court6.png')]]+[[n,'',new(k)] for k,n in ui+combat]]
for k in ['ui_scroll_brocade','emblem_plum']:src(art/(k+'.png'))
perf=[v for v in csv.DictReader((out/'StressS26/perf.csv').open()) if v['set']=='5']
p95=lambda k:sorted(float(v[k]) for v in perf)[math.ceil(.95*len(perf))-1]
hint=f"720p 蝶爆对照　／　{len(perf)} 帧　·　模拟 P95 {p95('us')/1000:.2f} ms　·　GPU P95 {p95('gpu'):.2f} ms"
page='''<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>入画录 · 宋卷验收图录</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#f7f2e8;color:#2b2a24;font:17px/1.6 "Songti SC","STSong",serif}body:before,body:after{content:"";display:block;height:18px;background:var(--silk) center/350px auto;border-block:1px solid #b89c6b}
header,nav,main,aside,article{max-width:1720px;width:91%;margin:auto}header,nav,aside,footer,section,figcaption{display:flex;align-items:center;justify-content:space-between;gap:14px;flex-wrap:wrap}
header{position:relative;padding:32px 0 22px;border-bottom:1px solid #b9ad98}header img{height:138px;opacity:.7}h1{margin:0;font-size:clamp(34px,4vw,56px);font-weight:500;letter-spacing:.22em}small,p,article{font-size:15px;letter-spacing:.08em;color:#6e6b5c}
nav{justify-content:start;padding:22px 0 12px}button{font:inherit;padding:6px 17px;background:transparent;border:1px solid #bfb193;color:#56392c;cursor:pointer}button.active,button:hover{background:#81352b;border-color:#81352b;color:white}
aside{font-size:15px;color:#646052;margin:6px auto 18px}main,section{display:grid;grid-template-columns:1fr 1fr;gap:20px;align-items:start}section{grid-column:1/-1;border-top:1px solid #cfc4b2;padding-top:16px;gap:15px}h2{margin:0;grid-column:1/-1;font-size:21px;font-weight:500;display:flex;align-items:center;gap:16px;flex-wrap:wrap}h2 span{font-size:15px;color:#645e4d}b{color:#973b2a;font-weight:500}figure{margin:0 0 12px;min-width:0}figure img{display:block;width:100%;cursor:zoom-in}figcaption{margin-top:6px}article{padding:20px 0 36px;border-top:1px solid #b9ad98}
dialog{width:min(96vw,1680px);background:#f7f2e8;padding:10px;border:none}dialog::backdrop{background:#100f0dec}dialog img{display:block;width:100%;max-height:82vh;object-fit:contain;cursor:zoom-out}footer{padding:12px 6px 2px}footer span{flex:1;text-align:center}
@media(max-width:780px){main,section{grid-template-columns:1fr}header img{height:82px}button{font-size:15px;padding:6px}h2{gap:5px}}
</style><header><div><small>画境校样　／　V09 · S2.6</small><h1>入画录</h1><small>八卷除祟　　一物一印　·　战场归墨</small></div><img id="plum" alt=""></header><nav><button>壹　同景对照</button><button>贰　七式战帧</button><button>叁　全卷与混战</button></nav><aside></aside><main></main><article>本地离线图录　／　Unity · Metal　　原始实机截帧 1280 × 720　　点击画面放大，左右键翻图，Esc 收起。</article>
<dialog><img><footer><button id="back">← 上一幅</button><span></span><button id="swap">同景切换</button><button id="forth">下一幅 →</button><button id="quit">收起</button></footer></dialog>
<script>
const images=IMAGES,groups=GROUPS
const $=s=>document.querySelector(s),d=$('dialog'),tabs=[...document.querySelectorAll('nav button')],main=$('main')
document.body.style.setProperty('--silk','url('+images['ArtPack/ui_scroll_brocade.png']+')')
$('#plum').src=images['ArtPack/emblem_plum.png']
let pics=[],index=0
function view(i){index=(i+pics.length)%pics.length;let im=pics[index];$('dialog img').src=im.src;$('footer span').textContent=im.alt;if(!d.open)d.showModal()}
function draw(n){
 main.replaceChildren();pics=[];tabs.forEach((t,i)=>t.classList.toggle('active',n===i));$('#swap').hidden=n!==0
 $('aside').textContent=['左为 S2.5 留档，右为 S2.6。放大后按空格原位切换。','固定战斗场景　／　普攻、瞬身与重击引发的七式墨法','HINT'][n]
 for(const [i,[name,desc,...paths]] of groups[n].entries()){
  let row=main
  if(n===0){row=document.createElement('section');row.innerHTML='<h2><b>'+String(i+1).padStart(2,'0')+'</b> '+name+' <span>'+desc+'</span></h2>';main.append(row)}
  paths.forEach((path,j)=>{
   const f=document.createElement('figure'),im=new Image(),cap=document.createElement('figcaption'),k=pics.length
   const label=n?name:j?'S2.6　入画录':'S2.5　留档'
   if((n===2&&!i)||(n===1&&i===6))f.style.gridColumn='1/-1'
   im.src=images[path];im.alt=n?name:name+'　'+label;im.tabIndex=0;im.onclick=()=>view(k);im.onkeydown=e=>{if(e.key==='Enter')view(k)}
   cap.innerHTML='<b>'+label+'</b>'+(n?'<small>'+desc+'</small>':'')
   pics.push(im);f.append(im,cap);row.append(f)
  })
 }
}
tabs.forEach((b,i)=>b.onclick=()=>draw(i));$('#back').onclick=()=>view(index-1);$('#forth').onclick=()=>view(index+1);$('#swap').onclick=()=>view(index^1);$('#quit').onclick=$('dialog img').onclick=()=>d.close()
document.onkeydown=e=>{if(!d.open)return;if(e.key==='ArrowRight')view(index+1);if(e.key==='ArrowLeft')view(index-1);if(e.code==='Space'&&!$('#swap').hidden){e.preventDefault();view(index^1)}}
draw(0)
</script></html>'''
Path('S26验收对照.html').write_text(page.replace('HINT',hint).replace('GROUPS',json.dumps(groups,ensure_ascii=False)).replace('IMAGES',json.dumps(images)))
