#!/usr/bin/env python3
"""Generate formula-driven V9.0 Economy Workbook (.xlsx) directly from economy_v9.json (LOCKED_SSOT).

Zero third-party dependencies: writes clean OpenXML (.xlsx) with warm-themed styles,
column widths, merged section banners, and BOTH Excel formulas (<f>) + pre-evaluated cached
values (<v>) so Excel, WPS, and Google Sheets all render and recalculate seamlessly.
"""
import json, math, os, zipfile
from xml.sax.saxutils import escape

HERE = os.path.dirname(os.path.abspath(__file__))
JSON_PATH = os.path.join(HERE, "economy_v9.json")
OUT_XLSX = os.path.abspath(os.path.join(HERE, "..", "..", "Docs", "Economy", "暖阳割草牧场 V9.0 — 全量数值配置与经济平衡总表.xlsx"))


def col_letter(idx1):
    s = ""
    while idx1 > 0:
        idx1, r = divmod(idx1 - 1, 26)
        s = chr(65 + r) + s
    return s


class SheetBuilder:
    def __init__(self, name, col_widths):
        self.name = name
        self.col_widths = col_widths
        self.rows = []  # list of (row_idx1, height, cells_list)
        self.merges = []

    def add_banner(self, r, title, ncols, style=1, height=28):
        cells = [(1, title, None, style)] + [(c, "", None, style) for c in range(2, ncols + 1)]
        self.rows.append((r, height, cells))
        if ncols > 1:
            self.merges.append(f"A{r}:{col_letter(ncols)}{r}")

    def add_row(self, r, items, default_style=0, height=20):
        """items: list of values; each item can be:
           - str / int / float
           - tuple (formula_str_without_eq, cached_val) or (formula_str_without_eq, cached_val, style_id)
           - tuple ('S', val, style_id) for styled literal
        """
        cells = []
        for idx, it in enumerate(items, 1):
            st = default_style
            f = None
            val = it
            if isinstance(it, tuple):
                if len(it) == 3 and it[0] == "S":
                    _, val, st = it
                elif len(it) == 2:
                    f, val = it
                elif len(it) == 3:
                    f, val, st = it
            cells.append((idx, val, f, st))
        self.rows.append((r, height, cells))


def build_styles_xml():
    # Styles:
    # 0: normal cell (thin border, wrap=0)
    # 1: main sheet title (14pt bold dark brown on warm cream #FFF3D6)
    # 2: subtitle (10pt italic muted brown on #FFF9EB)
    # 3: section banner (11pt bold white on warm green #4A7C3A)
    # 4: table header (10pt bold #3E2723 on #FFE0A3, center)
    # 5: data center
    # 6: data number/right
    # 7: summary/total row (10pt bold on #F1F8E9)
    # 8: highlight formula cell (10pt bold #1B5E20 on #E8F5E9)
    return """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
  <fonts count="6">
    <font><sz val="10"/><color rgb="FF2B2118"/><name val="Microsoft YaHei"/></font>
    <font><b/><sz val="14"/><color rgb="FF4E2A0C"/><name val="Microsoft YaHei"/></font>
    <font><i/><sz val="9.5"/><color rgb="FF6D4C3D"/><name val="Microsoft YaHei"/></font>
    <font><b/><sz val="10.5"/><color rgb="FFFFFFFF"/><name val="Microsoft YaHei"/></font>
    <font><b/><sz val="10"/><color rgb="FF3E2723"/><name val="Microsoft YaHei"/></font>
    <font><b/><sz val="10"/><color rgb="FF1B5E20"/><name val="Microsoft YaHei"/></font>
  </fonts>
  <fills count="8">
    <fill><patternFill patternType="none"/></fill>
    <fill><patternFill patternType="gray125"/></fill>
    <fill><patternFill patternType="solid"><fgColor rgb="FFFFF3D6"/></patternFill></fill>
    <fill><patternFill patternType="solid"><fgColor rgb="FFFFF9EB"/></patternFill></fill>
    <fill><patternFill patternType="solid"><fgColor rgb="FF4A7C3A"/></patternFill></fill>
    <fill><patternFill patternType="solid"><fgColor rgb="FFFFE0A3"/></patternFill></fill>
    <fill><patternFill patternType="solid"><fgColor rgb="FFF1F8E9"/></patternFill></fill>
    <fill><patternFill patternType="solid"><fgColor rgb="FFE8F5E9"/></patternFill></fill>
  </fills>
  <borders count="2">
    <border><left/><right/><top/><bottom/><diagonal/></border>
    <border>
      <left style="thin"><color rgb="FFD7CCC8"/></left>
      <right style="thin"><color rgb="FFD7CCC8"/></right>
      <top style="thin"><color rgb="FFD7CCC8"/></top>
      <bottom style="thin"><color rgb="FFD7CCC8"/></bottom>
      <diagonal/>
    </border>
  </borders>
  <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
  <cellXfs count="9">
    <xf numFmtId="0" fontId="0" fillId="0" borderId="1" applyFont="1" applyBorder="1"><alignment vertical="center"/></xf>
    <xf numFmtId="0" fontId="1" fillId="2" borderId="1" applyFont="1" applyFill="1" applyBorder="1"><alignment vertical="center"/></xf>
    <xf numFmtId="0" fontId="2" fillId="3" borderId="1" applyFont="1" applyFill="1" applyBorder="1"><alignment vertical="center"/></xf>
    <xf numFmtId="0" fontId="3" fillId="4" borderId="1" applyFont="1" applyFill="1" applyBorder="1"><alignment vertical="center"/></xf>
    <xf numFmtId="0" fontId="4" fillId="5" borderId="1" applyFont="1" applyFill="1" applyBorder="1"><alignment horizontal="center" vertical="center" wrapText="1"/></xf>
    <xf numFmtId="0" fontId="0" fillId="0" borderId="1" applyFont="1" applyBorder="1"><alignment horizontal="center" vertical="center"/></xf>
    <xf numFmtId="0" fontId="0" fillId="0" borderId="1" applyFont="1" applyBorder="1"><alignment horizontal="right" vertical="center"/></xf>
    <xf numFmtId="0" fontId="4" fillId="6" borderId="1" applyFont="1" applyFill="1" applyBorder="1"><alignment horizontal="center" vertical="center"/></xf>
    <xf numFmtId="0" fontId="5" fillId="7" borderId="1" applyFont="1" applyFill="1" applyBorder="1"><alignment horizontal="center" vertical="center"/></xf>
  </cellXfs>
</styleSheet>"""


