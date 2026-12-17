from pathlib import Path
rows=[
('三连斩 · 飞白','impasto_combo','impasto_smooth','impasto_smooth','看刀腹内侧的留纸与外缘散锋。厚涂只沿笔槽提亮。'),
('破墨惊雷 · 裂空','thunder_cleave','thunder_mist','bolt','折枝从主干生出，细白电筋收到落点。','thunder_mist','青烟'),
('画龙点睛 · 破云','seal_slam','eye_no_text','eye_no_text','旧版方印仅用于历史对照。沿龙脊找赤金线，须根处见一点朱砂。','cloud','卷云'),
('风卷残云 · 回流','vortex_impasto','vortex_maple','vortex','石青内收，细钩随旋流向外翻起。','vortex_maple','浪钩'),
('排山倒海 · 拍岸','impasto_wall','wave_wall','wave_wall','对照浪墙顶部的分层、白沫与留白。'),
('笔走龙蛇 · 断丝','cursive_chain','cursive_reeds','cursive_reeds','沿断开的牵丝看七笔墨叶的收尖。'),
('刃后凝墨 · 齐爆','rend_slashes','petals_rend','rend','三代抓拍时点不同。切换末列可看乱锋退去后的霜叶。','petals_rend','落英'),
('阵亡 · 归墨','death','dissolve_ink','dissolve_ink','S2.7 取自归档实战片 13.97 秒。对照脚部与躯干消散的先后。'),
('惊鸟 · 出画','bird_burst','crane_burst','crane_burst','两笔墨翼，一缕天青。对照上方点睛一行，观察意象分工。'),
('常态 · 受击','hitflash','hitflash_red','hitflash_red','比较受光面的绛红与背光处的焦墨轮廓。'),
('反相 · 分色','impact_frame','impact_clean','impact_clean','核对斗笠、被击者、旁观者三个明度层次，以及脚下地影。')]
html="""<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>入画录 · 三代实机对照</title>
<style>
*{box-sizing:border-box}body{background:#f6f1e6;color:#242825;margin:0;font-family:Songti SC,serif}main,header,nav{width:min(96%,1860px);margin:auto}header{padding:54px 0 22px;border-top:5px solid #953a29}small,b,a,button{font:600 14px system-ui;color:#973524}h1{font-size:clamp(32px,4vw,64px);margin:12px 0;letter-spacing:.06em}p{line-height:1.65;margin:6px 0 16px;color:#605b52}nav{position:sticky;top:0;background:#f6f1e6f7;z-index:2;border-block:1px solid #98896f;padding:12px 0}nav,article{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:10px}b{text-align:center;letter-spacing:.12em}b:first-child,b:nth-child(2){color:#575a50}section{padding:30px 0;border-bottom:1px solid #cfc4b2}h2{margin:0;font-size:22px}img{display:block;width:100%;cursor:zoom-in;aspect-ratio:16/9;object-fit:cover;transition:transform .25s}figure{margin:0;overflow:hidden}body.detail figure img{transform:scale(1.55)}button{padding:7px 15px;background:transparent;border:1px solid #a08873;cursor:pointer;margin:4px 6px 4px 0}button[aria-pressed=true]{background:#923621;color:white}dialog{background:#181915;color:white;border:none;padding:8px;width:min(98vw,1550px);max-width:98vw}dialog::backdrop{background:#141610dc}dialog img{max-height:84vh;object-fit:contain;cursor:zoom-out}video{display:block;width:min(100%,1100px);margin:24px auto}aside{padding:10px 0}a{text-underline-offset:5px}footer{padding:30px 0}@media(max-width:680px){nav,article{gap:3px}b{font-size:12px}header{padding-top:28px}p{font-size:14px}}
</style><header><small>入画录　／　实机图录　·　卷九</small><h1>锋入纸，墨有余意</h1><p>十一组实机对照，按招式与阶段选帧，机位和时刻有差异。点击任一画面查看原图，按 Esc 返回。历史图保留当时的画面。</p><button id="zoom" aria-pressed="false">三列同步放大</button>　<a href="#film">看十五秒实战 ↓</a></header><nav><b>S2.7　原笔</b><b>S2.8　润色</b><b>S2.9　收锋</b></nav><main>"""
for i,(title,a,b,c,desc,*extra) in enumerate(rows,1):
 imgs=[f'Archive_S27/Output/s27_{a}.png' if a!='death' else 'Output/s29_ref27_death.png',f'Archive_S28/Output/s28_{b}.png',f'Output/s29_{c}.png']
 html+=f'<section><h2><small>{i:02}　</small>{title}</h2><p>{desc}</p><article>'
 for j,src in enumerate(imgs):
  assert Path(src).exists(),src
  html+=f'<figure><img tabindex="0" src="{src}" alt="S2.{7+j}　{title}"></figure>'
 html+='</article>'
 if extra:
  path=f'Output/s29_{extra[0]}.png'
  assert Path(path).exists()
  html+=f'<aside>末列　<button aria-pressed="true" data-src="{imgs[-1]}">初势</button><button aria-pressed="false" data-src="{path}">{extra[1]}</button></aside>'
 html+='</section>'
html+="""
<footer id="film"><h2>十五秒实战　·　五段连录</h2><p>含短暂高反差反相闪屏，点击播放。建议先调低音量。</p><video controls preload="metadata" poster="Output/s29_rend.png" src="Output/s29_showcase.mp4"></video></footer></main>
<dialog><div></div><img alt="原图"></dialog>
<script>
const box=document.querySelector("dialog"),zoom=document.querySelector("#zoom");
zoom.onclick=()=>zoom.setAttribute("aria-pressed",document.body.classList.toggle("detail"));
document.querySelectorAll("figure img").forEach(img=>{
 img.onclick=()=>{box.querySelector("div").textContent=img.alt+"　·　点击返回";box.querySelector("img").src=img.src;box.showModal()};
 img.onkeydown=e=>{if(e.key==="Enter")img.click()}
});
box.onclick=()=>box.close();
document.querySelectorAll("aside button").forEach(btn=>btn.onclick=()=>{
 const s=btn.closest("section");s.querySelector("figure:last-child img").src=btn.dataset.src;
 s.querySelectorAll("button").forEach(b=>b.setAttribute("aria-pressed",b===btn))
});
</script></html>"""
Path('S29验收对照.html').write_text(html)
