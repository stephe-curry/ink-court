from pathlib import Path
import csv,re,hashlib,statistics,math
o=Path('Output')
def rows(p):
 return list(csv.DictReader((o/p).open()))
def count(f):
 s=(o/(f+'.log')).read_text()
 assert not re.search(r'^FAIL|Exception:',s,re.M)
 return len(re.findall('^PASS ',s,re.M))
assert [count(k) for k in ['reviewS2','stressS2','run','plum']]==[67,59,30,5]
assert (o/'s2-before.txt').read_bytes()==(o/'s2-after.txt').read_bytes()
checks=re.search("checks='(.*?)'.split",Path('report.py').read_text())[1].split('|')
checks+='拔刀折返形态与 70% 伤害|穿敌后替身能吸引近敌|暴击夺两铜并追针|十击凝盾，挡伤反震|雷击伤害与落雷记录|两矿彩增幅 18% 与追踪剑气|瞬身派生三朵莲|精闪后旋风斩扩大范围|致命伤免死回两墨并维持背包数量|杀敌后提速和三秒计时|邻敌受伤，原目标排除|血量低于阈值时小伤也能斩杀|背击必暴|刷新扣款及永久暴率|连续命中递增、换目标复原|120 铜扣 48 并齐射三剑'.split('|')
defs=re.findall(r'new\((\d+),"([^"]+)","([^"]+)"',Path('Game/Assets/Relics/RelicCatalog.cs').read_text())
assert len(defs)==len(checks)==40
run=rows('expeditions.csv')
times=[float(row['seconds']) for row in run]
items=[int(row['items']) for row in run]
assert len(run)==10 and all(r['win']=='True' for r in run) and min(items)>=12 and max(items)<=18
s=f'''# 无客喜宴 · V09 S2 验收报告

2026 年 12 月 16 日　／　Unity 6000.6.11f1　／　Apple M3 · Metal · 1280 × 720

[Mac 试玩包](Builds/InkCourt09_S2.app)　[离线画廊与墨梅盲测](S2验收对照.html)　[源码](Game/Assets)　[S1 留档](Archive_S1)

## 结果

四套命令均正常退出。连续种子 27–36 全部打到第八院并获胜，终局持有 {min(items)}–{max(items)} 件，含同名层数，均值 {statistics.mean(items):.1f} 件。纯战斗中位 {statistics.median(times):.1f} 秒，最慢与最快相差 {max(times)/min(times):.2f} 倍。{sum(300<=t<=480 for t in times)} 局纯战斗在 5–8 分钟内，其余更快。没有测试真人阅读、犹豫、鼠标移动和选购时间，不能把自动成绩等同于真人通关率或保证每局时长。

|命令|结果|证据|
|---|---:|---|
| -inkReview |67 PASS|[原生 30、60、120 Hz 与敌伤](Output/reviewS2.log)|
| -relicStress |59 PASS|[40 单件、3 边界、14 场景、2 性能](Output/stressS2.log)|
| -runVerify |30 PASS|[剑意、鬼市、四签、变体、词缀、重开及十局](Output/run.log)|
| -plumVerify |5 PASS|[册页杀数与事件计数](Output/plum.log)|

### 试玩方式

打开应用默认入宴。点竖笺或按 1、2、3 选本命，移动用 WASD，停下后移动鼠标瞄准。左键可长按，弹反须新点按，右键按住再松开蓄击，空格瞬身。战斗中 Tab 或 Esc 查谱，滚轮翻页，悬停看当前层数数值。R 重新入宴。F9 切换开发沙盒，切换会结束当前局。沙盒保留 0–5、G、T、Y、Tab、H、R。

Mac 包使用本机临时签名，已通过 codesign --verify --deep --strict，未做发行公证。V09 中运行 `./verifyS2.command` 会重建、签名、依次复跑四套命令。用 `python3 galleryS2.py` 和 `python3 reportS2.py` 重新生成图录与统计，仅用标准库。画廊已在独立 Chrome 实测切页、28 张内嵌图片解码、放大翻页、盲选、揭晓和重新洗牌。

## 隔离与回归

动工前复制 Assets、报告、八张原图及旧画廊到 Archive_S1，源目录递归比对一致。S2 使用单独应用路径与标识，沙盒截图、压测表写入 Output/StressS2，保留 S1 原图。用 check.py 在根目录按路径列出文件并计算 SHA-256。Game 17,307、V05 27,103、V08 18,738，共 63,148 项。[前清单](Output/s2-before.txt)与[后清单](Output/s2-after.txt)逐字节相等，清单 SHA-256 均为 `{hashlib.sha256((o/'s2-before.txt').read_bytes()).hexdigest()}`。

原生 Proof 两张 strike、recoil 与 S1 保存的纯净 V06 图逐字节相同。S2 不含正式刀宗、轮回或局外存档。墨梅仅在独立命令下记录与绘制。

## 八院与掉落

[十局明细和实际持有](Output/expeditions.csv) · [首轮平衡记录](Output/pilot-first.csv)

|种子|剑意|过院|件数|斩敌|战斗秒|最深链|单击峰值|余铜／花费|
|---:|---|---:|---:|---:|---:|---:|---:|---:|
'''
for r in run:
 r['style']=['','疾风','重山','游龙'][int(r['path'])]
 s+='|{seed}|{style}|{room}|{items}|{kills}|{seconds}|{depth}|{burst}|{coins}／{spent}|\n'.format(**r)
