from pathlib import Path
import csv,math,re,statistics as stat,hashlib
o=Path('Output')
def read(path):return list(csv.DictReader(Path(path).open()))
def series(rows,k):return [float(row[k]) for row in rows]
def q(v):return sorted(v)[math.ceil(.95*len(v))-1]
def sha(blob):return hashlib.sha256(blob).hexdigest()
def text(f):return (o/f).read_text()
def expect(f,n):
 t=text(f+'.log');assert not re.search(r'^FAIL|Exception:',t,re.M) and len(re.findall('^PASS ',t,re.M))==n
for f,n in [('reviewS25',67),('reviewS25-repeat',67),('stressS25',59),('runS25',30)]:expect(f,n)
assert 'ArtPack verified 19' in text('buildS25.log')
original={f.name:sha(f.read_bytes()) for f in Path('ArtPack').glob('[epu]*.png')}
assert len(original)==19 and original=={f.name:sha(f.read_bytes()) for f in Path('Game/Assets/Resources/ArtPack').glob('*.png')}
(o/'s25-art.sha256').write_text(''.join(f'{v}  {k}\n' for k,v in sorted(original.items())))
before=(o/'s25-before.txt').read_bytes();assert before==(o/'s25-after.txt').read_bytes()
base=read('Archive_S2/Output/expeditions.csv');run=read(o/'s25-runs.csv');rooms=read(o/'s25-rooms.csv')
assert len(rooms)==80 and len(run)==len(base)==10
for r in run:
 assert r['win']=='True' and 12<=int(r['items'])<=16 and 100<=float(r['seconds'])<=220 and 100<=int(r['kills'])<=140
assert all(1<=int(r['waves'])<=3 for r in rooms)
ts=series(run,'seconds');old=series(base,'seconds');beats=series(rooms,'seconds')
s=f'''# 入画录 · V09 S2.5 验收报告

2026 年 12 月 16 日　／　Unity 6000.6.11f1 · Apple M3 · Metal · 1280 × 720 窗口

[试玩应用](Builds/InkCourt09_S25.app)　[同景对照与全卷图录](S25验收对照.html)　[S2 留档](Archive_S2)　[本轮源码](Game/Assets)

## 结论

三套命令通过。连续十局均获胜，斩敌 133–139，持有 14–15 件，纯战斗 {min(ts):.2f}–{max(ts):.2f} 秒。平均斩敌数从 {stat.mean(series(base,'kills')):.0f} 降至 {stat.mean(series(run,'kills')):.0f}，平均战斗用时从 {stat.mean(old):.2f} 降至 {stat.mean(ts):.2f} 秒，减少 {(1-stat.mean(ts)/stat.mean(old)):.1%}。最慢局耗时为最快局的 {max(ts)/min(ts):.2f} 倍。

**单卷目标部分达成。** 80 卷有 {sum(15<=x<=30 for x in beats)} 卷用时 15–30 秒，{sum(x<15 for x in beats)} 卷更快，{sum(x>30 for x in beats)} 卷超过 30 秒，范围 {min(beats):.2f}–{max(beats):.2f} 秒。未靠强制等待或锁血补时。十局统计不包含菜单阅读、购买与暂停，无法据此保证真人每局 4–7 分钟。

### 试玩与对照

打开应用进入开卷择剑，用 1、2、3 或鼠标选笺。WASD 移动转向，松键后移动鼠标瞄准，左键连斩、右键蓄击、空格瞬身。Tab 或 Esc 打开博古谱，R 重开一卷。F9 进入开发沙盒并结束当前局，按 2、Y 可试玩十二敌蝶爆。应用为独立标识 com.inkcourt.v09s25，本机 ad hoc 签名通过深度严格校验，未做发行公证。

画廊首栏含十组同景图。点开放大后按空格原位切换，左右键翻图，Esc 收起。第二栏含十张界面图，第三栏含十一张战斗图。三栏全部 41 个图位已在本机离线浏览器解码并测试同景切换。对照场景沿用 S2 固定四敌站位与指定动作，方便核对变化。卷号、波数与击杀收益按新规则显示。第五卷与第八卷混战另取自真实短房自动局，十二敌为沙盒固定残血前排压力场景。死亡页是构造受击样本，通关页取自种子 27。

## 隔离与验证

在修改前，已将 S2 的 Assets、报告、全部 s2_*.png、十局原表、压测数据及复跑命令复制至 Archive_S2，Assets 递归比对一致。新版本使用单独应用、截图前缀和性能输出目录。历史基线与 Archive_S1 的[开工清单](Output/s25-before.txt)和[完工清单](Output/s25-after.txt)逐字节一致。清单含常规文件的相对路径及内容 SHA-256，符号链接取链接目标。总清单摘要为 `{sha(before)}`。

|受保护目录|项目数|前后相同的清单 SHA-256|
|---|---:|---|
'''
for d in ['Game','V05','V08','V09/Archive_S1']:
 lines=[x for x in before.splitlines(keepends=True) if x[65:].startswith((d+'/').encode())]
 s+=f'|{d}/|{len(lines):,}|`{sha(b"".join(lines))}`|\n'