def sheet_to_xml(sb: SheetBuilder, sst_map, sst_list):
    def get_ssi(s):
        if s not in sst_map:
            sst_map[s] = len(sst_list)
            sst_list.append(s)
        return sst_map[s]

    cols_xml = "".join(
        f'<col min="{i}" max="{i}" width="{w}" customWidth="1"/>'
        for i, w in enumerate(sb.col_widths, 1)
    )
    rows_xml = []
    for r, h, cells in sb.rows:
        c_xml = []
        for c_idx, val, f, st in cells:
            ref = f"{col_letter(c_idx)}{r}"
            if f is not None:
                if isinstance(val, str):
                    c_xml.append(f'<c r="{ref}" s="{st}" t="str"><f>{escape(f)}</f><v>{escape(val)}</v></c>')
                else:
                    v_txt = "" if val is None else str(val)
                    c_xml.append(f'<c r="{ref}" s="{st}"><f>{escape(f)}</f><v>{v_txt}</v></c>')
            else:
                if val is None or val == "":
                    c_xml.append(f'<c r="{ref}" s="{st}"/>')
                elif isinstance(val, (int, float)) and not isinstance(val, bool):
                    c_xml.append(f'<c r="{ref}" s="{st}"><v>{val}</v></c>')
                else:
                    idx = get_ssi(str(val))
                    c_xml.append(f'<c r="{ref}" s="{st}" t="s"><v>{idx}</v></c>')
        rows_xml.append(f'<row r="{r}" ht="{h}" customHeight="1">{"".join(c_xml)}</row>')
    merge_xml = ""
    if sb.merges:
        merge_xml = f'<mergeCells count="{len(sb.merges)}">' + "".join(f'<mergeCell ref="{m}"/>' for m in sb.merges) + "</mergeCells>"
    return f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
  <cols>{cols_xml}</cols>
  <sheetData>{"".join(rows_xml)}</sheetData>
  {merge_xml}