s+='''
自动玩家以 30 Hz 调用游戏模拟，追最近目标，重山优先精准蓄击，预判敌招和爆圈后向空处闪避。首轮偏好高稀有度，十局七胜，纯战斗偏短。最终版增加波次，选宝优先 18、28，避免盲取 24，第一岔交替选死斗或宝物，第二岔进鬼市，第三岔按持有量补货或取宝。所有局都使用真实受伤、扣钱、掉落和选宝规则。该路线刻意争取通关和件数，四签另测。多次弃宝、拒签、空手离市可低于 12，反复购物或夺铜可超过 18，未暗补或强行封顶。

种子 27 的纸蝶、溅射和夺宝构筑仅用 188.47 秒，28 的重山局用 406.47 秒。两者同时受路线、剑意、敌群与操作策略影响，无法单独归因于某件道具。十局覆盖到 15 件，未证明 16–18 件常见。

### 未指定参数的选择

- 每院 4 加院号波，死斗加一波并增加每波人数。第一院素墨，第二院起混编，第六院固定残墨疾风，保证有一次额外三选一。第八院为九敌一波的变体混编。换院恢复两滴至上限，波间不回血。正常院按击杀进度发铜，清场再给 10，疾风清场给 20。道具震落的铜另计。
- 画皮易骨永锁一墨并得一件指定奇物和 30 铜，以血换宝扣一墨得奇物，另两签为买命添墨（12 铜回两滴）及散财求珍（18 铜换奇物）。一墨禁用前两签。鬼市买、刷均累计花费，38 仅在刷新、弃宝时累加。
- 40 持币不足 10 不扣款、不生剑。否则四成向下取整，至少 10，花 30／45 铜升至两／三剑。叠层增加每剑伤害。33 不足两件时销毁可用数量，回两滴受永久上限约束。特殊机制共用既有因果队列，持续伤害须先由挥剑、穿敌等操作启动。

## 四十件道具

按主要效果互斥归类。改变打法指更改招式、触发时机、资源决策或生存规则，纯数值包括只提高伤害、暴率或速度的条件增益，其余计入追加连锁。该口径便于复核，不能替代对构筑差异的真人评价。
'''
numeric={1,2,5,6,17,19,20,34,37,38,39}
chain={10,11,12,13,15,16,23,35}
s+=f'\n改变打法 {40-len(numeric|chain)} 件（{(40-len(numeric|chain))*2.5:g}%），纯数值 {len(numeric)} 件（{len(numeric)*2.5:g}%），追加连锁 {len(chain)} 件（{len(chain)*2.5:g}%）。\n\n|号|道具|目录|主要效果|直接断言|结果|\n|---|---|---|---|---|---|\n'
for k,name,kind in defs:
 i=int(k);assert f'PASS {i:02d}\n' in (o/'stressS2.log').read_text()
 typ='纯数值' if i in numeric else '追加连锁' if i in chain else '改变打法'
 s+=f'|{i:02d}|{name}|{kind}|{typ}|{checks[i-1]}|PASS|\n'
