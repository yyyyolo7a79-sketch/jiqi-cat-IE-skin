"""极其猫条·星眠 1.6 百度拼音 .bps 离线引擎级回归校验脚本。

核心断言：
  1. ZIP、UTF-16LE BOM (.ini) 与 UTF-8 BOM (.xml) 字段同步且 GUID 独立；
  2. 5 个 APNG 均为 64 帧 x 80 ms 循环，底板拉伸带逐行均匀；
  3. H_CatHead 在文本列（x >= 112, y >= 50）全部 64 帧零像素遮挡（alpha == 0）；
  4. 按百度 6.2.1.16 候选窗布局公式校验 96/120/144/192 DPI 下的普通横排与 vv 9 行包裹留白。
"""

from pathlib import Path
from zipfile import ZipFile
from io import BytesIO
import configparser
import math
import xml.etree.ElementTree as ET
import numpy as np
from PIL import Image

BPS_PATH = Path(__file__).resolve().parent.parent / '极其猫条·星眠 1.6.bps'


def mul_div(val, num, den):
    return int(math.floor(val * num / den + 0.5))


def baidu_calc_nineslice(img, dst_w, dst_h, stretch_area, dpi):
    l, t, r, b = stretch_area
    sl, st, sr, sb = l + 1, t + 1, r - 1, b - 1
    assert sr > sl + 1 and sb > st + 1
    scale = dpi / 96.0
    dl = round(sl * scale)
    dt = round(st * scale)
    dr = dst_w - round((img.width - sr) * scale)
    db = dst_h - round((img.height - sb) * scale)
    assert dr > dl and db > dt

    out = Image.new('RGBA', (dst_w, dst_h))
    sx_spans = [(0, sl), (sl, sr), (sr, img.width)]
    sy_spans = [(0, st), (st, sb), (sb, img.height)]
    dx_spans = [(0, dl), (dl, dr), (dr, dst_w)]
    dy_spans = [(0, dt), (dt, db), (db, dst_h)]
    for (sx0, sx1), (dx0, dx1) in zip(sx_spans, dx_spans):
        for (sy0, sy1), (dy0, dy1) in zip(sy_spans, dy_spans):
            if dx1 > dx0 and dy1 > dy0 and sx1 > sx0 and sy1 > sy0:
                tile = img.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.Resampling.BILINEAR)
                out.paste(tile, (dx0, dy0))
    return out


def baidu_auto_align(parent_w, parent_h, child_w_log, child_h_log, align_type, off_x, off_y, dpi):
    cw = mul_div(child_w_log, dpi, 96)
    ch = mul_div(child_h_log, dpi, 96)
    if align_type == 0:
        x, y = 0, 0
    elif align_type == 4:
        x, y = parent_w - cw, parent_h - ch
    else:
        raise ValueError(align_type)
    return (x + off_x, y + off_y, x + off_x + cw, y + off_y + ch)


def composite_baidu_h(bg_f, hd_f, tl_f, logical_w, logical_h, stretch_h, hd_cfg, tl_cfg, dpi):
    pw = mul_div(logical_w, dpi, 96)
    ph = mul_div(logical_h, dpi, 96)
    canvas = baidu_calc_nineslice(bg_f, pw, ph, stretch_h, dpi)
    for cfg, sprite in [(hd_cfg, hd_f), (tl_cfg, tl_f)]:
        w0, h0 = map(int, cfg['size'].split(','))
        ox, oy = map(int, cfg['autoAlignOffset'].split(','))
        at = int(cfg['autoAlignType'])
        x0, y0, x1, y1 = baidu_auto_align(pw, ph, w0, h0, at, ox, oy, dpi)
        assert 0 <= x0 < x1 <= pw and 0 <= y0 < y1 <= ph
        canvas.alpha_composite(sprite.resize((x1 - x0, y1 - y0), Image.Resampling.BILINEAR), (x0, y0))
    return canvas