s+='''
|命令|结果|覆盖范围|
|---|---|---|
|[-inkReview](Output/reviewS25.log)|67 PASS|无道具原生 30、60、120 Hz 及敌伤；[同包复跑](Output/reviewS25-repeat.log)再过 67 项|
|[-relicStress](Output/stressS25.log)|59 PASS|40 件单测、3 条边界、14 组收敛、2 条性能断言|
|[-runVerify](Output/runS25.log)|30 PASS|本命、市集买刷与空手离开、四签接受拒绝与禁用、变体、词缀、死亡重开和十局|

首次原生截图中 strike 文件与 V06 哈希不同，recoil 一致。[首张留档](Output/s25-proof-first.png)已保留。同一二进制复跑两张均与基线逐字节相同，未定位首次差异的成因。所有原生断言两轮都通过。

[满配数据](Output/StressS25/runs.csv)与[触发追踪](Output/StressS25/trace.csv)中，40 件同装且 11、15、23 各三层，十二敌清场共 204 个派生、最深 6、单链峰值 48，拦下 89 次重入和 31 次超限请求。通过唯一死亡、钱账守恒和停手排空断言。

## 旧版与短房实测

[旧版十局](Archive_S2/Output/expeditions.csv) · [本版十局](Output/s25-runs.csv) · [八十卷逐卷记录](Output/s25-rooms.csv)

|种子|本命|S2 敌数|S2 秒|S2.5 敌数|S2.5 秒|持有含层数|余铜／已花|最深链|
|---:|---|---:|---:|---:|---:|---:|---:|---:|
'''
for b,r in zip(base,run):
 assert b['seed']==r['seed']
 s+=f"|{r['seed']}|{['疾风','重山','游龙'][int(r['path'])-1]}|{b['kills']}|{b['seconds']}|{r['kills']}|{r['seconds']}|{r['items']}|{r['coins']}／{r['spent']}|{r['depth']}|\n"
s+='''
|卷|波次|每波人数|平均秒|最快秒|最慢秒|
|---|---|---:|---:|---:|---:|
'''
for j in range(1,9):
 group=[r for r in rooms if int(r['room'])==j]
 v=series(group,'seconds')
 s+=f"|{j}|{'／'.join(sorted(set(r['waves'] for r in group)))}|{group[0]['enemies']}|{stat.mean(v):.2f}|{min(v):.2f}|{max(v):.2f}|\n"
s+='''
- 第一至五卷基础两波，第六至八卷三波。第一次岔路选死斗只给第二卷加一波与一次选宝，人数不额外增加。普通每杀 2 铜，变体 3 铜，清场按 14 加卷号整除 2，残墨疾风翻倍。保留第六卷额外三选一奖励。
- 首次只减波次后，部分强势局不到 70 秒。现按远近交错入场，常规纸人基础生命 8、快客 7、重甲 11，每三卷再加 1。第三卷起增加变体混编。只调整战役，原生回归与沙盒仍使用各自基线。
- 连续种子 27–36 按 30 Hz 输入推进，统计包含顿帧、换波及清场等待。自动玩家优先保命，避开一命道具，交替走死斗与宝物，第三卷后进市集并买可负担的商品。重山修改为近身可连斩，距离够时再拔刀。两版的波次、耐久与自动策略都有变化，时间差不可全部归因于减波。签筒单独验证。没有为不同种子单独设规则，未对玩家人为限制持有数或补发奖励。

## 画面管线与 720p 负担

[原画逐件摘要](Output/s25-art.sha256)与源包一致，未包含预览拼图。19 张均启用 Alpha Is Transparency、Bilinear、Mipmaps、sRGB，保持原始尺寸，关闭 CPU 可读副本。[导入核验](Output/buildS25.log)及[运行时格式](Output/stressS25.log)可查。锦绫原文件为 RGBA，但整幅不透明，运行时为 RGB，其余 18 张为 RGBA。按格式逐 mip 计算共 9,041,532 字节，约 8.62 MiB，不含驱动对齐、材质、对象池与上传缓存。

上下锦绫各 20 px，占 720p 高度的 2.78%，中央保留 94.44%。不缩放战斗相机。十二枚原画纹章用于开卷、拾遗、市集、博古谱和结算。三选一正文 16 px，价格 19 px，结算说明 18 px。40 的卡面选灯笼意象，战斗浮剑用 prop_sword。常驻笔触按实际渲染帧复用 Stroke 网格；浮剑、纸蝶、轿子等使用带透明纹理的平面与角色遮罩，衍生视觉低于预警。保留 V06 原生笔触和战斗判定。

[S2 同机重测](Control/Output/StressS2/perf.csv)与[S2.5 采样](Output/StressS25/perf.csv)均使用签名包、同一十二敌脚本。每版预热后交错各三段，每段丢弃前十帧，每组 378 帧，P95 按最近秩。CPU 为 Simulate 计时，GPU 取 FrameTimingManager 最近值。新版常驻视觉在 LateUpdate 提交，因此 CPU 模拟不含这部分，另列实际 Unity 更新间隔。

|版本|场景|CPU 均值 μs|CPU P95 μs|GPU P95 ms|间隔 P95 ms|最大间隔 ms|
|---|---|---:|---:|---:|---:|---:|
'''
for label,p in [('S2','Control/Output/StressS2'),('S2.5','Output/StressS25')]:
 for key in ['0','2']:
  r=[row for row in read(Path(p)/'perf.csv') if row['set']==key]
  assert len(r)==378
  u,g,t=[series(r,x) for x in ['us','gpu','interval']]
  s+=f"|{label}|{'素墨' if key=='0' else '蝶爆'}|{stat.mean(u):.1f}|{q(u):.1f}|{q(g):.3f}|{q(t):.3f}|{max(t):.3f}|\n"
