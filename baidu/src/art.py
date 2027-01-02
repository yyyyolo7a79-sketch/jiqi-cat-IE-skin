"""极其猫条·星眠 1.6 百度拼音原生动态皮肤素材生成器。

三层原生不拉伸架构（针对百度拼音 6.2.1.16 UIPFullx64.dll 引擎标定）：
  - main_backgroundH.png (420x144, 64 帧 APNG)：九宫格浅粉闭合肚皮与流光边框底板；
  - h_cat_head.png (160x144, 64 帧 APNG)：左上锚定（autoAlignType=0）猫头动画层，
    含 PR #4 修正异瞳、摇头、双耳微动与 4 帧自然眨眼；下沿发丝严格收束至 x <= 109，
    确保横排展开多行（如 v/vv 列表）时文本列（x >= 115）100% 干净无遮挡；
  - h_cat_tail.png (70x144, 64 帧 APNG)：右下锚定（autoAlignType=4）后脚与垂尾连体动画层；
  - main_backgroundV.png (242x275, 64 帧 APNG)：独立竖排背景（左上猫头探出 + 9 行包容底板）；
  - toolbar_background.png (158x56)：与横竖排异瞳方向一致的状态栏底图。
"""

from pathlib import Path
import math
import os
import numpy as np
from PIL import Image as I, ImageDraw as D, ImageFilter
from scipy import ndimage as nd

S = 3  # 3 倍超采样抗锯齿绘制
N_FRAMES = 64
DY = 6  # 在 420x144 画布内整体下移 6 逻辑像素，压低底部透明留白以完整包裹 vv 第 9 项

_BASE = Path(__file__).resolve().parent
_SRC_PATH = (
    Path(os.environ['SOURCE_PNG'])
    if os.environ.get('SOURCE_PNG')
    else _BASE.parents[1] / 'qq' / 'src' / 'source.png'
)
if not _SRC_PATH.is_file():
    _SRC_PATH = _BASE / 'source.png'
if not _SRC_PATH.is_file():
    raise FileNotFoundError(f'找不到原画 source.png（可通过环境变量 SOURCE_PNG 指定）: {_SRC_PATH}')


def _load_source_layers():
    """从 source.png 抠图并提取尾巴、后脚、异瞳修正后的猫头与发丝基底。"""
    src = I.open(_SRC_PATH).convert('RGBA')
    a = np.asarray(src)[:, :, :3].min(2)
    bg = nd.binary_fill_holes(a < 175)
    mask = bg & ~nd.binary_opening(a > 248, iterations=6)
    mask[2570:, :545] = False
    mask[2570:, 858:] = False
    src.putalpha(I.fromarray(mask.astype('uint8') * 255))

    def rot(p):
        return p.transpose(I.Transpose.ROTATE_270)

    # 尾根去杂块（同搜狗 1.2.1）
    _tail = src.crop((875, 2130, 1250, 2555))
    _tm = I.new('L', _tail.size, 0)
    D.Draw(_tm).polygon([(0, 0), (150, 0), (95, 185), (55, 120), (0, 190)], 255)
    _tail.putalpha(I.fromarray((np.array(_tail.getchannel('A')) * (np.array(_tm) == 0)).astype('uint8')))
    tail = rot(_tail)

    feet = rot(src.crop((465, 2250, 886, 2620)))

    head = src.crop((200, 0, 1230, 810))
    _hm = I.new('L', head.size, 0)
    _hd = D.Draw(_hm)
    _hd.rectangle((0, 380, 145, 540), 255)
    _hd.rectangle((895, 130, 1030, 295), 255)
    head.putalpha(I.fromarray((np.array(head.getchannel('A')) * (np.array(_hm) == 0)).astype('uint8')))

    # 统一修正异瞳配色（无星卡侧黄瞳、星卡侧粉瞳），横排/竖排/状态栏完全一致
    for cx, cy, shift in [(418, 487, 70), (599, 469, -70)]:
        b = (cx - 52, cy - 44, cx + 52, cy + 48)
        e = head.crop(b).convert('HSV')
        arr = np.array(e).astype(int)
        m = (arr[:, :, 1] > 58) & (arr[:, :, 2] > 52)
        arr[:, :, 0] = np.where(m, (arr[:, :, 0] + shift) % 256, arr[:, :, 0])
        e = I.fromarray(arr.astype('uint8'), 'HSV').convert('RGBA')
        e.putalpha(head.crop(b).getchannel('A'))
        head.paste(e, (b[0], b[1]))

    hair = src.crop((200, 810, 1230, 1750))
    D.Draw(hair).polygon([(285, 0), (729, 0), (729, 620), (729, 940), (285, 940)], 0)
    hair = rot(hair)
    hair.putalpha(I.fromarray((np.array(hair.getchannel('A')) * np.clip((np.arange(940) - 310) / 420, 0, 1)).astype('uint8')))
    return head, hair, feet, tail


