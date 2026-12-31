"""カード端末の「卓上スタンド＋キー印字」モデルとテクスチャを生成する。

ゲーム内のタクシー用決済端末 (メッシュ名 taxi_cashmachine) をそのまま本体として使い、
足りない部分 (カード挿入口つきスタンド / キーの数字) だけをここで作る。

  python build_model.py  ->  src/Resources/terminal.obj, terminal.png

座標系: Unity と同じ左手系・メートル。+Y 上 / -Z が客側 / +X が客から見て右。
OBJ は右手系なので X を反転して書き出し、読み込み側 (ObjLoader.cs) で元に戻す。
"""
import math
import os
import random
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "src", "Resources")
TEX = 512

# --- 本体 (taxi_cashmachine) の置き方。C# 側は OBJ の "#@ handheld" 行から読む ---
SCALE = 1.4
TILT = math.radians(32)
ORIGIN = (0.0, 0.016, -0.083)          # 本体の下端・背面側の角
HALF_T, HALF_L = 0.018 * SCALE, 0.0773 * SCALE
T = (0.0, math.sin(TILT), math.cos(TILT))    # 斜面に沿って奥へ
N = (0.0, math.cos(TILT), -math.sin(TILT))   # 斜面の法線 (客側・上向き)
CENTER = tuple(ORIGIN[i] + T[i] * HALF_L + N[i] * HALF_T for i in range(3))

# --- テクスチャ領域 (px, 左上原点) ---
DARK, GREY, BLACK, LABEL = (0, 0, 200, 200), (208, 0, 400, 200), (408, 0, 504, 96), (0, 208, 320, 336)
KEY_W, KEY_H, KEY_Y = 64, 32, 352

# キー: 本体ローカル mm。列は客から見て左→右 (= ローカル y の大→小)、行は上→下
COLS = [(13.9, 23.3), (1.8, 10.3), (-10.3, -1.8), (-23.3, -13.9)]
ROWS = [(8.2, 12.4), (-2.9, 1.4), (-13.9, -9.7), (-24.8, -20.7)]
KEYS = [["1", "2", "3", "C"], ["4", "5", "6", "<"], ["7", "8", "9", ""], ["", "0", "", "OK"]]
KEY_TOP = 18.0

# レシートプリンター (taxi_printer) を載せる台。プリンターは客に向けて立てる
TOWER_TOP = 0.150
PRINTER = (0.0, TOWER_TOP + 0.0338, 0.118)

verts, uvs, faces = [], [], []


def add(poly, region, uv=None):
    """poly: 表から見て時計回り (Unity の表面) の頂点列。uv 省略時は領域に平面投影。"""
    x0, y0, x1, y1 = region
    if uv is None:
        a, b, c = poly[0], poly[1], poly[2]
        e1 = [b[i] - a[i] for i in range(3)]
        l1 = math.sqrt(sum(v * v for v in e1)) or 1
        e1 = [v / l1 for v in e1]
        e2 = [c[i] - b[i] for i in range(3)]
        d = sum(e1[i] * e2[i] for i in range(3))
        e2 = [e2[i] - d * e1[i] for i in range(3)]
        l2 = math.sqrt(sum(v * v for v in e2)) or 1
        e2 = [v / l2 for v in e2]
        # 0.25 m で領域全体を使う密度に統一
        uv = [((sum((p[i] - a[i]) * e1[i] for i in range(3)) / 0.25) % 1.0001,
               (sum((p[i] - a[i]) * e2[i] for i in range(3)) / 0.25) % 1.0001) for p in poly]
    base = len(verts)
    for p, (u, v) in zip(poly, uv):
        verts.append(p)
        uvs.append(((x0 + 2 + u * (x1 - x0 - 4)) / TEX, 1 - (y0 + 2 + v * (y1 - y0 - 4)) / TEX))
    for i in range(1, len(poly) - 1):
        faces.append((base, base + i, base + i + 1))


