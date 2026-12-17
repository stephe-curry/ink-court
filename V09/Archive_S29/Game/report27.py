from pathlib import Path
import re,os,statistics,math,csv,hashlib,collections
os.chdir(Path(__file__).resolve().parent.parent)
o=Path("Output")
def read(f):return (o/f).read_text()
def rows(f):
    with (o/f).open() as stream:return list(csv.DictReader(stream))
def span(r,key):
    v=[float(i[key]) for i in r]
    return f"{min(v):g}–{max(v):g}"
runs=rows('s27-runs.csv')
rooms=rows('s27-rooms.csv')
stress=rows('StressS27/runs.csv')
frames=rows('s27-frames.csv')
perf=rows('StressS27/perf.csv')
assert len(runs)==20 and len(rooms)==160 and len(frames)==1200 and len(perf)==816
assert all(r['markets']=='47' and r['win']=='True' for r in runs)
balance=statistics.median([int(i['coins']) for i in runs])
assert (o/'s27-before.txt').read_bytes()==(o/'s27-after.txt').read_bytes()
checks=hashlib.sha256((o/'s27-before.txt').read_bytes()).hexdigest()
counts=collections.Counter()
for line in read('s27-before.txt').splitlines():
    f=line[65:].split('/')
    counts['/'.join(f[:2]) if f[0]=='V09' else f[0]]+=1
def metric(group,key):
    values=sorted(float(r[key]) for r in group if float(r[key])>0)
    return values[math.ceil(len(values)*.95)-1],max(values)
def tests(file):
    t=read(file)
    return f"{len(re.findall('^PASS ',t,re.M))} 项通过，{len(re.findall('^FAIL ',t,re.M))} 项失败"
stats=[]
for label,group in [('素墨 · 12 敌',[r for r in perf if r['set']=='0']),('蝶爆 · 12 敌',[r for r in perf if r['set']=='5']),('五组首击 × 4',frames)]:
    p,hi=metric(group,'interval')
    gpu,_=metric(group,'gpu')
    cpu=str(round(metric(group,'us')[0],1)) if 'us' in group[0] else '—'
    stats.append((label,len(group),cpu,gpu,p,hi,sum(float(x['interval'])>22 for x in group)))
failed=[r for r in stats if r[6] or r[3]>6]
assert len(re.findall('^PASS ',read('reviewS27.log'),re.M))==67
report=f"""# 入画录　V09-S2.7 验收报告

**{'帧时门槛未全部通过' if failed else '本轮采样通过帧时门槛'}**　·　Apple M3 / Metal　·　1280 × 720 窗口

[实机对照墙](S27验收对照.html)　[15 秒实战](Output/s27_showcase.mp4)　[Mac 试玩](Builds/InkCourt09_S27.app)

演示含高反差闪屏。游戏内 V 或暂停页“震动 / 闪屏”同时控制反相、震动和推镜。Mac 若将顶排设为媒体键，请先点游戏窗口，再按 Fn + F9，松开后依次按 1、Y。画廊中不响应游戏键。

## 本版试玩重点

没有新增按键、道具编号或玩家状态槽。仍为 42 件奇物。重击、第三剑与拔刀的剑弧加宽，镜头在重命中时推进 3.1% 或 4.1%，约 0.16 秒回弹。巅峰顿帧为 49 或 64 毫秒，冷却 220 毫秒。反相最多持续两帧且小于 40 毫秒，两次触发至少间隔 350 毫秒。四个主着色器共用全局参数，无新增反相渲染纹理。

1. **Fn + F9 → 1 → Y**　用重击将 12 敌卷至身前，观察聚拢、碰撞、二次击退与白浪。
2. **2 → Y**　先普攻挂痕，第三剑收招看齐爆。重击斩杀后点右键，可在顿帧期间提前输入满蓄拔刀。
3. **3 → Y**　观察侧翼分身与墨丝，第三剑暴击时看牵丝炸断。
4. **5 → Y**　击杀触发蝶群，在纸蝶爆发时看惊鸟与预警是否冲突。0 回到无奇物对照。

## 回归与隔离

- [原生 -inkReview](Output/reviewS27.log)　{tests('reviewS27.log')}，覆盖 30、60、120 Hz。
- [链路 -relicStress](Output/stressS27.log)　{tests('stressS27.log')}。含 42 件逐件用例、6 / 12 敌七套场景、两帧全局参数与冷却、禁闪、点睛输入缓冲和重开检查。
- [流程 -runVerify](Output/runS27.log)　{tests('runS27.log')}。三种画境、三种变体、签筒和刷新边界、20 局经济、720p 实时采样分别断言。
- 施工前将整个 Game 工程（含 Library）、Builds、Logs、Output、ArtPack 和 S2.6 脚本报告归档于 Archive_S26，并逐目录比对。保护范围内共 {sum(counts.values())} 个文件及链接，前后 SHA-256 清单逐字节相同。各目录文件数为 {'，'.join(f'{k} {v}' for k,v in counts.items())}。
- [施工前](Output/s27-before.txt) 与 [施工后](Output/s27-after.txt) 的清单摘要均为 `{checks}`。用 Game/check27.py 从项目根目录复核。

## 720p 帧时

场景 | 样本 | CPU 模拟 P95 μs | GPU P95 ms | 帧间隔 P95 ms | 最大间隔 ms | 超 22 ms 帧
---|---:|---:|---:|---:|---:|---:
"""
for row in stats:report+=' | '.join(map(str,row))+'\n'
report+="""
首击场景从开卷预热后进入，连斩、旋风、惊雷、凝墨、纸蝶各重复四次，每次连续 60 帧。另以 12 敌素墨和蝶爆交替测试，每组 3 × 136 帧。按最近秩计算 P95。首击 CPU 列为导演脚本与模拟耗时，含第 0 帧的布场，交错测试只计 Bot 与模拟。GPU 取 Unity 最近可用的 FrameTiming，受管线延迟影响，无法用同一行的 GPU 值直接归因帧间隔。原始数据见 [首击](Output/s27-frames.csv) 和 [交错压测](Output/StressS27/perf.csv)。两组均保留场景切换后的首帧。测得的是窗口播放，启动加载、写 PNG、离线录制与加速跑局分开执行。

早期测试出现 49.904 ms 间隔。已改为定向预热着色器、开卷前执行真实攻击、复用纸人模型和地影，启用显示同步。飞溅、武器笔触与短笔网格分池复用，短笔按长度调整采样，帧统计在采样结束后落盘。[改动前样本](Output/s27-before-pooling.csv) 保留供复核。优化过程中仍出现过丢帧，见 [早期链路测试](Output/beforeBrush27/perf.csv) 与 [早期首击测试](Output/beforeBrush27/s27-frames.csv)。[短笔优化后的一轮记录](Output/brush27/perf.csv) 中素墨场景出现过 68.101 ms 间隔。后续版本在 60 Hz 整数倍显示器上仅用垂直同步控帧，并将增量垃圾回收时间片设为 1 ms。单次采样只代表该测试窗口。GPU 为整帧耗时，未单独隔离 0.1 ms 影响帧成本，也未在 DX11 验证。
"""
for label,group in [('首击',frames),('交错',perf)]:
    bad=[r for r in group if float(r['interval'])>22]
    if bad:
        report+=f"\n{label}超限样本（段 / 帧 / ms）为 "+'、'.join('/'.join([r.get('scene',r.get('pass')),r['frame'],r['interval']]) for r in bad[:20])+'。\n'