</worksheet>"""


def build_sheets(v9):
    gs = v9["grass_system"]
    mb = v9["mower_bench"]
    ps = v9["pens"]
    pp = v9["processing_and_pricing"]
    hp = v9["helpers"]
    se = v9["shop_and_events"]
    wd = v9["wholesale_and_diamonds"]
    tp = v9["time_and_progression"]
    mp = v9["map_layout_portrait_9_16"]

    sheets = []

    # ==================== SHEET 1: 草地与割草机 ====================
    s1 = SheetBuilder("草地与割草机", [12, 16, 16, 14, 13, 14, 15, 16, 16, 28])
    s1.add_banner(1, "暖阳割草牧场 V9.0 — 草地与割草机全量数值配置表 (SSOT: economy_v9.json)", 10, style=1, height=30)
    s1.add_banner(2, "方案C锁定：75%成熟可割阈值 | 同级1刀秒、越级最多3刀硬封顶 | 手割享产量加成，割草工固定1草/棵", 10, style=2, height=20)

    s1.add_banner(4, "【表A】竖屏 9:16 草场地块解锁与网格规格 (Grass Plots 13x7=91丛/块)", 10, style=3, height=24)
    s1.add_row(5, ["地块编号", "地块名称", "草场分区", "像素坐标 (x,y)", "尺寸规格", "单块草丛数", "解锁消耗 (G)", "累计成本 (G)", "网格间距", "解锁定位说明"], default_style=4, height=24)
    cum = 0
    notes_plot = ["开局自带，紧邻上方蛋鸡场与右侧打包机", "前期拓荒解锁，双倍蓄草池", "中期畜牧扩张，绵羊草饲支撑", "后期全图满载，奶牛与打包机吞吐"]
    for i, p in enumerate(gs["plots"]):
        r = 6 + i
        cost = p["unlock_cost"]
        cum += cost
        f_cum = (f"G{r}", cum, 6) if i == 0 else (f"H{r-1}+G{r}", cum, 6)
        s1.add_row(r, [
            ("S", p["id"], 5), p["name"], ("S", p["region"], 5),
            ("S", f"({p['x']}, {p['y']})", 5), ("S", f"{p['w']} x {p['h']}", 5),
            ("S", p["tufts"], 6), ("S", cost, 6), f_cum,
            ("S", "13列x7行 (28px)", 5), notes_plot[i]
        ])
    s1.add_row(10, [
        "全地块合计", "-", "-", "-", "4块草场",
        ("SUM(F6:F9)", 364, 7), ("SUM(G6:G9)", cum, 7), ("MAX(H6:H9)", cum, 7),
        "总面积 291,200 px²", "全图共 364 棵真实草丛实体"
    ], default_style=7, height=22)

    s1.add_banner(12, "【表B】方案C 草质阶梯：对位血量、手割产量、品质溢价与再生周期", 10, style=3, height=24)
    s1.add_row(13, [
        "草质等级", "草种名称", "单棵HP", "手割产草量", "全产物溢价倍率",
        "白天100%再生(s)", "75%成熟可割(s)", "夜间露水成熟(s)", "4块手割每分上限", "累计升级投入(G)"
    ], default_style=4, height=26)
    q_cum = 0
    for i, t in enumerate(gs["tiers"]):
        r = 14 + i
        q_cum += t["upgrade_cost"]
        mat = round(t["regrow_day_sec"] * gs["mature_harvest_hp_ratio"], 2)
        night_mat = round(mat / tp["night_dew_regrow_mult"], 2)
        sup_max = round(364 * t["player_yield"] / mat * 60, 1)
        f_qcum = f"{t['upgrade_cost']}" if i == 0 else f"J{r-1}+{t['upgrade_cost']}"
        s1.add_row(r, [
            ("S", f"Lv.{t['lv']}", 5), t["name"], ("S", t["hp"], 6),
            ("S", t["player_yield"], 6), ("S", t["price_mult"], 6),
            ("S", t["regrow_day_sec"], 6),
            (f"ROUND(F{r}*{gs['mature_harvest_hp_ratio']},2)", mat, 6),
            (f"ROUND(G{r}/{tp['night_dew_regrow_mult']},2)", night_mat, 6),
            (f"ROUND($F$10*D{r}/G{r}*60,1)", sup_max, 8),
            (f_qcum, q_cum, 6)
        ])

    s1.add_banner(20, "【表C】割草机工坊四大成长线 (刀片/半径 Lv.1–5，独立草箱与产物背包扩展至 Lv.1–10)", 10, style=3, height=24)
    s1.add_row(21, [
        "等级", "对位刀片伤害(ATK)", "刀片升下级(G)", "割草半径(px)", "半径升下级(G)",
        "独立草箱容量", "草箱升下级(G)", "产物背包容量", "背包升下级(G)", "单级四维合计(G)"
    ], default_style=4, height=26)
    tot_atk = tot_rad = tot_bin = tot_bag = 0
    for lv in range(1, 11):
        r = 21 + lv
        atk = mb["atk"]["paired_hp_values"][lv - 1] if lv <= 5 else mb["atk"]["paired_hp_values"][-1]
        rad = mb["radius"]["base_px"] + (min(lv, 5) - 1) * mb["radius"]["step_px"]
        gbin = mb["grass_bin"]["values"][lv - 1]
        pbag = mb["product_bag"]["values"][lv - 1]
        if lv < 5:
            c_atk = round(mb["atk"]["cost_base"] * (mb["atk"]["cost_mult"] ** (lv - 1)))
            c_rad = round(mb["radius"]["cost_base"] * (mb["radius"]["cost_mult"] ** (lv - 1)))
            f_ca = (f"ROUND(60*1.85^({lv}-1),0)", c_atk, 6)
            f_cr = (f"ROUND(75*1.9^({lv}-1),0)", c_rad, 6)
        else:
            c_atk = c_rad = 0
            f_ca = f_cr = ("S", 0, 6)
        c_bin = mb["grass_bin"]["upgrade_costs"][lv - 1] if lv < 10 else 0
        c_bag = mb["product_bag"]["upgrade_costs"][lv - 1] if lv < 10 else 0
        tot_atk += c_atk; tot_rad += c_rad; tot_bin += c_bin; tot_bag += c_bag
        row_sum = c_atk + c_rad + c_bin + c_bag
        s1.add_row(r, [
            ("S", f"Lv.{lv}", 5), ("S", atk if lv <= 5 else "-", 6), f_ca,
            ("S", rad if lv <= 5 else "-", 6), f_cr,
            ("S", gbin, 6), ("S", c_bin, 6),
            ("S", pbag, 6), ("S", c_bag, 6),
            (f"C{r}+E{r}+G{r}+I{r}", row_sum, 6)
        ])
    s1.add_row(32, [
        "满级/总投入", ("S", 150, 7), ("SUM(C22:C31)", tot_atk, 7),
        ("S", 72, 7), ("SUM(E22:E31)", tot_rad, 7),
        ("MAX(F22:F31)", mb["grass_bin"]["values"][-1], 7), ("SUM(G22:G31)", tot_bin, 7),
        ("MAX(H22:H31)", mb["product_bag"]["values"][-1], 7), ("SUM(I22:I31)", tot_bag, 7),
        ("SUM(J22:J31)", tot_atk + tot_rad + tot_bin + tot_bag, 8)
    ], default_style=7, height=22)
    sheets.append(s1)

    # ==================== SHEET 2: 畜栏加工与定价 ====================
    s2 = SheetBuilder("畜栏加工与定价", [11, 15, 12, 16, 14, 13, 12, 12, 15, 16, 16, 26])
    s2.add_banner(1, "暖阳割草牧场 V9.0 — 畜栏吞吐、2合1深加工与商品草料梯次定价表", 12, style=1, height=30)
    s2.add_banner(2, "核心规则：产量升级不再乘耗草（满编真实耗草锁定 ~526 草/分） | 加工配方统一 2 原料 → 1 成品，每级提速 +65%", 12, style=2, height=20)

    s2.add_banner(4, "【表A】三大畜栏扩建、固定食草量与满编产能模型 (含2.5s进食走动开销)", 12, style=3, height=24)
    s2.add_row(5, [
        "编号", "畜栏名称", "解锁费(G)", "扩建费(Lv2/3)", "容量阶梯", "满编(只)",
        "单餐耗草", "生产CD(s)", "单只耗草(草/分)", "满编耗草(草/分)", "满编x4原产(件/分)", "特色与地面缓存规则"
    ], default_style=4, height=26)
    pen_keys = [("PEN-01", "chicken", "地面蛋 12/18/24；食槽8档(40→750)；粪便>=4易生病"),
                ("PEN-02", "sheep", "成熟剪毛；食槽8档(55→920)；粪便>=4易生病"),
                ("PEN-03", "cow", "成熟挤奶；食槽8档(75→1150)；粪便>=4易生病")]
    tot_unlock = tot_cap = 0
    tot_grass_min = tot_out_min = 0.0
    for idx, (code, pk, note) in enumerate(pen_keys):
        r = 6 + idx
        it = ps["items"][pk]
        cap = it["animal_caps"][-1]
        meal = it["grass_per_eat"]
        cd = it["prod_cd_sec"]
        g_one = round(60.0 / (cd + 2.5) * meal, 2)
        g_all = round(cap * g_one, 1)
        out_x4 = round(cap * 4 * 60.0 / (cd + 2.5), 1)
        tot_unlock += it["unlock_cost"]; tot_cap += cap
        tot_grass_min += g_all; tot_out_min += out_x4
        s2.add_row(r, [
            ("S", code, 5), it["name"], ("S", it["unlock_cost"], 6),
            ("S", f"{it['expand_costs'][1]} / {it['expand_costs'][2]}", 5),
            ("S", f"{it['animal_caps'][0]}/{it['animal_caps'][1]}/{cap}", 5),
            ("S", cap, 6), ("S", meal, 6), ("S", cd, 6),
            (f"ROUND(60/(H{r}+2.5)*G{r},2)", g_one, 6),
            (f"ROUND(F{r}*I{r},1)", g_all, 8),
            (f"ROUND(F{r}*4*60/(H{r}+2.5),1)", out_x4, 6),
            note
        ])
    s2.add_row(9, [
        "合计", "-", ("SUM(C6:C8)", tot_unlock, 7), "-", "-", ("SUM(F6:F8)", tot_cap, 7),
        "-", "-", ("ROUND(AVERAGE(I6:I8),2)", round(tot_grass_min / tot_cap, 2), 7),
        ("ROUND(SUM(J6:J8),1)", round(tot_grass_min, 1), 8),
        ("ROUND(SUM(K6:K8),1)", round(tot_out_min, 1), 7),
        "满编22只真实耗草 526.2 草/分"
    ], default_style=7, height=22)

    s2.add_banner(11, "【表B】加工设备与干草打包机吞吐矩阵 (深加工每级 +65% 速度，靠近超频 x2.2)", 12, style=3, height=24)
    s2.add_row(12, [
        "设备编号", "设备名称", "配方转化", "建造费(G)", "Lv2/Lv3升级(G)", "累计成本(G)",
        "料斗上限(Lv1/2/3)", "Lv1基础CD(s)", "Lv3常态CD(s)", "Lv3每分产成品", "Lv3每分耗原料", "出货区上限"
    ], default_style=4, height=26)
    hb = pp["machines"]["hay_baler"]
    s2.add_row(13, [
        ("S", "MAC-01", 5), hb["name"], "10鲜草 -> 1干草捆", ("S", 0, 6),
        ("S", f"{hb['upgrade_costs'][1]} / {hb['upgrade_costs'][2]}", 5),
        (f"0+{hb['upgrade_costs'][1]}+{hb['upgrade_costs'][2]}", sum(hb["upgrade_costs"]), 6),
        ("S", "80 / 140 / 200", 5), ("S", 3.0, 6), ("S", 1.3, 6),
        ("ROUND(60/I13,1)", round(60 / 1.3, 1), 6),
        ("ROUND(J13*10,1)", round(60 / 1.3 * 10, 1), 6),
        ("S", "16 / 22 / 30", 5)
    ])
    m_rows = [("MAC-02", "bakery", "2鸡蛋 -> 1蛋糕"),
              ("MAC-03", "loom", "2羊毛 -> 1毛衣"),
              ("MAC-04", "cheese_maker", "2鲜奶 -> 1奶酪")]
    for idx, (code, mk, recipe) in enumerate(m_rows):
        r = 14 + idx
        mc = pp["machines"][mk]
        b0, b1, b2 = mc["build_and_upgrade_costs"]
        cd1 = mc["base_process_sec"]
        cd3 = round(cd1 / (1 + 2 * pp["machine_speed_bonus_per_lv"]), 2)
        out_m = round(60 / cd3, 2)
        in_m = round(out_m * 2, 2)
        hops = mc["hopper_caps"]
        s2.add_row(r, [
            ("S", code, 5), mc["name"], recipe, ("S", b0, 6),
            ("S", f"{b1} / {b2}", 5), (f"{b0}+{b1}+{b2}", b0 + b1 + b2, 6),
            ("S", f"{hops[0]} / {hops[1]} / {hops[2]}", 5),
            ("S", cd1, 6), (f"ROUND(H{r}/(1+2*0.65),2)", cd3, 6),
            (f"ROUND(60/I{r},2)", out_m, 8), (f"ROUND(J{r}*2,2)", in_m, 6),
            ("S", "8 件", 5)
        ])

    s2.add_banner(19, "【表C】7大商品 1 : 1.3 : 1.7 草料价值梯次与草质溢价联动表 (自动引用草质表倍率)", 12, style=3, height=24)
    s2.add_row(20, [
        "商品编号", "商品名称", "折合鲜草数", "基础单价(G)", "每草价值(G/草)",
        "Lv1售价(x1.0)", "Lv2售价(x1.15)", "Lv3售价(x1.30)", "Lv4售价(x1.45)", "Lv5售价(x1.65)",
        "相对鸡链梯次", "经济学定位"
    ], default_style=4, height=26)
    p_order = [
        ("P01", "hay_bale", "余草泄洪托底品"),
        ("P02", "egg", "新手基础走量品"),
        ("P03", "cake", "鸡链深加工 (基准 1.00x)"),
        ("P04", "wool", "中阶畜牧原产"),
        ("P05", "sweater", "羊链深加工 (~1.30x)"),
        ("P06", "milk", "高阶畜牧原产"),
        ("P07", "cheese", "牛链深加工 (~1.70x)"),
    ]
    for idx, (code, pk, desc) in enumerate(p_order):
        r = 21 + idx
        pr = pp["products"][pk]
        ge = pr["grass_equiv"]; bp = pr["base_price"]
        gpg = round(bp / ge, 2)
        ratio = round(gpg / 7.5, 2)
        prices_lv = [
            (f"ROUND($D{r}*'草地与割草机'!$E${14+lv_i},0)", round(bp * gs["tiers"][lv_i]["price_mult"]), 6 if lv_i < 4 else 8)
            for lv_i in range(5)
        ]
        s2.add_row(r, [
            ("S", code, 5), pr["name"], ("S", ge, 6), ("S", bp, 6),
            (f"ROUND(D{r}/C{r},2)", gpg, 8),
            *prices_lv,
            (f"ROUND(E{r}/$E$23,2)", ratio, 5), desc
        ])
    sheets.append(s2)

    # ==================== SHEET 3: 雇员薪资与钻石天赋 ====================
    s3 = SheetBuilder("雇员薪资与钻石天赋", [10, 15, 11, 13, 12, 15, 14, 14, 15, 16, 28])
    s3.add_banner(1, "暖阳割草牧场 V9.0 — 雇员编制新薪酬模型与 500 钻跨关科技树", 11, style=1, height=30)
    s3.add_banner(2, "校准目标：中后期工资占营收 15%–18% | 采购车 35% 完成度解锁，通关稳定产出 180–215 钻 (~40% 科技树)", 11, style=2, height=20)

    s3.add_banner(4, "【表A】8大雇员岗位招募阶梯与日薪测算 (基础移速 175 px/s，每级 +28%)", 11, style=3, height=24)
    s3.add_row(5, [
        "编号", "岗位名称", "编制上限", "首聘费(G)", "增聘倍率", "满编招募总费(G)",
        "移速基数(G)", "单人日薪(G)", "满编基础日薪(G)", "满级天赋日薪(-50%)", "职责与AI优先级"
    ], default_style=4, height=26)
    role_desc = {
        "mower": "锁真实成熟草丛扣血，固定产1草/棵，优先喂食槽再投打包机",
        "pen_chicken": "拾蛋优先填烘焙坊，满后上架或存仓",
        "cashier": "驻守收银台，20:00后结清滞留顾客再下班",
        "vet": "驻守药房巡视三畜栏，定时治疗生病动物(2.6s/随移速提速)并清理畜栏粪便预防生病",
        "security": "商店巡逻拦截淘气浣熊，并自动清扫顾客乱丢的垃圾维持环境值",
        "pen_sheep": "剪毛优先填织布机，满后上架或存仓",
        "workshop": "搬加工成品与干草捆上架，并从仓库取原料补机",
        "pen_cow": "挤奶优先填奶酪坊，满后上架或存仓",
    }
    tot_staff = tot_hire = tot_wage = 0
    for idx, rl in enumerate(hp["roles"]):
        r = 6 + idx
        mc = rl["max_count"]; fh = rl["first_hire_cost"]; wg = rl["daily_wage"]
        if mc == 3:
            f_hire_str = f"ROUND(D{r}*(1+E{r}+E{r}^2),0)"
            hire_sum = round(fh * (1 + 1.65 + 1.65 ** 2))
        else:
            f_hire_str = f"ROUND(D{r}*(1+E{r}),0)"
            hire_sum = round(fh * (1 + 1.65))
        w_sum = mc * wg
        tot_staff += mc; tot_hire += hire_sum; tot_wage += w_sum
        s3.add_row(r, [
            ("S", f"H0{idx+1}", 5), rl["name"], ("S", mc, 6), ("S", fh, 6), ("S", 1.65, 5),
            (f_hire_str, hire_sum, 6), ("S", rl["speed_base_cost"], 6), ("S", wg, 6),
            (f"C{r}*H{r}", w_sum, 8), (f"ROUND(I{r}*0.5,1)", round(w_sum * 0.5, 1), 6),
            role_desc[rl["id"]]
        ])
    s3.add_row(14, [
        "总计", "-", ("SUM(C6:C13)", tot_staff, 7), ("SUM(D6:D13)", sum(x["first_hire_cost"] for x in hp["roles"]), 7),
        "-", ("SUM(F6:F13)", tot_hire, 7), "-", "-",
        ("SUM(I6:I13)", tot_wage, 8), ("ROUND(SUM(J6:J13),1)", round(tot_wage * 0.5, 1), 8),
        "满编17人日薪 1,907G，满级精简人事每日净省 953.5G"
    ], default_style=7, height=22)

    s3.add_banner(16, "【表B】500钻跨关永久天赋科技树 (每级消耗精确数组)", 11, style=3, height=24)
    s3.add_row(17, [
        "编号", "天赋名称", "单级效果", "等级上限", "Lv.1(钻)", "Lv.2(钻)", "Lv.3(钻)", "Lv.4(钻)", "Lv.5(钻)", "满级总钻", "跨关战术价值"
    ], default_style=4, height=24)
    t_order = [
        ("T01", "speed", "永久移速 +10%/级", "缩短竖屏全图跑图耗时"),
        ("T02", "wage", "全体日薪 -10%/级", "满级每日减免 ~954G 固定支出"),
        ("T03", "shelf", "每架容量 +2件/级", "单架6->12件，6架总容72件防断货"),
        ("T04", "grass", "牧草再生 +15%/级", "满级再生+75%，支撑满编高吞吐"),
    ]
    trees = wd["cross_stage_talents"]["trees"]
    for idx, (code, tk, eff, note) in enumerate(t_order):
        r = 18 + idx
        tr = trees[tk]
        cs = tr["costs"] + [0] * (5 - len(tr["costs"]))
        s3.add_row(r, [
            ("S", code, 5), tr["name"], eff, ("S", tr["max_lv"], 5),
            *[("S", c, 6) for c in cs],
            (f"SUM(E{r}:I{r})", sum(cs), 8), note
        ])
    s3.add_row(22, [
        "合计", "-", "-", ("SUM(D18:D21)", 18, 7),
        ("SUM(E18:E21)", sum(trees[k]["costs"][0] for _, k, _, _ in t_order), 7),
        ("SUM(F18:F21)", sum(trees[k]["costs"][1] for _, k, _, _ in t_order), 7),
        ("SUM(G18:G21)", sum(trees[k]["costs"][2] for _, k, _, _ in t_order), 7),
        ("SUM(H18:H21)", sum(trees[k]["costs"][3] if len(trees[k]["costs"]) > 3 else 0 for _, k, _, _ in t_order), 7),
        ("SUM(I18:I21)", sum(trees[k]["costs"][4] if len(trees[k]["costs"]) > 4 else 0 for _, k, _, _ in t_order), 7),
        ("SUM(J18:J21)", 500, 8), "第1关通关预期点亮 35%–42% (约175–210钻)"
    ], default_style=7, height=22)
    sheets.append(s3)

    # ==================== SHEET 4: 商店日结与冲关动态测算 ====================
    s4 = SheetBuilder("商店日结与冲关动态测算", [14, 12, 12, 14, 15, 15, 14, 15, 15, 22])
    s4.add_banner(1, "暖阳割草牧场 V9.0 — 核心节奏参数与二阶段冲关纯公式推导模型", 10, style=1, height=30)
    s4.add_banner(2, "零手填假数据：下方【表B】所有产能、营业额、工资、每分净利均由跨表公式实时计算", 10, style=2, height=20)

    s4.add_banner(4, "【表A】全局昼夜、通关门槛、采购车与IAA商业化锁定参数", 10, style=3, height=24)
    s4.add_row(5, ["模块", "参数名", "锁定数值", "单位", "规则与工程实现说明", "", "", "", "", ""], default_style=4, height=24)
    params = [
        ("昼夜时长", "单日总长 / 白天 / 夜间", "300 / 270 / 30", "秒 (s)", "06:00-20:00白天(270s)，20:00-06:00夜间(30s，露水再生x1.55)"),
        ("角色移速", "玩家移速 / 雇员基础移速", "300 / 175", "px/s", "进草场总框自动骑乘(离场自动回库)；收银吸金半径 65px"),
        ("二阶段门槛", "完成度 & 最高日营业额", "75% & 18,000", "G/日", "完成度>=75%且历史最高日营业额>=18,000G解锁第2关（实测65%完成度鸡+羊约9,200G，上牛/奶酪后冲线达标）"),
        ("钻石采购车", "★4或35%解锁 / 定向收购", "1.15x金 & 1.5x钻", "钻/车", "每班车自带1-2种定向批量收购单(离站提前预告下班需求)，分批精准装车，完单享1.15x金币+1.5x钻石(停靠45s/冷却35s/日限5车)"),
        ("淘气浣熊", "解锁天数 / 进店概率", "Day 3 / 10%", "概率", "戴眼罩浣熊/小狐狸，3 HP，每次偷3-4件，受击掉1件"),
        ("主激励广告位", "日结x2/离线x2/大巴/双倍钻", "5 / 5 / 4 / 5", "次/现实日", "按微信/抖音服务器自然日0点重置，冷却180-240s；大巴严禁篡改时钟"),
        ("离线收益", "近3日均每分净利 x 4%", "上限 180分/1.5日", "分钟", "需至少完成1天日结；3小时封顶约1.44天净利(看广告翻倍)，仅产金币"),
        ("商店排队容量", "店内客流上限 Lv.1-6", "8->10->12->15->18->22", "人", "收银台旁地坪或收银员面板升级(180/420/900/1800/3200G)；结账实时显示CD进度"),
    ]
    for idx, (m_name, p_name, val, unit, desc) in enumerate(params):
        r = 6 + idx
        s4.add_row(r, [m_name, p_name, ("S", val, 8), ("S", unit, 5), desc, "", "", "", "", ""])
        s4.merges.append(f"E{r}:J{r}")

    s4.add_banner(15, "【表B】二阶段 75% 完成度 + 18,000G 每日营业额 冲关动态推导模型 (产能与门店客流双约束跨表公式)", 10, style=3, height=24)
    s4.add_row(16, [
        "发展阶段", "建设完成度", "草质等级", "鸡/羊/牛(倍率)", "牧场日总产值(G)",
        "门店客流消化上限(G)", "推导日营业额(G)", "雇员实付日薪(G)", "单日净利润(G)", "二阶段通关判定"
    ], default_style=4, height=26)

    # Dual-constraint formula model calibrated against real playtests (Day 11 65% = 9,189G/day):
    # 1) Production value (E): raw + 2->1 craft value * grass price_mult
    # 2) Shop retail demand cap (F): daily_customers * avg_qty_bought * weighted_base_price * grass price_mult
    # 3) Actual Daily Revenue (G) = MIN(E, F)  (surplus E-G goes to warehouse -> wholesale diamond truck!)
    stages = [
        # name, comp, glv, (nc,ns,nw,qlv), proc_r, (cust,qty,w_price_expr,w_price_val), wage_f, wage_v
        ("前期拓荒 (Day 2)", 0.15, 1, (2, 0, 0, 1), 0.00,
         (30, 1.4, "'畜栏加工与定价'!D22", 20.0), "0", 0),
        ("中期鸡+羊 (Day 11实测)", 0.65, 3, (6, 4, 0, 2), 0.35,
         (48, 3.3, "AVERAGE('畜栏加工与定价'!D22:D25)", (20+60+45+136)/4),
         "'雇员薪资与钻石天赋'!H6+'雇员薪资与钻石天赋'!H7+'雇员薪资与钻石天赋'!H8+'雇员薪资与钻石天赋'!H10+'雇员薪资与钻石天赋'!H11+'雇员薪资与钻石天赋'!H12", 75+85+100+118+125+160),
        ("冲关达标 (三线齐开)", 0.78, 4, (6, 5, 4, 2), 0.45,
         (52, 3.6, "AVERAGE('畜栏加工与定价'!D22:D27)", (20+60+45+136+95+280)/6),
         "ROUND(('雇员薪资与钻石天赋'!I14-336)*0.7,0)", round((1907 - 336) * 0.7)),
        ("满配稳态 (全线满级)", 1.00, 5, (8, 7, 7, 4), 0.45,
         (60, 4.0, "AVERAGE('畜栏加工与定价'!D22:D27)", (20+60+45+136+95+280)/6),
         "'雇员薪资与钻石天赋'!J14", round(1907 * 0.5)),
    ]
    for idx, (st_name, comp, glv, (nc, ns, nw, qlv), prc, (cust, qty, wp_f, wp_v), wage_f, wage_v) in enumerate(stages):
        r = 17 + idx
        pm = gs["tiers"][glv - 1]["price_mult"]
        g_row = 13 + glv
        raw_base = (nc * qlv * (270 / 14.5) * 20 + ns * qlv * (270 / 17.5) * 45 + nw * qlv * (270 / 20.5) * 95) * 0.80
        prod_v = round(raw_base * (1 + 0.5 * prc) * pm)
        prod_f = (
            f"ROUND((({nc}*{qlv}*(270/14.5)*'畜栏加工与定价'!D22"
            f"+{ns}*{qlv}*(270/17.5)*'畜栏加工与定价'!D24"
            f"+{nw}*{qlv}*(270/20.5)*'畜栏加工与定价'!D26)*0.8)"
            f"*(1+{0.5*prc:.3g})*'草地与割草机'!E{g_row},0)"
        )
        shop_cap_v = round(cust * qty * wp_v * pm)
        shop_cap_f = f"ROUND({cust}*{qty}*({wp_f})*'草地与割草机'!E{g_row},0)"
        rev_v = min(prod_v, shop_cap_v)
        net_v = rev_v - wage_v
        passed = "✅ 达标解锁第2关" if (comp >= 0.75 and rev_v >= 18000) else "❌ 未达标"
        judge_f = f'IF(AND(B{r}>=0.75,G{r}>=18000),"✅ 达标解锁第2关","❌ 未达标")'
        s4.add_row(r, [
            st_name, ("S", comp, 5), ("S", f"Lv.{glv} (x{pm})", 5),
            ("S", f"{nc}/{ns}/{nw} (x{qlv})", 5),
            (prod_f, prod_v, 6),
            (shop_cap_f, shop_cap_v, 6),
            (f"MIN(E{r},F{r})", rev_v, 8),
            (wage_f, wage_v, 6) if wage_f != "0" else ("S", 0, 6),
            (f"G{r}-H{r}", net_v, 8),
            (judge_f, passed, 8 if "达标" in passed else 5)
        ])
    sheets.append(s4)

    # ==================== SHEET 5: 竖屏9比16空间坐标表 ====================
    s5 = SheetBuilder("竖屏9比16空间坐标表", [18, 22, 16, 16, 18, 30])
    s5.add_banner(1, "暖阳割草牧场 V9.0 — 竖屏 9:16 地图拓扑坐标总表 (1260 x 2240 px = 31.5m x 56m)", 6, style=1, height=30)
    s5.add_banner(2, "换算基准：40 px = 1m (3D世界) | 全部矩形与踩点通过零重叠AABB审计 | 推荐跟随相机可视宽 700px (17.5m)", 6, style=2, height=20)
    s5.add_row(4, ["分区模块", "设施/踩点名称", "定位方式", "X / CX (px)", "Y / CY (px)", "尺寸规格 (W x H) 与说明"], default_style=4, height=24)

    spatial_rows = [
        ("全局画布", "世界边界 (World)", "左上角+宽高", 0, 0, "1260 x 2240 (外安全边距 40px)"),
        ("左侧服务带", "药房领药点", "中心点", 135, 250, "80 x 64 (免费领满2颗药丸)"),
        ("左侧服务带", "牧场兽医招募", "中心点", 135, 365, "80 x 64"),
        ("左侧服务带", "草质升级亭", "中心点", 135, 520, "80 x 64 (Lv.1->Lv.5)"),
        ("左侧服务带", "割草工招募", "中心点", 135, 645, "80 x 64"),
        ("上方畜栏流水线", "奶牛场 (食槽->围栏->奶酪坊)", "流水线Y=175", 287, 175, "食槽(287,175) -> 围栏(330,70,380x210) -> 奶酪坊(790,175)"),
        ("上方畜栏流水线", "绵羊场 (食槽->围栏->织布机)", "流水线Y=415", 287, 415, "食槽(287,415) -> 围栏(330,310,380x210) -> 织布机(790,415)"),
        ("上方畜栏流水线", "蛋鸡场 (食槽->围栏->烘焙坊)", "流水线Y=655", 287, 655, "食槽(287,655) -> 围栏(330,550,380x210) -> 烘焙坊(790,655)"),
        ("中段草场核心区", "草场总外框 (4块2x2)", "左上角+宽高", 60, 820, "810 x 475 (仅进入4块子草场时自动骑乘割草机)"),
        ("中段草场核心区", "草场1(右上初始) / 草场2(右下)", "左上角+宽高", 478, 842, "单块 364 x 200；草场2位于 (478, 1068)"),
        ("中段草场核心区", "草场3(左上) / 草场4(左下)", "左上角+宽高", 84, 842, "单块 364 x 200；草场4位于 (84, 1068)"),
        ("右侧物流纵列", "第2关传送门", "中心点", 1045, 175, "160 x 120 (完成度>=75% 且 最高日营业额>=18,000G 解锁)"),
        ("右侧物流纵列", "工坊技工招募", "中心点", 1045, 365, "90 x 64"),
        ("右侧物流纵列", "牧场大仓库", "左上角+宽高", 890, 480, "310 x 280 (存货点 965,700 / 管理点 1125,700)"),
        ("右侧物流纵列", "割草机工坊", "中心点", 1045, 895, "140 x 80 (刀片/半径/草箱/背包升级)"),
        ("右侧物流纵列", "干草打包机 & 升级点", "中心点", 970, 1075, "机身 88x66；右侧升级点 (1110, 1075)"),
        ("下方直营店与车位", "牧场直营商店", "左上角+宽高", 60, 1355, "800 x 340 (6组货架 + 收银台 735,1495 + 钞票堆 775,1605)"),
        ("下方直营店与车位", "店外南侧功能排", "中心点Y=1760", 150, 1760, "保安(150) / 旅游团大巴广告(330) / 钻石天赋(510) / 收银招募(690)"),
        ("下方直营店与车位", "批发采购车位", "左上角+宽高", 890, 1355, "310 x 470 (装货点 955,1555 / 双倍钻广告 955,1690)"),
        ("底部街道", "门前交通街道", "左上角+宽高", 40, 1890, "1180 x 290 (y>=1880 白天每6s自动吆喝揽客)"),
    ]
    for idx, (zone, name, mode, x, y, spec) in enumerate(spatial_rows):
        s5.add_row(5 + idx, [zone, name, ("S", mode, 5), ("S", x, 6), ("S", y, 6), spec])
    sheets.append(s5)
    return sheets


def write_xlsx(sheets, out_path):
    sst_map, sst_list = {}, []
    sheet_xmls = [sheet_to_xml(s, sst_map, sst_list) for s in sheets]

    sst_items = "".join(f"<si><t xml:space=\"preserve\">{escape(s)}</t></si>" for s in sst_list)
    sst_xml = f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<sst xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" count="{len(sst_list)}" uniqueCount="{len(sst_list)}">{sst_items}</sst>"""

    wb_sheets = "".join(
        f'<sheet name="{escape(s.name)}" sheetId="{i}" r:id="rId{i}"/>'
        for i, s in enumerate(sheets, 1)
    )
    wb_xml = f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"
          xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
  <workbookPr/>
  <sheets>{wb_sheets}</sheets>
  <calcPr calcId="171027" fullCalcOnLoad="1"/>
