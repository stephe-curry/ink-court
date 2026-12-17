from pathlib import Path
rows=[
('朱雀掠火 · 展翅','thunder_mist','bolt','zhuque','同为 29 号重击。旧雷柱与枯枝裂雷退场，朱雀沿出剑方向掠过。切换末列，看朱尾如何散入纸色。','zhuque_tail','尾焰'),
('画龙点睛 · 盘升','eye_no_text','eye_no_text','eye_no_text','从红鸟到金线游龙，再到松烟盘龙。看分叉鹿角与上下颌之间的留白。','cloud','烟散'),
('排山倒海 · 重浪','wave_wall','wave_wall','wave_wall','后峰压过前浪，前景深黛托住石青与破白浪冠。'),
('风卷残云 · 回收','vortex_maple','vortex_maple','vortex_maple','对照收尾地面。末列只留两弧淡云，可切回旋风内收时刻。','vortex','旋起'),
('笔走龙蛇 · 崩断','cursive_reeds','cursive_reeds','cursive_reeds','两端回弹，中间让出断口，五笔残锋随牵丝切向飞开。'),
('刃后凝墨 · 齐爆','petals_rend','rend','rend','S2.8 留存的是稍晚时刻。S2.10 保留交叉爆发与五至八片霜叶，只淡化落地墨斑。','petals_rend','落叶'),
('第三剑 · 墨中一点朱','impasto_smooth','impasto_smooth','impasto_smooth','看刀腹从大面积朱红收成松烟主笔，细朱丝断续穿过。'),
('重击与拔刀 · 残心','heavy','heavy','heavy_ink','前两列取自各自实战片 6.20 秒的拔刀场景。末列为独立纯墨重击，可切换至完美拔刀的收招定势。','zanshin','残心'),
('阵亡 · 归纸','dissolve_ink','dissolve_ink','dissolve_ink','先看躯干的连续性，再看残墨如何向暖宣底色过渡。'),
('受击 · 绛红','hitflash_red','hitflash_red','hitflash_red','观察常态受击的焦墨轮廓与明暗。'),
('反相 · 分色','impact_clean','impact_clean','impact_clean','黑场中保留白侠、朱祟和灰黑旁观者。'),
('惊鸟 · 出画','crane_burst','crane_burst','crane_burst','对照首行朱雀。惊鸟仍以两笔墨翼和天青尾风成群离场。'),
('卷中拾遗 · 朱雀印','loot_tiers','loot_tiers','loot_zhuque','旧版两列为同期拾遗布局参照，未展示 29 号。末列中央为朱雀篆印、绝世雅标与新说明。'),
('混战 · 预警','melee','melee','melee','检查多人场景下人物剪影和预警线的辨识度。'),
('终卷 · 连锁','finale','finale','finale','八卷流程自动抓拍，三代的构筑和触发时刻可能不同。')]
html="""<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>入画录 · 三代实机对照</title>
<style>
*{box-sizing:border-box}body{background:#f6f1e6;color:#242825;margin:0;font-family:Songti SC,serif}main,header,nav{width:min(96%,1860px);margin:auto}header{padding:54px 0 22px;border-top:5px solid #953a29}small,b,a,button{font:600 14px system-ui;color:#973524}h1{font-size:clamp(32px,4vw,64px);margin:12px 0;letter-spacing:.06em}p{line-height:1.65;margin:6px 0 16px;color:#605b52}nav{position:sticky;top:0;background:#f6f1e6f7;z-index:2;border-block:1px solid #98896f;padding:12px 0}nav,article{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:10px}b{text-align:center;letter-spacing:.12em}b:first-child,b:nth-child(2){color:#575a50}section{padding:30px 0;border-bottom:1px solid #cfc4b2}h2{margin:0;font-size:22px}img{display:block;width:100%;cursor:zoom-in;aspect-ratio:16/9;object-fit:cover;transition:transform .25s}figure{margin:0;overflow:hidden}body.detail figure img{transform:scale(1.55)}button{padding:7px 15px;background:transparent;border:1px solid #a08873;cursor:pointer;margin:4px 6px 4px 0}button[aria-pressed=true]{background:#923621;color:white}dialog{background:#181915;color:white;border:none;padding:8px;width:min(98vw,1550px);max-width:98vw}dialog::backdrop{background:#141610dc}dialog img{max-height:84vh;object-fit:contain;cursor:zoom-out}video{display:block;width:min(100%,1100px);margin:24px auto}aside{padding:10px 0}a{text-underline-offset:5px}footer{padding:30px 0}@media(max-width:680px){nav,article{gap:3px}b{font-size:12px}header{padding-top:28px}p{font-size:14px}}
</style><header><small>入画录　／　实机图录　·　卷九</small><h1>留白与破势</h1><p>十五组实机对照，按招式与阶段选帧，机位和时刻有差异。点击任一画面查看原图，按 Esc 返回。历史图保留当时的画面。</p><button id="zoom" aria-pressed="false">三列同步放大</button>　<a href="#film">看十五秒实战 ↓</a></header><nav><b>S2.8　润色</b><b>S2.9　收锋</b><b>S2.10　留白</b></nav><main>"""
for i,(title,a,b,c,desc,*extra) in enumerate(rows,1):
 imgs=[f'Output/s210_ref{v}_heavy.png' if name=='heavy' else f'Archive_S{v}/Output/s{v}_{name}.png' for v,name in [(28,a),(29,b)]]+[f'Output/s210_{c}.png']
 html+=f'<section><h2><small>{i:02}　</small>{title}</h2><p>{desc}</p><article>'
 for j,src in enumerate(imgs):
  assert Path(src).exists(),src
  html+=f'<figure><img tabindex="0" src="{src}" alt="S2.{8+j}　{title}"></figure>'
 html+='</article>'
 if extra:
  path=f'Output/s210_{extra[0]}.png'
  assert Path(path).exists()
  html+=f'<aside>末列　<button aria-pressed="true" data-src="{imgs[-1]}">{"收束" if c=="vortex_maple" else "初势"}</button><button aria-pressed="false" data-src="{path}">{extra[1]}</button></aside>'
 html+='</section>'
html+="""
<footer id="film"><h2>十五秒实战　·　五段连录</h2><p>含短暂高反差反相闪屏，点击播放。建议先调低音量。</p><video controls preload="metadata" poster="Output/s210_rend.png" src="Output/s210_showcase.mp4"></video></footer></main>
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
Path('S210验收对照.html').write_text(html)