def prism(profile, xa, xb, region, caps=True):
    """profile: (z, y) を客から見て右側 (+X) から見たときに反時計回りで並べた凸多角形。X 方向に押し出す。"""
    n = len(profile)
    for i in range(n):
        (z0, y0), (z1, y1) = profile[i], profile[(i + 1) % n]
        if y0 == 0 and y1 == 0:
            continue  # 底面は見えない
        add([(xa, y0, z0), (xa, y1, z1), (xb, y1, z1), (xb, y0, z0)], region)
    if caps:
        add([(xa, y, z) for z, y in reversed(profile)], region)
        add([(xb, y, z) for z, y in profile], region)


def slope(v, n):
    """斜面座標 -> (z, y)"""
    return (ORIGIN[2] + T[2] * v + N[2] * n, ORIGIN[1] + T[1] * v + N[1] * n)


def build_geometry():
    length = 2 * HALF_L + 0.006
    top = slope(length, 0)
    # くさび形の本体受け
    prism([(-0.088, 0), (-0.088, 0.012), slope(0, 0), top, (top[0] + 0.006, top[1] - 0.006), (top[0] + 0.010, 0)],
          -0.044, 0.044, DARK, caps=False)
    # 両側のほお板
    ct, cb = slope(length, 0.016), slope(-0.004, 0.016)
    cheek = [(-0.100, 0), (cb[0], cb[1]), (ct[0], ct[1]), (ct[0] + 0.010, ct[1] - 0.004), (top[0] + 0.012, 0)]
    prism(cheek, -0.051, -0.0435, GREY)
    prism(cheek, 0.0435, 0.051, GREY)
    # カードリーダー部
    block = [(-0.152, 0), (-0.152, 0.024), (-0.146, 0.030), (-0.0915, 0.030), (-0.088, 0.0)]
    prism(block, -0.051, 0.051, GREY)
    # 挿入口: 上下のリップと黒いスリット
    for y0, y1 in ((0.0075, 0.0115), (0.0165, 0.0205)):
        prism([(-0.1555, y0), (-0.1555, y1), (-0.152, y1), (-0.152, y0)], -0.034, 0.034, DARK)
    add([(-0.033, 0.0115, -0.1523), (-0.033, 0.0165, -0.1523), (0.033, 0.0165, -0.1523), (0.033, 0.0115, -0.1523)], BLACK)
    # 上面ラベル (手前が下)
    y = 0.0303
    add([(-0.044, y, -0.1445), (-0.044, y, -0.1105), (0.044, y, -0.1105), (0.044, y, -0.1445)], LABEL,
        [(0, 1), (0, 0), (1, 0), (1, 1)])


def hand(xmm, ymm, zmm):
    x, y, z = (v / 1000 * SCALE for v in (xmm, ymm, zmm))
    return (CENTER[0] - y, CENTER[1] + N[1] * x + T[1] * z, CENTER[2] + N[2] * x + T[2] * z)