</workbook>"""

    rels_sheets = "".join(
        f'<Relationship Id="rId{i}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet{i}.xml"/>'
        for i in range(1, len(sheets) + 1)
    )
    wb_rels = f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  {rels_sheets}
  <Relationship Id="rId{len(sheets)+1}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
  <Relationship Id="rId{len(sheets)+2}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/sharedStrings" Target="sharedStrings.xml"/>
</Relationships>"""

    root_rels = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
</Relationships>"""

    ct_sheets = "".join(
        f'<Override PartName="/xl/worksheets/sheet{i}.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>'
        for i in range(1, len(sheets) + 1)
    )
    content_types = f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
  <Default Extension="xml" ContentType="application/xml"/>
  <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
  <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
  <Override PartName="/xl/sharedStrings.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml"/>
  {ct_sheets}
</Types>"""

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with zipfile.ZipFile(out_path, "w", zipfile.ZIP_DEFLATED) as z:
        z.writestr("[Content_Types].xml", content_types)
        z.writestr("_rels/.rels", root_rels)
        z.writestr("xl/workbook.xml", wb_xml)
        z.writestr("xl/_rels/workbook.xml.rels", wb_rels)
        z.writestr("xl/styles.xml", build_styles_xml())
        z.writestr("xl/sharedStrings.xml", sst_xml)
        for i, xml in enumerate(sheet_xmls, 1):
            z.writestr(f"xl/worksheets/sheet{i}.xml", xml)


def main():
    v9 = json.load(open(JSON_PATH, encoding="utf-8"))
    sheets = build_sheets(v9)
    write_xlsx(sheets, OUT_XLSX)
    print("Generated:", OUT_XLSX, "size:", os.path.getsize(OUT_XLSX))


if __name__ == "__main__":
    main()
