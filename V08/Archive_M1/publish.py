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
def tile(k,caption):
    return f'<figure><img alt="{k}" loading="lazy" src="{image(out/(k+".png"))}"><figcaption>{caption}</figcaption></figure>'
html="""<!doctype html><html lang=zh-CN><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1"><title>无客喜宴 · 战后成画</title><style>
*{box-sizing:border-box}body{background:#ebe7de;color:#282d2c;margin:3vw;font:14px system-ui}header,nav{display:flex;align-items:center;gap:12px;flex-wrap:wrap}h1,h2{font-family:Songti SC,serif;font-weight:500;letter-spacing:.09em}h1{font-size:32px;margin:6px 0 10px}header span{color:#8c3929;letter-spacing:.19em}nav{position:sticky;top:0;z-index:2;background:#ebe7de;padding:12px 0 16px;border-bottom:1px solid #bdb6a6}button{font:inherit;cursor:pointer;background:none;color:inherit;border:0;padding:8px 16px}button.sel{background:#263d3d;color:white}small{margin-left:auto;color:#68685f}.grid{display:grid;grid-template-columns:repeat(var(--n),minmax(0,1fr));gap:12px}figure{margin:0}img{width:100%;display:block;cursor:zoom-in}figcaption{font-size:12px;color:#555b55;line-height:1.7;padding:6px 0;font-variant-numeric:tabular-nums}h2{font-size:18px;margin:24px 0 10px}dialog{width:min(96vw,1480px);background:#202322;color:white;border:0;padding:12px}dialog::backdrop{background:#111c}dialog img{max-height:84vh;object-fit:contain;cursor:zoom-out}dialog p{text-align:center;margin:10px 0 0}@media(max-width:940px){.grid{grid-template-columns:repeat(2,1fr)}small{display:none}nav{gap:0}button{padding:7px}}</style>
<header><h1>无客喜宴</h1><span>V08　/　M1　　客彩 · 墨流 · 白锋</span></header>
<nav><button class=sel>01　黑白结构</button><button>02　全彩成画</button><button>03　收剑显影</button><small>点图放大　← → 翻看　Esc 退出</small></nav>"""
for m in 'AB':
    html+='<section'+(' hidden' if m=='B' else '')+'>'
    for i,row in enumerate(groups(m)):
        html+=f'<h2>P{i}　{titles[i]}</h2><div class=grid style="--n:{len(row)}">'
        for s,k in enumerate(row):
            d=data[k]
            caption=f'{seeds[s]}　留白 {pct(d["white"])}　重心 ({d["x"]:.2f}, {d["y"]:.2f})　{d["bones"]} 笔' if m=='A' else f'{seeds[s]}　{names[s] if i else "枯墨圆相"}　{pct(d["white"])} 白'
            html+=tile(k,caption)
        html+='</div>'
    if m=='B':
        html+='<h2>V07　/　基线对照</h2><div class=grid style="--n:2">'
        for file in ['09-V07清场','10-V07百剑压力']:
            src=image(root.parent/'文档/V07/成画评审'/(file+'.png'))
            html+=f'<figure><img alt="{file}" src="{src}"><figcaption>{file}</figcaption></figure>'
        html+='</div>'
    html+='</section>'
html+='<section hidden><h2>P4　正常清场　/　27　碧海暖沙</h2><div class=grid style="--n:3">'
for i,label in zip([0,4,8,12,16,22],['宣纸','来路落彩','剑势梳流','白锋初现','末杀点色','收剑落印']):html+=tile('T'+str(i),f'{i/10:.1f} s　{label}')
html+='''</div></section><dialog><img><p></p></dialog><script>
let q=s=>[...document.querySelectorAll(s)],box=q("dialog")[0],list=[],idx;
q("button").forEach((b,i)=>b.onclick=()=>{q("section").forEach((s,j)=>s.hidden=i!=j);q("button").forEach(t=>t.classList.toggle("sel",t==b));scrollTo(0,0)});
function show(i){idx=(i+list.length)%list.length;let a=list[idx];box.firstChild.src=a.src;box.lastChild.textContent=a.alt+"　/　"+a.nextElementSibling.textContent}
q("figure img").forEach(a=>a.onclick=()=>{list=q("section:not([hidden]) img");show(list.indexOf(a));box.showModal()});box.onclick=()=>box.close();onkeydown=e=>{if(box.open&&e.key.startsWith("Arrow"))show(idx+(e.key=="ArrowLeft"?-1:1))}
</script></html>'''
(root/'对照墙.html').write_text(html)
def p95(values):return sorted(values)[ceil(.95*len(values))-1]
def summary(col):
    a=[d[col] for d in data.values()]
    return f'{mean(a):.4f} | {median(a):.4f} | {p95(a):.4f} | {max(a):.4f}'