HEAD, HAIR, FEET, TAIL = _load_source_layers()
HAIR_S = HAIR.resize((76 * S, 133 * S), I.Resampling.LANCZOS)
FEET_S = FEET.resize((54 * S, 71 * S), I.Resampling.LANCZOS)


def _rot(p):
    return p.transpose(I.Transpose.ROTATE_270)


def _paste(im, p, x, y, w):
    im.alpha_composite(
        p.resize((round(w * S), round(p.height * w * S / p.width)), I.Resampling.LANCZOS),
        (round(x * S), round(y * S)),
    )


def _crisp(img):
    rgb = img.convert('RGB').filter(ImageFilter.UnsharpMask(radius=0.85, percent=75, threshold=3))
    rgb.putalpha(img.getchannel('A'))
    return rgb


def _star(im, x, y, r):
    d = D.Draw(im)
    p = [((x + u * r) * S, (y + v * r) * S) for u, v in [
        (0, -1.2), (0.29, -0.32), (1, 0), (0.29, 0.3),
        (0, 1.2), (-0.3, 0.3), (-1, 0), (-0.29, -0.32),
    ]]
    d.polygon(p, '#ffdfa0', '#402655', width=3)
    d.polygon([(x * S, y * S), p[2], p[3], p[4]], '#e69af4')
    d.line([p[0], (x * S, y * S), p[6]], 'white', 2)


def _remove_tiny_specks(mask_bool, min_pixels=36):
    labeled, n = nd.label(mask_bool)
    if n == 0:
        return mask_bool
    sizes = np.bincount(labeled.ravel())
    keep = sizes >= min_pixels
    keep[0] = False
    return keep[labeled]


def _blink_head(k):
    """四帧自然眨眼（下快上慢）+ 过滤孤立刘海杂点。"""
    h = HEAD.copy()
    if k not in (17, 18, 19, 20):
        return h
    amt = {17: 0.7, 18: 1.0, 19: 0.5, 20: 0.25}[k]
    for x, y in [(418, 487), (599, 469)]:
        box = (x - 66, y - 76, x + 66, y + 58)
        patch = h.crop(box)
        q = D.Draw(h)
        q.polygon([
            (x - 62, y - 34), (x - 50, y - 58), (x - 24, y - 68),
            (x + 18, y - 68), (x + 48, y - 58), (x + 60, y - 34),
            (x + 52, y + 22), (x + 28, y + 48), (x - 28, y + 50), (x - 52, y + 24),
        ], '#fff2ea')
        lid = y - 56 + amt * 70
        if amt < 1.0:
            cut = int(lid + 10 - box[1])
            h.paste(patch.crop((0, cut, patch.width, patch.height)), (box[0], box[1] + cut))
            q = D.Draw(h)
            q.rectangle((x - 48, y + 52 - amt * 10, x + 48, y + 56), '#fff2ea')
        strip = patch.crop((0, 0, patch.width, 52))
        arr = np.asarray(strip).astype(int)
        dark = (
            (arr[:, :, :3].min(2) < 95)
            & (arr[:, :, 3] > 200)
            & ((arr[:, :, :3].max(2) - arr[:, :, :3].min(2)) < 45)
        )
        dark[:6, :] = False
        dark[46:, :] = False
        dark[:, :14] = False
        dark[:, 118:] = False
        brow = _remove_tiny_specks(dark & (np.arange(52)[:, None] < 22), min_pixels=28)
        lash = _remove_tiny_specks(dark & (np.arange(52)[:, None] >= 22), min_pixels=45)
        h.paste(strip, (box[0], box[1] + int(amt * 5)), I.fromarray((brow * 255).astype('uint8')))
        bow = np.zeros_like(lash)
        for cx in range(lash.shape[1]):
            shift = int(round(amt * 7 * (1 - ((cx - 66) / 66) ** 2)))
            bow[:, cx] = np.roll(lash[:, cx], shift)
        h.paste(strip, (box[0], box[1] + int(amt * 70)), I.fromarray((bow * 255).astype('uint8')))
    return h


