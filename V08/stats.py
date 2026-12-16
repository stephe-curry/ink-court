from pathlib import Path
import math,statistics,sys,json,colorsys
root=Path(__file__).resolve().parent
out=root/'Output'
data={}
for line in (out/(sys.argv[1]+'.log')).read_text().splitlines():
    if not line.startswith('ART '):continue
    _,name,cpu,gpu,initial,ops,bones,frame,energy,style,layout,window,bake=line.split()
    buf=(out/(name+'.rgb')).read_bytes()
    blocks=[0.]*144
    hues=[0]*12
    light=[0,0,0]
    white=x=y=weight=0
    for j in range(1,540,3):
        for i in range(1,960,3):
            k=(j*960+i)*3
            r,g,b=buf[k:k+3]
            l=.2126*r+.7152*g+.0722*b
            blocks[(j//60)*16+i//60]+=l/(255*400)
            light[int(l>=110)+int(l>=205)]+=1
            if l>=222 and max(r,g,b)-min(r,g,b)<38:white+=1
            w=max(0,231-l)
            x+=i*w;y+=j*w;weight+=w
            if max(r,g,b)-min(r,g,b)>32:
                hues[int(colorsys.rgb_to_hsv(r,g,b)[0]*12)%12]+=1
    data[name]=dict(style=int(style),layout=int(layout),window=float(window),bake=float(bake),cpu=float(cpu),gpu=float(gpu),initial=float(initial),ops=int(ops),bones=int(bones),framing=float(frame),energy=float(energy),white=white/57600,x=x/max(weight,1)/960,y=y/max(weight,1)/540,light=[s/57600 for s in light],gray=blocks,hues=[s/max(1,sum(hues)) if "P0" not in name else 0 for s in hues])
(out/'features.json').write_text(json.dumps(data))