a,b=eta('A','gray')
c,d=eta('B','hues')
tv=[spread(row) for row in groups('B')]
bench=list(csv.DictReader((out/'bench.csv').open()))
perf=[]
for flag in ('True','False'):
    rows=[r for r in bench if r['control']==flag]
    us=[float(r['us']) for r in rows]
    gpu=[float(r['gpu']) for r in rows]
    perf.append((len(rows),mean(us),median(us),p95(us),mean(gpu),p95(gpu)))
white=[v['white'] for k,v in data.items() if 'P0' not in k]
initial=[v['initial'] for k,v in data.items() if 'P0' not in k]
report=f"""# 无客喜宴　V08 / M1 成画验收

2026-12-16　·　Apple M3　·　Unity 6000.6.11f1 / URP / Metal

**结构通过，战时零开销尚不能确认。** [打开自包含画墙](对照墙.html)　·　[试玩包](Builds/InkCourt08_M1.app)　·　[终局截图](Output/playback.png)　·　[重开截图](Output/reset.png)

五种打法均跑到指定结束条件。A 墙打法 η² 为 **{a:.4f}**，高于 0.40。四种清场打法的初始落彩 {pct(min(initial))}–{pct(max(initial))}，成画留白 {pct(min(white))}–{pct(max(white))}。P0 未造彩，留白约 96%，未达 45%–70% 通用目标。建议先接受其为零命中例外，优先收紧 P4 白锋交叠。

## 01　实战输入

|剧本|Hz|剑 / 瞬身|命中 / 杀|余血|执行细节|
|---|---:|---:|---:|---:|---|
|P0 原地百剑|60|100 / 0|0 / 0|5|轮换三剑，原 WASH 0 的等待仍允许敌人移动，每剑前将测试纸人复位远角。只在批处理强制出图。|
|P1 满场乱挥|60|100 / 0|12 / 6|5|前 93 次按压力脚本直接换位转向，随后自动追击，末杀后再挥一剑。保留敌人正常生命与 AI，换位不代表玩家可徒步完成。|
|P2 墙角速杀|60|4 / 4|10 / 6|2|约 6.00 秒后六人均在 x > 3、z < −1.5，才开始攻击。|
|P3 拔刀速杀|60|5 / 2|6 / 6|3|只用满蓄 move 6，第三剑一击双杀。|
|P4 正常清场|30|12 / 0|14 / 6|3|原 23 脚本最近目标、2.25 m 停步与连击条件。|

每个剧本的战斗随机状态固定为 27，战后重放同一份日志。成画使用独立 System.Random。矩阵渲染前后检查 Unity 随机状态，未见漂移。独立副本重跑，56 张 PNG 逐字节一致。T22 与 B_P4_27 也逐字节一致。战斗基线目录 Game 和 V05 执行前后共 44,410 个文件的相对路径、大小、修改时间清单一致。Motion、Stroke 脚本及原剑光着色器保留。Combat 仅替换记录和特效入口。

## 02　结构和色差

|响应向量|打法 η²|种子 η²|交互及残差|
|---|---:|---:|---:|
|A · 16×9 灰度块|{a:.5f}|{b:.5f}|{1-a-b:.5f}|
|B · 12 桶色相分布|{c:.5f}|{d:.5f}|{1-c-d:.5f}|

平衡双因素无重复设计。各因素平方和取各组向量均值到总均值的欧氏距离平方乘组内数量后求和，除以所有样本到总均值的平方和。每格一次，无法分离交互与随机误差，不做显著性推断。场次固定且 P0 特殊，高 η² 仅描述这组输入，不能推断陌生玩家的打法识别率。

全彩同打法 15 对种子的平均总变差距离为 P1–P4 依次 {', '.join(f'{x:.3f}' for x in tv[1:])}，合计均值 **{mean(tv[1:]):.3f}**。0 表示色相分布一致，1 表示无重合。P0 无客彩，按零向量纳入 η²，排除在色差均值之外。

## 03　性能

|成画阶段 / ms|平均|中位|P95|最大|
|---|---:|---:|---:|---:|
|CPU 编排|{summary('cpu')}|
|缩略图探测和构图|{summary('framing')}|
|GPU 成画|{summary('gpu')}|

编排为预热后连续 8 次 PaintComposer 的单次均值，含合并、FPS、能量和色板，不含网格、材质、读回与 PNG。取景另计 64×36 探测、同步读回、21 框评分。GPU 为 Metal 插件隔离命令缓冲区 GPUEndTime − GPUStartTime，逐图预热后单测一次，含 1920×1080 双倍线性尺寸渲染及缩至 960×540，不含导出。频率变化会影响单次值。实际演出使用 1280×720，保存时重绘 2048×1152。离线 GPU P95 不能用作试玩帧率保证。

|P4 窗口回放|帧数|模拟平均 μs|中位 μs|P95 μs|GPU 均值 ms|GPU P95 ms|
|---|---:|---:|---:|---:|---:|---:|
"""
for label,vals in zip(['关闭记录及受击提示','V08 开启'],perf):
    report+='|'+label+'|'+str(vals[0])+'|'+ '|'.join(f'{x:.3f}' for x in vals[1:])+'|\n'