def _sway(h, t):
    """围绕领结轻微摇头与双耳异步微动，前爪保持稳固。"""
    w, hgt = 1030, 810

    def sample(x, y):
        ang = math.radians(2.25) * math.sin(t) * min(1.0, max(0.0, (640 - y) / 130))
        u, v = x - 510, y - 590
        dx = u * (math.cos(ang) - 1) + v * math.sin(ang)
        dy = v * (math.cos(ang) - 1) - u * math.sin(ang)
        for side, cx, phase in [(-1, 249, 0.0), (1, 750, math.pi * 0.65)]:
            weight = max(0.0, 1.0 - ((x - cx) / 195) ** 2 - ((y - 80) / 204) ** 2) ** 2
            flick = math.sin(2 * t - phase - 0.35) * 0.56 + math.sin(t - phase - 0.2) * 0.44
            dx += side * weight * 24 * flick
            dy += weight * 16 * flick
        return x + dx, y + dy

    mesh = []
    for y in range(0, hgt, 30):
        for x in range(0, w, 30):
            r = min(w, x + 30)
            b = y + 30
            mesh.append(((x, y, r, b), sample(x, y) + sample(x, b) + sample(r, b) + sample(r, y)))
    return h.transform(h.size, I.Transform.MESH, mesh, I.Resampling.BICUBIC)


def _face_portrait(h):
    a = h.copy()
    D.Draw(a).polygon([
        (0, 490), (140, 490), (167, 530), (220, 488), (253, 543), (303, 578),
        (350, 583), (407, 602), (475, 611), (550, 610), (627, 599), (689, 578),
        (740, 551), (787, 496), (842, 536), (930, 467), (1030, 480), (1030, 810), (0, 810),
    ], 0)
    D.Draw(a).rectangle((888, 125, 1030, 287), 0)
    return a.crop((140, 0, 968, 621))


# 上延伸发丝（仅保留肚子上边框以上部分，完全不遮挡文字）
_HAIR_TOP_ARR = np.array(HAIR_S)
_HAIR_TOP_ARR[35 * S:, :, 3] = 0
_HAIR_TOP_IMG = I.fromarray(_HAIR_TOP_ARR)

# 下延伸发丝：严格限制在边框外侧 post_x <= 109（x=109 处柔化收尽，x >= 110 全透明），
# 保证 vv 展开时 2.女女、3.绿绿 所在文本列（x >= 115）100% 洁净无遮挡
_HAIR_BOT_ARR = np.array(HAIR_S)
_HAIR_BOT_ARR[:104 * S, :, 3] = 0
_POST_X = 184.0 - np.arange(76 * S) / S
_BOT_CLEAN = np.clip((110.0 - _POST_X) / 4.0, 0.0, 1.0)
_HAIR_BOT_ARR[:, :, 3] = (_HAIR_BOT_ARR[:, :, 3] * _BOT_CLEAN[None, :]).astype('uint8')
_HAIR_BOT_IMG = I.fromarray(_HAIR_BOT_ARR)

# 后脚平滑过渡图（在整体下移 DY=6 后定位在 y = 36 + DY = 42）
_FEET_CANVAS = I.new('RGBA', (420 * S, 144 * S))
_FEET_CANVAS.alpha_composite(FEET_S, (5 * S, (36 + DY) * S))
_FEET_ARR = np.array(_FEET_CANVAS)
_FEET_FADE = np.clip((57 * S - np.arange(420 * S)) / (4 * S), 0.0, 1.0)
_FEET_ARR[:, :, 3] = (_FEET_ARR[:, :, 3] * _FEET_FADE[None, :]).astype('uint8')
_FEET_CLEAN_S = I.fromarray(_FEET_ARR)


