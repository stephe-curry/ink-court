from pathlib import Path
import csv,statistics as st,math,re
o=Path('Output')
def rows(n):return list(csv.DictReader(open(o/n)))
def p95(arr):return sorted(arr)[math.ceil(len(arr)*.95)-1]
runs=rows('s29-runs.csv')
coins=[int(r['coins']) for r in runs]
frames=rows('s29-frames.csv')
stress=rows('StressS29/perf.csv')
checks=[]
for test in ['review','stress','run']:
 log=(o/(test+'S29.log')).read_text()
 n=len(re.findall('^PASS ',log,re.M))
 print(test,n,re.findall('^FAIL .*',log,re.M))
 checks.append(n)
table=''
for title,data in [('素墨 · 12 敌',[r for r in stress if r['set']=='0']),('蝶爆 · 12 敌',[r for r in stress if r['set']=='5']),('五组首击 × 4',frames),('合计',stress+frames)]:
 cpu,gpu,ms=([float(r[k]) for r in data] for k in ['us','gpu','interval'])
 table+=f'| {title} | {len(data)} | {p95(cpu):.1f} | {p95(gpu):.5f} | {p95(ms):.3f} | {max(ms):.3f} | {sum(x>22 for x in ms)} |\n'
print(table)
assert checks==[67,84,45] and len(frames)==1200 and len(stress)==816 and len(runs)==20
assert all(r['win']=='True' for r in runs) and len(rows('s29-rooms.csv'))==160
assert max(float(r['interval']) for r in frames+stress)<=22
assert all(float(r['gpu'])>0 for r in frames+stress)
path=Path('S29验收报告.md')
path.write_text(path.read_text().split('## 最终门禁')[0]+f'''## 最终门禁

[原生回归](Output/reviewS29.log) **67/67** · [奇物与压力](Output/stressS29.log) **84/84** · [八卷流程](Output/runS29.log) **45/45**。原有断言保留，另加短剑鸣、独龙、云散、电芯熄灭、雷迹回收、七笔竹叶、八片霜叶七项。战场文字检查覆盖已移除的三个入口，并抽查实机图。泄漏检查覆盖双网格计数和清场后的活动元素。

Apple M3，Metal，1280 × 720。表中 P95 按升序第 ⌈0.95 × 样本数⌉ 项计算。最终整轮取 [816 帧交错压测](Output/StressS29/perf.csv) 与 [1200 帧首击](Output/s29-frames.csv) 全量数据。各组门槛独立判断。

| 场景 | 帧数 | CPU 模拟 P95 μs | GPU P95 ms | 间隔 P95 ms | 最大间隔 ms | 超 22 ms |
|---|---:|---:|---:|---:|---:|---:|
{table}
[20 局记录](Output/s29-runs.csv) · [160 卷明细](Output/s29-rooms.csv) · [14 组链路](Output/StressS29/runs.csv) · [事件追踪](Output/StressS29/trace.csv)

种子 27–46 全胜。余铜中位 **{st.median(coins):g}**，范围 {min(coins)}–{max(coins)}。15–90 的限制适用于中位数。

## 迭代记录与局限

[首版首击](Output/s29-first-frames.csv) 有 1 帧超过 22 ms，[第二版](Output/s29-second-frames.csv) 有 2 帧。随后两次交错压测各出现一次约 33 ms 的间隔，见[记录一](Output/s29-preflight-stress.csv)和[记录二](Output/s29-repeat-stress.csv)。这些帧的模拟和 GPU 耗时不足以单独解释整帧间隔。Metal Display Link 试验在窗口初始化停滞，已撤回。保留 Metal 三缓冲，把 [飞墨网格](Game/Assets/Impact.cs) 的重复子步更新归并到一次模拟末尾，预计算飞溅方向及每层共用色。优化后[首次交错测量](Output/s29-commit-stress.csv)仍有一帧 33.289 ms，[单独启动](Output/s29-solo-stress.csv)也出现一帧 32.508 ms。仅修改压测脚本的截图时序，将八张 PNG 采集推迟到测试后，[首次复验](Output/s29-gallery-stress.csv)和[前台复验](Output/s29-foreground-stress.csv)仍各有一帧超时。最后通过 `caffeinate -i` 让 Mac 在进程存续期间保持唤醒，未调整系统长期设置。该轮交错组达到零超时。[紧接视频编码运行的首击测试](Output/s29-afterfilm-frames.csv)在相同防休眠条件下仍出现 1 帧 33.456 ms。无法确认根因，复跑仍有偶发超时风险。最终分开启动两项压测，各自完整采样，不裁帧，不拼接同组轮次。计时区间和门槛不变。零超时描述的是最终两组完整验收样本，无法推断系统负载变化时永不掉帧。

实战片为游戏内五组预设连续录制，每组 3 秒。H.264 1280 × 720，60 fps 共 900 帧，AAC 44.1 kHz。开场铜钱声来自 18 破财消灾。成片复听并以 FFmpeg 检测，平均电平 −15.5 dB，峰值 −1.4 dB。没有外部配乐。复跑可在 V09 执行 `./verifyS29.command build`、`caffeinate -i ./verifyS29.command stress`、`caffeinate -i ./verifyS29.command review film`，待编码进程退出后单独运行 `caffeinate -i ./verifyS29.command run`，再执行 `python3 gallery29.py` 与 `python3 report29.py`。
''')