report+=f"""
在 1280×720 窗口预热一轮、交错八轮，每轮去掉最初六步。CPU 用 Stopwatch 包围 Simulate，含提交等待。GPU 取 FrameTimingManager 最新帧，可能滞后。开启相对关闭，CPU 均值变化 {perf[1][1]-perf[0][1]:+.2f} μs，GPU P95 变化 {perf[1][-1]-perf[0][-1]:+.3f} ms。九轮均为 6 杀、3 血，终局 RNG 哈希一致。移除 CourtWash 纹理和逐帧 Apply，受击彩点复用 Impact 已有的正向飞溅，战时不跑成画着色器。记录本身仍有 CPU 成本。控制组短测存在波动，不能证明绝对零回归。历史 V06 Feed 391.73 μs、Metal HUD P95 4.27 ms 的场景、采样工具及区间不同，不能据此宣称提速。

## 04　最弱三张与取舍

1. [B_P2_89.png](Output/B_P2_89.png)　墙角绿色几乎吞掉藤黄。最大色相桶占彩像素 {pct(max(data['B_P2_89']['hues']))}，白锋可读，近看仍显单调。建议保留角落构图，减小主色重叠时的浓度优势。
2. [B_P4_27.png](Output/B_P4_27.png)　上方白弧挤成一团，局部黑白切换过硬，终笔被多圈白锋压住。建议让相邻次要剑骨逐笔收细。
3. [B_P0_211.png](Output/B_P0_211.png)　留白 {pct(data['B_P0_211']['white'])}，内弧像同心钩，整面缩略观看时视觉重量低。建议拍板允许无命中局单独放大取景，仍不补客彩。

**范围和偏差**　仅实现 16:9。取景评分用源彩场缩略图和剑骨路径边界，留出主笔安全边。P0 三种同类招式按三剑周期内相邻记录合并，保留三条真实弧线。日志容量 112 条轨迹，单条 32 B 元数据加 32 B 路径，另有 16 次接触、24 个来路点、5 次受伤及收剑数据，固定有效载荷约 7.7 KiB。超长局优先淘汰空挥。路径相对中心每轴量化 6 cm。收剑根据清场瞬间位置和朝向构造短回锋，未采集独立收鞘动画。60/30/10 是四主、两过渡、末杀小滴的分配意图，未硬性约束最终像素比例。末杀滴墨按一次小半径处理，显影过程中采用时间连续变形。画墙的 P0 保留小朱印。初始落彩率是未梳流、未裁切、固定微纹理的 64×36 密度探测，阈值 25/255。

## 05　逐图数据

Unity 导出 RGB24 与 PNG，Python 标准库每 3 像素取样。亮度 Y′ = 0.2126R + 0.7152G + 0.0722B，三档分界 110、205。留白为 Y′ ≥ 222 且通道极差 < 38，包含雪白剑锋。重心以 max(231 − Y′, 0) 加权，左下原点。主色为通道极差 > 32 的像素中最大 30° 色相桶占比。数值受桶边界影响，灰度及无客彩标为 —。

|图|留白|暗 / 中 / 亮 %|主色|初彩|梳 / 笔|CPU ms|GPU ms|
|---|---:|---:|---:|---:|---:|---:|---:|
"""
for m in 'AB':
    for row in groups(m):
        for k in row:
            v=data[k]
            tone=' / '.join(f'{100*x:.1f}' for x in v['light'])
            hue=pct(max(v['hues'])) if m=='B' and 'P0' not in k else '—'
            report+=f"|[{k}](Output/{k}.png)|{pct(v['white'])}|{tone}|{hue}|{pct(v['initial'])}|{v['ops']} / {v['bones']}|{v['cpu']:.4f}|{v['gpu']:.3f}|\n"
report+="""
## 06　复现

在 V08 目录运行 `zsh build.sh` 可重建本机签名包、矩阵、窗口性能回放、统计和画墙。会更新同名输出。仅复算可运行 `python3 stats.py matrix && python3 publish.py`。包与 Output 保持同级目录布局，P 收藏路径为 Output/Saved。键鼠操作沿用原版，R 重开换种，Esc 暂停，V 切换震动。实测通过程序调用与键位共用的保存、重开逻辑，未人工逐键通关。

[模拟和 Metal 原始日志](Output/matrix.log) · [特征向量](Output/features.json) · [交错测试](Output/bench.csv) · [窗口日志](Output/bench.log) · [原工程编译](Output/baseline.log) · [构建日志](Output/build.log)
"""
(root/'M1验收报告.md').write_text(report)
print(perf)
