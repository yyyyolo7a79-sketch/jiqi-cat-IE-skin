"""极其猫条·星眠 1.6 百度拼音原生 .bps 皮肤自包含打包与预览生成脚本。

直接从同目录 assets/ 读取基础皮肤配置与小图标，结合仓库内 qq/src/source.png
生成 baidu/极其猫条·星眠 1.6.bps、baidu/preview/preview.gif 及 baidu/preview/check.png。
"""

from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
from io import BytesIO, StringIO
from datetime import datetime
import configparser
import xml.etree.ElementTree as ET
from PIL import Image, ImageDraw, ImageFont

from art import N_FRAMES, render_frame, render_toolbar

BASE_DIR = Path(__file__).resolve().parent
ASSETS_DIR = BASE_DIR / 'assets'
BAIDU_DIR = BASE_DIR.parent
PREVIEW_DIR = BAIDU_DIR / 'preview'

SKIN_NAME = '极其猫条·星眠 1.6'
SKIN_VERSION = '3.0.0.6'
SKIN_GUID = '9A6E41C8-2D7B-4A95-8F3C-6B1E0D4A2F78'
SKIN_DESC = '星眠轻摇 · 三层原生不拉伸 · 清爽无挡字与九行全包裹'
OUTPUT_BPS = BAIDU_DIR / f'{SKIN_NAME}.bps'


def encode_apng(seq, duration=80):
    buf = BytesIO()
    seq[0].save(buf, 'PNG', save_all=True, append_images=seq[1:], duration=duration, loop=0)
    return buf.getvalue()


def encode_png(im):
    buf = BytesIO()
    im.save(buf, 'PNG')
    return buf.getvalue()


def _load_font(size, bold=False):
    candidates = (
        ['C:/Windows/Fonts/msyhbd.ttc', 'C:/Windows/Fonts/msyh.ttc']
        if bold
        else ['C:/Windows/Fonts/msyh.ttc', 'C:/Windows/Fonts/msyhbd.ttc']
    )
    for fp in candidates:
        if Path(fp).is_file():
            return ImageFont.truetype(fp, size)
    return ImageFont.load_default()


def _nineslice(img, dst_w, dst_h, stretch_area):
    l, t, r, b = stretch_area
    sl, st, sr, sb = l + 1, t + 1, r - 1, b - 1
    dl, dt = sl, st
    dr = dst_w - (img.width - sr)
    db = dst_h - (img.height - sb)
    out = Image.new('RGBA', (dst_w, dst_h))
    for (sx0, sx1), (dx0, dx1) in zip([(0, sl), (sl, sr), (sr, img.width)], [(0, dl), (dl, dr), (dr, dst_w)]):
        for (sy0, sy1), (dy0, dy1) in zip([(0, st), (st, sb), (sb, img.height)], [(0, dt), (dt, db), (db, dst_h)]):
            if dx1 > dx0 and dy1 > dy0 and sx1 > sx0 and sy1 > sy0:
                tile = img.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.Resampling.BILINEAR)
                out.paste(tile, (dx0, dy0))
    return out


def _compose_h(bg_f, hd_f, tl_f, dst_w, dst_h, stretch_h=(158, 78, 335, 98)):
    out = _nineslice(bg_f, dst_w, dst_h, stretch_h)
    out.alpha_composite(hd_f, (0, 0))
    out.alpha_composite(tl_f, (dst_w - tl_f.width, dst_h - tl_f.height))
    return out