s+='''
|实机进程|最大常驻内存 MiB|系统报告峰值占用 MiB|
|---|---:|---:|
'''
for label in ['S2','S25']:
 mem=text('memory'+label+'.txt')
 values=[int(re.search(r'(\d+) +'+term,mem)[1])/1048576 for term in ['maximum resident set size','peak memory footprint']]
 s+=f'|[{label}](Output/memory{label}.txt)|{values[0]:.2f}|{values[1]:.2f}|\n'
s+='''
两次分别使用 /usr/bin/time -l 包住完整压测进程，包含启动、截图回读和 PNG 编码。S2.5 最大常驻内存增加约 19.83 MiB。内存差额包含其他代码与渲染路径成本，不能全部归入贴图。蝶爆 GPU P95 在两版均约 3.6 ms。本版两组更新间隔 P95 仍高于 16.67 ms，未出现超过 25 ms 的采样帧；这组短测不能保证全程锁 60 或长期内存无增长。

## 十组实机画面对照自评

已逐一检查画廊中的十幅并排图与其余界面、混战截帧。以下记录同时保留仍需改进的地方。

1. **三剑**。斜列可辨剑柄与穗，胭脂干锋朝向命中点。三柄剑仍共用一张图，缩小后剑身偏浅，阵列感强。
2. **灯笼**。灯架与浅墨投影能立住。靠近月门时线条和建筑接近，破坏提示仍主要靠轮廓。
3. **红轿**。有明确轿顶、帘布和拖烟，双轨有飞白。正穿斗笠时局部偏挤，角色剪影仍在轿前。
4. **莲花**。莲瓣和淡青环替代星形。浅花瓣在浅地上偏淡，尤其是两枚相邻时。
5. **落雷**。墨骨与金丝取代黑框锯齿，落点可读。分叉扰动仍偏规律，有些帧像卷起的墨绳。
6. **焚纸**。朱环边缘呈干笔，衣袂由红块收回暗墨。离远后与普通纸人的区分减弱。
7. **开卷**。暖纸、古木轴、燕与梅形成留白，手卷比例成立。画面仍比 D 图规整，三列等距略显工整。
8. **拾遗**。竖题与器物图已替换多边形，叠层预览可读。图标复用仍使部分物品轮廓相同。
9. **市集**。铜价、缺额与操作按钮分开，置灰商品的小字对比仍低于可购商品。
10. **签筒**。竹纹和签首更自然，留白可容纳代价预览。中央纸面仍偏对称。

右卷玉轴、短血条、博古谱、墨尽和通关页均已核图。十二敌蝶爆下斗笠与朱砂轨道仍能追踪；蝶群中央的消散网点和矿彩叠合后有噪点。第五卷混战截到拾取签滑入的中间帧。结算、手卷、签筒与实战已统一文案。0.5 秒扫读尚未做真人计时。

## 复跑

在 V09 运行 `./verifyS25.command` 可构建、签名并运行三套验证。旧版对照副本使用 `zsh control.command` 单独采样。之后运行 `python3 gallery25.py` 和 `python3 report25.py` 更新交付物。历史目录清单从项目根目录运行 `python3 V09/check25.py` 生成。S3 的正式刀宗、无限轮回与终局行卷均未接入。
'''
Path('S25验收报告.md').write_text(s)