s+='''
### 收敛与性能

[场景矩阵](Output/StressS2/runs.csv) · [环形日志导出](Output/StressS2/trace.csv) · [原始帧耗时](Output/StressS2/perf.csv)

满配 40 件，11、15、23 各三层。六敌 210 个总派生，单链峰值 47，十二敌 204 个总派生，单链峰值 48，89 次防重入、31 次上限拦截，均无重复死亡、重复发钱或重开残留。27 的额外收入单列核账。停手后额外推进最多五秒，覆盖墨莲 3.5 秒寿命，核验待处理队列为空。每件测试仅覆盖表内主断言，未穷举所有层数与排列。

每组 378 个样本，12 敌素墨与蝶爆交错各三段，预热后取最近秩。CPU 只计 Simulate，GPU 使用 FrameTimingManager，间隔取 Unity 更新间隔，不含截屏编码。

|组别|CPU 均值 μs|CPU P95 μs|GPU P95 ms|间隔 P95 ms|最长间隔 ms|
|---|---:|---:|---:|---:|---:|
'''
for label,key in [('素墨','0'),('蝶爆','2')]:
 data=[x for x in rows('StressS2/perf.csv') if x['set']==key]
 def vals(k):return sorted(float(r[k]) for r in data)
 def p(k):return vals(k)[math.ceil(.95*len(data))-1]
 s+=f"|{label}|{statistics.mean(vals('us')):.1f}|{p('us'):.1f}|{p('gpu'):.3f}|{p('interval'):.3f}|{max(vals('interval')):.3f}|\n"
s+='''
两组 CPU 和 GPU P95 均有余量。素墨组出现一次 40.378 ms 间隔，不能宣称每帧都稳在 60 fps。采样覆盖 S1 对照和蝶爆，未对十二波终战做长时间性能保证。

## 逐图检查

已看完画廊 10 张界面、13 张战斗、5 张册页，以及 StressS2 的 8 张沙盒对照。界面与战斗取自运行时固定场景，通关页是自动局实绩，死亡页为主动制造致命伤的界面样本。单帧无法核验全部手感。

- 红帖三列识别明确，HUD 重叠提示可见，单墨金字与收窄框有效。战利品和市场的同一纹章便于认物，缺额可读。右卷留出战斗背景，签筒锁血预告在按钮上方。图谱双页可见，结算两侧信息分开。
- 焚纸红环与活人红袍可区分，影行与晦月的淡隐较接近，甲偶比邻敌更黑更大。灯笼与轿轨可辨，轿影经过时斗笠清楚。纸祟混编色块很醒目，疾风的速度只能在动态中判断。折返蓝锋较短，金雷可见，莲花一朵已引爆，浮剑三柄分开。复核旧沙盒图，阵纹交叠减弱，蝶爆中倒地者更快褪色。

### 最不满意的三处

1. 三选一和鬼市正文在缩图中细小，部分几何纹章过于相像。S3 可为刀宗、反击和身法分别建立识别度更高的笔画轮廓，并增加按住查看大字说明。
2. 末院靠十二波同类混编拉长时间，晚期打法有重复感。刀宗应取代其中几波，给背击、弹反和蓄力各留可辨认的窗口。轮回应先测跨轮重置与长时掉帧，再增加敌人数。
3. 墨梅对极端空间分布很敏感，但轨迹偏直，密集花蕊与焦折易相互遮盖。仅凭五张图很难区分静止百剑与全程静止未出剑。建议先做真实盲测，再决定是否收入行卷。

<details><summary>墨梅核查记录（先盲猜再展开）</summary>

[坐标与事件](Output/plum.csv)。固定种子 27。P0 为原地固定步法、无接敌的百剑对照，仅留墨节。P1 为满场折返，六花分散，轮廓像路线图。P2 五花挤在左下角。P3 三朵红蕊沿斜线散开。P4 十二花与三次受击挤在中央，焦折辨识最弱。路径保留位移采样，花按真实倒下坐标投影，花梗连至最近路径点。五项 PASS 核验杀数和事件，无法证明观众猜得出。画廊的墨梅页默认打乱且隐藏标签。

</details>
'''
Path('S2验收报告.md').write_text(s)