def _save_previews(bgs, heads, tails, verts, bar_img, btn_icons, prev_ic, next_ic):
    """生成 README 与发布包共用的 preview.gif 与 check.png。"""
    PREVIEW_DIR.mkdir(parents=True, exist_ok=True)
    f_gif = _load_font(15, bold=True)
    f_chk = _load_font(15, bold=False)

    # 1. 横排动态预览 preview.gif (420x144, 64 帧 x 80ms)
    gif_frames = []
    for k in range(N_FRAMES):
        comp = _compose_h(bgs[k], heads[k], tails[k], 420, 144)
        frame_rgb = Image.new('RGB', comp.size, '#e9e7fa')
        frame_rgb.paste(comp, mask=comp)
        d = ImageDraw.Draw(frame_rgb)
        d.text((115, 48), "ji'qi", font=f_gif, fill='#432854')
        for j, s in enumerate(['1.极其', '2.机器', '3.及其', '4.集齐', '5.记起']):
            d.text((115 + j * 49, 75), s, font=f_gif, fill='#ad3879' if j == 0 else '#554180')
        gif_frames.append(frame_rgb)
    gif_frames[0].save(
        PREVIEW_DIR / 'preview.gif',
        format='GIF',
        save_all=True,
        append_images=gif_frames[1:],
        duration=80,
        loop=0,
    )

    # 2. 状态栏 + 普通横排 + vv 九行展开 + 独立竖排总览图 check.png
    sheet = Image.new('RGB', (1130, 384), '#34343c')
    bar_full = bar_img.copy()
    for j, ic in enumerate(btn_icons):
        bar_full.alpha_composite(ic, (71 + 27 * j, 16))
    sheet.paste(bar_full, (132, 34), bar_full)

    h_norm = _compose_h(bgs[0], heads[0], tails[0], 420, 144)
    dh = ImageDraw.Draw(h_norm)
    dh.text((115, 48), "ji'qi", font=f_chk, fill='#432854')
    for j, s in enumerate(['极其', '机器', '及其', '集齐', '记起']):
        dh.text((115 + 48 * j, 75), f'{j + 1}.{s}', font=f_chk, fill='#ad3879' if j == 0 else '#554180')
    sheet.paste(h_norm, (12, 134), h_norm)

    vv_panel = _compose_h(bgs[24], heads[24], tails[24], 420, 340)
    dvv = ImageDraw.Draw(vv_panel)
    dvv.text((115, 50), "v'v", font=f_chk, fill='#432854')
    for j, s in enumerate(['捋捋', '女女', '绿绿', '缕缕', '屡屡', '驴驴', '吕吕', '吕律', '律律']):
        dvv.text((115, round(74 + 24.67 * j)), f'{j + 1}.{s}', font=f_chk, fill='#ad3879' if j == 0 else '#554180')
    vv_panel.alpha_composite(prev_ic, (183, 272))
    vv_panel.alpha_composite(next_ic, (200, 272))
    sheet.paste(vv_panel, (446, 22), vv_panel)

    v_panel = _nineslice(verts[0], 242, 340, (123, 154, 170, 210))
    dv = ImageDraw.Draw(v_panel)
    dv.text((115, 39), "ji'qi", font=f_chk, fill='#432854')
    for j, s in enumerate(['极其', '机器', '及其', '集齐', '记起', '激起', '基期', '即期', '计期']):
        dv.text((115, 68 + 24 * j), f'{j + 1}.{s}', font=f_chk, fill='#ad3879' if j == 0 else '#554180')
    v_panel.alpha_composite(prev_ic, (184, 260))
    v_panel.alpha_composite(next_ic, (201, 260))
    sheet.paste(v_panel, (876, 22), v_panel)

    sheet.save(PREVIEW_DIR / 'check.png')


