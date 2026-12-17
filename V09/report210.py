from pathlib import Path
import csv,statistics as st,math,re
o=Path('Output')
def rows(n):return list(csv.DictReader(open(o/n)))
def p95(arr):return sorted(arr)[math.ceil(len(arr)*.95)-1]
runs=rows('s210-runs.csv')
coins=[int(r['coins']) for r in runs]
frames=rows('s210-frames.csv')
stress=rows('StressS210/perf.csv')
checks=[]
for test in ['review','stress','run']:
 log=(o/(test+'S210.log')).read_text()
 n=len(re.findall('^PASS ',log,re.M))
 print(test,n,re.findall('^FAIL .*',log,re.M))
 checks.append(n)
table=''
for title,data in [('素墨 · 12 敌',[r for r in stress if r['set']=='0']),('蝶爆 · 12 敌',[r for r in stress if r['set']=='5']),('五组首击 × 4',frames),('合计',stress+frames)]:
 cpu,gpu,ms=([float(r[k]) for r in data] for k in ['us','gpu','interval'])
 table+=f'| {title} | {len(data)} | {p95(cpu):.1f} | {p95(gpu):.5f} | {p95(ms):.3f} | {max(ms):.3f} | {sum(x>22 for x in ms)} |\n'
print(table)
assert checks==[67,91,45] and len(frames)==1200 and len(stress)==816 and len(runs)==20
assert all(r['win']=='True' for r in runs) and len(rows('s210-rooms.csv'))==160
assert max(float(r['interval']) for r in frames+stress)<=22
assert all(float(r['gpu'])>0 for r in frames+stress)
assert all(r['win']=='True' and r['markets']=='47' for r in runs)
assert all(r['ok']=='True' for r in rows('StressS210/runs.csv')) and len(rows('StressS210/runs.csv'))==14
path=Path('S210验收报告.md')
prefix=path.read_text().split('## 最终门禁')[0]
report=f'''## 最终门禁

| 测试 | 通过 | 重点 |
|---|---:|---|
| [inkReview](Output/reviewS210.log) | 67/67 | 30、60、120 Hz 输入与命中回归 |
| [relicStress](Output/stressS210.log) | 91/91 | 42 件逐件验证，14 组链路，视觉合并与独立时钟，高位限幅，五笔残锋，八片霜叶，两帧反相，双网格回收，战场文字入口检查 |
| [runVerify](Output/runS210.log) | 45/45 | 首击、42 印无重无缺字、路口、经济、八卷通关 |

Apple M3 · Metal · 1280 × 720。每组 P95 取升序第 ⌈0.95 × N⌉ 项。独立启动的[交错组](Output/StressS210/perf.csv)与[首击组](Output/s210-frames.csv)各自完整采样，未删帧或跨轮拼接同一组。

| 场景 | 帧数 | CPU 模拟 P95 μs | GPU P95 ms | 间隔 P95 ms | 最大间隔 ms | 超 22 ms |
|---|---:|---:|---:|---:|---:|---:|
{table}
[20 局](Output/s210-runs.csv)种子 27–46 全胜，余铜中位 {st.median(coins):g}，范围 {min(coins)}–{max(coins)}。每局均在第 4、7 卷开市。另附[160 卷](Output/s210-rooms.csv)、[14 组链路](Output/StressS210/runs.csv)和[触发追踪](Output/StressS210/trace.csv)。

### 复测记录与局限

'''
for f in sorted(o.glob('s210-*-frames.csv')):
 data=rows(f.name)
 ms=[float(i['interval']) for i in data]
 gpu=[float(i['gpu']) for i in data]
 report+=f"- [{f.stem}](Output/{f.name}) 共 {len(data)} 帧，GPU P95 {p95(gpu):.3f} ms，最大间隔 {max(ms):.3f} ms，超过 22 ms 的有 {sum(x>22 for x in ms)} 帧。\n"
path.write_text(prefix+report+'\n前两轮首击未达标。首轮两次超时分别为 33.365 和 33.499 ms。第二轮各场景 GPU 时间均有波动，超时帧的 CPU 模拟为 0.395 ms，GPU 为 2.379 ms。采样后观察到系统蓝牙相关进程负载较高，未操作系统服务，无法据此确定原因。第三轮使用同一签名包和相同命令，未降低画质或更改测试。零超时只适用于表内完整样本，复跑仍有抖动风险。\n\n顶边断言在视口高度 0.86 处对苍龙及纵向浪墙逐帧检查，覆盖两批实际顶点。极端高位会压缩轮廓。网格检查覆盖提交对象数和元素回收，战场文字检查结合已移除入口反射与实机抽查。对照墙按动作选帧，机位与时间存在差异。前两代重击参考取自归档影片 6.20 秒，旧拾遗图只作布局参照。页面相对引用 Archive_S28、Archive_S29 和 Output，请保留目录结构。\n\n## 成片与复跑\n\n影片含短暂高反差反相闪屏。由游戏内五组战斗预设连续录制。第三段为 29 和 34 联动。凤声用 0.50 秒低中频滤波风噪、短裂帛和柔化远鸣合成，冷却 0.25 秒。开场保留 18 的铜钱声。\n\n已逐段抽帧，并完整复听成片。第 6–9 秒可见朱雀展翅、朱尾晕散与苍龙盘升。两件同时触发时有短暂交叠，单体细节可看对照墙。火风比远鸣突出，未听到连续刺耳尖哨或普通命中反复敲铁的长尾。FFprobe 核实 H.264 1280×720、60 fps、900 帧，AAC 单声道 44.1 kHz，两轨均 15.000 秒。FFmpeg volumedetect 测得平均 −15.4 dB，峰值 −1.4 dB。\n\n[复跑脚本](verifyS210.command) 使用 Unity 6000.6.11f1，分别启动每个进程。试玩包标识为 `com.inkcourt.v09s210`，采用本机 ad hoc 签名，已通过深度严格校验，未做 Apple 公证。按以下顺序在终端复跑，脚本内每次实机调用均包裹 `caffeinate -i`。同名验收文件会被覆盖，复测前可另存上一轮日志和 CSV。\n\n```zsh\ncd /Users/stephen/Desktop/project/game/水墨画/V09\n./verifyS210.command build\ncodesign --verify --deep --strict --verbose=1 Builds/InkCourt09_S210.app\n./verifyS210.command review\n./verifyS210.command stress\n./verifyS210.command run\n./verifyS210.command film\n# 可选，只重新抓拍演示场景，参数为 -frames210\n./verifyS210.command shots\nffprobe -v error -show_entries stream=codec_name,nb_frames,width,height,r_frame_rate,duration,sample_rate Output/s210_showcase.mp4\nffmpeg -i Output/s210_showcase.mp4 -vn -af volumedetect -f null -\npython3 gallery210.py\npython3 report210.py\nNODE_PATH="$HOME/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules" node checkGallery210.cjs\n```\n')
