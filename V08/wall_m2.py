from analysis_m2 import *
from pathlib import Path
import base64
styles=['厚涂刮刀','清透湿水彩','写意泼彩']
mounts=['横卷 16∶9.5','斗方 4∶3','立轴 3∶4']
def describe(k):
    v=data[k]
    return ('枯墨圆相' if 'P0' in k else styles[v['style']])+'　·　'+mounts[v['layout']]
if __name__=='__main__':
    assets={}
    def tile(k,caption,old=False):
        path=(root/'Archive_M1' if old else out)/(k+'.png')
        id=('M1' if old else 'M2')+' / '+k
        if id not in assets:assets[id]='data:image/png;base64,'+base64.b64encode(path.read_bytes()).decode('ascii')
        return f'<figure><img alt="{id}" tabindex="0" loading="lazy"><figcaption>{caption}</figcaption></figure>'
    log=['''<!doctype html><html lang=zh-CN><head><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1"><title>无客喜宴 · M2 画册</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#eae6db;color:#203d39;font:14px system-ui}main,header,nav{padding:0 3.5vw}header{display:flex;align-items:center;gap:22px;padding-top:32px;padding-bottom:16px}header b{font:17px Songti SC,serif;background:#a53927;color:#fff6df;padding:10px 8px}h1,h2{font-family:Songti SC,serif;font-weight:500;letter-spacing:.13em;margin:0}h1{font-size:34px}header span{letter-spacing:.26em;opacity:.76}nav{position:sticky;z-index:4;top:0;background:#eae6db;display:flex;align-items:center;gap:10px;padding-top:8px;padding-bottom:14px;border-bottom:1px solid #25383335}button{cursor:pointer;font:inherit;padding:10px 14px;background:transparent;border:0;color:inherit}button.active{background:#223e38;color:#f9f5ec}small{margin-left:auto;color:#58625b}main{padding-bottom:7vh}h2{font-size:21px;margin:30px 0 14px}h2 em{font:13px system-ui;color:#99422f;letter-spacing:1px;margin-right:16px}.row{display:grid;grid-template-columns:repeat(var(--n),minmax(0,1fr));gap:14px}figure{margin:0}img{display:block;width:100%;aspect-ratio:16/9;cursor:zoom-in;object-fit:contain}figcaption{font-size:12px;color:#435b53;padding:9px 0;font-variant-numeric:tabular-nums;line-height:1.7}figcaption b{color:#a63827;margin-right:12px}dialog{max-width:98vw;width:min(1550px,97vw);border:none;padding:14px;background:#19241f;color:#f8eee1}dialog::backdrop{background:#14211be6}dialog img{max-height:83vh;cursor:zoom-out}footer{display:flex;align-items:center;justify-content:center;gap:16px}footer span{text-align:center}
@media(max-width:1050px){.row{grid-template-columns:repeat(2,1fr)}small{display:none}}@media(max-width:640px){header span{display:none}nav{gap:0}button{padding:8px 6px;font-size:12px}h1{font-size:25px}.row{grid-template-columns:1fr}}
</style></head><body>
<header><b>喜宴</b><h1>无客喜宴</h1><span>战后成画　/　V08　M2</span></header>
<nav><button class=active>01　同帧对照</button><button>02　黑白结构</button><button>03　三派成画</button><button>04　收剑显影</button><small>点图放大　← → 翻看　Esc 退出</small></nav><main><section>''']
    for k,title in zip(['B_P0_211','B_P1_11','B_P2_11','B_P2_89','B_P3_11','B_P4_27','T12','T22','playback'],['原地百剑','满场乱挥','墙角速杀','墙角速杀 · 藤黄回归','拔刀速杀','正常清场','显影 1.2 s','显影 2.2 s','实机赏画']):
        log.append(f'<h2><em>{k}</em>{title}</h2><div class=row style="--n:2">'+tile(k,'<b>M1</b>原始归档',True)+tile(k,'<b>M2</b>'+(describe(k) if k in data else '正常清场　·　27'))+'</div>')
    for mode in 'AB':
        log.append('</section><section hidden>')
        for p,row in enumerate(groups(mode)):
            log.append(f'<h2><em>P{p}</em>{titles[p]}</h2><div class=row style="--n:{len(row)}">')
            for j,k in enumerate(row):
                d=data[k]
                tag=f'<b>{seeds[j]}</b>'
                if mode=='A':tag+=f'留白 {pct(d["white"])}　重心 ({d["x"]:.2f}, {d["y"]:.2f})　{d["bones"]} 笔'
                else:tag+=describe(k)
                log.append(tile(k,tag))
            log.append('</div>')
    log.append('</section><section hidden><h2><em>P4 / 27</em>正常清场 · 收剑显影</h2><div class=row style="--n:3">')
    for t,label in zip([0,4,8,12,16,22],['暖纸','客彩渗开','墨流舒展','主锋起笔','云势定形','收剑落印']):
        log.append(tile('T'+str(t),f'<b>{t/10:.1f} s</b>{label}'))
    log.append('''</div><h2>实机赏画与收藏反馈</h2><div class=row style="--n:2">'''+tile('playback','实机定格')+tile('saved','按 P 后 1.5 秒提示')+'''</div></section></main>
<dialog><img><footer><button>←</button><span></span><button>→</button><button>关闭</button></footer></dialog><script>const assets='''+json.dumps(assets,separators=(',',':'))+''';
const q=s=>[...document.querySelectorAll(s)],box=q("dialog")[0],large=box.querySelector("img");let list=[],index=0;
q("nav button").forEach((b,i)=>b.onclick=()=>{q("section").forEach((s,j)=>s.hidden=i!==j);q("nav button").forEach(t=>t.classList.toggle("active",t===b));scrollTo(0,0)});
function show(n){index=(n+list.length)%list.length;let a=list[index];large.src=assets[a.alt];box.querySelector("span").textContent=a.alt+"　·　"+a.nextElementSibling.innerText}
q("figure img").forEach(a=>{a.src=assets[a.alt];a.onclick=()=>{list=q("section:not([hidden]) img");show(list.indexOf(a));box.showModal()};a.onkeydown=e=>{if(e.key==="Enter")a.click()}});
let f=q("footer button");f[0].onclick=()=>show(index-1);f[1].onclick=()=>show(index+1);f[2].onclick=large.onclick=()=>box.close();
onkeydown=e=>{if(box.open&&["ArrowLeft","ArrowRight"].includes(e.key))show(index+(e.key==="ArrowLeft"?-1:1))};
</script></body></html>''')
    (root/'对照墙_M2.html').write_text(''.join(log))
