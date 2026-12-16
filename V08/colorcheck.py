from pathlib import Path
import struct,zlib,math,json
out=Path(__file__).parent/'Output'
def decode(p):
    buf=p.read_bytes()
    w,h,depth,fmt=struct.unpack('>IIBB',buf[16:26])
    bpp={6:4,2:3}[fmt]
    assert depth==8
    i=8;stream=b''
    while i<len(buf):
        n=int.from_bytes(buf[i:i+4],'big')
        if buf[i+4:i+8]==b'IDAT':stream+=buf[i+8:i+8+n]
        i+=n+12
    raw=zlib.decompress(stream)
    size=bpp*w;prev=bytes(size);rows=[]
    for j in range(h):
        k=j*(size+1);kind=raw[k];row=bytearray(raw[k+1:k+1+size])
        if kind:
            for i in range(size):
                a=row[i-bpp] if i>=bpp else 0
                b=prev[i];c=prev[i-bpp] if i>=bpp else 0
                if kind==4:
                    x=abs(b-c);y=abs(a-c);z=abs(a+b-c-c)
                    f=a if x<=y and x<=z else b if y<=z else c
                else:f=a if kind==1 else b if kind==2 else (a+b)//2
                row[i]=(row[i]+f)&255
        rows.append(row);prev=row
    return w,h,bpp,rows
def features(p):
    w,h,bpp,rows=decode(p)
    values=[]
    for j in range(1,16):
        for i in range(3,29):
            xs=range(i*w//32,(i+1)*w//32)
            ys=range(j*h//18,(j+1)*h//18)
            values.append([sum(sum(rows[y][xs.start*bpp+c:xs.stop*bpp:bpp]) for y in ys)/(len(xs)*len(ys)) for c in range(3)])
    return values
def compare(a,b):
    def y(v):return v[0]*.2126+v[1]*.7152+v[2]*.0722
    def stats(v):
        mu=sum(y(i) for i in v)/len(v)
        return [round(mu,3),round(math.sqrt(sum((y(i)-mu)**2 for i in v)/len(v)),3)]
    mae=sum(abs(u-v) for r,s in zip(a,b) for u,v in zip(r,s))/(len(a)*3)
    return [stats(a),stats(b),round(mae,3)]
if __name__=='__main__':
    ref=features(out/'T22.png')
    results={'window':compare(ref,features(out/'playback.png')),'hd':compare(ref,features(out/'collection.png'))}
    print(results)
    (out/'color.json').write_text(json.dumps(results))