report+=f"""
### 超限复核

2,016 个实时样本中共有 {sum(v[6] for v in stats)} 个间隔超过 22 ms。首击组超限帧的 GC 计数增量合计 {sum(int(r.get('collections',0)) for r in frames if float(r['interval'])>22)}。这一列只覆盖第 0 代回收计数。CPU 只覆盖模拟调用，未计入所有绘制提交、窗口合成与等待时间，现有采样无法定位超限的唯一原因。需要进一步对齐 Metal System Trace 的提交和呈现时间。

## 八卷经济与波次

种子 27–46，三种剑意轮换，首岔路交替选宝物和死斗，其后选宝物。每次市集尝试买两件，优先高价货，主动刷新。签筒另做边界测试。20 局为 30 Hz 输入加速模拟，时长包含顿帧与波间等待，不含读卡、选路和购物。每局第 4、7 卷各进一次市集。余铜中位 **{balance:g}**，范围 {span(runs,'coins')}，其中 {sum(int(r['coins'])>90 for r in runs)} 局超过 90 铜。消费策略影响结余，不能外推至所有玩家。

总计 {len(rooms)} 卷。{'、'.join(f'{k} {v} 卷' for k,v in collections.Counter(x['affix'] for x in rooms).items())}。第六卷固定残墨疾风，其他卷在素墨初庭与狂草破卷间安排。单局 {span(runs,'seconds')} 秒，{span(runs,'items')} 件，{span(runs,'kills')} 敌。见 [逐局](Output/s27-runs.csv) 和 [逐卷](Output/s27-rooms.csv)。

种子 | 剑意 | 波数 | 斩敌 | 秒 | 件 | 花费 | 余铜 | 链深
---|---|---:|---:|---:|---:|---:|---:|---:
"""
for r in runs:
    waves=sum(int(i['waves']) for i in rooms if i['seed']==r['seed'])
    report+=' | '.join([r['seed'],['疾风','重山','游龙'][int(r['path'])-1],str(waves)]+[r[k] for k in 'kills seconds items spent coins depth'.split()])+'\n'
report+="""
## 因果链收敛

[触发日志](Output/StressS27/trace.csv)　[场景明细](Output/StressS27/runs.csv)

敌人 | 预设 | 秒 | 链深 | 派生 | 单链峰值 | 防重入 | 上限拦截 | 通过
---:|---|---:|---:|---:|---:|---:|---:|---
"""
for r in stress:
    report+=' | '.join([r['count'],['素墨','风卷','一闪','分身','醉草','蝶爆','全装'][int(r['set'])]]+[r[k] for k in 'seconds depth derived peak reentry limit ok'.split()])+'\n'
report+='\n## 奇物逐件断言\n\n编号 | 奇物 | 结果\n---|---|---\n'
for n,name in re.findall(r'new\((\d+),"([^"]+)"',Path('Game/Assets/Relics/RelicCatalog.cs').read_text()):
    flag='PASS' if f'PASS {int(n):02d}' in read('stressS27.log').splitlines() else '待核查'
    report+=f'{n} | {name} | {flag}\n'
report+=Path('Game/observations27.md').read_text()
Path('S27验收报告.md').write_text(report)
print(stats, balance)

