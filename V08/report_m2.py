from wall_m2 import *
a,b=eta('A','gray')
tv=[spread(row) for row in groups('B')[1:]]
largest,kmax=max((max(data[k]['hues']),k) for row in groups('B')[1:] for k in row)
def vals(key):return [d[key] for d in data.values()]
def timing(key):
    x=vals(key)
    return f'{median(x):.4f} | {p95(x):.4f} | {max(x):.4f}'
def width(path):
    pix=path.read_bytes()
    xs=[i%960 for i,r in enumerate(pix[::3]) if r<92]
    return 1+max(xs)-min(xs)
zoom=mean(width(out/(k+'.rgb'))/width(root/'Archive_M1'/(k+'.rgb')) for k in groups('B')[0])
color=json.loads((out/'color.json').read_text())
def col(key):
    r,s,d=color[key]
    return f'{s[0]:.2f} | {s[1]:.2f} | {d:.3f}'
v=color['window'][0]
p0=[data[i]['white'] for i in groups('B')[0]]
report=f'''# 无客喜宴 · V08 / M2 验收报告

[同帧画墙](对照墙_M2.html)　/　[Mac 试玩包](Builds/InkCourt08_M2.app)　/　[实机定格](Output/playback.png)　/　[2K 纯画](Output/collection.png)　/　[M1 留档](Archive_M1)

**评审建议**　保留客彩驱动的抽象墨流和两笔上限。先看画墙第一个标签中的 P2 / 89、P4 / 27 与实机对照，再切换到黑白墙看同一行四个轮廓。所有固定输入和种子均已列出。

## 验收读数

|维度|M1|M2|目标|
|---|---:|---:|---:|
|黑白结构 η² 打法|0.9939|{a:.4f}|0.50–0.78|
|黑白结构 η² 种子|0.0021|{b:.4f}|0.12–0.35|
|全彩跨种子色相总变差均值|0.8527|{mean(tv):.4f}|≥ 0.75|
|24 张有彩作品最大色相桶|95.7%|{pct(largest)}（{kmax}）|< 75%|
|P2 / 89 主色桶|95.7%|{pct(max(data['B_P2_89']['hues']))}|< 75%|

按 M1 同口径从 Unity RGB24 每 3 像素取一点，亮度 Y′ = 0.2126R + 0.7152G + 0.0722B。A 墙将整张卡纸分为 16×9 块，对每张图的 144 维亮度均值向量做双因素平方和分解。各因素 η² 为各组均值相对总体均值的平方距离按组大小加权后除以总平方和。余量 {1-a-b:.4f} 包含交互和残差。每格仅一场，画幅和装裱也贡献方差，无法单凭此项推断玩家辨识率。

色相采用通道极差 > 32 的像素、12 个等宽 HSV 桶。每种打法六个种子两两比较 15 对，距离为归一化直方图 L1 差的一半。P1–P4 依次为 {", ".join(f"{x:.4f}" for x in tv)}。空挥无客彩，省去 P0。留白阈值同 M1，Y′ ≥ 222 且通道极差 < 38，含装裱外纸。

## 运行与开销

Unity 6000.6.11f1，URP，Apple M3，Metal。实测 [原始矩阵日志](Output/matrix.log)、[逐图特征](Output/features.json)、[窗口日志](Output/bench.log)。下表单位均为 ms。

|项目|中位|P95|最高|
|---|---:|---:|---:|
|CPU 编排|{timing('cpu')}|
|探测、读回与选框|{timing('framing')}|
|单次 512×288 烘焙|{timing('bake')}|
|960×540 成画|{timing('gpu')}|
|1280×720 成画|{timing('window')}|

两个输出分辨率的验收线均为中位 < 2.5、P95 < 4。烘焙独立计时，50 次有 {sum(t>=.3 for t in vals('bake'))} 次 ≥ 0.3 ms。预烘焙的峰值目标{('尚未全数通过' if max(vals('bake'))>=.3 else '已通过')}。首帧缩略图同步读回仍有成本。每格每尺寸预热后测一次，用 Metal 命令缓冲区结束与开始时间相减，按最近秩统计 P95。成画计入墨流、材质、主锋和印，不含独立烘焙、文件编码、屏幕合成和末帧 2K 缓存。M1 为双倍线性尺寸渲染后缩图，本轮使用原生分辨率，差异也包括采样量变化。CPU 编排计时取连续八次均值。

## 颜色和交互

项目为 Linear。画作 RT 显式使用 sRGB，用单独的 Mounted 材质采样并输出，取消旧 GUI 贴图路径的重复提亮。实机定格使用 2048×1152 缓存，后续只显示缓存和界面。按 P 收藏纯画，提示持续 1.5 秒。斗笠人物按收剑点映射，仅在实机叠加。画芯下缘距底约 81 px，提示栏占底部 72 px（720p）。[反馈截图](Output/saved.png)　[重开截图](Output/reset.png)

|画面|平均 Y′|Y′ 标准差|相对 T22 的 RGB 平均绝对差 / 255|
|---|---:|---:|---:|
|T22|{v[0]:.2f}|{v[1]:.2f}|0|
|实机截图|{col('window')}|
|2K 收藏图|{col('hd')}|

[色差数据](Output/color.json) 以 32×18 分区的中间 26 列、15 行比较，去掉底栏，保留实机点景人物。不同分辨率下的纸纹和笔锋会有亚像素差异。T22 和 B_P4_27 的 PNG 逐字节一致。保存和重开经自动回放调用与按键共用的逻辑验证，没有人工逐键通关。

## 美术与工程记录

- 实战仍用 P0 原地百剑、P1 换位百剑、P2 墙角 4 剑、P3 满蓄拔刀 5 剑和两次瞬身、P4 最近目标 12 剑。原始判定和敌人逻辑沿用 M1，成画随机数与战斗独立。P0、P1 是压力脚本，P1 的前 93 剑使用测试换位。
- P0 三条原始招式弧线保留。以 R < 92 的墨迹横向跨度比较六组原图，平均放大 {zoom:.2f} 倍，留白 {pct(min(p0))}–{pct(max(p0))}。其余作品只显示一条真实主锋和 0.058 m 收剑余锋，后者约为原宽的 36%。水彩和厚涂露出 Court 纸色，写意全笔用焦墨。
- 形变能量区间 33–66。源场使用 80×45 网格单元计算有方向的客轨、接触和 w^1.5 归一化 KM 混色，叠辅色透明罩染，光栅化至 512×288 RT。末杀霞色随源场经历整段逆映射，包含最后几梳，没有单独延迟到倒数第四梳才注入。主通道用 192×108 网格单元做逆映射，每片元一次双线性取源色，再按画布空间叠加纸谷沉淀与刀脊。极细轨迹可能因插值损失局部细节。
- 初轮刀面出现重复方框，改成画布空间连续宽块，消除规则单元边界。调整辅色罩染后低饱和过渡区仍可能显灰。装裱选择参考击杀范围与种子，宽散阵势和圆相限制过窄画幅。
'''
(root/'M2验收报告.md').write_text(report)
report+='''
## 最弱三张

1. [B_P1_89.png](Output/B_P1_89.png)　竖幅上方的深绿色团与下方断开，分散交锋的轨迹保留下来，但视线容易被上缘截断。建议把最大空隙和边缘独立色团也纳入取景评分。
2. [B_P1_137.png](Output/B_P1_137.png)　淡彩紫红在窄幅两侧被截，主锋在浅色过渡中很难辨认。最大色相桶接近 75% 门槛，应优先保留色团间的一段透纸过渡。
3. [B_P3_89.png](Output/B_P3_89.png)　拔刀交点落在很亮的藤黄上，细锋与纸白的明度差太小。缩略图里较难读出五次拔刀的方向。可尝试让锋侧积色稍深，保留当前的细笔宽度。

## 核对与复现

- 交付包含 20 张黑白、30 张全彩及 6 张演出帧，已逐行查看。M1 的九张指定对照图在动工前归档，比较页内嵌原文件。最后一次窗口回放保存的 PNG 与批处理 collection.png 逐字节一致。重开后画作引用、剑轨和接触均清空并更换种子。窗口测试五轮终局均为 6 杀、3 血，同进程随机状态哈希一致。
- 在 V08 下运行 `zsh build.sh` 重新构建、签名并运行矩阵与窗口测试。会刷新同名输出。已有数据可用 `python3 stats.py matrix && python3 colorcheck.py && python3 wall_m2.py && python3 report_m2.py` 重新生成。保留 M1 的批处理入口参数，以便对照。建议保留 Builds 与 Output 的相对目录。Mac 本机临时签名，未做对外公证。
- 战斗基线目录 Game 与 V05 在本轮开始和结束时的路径、文件大小、修改时间清单一致。V08 副本的 Motion、Combat、CombatPaintLog、Stroke、Impact 与 M1 归档内容一致。
- [构建日志](Output/build.log)　[源场](Game/Assets/Resources/SourceField.shader)　[墨流](Game/Assets/Resources/InkMarbling.shader)　[剑锋与印](Game/Assets/Resources/PaintStroke.shader)　[实机展示](Game/Assets/Resources/Mounted.shader)

## 全部样本

每行依次给出全纸留白、最大色相桶、CPU 编排、单次烘焙、两档成画 GPU 耗时。时间单位均为 ms。黑白和空挥不计算主色。
'''
for mode in 'AB':
    report+='\n### '+('黑白结构' if mode=='A' else '三派成画')+'\n\n|图|画派与版式|留白|主色|CPU|烘焙|540p|720p|\n|---|---|---:|---:|---:|---:|---:|---:|\n'
    for row in groups(mode):
        for k in row:
            d=data[k]
            hue=pct(max(d['hues'])) if mode=='B' and 'P0' not in k else '—'
            report+=f"|[{k}](Output/{k}.png)|{describe(k)}|{pct(d['white'])}|{hue}|{d['cpu']:.4f}|{d['bake']:.4f}|{d['gpu']:.4f}|{d['window']:.4f}|\n"
(root/'M2验收报告.md').write_text(report)
