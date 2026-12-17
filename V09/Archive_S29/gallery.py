from pathlib import Path
import base64
frames=[
(0,'〇','素墨起手','无道具 · 第一剑','观察飞白的断口与左上方冲刺预警。'),
(5,'伍','拾荒','有始无终 · 重剑无锋 · 见钱眼开','起手五铜，尚未达到普攻加成门槛。'),
(1,'壹','瞬身刀神','石青 · 朱砂','穿过人群，落地第三剑必暴，剑气追向另一人。'),
(4,'肆','一命豪赌','赤金','抵挡一次伤害后，八十铜余六十，生命仍为一滴。'),
(7,'叁','御剑飞鸿','石青','看长锋离开近斩范围，飞向右侧纸人。'),
(3,'叁','拔刀留阵','青绿 · 赤金','青绿圈为持续剑阵，金色圈为即将横扫的位置。'),
(2,'贰','纸蝶化劫','胭脂 · 青绿','前排残血，致命一剑引出纸蝶与复斩。'),
(6,'浪','十二人阵','胭脂 · 青绿','看左侧朱砂双轨、斗笠与红巾，再看右侧蝶群。')]
doc='''<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>无客喜宴 · 素墨生矿彩</title>
<style>
*{box-sizing:border-box}body{margin:auto;padding:4vw;max-width:2000px;background:#f4efe5;color:#28241e;font:16px/1.65 "Songti SC",serif}header,footer,figcaption{display:flex;align-items:center;justify-content:space-between;gap:16px;flex-wrap:wrap}header{border-block:1px solid #a89f8f;padding:24px 0}summary,button{cursor:pointer}h1{font-size:clamp(30px,4vw,62px);letter-spacing:.14em;margin:0;font-weight:500}small,footer{letter-spacing:.12em;color:#736956}main{display:grid;grid-template-columns:1fr 1fr;gap:42px 22px;margin:36px 0}figure{margin:0;min-width:0}img{display:block;width:100%;cursor:zoom-in}figcaption{margin:12px 0 0}b{font-size:21px;font-weight:500}i{font-style:normal;background:#983929;color:#faf2e6;margin-right:12px;padding:4px 6px;font-size:15px}p{margin:4px 0;color:#645c50}button{font:inherit;border:1px solid #938670;color:inherit;background:none;padding:5px 14px}button:hover{background:#e2d9ca}dialog{width:min(96vw,1500px);background:#f4efe5;padding:10px;border:0}dialog::backdrop{background:#151412da}dialog img{object-fit:contain;max-height:80vh;cursor:zoom-out}dialog footer{margin-top:10px}footer{border-top:1px solid #ada38f;padding-top:12px}.single{grid-template-columns:1fr}@media(max-width:800px){main{grid-template-columns:1fr}}
</style><header><div><small>无客喜宴　／　庭院试剑　　V09 · S1</small><h1>素墨生矿彩</h1></div><div><p>实机截帧　1280 × 720　／　八景</p><button id="toggle">切换单列</button>　点击画面放大</div></header><main>'''
for n,mark,name,color,desc in frames:
 data=base64.b64encode(Path(f'Output/court{n}.png').read_bytes()).decode()
 doc+=f'<figure><img alt="{name}" tabindex="0" src="data:image/png;base64,{data}"><figcaption><b><i>{mark}</i>{name}</b><small>{color}</small></figcaption><p>{desc}</p></figure>'
doc+='''</main><footer>庭院 · 试剑录 <span>固定站位演示　／　原图内嵌　／　方向键翻页</span></footer><dialog><img><footer><button id="prev">← 前一景</button><span></span><button id="next">后一景 →</button><button id="closeView">收起 Esc</button></footer></dialog>
<script>
const main=document.querySelector('main'),pics=[...main.querySelectorAll('img')],d=document.querySelector('dialog'),large=d.querySelector('img')
let index=0
function show(i){index=(i+pics.length)%pics.length;large.src=pics[index].src;d.querySelector('span').textContent=pics[index].alt;if(!d.open)d.showModal()}
pics.forEach((im,i)=>{im.onclick=()=>show(i);im.onkeydown=e=>{if(e.key==='Enter')show(i)}})
toggle.onclick=()=>toggle.textContent=main.classList.toggle('single')?'恢复双列':'切换单列'
prev.onclick=()=>show(index-1);next.onclick=()=>show(index+1);large.onclick=closeView.onclick=()=>d.close()
document.onkeydown=e=>{if(d.open&&e.key==='ArrowRight')show(index+1);if(d.open&&e.key==='ArrowLeft')show(index-1)}
</script></html>'''
Path('S1验收对照.html').write_text(doc)
