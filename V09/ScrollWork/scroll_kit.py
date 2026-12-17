#!/usr/bin/env python3
import sys, math, subprocess

W, H = 1344, 756
BASE_DIR = "/Users/stephen/.gemini/antigravity/brain/74631b05-168d-49b1-abb1-cb52326f87a6"
TARGET = (246.0, 239.8, 226.4)

def load_rgb(path):
    raw = subprocess.check_output([
        "ffmpeg", "-v", "error", "-i", path,
        "-vf", f"scale={W}:{H}:flags=lanczos",
        "-f", "rawvideo", "-pix_fmt", "rgb24", "-"
    ])
    return bytearray(raw)

def save_png(buf, w, h, path):
    p = subprocess.Popen([
        "ffmpeg", "-y", "-v", "error",
        "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{w}x{h}", "-i", "-",
        "-frames:v", "1", path
    ], stdin=subprocess.PIPE)
    p.communicate(bytes(buf))

def col_paper(buf, x, y0=14, y1=110):
    rs = gs = bs = 0.0
    cnt = 0
    for y in range(y0, y1, 3):
        idx = (y * W + x) * 3
        r, g, b = buf[idx], buf[idx+1], buf[idx+2]
        if r + g + b > 610:
            rs += r; gs += g; bs += b; cnt += 1
    if cnt == 0:
        return TARGET
    return (rs/cnt, gs/cnt, bs/cnt)

def level_paper(buf, target=TARGET, strength=0.90):
    cols = [col_paper(buf, x) for x in range(W)]
    sm = []
    for x in range(W):
        lo, hi = max(0, x-22), min(W, x+23)
        n = hi - lo
        sm.append((
            sum(cols[k][0] for k in range(lo, hi))/n,
            sum(cols[k][1] for k in range(lo, hi))/n,
            sum(cols[k][2] for k in range(lo, hi))/n,
        ))
    out = bytearray(len(buf))
    for x in range(W):
        g0 = min(1.09, max(0.92, 1.0 + strength * (target[0]/max(1.0, sm[x][0]) - 1.0)))
        g1 = min(1.09, max(0.92, 1.0 + strength * (target[1]/max(1.0, sm[x][1]) - 1.0)))
        g2 = min(1.09, max(0.92, 1.0 + strength * (target[2]/max(1.0, sm[x][2]) - 1.0)))
        for y in range(H):
            idx = (y * W + x) * 3
            out[idx]   = min(255, max(0, int(buf[idx]   * g0 + 0.5)))
            out[idx+1] = min(255, max(0, int(buf[idx+1] * g1 + 0.5)))
            out[idx+2] = min(255, max(0, int(buf[idx+2] * g2 + 0.5)))
    return out

def make_seed(prev_path, paper_src_path, out_path, crop_x=960, crop_w=384, target=TARGET):
    prev = level_paper(load_rgb(prev_path), target=target)
    paper = level_paper(load_rgb(paper_src_path), target=target)
    # Build seamless organic Xuan paper base from Seg1 clean upper sky (x=420..920, y=10..130)
    pw, ph = 500, 120
    patch = bytearray(pw * ph * 3)
    for y in range(ph):
        src_y = 10 + y
        for x in range(pw):
            si = (src_y * W + (420 + x)) * 3
            di = (y * pw + x) * 3
            patch[di:di+3] = paper[si:si+3]
    out = bytearray(W * H * 3)
    for y in range(H):
        py = y % (2 * ph)
        if py >= ph: py = 2 * ph - 1 - py
        for x in range(W):
            px = x % (2 * pw)
            if px >= pw: px = 2 * pw - 1 - px
            si = (py * pw + px) * 3
            di = (y * W + x) * 3
            out[di:di+3] = patch[si:si+3]
    # Overlay prev[crop_x : crop_x + crop_w] directly onto left [0 : crop_w] with crisp intact geometry!
    for y in range(H):
        for x in range(crop_w):
            si = (y * W + (crop_x + x)) * 3
            di = (y * W + x) * 3
            out[di:di+3] = prev[si:si+3]
    save_png(out, W, H, out_path)
    print(f"Seed written: {out_path} (crop_x={crop_x}, crop_w={crop_w})")

def stitch(paths, crop_xs, fade_start=120, fade_end=260, out_path="stitched.png", targets=None):
    imgs = []
    for i, p in enumerate(paths):
        tgt = targets[i] if targets else TARGET
        imgs.append(level_paper(load_rgb(p), target=tgt))
    # Compute cumulative x offsets of each panel in output space
    offsets = [0]
    for cx in crop_xs:
        offsets.append(offsets[-1] + cx)
    # Trim rightmost 32px of the very last image to remove any outer border vignette
    total_w = offsets[-1] + (W - 32)
    out = bytearray(total_w * H * 3)
    # Start with panel 0
    for y in range(H):
        for x in range(min(W, total_w)):
            si = (y * W + x) * 3
            di = (y * total_w + x) * 3
            out[di:di+3] = imgs[0][si:si+3]
    # Blend each subsequent panel smoothly over its left overlap [fade_start .. fade_end]
    for idx in range(1, len(imgs)):
        off = offsets[idx]
        cur = imgs[idx]
        max_x = W - 32 if idx == len(imgs) - 1 else W
        for y in range(H):
            row_out = y * total_w
            row_in = y * W
            for lx in range(fade_start, max_x):
                gx = off + lx
                if gx >= total_w:
                    break
                di = (row_out + gx) * 3
                si = (row_in + lx) * 3
                if lx >= fade_end:
                    out[di:di+3] = cur[si:si+3]
                else:
                    t = (lx - fade_start) / float(fade_end - fade_start)
                    w2 = 0.5 - 0.5 * math.cos(math.pi * t)
                    w1 = 1.0 - w2
                    out[di]   = int(out[di]   * w1 + cur[si]   * w2 + 0.5)
                    out[di+1] = int(out[di+1] * w1 + cur[si+1] * w2 + 0.5)
                    out[di+2] = int(out[di+2] * w1 + cur[si+2] * w2 + 0.5)
    save_png(out, total_w, H, out_path)
    print(f"Stitched {len(imgs)} panels -> {out_path} ({total_w}x{H})")

if __name__ == "__main__":
    cmd = sys.argv[1]
    if cmd == "seed":
        prev, paper, out = sys.argv[2], sys.argv[3], sys.argv[4]
        cx = int(sys.argv[5]) if len(sys.argv) > 5 else 864
        cw = int(sys.argv[6]) if len(sys.argv) > 6 else 416
        make_seed(prev, paper, out, cx, cw)
    elif cmd == "stitch":
        out = sys.argv[2]
        n = int(sys.argv[3])
        paths = sys.argv[4:4+n]
        cxs = [int(v) for v in sys.argv[4+n:4+2*n-1]]
        stitch(paths, cxs, out_path=out)