def build():
    if not ASSETS_DIR.is_dir():
        raise FileNotFoundError(f'找不到静态模板目录: {ASSETS_DIR}')
    data = {p.name: p.read_bytes() for p in sorted(ASSETS_DIR.iterdir()) if p.is_file()}

    print(f'Rendering {N_FRAMES} frames...')
    bgs, heads, tails, verts, previews = [], [], [], [], []
    bar_img = render_toolbar()
    font = _load_font(16)
    btn_icons = [
        Image.open(BytesIO(data[fn])).convert('RGBA')
        for fn in ('chinese_normal.png', 'cn_punctuation_normal.png', 'setting_normal.png')
    ]
    prev_ic = Image.open(BytesIO(data['left_h_disable.png'])).convert('RGBA')
    next_ic = Image.open(BytesIO(data['right_h_normal.png'])).convert('RGBA')

    for k in range(N_FRAMES):
        bg, hd, tl, vp = render_frame(k)
        bgs.append(bg)
        heads.append(hd)
        tails.append(tl)
        verts.append(vp)

        comp_h = bg.copy()
        comp_h.alpha_composite(hd, (0, 0))
        comp_h.alpha_composite(tl, (420 - tl.width, 0))
        p = Image.new('RGBA', (480, 224))
        p.alpha_composite(comp_h, (30, 0))
        d = ImageDraw.Draw(p)
        d.text((145, 48), "ji'qi", font=font, fill='#432854')
        for j, w in enumerate(['极其', '机器', '及其', '集齐', '记起']):
            d.text((145 + j * 49, 75), f'{j + 1}.{w}', font=font, fill='#ad3879' if j == 0 else '#554180')
        p.alpha_composite(bar_img, (30, 158))
        for j, ic in enumerate(btn_icons):
            p.alpha_composite(ic, (101 + 27 * j, 174))
        previews.append(p)

    print('Encoding APNG assets...')
    data['main_backgroundH.png'] = encode_apng(bgs)
    data['h_cat_head.png'] = encode_apng(heads)
    data['h_cat_tail.png'] = encode_apng(tails)
    data['main_backgroundV.png'] = encode_apng(verts)
    data['toolbar_background.png'] = encode_png(bar_img)
    data['skinpreview.png'] = encode_apng(previews)

    cand_tree = ET.fromstring(data['Candidate.xml'])
    cand_ini = configparser.ConfigParser(interpolation=None)
    cand_ini.optionxform = str
    cand_ini.read_string(data['Candidate.ini'].decode('utf16'))

    win = cand_tree[0]
    # 百度引擎反汇编公式：winH = max(144, cand_rect.bottom + marginH.bottom - 2)
    # 肚子内粉下沿在 y=106（距底 38px）；marginH.bottom=54 时：
    #   - 普通单行横排：cand_bottom≈90 -> 90+52=142 <= 144（保持 144px，零纵向拉伸）
    #   - vv 九行展开：第 9 项底部距浅粉内底留白约 14 逻辑像素（150% DPI 约 21 物理像素）
    win_updates = dict(
        size='242,275',
        rect='0,0,242,275',
        compMargin='115,48,62,1',
        compMarginH='115,48,62,1',
        compMarginV='115,39,24,2',
        marginH='115,2,61,54',
        marginV='115,3,24,54',
        CandSpace='-1,4',
    )
    for k, v in win_updates.items():
        win.set(k, v)
        cand_ini[win.tag][k] = v

    for idx, prop in enumerate(win.find('Properties'), 1):
        st = '158,78,335,98' if prop.tag == 'bkgroundH' else '123,154,170,210'
        prop[0].set('stretchArea', st)
        cand_ini[f'{win.tag}_Property{idx}']['stretchArea'] = st

    children_el = win.find('Children')
    # 幂等清理可能已存在的动画子控件，避免重复追加
    existing_children = list(children_el)
    for idx in range(len(existing_children), 0, -1):
        ch = existing_children[idx - 1]
        if ch.get('name') in ('H_CatHead', 'H_CatTail'):
            children_el.remove(ch)
            cand_ini.remove_section(f'child{idx}')
            cand_ini.remove_section(f'child{idx}_Property1')

    btn_specs = {
        'H_BtnLeft':  dict(position='342,76', rect='342,76,358,94', autoAlignOffset='342,76', margin='0,0,78,52'),
        'H_BtnRight': dict(position='359,76', rect='359,76,375,94', autoAlignOffset='359,76', margin='0,0,61,52'),
        'V_BtnLeft':  dict(position='184,204', rect='184,204,200,222', autoAlignOffset='184,204', margin='0,0,42,54'),
        'V_BtnRight': dict(position='201,204', rect='201,204,217,222', autoAlignOffset='201,204', margin='0,0,25,54'),
    }
    for idx, btn in enumerate(children_el, 1):
        nm = btn.get('name')
        if nm in btn_specs:
            for k, v in btn_specs[nm].items():
                btn.set(k, v)
                cand_ini[f'child{idx}'][k] = v

    extra_children = [
        (
            'H_CatHead',
            dict(
                type='CBDWindow',
                name='H_CatHead',
                unseen='false',
                enable='false',
                supportRgn='false',
                zOrder='10',
                alphaValue='255',
                rect='0,0,160,144',
                size='160,144',
                position='0,0',
                margin='0,0,0,0',
                autoAlign='true',
                autoAlignType='0',
                autoAlignOffset='0,0',
            ),
            r'\h_cat_head.png',
        ),
        (
            'H_CatTail',
            dict(
                type='CBDWindow',
                name='H_CatTail',
                unseen='false',
                enable='false',
                supportRgn='false',
                zOrder='10',
                alphaValue='255',
                rect='0,0,70,144',
                size='70,144',
                position='0,0',
                margin='0,0,0,0',
                autoAlign='true',
                autoAlignType='4',
                autoAlignOffset='0,0',
            ),
            r'\h_cat_tail.png',
        ),
    ]

    next_idx = len(children_el) + 1
    for _cname, attrs, img_file in extra_children:
        sec = f'child{next_idx}'
        prop_sec = f'{sec}_Property1'
        cand_ini[sec] = attrs
        cand_ini[prop_sec] = {
            'type': 'CBDImage',
            'classname': 'bkground',
            'file': img_file,
            'stretchArea': '0,0,0,0',
            'drawStyle': '0',
        }
        xml_attrs = {k: v for k, v in attrs.items() if k != 'type'}
        c_el = ET.SubElement(children_el, 'CBDWindow', xml_attrs)
        p_el = ET.SubElement(c_el, 'Properties')
        b_el = ET.SubElement(p_el, 'bkground')
        ET.SubElement(b_el, 'CBDImage', {
            'drawStyle': '0',
            'file': img_file,
            'stretchArea': '0,0,0,0',
        })
        next_idx += 1

    ET.indent(cand_tree, space='    ')
    ini_buf = StringIO()
    cand_ini.write(ini_buf, space_around_delimiters=False)
    data['Candidate.ini'] = ini_buf.getvalue().replace('\n\n', '\n').replace('\n', '\r\n').encode('utf16')
    data['Candidate.xml'] = (
        '<?xml version="1.0" encoding="UTF-8" ?>\n' + ET.tostring(cand_tree, encoding='unicode') + '\n'
    ).replace('\n', '\r\n').encode('utf-8-sig')

    skin_tree = ET.fromstring(data['skin.xml'])
    skin_ini = configparser.ConfigParser(interpolation=None)
    skin_ini.optionxform = str
    skin_ini.read_string(data['skin.ini'].decode('utf16'))
    skin_updates = dict(
        name=SKIN_NAME,
        version=SKIN_VERSION,
        discrip=SKIN_DESC,
        time=datetime.now().strftime('%Y%m%d%H%M%S%f')[:17],
        guid=SKIN_GUID,
    )
    for k, v in skin_updates.items():
        skin_ini['Skin'][k] = v
        node = skin_tree.find(k)
        if node is not None:
            node.set('value', v)
    s_buf = StringIO()
    skin_ini.write(s_buf, space_around_delimiters=False)
    data['skin.ini'] = s_buf.getvalue().replace('\n\n', '\n').replace('\n', '\r\n').encode('utf16')
    data['skin.xml'] = (
        '<?xml version="1.0" encoding="UTF-8" ?>\n' + ET.tostring(skin_tree, encoding='unicode') + '\n'
    ).replace('\n', '\r\n').encode('utf-8-sig')

    with ZipFile(OUTPUT_BPS, 'w', ZIP_DEFLATED) as z:
        for name in sorted(data.keys()):
            z.writestr(name, data[name])

    print('Generating preview.gif and check.png...')
    _save_previews(bgs, heads, tails, verts, bar_img, btn_icons, prev_ic, next_ic)

    size_mb = OUTPUT_BPS.stat().st_size / (1024 * 1024)
    print(f'Built: {OUTPUT_BPS} ({OUTPUT_BPS.stat().st_size:,} bytes, {size_mb:.2f} MB, {len(data)} entries)')


if __name__ == '__main__':
    build()
