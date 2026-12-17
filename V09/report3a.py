from pathlib import Path
import csv,math,re,statistics
out=Path("Output")
def load(name): return (out/name).read_text()
def rows(name):return list(csv.DictReader(load(name).splitlines()))
def perf(label,data):
    def series(key):return sorted(float(row[key]) for row in data)
    def p95(key):
        x=series(key)
        return x[math.ceil(.95*len(x))-1]
    t=series("interval")
    assert min(series("gpu"))>0
    return f"| {label} | {len(t)} | {p95('us'):.1f} | {p95('gpu'):.3f} | {p95('interval'):.3f} | {max(t):.3f} | {sum(i>22 for i in t)} |"
def gate(name):
    log=load(name+'S3a.log')
    assert "Exception:" not in log
    return f"{log.count('PASS ')} 通过，{log.count('FAIL ')} 失败"
runs=rows("s3a-runs.csv")
won=[i for i in runs if i["win"]=="True"]
assert [int(i["seed"]) for i in runs]==list(range(27,47))
assert runs==rows('s3a-first-runs.csv')
def detail(i):
    return '| '+' | '.join([i['seed'],['','疾风','重山','游龙'][int(i['path'])],'通关' if i in won else '止于卷'+i['room'],i['kills'],i['items'],i['coins'],i['spent'],i['seconds']])+' |'
base=rows('s3a-interleaved.csv')
strikes=rows('s3a-frames.csv')
assert len(base)==816 and len(strikes)==1200
summary='\n'.join([perf('[交错](Output/s3a-interleaved.csv)',base),perf('[首击](Output/s3a-frames.csv)',strikes),perf('同次 runVerify 总计',base+strikes),perf('[独立 relicStress](Output/StressS3a/perf.csv)',rows('StressS3a/perf.csv'))])
prior=[]
for file in sorted(out.glob('s3a-*.csv')):
    if file.name in ('s3a-interleaved.csv','s3a-frames.csv'):continue
    data=rows(file.name)
    if not data or 'interval' not in data[0]:continue
    slow=[r['interval'] for r in data if float(r['interval'])>22]
    prior.append(f"- [{file.name}]({file}) 共 {len(data)} 帧，"+('超过 22 ms 的间隔为 '+ '、'.join(slow)+' ms。' if slow else '零超时。'))