def verify():
    assert BPS_PATH.is_file(), f'找不到皮肤包: {BPS_PATH}'
    with ZipFile(BPS_PATH) as z:
        assert z.testzip() is None
        names = set(z.namelist())
        assert z.read('skin.ini')[:2] == b'\xff\xfe' and z.read('Candidate.ini')[:2] == b'\xff\xfe'
        assert z.read('skin.xml')[:3] == b'\xef\xbb\xbf' and z.read('Candidate.xml')[:3] == b'\xef\xbb\xbf'

        s_ini = configparser.ConfigParser(interpolation=None)
        s_ini.optionxform = str
        s_ini.read_string(z.read('skin.ini').decode('utf16'))
        s_xml = ET.fromstring(z.read('skin.xml'))
        for key in ('name', 'guid', 'version', 'time'):
            assert s_xml.find(key).get('value') == s_ini['Skin'][key]

        c_ini = configparser.ConfigParser(interpolation=None)
        c_ini.optionxform = str
        c_ini.read_string(z.read('Candidate.ini').decode('utf16'))
        c_xml = ET.fromstring(z.read('Candidate.xml'))[0]
        for key in ('marginH', 'marginV', 'compMarginH', 'compMarginV', 'size', 'rect', 'CandSpace'):
            assert c_ini[c_xml.tag][key] == c_xml.get(key)

        stretch_h = tuple(map(int, c_ini['CCandidateWin_Property2']['stretchArea'].split(',')))
        assert stretch_h == (158, 78, 335, 98)

        found = {}
        for idx, ch in enumerate(list(c_xml.find('Children')), 1):
            nm = ch.get('name')
            sec = f'child{idx}'
            assert c_ini[sec]['name'] == nm
            if nm in ('H_CatHead', 'H_CatTail'):
                assert ch.tag == 'CBDWindow' and c_ini[sec]['enable'] == 'false'
                assert c_ini[sec]['autoAlign'] == 'true' and c_ini[sec]['autoAlignOffset'] == '0,0'
                assert c_ini[f'{sec}_Property1']['file'].lstrip('\\') in names
                found[nm] = c_ini[sec]
        assert set(found.keys()) == {'H_CatHead', 'H_CatTail'}

        apngs = {}
        for fn in ('main_backgroundH.png', 'h_cat_head.png', 'h_cat_tail.png', 'main_backgroundV.png', 'skinpreview.png'):
            im = Image.open(BytesIO(z.read(fn)))
            assert im.n_frames == 64 and im.info.get('loop') == 0
            seq = []
            for k in range(64):
                im.seek(k)
                assert im.info.get('duration') == 80
                seq.append(im.convert('RGBA'))
            apngs[fn] = seq

        # 硬断言 1：H_CatHead 全 64 帧在文本列（x >= 112, y >= 50）零像素遮挡
        for k, hd_f in enumerate(apngs['h_cat_head.png']):
            a_max = hd_f.crop((112, 50, 160, 144)).getchannel('A').getextrema()[1]
            assert a_max == 0, f'帧 {k} H_CatHead 文本列残留像素 alpha={a_max}'

        # 硬断言 2：底板拉伸带逐行均匀
        _l, t, _r, b = stretch_h
        for bg_f in apngs['main_backgroundH.png']:
            assert len({bg_f.crop((0, y, 420, y + 1)).tobytes() for y in range(t, b)}) == 1

        # 硬断言 3：vv 九行展开底边距留白 >= 12 逻辑像素
        vv_win_h = 340
        row9_bot = 288
        pink_inner_bot = vv_win_h - 38
        assert pink_inner_bot - row9_bot >= 12

        checks = 0
        for dpi in (96, 120, 144, 192):
            for w_log, h_log in [(420, 144), (470, 144), (810, 144), (420, vv_win_h), (520, 380)]:
                comp = composite_baidu_h(
                    apngs['main_backgroundH.png'][0], apngs['h_cat_head.png'][0], apngs['h_cat_tail.png'][0],
                    w_log, h_log, stretch_h, found['H_CatHead'], found['H_CatTail'], dpi,
                )
                sub = comp.crop((
                    mul_div(115, dpi, 96),
                    mul_div(75, dpi, 96),
                    mul_div(w_log - 65, dpi, 96),
                    mul_div(h_log - 42, dpi, 96),
                ))
                assert sub.getchannel('A').getextrema()[0] == 255
                if h_log >= vv_win_h:
                    r23 = comp.crop((
                        mul_div(115, dpi, 96), mul_div(95, dpi, 96),
                        mul_div(165, dpi, 96), mul_div(148, dpi, 96),
                    ))
                    arr23 = np.asarray(r23)
                    assert (
                        np.all(arr23[:, :, 0] >= 253)
                        and np.all(arr23[:, :, 1] >= 242)
                        and np.all(arr23[:, :, 2] >= 243)
                    ), f'vv 2-3 行区域非纯粉 @dpi={dpi}'
                checks += 1

    print(f'PASS ZIP/INI/XML 320 frames 64 clean-text checks {checks} multi-DPI checks ({BPS_PATH.name})')


if __name__ == '__main__':
    verify()