def render_frame(k):
    """生成第 k 帧四张图：(bg_h, cat_head, cat_tail, vert_panel)。

    整体下移 DY=6 后的精确坐标（420x144）：
      - 肚子外框：y = 42..113（外高 72px，与搜狗 1.2.1 完全一致）
      - 肚子内粉：y = 49..106（底透明留白 30px，距底 38px 即进入浅粉区）
      - 分隔细线：y = 72（位于 stretchArea.top=78 之上，纵向拉伸时不偏移）
      - 安全拉伸带：stretchArea = 158,78,335,98（20px 逐行完全均匀）
      - H_CatHead：160x144，贴左上（autoAlignType=0），x>=110 下半部全透明绝不挡字
      - H_CatTail：70x144，贴右下（autoAlignType=4），后脚+垂尾连体，垂尾最底 y=143 不裁切
    """
    t = k * math.pi / 16.0

    # ---------- 1. 底层闭合肚子 main_backgroundH.png (420x144) ----------
    bg_im = I.new('RGBA', (420 * S, 144 * S))
    db = D.Draw(bg_im)
    bg_im.alpha_composite(_HAIR_TOP_IMG, (236 * S, (2 + DY) * S))
    for y, b, c in [
        (36 + DY, 107 + DY, '#221533'),
        (38 + DY, 105 + DY, '#7562a4'),
        (41 + DY, 102 + DY, '#ffdbb4'),
        (42 + DY, 101 + DY, '#a48bcd'),
        (43 + DY, 100 + DY, '#fff4f5'),
    ]:
        db.rounded_rectangle((45 * S, y * S, 324 * S, b * S), 10 * S, c)
    for x in range(57, 303):
        u = (1.0 + math.cos(t - x / 43.0)) / 2.0
        col = (int(132 + 113 * u), int(131 + 34 * u), 243)
        for y in (39 + DY, 103 + DY):
            db.rectangle((x * S, y * S, (x + 1) * S, (y + 2) * S), col)
    # 分隔线在 y=72（compMarginH.top=48 时拼音落在 y=51..66，候选从 y=74 起，分隔线居中）
    db.line((59 * S, 72 * S, 300 * S, 72 * S), '#dbc6e4', 2)
    for x in (62, 74, 80, 284, 293, 301):
        for y in (39 + DY, 104 + DY):
            r = 1.6 + 1.5 * math.sin(t * 2 - x / 10.0)
            db.ellipse(((x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S), '#fffbd8')
    # 右上角星（翻转后 373, 46）与左下角星（翻转后 109, 111）
    _star(bg_im, 47, 40 + DY, 8.5 * (1.0 + 0.31 * math.sin(t * 2 - 0)))
    _star(bg_im, 311, 105 + DY, 7.5 * (1.0 + 0.31 * math.sin(t * 2 - 4)))
    bg_out = _crisp(bg_im.resize((420, 144), I.Resampling.LANCZOS)).transpose(I.Transpose.FLIP_LEFT_RIGHT)
    # 锁定纵向拉伸带 y=78..98 逐行完全一致
    ref_row = bg_out.crop((0, 88, 420, 89))
    bg_out.paste(ref_row.resize((420, 20), I.Resampling.NEAREST), (0, 78))

    # ---------- 2. 左猫头动画层 h_cat_head.png (160x144，贴左上) ----------
    h_anim = _sway(_blink_head(k), t)
    hd_im = I.new('RGBA', (420 * S, 144 * S))
    dh = D.Draw(hd_im)
    hd_im.alpha_composite(_HAIR_BOT_IMG, (236 * S, (2 + DY) * S))
    # 浅粉颈部衔接块：仅盖住肚子左边框 x_post=94..106, y=49..106
    dh.rectangle((314 * S, (43 + DY) * S, 326 * S, (100 + DY) * S), '#fff4f5')
    _paste(hd_im, _rot(h_anim), 312, 2 + DY, 105)
    # 左上角星（翻转后 108, 44）
    _star(hd_im, 312, 38 + DY, 6.2 * (1.0 + 0.31 * math.sin(t * 2 - 3)))
    hd_out = (
        _crisp(hd_im.resize((420, 144), I.Resampling.LANCZOS))
        .transpose(I.Transpose.FLIP_LEFT_RIGHT)
        .crop((0, 0, 160, 144))
    )

    # ---------- 3. 右后脚+垂尾一体动画层 h_cat_tail.png (70x144，贴右下) ----------
    tl_im = I.new('RGBA', (420 * S, 144 * S))
    dt = D.Draw(tl_im)
    _paste(tl_im, TAIL.rotate(13.0 * math.sin(t), I.Resampling.BICUBIC, center=(135, 5)), 7, 99 + DY, 47)
    tl_im.alpha_composite(_FEET_CLEAN_S)
    # 浅粉臀部衔接块与肚子右外框平齐（x_pre=45..61 -> x_post=359..375, y=52..104），消除接缝凸起
    dt.rectangle((45 * S, (46 + DY) * S, 61 * S, (98 + DY) * S), '#fff4f5')
    # 右下角星（翻转后 373, 107）
    _star(tl_im, 47, 101 + DY, 8.5 * (1.0 + 0.31 * math.sin(t * 2 - 1)))
    tl_out = (
        _crisp(tl_im.resize((420, 144), I.Resampling.LANCZOS))
        .transpose(I.Transpose.FLIP_LEFT_RIGHT)
        .crop((350, 0, 420, 144))
    )

    # ---------- 4. 独立竖排背景 main_backgroundV.png (242x275) ----------
    v_im = I.new('RGBA', (242 * S, 275 * S))
    dv = D.Draw(v_im)
    # 竖排肚子外框 y=29..242（内粉 y=35..236，配合 marginV.bottom=54 下方留足浅粉边）
    for n, c in enumerate(['#241633', '#8e79bd', '#ffdfb5', '#fff4f5']):
        j = 2 * n
        dv.rounded_rectangle(((80 + j) * S, (29 + j) * S, (236 - j) * S, (242 - j) * S), (18 - j) * S, c)
    dv.line((98 * S, 64 * S, 224 * S, 64 * S), '#ddc9ed', 2)
    vp = _face_portrait(h_anim).transpose(I.Transpose.FLIP_LEFT_RIGHT).transpose(I.Transpose.ROTATE_90)
    vp_s = vp.resize((87 * S, 121 * S), I.Resampling.LANCZOS)
    vpm = I.new('L', vp_s.size, 0)
    vpd = D.Draw(vpm)
    vpd.rectangle((0, 106 * S, 22 * S, 121 * S), 255)
    vpd.rectangle((22 * S, 114 * S, 42 * S, 121 * S), 255)
    vp_s.putalpha(I.fromarray((np.array(vp_s.getchannel('A')) * (np.array(vpm) == 0)).astype('uint8')))
    v_im.alpha_composite(vp_s, (2 * S, 4 * S))
    v_out = _crisp(v_im.resize((242, 275), I.Resampling.LANCZOS))
    v_ref = v_out.crop((0, 180, 242, 181))
    v_out.paste(v_ref.resize((242, 56), I.Resampling.NEAREST), (0, 154))

    return bg_out, hd_out, tl_out, v_out


def render_toolbar():
    """异瞳配色一致的状态栏底图 toolbar_background.png (158x56)。"""
    p = I.new('RGBA', (158 * S, 56 * S))
    d = D.Draw(p)
    d.rounded_rectangle((31 * S, 10 * S, 156 * S, 46 * S), 18 * S, '#fff2f7', '#59437e', 2 * S)
    f = _face_portrait(HEAD).resize((74 * S, 53 * S), I.Resampling.LANCZOS)
    p.alpha_composite(f, (0, 0))
    return _crisp(p.resize((158, 56), I.Resampling.LANCZOS))