report=f"""# 入画录 · V09 S3a 验收记录

## 独立判断

这一版最值得保留的是渡江前后同一张画的变化。江心能看清青洲和雁阵，开打后中线淡下去，预警、脚底和刀口在一眼内能读清。三招里浪峰的方向改善最明显。朱雀和龙仍有飞白断续感，尤其在逆着浅纸色的尾端。S4 再处理贴图。

20 局的主要难点落在市集之前。五局在第四卷失墨，另五局止于第五至七卷。**抵达刀宗的 10 局全部通关**。全局达标仍不能说明关底压力足够。疾风、重山、游龙分别为 5/7、2/7、3/6，路线和剑意按种子轮换，二者相关。建议下一轮交叉安排剑意和路线，用真人首见测试补上预警可读性与关底难度。

[实机对照墙](S3a验收对照.html) · [19 秒混音](Output/s3a_showcase.mp4) · [本机应用](Builds/InkCourt09_S3a.app) · [运行脚本](verifyS3a.command)

## 实施对照

| 项目 | 交付与取舍 |
|---|---|
| 归档 | 先清除 S2.10 两份原始流，保留旧成片。排除顶层 Archive_S* 后用 rsync -a --checksum 全量复制，第二遍 -ani --checksum 零差异，约 4.7 GB。四份长卷资源随后复制。Court.png 与 16 张 ArtPack 图已复核。 |
| 长卷 | [Scroll.cs](Game/Assets/Run/Scroll.cs) 读取 manifest，按各片实际宽高连续拼接，半像素内缩。中央覆盖 0.90，保留约 10% 原图，0.6 秒淡变。世界锁地纸纹在背景着色器中按正交视线与 y=0 的交点计算。保留 52° 和原战区。 |
| 层次与过场 | 远景、地面、近景对焦点位移比例 0.18 / 1 / 1.28。池化阴影按高度缩放，空气透视上限 7%。[双网格绘制](Game/Assets/Relics/ScrollInk.cs)舟、涟漪、足迹、枝梢与 9 粒环境尘。渡江 5 秒、掠壑 2.2 秒、展卷 0.9 秒，空格、Esc 或左键跳过。 |
| 三招 | [PoeticAftermath.cs](Game/Assets/Relics/PoeticAftermath.cs) 使用约 170° 开放浪峰与 3.2 倍时间位移，朱雀 0.82 秒同步消隐，龙脊按首尾窗口穿出。主体笔带实测密度上限断言 0.82。 |
| 动作与声音 | Enhanced 七档顿帧 26 / 32 / 54 / 64 / 64 / 80 / 88 ms，保留连锁压缩和峰值反馈。补受击倾倒、挤压、反弹、5% 蓄力推近与十字白芒。风声按 RMS 约 −35.9 dBFS 合成，渡江叠水声。 |
| 经济 | 早卷凡珍奇绝 44/33/19/4，后卷、死斗、市集、续纸 34/33/28/5。开局送奇物。普通过卷不回血，四、七卷 14 铜买一滴，每市集一次。33 限一，28 限二。 |
| 敌阵与关底 | 5–7 卷每波 8、9、10 敌，间隔逐渐降至 0.28 秒。刀宗 D2 × 1.35，首轮 112 血，按实测从 86 上调。疾步、三扫、半月重劈，半血裂甲后折返并加跨场剑气。[Duel.cs](Game/Assets/Run/Duel.cs) 共用预警与精闪、弹反范围。整血可斩杀。 |
| 续纸 | 第八卷可归隐或再入，保留背包及余额，回两滴至上限，敌方生命乘以 1 + 0.55 × 续纸次数。原有耗铜奇物会在新卷照常结算。超过九次用十进制标号。 |

## 门禁与帧时间

- [inkReview](Output/reviewS3a.log) {gate('review')}。覆盖 30、60、120 Hz。[回归图](Logs/ReviewS3a)
- [relicStress](Output/stressS3a.log) {gate('stress')}。包含 42 印、战场文字反射、双网格、短剑鸣、方向、尾根、整血击杀、四招各自精闪与弹反、市集和轮回。6,000 个候选位中 309 件绝世。
- [runVerify](Output/runS3a.log) {gate('run')}。2,016 帧和固定种子 27–46 全部完成。签名 com.inkcourt.v09s3a，ad hoc，严格递归校验通过。

Apple M3 · Metal · 1280 × 720。按升序第 ⌈0.95 × N⌉ 项取 P95。CPU 列是模拟耗时，间隔是完整帧时间。独立 stress 另列。总计仅取同一次 runVerify 的连续两组完整样本，未剔除任何帧。

| 场景 | 帧数 | CPU P95 μs | GPU P95 ms | 间隔 P95 ms | 最大间隔 ms | 超 22 ms |
|---|---:|---:|---:|---:|---:|---:|
{summary}

### 复跑与抖动

{chr(10).join(prior)}

最终用 caffeinate -i 和 macOS LaunchServices 启动，脚本核验播放器的 COMPLETE 日志。前两次直接运行二进制，第三次通过 LaunchServices 运行。第三次首击组场景 16 第 28 帧记录到 1,017.659 ms 间隔，该帧 CPU 模拟 1.171 ms、GPU 5.260 ms，GC 次数为零。此前抖动帧的模拟及 GPU 时间均低于完整间隔。预跑中曾与构建重叠，单独执行也捕获了抖动，无法将原因归结为编译负载。下列结果只代表本机样本。

## 二十局

胜率 **{len(won)}/20，{len(won)*5}%**。通关余铜中位数 **{statistics.median(int(i['coins']) for i in won):g}**，通关模拟耗时中位数 **{statistics.median(float(i['seconds']) for i in won):.2f} 秒**。每局结束时平均持有绝世 1.05 件。统计包括败局，结算背包受替死换宝影响。[逐局背包](Output/s3a-runs.csv) · [逐卷记录](Output/s3a-rooms.csv)

Pilot 按 30 Hz 输入、90 Hz 积分上限，每 0.2 秒观察一次危险，买墨优先，轮流走三类岔路，自动跳过转场。早期每帧判断预警时曾 20 胜，模拟对反应频率敏感。测试仅衡量固定策略，未推断真人胜率。表中用时排除菜单和过场。

| 种子 | 剑意 | 结果 | 斩敌 | 持有 | 余铜 | 花费 | 秒 |
|---:|---|---|---:|---:|---:|---:|---:|
{chr(10).join(map(detail,runs))}

## 影像与复跑

验收图包含定点布场与 Pilot 通关实拍。片中为引擎内编排输入的渡江、奇物交锋、掠壑和刀宗战，1,140 帧，H.264 / AAC，60 fps。风、水及交锋音效按帧离线混音。已试听，过江能听见缓慢水响，收气短促，未听见持续尖哨或长金属尾音。[FFmpeg 电平](Output/s3a-levels.log) {', '.join(re.findall(r'(?:mean|max)_volume: [-.0-9]+ dB',load('s3a-levels.log')))}。编码解码校验后已删除临时流。对照墙核验 20 幅、视频、翻页与桌面及窄屏布局。

从 V09 目录运行。命令分行便于单项失败时保留原始输出。

```zsh
./verifyS3a.command build
codesign --verify --deep --strict Builds/InkCourt09_S3a.app
./verifyS3a.command review
./verifyS3a.command stress
./verifyS3a.command run
./verifyS3a.command film
./verifyGallery3a.command
```

单独抓拍可运行 `./verifyS3a.command shots`，对应 `-frames3a`。验收页使用同目录相对路径，需保留 Output 与 References。
"""
Path('S3a验收报告.md').write_text(report)