def build_keys():
    i = 0
    for r, row in enumerate(KEYS):
        for c, _ in enumerate(row):
            (y0, y1), (z0, z1) = COLS[c], ROWS[r]
            h = KEY_TOP + 0.25
            # 客から見て左 = y 大
            quad = [hand(h, y1, z0), hand(h, y1, z1), hand(h, y0, z1), hand(h, y0, z0)]
            px, py = (i % 8) * KEY_W, KEY_Y + (i // 8) * KEY_H
            add(quad, (px, py, px + KEY_W, py + KEY_H), [(0, 1), (0, 0), (1, 0), (1, 1)])
            i += 1


def build_tower():
    """レシートプリンターの台。レシートを使わない設定のときは表示しない。"""
    prism([(0.104, 0), (0.104, TOWER_TOP), (0.1395, TOWER_TOP), (0.1395, 0)], -0.0505, 0.0505, DARK)


def build_pole():
    """高さ 1 m の支柱 (上端 y=0)。実行時に Y スケールで必要な高さに合わせる。"""
    r, r2, zc = 0.024, 0.010, -0.010
    ring = [(-r, -r2), (-r2, -r), (r2, -r), (r, -r2), (r, r2), (r2, r), (-r2, r), (-r, r2)]
    for i in range(8):
        (x0, z0), (x1, z1) = ring[i], ring[(i + 1) % 8]
        add([(x1, -1, z1 + zc), (x0, -1, z0 + zc), (x0, 0, z0 + zc), (x1, 0, z1 + zc)], DARK,
            [(1, 1), (0, 1), (0, 0), (1, 0)])


def font(size):
    for f in ("arialbd.ttf", "DejaVuSans-Bold.ttf"):
        try:
            return ImageFont.truetype(f, size)
        except OSError:
            pass
    return ImageFont.load_default()


def build_texture():
    rnd = random.Random(1995)
    im = Image.new("RGB", (TEX, TEX), (40, 40, 42))
    px = im.load()
    for (x0, y0, x1, y1), base, amp in ((DARK, 44, 7), (GREY, 92, 8), (BLACK, 6, 2)):
        for yy in range(y0, y1):
            for xx in range(x0, x1):
                v = base + rnd.randint(-amp, amp)
                px[xx, yy] = (v, v, v + 2)
    d = ImageDraw.Draw(im)
    # ラベル
    x0, y0, x1, y1 = LABEL
    d.rectangle((x0, y0, x1 - 1, y1 - 1), fill=(214, 210, 196))
    d.rectangle((x0, y0, x1 - 1, y0 + 40), fill=(28, 58, 120))
    d.text(((x0 + x1) // 2, y0 + 21), "PANKKIKORTTI", font=font(32), fill=(240, 240, 236), anchor="mm")
    cx, cy = x0 + 92, y0 + 86
    d.rounded_rectangle((cx - 48, cy - 28, cx + 48, cy + 28), 7, fill=(236, 234, 226), outline=(40, 40, 44), width=3)
    d.rectangle((cx - 47, cy - 16, cx + 47, cy - 4), fill=(34, 34, 38))
    ax = x0 + 226
    d.polygon([(ax, cy - 32), (ax - 34, cy + 2), (ax - 13, cy + 2), (ax - 13, cy + 30),
               (ax + 13, cy + 30), (ax + 13, cy + 2), (ax + 34, cy + 2)], fill=(176, 32, 28))
    # キー
    colors = {"C": ((178, 44, 38), (250, 246, 240)), "OK": ((46, 128, 62), (250, 250, 244)), "<": ((214, 172, 40), (30, 28, 24))}
    i = 0
    for row in KEYS:
        for label in row:
            kx, ky = (i % 8) * KEY_W, KEY_Y + (i // 8) * KEY_H
            bg, fg = colors.get(label, ((206, 198, 172), (28, 26, 24)))
            d.rectangle((kx, ky, kx + KEY_W - 1, ky + KEY_H - 1), fill=bg)
            if label:
                d.text((kx + KEY_W // 2, ky + KEY_H // 2), label, font=font(28 if label != "OK" else 26), fill=fg, anchor="mm")
            i += 1
    im.save(os.path.join(OUT, "terminal.png"), optimize=True)


def write_obj(objects):
    with open(os.path.join(OUT, "terminal.obj"), "w", newline="\n") as f:
        f.write("# generated by tools/build_model.py\n")
        f.write("#@ handheld %.5f %.4f %.6f %.6f %.6f\n" % (SCALE, math.degrees(TILT), *CENTER))
        f.write("#@ printer %.6f %.6f %.6f\n" % PRINTER)
        for x, y, z in verts:
            f.write("v %.6f %.6f %.6f\n" % (-x, y, z))
        for u, v in uvs:
            f.write("vt %.5f %.5f\n" % (u, v))
        for i, (a, b, c) in enumerate(faces):   # X 反転に合わせて巻き順も反転
            if i in objects:
                f.write("o %s\n" % objects[i])
            f.write("f %d/%d %d/%d %d/%d\n" % (a + 1, a + 1, c + 1, c + 1, b + 1, b + 1))


if __name__ == "__main__":
    objects = {0: "terminal_stand"}  # 面の開始番号 -> 部品名
    build_geometry()
    build_keys()
    objects[len(faces)] = "terminal_pole"
    build_pole()
    objects[len(faces)] = "terminal_tower"
    build_tower()
    build_texture()
    write_obj(objects)
    print("verts", len(verts), "tris", len(faces), "center", [round(v, 4) for v in CENTER])
