#!/usr/bin/env python3
"""Generate Docs/Design/demo(v9.0).html with embedded LOCKED_SSOT economy_v9.json."""
import json, os

HERE = os.path.dirname(os.path.abspath(__file__))
JSON_PATH = os.path.join(HERE, "economy_v9.json")
OUT_HTML = os.path.abspath(os.path.join(HERE, "..", "..", "Docs", "Design", "demo(v9.0).html"))

TEMPLATE = r"""<!DOCTYPE html>
<html lang="zh-CN">
<head>
<meta charset="UTF-8" />
<meta name="viewport" content="width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no" />
<title>暖阳小牧场 Cozy Mow Ranch — V9.0 (竖屏 9:16 · SSOT 锁定版)</title>
<style>
  :root {
    --wood-bg: rgba(45, 31, 18, 0.90);
    --wood-border: #d7a86e;
    --cream: #fff8e7;
    --ink: #3b2716;
  }
  * { box-sizing: border-box; user-select: none; -webkit-user-select: none; }
  html, body {
    margin: 0; padding: 0; width: 100%; height: 100%; overflow: hidden;
    background: #24381d;
    font-family: "Inter", "PingFang SC", "Microsoft YaHei", system-ui, -apple-system, sans-serif;
    color: var(--ink);
  }
  #gameCanvas { display: block; width: 100%; height: 100%; touch-action: none; }

  .hud-top {
    position: fixed; top: 8px; left: 8px; right: 8px;
    display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between;
    gap: 5px; pointer-events: none; z-index: 20;
  }
  .hud-group { display: flex; flex-wrap: wrap; align-items: center; gap: 5px; pointer-events: auto; }
  .pill {
    background: var(--wood-bg); color: var(--cream);
    border: 2px solid var(--wood-border); border-radius: 13px;
    padding: 4px 9px; font-size: 12px; font-weight: 800;
    box-shadow: 0 3px 0 rgba(28,18,10,0.55), 0 5px 12px rgba(0,0,0,0.28);
    display: inline-flex; align-items: center; gap: 4px; white-space: nowrap;
    backdrop-filter: blur(4px);
  }
  .pill.gold { color: #ffe073; border-color: #f4b942; }
  .pill.gem { color: #8be9ff; border-color: #4cc9f0; cursor: pointer; transition: transform 0.1s; }
  .pill.gem:hover { transform: scale(1.04); background: rgba(15, 58, 82, 0.94); }
  .pill.goal { color: #a8f5b8; border-color: #5bc274; }
  .pill.day { color: #ffe999; border-color: #f3c14b; }
  .pill.night { color: #cfe0ff; border-color: #6d89cc; background: rgba(20, 30, 58, 0.92); }
  .pill.buff { color: #ffcf70; border-color: #ff9429; background: rgba(96, 38, 8, 0.92); animation: pulse 1.5s infinite; }
  @keyframes pulse { 0%,100% { transform: scale(1); } 50% { transform: scale(1.04); } }

  .btn-wood {
    background: linear-gradient(180deg, #f9e8c8, #e4c38e);
    color: #422912; border: 2px solid #8c5c2b; border-radius: 11px;
    padding: 4px 8px; font-size: 11.5px; font-weight: 800; cursor: pointer;
    box-shadow: 0 3px 0 #70461d; transition: transform 0.08s;
  }
  .btn-wood:active { transform: translateY(2px); box-shadow: 0 1px 0 #70461d; }
  .btn-wood.cloud { background: linear-gradient(180deg, #dff6ff, #9fdcf5); border-color: #0277bd; color: #014361; box-shadow: 0 3px 0 #01579b; }

  /* Lightweight 20:00 Settlement Banner (Non-blocking!) */
  #settleBanner {
    position: fixed; top: 52px; left: 50%; transform: translateX(-50%);
    background: linear-gradient(180deg, rgba(56, 38, 20, 0.96), rgba(38, 25, 13, 0.96));
    color: #fff6df; border: 2.5px solid #f2bd54; border-radius: 16px;
    padding: 7px 12px; display: none; align-items: center; gap: 8px; flex-wrap: wrap;
    box-shadow: 0 6px 20px rgba(0,0,0,0.42); z-index: 35; max-width: min(94vw, 620px);
    font-size: 12px; font-weight: 800;
  }
  #settleBanner.show { display: flex; }

  /* Left-Top Chapter Quest & Star Progression Card */
  #questCard {
    position: fixed; top: 52px; left: 10px;
    background: rgba(34, 24, 15, 0.93); color: #fff7e2;
    border: 2px solid #d7a86e; border-left: 4px solid #f5b942; border-radius: 13px;
    padding: 7px 10px; font-size: 11.5px; font-weight: 800;
    box-shadow: 0 5px 16px rgba(0,0,0,0.38); z-index: 24;
    display: flex; flex-direction: column; gap: 4px;
    width: 268px; max-width: min(68vw, 290px); cursor: pointer;
    backdrop-filter: blur(4px); transition: transform 0.1s, border-color 0.2s;
  }
  #questCard:hover { transform: translateY(-1px); }
  #questCard.ready {
    background: linear-gradient(180deg, rgba(42, 82, 32, 0.96), rgba(28, 56, 22, 0.96));
    border-color: #9be86b; border-left-color: #ffe066; animation: pulse 1.3s infinite;
  }
  .q-head { display: flex; align-items: center; justify-content: space-between; gap: 5px; font-size: 10.5px; color: #ffe082; }
  .q-body { display: flex; align-items: center; justify-content: space-between; gap: 6px; font-size: 12px; color: #fff9ec; }
  .q-prog-wrap { height: 5px; background: rgba(255,255,255,0.16); border-radius: 99px; overflow: hidden; }
  .q-prog-fill { height: 100%; background: linear-gradient(90deg, #ffb74d, #81c784); transition: width 0.2s; }
  .q-foot { display: flex; align-items: center; justify-content: space-between; font-size: 10px; color: #d8c39e; }
  .q-reward { color: #ffe066; font-weight: 900; }
  .pill.star { color: #ffe57f; border-color: #ffb300; background: rgba(74, 46, 12, 0.92); }

  .inv-bar {
    position: fixed; bottom: 10px; left: 10px;
    display: flex; flex-wrap: wrap; gap: 5px; max-width: min(72vw, 640px);
    background: var(--wood-bg); border: 2px solid var(--wood-border);
    border-radius: 14px; padding: 6px 10px;
    color: var(--cream); font-size: 12px; font-weight: 800;
    box-shadow: 0 4px 0 rgba(28,18,10,0.55); z-index: 20;
  }
  .inv-chip { background: rgba(255,255,255,0.13); border-radius: 8px; padding: 3px 7px; display: inline-flex; align-items: center; gap: 3px; }
  .inv-chip.grass-bin { background: rgba(76, 154, 61, 0.45); border: 1px solid rgba(154, 230, 96, 0.6); }
  .inv-chip.full { background: rgba(224, 72, 54, 0.78); border-color: #ff8a80; }

  .hint-bar {
    position: fixed; bottom: 10px; right: 10px;
    background: var(--wood-bg); border: 1.5px solid rgba(215,168,110,0.55);
    color: #f6e7cc; border-radius: 12px; padding: 6px 10px;
    font-size: 11px; line-height: 1.45; z-index: 18; pointer-events: none; text-align: right;
  }

  #toast {
    position: fixed; top: 96px; left: 50%; transform: translateX(-50%);
    background: rgba(38, 25, 14, 0.95); color: #ffe89e;
    border: 2px solid #f0be52; border-radius: 999px;
    padding: 7px 16px; font-size: 12.5px; font-weight: 800;
    box-shadow: 0 6px 18px rgba(0,0,0,0.35);
    z-index: 75; opacity: 0; pointer-events: none; transition: opacity 0.25s;
    white-space: nowrap; max-width: 94vw; overflow: hidden; text-overflow: ellipsis;
  }
  #toast.show { opacity: 1; }

  .modal-backdrop {
    position: fixed; inset: 0; background: rgba(16, 20, 14, 0.68);
    display: none; align-items: center; justify-content: center;
    z-index: 60; padding: 12px; backdrop-filter: blur(3px);
  }
  .modal-backdrop.open { display: flex; }
  .modal-backdrop.bottom-sheet {
    background: rgba(16, 20, 14, 0.14);
    align-items: flex-end; justify-content: center;
    padding: 0 8px 8px; backdrop-filter: none;
  }
  @keyframes sheetSlideUp { from { transform: translateY(38px); opacity: 0.35; } to { transform: translateY(0); opacity: 1; } }
  .modal-card {
    background: #fff8ea; border: 3px solid #c99450; border-radius: 20px;
    max-width: 480px; width: 100%; max-height: 88vh; overflow-y: auto;
    padding: 16px 18px; box-shadow: 0 8px 0 #8c5c2b, 0 22px 50px rgba(0,0,0,0.45);
    text-align: center;
  }
  .bottom-sheet .modal-card {
    max-width: 520px; max-height: 38vh; padding: 10px 12px 11px;
    border-radius: 18px 18px 14px 14px;
    box-shadow: 0 4px 0 #8c5c2b, 0 -6px 24px rgba(0,0,0,0.28);
    animation: sheetSlideUp 0.18s ease-out;
  }
  .sheet-head {
    display: flex; align-items: center; justify-content: space-between; gap: 8px;
    margin-bottom: 7px; padding-bottom: 5px; border-bottom: 1.5px dashed #dfc292;
  }
  .sheet-head-left { text-align: left; }
  .sheet-head-title { font-size: 14.5px; font-weight: 900; color: var(--ink); }
  .sheet-head-sub { font-size: 11px; color: #7a5c3e; font-weight: 700; }
  .sheet-close {
    background: #eadcc4; color: var(--ink); border: 1.5px solid #bfa47c;
    border-radius: 9px; padding: 3px 9px; font-size: 11.5px; font-weight: 900; cursor: pointer;
  }
  .sheet-grid { display: grid; grid-template-columns: repeat(2, 1fr); gap: 6px; text-align: left; }
  .sheet-grid.cols-3 { grid-template-columns: repeat(3, 1fr); }
  .sheet-grid .row-card { padding: 6px 8px; gap: 6px; border-radius: 10px; }
  .sheet-grid .row-card b { font-size: 12px; }
  .sheet-grid .row-card small { font-size: 10.5px; }
  .sheet-footer-bar {
    display: flex; align-items: center; justify-content: space-between; gap: 6px; flex-wrap: wrap;
    margin-top: 6px; padding: 5px 8px; background: #efe0c2; border: 1.5px solid #d4b686;
    border-radius: 10px; font-size: 11.5px; font-weight: 800; color: #4a3016;
  }
  @media (max-width: 440px) { .sheet-grid { grid-template-columns: 1fr; } .bottom-sheet .modal-card { max-height: 44vh; } }
  .modal-badge {
    display: inline-block; background: #ffe194; color: #854600;
    font-size: 11px; font-weight: 900; padding: 3px 10px; border-radius: 999px; margin-bottom: 5px;
  }
  .modal-title { margin: 4px 0 7px; font-size: 18px; font-weight: 900; color: var(--ink); }
  .modal-desc { margin: 0 0 12px; font-size: 12.5px; color: #69523b; line-height: 1.48; }
  .modal-actions { display: flex; gap: 8px; justify-content: center; flex-wrap: wrap; margin-top: 10px; }
  .btn-primary {
    background: linear-gradient(180deg, #ffb838, #e67e22); color: #fff;
    border: 2px solid #b55b0b; border-radius: 11px; padding: 6px 12px;
    font-size: 12px; font-weight: 900; cursor: pointer; box-shadow: 0 3px 0 #9e4c06;
  }
  .btn-primary:disabled { background: #b5ab99; border-color: #8f8574; box-shadow: none; cursor: not-allowed; }
  .btn-green {
    background: linear-gradient(180deg, #62b849, #448f31); color: #fff;
    border: 2px solid #2e691f; border-radius: 10px; padding: 5px 10px;
    font-size: 11.5px; font-weight: 900; cursor: pointer; box-shadow: 0 3px 0 #235217;
  }
  .btn-gem {
    background: linear-gradient(180deg, #38b6ff, #0077b6); color: #fff;
    border: 2px solid #023e8a; border-radius: 10px; padding: 5px 10px;
    font-size: 11.5px; font-weight: 900; cursor: pointer; box-shadow: 0 3px 0 #023e8a;
  }
  .btn-green:disabled, .btn-gem:disabled { background: #b5ab99; border-color: #8f8574; box-shadow: none; cursor: not-allowed; }
  .btn-secondary {
    background: #eadcc4; color: var(--ink); border: 2px solid #bfa47c;
    border-radius: 10px; padding: 6px 12px; font-size: 12px; font-weight: 800; cursor: pointer;
    box-shadow: 0 3px 0 #9e825b;
  }

  .list-box { display: flex; flex-direction: column; gap: 7px; text-align: left; margin-bottom: 10px; }
  .row-card {
    display: flex; align-items: center; justify-content: space-between; gap: 8px;
    background: #f3e6cc; border: 1.5px solid #d4b686; border-radius: 12px; padding: 7px 10px; font-size: 12.5px;
  }
  .row-card b { display: block; font-size: 13px; color: var(--ink); }
  .row-card small { color: #6e553b; font-size: 11px; }

  .cloud-textarea {
    width: 100%; height: 64px; border: 2px solid #c9a673; border-radius: 10px;
    background: #fffdf7; color: #3b2716; font-family: monospace; font-size: 11px;
    padding: 7px; resize: none; user-select: text; -webkit-user-select: text;
  }

  .report-sec {
    background: #f6ebd5; border: 1.5px solid #d9bc8c; border-radius: 12px;
    padding: 8px 11px; text-align: left; margin-bottom: 8px; font-size: 12.5px;
  }
  .report-sec h4 { margin: 0 0 5px; font-size: 12.5px; color: #7a4b14; }
  .report-grid { display: flex; flex-wrap: wrap; gap: 5px; }
  .report-tag { background: #fff9ec; border: 1px solid #d4b482; border-radius: 8px; padding: 2px 7px; font-size: 11.5px; font-weight: 700; }
  .report-line { display: flex; justify-content: space-between; padding: 2px 0; font-weight: 700; }
  .pos { color: #2b7a24; } .neg { color: #c43d31; } .gemtxt { color: #0077b6; }

  /* 9:16 Portrait Minimap */
  #minimap {
    position: fixed; top: 54px; right: 10px; width: 99px; height: 176px;
    border: 2.5px solid var(--wood-border); border-radius: 12px;
    background: rgba(24, 34, 24, 0.9); z-index: 19; box-shadow: 0 4px 0 rgba(28,18,10,0.5);
  }

  /* Right-Side Sudden Event Alert Feed (below Minimap) */
  #eventFeed {
    position: fixed; top: 240px; right: 10px; width: 224px; max-width: 58vw;
    display: flex; flex-direction: column; gap: 6px; z-index: 32; pointer-events: none;
  }
  @keyframes alertSlideIn { from { transform: translateX(32px); opacity: 0; } to { transform: translateX(0); opacity: 1; } }
  .event-card {
    pointer-events: auto; cursor: pointer;
    background: rgba(34, 23, 14, 0.93); color: #fff7e2;
    border: 1.5px solid rgba(215, 168, 110, 0.55); border-left: 4px solid #ffb300;
    border-radius: 10px; padding: 6px 8px 7px;
    box-shadow: 0 4px 14px rgba(0,0,0,0.38);
    animation: alertSlideIn 0.2s ease-out;
    backdrop-filter: blur(4px); transition: transform 0.1s;
  }
  .event-card:hover { transform: translateX(-2px); }
  .event-card.danger { border-left-color: #ff5252; background: rgba(58, 18, 18, 0.94); border-color: rgba(255, 120, 120, 0.55); }
  .event-card.warn   { border-left-color: #ffb300; }
  .event-card.info   { border-left-color: #4fc3f7; }
  .event-head { display: flex; align-items: center; justify-content: space-between; gap: 4px; font-size: 11.5px; font-weight: 900; }
  .event-title { display: inline-flex; align-items: center; gap: 4px; color: #ffe89e; }
  .event-card.danger .event-title { color: #ffab91; }
  .event-card.info .event-title { color: #9ee8ff; }
  .event-cnt { background: rgba(255,255,255,0.18); color: #fff; border-radius: 6px; padding: 0 4px; font-size: 10px; }
  .event-dir { font-size: 10px; color: #d8c3a0; font-weight: 800; white-space: nowrap; }
  .event-desc { font-size: 10.5px; color: #f2e2c6; margin-top: 2px; line-height: 1.32; font-weight: 700; }
  .event-close { background: transparent; border: none; color: #c7b190; font-size: 11px; font-weight: 900; cursor: pointer; padding: 0 2px; }
  .event-bar { height: 2.5px; background: rgba(255,255,255,0.16); border-radius: 2px; margin-top: 4px; overflow: hidden; }
  .event-bar-fill { height: 100%; background: #ffb300; transition: width 0.25s linear; }
  .event-card.danger .event-bar-fill { background: #ff5252; }
  .event-card.info .event-bar-fill { background: #4fc3f7; }

  @media (max-width: 760px) {
    #minimap { width: 78px; height: 138px; top: 94px; }
    #eventFeed { top: 240px; width: 196px; }
    .hint-bar { display: none; }
  }
</style>
</head>
<body>
<canvas id="gameCanvas"></canvas>
<canvas id="minimap" width="99" height="176"></canvas>

<div class="hud-top">
  <div class="hud-group">
    <div class="pill day" id="hudClock">☀️ 第1天 · 08:00</div>
    <div class="pill gold">🪙 <span id="hudGold">60</span>G</div>
    <div class="pill gem" id="hudGemBtn" title="点击打开500钻跨关天赋">💎 <span id="hudDiamonds">0</span> 天赋</div>
    <div class="pill star" id="hudStar" title="完成章节任务提升牧场星级，解锁新客流与特权">⭐ ★1 萌芽小院</div>
    <div class="pill goal" id="hudGoal">🏆 完成 0%/75% · 日营 0/18000G (最高0G)</div>
    <div class="pill">🌿 <span id="hudGrassLv">Lv.1</span></div>
    <div class="pill">👥 <span id="hudCust">0</span></div>
    <div id="hudBuffs" class="hud-group"></div>
  </div>
  <div class="hud-group">
    <button class="btn-wood cloud" id="btnCloudSave">💾 存档</button>
    <button class="btn-wood" id="btnToggleDay">🕗 跳20点</button>
    <button class="btn-wood" id="btnZoom">🔍 视野</button>
    <button class="btn-wood" id="btnMute">🔊 音效</button>
    <button class="btn-wood" id="btnTestGold">+1000G</button>
    <button class="btn-wood" id="btnTestGem">+20💎</button>
    <button class="btn-wood" id="btnTestOffline">🌙 测离线</button>
    <button class="btn-wood" id="btnReset">↺ 重置</button>
  </div>
</div>

<div id="questCard">
  <div class="q-head">
    <span id="qChapter">⭐ 第1章 · 萌芽小院 (1/4)</span>
    <button class="btn-secondary" id="btnSkipGuide" style="padding:1px 6px;font-size:10px;box-shadow:none;" title="跳过阶段锁定，全图踩圈直接开放">⚡全开</button>
  </div>
  <div class="q-body"><span id="qText">走进草场1割满 8 份鲜草</span><span id="qCount" style="color:#ffe082;">0/8</span></div>
  <div class="q-prog-wrap"><div class="q-prog-fill" id="qBar" style="width:0%"></div></div>
  <div class="q-foot"><span id="qHint">📍 点击定位目标</span><span class="q-reward" id="qReward">🎁 +50G</span></div>
</div>

<div id="settleBanner">
  <span id="sbText">📜 第1天日结：净利 +0G</span>
  <button class="btn-primary" id="sbDoubleBtn">🎬 净利×2 领 +0G</button>
  <button class="btn-secondary" id="sbDetailBtn" style="padding:4px 8px;font-size:11px;">📊 详情</button>
  <button class="btn-secondary" id="sbCloseBtn" style="padding:4px 7px;font-size:11px;">✕</button>
</div>

<div class="inv-bar" id="invBar"></div>

<div class="hint-bar">
  V9.0 竖屏 9:16 锁定版 · 75%成熟可割 · 对位最多3刀封顶 · 手割享高产<br/>
  2原料→1成品(+65%/级) · 35%解锁采购车(日限5车) · 戴眼罩淘气浣熊 Day3 出没<br/>
  通关门槛：完成度 ≥75% 且 最高日营业额 ≥18,000G（点击右侧突发事件可定位）
</div>

<div id="eventFeed"></div>
<div id="toast"></div>

<!-- Save Modal -->
<div class="modal-backdrop" id="saveModal">
  <div class="modal-card">
    <div class="modal-badge">☁️ V9.0 自动存档 + 3测试槽位 + 云同步</div>
    <h3 class="modal-title">牧场云存档管理</h3>
    <p class="modal-desc" id="saveStatusDesc">每 5 秒自动保存，离开 ≥2 分钟回来自动触发离线收益。</p>
    <div class="list-box" id="saveSlotsList"></div>
    <div class="report-sec">
      <h4>🔗 跨设备云存档码</h4>
      <textarea class="cloud-textarea" id="cloudCodeInput" placeholder="点击「生成并复制」获取存档码，或粘贴存档码后点「导入」..."></textarea>
      <div class="modal-actions" style="margin-top:8px;">
        <button class="btn-gem" id="btnCopyCloud">📋 生成并复制</button>
        <button class="btn-green" id="btnImportCloud">☁️ 导入存档码</button>
        <button class="btn-secondary" id="btnExportFile">⬇️ 导出 .json</button>
        <button class="btn-secondary" id="btnImportFile">⬆️ 导入 .json</button>
        <input type="file" id="saveFileInput" accept=".json,application/json" style="display:none;" />
      </div>
    </div>
    <div class="modal-actions">
      <button class="btn-primary" id="btnManualSaveNow">💾 立即保存</button>
      <button class="btn-secondary" id="saveCloseBtn">返回牧场</button>
    </div>
  </div>
</div>

<!-- Rewarded Ad Modal -->
<div class="modal-backdrop" id="adModal">
  <div class="modal-card">
    <div class="modal-badge" id="adBadge">🎬 激励视频商业化位 (服务器自然日限额)</div>
    <h3 class="modal-title" id="adTitle">广告增益</h3>
    <p class="modal-desc" id="adDesc"></p>
    <div class="modal-actions">
      <button class="btn-primary" id="adConfirmBtn">📺 观看广告免费领取</button>
      <button class="btn-secondary" id="adCancelBtn">暂不需要</button>
    </div>
  </div>
</div>

<!-- Offline Earnings Modal -->
<div class="modal-backdrop" id="offlineModal">
  <div class="modal-card">
    <div class="modal-badge">🌙 欢迎回到暖阳小牧场</div>
    <h3 class="modal-title">牧场离线经营收益</h3>
    <p class="modal-desc" id="offlineDesc"></p>
    <div class="modal-actions">
      <button class="btn-primary" id="offlineDoubleBtn">🎬 看广告双倍领取</button>
      <button class="btn-green" id="offlineClaimBtn">直接领取</button>
    </div>
  </div>
</div>

<!-- Mower Bench Bottom Sheet -->
<div class="modal-backdrop bottom-sheet" id="benchModal">
  <div class="modal-card">
    <div class="sheet-head">
      <div class="sheet-head-left">
        <div class="sheet-head-title" id="benchTitle">🚜 收割机改装车库 · T1 迷你单刀红车</div>
        <div class="sheet-head-sub" id="benchSub">升级刀片与半径自动进化车型外观、多刀盘与车速</div>
      </div>
      <button class="sheet-close" id="benchCloseBtn">✕ 关闭</button>
    </div>
    <div class="sheet-grid" id="benchList"></div>
  </div>
</div>

<!-- Pen Animal Upgrade Bottom Sheet (No Machines Here!) -->
<div class="modal-backdrop bottom-sheet" id="penModal">
  <div class="modal-card">
    <div class="sheet-head">
      <div class="sheet-head-left">
        <div class="sheet-head-title" id="pmTitle">🐔 蛋鸡场升级</div>
        <div class="sheet-head-sub" id="pmDesc">升产量不加耗草 · 加工机请在右侧地面踩圈解锁</div>
      </div>
      <button class="sheet-close" id="pmCloseBtn">✕ 关闭</button>
    </div>
    <div class="sheet-grid cols-3" id="pmList"></div>
    <div class="sheet-footer-bar" id="pmHelperBar"></div>
  </div>
</div>

<!-- Warehouse Bottom Sheet -->
<div class="modal-backdrop bottom-sheet" id="warehouseModal">
  <div class="modal-card">
    <div class="sheet-head">
      <div class="sheet-head-left">
        <div class="sheet-head-title" id="whTitle">🏚️ 牧场仓库 (0/120)</div>
        <div class="sheet-head-sub">余货可取出交给下方批发采购车换 💎</div>
      </div>
      <div style="display:flex;gap:5px;align-items:center;">
        <button class="btn-primary" id="whDepositAllBtn" style="padding:4px 8px;font-size:11px;">📥 存包</button>
        <button class="btn-green" id="whUpgradeCapBtn" style="padding:4px 8px;font-size:11px;">📦 扩容</button>
        <button class="sheet-close" id="whCloseBtn">✕</button>
      </div>
    </div>
    <div class="sheet-grid" id="whList"></div>
  </div>
</div>

<!-- Helper Bottom Sheet -->
<div class="modal-backdrop bottom-sheet" id="helperModal">
  <div class="modal-card">
    <div class="sheet-head">
      <div class="sheet-head-left">
        <div class="sheet-head-title" id="hmTitle">👷 雇员管理</div>
        <div class="sheet-head-sub" id="hmDesc">08:00–20:00 在岗</div>
      </div>
      <button class="sheet-close" id="hmCloseBtn">✕ 关闭</button>
    </div>
    <div class="sheet-grid" id="hmList"></div>
  </div>
</div>

<!-- Diamond Talents Bottom Sheet -->
<div class="modal-backdrop bottom-sheet" id="talentModal">
  <div class="modal-card">
    <div class="sheet-head">
      <div class="sheet-head-left">
        <div class="sheet-head-title" id="tlTitle">💎 永久天赋 · 0 💎</div>
        <div class="sheet-head-sub">500钻跨关科技树 · 永久生效</div>
      </div>
      <button class="sheet-close" id="tlCloseBtn">✕ 关闭</button>
    </div>
    <div class="sheet-grid" id="tlList"></div>
  </div>
</div>

<!-- Optional Settlement Detail Modal -->
<div class="modal-backdrop" id="dayEndModal">
  <div class="modal-card">
    <div class="modal-badge" id="deBadge">📜 20:00 营业日结明细</div>
    <h3 class="modal-title">当日收支与二阶段冲关进度</h3>
    <div id="deBody"></div>
    <div class="modal-actions">
      <button class="btn-secondary" id="deCloseBtn">关闭明细</button>
    </div>
  </div>
</div>

<script>
(() => {
  'use strict';

  // =========================================================================
  // 0. EMBEDDED LOCKED_SSOT (economy_v9.json — Single Source of Truth)
  // =========================================================================
  const SSOT = __SSOT_JSON__;

  const TP = SSOT.time_and_progression;
  const GS = SSOT.grass_system;
  const MB = SSOT.mower_bench;
  const PS = SSOT.pens;
  const PP = SSOT.processing_and_pricing;
  const HP = SSOT.helpers;
  const SE = SSOT.shop_and_events;
  const WD = SSOT.wholesale_and_diamonds;
  const MO = SSOT.monetization_and_offline;
  const MP = SSOT.map_layout_portrait_9_16;

  const WORLD_W = MP.world.w; // 1260
  const WORLD_H = MP.world.h; // 2240
  const NORTH_EXT = MP.world.north_scenic_mountain_ext_px || 320;
  const DAY_PART_LEN = TP.day_sec; // 270
  const NIGHT_PART_LEN = TP.night_sec; // 30
  const DAY_LENGTH = TP.day_total_sec; // 300
  const PAD_HOLD_DURATION = TP.confirm_rings.build_or_upgrade_sec; // 1.15
  const DROP_HOLD_DURATION = TP.confirm_rings.machine_or_baler_feed_sec; // 0.95
  const SHOUT_RANGE = SE.street_shout.radius_px; // 190
  const CASH_MAGNET_R = TP.cash_magnet_radius_px; // 65
  const STAGE2_MIN_COMP = Math.round(TP.stage2_gate.min_completion_ratio * 100); // 75
  const STAGE2_MIN_DAILY_REV = TP.stage2_gate.min_daily_revenue || 18000; // 18,000 G/day

  const SAVE_KEY_AUTO = 'cozy_mow_ranch_autosave_v9';
  const SAVE_KEY_SLOT = (n) => `cozy_mow_ranch_slot_${n}_v9`;
  const SAVE_KEY_ADS  = 'cozy_mow_ranch_realday_ads_v9';

  const GRASS_FRAME = MP.grass_field_frame;
  const GRASS_PLOTS = GS.plots.map((p, idx) => ({
    id: idx, code: p.id, name: p.name, x: p.x, y: p.y, w: p.w, h: p.h,
    cost: p.unlock_cost, unlocked: p.unlock_cost === 0
  }));

  const VISUAL_GRASS_STYLE = [
    { icon: '🌿', light: '#9ae660', mid: '#68bd44', dark: '#42872b', accent: null },
    { icon: '🍀', light: '#6be088', mid: '#3ca85a', dark: '#24753a', accent: '#d6ffe0' },
    { icon: '🪻', light: '#b39cf2', mid: '#8064cc', dark: '#543d96', accent: '#f5dcff' },
    { icon: '🌾', light: '#ffd466', mid: '#d9a429', dark: '#9e7016', accent: '#fff6c7' },
    { icon: '✨', light: '#7cf0fc', mid: '#3db8c9', dark: '#237c8a', accent: '#ffffff' }
  ];
  const GRASS_QUALITIES = GS.tiers.map((t, i) => ({
    lv: t.lv, name: t.name, hp: t.hp, yield: t.player_yield, valMult: t.price_mult,
    regrow: t.regrow_day_sec, cost: t.upgrade_cost, ...VISUAL_GRASS_STYLE[i]
  }));

  const PEN_META = {
    cow:     { icon: '🐄', prodIcon: '🥛', prodName: '鲜奶', machKey: 'cheese_maker', harvestType: 'milk' },
    sheep:   { icon: '🐑', prodIcon: '🧶', prodName: '羊毛', machKey: 'loom',         harvestType: 'shear' },
    chicken: { icon: '🐔', prodIcon: '🥚', prodName: '鸡蛋', machKey: 'bakery',       harvestType: 'egg' }
  };
  const PEN_CONFIGS = ['cow', 'sheep', 'chicken'].map(k => {
    const it = PS.items[k], pipe = MP.pen_pipelines[k], m = PEN_META[k];
    return {
      key: k, name: it.name, animalIcon: m.icon, prodKey: it.raw_product, prodIcon: m.prodIcon, prodName: m.prodName,
      machineKey: m.machKey, unlockCost: it.unlock_cost, unlocked: it.unlock_cost === 0,
      footprint: pipe.pen_max_rect, troughPos: pipe.trough, troughPad: pipe.trough_upgrade_pad || { cx: 218, cy: pipe.trough.cy }, managePad: pipe.manage_pad,
      sizes: PS.dynamic_pen_sizes_px.map((sz, i) => ({ w: sz.w, h: sz.h, cap: it.animal_caps[i] })),
      expandCosts: it.expand_costs.slice(1), animalBaseCost: it.buy_base_cost, animalCostMult: it.buy_cost_mult,
      troughCosts: it.trough_upgrade_costs.slice(1), troughCaps: it.trough_caps,
      qtyCosts: it.qty_upgrade_costs.slice(1), grassPerMeal: it.grass_per_eat, prodCD: it.prod_cd_sec,
      harvestType: m.harvestType, eggCaps: it.floor_egg_caps || null
    };
  });

  const RL = MP.right_logistics_column;
  const LS = MP.left_service_strip;
  const BALER_POS = RL.hay_baler;
  const BALER_UPG_POS = RL.hay_baler_upgrade;
  const BALER_PILE_POS = { x: BALER_POS.cx - 60, y: BALER_POS.cy + 14 };
  const HB_CFG = PP.machines.hay_baler;
  const BALER_LEVELS = [0, 1, 2].map(i => ({
    lv: i + 1, hopperCap: HB_CFG.hopper_caps[i], outCap: HB_CFG.output_caps[i],
    baseCD: HB_CFG.process_sec_by_lv[i], cost: HB_CFG.upgrade_costs[i]
  }));

  const MACH_ICONS = {
    cheese_maker: { icon: '🧀', outIcon: '🧀', outName: '奶酪', pipe: 'cow' },
    loom:         { icon: '🧵', outIcon: '🧥', outName: '毛衣', pipe: 'sheep' },
    bakery:       { icon: '🥐', outIcon: '🍰', outName: '蛋糕', pipe: 'chicken' }
  };
  const MACHINE_CONFIGS = ['cheese_maker', 'loom', 'bakery'].map(k => {
    const mc = PP.machines[k], mi = MACH_ICONS[k], pipe = MP.pen_pipelines[mi.pipe], pos = pipe.processor;
    return {
      key: k, penKey: mi.pipe, name: mc.name, icon: mi.icon, inKey: mc.input_item, inQty: mc.input_qty,
      outKey: mc.output_item, outIcon: mi.outIcon, outName: mi.outName,
      cx: pos.cx, cy: pos.cy, upgPad: pipe.processor_upgrade_pad || { cx: pos.cx, cy: pos.cy - 68 },
      outPilePos: { x: pos.cx + 58, y: pos.cy + 14 },
      unlockCost: mc.build_and_upgrade_costs[0],
      upgCosts: mc.build_and_upgrade_costs.slice(1), baseCD: mc.base_process_sec,
      hopperCaps: mc.hopper_caps, outCap: mc.output_cap
    };
  });

  const WAREHOUSE_RECT = RL.warehouse;
  const WH_DEPOSIT_POS = { x: RL.warehouse.deposit_pad.cx, y: RL.warehouse.deposit_pad.cy };
  const WH_MANAGE_POS  = { x: RL.warehouse.manage_pad.cx,  y: RL.warehouse.manage_pad.cy };

  const SHOP_RECT = MP.shop.bounds;
  const SHELF_SLOTS = MP.shop.shelves.map((s, i) => ({
    id: i, cx: s.cx, cy: s.cy, cost: SE.shelves_unlock_costs[i], unlocked: SE.shelves_unlock_costs[i] === 0
  }));
  const CASHIER_POS = { x: MP.shop.cashier_counter.cx, y: MP.shop.cashier_counter.cy };
  const CASH_STACK_POS = { x: MP.shop.cash_stack.cx, y: MP.shop.cash_stack.cy };
  const SHOP_CAP_PAD_POS = MP.shop.capacity_upgrade_pad || { cx: 815, cy: 1425 };

  const SOUTH_PADS = MP.shop.south_pads;
  const SECURITY_HELPER_POS = { x: SOUTH_PADS.security_hire.cx, y: SOUTH_PADS.security_hire.cy };
  const CASHIER_HELPER_POS  = { x: SOUTH_PADS.cashier_hire.cx,  y: SOUTH_PADS.cashier_hire.cy };
  const TALENT_PAD_POS      = { x: SOUTH_PADS.diamond_talent.cx, y: SOUTH_PADS.diamond_talent.cy };

  const TRUCK_RECT = MP.wholesale_truck_bay.bounds;
  const TRUCK_PARK = MP.wholesale_truck_bay.truck_park_rect;
  const TRUCK_DROP_POS = { x: MP.wholesale_truck_bay.load_pad.cx, y: MP.wholesale_truck_bay.load_pad.cy };

  const PAVILION_POS = { x: LS.grass_pavilion.cx, y: LS.grass_pavilion.cy };
  const MOWER_HELPER_POS = { x: LS.mower_hire.cx, y: LS.mower_hire.cy };
  const PHARMACY_POS = { x: LS.pharmacy.cx, y: LS.pharmacy.cy };
  const VET_HELPER_POS = { x: LS.vet_hire.cx, y: LS.vet_hire.cy };
  const BENCH_POS = { x: RL.mower_bench.cx, y: RL.mower_bench.cy };
  const WORKSHOP_HELPER_POS = { x: RL.workshop_hire.cx, y: RL.workshop_hire.cy };
  const STAGE2_GATE_POS = { x: RL.stage2_gate.cx, y: RL.stage2_gate.cy };

  const RANCH_STARS = TP.ranch_stars || [
    { star: 1, name: '萌芽小院', perk: '起步畜牧与步行客流', shelf_bonus: 0, cust_cd_mult: 1.0, truck_gem_mult: 1.0 },
    { star: 2, name: '暖阳鸡蛋铺', perk: '解锁单车客流，来店提速 10%', shelf_bonus: 0, cust_cd_mult: 0.90, truck_gem_mult: 1.0 },
    { star: 3, name: '繁忙直营店', perk: '解锁三轮车客流(3客)，货架容量 +1', shelf_bonus: 1, cust_cd_mult: 0.85, truck_gem_mult: 1.0 },
    { star: 4, name: '绵羊织布庄', perk: '解锁小汽车客流(4客)，开放批量收购车', shelf_bonus: 1, cust_cd_mult: 0.80, truck_gem_mult: 1.0 },
    { star: 5, name: '黄金奶酪庄园', perk: '收购车钻石 +20%，货架容量再 +1', shelf_bonus: 2, cust_cd_mult: 0.75, truck_gem_mult: 1.20 }
  ];

  // 6-Chapter Progressive Milestone Quest Chain (20 bite-sized tasks)
  const CHAPTER_TASKS = [
    // Chapter 1: ★1 萌芽小院 (4 tasks)
    { id: 'c1_mow', ch: 1, step: '1/4', chName: '牧场开张', text: '走进草场1割满 8 份鲜草', gold: 50, gem: 0,
      prog: () => [Math.min(8, Math.max(state.player.grass, state.lifetimeMowed)), 8],
      target: () => ({ x: 660, y: 942 }) },
    { id: 'c1_egg', ch: 1, step: '2/4', chName: '牧场开张', text: '喂蛋鸡并拾取 2 颗鸡蛋', gold: 60, gem: 0,
      prog: () => { const tot = state.player.bag.egg + state.lifetimeSold.egg + state.shelves.reduce((a,s)=>a+s.items.filter(k=>k==='egg').length,0); return [Math.min(2, tot), 2]; },
      target: () => { const ch = state.pens.find(p => p.key === 'chicken'); return ch.groundEggs.length ? { x: ch.groundEggs[0].x, y: ch.groundEggs[0].y } : { x: ch.troughPos.cx, y: ch.troughPos.cy }; } },
    { id: 'c1_sell', ch: 1, step: '3/4', chName: '牧场开张', text: '上架鸡蛋并在收银台赚取首笔营收', gold: 90, gem: 0,
      prog: () => [state.bestDailyRevenue > 0 || state.daily.revenue > 0 ? 1 : 0, 1],
      target: () => state.player.bag.egg > 0 ? { x: state.shelves[0].cx, y: state.shelves[0].cy } : { x: CASHIER_POS.x, y: CASHIER_POS.y } },
    { id: 'c1_chick3', ch: 1, step: '4/4', chName: '牧场开张', text: '蛋鸡养到 3 只并开启 2 号货架', gold: 140, gem: 0, promoteStar: 2,
      prog: () => { const ch = state.pens.find(p => p.key === 'chicken'); return [(ch.animals.length >= 3 ? 1 : 0) + (state.shelves[1].unlocked ? 1 : 0), 2]; },
      target: () => { const ch = state.pens.find(p => p.key === 'chicken'); return ch.animals.length < 3 ? { x: ch.managePad.cx, y: ch.managePad.cy } : { x: state.shelves[1].cx, y: state.shelves[1].cy }; } },

    // Chapter 2: ★2 暖阳鸡蛋铺 (4 tasks)
    { id: 'c2_bakery', ch: 2, step: '1/4', chName: '烘焙起步', text: '在蛋鸡场右侧踩圈建造烘焙坊', gold: 120, gem: 0,
      prog: () => [state.machines.find(m => m.key === 'bakery').unlocked ? 1 : 0, 1],
      target: () => ({ x: 790, y: 655 }) },
    { id: 'c2_cake', ch: 2, step: '2/4', chName: '烘焙起步', text: '制作并售出 4 个蛋糕', gold: 180, gem: 0,
      prog: () => [Math.min(4, state.lifetimeSold.cake), 4],
      target: () => ({ x: 790, y: 655 }) },
    { id: 'c2_plot2', ch: 2, step: '3/4', chName: '烘焙起步', text: '解锁草场 2 扩大鲜草供应', gold: 160, gem: 0,
      prog: () => [state.plots[1].unlocked ? 1 : 0, 1],
      target: () => ({ x: state.plots[1].x + state.plots[1].w / 2, y: state.plots[1].y + state.plots[1].h / 2 }) },
    { id: 'c2_mower2', ch: 2, step: '4/4', chName: '烘焙起步', text: '在车库将收割机进化至 T2', gold: 240, gem: 1, promoteStar: 3,
      prog: () => [Math.min(2, getMowerTier()), 2],
      target: () => ({ x: BENCH_POS.x, y: BENCH_POS.y + 44 }) },

    // Chapter 3: ★3 繁忙直营店 (4 tasks)
    { id: 'c3_cashier', ch: 3, step: '1/4', chName: '雇员减负', text: '雇佣 1 名收银员自动收银', gold: 200, gem: 0,
      prog: () => [Math.min(1, state.helperGroups.cashier.count), 1],
      target: () => ({ x: CASHIER_HELPER_POS.x, y: CASHIER_HELPER_POS.y }) },
    { id: 'c3_mower_h', ch: 3, step: '2/4', chName: '雇员减负', text: '雇佣 1 名割草工自动割草喂槽', gold: 220, gem: 0,
      prog: () => [Math.min(1, state.helperGroups.mower.count), 1],
      target: () => ({ x: MOWER_HELPER_POS.x, y: MOWER_HELPER_POS.y }) },
    { id: 'c3_shopcap', ch: 3, step: '3/4', chName: '雇员减负', text: '商店排队容量扩容至 10 人', gold: 260, gem: 0,
      prog: () => [state.shopCapLv >= 2 ? 1 : 0, 1],
      target: () => ({ x: SHOP_CAP_PAD_POS.cx, y: SHOP_CAP_PAD_POS.cy }) },
    { id: 'c3_rev3k', ch: 3, step: '4/4', chName: '雇员减负', text: '最高日营业额突破 3,000 G', gold: 350, gem: 3, promoteStar: 4,
      prog: () => [Math.min(3000, state.bestDailyRevenue), 3000],
      target: () => ({ x: SHOP_ENTRANCE_X, y: ROAD_RECT.y + 20 }) },

    // Chapter 4: ★4 绵羊织布庄 (4 tasks)
    { id: 'c4_sheep', ch: 4, step: '1/4', chName: '绵羊织布', text: '解锁绵羊场拓展中阶产线', gold: 300, gem: 0,
      prog: () => [state.pens.find(p => p.key === 'sheep').unlocked ? 1 : 0, 1],
      target: () => ({ x: 520, y: 415 }) },
    { id: 'c4_loom', ch: 4, step: '2/4', chName: '绵羊织布', text: '地面踩圈建造织布机', gold: 350, gem: 0,
      prog: () => [state.machines.find(m => m.key === 'loom').unlocked ? 1 : 0, 1],
      target: () => ({ x: 790, y: 415 }) },
    { id: 'c4_grass3', ch: 4, step: '3/4', chName: '绵羊织布', text: '草质升级亭升至 Lv.3 紫花苜蓿', gold: 400, gem: 2,
      prog: () => [Math.min(3, state.grassLv), 3],
      target: () => ({ x: PAVILION_POS.x, y: PAVILION_POS.y }) },
    { id: 'c4_truck', ch: 4, step: '4/4', chName: '绵羊织布', text: '完成 1 笔批发采购车定向收购单', gold: 500, gem: 5, promoteStar: 5,
      prog: () => [Math.min(1, state.lifetimeTruckOrders), 1],
      target: () => ({ x: TRUCK_DROP_POS.x, y: TRUCK_DROP_POS.y }) },

    // Chapter 5: ★5 黄金奶酪庄园 (3 tasks)
    { id: 'c5_cow', ch: 5, step: '1/3', chName: '奶牛冲刺', text: '解锁奶牛场并建造奶酪坊', gold: 600, gem: 4,
      prog: () => [(state.pens.find(p => p.key === 'cow').unlocked ? 1 : 0) + (state.machines.find(m => m.key === 'cheese_maker').unlocked ? 1 : 0), 2],
      target: () => state.pens.find(p => p.key === 'cow').unlocked ? { x: 790, y: 175 } : { x: 520, y: 175 } },
    { id: 'c5_staff', ch: 5, step: '2/3', chName: '奶牛冲刺', text: '雇佣牧场兽医与保洁保安各 1 人', gold: 600, gem: 5,
      prog: () => [(state.helperGroups.vet.count >= 1 ? 1 : 0) + (state.helperGroups.security.count >= 1 ? 1 : 0), 2],
      target: () => state.helperGroups.vet.count < 1 ? { x: VET_HELPER_POS.x, y: VET_HELPER_POS.y } : { x: SECURITY_HELPER_POS.x, y: SECURITY_HELPER_POS.y } },
    { id: 'c5_shop15', ch: 5, step: '3/3', chName: '奶牛冲刺', text: '商店排队容量扩容至 15 人 (Lv.4)', gold: 800, gem: 6,
      prog: () => [Math.min(4, state.shopCapLv), 4],
      target: () => ({ x: SHOP_CAP_PAD_POS.cx, y: SHOP_CAP_PAD_POS.cy }) },

    // Chapter 6: 🌻 决战第 2 关 (1 final gate)
    { id: 'c6_stage2', ch: 6, step: '终章', chName: '决战风车花田', text: '完成度 ≥75% 且 最高日营 ≥18,000G', gold: 2000, gem: 15,
      prog: () => [state.stage2Unlocked ? 1 : 0, 1],
      target: () => ({ x: STAGE2_GATE_POS.x, y: STAGE2_GATE_POS.y }) }
  ];

  const ROAD_RECT = MP.street.bounds;
  const SHOP_ENTRANCE_X = 460;

  const PRODUCT_ICONS = {
    hay_bale: '🌾', egg: '🥚', cake: '🍰', wool: '🧶', sweater: '🧥', milk: '🥛', cheese: '🧀'
  };
  const PRODUCTS = {};
  for (const k in PP.products) {
    PRODUCTS[k] = { name: PP.products[k].name, icon: PRODUCT_ICONS[k], price: PP.products[k].base_price };
  }

  const TREES_CFG = WD.cross_stage_talents.trees;
  const DIAMOND_TALENTS = [
    { key: 'speed', name: '⚡ ' + TREES_CFG.speed.name, desc: '主角与骑乘移速永久 +10%/级', maxLv: TREES_CFG.speed.max_lv, costs: TREES_CFG.speed.costs },
    { key: 'wage',  name: '🧾 ' + TREES_CFG.wage.name,  desc: '全体雇员每日薪资永久 -10%/级', maxLv: TREES_CFG.wage.max_lv,  costs: TREES_CFG.wage.costs },
    { key: 'shelf', name: '🪵 ' + TREES_CFG.shelf.name, desc: '每组货架最大容量永久 +2 件/级', maxLv: TREES_CFG.shelf.max_lv, costs: TREES_CFG.shelf.costs },
    { key: 'grass', name: '💧 ' + TREES_CFG.grass.name, desc: '牧草全天候再生速度永久 +15%/级', maxLv: TREES_CFG.grass.max_lv, costs: TREES_CFG.grass.costs }
  ];

  const ROLE_STYLE = {
    mower:       { icon: '🚜', hat: '#43a047', shirt: '#2e7d32', desc: '08:00–20:00 锁真实成熟草丛收割（固定1草/棵），优先喂食槽再投打包机。' },
    vet:         { icon: '🩺', hat: '#ffffff', shirt: '#e3f2fd', desc: '08:00–20:00 巡视畜栏，优先治愈生病动物，闲暇自动清理动物粪便预防生病！' },
    workshop:    { icon: '⚙️', hat: '#8d6e63', shirt: '#a1887f', desc: '08:00–20:00 搬运加工成品与干草捆上架，并从仓库取原料补机。' },
    cashier:     { icon: '🧑‍💼', hat: '#1e88e5', shirt: '#42a5f5', desc: '08:00 上班，20:00 后结清店内全部顾客再下班。' },
    security:    { icon: '🧹👮', hat: '#1a237e', shirt: '#283593', desc: '08:00–20:00 商店双岗执勤：自动清扫顾客乱丢的垃圾维持环境值，并驱赶淘气浣熊！' },
    pen_chicken: { icon: '🧑‍🌾', hat: '#f4c56a', shirt: '#ef6c00', desc: '08:00–20:00 拾蛋优先填入烘焙坊，满后再上架或存仓。' },
    pen_sheep:   { icon: '🧑‍🌾', hat: '#f4c56a', shirt: '#8e24aa', desc: '08:00–20:00 剪毛优先填入织布机，满后再上架或存仓。' },
    pen_cow:     { icon: '🧑‍🌾', hat: '#f4c56a', shirt: '#1565c0', desc: '08:00–20:00 挤奶优先填入奶酪坊，满后再上架或存仓。' }
  };
  const HELPER_ROLES = {};
  for (const r of HP.roles) {
    HELPER_ROLES[r.id] = {
      name: r.name, maxCount: r.max_count, baseHire: r.first_hire_cost,
      baseSpdCost: r.speed_base_cost, wage: r.daily_wage, ...ROLE_STYLE[r.id]
    };
  }

  const STAFF_IN_LINES  = ['早安！干活啦~', '元气满满上班！', '打卡上班咯！', '牧场交给我吧！'];
  const STAFF_OUT_LINES = ['下班啦！明天见~', '20点收工回家咯！', '晚安老板，先走啦~'];

  const FIELD_AD_CATALOG = [
    { id: 'frenzy', icon: '🔥', label: '狂暴刀片', color: '#e65100', title: '开启狂暴刀片 (60秒)', desc: '割草机刀片伤害×2.5，跨级秒切高阶灵草，持续 60 秒。', duration: 60 },
    { id: 'drone',  icon: '🛸', label: '割草无人机', color: '#0288d1', title: '召唤割草无人机 (3分钟)', desc: '智能无人机自动巡航收割成熟牧草并装入你的草箱（享手割高产），持续 180 秒。', duration: 180 },
    { id: 'speed',  icon: '⚡', label: '极速疾跑', color: '#f9a825', title: '开启极速疾跑 (3分钟)', desc: '步行与割草机移速提升 65%，大幅缩短竖屏跑图耗时，持续 180 秒。', duration: 180 }
  ];

  const STATIC_AD_PADS = [
    { id: 'tour_bus', cx: SOUTH_PADS.tour_bus_ad.cx, cy: SOUTH_PADS.tour_bus_ad.cy, icon: '🚌', label: '旅游团热潮',
      title: '召唤旅游团大巴 (14位游客)', desc: '仅限白天 08:00–18:00 可用（绝不篡改时钟）：立刻驶来观光大巴，14 位游客进店扫货！' },
    { id: 'wholesale_2x', cx: MP.wholesale_truck_bay.double_gem_ad.cx, cy: MP.wholesale_truck_bay.double_gem_ad.cy,
      icon: '💎', label: '双倍钻返航', title: '采购车立即返航 + 本车双倍钻', desc: '立即召回批发采购车停靠 35 秒，且本车结算钻石翻倍 (×2)！' }
  ];

  const DECOR_TREES = [
    { x: 26, y: 80, s: 1.0 }, { x: 1230, y: 85, s: 1.05 }, { x: 26, y: 790, s: 1.0 },
    { x: 1232, y: 800, s: 1.05 }, { x: 26, y: 1330, s: 1.0 }, { x: 1232, y: 1320, s: 1.05 },
    { x: 28, y: 1840, s: 1.05 }, { x: 1230, y: 1845, s: 1.05 }
  ];
  const FLOWERS = Array.from({ length: 44 }, (_, i) => ({
    x: 45 + ((i * 293) % (WORLD_W - 90)), y: 55 + ((i * 389) % 1800),
    c: ['#fff7c2', '#ffd1dc', '#d4f0ff', '#ffe082'][i % 4]
  }));

  // =========================================================================
  // 1. AUDIO & REAL-CALENDAR-DAY AD QUOTA TRACKER
  // =========================================================================
  let audioCtx = null, muted = false;
  function initAudio() {
    if (!audioCtx) { const AC = window.AudioContext || window.webkitAudioContext; if (AC) audioCtx = new AC(); }
    if (audioCtx && audioCtx.state === 'suspended') audioCtx.resume();
  }
  function tone(f, d = 0.07, t = 'sine', v = 0.05, f2 = null) {
    if (muted || !audioCtx) return;
    const now = audioCtx.currentTime, osc = audioCtx.createOscillator(), g = audioCtx.createGain();
    osc.type = t; osc.frequency.setValueAtTime(f, now);
    if (f2) osc.frequency.exponentialRampToValueAtTime(f2, now + d);
    g.gain.setValueAtTime(v, now); g.gain.exponentialRampToValueAtTime(0.001, now + d);
    osc.connect(g); g.connect(audioCtx.destination); osc.start(now); osc.stop(now + d);
  }
  const sfx = {
    mow: () => tone(150 + Math.random() * 45, 0.045, 'triangle', 0.03),
    pop: () => tone(520, 0.06, 'sine', 0.05, 760),
    coin: () => { tone(880, 0.07, 'sine', 0.06, 1320); setTimeout(() => tone(1320, 0.09, 'sine', 0.05), 50); },
    gem: () => { tone(740, 0.08, 'triangle', 0.07, 1480); setTimeout(() => tone(1480, 0.14, 'sine', 0.06), 65); },
    upgrade: () => { tone(440, 0.08, 'triangle', 0.07, 660); setTimeout(() => tone(660, 0.13, 'triangle', 0.07, 990), 75); },
    bale: () => tone(300, 0.09, 'sawtooth', 0.04, 460),
    hit: () => tone(190, 0.08, 'sawtooth', 0.07, 95),
    heal: () => tone(520, 0.12, 'sine', 0.06, 880),
    shout: () => { tone(520, 0.08, 'triangle', 0.05, 740); setTimeout(() => tone(740, 0.1, 'triangle', 0.05, 920), 65); }
  };

  function getRealDayKey() { return new Date().toISOString().slice(0, 10); }
  function loadAdTracker() {
    try {
      const raw = JSON.parse(localStorage.getItem(SAVE_KEY_ADS) || 'null');
      if (raw && raw.date === getRealDayKey()) return raw;
    } catch (_) {}
    return { date: getRealDayKey(), counts: { settlement_2x: 0, offline_2x: 0, tour_bus: 0, wholesale_2x: 0, field_shared: 0 }, cds: {} };
  }
  function saveAdTracker() {
    try { localStorage.setItem(SAVE_KEY_ADS, JSON.stringify(adTracker)); } catch (_) {}
  }
  let adTracker = loadAdTracker();
  function checkAdQuota(slotKey, isField = false) {
    if (adTracker.date !== getRealDayKey()) { adTracker = loadAdTracker(); }
    const cdLeft = Math.ceil(adTracker.cds[slotKey] || 0);
    if (cdLeft > 0) return { ok: false, reason: `冷却中 (${cdLeft}s)` };
    if (isField) {
      const cap = MO.field_pickup_ads.shared_real_day_cap;
      const used = adTracker.counts.field_shared || 0;
      if (used >= cap) return { ok: false, reason: `今日草场道具已达上限 (${used}/${cap})` };
      return { ok: true, left: cap - used, cap };
    }
    const cfg = MO.main_rewarded_ads[slotKey];
    const used = adTracker.counts[slotKey] || 0;
    if (used >= cfg.real_day_cap) return { ok: false, reason: `今日次数已用完 (${used}/${cfg.real_day_cap})` };
    return { ok: true, left: cfg.real_day_cap - used, cap: cfg.real_day_cap };
  }
  function consumeAdQuota(slotKey, isField = false) {
    if (isField) {
      adTracker.counts.field_shared = (adTracker.counts.field_shared || 0) + 1;
      adTracker.cds[slotKey] = 15;
    } else {
      const cfg = MO.main_rewarded_ads[slotKey];
      adTracker.counts[slotKey] = (adTracker.counts[slotKey] || 0) + 1;
      adTracker.cds[slotKey] = cfg.cooldown_sec;
    }
    saveAdTracker();
  }

  // =========================================================================
  // 2. GAME STATE & SSOT HELPERS
  // =========================================================================
  let state = null, grassTufts = [], particles = [], floatTexts = [], soundWaves = [], tireTracks = [], smokePuffs = [], flyingDrops = [], sideAlerts = [], sideAlertDirty = false;
  let cameraPeek = null; // { x, y, left, maxLeft }
  let globalTime = 0, autoSaveTimer = 0, lastSavedAt = '';
  let activeModalAd = null, benchOpen = false, whOpen = false, activeHelperRole = null, activePenKey = null;
  let dayEndOpen = false, talentOpen = false, saveOpen = false, offlineOpen = false, pendingOfflineGold = 0;
  const padInteractCD = {};

  function emptyProductMap() {
    const m = {}; for (const k in PRODUCTS) m[k] = 0; return m;
  }

  function createInitialState() {
    const pens = PEN_CONFIGS.map(cfg => {
      const p = { ...cfg, level: 0, troughLv: 0, troughGrass: cfg.unlocked ? 16 : 0, qtyLv: 1, animals: [], groundEggs: [], poops: [] };
      if (cfg.unlocked) { spawnAnimalInPen(p); spawnAnimalInPen(p); }
      return p;
    });
    const machines = MACHINE_CONFIGS.map(cfg => ({ ...cfg, unlocked: false, level: 1, inBuf: 0, outBuf: 0, timer: 0, overclocked: false, dropHold: 0 }));
    const shelves = SHELF_SLOTS.map(s => ({ ...s, items: [] }));
    const helperGroups = {};
    for (const rKey in HELPER_ROLES) helperGroups[rKey] = { count: 0, speedLv: 1, units: [] };

    return {
      dayCount: 1,
      dayTime: ((TP.day_start_hour - 6) / 14) * DAY_PART_LEN,
      settledToday: false, wasNight: false, wasStaffOnDuty: true,
      stage2Unlocked: false,
      onboardingStep: 0, // synced with chapter progression
      questIdx: 0,
      ranchStar: 1,
      freeExploreUnlocked: false,
      lifetimeMowed: 0,
      lifetimeTruckOrders: 0,
      lifetimeSold: emptyProductMap(),
      talents: { speed: 0, wage: 0, shelf: 0, grass: 0 },
      daily: { revenue: 0, diamonds: 0, sold: emptyProductMap() },
      bestDailyRevenue: 0,
      lastSettlement: null, // { day, revenue, wages, net, sold, doubleClaimed }
      recentNetPerMin: [],
      parkedMower: { x: BENCH_POS.x, y: BENCH_POS.y - 8, dir: 0, mode: 'parked', bladeAngle: 0, smokeTick: 0, trackTick: 0 },
      warehouse: { level: 1, cap: SE.warehouse.base_cap, grass: 0, items: emptyProductMap() },
      baler: { level: 1, hopper: 0, outBuf: 0, timer: 0, overclocked: false, dropHold: 0 },
      gold: TP.starting_gold, diamonds: 0, grassLv: 1, shopCapLv: 1, checkoutRate: 0,
      plots: GRASS_PLOTS.map(p => ({ ...p })),
      pens, machines, shelves, helperGroups,
      mower: { atkLv: 1, radLv: 1, grassBinLv: 1, cargoLv: 1 },
      player: {
        x: 660, y: 790, vx: 0, vy: 0, dir: Math.PI / 2, walkPhase: 0, bladeAngle: 0,
        inMower: false, onStreet: false, shoutCD: 0, attackCD: 0, swingFlash: 0,
        grass: 0, yieldCarry: 0, pills: 0, bag: emptyProductMap(),
        mowTick: 0, cashierTimer: 0, trackTick: 0, smokeTick: 0
      },
      truck: { state: 'away', stayLeft: 0, maxStay: WD.stay_sec, cd: 8, maxCD: WD.cooldown_sec, doubleNext: false, todayCount: 0, order: null },
      cashStacks: [], droppedLoot: [], shopTrash: [], customers: [], thieves: [], passersby: [],
      fieldAds: [], fieldAdSpawnTimer: 18,
      passiveCustTimer: 9.5, passerSpawnTimer: 1.4,
      buffs: { speed: 0, drone: 0, frenzy: 0 },
      droneObj: { x: 660, y: 940, angle: 0, tick: 0 },
      padHold: { id: null, progress: 0 },
      touristBus: null, zoomMode: 0 // 0: auto-700px, 1: medium-920px, 2: full-1260px
    };
  }

  function getCameraScale() {
    const targetW = [MP.world.recommended_camera_view_width_px, 940, WORLD_W][state.zoomMode || 0];
    return Math.max(0.32, Math.min(2.2, canvas.width / targetW));
  }

  function getDayProgressHour() {
    if (state.dayTime <= DAY_PART_LEN) return 6.0 + (state.dayTime / DAY_PART_LEN) * 14.0;
    return 20.0 + ((state.dayTime - DAY_PART_LEN) / NIGHT_PART_LEN) * 10.0;
  }
  function getHourFloat() { return getDayProgressHour() % 24; }
  function isNightTime() { return getDayProgressHour() >= TP.night_start_hour; }
  function isStaffShiftHour() { const h = getDayProgressHour(); return h >= HP.shift_hours[0] && h < HP.shift_hours[1]; }
  function getClockString() { const h = getHourFloat(); return `${String(Math.floor(h)).padStart(2,'0')}:${String(Math.floor((h%1)*60)).padStart(2,'0')}`; }
  function getNightAlpha() {
    const h = getDayProgressHour();
    if (h < 19.2) return 0;
    if (h < 20.0) return ((h - 19.2) / 0.8) * 0.52;
    if (h > 29.0) return ((30.0 - h) / 1.0) * 0.52;
    return 0.52;
  }

  function getBalerCfg() { return BALER_LEVELS[state.baler.level - 1]; }
  function getShopCapCfg() {
    return SE.shop_capacity_levels || { max_lv: 6, caps: [8, 10, 12, 15, 18, 22], upgrade_costs: [0, 180, 420, 900, 1800, 3200] };
  }
  function getMaxShopCustomers() {
    const cfg = getShopCapCfg();
    return cfg.caps[Math.min(cfg.caps.length - 1, Math.max(0, (state.shopCapLv || 1) - 1))] || SE.max_customers_in_shop;
  }
  function getRanchStarCfg() {
    const idx = Math.max(0, Math.min(RANCH_STARS.length - 1, (state.ranchStar || 1) - 1));
    return RANCH_STARS[idx];
  }
  function getActiveChapter() {
    if (state.freeExploreUnlocked) return 6;
    const t = CHAPTER_TASKS[state.questIdx];
    return t ? t.ch : 6;
  }
  function getShelfCapacity() {
    return SE.shelf_base_cap + state.talents.shelf * SE.shelf_cap_bonus_per_talent_lv + (getRanchStarCfg().shelf_bonus || 0);
  }
  function getTotalDailyWages() {
    let sum = 0;
    for (const k in state.helperGroups) sum += state.helperGroups[k].count * HELPER_ROLES[k].wage;
    return Math.round(sum * (1 - state.talents.wage * 0.10));
  }
  function getDailyNetProfit() { return state.daily.revenue - getTotalDailyWages(); }
  function getDailyNetPerMin() { return Math.round(getDailyNetProfit() / (DAY_LENGTH / 60)); }

  function getStageCompletionPct() {
    let cur = 0, total = 48;
    for (const pl of state.plots) if (pl.id > 0 && pl.unlocked) cur += 1;
    cur += (state.grassLv - 1);
    cur += (state.baler.level - 1);
    for (const p of state.pens) { if (p.key !== 'chicken' && p.unlocked) cur += 1; cur += p.level; cur += (p.qtyLv - 1); }
    for (const m of state.machines) if (m.unlocked) { cur += 1; cur += (m.level - 1); }
    for (const s of state.shelves) if (s.id > 0 && s.unlocked) cur += 1;
    for (const k in state.helperGroups) if (state.helperGroups[k].count > 0) cur += 1;
    return Math.min(100, Math.round((cur / total) * 100));
  }
  function isTruckUnlocked() {
    return Boolean(state.freeExploreUnlocked || state.ranchStar >= (WD.unlock_min_star || 4) || getStageCompletionPct() >= Math.round(WD.unlock_completion_ratio * 100));
  }
  function getWarehouseTotal() { let s = state.warehouse.grass; for (const k in state.warehouse.items) s += state.warehouse.items[k]; return s; }

  function getMaxGrassBin() { return MB.grass_bin.values[state.mower.grassBinLv - 1]; }
  function getMaxCargo() { return MB.product_bag.values[state.mower.cargoLv - 1]; }
  function getTotalBagCount() { let s = 0; for (const k in state.player.bag) s += state.player.bag[k]; return s; }
  function getMowerTier() {
    return Math.min(5, Math.max(1, Math.floor((state.mower.atkLv + state.mower.radLv) / 2)));
  }
  function getMowerTierCfg() {
    const tiers = MB.evolution_tiers || [
      { tier: 1, name: '迷你单刀红车', speed_bonus: 0, tick_sec: GS.hit_interval_sec }
    ];
    return tiers[Math.min(tiers.length, getMowerTier()) - 1];
  }
  function getMowerAtk() {
    const base = MB.atk.paired_hp_values[state.mower.atkLv - 1];
    return state.buffs.frenzy > 0 ? base * MB.atk.frenzy_buff_mult : base;
  }
  function getMowerRadius() { return MB.radius.base_px + (state.mower.radLv - 1) * MB.radius.step_px; }
  function getPlayerSpeed() {
    const mountMult = state.player.inMower ? (TP.mower_mount_speed_mult + getMowerTierCfg().speed_bonus) : 1.0;
    const base = TP.player_base_speed_px_s * mountMult * (1 + state.talents.speed * 0.10);
    return state.buffs.speed > 0 ? base * MO.field_pickup_ads.items[2].speed_mult : base;
  }
  function getProductSellPrice(k) { return Math.round(PRODUCTS[k].price * GRASS_QUALITIES[state.grassLv - 1].valMult); }

  function getPenRect(pen) {
    const sz = pen.sizes[pen.level];
    return { x: pen.footprint.x, y: pen.footprint.y + Math.floor((pen.footprint.h - sz.h) / 2), w: sz.w, h: sz.h };
  }
  function spawnAnimalInPen(pen) {
    const r = getPenRect(pen);
    pen.animals.push({
      id: Math.random().toString(36).slice(2, 8),
      x: r.x + 36 + Math.random() * (r.w - 72), y: r.y + 32 + Math.random() * (r.h - 64),
      tx: r.x + r.w / 2, ty: r.y + r.h / 2, dir: Math.random() < 0.5 ? 1 : -1,
      hopPhase: Math.random() * 6, state: 'hungry', cd: 0, healProgress: 0, beingHealed: false,
      sickTimer: PS.sick_interval_sec[0] + Math.random() * (PS.sick_interval_sec[1] - PS.sick_interval_sec[0]),
      roamTimer: 1 + Math.random() * 2, woolGrow: 0
    });
  }

  function buildGrassField() {
    grassTufts = [];
    const grid = GS.grid_per_plot, q = GRASS_QUALITIES[state.grassLv - 1];
    const spanW = (grid.cols - 1) * grid.pitch_px, spanH = (grid.rows - 1) * grid.pitch_px;
    for (const plot of state.plots) {
      const ox = plot.x + (plot.w - spanW) / 2, oy = plot.y + (plot.h - spanH) / 2;
      for (let r = 0; r < grid.rows; r++) {
        for (let c = 0; c < grid.cols; c++) {
          grassTufts.push({
            plotId: plot.id,
            x: ox + c * grid.pitch_px + ((r % 2) * 5 - 2.5),
            y: oy + r * grid.pitch_px,
            hp: q.hp, maxHp: q.hp, sway: Math.random() * 6.28, hitFlash: 0, scaleBounce: 0, bend: 0
          });
        }
      }
    }
  }
  function resyncGrassMaxHP() {
    const q = GRASS_QUALITIES[state.grassLv - 1];
    for (const g of grassTufts) {
      const r = g.maxHp > 0 ? g.hp / g.maxHp : 1;
      g.maxHp = q.hp; g.hp = Math.max(0, r * q.hp);
    }
  }
  function grantPlayerGrass(tuftsCut, fxX, fxY, q) {
    state.player.yieldCarry += tuftsCut * q.yield;
    const whole = Math.floor(state.player.yieldCarry + 1e-6);
    state.player.yieldCarry = Math.max(0, state.player.yieldCarry - whole);
    const add = Math.min(whole, getMaxGrassBin() - state.player.grass);
    if (add > 0) {
      state.player.grass += add;
      state.lifetimeMowed = (state.lifetimeMowed || 0) + add;
      addFloat(fxX, fxY - 12, `+${add}${q.icon}`, '#c8ff9e');
    }
  }

  function addFloat(x, y, text, color = '#fff7d6') { floatTexts.push({ x, y, text, color, life: 1.15, maxLife: 1.15 }); }
  function spawnFlyingDrop(sx, sy, tx, ty, icon) {
    flyingDrops.push({ sx, sy, tx: tx + (Math.random() * 14 - 7), ty: ty + (Math.random() * 10 - 5), t: 0, dur: 0.42, icon });
  }
  let toastTimer = null;
  function showToast(msg) {
    const el = document.getElementById('toast'); el.textContent = msg; el.classList.add('show');
    clearTimeout(toastTimer); toastTimer = setTimeout(() => el.classList.remove('show'), 2700);
  }
  function getRelativeDirLabel(wx, wy) {
    if (!state || typeof wx !== 'number' || typeof wy !== 'number') return '';
    const dx = wx - state.player.x, dy = wy - state.player.y;
    if (Math.hypot(dx, dy) < 220) return '📍附近';
    if (Math.abs(dy) >= Math.abs(dx)) return dy > 0 ? '⬇️下方' : '⬆️上方';
    return dx > 0 ? '➡️右侧' : '⬅️左侧';
  }
  function pushSideAlert(key, severity, icon, title, desc, wx = null, wy = null, durationSec = 7.5) {
    const existing = sideAlerts.find(a => a.key === key);
    if (existing) {
      existing.count = (existing.count || 1) + 1;
      existing.title = title; existing.desc = desc;
      existing.wx = wx; existing.wy = wy;
      existing.life = durationSec; existing.maxLife = durationSec;
    } else {
      sideAlerts.unshift({
        uid: 'al_' + Math.random().toString(36).slice(2, 8),
        key, severity, icon, title, desc, wx, wy,
        count: 1, life: durationSec, maxLife: durationSec
      });
      if (sideAlerts.length > 4) sideAlerts.pop();
    }
    sideAlertDirty = true;
    renderSideAlerts();
  }
  function dismissSideAlert(uid) {
    const idx = sideAlerts.findIndex(a => a.uid === uid);
    if (idx >= 0) { sideAlerts.splice(idx, 1); sideAlertDirty = true; renderSideAlerts(); }
  }
  function renderSideAlerts() {
    const box = document.getElementById('eventFeed');
    if (!box) return;
    sideAlertDirty = false;
    box.innerHTML = '';
    for (const a of sideAlerts) {
      const card = document.createElement('div');
      card.className = 'event-card ' + (a.severity || 'warn');
      const dirLbl = getRelativeDirLabel(a.wx, a.wy);
      const cntHtml = a.count > 1 ? `<span class="event-cnt">×${a.count}</span>` : '';
      const pct = Math.max(0, Math.min(100, Math.round((a.life / a.maxLife) * 100)));
      card.innerHTML =
        `<div class="event-head">` +
          `<span class="event-title">${a.icon} ${a.title}${cntHtml}</span>` +
          `<span style="display:inline-flex;align-items:center;gap:3px;">` +
            `<span class="event-dir">${dirLbl}</span>` +
            `<button class="event-close" type="button">✕</button>` +
          `</span>` +
        `</div>` +
        `<div class="event-desc">${a.desc}</div>` +
        `<div class="event-bar"><div class="event-bar-fill" style="width:${pct}%"></div></div>`;
      card.addEventListener('click', (e) => {
        if (e && e.target && e.target.className === 'event-close') { dismissSideAlert(a.uid); return; }
        if (typeof a.wx === 'number' && typeof a.wy === 'number') {
          cameraPeek = { x: a.wx, y: a.wy, left: 2.0, maxLeft: 2.0 };
        }
        dismissSideAlert(a.uid);
      });
      box.appendChild(card);
    }
  }
  function dist(ax, ay, bx, by) { return Math.hypot(ax - bx, ay - by); }
  function pickLine(arr) { return arr[Math.floor(Math.random() * arr.length)]; }

  // =========================================================================
  // 3. SAVE / LOAD & OFFLINE EARNINGS ENGINE
  // =========================================================================
  function serializeGameState() {
    const helperData = {};
    for (const k in state.helperGroups) helperData[k] = { count: state.helperGroups[k].count, speedLv: state.helperGroups[k].speedLv };
    return {
      v: 901,
      savedAtMs: Date.now(),
      savedAt: new Date().toLocaleTimeString('zh-CN', { hour12: false }),
      meta: { day: state.dayCount, gold: state.gold, diamonds: state.diamonds, pct: getStageCompletionPct() },
      dayCount: state.dayCount, dayTime: state.dayTime, settledToday: state.settledToday,
      stage2Unlocked: state.stage2Unlocked, onboardingStep: state.onboardingStep,
      questIdx: state.questIdx, ranchStar: state.ranchStar, freeExploreUnlocked: state.freeExploreUnlocked,
      lifetimeMowed: state.lifetimeMowed, lifetimeTruckOrders: state.lifetimeTruckOrders,
      lifetimeSold: { ...state.lifetimeSold },
      gold: state.gold, diamonds: state.diamonds, grassLv: state.grassLv, shopCapLv: state.shopCapLv, zoomMode: state.zoomMode,
      talents: { ...state.talents },
      recentNetPerMin: [...state.recentNetPerMin],
      bestDailyRevenue: state.bestDailyRevenue,
      lastSettlement: state.lastSettlement,
      daily: { revenue: state.daily.revenue, diamonds: state.daily.diamonds, sold: { ...state.daily.sold } },
      warehouse: { level: state.warehouse.level, cap: state.warehouse.cap, grass: state.warehouse.grass, items: { ...state.warehouse.items } },
      baler: { level: state.baler.level, hopper: state.baler.hopper, outBuf: state.baler.outBuf, timer: state.baler.timer },
      mower: { ...state.mower },
      truck: { ...state.truck },
      buffs: { ...state.buffs },
      plots: state.plots.map(p => p.unlocked),
      tuftsHp: grassTufts.map(g => Math.round(g.hp * 10) / 10),
      pens: state.pens.map(p => ({
        key: p.key, unlocked: p.unlocked, level: p.level, troughLv: p.troughLv,
        troughGrass: p.troughGrass, qtyLv: p.qtyLv,
        groundEggs: p.groundEggs.map(e => ({ x: Math.round(e.x), y: Math.round(e.y) })),
        poops: (p.poops || []).map(po => ({ x: Math.round(po.x), y: Math.round(po.y) })),
        animals: p.animals.map(a => ({ x: Math.round(a.x), y: Math.round(a.y), dir: a.dir, state: a.state, cd: a.cd, woolGrow: a.woolGrow }))
      })),
      machines: state.machines.map(m => ({ key: m.key, unlocked: m.unlocked, level: m.level, inBuf: m.inBuf, outBuf: m.outBuf, timer: m.timer })),
      shelves: state.shelves.map(s => ({ id: s.id, unlocked: s.unlocked, items: [...s.items] })),
      helpers: helperData,
      player: {
        x: Math.round(state.player.x), y: Math.round(state.player.y), dir: state.player.dir,
        grass: state.player.grass, pills: state.player.pills, bag: { ...state.player.bag }
      },
      cashStacks: state.cashStacks.map(c => ({ x: c.x, y: c.y, amount: c.amount })),
      shopTrash: state.shopTrash.map(t => ({ x: Math.round(t.x), y: Math.round(t.y), icon: t.icon }))
    };
  }

  function applyGameState(data) {
    if (!data || typeof data !== 'object' || !data.player || !Array.isArray(data.pens)) return false;
    state = createInitialState();
    state.dayCount = data.dayCount || 1;
    state.dayTime = typeof data.dayTime === 'number' ? data.dayTime : 38;
    state.settledToday = Boolean(data.settledToday);
    state.wasNight = isNightTime();
    state.wasStaffOnDuty = isStaffShiftHour();
    state.stage2Unlocked = Boolean(data.stage2Unlocked);
    state.onboardingStep = typeof data.onboardingStep === 'number' ? data.onboardingStep : 3;
    state.freeExploreUnlocked = Boolean(data.freeExploreUnlocked);
    state.lifetimeMowed = Number(data.lifetimeMowed) || 0;
    state.lifetimeTruckOrders = Number(data.lifetimeTruckOrders) || 0;
    if (data.lifetimeSold) Object.assign(state.lifetimeSold, data.lifetimeSold);
    state.gold = Number(data.gold) || 0;
    state.diamonds = Number(data.diamonds) || 0;
    state.grassLv = Math.max(1, Math.min(GRASS_QUALITIES.length, data.grassLv || 1));
    state.shopCapLv = Math.max(1, Math.min(getShopCapCfg().max_lv, data.shopCapLv || 1));
    flyingDrops = []; sideAlerts = []; cameraPeek = null; renderSideAlerts();
    state.zoomMode = data.zoomMode || 0;
    if (data.talents) Object.assign(state.talents, data.talents);
    if (Array.isArray(data.recentNetPerMin) && data.recentNetPerMin.length && (data.lastSettlement || (data.dayCount || 1) > 1)) {
      state.recentNetPerMin = data.recentNetPerMin.slice(-3);
    }
    if (data.lastSettlement) state.lastSettlement = data.lastSettlement;
    if (data.daily) {
      state.daily.revenue = data.daily.revenue || 0;
      state.daily.diamonds = data.daily.diamonds || 0;
      if (data.daily.sold) Object.assign(state.daily.sold, data.daily.sold);
    }
    state.bestDailyRevenue = Math.max(
      Number(data.bestDailyRevenue) || 0,
      state.daily.revenue || 0,
      (state.lastSettlement && state.lastSettlement.revenue) || 0
    );
    if (data.warehouse) {
      state.warehouse.level = data.warehouse.level || 1;
      state.warehouse.cap = data.warehouse.cap || SE.warehouse.base_cap;
      state.warehouse.grass = data.warehouse.grass || 0;
      if (data.warehouse.items) Object.assign(state.warehouse.items, data.warehouse.items);
    }
    if (data.baler) {
      state.baler.level = Math.max(1, Math.min(BALER_LEVELS.length, data.baler.level || 1));
      state.baler.hopper = data.baler.hopper || 0;
      state.baler.outBuf = data.baler.outBuf || 0;
      state.baler.timer = data.baler.timer || 0;
    }
    if (data.mower) {
      state.mower.atkLv = Math.min(MB.atk.max_lv, Math.max(1, data.mower.atkLv || 1));
      state.mower.radLv = Math.min(MB.radius.max_lv, Math.max(1, data.mower.radLv || 1));
      state.mower.grassBinLv = Math.min(MB.grass_bin.max_lv, Math.max(1, data.mower.grassBinLv || 1));
      state.mower.cargoLv = Math.min(MB.product_bag.max_lv, Math.max(1, data.mower.cargoLv || 1));
    }
    if (data.truck) {
      Object.assign(state.truck, data.truck);
      state.truck.maxStay = WD.stay_sec;
      state.truck.maxCD = WD.cooldown_sec;
    }
    if (data.buffs) Object.assign(state.buffs, data.buffs);
    if (Array.isArray(data.plots)) state.plots.forEach((p, idx) => { if (typeof data.plots[idx] === 'boolean') p.unlocked = data.plots[idx]; });
    for (const dp of data.pens) {
      const pen = state.pens.find(p => p.key === dp.key);
      if (!pen) continue;
      pen.unlocked = Boolean(dp.unlocked); pen.level = dp.level || 0; pen.troughLv = Math.min(pen.troughCaps.length - 1, dp.troughLv || 0);
      pen.troughGrass = dp.troughGrass || 0; pen.qtyLv = dp.qtyLv || 1;
      pen.groundEggs = Array.isArray(dp.groundEggs) ? dp.groundEggs.map(e => ({ x: e.x, y: e.y })) : [];
      pen.poops = Array.isArray(dp.poops) ? dp.poops.map(po => ({ x: po.x, y: po.y })) : [];
      const r = getPenRect(pen);
      pen.animals = Array.isArray(dp.animals) ? dp.animals.map(a => ({
        id: Math.random().toString(36).slice(2, 8),
        x: Math.max(r.x + 22, Math.min(r.x + r.w - 22, a.x || r.x + r.w/2)),
        y: Math.max(r.y + 22, Math.min(r.y + r.h - 22, a.y || r.y + r.h/2)),
        tx: r.x + r.w/2, ty: r.y + r.h/2, dir: a.dir || 1,
        hopPhase: Math.random()*6, state: a.state || 'hungry', cd: a.cd || 0, healProgress: 0, beingHealed: false,
        sickTimer: 180 + Math.random()*140, roamTimer: 1.5, woolGrow: a.woolGrow || 0
      })) : [];
    }
    if (Array.isArray(data.machines)) {
      for (const dm of data.machines) {
        const m = state.machines.find(x => x.key === dm.key);
        if (!m) continue;
        m.unlocked = Boolean(dm.unlocked); m.level = Math.min(3, dm.level || 1);
        m.inBuf = dm.inBuf || 0; m.outBuf = dm.outBuf || 0; m.timer = dm.timer || 0;
      }
    }
    if (Array.isArray(data.shelves)) {
      for (const ds of data.shelves) {
        const s = state.shelves.find(x => x.id === ds.id);
        if (!s) continue;
        s.unlocked = Boolean(ds.unlocked);
        s.items = Array.isArray(ds.items) ? ds.items.filter(k => PRODUCTS[k]) : [];
      }
    }
    if (data.helpers) {
      for (const rKey in HELPER_ROLES) {
        const dh = data.helpers[rKey];
        if (!dh) continue;
        state.helperGroups[rKey].count = Math.min(HELPER_ROLES[rKey].maxCount, dh.count || 0);
        state.helperGroups[rKey].speedLv = Math.min(HP.speed_max_lv, dh.speedLv || 1);
        state.helperGroups[rKey].units = [];
        for (let i = 0; i < state.helperGroups[rKey].count; i++) spawnHelperUnit(rKey);
      }
    }
    state.player.x = Math.max(50, Math.min(WORLD_W - 50, data.player.x || 660));
    state.player.y = Math.max(50, Math.min(WORLD_H - 50, data.player.y || 790));
    state.player.grass = Math.min(getMaxGrassBin(), data.player.grass || 0);
    state.player.pills = data.player.pills || 0;
    if (data.player.bag) for (const k in PRODUCTS) if (data.player.bag[k]) state.player.bag[k] = data.player.bag[k];
    if (Array.isArray(data.cashStacks)) state.cashStacks = data.cashStacks.map(c => ({ x: c.x, y: c.y, amount: c.amount }));
    if (Array.isArray(data.shopTrash)) state.shopTrash = data.shopTrash.map(t => ({ id: Math.random().toString(36).slice(2,8), x: t.x, y: t.y, icon: t.icon || '🧻' }));

    // Migrate older saves seamlessly into the 6-chapter / 5-star progression
    if (typeof data.questIdx === 'number') {
      state.questIdx = Math.max(0, Math.min(CHAPTER_TASKS.length, data.questIdx));
      state.ranchStar = Math.max(1, Math.min(5, data.ranchStar || 1));
    } else {
      let inferredStar = 1, inferredQ = state.onboardingStep >= 3 ? 3 : state.onboardingStep;
      const bM = state.machines.find(m => m.key === 'bakery');
      const sP = state.pens.find(p => p.key === 'sheep');
      const cP = state.pens.find(p => p.key === 'cow');
      if (bM && bM.unlocked) { inferredStar = Math.max(inferredStar, 2); inferredQ = Math.max(inferredQ, 5); }
      if (state.helperGroups.cashier.count > 0 || state.shopCapLv >= 2) { inferredStar = Math.max(inferredStar, 3); inferredQ = Math.max(inferredQ, 8); }
      if (sP && sP.unlocked) { inferredStar = Math.max(inferredStar, 4); inferredQ = Math.max(inferredQ, 12); }
      if (cP && cP.unlocked) { inferredStar = Math.max(inferredStar, 5); inferredQ = Math.max(inferredQ, 16); }
      state.ranchStar = inferredStar;
      state.questIdx = inferredQ;
      if (inferredQ >= 3) state.onboardingStep = 3;
    }
    if (!state.truck.order) state.truck.order = generateWholesaleOrder();

    buildGrassField();
    if (Array.isArray(data.tuftsHp) && data.tuftsHp.length === grassTufts.length) {
      for (let i = 0; i < grassTufts.length; i++) grassTufts[i].hp = Math.min(grassTufts[i].maxHp, Math.max(0, data.tuftsHp[i]));
    }
    lastSavedAt = data.savedAt || '';
    updateSettlementBannerUI();
    return true;
  }

  function triggerOfflineEarningsCheck(awayMinutes, isTest = false) {
    const oe = MO.offline_earnings;
    const mins = Math.min(oe.max_minutes, Math.max(0, Math.floor(awayMinutes)));
    if (mins < 2) return;
    if (!isTest && oe.requires_settled_day && state.recentNetPerMin.length === 0) return;
    const avgNpm = state.recentNetPerMin.length > 0
      ? state.recentNetPerMin.reduce((a, b) => a + b, 0) / state.recentNetPerMin.length
      : Math.max(40, Math.round(Math.max(state.daily.revenue, 250) / (DAY_LENGTH / 60)));
    const avgDayNet = avgNpm * (DAY_LENGTH / 60);
    const maxCapGold = Math.max(40, Math.round(avgDayNet * (oe.max_game_days_equiv || 1.5)));
    const rawGold = Math.round(avgNpm * oe.rate_of_avg_net_per_min * mins);
    const gold = Math.max(15, Math.min(maxCapGold, rawGold));
    pendingOfflineGold = gold;
    offlineOpen = true;
    const q = checkAdQuota('offline_2x', false);
    const dBtn = document.getElementById('offlineDoubleBtn');
    dBtn.textContent = q.ok ? `🎬 看广告双倍领 +${gold * 2}G (余${q.left}次)` : `🎬 双倍不可用 (${q.reason})`;
    dBtn.disabled = !q.ok;
    document.getElementById('offlineClaimBtn').textContent = `直接领取 +${gold}G`;
    const pctLabel = Math.round(oe.rate_of_avg_net_per_min * 100);
    document.getElementById('offlineDesc').innerHTML =
      `离线时长：<b>${mins} 分钟</b>（上限 ${oe.max_minutes} 分钟 / ${oe.max_game_days_equiv || 1.5} 游戏日）<br/>` +
      `按近 ${oe.lookback_game_days} 日均净利 <b>${Math.round(avgNpm)}G/分 × ${pctLabel}%</b> 折算，牧场为你攒下 <b>+${gold}G</b>！`;
    document.getElementById('offlineModal').classList.add('open');
  }

  function saveToStorage(key, silent = true) {
    try {
      const payload = serializeGameState();
      localStorage.setItem(key, JSON.stringify(payload));
      lastSavedAt = payload.savedAt;
      if (!silent) showToast(`💾 存档成功！（第${state.dayCount}天 · ${state.gold}G）`);
      return payload;
    } catch (_) { return null; }
  }
  function loadFromStorage(key) {
    try { const raw = localStorage.getItem(key); return raw ? JSON.parse(raw) : null; } catch (_) { return null; }
  }
  function encodeCloudCode(obj) { return btoa(unescape(encodeURIComponent(JSON.stringify(obj)))); }
  function decodeCloudCode(str) { return JSON.parse(decodeURIComponent(escape(atob(str.trim())))); }

  // =========================================================================
  // 4. HELPERS, CUSTOMERS, RACCOONS & ECONOMY LOGIC
  // =========================================================================
  function spawnHelperUnit(roleKey) {
    const grp = state.helperGroups[roleKey], idx = grp.units.length, onShift = isStaffShiftHour();
    let sx = SHOP_ENTRANCE_X + (idx * 22 - 11), sy = ROAD_RECT.y + 32;
    if (onShift) {
      if (roleKey === 'vet') { sx = PHARMACY_POS.x + 18; sy = PHARMACY_POS.y + 24; }
      else if (roleKey === 'workshop') { sx = WORKSHOP_HELPER_POS.x + idx * 20; sy = WORKSHOP_HELPER_POS.y + 26; }
      else if (roleKey === 'cashier') { sx = CASHIER_POS.x + (idx === 0 ? 16 : -16); sy = CASHIER_POS.y + 22; }
      else if (roleKey === 'security') { sx = SHOP_ENTRANCE_X + (idx === 0 ? -36 : 36); sy = SHOP_RECT.y + 260; }
      else if (roleKey.startsWith('pen_')) {
        const pen = state.pens.find(p => 'pen_' + p.key === roleKey), r = getPenRect(pen);
        sx = r.x + 36 + idx * 22; sy = r.y + r.h / 2;
      } else { sx = 462; sy = 920 + idx * 28; }
    }
    grp.units.push({
      x: sx, y: sy, tx: sx, ty: sy, phase: onShift ? 'idle' : 'offDuty', offMap: !onShift,
      carryKey: null, carryAmt: 0, carryRole: null, targetMachine: null, targetTuft: null,
      cutProgress: 0, walkPhase: Math.random() * 6, attackCD: 0,
      speechText: onShift ? pickLine(STAFF_IN_LINES) : '', speechTimer: onShift ? 3.2 : 0
    });
  }

  function depositPlayerToWarehouse() {
    const wh = state.warehouse, pl = state.player; let moved = 0;
    for (const k in pl.bag) while (pl.bag[k] > 0 && getWarehouseTotal() < wh.cap) { pl.bag[k]--; wh.items[k]++; moved++; }
    return moved;
  }

  function checkStage2Gate() {
    if (state.daily.revenue > state.bestDailyRevenue) state.bestDailyRevenue = state.daily.revenue;
    if (!state.stage2Unlocked && getStageCompletionPct() >= STAGE2_MIN_COMP && state.bestDailyRevenue >= STAGE2_MIN_DAILY_REV) {
      state.stage2Unlocked = true; sfx.upgrade();
      showToast(`🎉 恭喜！完成度 ≥${STAGE2_MIN_COMP}% 且最高日营业额突破 ${STAGE2_MIN_DAILY_REV}G，第2关「风车花田」已解锁！`);
    }
  }
  function recordSale(prodKey, qty, goldEarned) {
    state.daily.revenue += goldEarned;
    if (state.daily.revenue > state.bestDailyRevenue) state.bestDailyRevenue = state.daily.revenue;
    if (prodKey && state.daily.sold[prodKey] !== undefined) {
      state.daily.sold[prodKey] += qty;
      state.lifetimeSold[prodKey] = (state.lifetimeSold[prodKey] || 0) + qty;
    }
    checkStage2Gate();
  }

  function getFarmProgressScore() {
    let s = 0;
    for (const p of state.pens) if (p.unlocked) s += (p.key === 'chicken' ? 0 : 2) + p.level * 1.5 + (p.qtyLv - 1) * 1.2;
    for (const m of state.machines) if (m.unlocked) s += 2 + (m.level - 1) * 1.5;
    return s;
  }
  function rollCustomerDemandQty() {
    const sc = getFarmProgressScore();
    const maxPct = Math.min(300, Math.round(140 + sc * 14)), baseQty = 1 + Math.floor(sc / 4.5);
    const pct = 100 + Math.random() * (maxPct - 100);
    return { qty: Math.max(1, Math.min(SE.customer_qty_cap, Math.round(baseQty * (pct / 100)))) };
  }
  function pickWeightedCustomerProduct() {
    const unlocked = [];
    for (const p of state.pens) if (p.unlocked) unlocked.push(p.prodKey);
    for (const m of state.machines) if (m.unlocked) unlocked.push(m.outKey);
    if (state.baler.outBuf > 0 || state.player.bag.hay_bale > 0 || state.shelves.some(s => s.unlocked && s.items.includes('hay_bale'))) unlocked.push('hay_bale');
    if (!unlocked.length) return 'egg';

    const stockCounts = {};
    for (const s of state.shelves) if (s.unlocked) for (const k of s.items) stockCounts[k] = (stockCounts[k] || 0) + 1;
    const inStock = unlocked.filter(k => (stockCounts[k] || 0) > 0);
    const outStock = unlocked.filter(k => !stockCounts[k]);

    if (inStock.length && (!outStock.length || Math.random() < SE.customer_demand_weighting.in_stock_weight)) {
      const tot = inStock.reduce((a, k) => a + stockCounts[k], 0);
      let r = Math.random() * tot;
      for (const k of inStock) { r -= stockCounts[k]; if (r <= 0) return k; }
      return inStock[0];
    }
    const pool = outStock.length ? outStock : unlocked;
    return pool[Math.floor(Math.random() * pool.length)];
  }

  function shopHasAnyGoods() { return state.shelves.some(s => s.unlocked && s.items.length > 0); }
  function canSpawnRaccoons() {
    const unlockedShelves = state.shelves.filter(s => s.unlocked).length;
    return shopHasAnyGoods() && state.dayCount >= SE.raccoon_thief.unlock_min_day && unlockedShelves >= SE.raccoon_thief.unlock_min_shelves;
  }

  const TRAFFIC_TYPES = [
    { type: 'car',   minStar: 4, riders: 4, speed: 122, laneY: ROAD_RECT.y + 215, color: '#d9534f', weight: 18 },
    { type: 'trike', minStar: 3, riders: 3, speed: 94,  laneY: ROAD_RECT.y + 152, color: '#f0ad4e', weight: 22 },
    { type: 'bike',  minStar: 2, riders: 1, speed: 80,  laneY: ROAD_RECT.y + 92,  color: '#4ea8de', weight: 25 },
    { type: 'walk',  minStar: 1, riders: 1, speed: 48,  laneY: ROAD_RECT.y + 36,  color: '#7cb342', weight: 35 }
  ];
  function spawnPasserby() {
    if (isNightTime()) return;
    const star = state.freeExploreUnlocked ? 5 : (state.ranchStar || 1);
    const pool = TRAFFIC_TYPES.filter(t => star >= t.minStar);
    const tw = pool.reduce((a, b) => a + b.weight, 0);
    let r = Math.random() * tw, ch = pool[pool.length - 1];
    for (const t of pool) { r -= t.weight; if (r <= 0) { ch = t; break; } }
    const fl = Math.random() < 0.5;
    state.passersby.push({
      ...ch, x: fl ? 55 : WORLD_W - 55, y: ch.laneY + (Math.random() * 8 - 4),
      dir: fl ? 1 : -1, lured: false, stopTimer: 0, phase: Math.random() * 6,
      shirtColor: ['#e57373','#64b5f6','#81c784','#ffb74d','#ba68c8'][Math.floor(Math.random()*5)],
      hairColor: ['#3b281c','#5e3c23','#222','#8c5228'][Math.floor(Math.random()*4)]
    });
  }

  const TRASH_ICONS = ['🥤', '🧻', '🍌', '🛍️'];
  const DIRTY_LEAVE_LINES = ['🤢 太脏了，不买了！', '🗑️ 满地垃圾受不了…', '😤 卫生太差，走了！', '💨 地上好脏，下次吧！'];
  function getEnvironmentScore() {
    const env = SE.shop_environment || { max_score: 100, penalty_per_trash: 12 };
    return Math.max(0, env.max_score - state.shopTrash.length * env.penalty_per_trash);
  }
  function getActiveInShopCustomers() {
    return state.customers.filter(c => c.state !== 'leaving').length;
  }
  function maybeDropShopTrash(x, y) {
    if (state.onboardingStep < 3) return;
    const env = SE.shop_environment || { litter_chance_on_buy: 0.38, max_trash_on_floor: 10 };
    if (state.shopTrash.length >= env.max_trash_on_floor) return;
    if (Math.random() < env.litter_chance_on_buy) {
      const tx = Math.max(SHOP_RECT.x + 36, Math.min(SHOP_RECT.x + SHOP_RECT.w - 110, x + (Math.random() * 44 - 22)));
      const ty = Math.max(SHOP_RECT.y + 52, Math.min(SHOP_RECT.y + SHOP_RECT.h - 24, y + (Math.random() * 34 - 17)));
      const icon = TRASH_ICONS[Math.floor(Math.random() * TRASH_ICONS.length)];
      state.shopTrash.push({ id: Math.random().toString(36).slice(2, 8), x: tx, y: ty, icon });
      addFloat(tx, ty - 14, `丢垃圾 ${icon}`, '#ffcc80');
    }
  }

  function spawnCustomerEntering(sx, sy, isTourist = false) {
    const rt = SE.raccoon_thief;
    if (!isTourist && canSpawnRaccoons() && state.thieves.length < rt.max_active && Math.random() < rt.spawn_chance) {
      state.thieves.push({
        id: 'rac_' + Math.random().toString(36).slice(2, 7),
        x: sx, y: sy, hp: rt.hp, maxHp: rt.hp, state: 'sneaking', stolen: [],
        targetLoot: rt.steal_target_count[0] + (Math.random() < 0.5 ? 1 : 0),
        targetShelfId: null, lastShelfId: null, stealCD: 0, walkPhase: 0, hitFlash: 0
      });
      showToast('🦝 噗嗤！戴眼罩的淘气浣熊溜进店里偷吃啦！靠近赶跑它！');
      pushSideAlert('raccoon_in', 'danger', '🦝', '淘气浣熊进店偷货！', '正溜向商店货架，点击定位并快去赶跑它！', SHOP_ENTRANCE_X, SHOP_RECT.y + 180, 9.5);
      return;
    }
    if (getActiveInShopCustomers() >= getMaxShopCustomers()) return;
    const wk = pickWeightedCustomerProduct();
    const { qty } = rollCustomerDemandQty();
    state.customers.push({
      id: Math.random().toString(36).slice(2, 8), x: sx, y: sy,
      tx: SHOP_RECT.x + 80 + Math.random() * 480, ty: SHOP_RECT.y + 65 + Math.random() * 210,
      state: 'browsing', browseTimer: SE.customer_browse_sec[0] + Math.random() * (SE.customer_browse_sec[1] - SE.customer_browse_sec[0]),
      wantKey: wk, wantQty: qty, gotQty: 0, waitTimer: SE.customer_impatient_wait_sec,
      angry: false, checkedEnv: false, isTourist, walkPhase: Math.random() * 6,
      shirt: isTourist ? '#ff7043' : ['#4f86f7','#e86a92','#4db682','#f4a261','#9b72cf'][Math.floor(Math.random()*5)],
      hair: ['#3b281c','#5e3c23','#222','#8c5228'][Math.floor(Math.random()*4)]
    });
  }

  function damageRaccoon(th, attackerX, attackerY) {
    th.hp--; th.hitFlash = 1; sfx.hit();
    const dx = th.x - attackerX, dy = th.y - attackerY, d = Math.hypot(dx, dy) || 1;
    th.x = Math.max(SHOP_RECT.x + 24, Math.min(SHOP_RECT.x + SHOP_RECT.w - 24, th.x + (dx / d) * 30));
    th.y = Math.max(SHOP_RECT.y + 30, Math.min(ROAD_RECT.y + 30, th.y + (dy / d) * 30));
    if (th.stolen.length > 0) {
      const dropped = th.stolen.pop();
      state.droppedLoot.push({ x: th.x + (Math.random() * 24 - 12), y: th.y + (Math.random() * 24 - 12), key: dropped });
      addFloat(th.x, th.y - 26, `🦝 吓掉 ${PRODUCTS[dropped].icon}！`, '#ffe066');
    }
    if (th.hp <= 0 && th.state !== 'defeated') {
      while (th.stolen.length > 0) {
        const dropped = th.stolen.pop();
        state.droppedLoot.push({ x: th.x + (Math.random() * 32 - 16), y: th.y + (Math.random() * 32 - 16), key: dropped });
      }
      th.state = 'defeated';
      addFloat(th.x, th.y - 32, '🦝 吱吱溜走啦！', '#8ef5a8');
    }
  }

  function updateRaccoons(dt) {
    const pl = state.player, secUnits = state.helperGroups.security.units;
    if (pl.attackCD > 0) pl.attackCD = Math.max(0, pl.attackCD - dt);
    if (pl.swingFlash > 0) pl.swingFlash = Math.max(0, pl.swingFlash - dt * 5);

    for (let i = state.thieves.length - 1; i >= 0; i--) {
      const th = state.thieves[i];
      if (th.hitFlash > 0) th.hitFlash = Math.max(0, th.hitFlash - dt * 4);
      if (th.stealCD > 0) th.stealCD = Math.max(0, th.stealCD - dt);
      if (th.state !== 'defeated' && dist(pl.x, pl.y, th.x, th.y) <= 46 && pl.attackCD <= 0) {
        pl.attackCD = 0.45; pl.swingFlash = 1; pl.dir = Math.atan2(th.y - pl.y, th.x - pl.x);
        damageRaccoon(th, pl.x, pl.y);
      }
      if (th.state === 'defeated') {
        if (moveToward(th, SHOP_ENTRANCE_X, ROAD_RECT.y + 48, 175, dt) < 22) state.thieves.splice(i, 1);
        continue;
      }
      let near = null, minD = 95;
      const dPl = dist(pl.x, pl.y, th.x, th.y); if (dPl < minD) { minD = dPl; near = pl; }
      for (const su of secUnits) if (!su.offMap) { const ds = dist(su.x, su.y, th.x, th.y); if (ds < minD) { minD = ds; near = su; } }

      if (th.state === 'escaping') {
        const tx = SHOP_ENTRANCE_X, ty = ROAD_RECT.y + 45;
        moveToward(th, tx, ty, 132, dt);
        if (dist(th.x, th.y, tx, ty) < 24) {
          showToast(`🦝 哎呀！淘气浣熊抱着 ${th.stolen.length} 件美食溜走啦！`);
          pushSideAlert('raccoon_esc', 'danger', '🦝', '浣熊叼货逃跑了！', `抱走了 ${th.stolen.length} 件商品，建议雇佣保洁保安守店！`, SHOP_ENTRANCE_X, SHOP_RECT.y + 260, 7.5);
          state.thieves.splice(i, 1);
        }
      } else {
        const stocked = state.shelves.filter(s => s.unlocked && s.items.length > 0);
        if (!stocked.length || th.stolen.length >= th.targetLoot) { th.state = 'escaping'; continue; }
        let sh = stocked.find(s => s.id === th.targetShelfId);
        if (!sh) {
          const others = stocked.filter(s => s.id !== th.lastShelfId);
          sh = (others.length ? others : stocked)[Math.floor(Math.random() * (others.length || stocked.length))];
          th.targetShelfId = sh.id;
        }
        let vx = sh.cx - th.x, vy = (sh.cy + 24) - th.y;
        const d = Math.hypot(vx, vy) || 1; vx /= d; vy /= d;
        if (near) { const fx = th.x - near.x, fy = th.y - near.y, fd = Math.hypot(fx, fy) || 1; vx += (fx/fd)*0.85; vy += (fy/fd)*0.85; }
        const vl = Math.hypot(vx, vy) || 1;
        th.x += (vx / vl) * 112 * dt; th.y += (vy / vl) * 112 * dt; th.walkPhase += dt * 13;
        if (dist(th.x, th.y, sh.cx, sh.cy + 24) < 24 && th.stealCD <= 0 && sh.items.length > 0) {
          const item = sh.items.pop(); th.stolen.push(item); th.lastShelfId = sh.id; th.targetShelfId = null; th.stealCD = 0.85;
          addFloat(sh.cx, sh.cy - 18, `🦝 叼走 ${PRODUCTS[item].icon}`, '#ff8a80');
          if (th.stolen.length >= th.targetLoot) th.state = 'escaping';
        }
      }
    }

    for (let i = state.droppedLoot.length - 1; i >= 0; i--) {
      const dl = state.droppedLoot[i];
      if (dist(pl.x, pl.y, dl.x, dl.y) <= 40 && getTotalBagCount() < getMaxCargo()) {
        state.droppedLoot.splice(i, 1); pl.bag[dl.key]++; sfx.pop();
        addFloat(dl.x, dl.y - 16, `捡回 ${PRODUCTS[dl.key].icon}`, '#a8ff9e');
      }
    }
  }

  function performStreetAutoShout() {
    const pl = state.player; sfx.shout();
    soundWaves.push({ x: pl.x, y: pl.y, r: 22, maxR: SHOUT_RANGE, alpha: 0.95 });
    addFloat(pl.x, pl.y - 34, '📣 新鲜牧场特产来看看！', '#ffe066');
    let totalNew = 0;
    for (const p of state.passersby) {
      if (p.lured) continue;
      if (dist(pl.x, pl.y, p.x, p.y) <= SHOUT_RANGE) {
        if (Math.random() < 0.68) {
          p.lured = true; p.stopTimer = p.type === 'walk' ? 0.1 : 1.2; totalNew += p.riders;
          for (let i = 0; i < p.riders; i++) spawnCustomerEntering(p.x + (Math.random()*24-12), ROAD_RECT.y - 8 - i*6, false);
        }
      }
    }
    if (totalNew > 0) {
      const maxCust = getMaxShopCustomers();
      if (getActiveInShopCustomers() >= maxCust) showToast(`🏪 店内已满 ${maxCust}/${maxCust} 人！快结账、升级收银员或扩容商店！`);
      else showToast(`📣 街头吆喝招来 ${totalNew} 位顾客进店！`);
    }
  }

  function spawnGrassFieldAd() {
    if (state.onboardingStep < 3 || state.fieldAds.length >= 2) return;
    if (!checkAdQuota('field', true).ok) return;
    const ul = state.plots.filter(p => p.unlocked); if (!ul.length) return;
    const plot = ul[Math.floor(Math.random() * ul.length)];
    const ex = new Set(state.fieldAds.map(f => f.adDef.id));
    const pool = FIELD_AD_CATALOG.filter(a => !ex.has(a.id));
    const adDef = (pool.length ? pool : FIELD_AD_CATALOG)[Math.floor(Math.random() * (pool.length || FIELD_AD_CATALOG.length))];
    const life = MO.field_pickup_ads.lifetime_sec;
    state.fieldAds.push({ uid: 'fad_' + Math.random().toString(36).slice(2, 8), adDef, x: plot.x + 48 + Math.random() * (plot.w - 96), y: plot.y + 42 + Math.random() * (plot.h - 84), life, maxLife: life });
  }

  function spawnGrassParticles(x, y, color, count = 4) {
    for (let i = 0; i < count; i++) {
      const ang = Math.random() * 6.28, spd = 42 + Math.random() * 82;
      particles.push({ x, y, vx: Math.cos(ang)*spd, vy: Math.sin(ang)*spd - 44, rot: Math.random()*3.14, vrot: (Math.random()-0.5)*10, color, size: 4 + Math.random()*3, life: 0.48 + Math.random()*0.25, maxLife: 0.75 });
    }
  }

  // =========================================================================
  // 5. LIGHTWEIGHT 20:00 SETTLEMENT BANNER & MODALS
  // =========================================================================
  function performLightweightSettlement() {
    const wages = getTotalDailyWages();
    const rev = state.daily.revenue;
    const net = rev - wages;
    const npm = Math.round(net / (DAY_LENGTH / 60));
    checkStage2Gate();

    state.gold = Math.max(0, state.gold - wages);
    state.recentNetPerMin.push(Math.max(40, npm));
    if (state.recentNetPerMin.length > MO.offline_earnings.lookback_game_days) state.recentNetPerMin.shift();

    state.lastSettlement = {
      day: state.dayCount, revenue: rev, wages, net, npm, diamonds: state.daily.diamonds,
      sold: { ...state.daily.sold }, doubleClaimed: false
    };
    state.daily.revenue = 0; state.daily.diamonds = 0;
    for (const k in state.daily.sold) state.daily.sold[k] = 0;
    state.settledToday = true;
    sfx.coin();
    updateSettlementBannerUI();
    saveToStorage(SAVE_KEY_AUTO, true);
  }

  function isDoubleSettleAvailable() {
    const ls = state.lastSettlement;
    if (!ls || ls.doubleClaimed || ls.net <= 0) return false;
    if (ls.day === state.dayCount) return true; // tonight 20:00..24:00
    if (ls.day === state.dayCount - 1 && getDayProgressHour() <= TP.settlement_ui.double_profit_ad_expires_game_hour) return true;
    return false;
  }

  function updateSettlementBannerUI() {
    const bar = document.getElementById('settleBanner');
    const ls = state.lastSettlement;
    if (!ls || !isDoubleSettleAvailable()) { bar.classList.remove('show'); return; }
    bar.classList.add('show');
    document.getElementById('sbText').textContent =
      `📜 第${ls.day}天日结：日营${ls.revenue}G (最高${state.bestDailyRevenue}G) · 净利 ${ls.net>=0?'+':''}${ls.net}G`;
    const q = checkAdQuota('settlement_2x', false);
    const btn = document.getElementById('sbDoubleBtn');
    btn.textContent = q.ok ? `🎬 净利×2 领 +${ls.net}G` : `🎬 ${q.reason}`;
    btn.disabled = !q.ok;
  }

  function openDayDetailModal() {
    const ls = state.lastSettlement; if (!ls) return;
    dayEndOpen = true;
    document.getElementById('deBadge').textContent = `📜 第 ${ls.day} 天 20:00 日结明细`;
    const soldTags = [];
    for (const k in ls.sold) if (ls.sold[k] > 0) soldTags.push(`<span class="report-tag">${PRODUCTS[k].icon} ${PRODUCTS[k].name} ×${ls.sold[k]}</span>`);
    const isNewRecord = ls.revenue > 0 && ls.revenue >= state.bestDailyRevenue;
    document.getElementById('deBody').innerHTML = `
      <div class="report-sec"><h4>🛒 售出明细</h4><div class="report-grid">${soldTags.length ? soldTags.join('') : '<span class="report-tag">暂无</span>'}</div></div>
      <div class="report-sec">
        <div class="report-line"><span>💰 当日营业额</span><span class="pos">+${ls.revenue}G</span></div>
        <div class="report-line"><span>🏆 历史最高日营业额</span><span class="pos">${state.bestDailyRevenue}G${isNewRecord ? ' 🆕新纪录!' : ''}</span></div>
        <div class="report-line"><span>👷 雇员总日薪</span><span class="neg">-${ls.wages}G</span></div>
        <div class="report-line" style="border-top:1px dashed #cbb082;margin-top:4px;padding-top:4px;">
          <span>📈 单日净利润</span><span class="${ls.net>=0?'pos':'neg'}">${ls.net}G</span>
        </div>
        <div class="report-line"><span>💎 当日获钻</span><span class="gemtxt">+${ls.diamonds} 💎</span></div>
      </div>
      <div class="report-sec">
        <h4>🏆 第2关门槛：完成度 ${getStageCompletionPct()}%/${STAGE2_MIN_COMP}% · 最高日营业额 ${state.bestDailyRevenue}/${STAGE2_MIN_DAILY_REV}G</h4>
      </div>`;
    document.getElementById('dayEndModal').classList.add('open');
  }

  // =========================================================================
  // 6. INTERACTIVE PADS & MANAGEMENT MODALS
  // =========================================================================
  function isBottomSheetOpen() {
    return Boolean(benchOpen || whOpen || activeHelperRole || activePenKey || talentOpen);
  }
  function anyModalOpen() {
    return Boolean(activeModalAd || dayEndOpen || saveOpen || offlineOpen || isBottomSheetOpen());
  }
  function celebrateUpgrade(x, y, text) {
    spawnGrassParticles(x, y, '#ffe066', 12);
    spawnGrassParticles(x, y, '#9ae660', 8);
    addFloat(x, y - 24, text, '#ffe875');
  }

  function makeHelperPad(roleKey, x, y) {
    const cfg = HELPER_ROLES[roleKey], grp = state.helperGroups[roleKey];
    return {
      id: 'hm_' + roleKey, x, y, r: 25, icon: cfg.icon, label: cfg.name,
      sub: `${grp.count}/${cfg.maxCount}人`, cost: 0, color: '#2b6cb0',
      action: () => openHelperModal(roleKey)
    };
  }

  function generateWholesaleOrder() {
    const unlocked = [];
    for (const m of state.machines) if (m.unlocked) unlocked.push({ key: m.outKey, isProc: true });
    for (const p of state.pens) if (p.unlocked) unlocked.push({ key: p.prodKey, isProc: false });
    if (state.baler.outBuf > 0 || state.player.bag.hay_bale > 0) unlocked.push({ key: 'hay_bale', isProc: false });
    if (!unlocked.length) unlocked.push({ key: 'egg', isProc: false });

    // Pick 1 primary item (preferring processed/mid-high products) + optional 2nd item when >= 3 products unlocked
    const bagCap = getMaxCargo();
    const pool = [...unlocked];
    const items = [];
    const wantLines = pool.length >= 3 ? 2 : 1;
    for (let i = 0; i < wantLines && pool.length > 0; i++) {
      // Slight bias toward earlier entries (processed goods) on first line
      const pickIdx = i === 0 ? Math.floor(Math.random() * Math.min(pool.length, 3)) : Math.floor(Math.random() * pool.length);
      const chosen = pool.splice(pickIdx, 1)[0];
      const baseReq = chosen.isProc
        ? Math.max(3, Math.min(10, Math.round(bagCap * 0.22) + Math.floor(Math.random() * 3)))
        : Math.max(6, Math.min(16, Math.round(bagCap * 0.35) + Math.floor(Math.random() * 4)));
      items.push({ key: chosen.key, req: baseReq, got: 0 });
    }
    const toCfg = WD.targeted_orders || { gold_premium_mult: 1.15, full_order_gem_mult: 1.5 };
    return {
      items,
      goldMult: toCfg.gold_premium_mult || 1.15,
      gemMult: toCfg.full_order_gem_mult || 1.5
    };
  }

  function settleWholesaleTruck(isComplete) {
    const ord = state.truck.order;
    let totalVal = 0, totalQty = 0;
    if (ord && ord.items) {
      for (const it of ord.items) {
        if (it.got > 0) { totalQty += it.got; totalVal += it.got * getProductSellPrice(it.key); }
      }
    }
    if (totalQty > 0) {
      const df = WD.diamond_formula;
      const baseGems = Math.min(df.max_per_truck, Math.max(df.min_per_truck, Math.round(df.coeff * Math.pow(totalVal, df.exponent))));
      const starGemMult = getRanchStarCfg().truck_gem_mult || 1.0;
      const orderGemMult = isComplete ? (ord.gemMult || 1.5) : 1.0;
      const gems = Math.max(1, Math.round(baseGems * orderGemMult * starGemMult * (state.truck.doubleNext ? 2 : 1)));
      const goldPay = Math.round(totalVal * (isComplete ? (ord.goldMult || 1.15) : 1.0));
      state.gold += goldPay;
      recordSale(null, 0, goldPay);
      state.diamonds += gems; state.daily.diamonds += gems;
      if (isComplete) state.lifetimeTruckOrders = (state.lifetimeTruckOrders || 0) + 1;
      state.truck.doubleNext = false; state.truck.todayCount++;
      sfx.gem(); saveToStorage(SAVE_KEY_AUTO, true);
      celebrateUpgrade(TRUCK_DROP_POS.x, TRUCK_DROP_POS.y - 24, isComplete ? `🚚 整单完结 +${goldPay}G +${gems}💎！` : `🚚 部分结算 +${goldPay}G +${gems}💎`);
      showToast(isComplete
        ? `🚚💎 定向批量收购完单！享 1.15× 溢价 +${goldPay}G 与 1.5× 钻石 +${gems}💎！`
        : `🚚 采购车时间到离站，已按已装货物结算 +${goldPay}G & +${gems}💎！`);
    }
    state.truck.state = 'away';
    state.truck.cd = state.truck.maxCD;
    state.truck.order = generateWholesaleOrder();
  }

  function getActivePads() {
    const pads = [];
    // Tasks 0..2 (first 3 minutes): hide all secondary pads so the player focuses purely on mow -> egg -> sell!
    if (!state.freeExploreUnlocked && state.questIdx < 3 && state.onboardingStep < 3) return pads;
    const ch = getActiveChapter();

    // Grass plots: Plot 2 reveals in Ch.2+, Plots 3-4 reveal in Ch.5+
    for (const pl of state.plots) {
      const reqCh = pl.id === 1 ? 2 : 5;
      if (!pl.unlocked && (ch >= reqCh) && (pl.id === 0 || state.plots[pl.id - 1].unlocked)) {
        pads.push({
          id: 'plot_' + pl.id, x: pl.x + pl.w / 2, y: pl.y + pl.h / 2, r: 32, icon: '🌱',
          label: pl.name, sub: `${pl.cost}G`, cost: pl.cost, color: '#4c9a3d',
          action: () => { pl.unlocked = true; sfx.upgrade(); saveToStorage(SAVE_KEY_AUTO, true); addFloat(pl.x + pl.w/2, pl.y + pl.h/2, `解锁 ${pl.name}！`, '#b7f58c'); }
        });
      }
    }
    // Grass Quality Pavilion reveals in Ch.4+ (or if already upgraded)
    if (state.grassLv < GRASS_QUALITIES.length && (ch >= 4 || state.grassLv > 1)) {
      const nq = GRASS_QUALITIES[state.grassLv];
      pads.push({
        id: 'grass_qual', x: PAVILION_POS.x, y: PAVILION_POS.y, r: 28, icon: nq.icon,
        label: `草质Lv.${nq.lv}`, sub: `${nq.cost}G`, cost: nq.cost, color: '#5d9e38',
        action: () => { state.grassLv++; resyncGrassMaxHP(); sfx.upgrade(); saveToStorage(SAVE_KEY_AUTO, true); showToast(`🌿 升至 ${nq.name}！手割单棵产 ${nq.yield} 草，全售价 ×${nq.valMult}`); }
      });
    }
    if (ch >= 3 || state.helperGroups.mower.count > 0) pads.push(makeHelperPad('mower', MOWER_HELPER_POS.x, MOWER_HELPER_POS.y));
    if (ch >= 5 || state.helperGroups.vet.count > 0) pads.push(makeHelperPad('vet', VET_HELPER_POS.x, VET_HELPER_POS.y));
    pads.push({ id: 'bench', x: BENCH_POS.x, y: BENCH_POS.y + 44, r: 26, icon: '🚜', label: '收割机车库', sub: `T${getMowerTier()} 改装升级`, cost: 0, color: '#d87a16', action: openBenchModal });

    // Baler & Warehouse reveal in Ch.2+
    if (ch >= 2 || state.baler.level > 1) {
      if (state.baler.level < BALER_LEVELS.length) {
        const nb = BALER_LEVELS[state.baler.level];
        pads.push({
          id: 'upg_baler', x: BALER_UPG_POS.cx, y: BALER_UPG_POS.cy, r: 23, icon: '🌾',
          label: `打包Lv.${nb.lv}`, sub: `${nb.cost}G`, cost: nb.cost, color: '#d4872c',
          action: () => { state.baler.level++; sfx.upgrade(); saveToStorage(SAVE_KEY_AUTO, true); showToast(`🌾 打包机升至 Lv.${nb.lv}！草仓 ${nb.hopperCap}`); }
        });
      }
      pads.push({
        id: 'wh_deposit', x: WH_DEPOSIT_POS.x, y: WH_DEPOSIT_POS.y, r: 24, icon: '📥',
        label: '存产物', sub: '入仓库', cost: 0, color: '#8c5a2b',
        action: () => { const n = depositPlayerToWarehouse(); if (n > 0) { sfx.pop(); addFloat(WH_DEPOSIT_POS.x, WH_DEPOSIT_POS.y - 24, `📥 存入 ${n} 件`, '#ffe082'); } else showToast('产物背包为空或仓库已满！'); }
      });
      pads.push({ id: 'wh_manage', x: WH_MANAGE_POS.x, y: WH_MANAGE_POS.y, r: 24, icon: '📤', label: '仓库管理', sub: `${getWarehouseTotal()}/${state.warehouse.cap}`, cost: 0, color: '#a86420', action: openWarehouseModal });
    }

    const sheepPen = state.pens.find(p => p.key === 'sheep');
    for (const pen of state.pens) {
      const fp = pen.footprint;
      if (!pen.unlocked) {
        if (pen.key === 'sheep' && ch < 4) continue;
        if (pen.key === 'cow' && (ch < 5 || (sheepPen && !sheepPen.unlocked))) continue;
        pads.push({
          id: 'unlock_' + pen.key, x: fp.x + fp.w / 2, y: fp.y + fp.h / 2, r: 34, icon: pen.animalIcon,
          label: `解锁${pen.name}`, sub: `${pen.unlockCost}G`, cost: pen.unlockCost, color: '#d4872c',
          action: () => { pen.unlocked = true; pen.troughGrass = 16; spawnAnimalInPen(pen); spawnAnimalInPen(pen); sfx.upgrade(); saveToStorage(SAVE_KEY_AUTO, true); showToast(`${pen.animalIcon} ${pen.name} 已开放！`); }
        });
      } else {
        pads.push({
          id: 'pm_' + pen.key, x: pen.managePad.cx, y: pen.managePad.cy, r: 23, icon: pen.animalIcon,
          label: `${pen.name}升级`, sub: '动物/围栏', cost: 0, color: '#6d4c41',
          action: () => openPenModal(pen.key)
        });
        if (pen.troughLv < pen.troughCaps.length - 1) {
          const tc = pen.troughCosts[pen.troughLv];
          pads.push({
            id: 'trough_' + pen.key, x: pen.troughPad.cx, y: pen.troughPad.cy, r: 17, compact: true,
            icon: '🪵', label: `槽Lv${pen.troughLv + 2}`, sub: `${tc}G`, cost: tc, color: '#8c6239',
            action: () => {
              pen.troughLv++; sfx.upgrade(); saveToStorage(SAVE_KEY_AUTO, true);
              celebrateUpgrade(pen.troughPos.cx, pen.troughPos.cy, `🪵 食槽Lv.${pen.troughLv + 1} (${pen.troughCaps[pen.troughLv]})！`);
            }
          });
        }
      }
    }

    // Separate ground pads to build & upgrade processing machines (Bakery in Ch.2+, Loom in Ch.4+, Cheese in Ch.5+)
    for (const m of state.machines) {
      const parentPen = state.pens.find(p => p.key === m.penKey);
      if (!parentPen || !parentPen.unlocked) continue;
      const mReqCh = m.key === 'bakery' ? 2 : (m.key === 'loom' ? 4 : 5);
      if (!m.unlocked && ch < mReqCh) continue;
      if (!m.unlocked) {
        pads.push({
          id: 'unlock_m_' + m.key, x: m.cx, y: m.cy, r: 28, icon: m.icon,
          label: `建${m.name}`, sub: `${m.unlockCost}G`, cost: m.unlockCost, color: '#c47b27',
          action: () => {
            m.unlocked = true; sfx.upgrade(); saveToStorage(SAVE_KEY_AUTO, true);
            celebrateUpgrade(m.cx, m.cy, `✨ ${m.name}建成！`);
            showToast(`${m.icon} ${m.name}已建成！2${PRODUCTS[m.inKey].icon}→1${m.outIcon}（站圈0.95s投料）`);
          }
        });
      } else if (m.level < 3) {
        const c = m.upgCosts[m.level - 1];
        pads.push({
          id: 'upg_m_' + m.key, x: m.upgPad.cx, y: m.upgPad.cy, r: 21, icon: '⬆️',
          label: `${m.name}Lv.${m.level + 1}`, sub: `${c}G`, cost: c, color: '#7e57c2',
          action: () => {
            m.level++; sfx.upgrade(); saveToStorage(SAVE_KEY_AUTO, true);
            celebrateUpgrade(m.cx, m.cy, `⬆️ ${m.name} Lv.${m.level}！`);
            showToast(`${m.icon} ${m.name}升至 Lv.${m.level}（速度 +65%，料斗 ${m.hopperCaps[m.level - 1]}）`);
          }
        });
      }
    }

    if (ch >= 4 || state.helperGroups.workshop.count > 0) pads.push(makeHelperPad('workshop', WORKSHOP_HELPER_POS.x, WORKSHOP_HELPER_POS.y));
    for (const s of state.shelves) {
      // Shelf #2 in Ch.1+, #3 in Ch.3+, #4 in Ch.4+, #5-6 in Ch.5+
      const sReqCh = s.id === 1 ? 1 : (s.id === 2 ? 3 : (s.id === 3 ? 4 : 5));
      if (!s.unlocked && ch >= sReqCh) {
        pads.push({
          id: 'shelf_' + s.id, x: s.cx, y: s.cy, r: 26, icon: '🪵', label: `货架#${s.id + 1}`, sub: `${s.cost}G`, cost: s.cost, color: '#d4872c',
          action: () => { s.unlocked = true; sfx.upgrade(); saveToStorage(SAVE_KEY_AUTO, true); showToast(`🪵 货架 #${s.id + 1} 已启用！`); }
        });
      }
    }
    if (ch >= 3 || state.helperGroups.security.count > 0) pads.push(makeHelperPad('security', SECURITY_HELPER_POS.x, SECURITY_HELPER_POS.y));
    if (ch >= 3 || state.helperGroups.cashier.count > 0) pads.push(makeHelperPad('cashier', CASHIER_HELPER_POS.x, CASHIER_HELPER_POS.y));
    const scCfg = getShopCapCfg();
    if (state.shopCapLv < scCfg.max_lv && (ch >= 3 || state.shopCapLv > 1)) {
      const scCost = scCfg.upgrade_costs[state.shopCapLv];
      const nextCap = scCfg.caps[state.shopCapLv];
      pads.push({
        id: 'shop_cap', x: SHOP_CAP_PAD_POS.cx, y: SHOP_CAP_PAD_POS.cy, r: 17, compact: true,
        icon: '👥', label: `扩容${nextCap}人`, sub: `${scCost}G`, cost: scCost, color: '#1e88e5',
        action: () => {
          state.shopCapLv++; sfx.upgrade(); saveToStorage(SAVE_KEY_AUTO, true);
          celebrateUpgrade(CASHIER_POS.x, CASHIER_POS.y - 18, `👥 商店扩容至 ${getMaxShopCustomers()} 人！`);
          showToast(`🏪 商店排队容量升至 Lv.${state.shopCapLv}，最多可容纳 ${getMaxShopCustomers()} 位顾客！`);
        }
      });
    }
    if (ch >= 4 || state.diamonds > 0) {
      pads.push({ id: 'talent', x: TALENT_PAD_POS.x, y: TALENT_PAD_POS.y, r: 25, icon: '💎', label: '永久天赋', sub: `${state.diamonds}💎`, cost: 0, color: '#0096c7', action: openTalentModal });
    }

    for (const ad of STATIC_AD_PADS) {
      if (ad.id === 'tour_bus' && ch < 3) continue;
      if (ad.id === 'wholesale_2x' && !isTruckUnlocked()) continue;
      const q = checkAdQuota(ad.id, false);
      pads.push({
        id: 'ad_' + ad.id, x: ad.cx, y: ad.cy, r: 25, icon: ad.icon, label: ad.label,
        sub: q.ok ? `🎬 余${q.left}次` : '⏳冷却/上限', cost: 0, color: '#e69d1f', isAd: true,
        action: () => openAdModal(ad, null)
      });
    }
    if (ch >= 3) {
      for (const fad of state.fieldAds) {
        pads.push({
          id: fad.uid, x: fad.x, y: fad.y, r: 28, icon: fad.adDef.icon, label: fad.adDef.label,
          sub: `🎬 ${Math.ceil(fad.life)}s`, cost: 0, color: fad.adDef.color, isAd: true, isFieldAd: true, fieldAdRef: fad,
          action: () => openAdModal(fad.adDef, fad.uid)
        });
      }
    }
    return pads;
  }

  function openBenchModal() {
    if (anyModalOpen() || (padInteractCD.bench || 0) > 0) return;
    benchOpen = true; renderBenchModal(); document.getElementById('benchModal').classList.add('open');
  }
  function closeBenchModal() { benchOpen = false; padInteractCD.bench = 3.0; document.getElementById('benchModal').classList.remove('open'); }
  function renderBenchModal() {
    const m = state.mower, list = document.getElementById('benchList');
    const tc = getMowerTierCfg();
    const tEl = document.getElementById('benchTitle');
    const sEl = document.getElementById('benchSub');
    if (tEl) tEl.textContent = `🚜 收割机改装车库 · T${tc.tier} ${tc.name}`;
    if (sEl) sEl.textContent = `车速 +${Math.round((TP.mower_mount_speed_mult - 1 + tc.speed_bonus) * 100)}% · 切割间隔 ${tc.tick_sec.toFixed(2)}s（升刀片与半径自动进化车型）`;
    const rows = [
      { key: 'atkLv', max: MB.atk.max_lv, title: `⚔️ 对位刀片 Lv.${m.atkLv}/${MB.atk.max_lv}`,
        desc: `伤害 ${MB.atk.paired_hp_values[m.atkLv-1]} (一刀秒 Lv.${m.atkLv} 牧草)`,
        cost: m.atkLv < MB.atk.max_lv ? Math.round(MB.atk.cost_base * Math.pow(MB.atk.cost_mult, m.atkLv - 1)) : 0 },
      { key: 'radLv', max: MB.radius.max_lv, title: `⭕ 割草半径 Lv.${m.radLv}/${MB.radius.max_lv}`,
        desc: `当前半径 ${getMowerRadius()}px`,
        cost: m.radLv < MB.radius.max_lv ? Math.round(MB.radius.cost_base * Math.pow(MB.radius.cost_mult, m.radLv - 1)) : 0 },
      { key: 'grassBinLv', max: MB.grass_bin.max_lv, title: `🌿 独立草箱 Lv.${m.grassBinLv}/${MB.grass_bin.max_lv}`,
        desc: `专装鲜草 · 上限 ${getMaxGrassBin()} 份`,
        cost: m.grassBinLv < MB.grass_bin.max_lv ? (MB.grass_bin.upgrade_costs ? MB.grass_bin.upgrade_costs[m.grassBinLv - 1] : Math.round(MB.grass_bin.cost_base * Math.pow(MB.grass_bin.cost_mult, m.grassBinLv - 1))) : 0 },
      { key: 'cargoLv', max: MB.product_bag.max_lv, title: `🎒 产物背包 Lv.${m.cargoLv}/${MB.product_bag.max_lv}`,
        desc: `专装农牧成品 · 上限 ${getMaxCargo()} 件`,
        cost: m.cargoLv < MB.product_bag.max_lv ? (MB.product_bag.upgrade_costs ? MB.product_bag.upgrade_costs[m.cargoLv - 1] : Math.round(MB.product_bag.cost_base * Math.pow(MB.product_bag.cost_mult, m.cargoLv - 1))) : 0 }
    ];
    list.innerHTML = '';
    for (const r of rows) {
      const maxed = m[r.key] >= r.max;
      const div = document.createElement('div'); div.className = 'row-card';
      div.innerHTML = `<div><b>${r.title}</b><small>${r.desc}</small></div>`;
      const btn = document.createElement('button'); btn.className = 'btn-green';
      btn.textContent = maxed ? '已满级' : `升级 ${r.cost}G`;
      btn.disabled = maxed || state.gold < r.cost;
      btn.addEventListener('click', () => {
        if (maxed || state.gold < r.cost) return;
        const oldTier = getMowerTier();
        state.gold -= r.cost; m[r.key]++; initAudio(); sfx.upgrade();
        const newTc = getMowerTierCfg();
        if (newTc.tier > oldTier) {
          celebrateUpgrade(BENCH_POS.x, BENCH_POS.y - 6, `🚜 进化！T${newTc.tier} ${newTc.name}！`);
          showToast(`🚜 收割机进化为 T${newTc.tier}「${newTc.name}」！外观、刀盘与移速全面升级！`);
        } else {
          celebrateUpgrade(BENCH_POS.x, BENCH_POS.y - 6, `✨ ${r.title.split(' ')[1]} 升级！`);
        }
        saveToStorage(SAVE_KEY_AUTO, true); renderBenchModal();
      });
      div.appendChild(btn); list.appendChild(div);
    }
  }

  function openPenModal(penKey) {
    if (anyModalOpen() || (padInteractCD['pm_' + penKey] || 0) > 0) return;
    activePenKey = penKey; renderPenModal(); document.getElementById('penModal').classList.add('open');
  }
  function closePenModal() {
    if (!activePenKey) return;
    padInteractCD['pm_' + activePenKey] = 2.8; activePenKey = null;
    document.getElementById('penModal').classList.remove('open');
  }
  function renderPenModal() {
    const pen = state.pens.find(p => p.key === activePenKey); if (!pen) return;
    const r = getPenRect(pen);
    const rKey = 'pen_' + pen.key, hCfg = HELPER_ROLES[rKey], hGrp = state.helperGroups[rKey];
    const cap = pen.sizes[pen.level].cap;
    document.getElementById('pmTitle').textContent = `${pen.animalIcon} ${pen.name}升级 (${pen.animals.length}/${cap}只)`;
    document.getElementById('pmDesc').textContent = `单餐固耗 ${pen.grassPerMeal} 草（升产量不加耗草）· 加工机在上方地面踩圈解锁`;

    const list = document.getElementById('pmList'); list.innerHTML = '';
    const addCard = (title, desc, btnTxt, disabled, fn) => {
      const div = document.createElement('div'); div.className = 'row-card';
      div.innerHTML = `<div><b>${title}</b><small>${desc}</small></div>`;
      const btn = document.createElement('button'); btn.className = 'btn-green'; btn.textContent = btnTxt; btn.disabled = disabled;
      btn.addEventListener('click', () => { fn(); initAudio(); sfx.upgrade(); saveToStorage(SAVE_KEY_AUTO, true); renderPenModal(); });
      div.appendChild(btn); list.appendChild(div);
    };

    // Exactly 3 concise animal-pen cards in a single compact row (Trough & Machines are on ground pads!)
    const aniCost = Math.round(pen.animalBaseCost * Math.pow(pen.animalCostMult, Math.max(0, pen.animals.length - 1)));
    addCard(`${pen.animalIcon} 添置 (${pen.animals.length}/${cap})`, `入栏产出`,
      pen.animals.length >= cap ? '满栏' : `${aniCost}G`, pen.animals.length >= cap || state.gold < aniCost,
      () => { state.gold -= aniCost; spawnAnimalInPen(pen); celebrateUpgrade(r.x + r.w / 2, r.y + r.h / 2, `+1 ${pen.animalIcon}！`); });

    const expCost = pen.level < 2 ? pen.expandCosts[pen.level] : 0;
    addCard(`📐 围栏 Lv.${pen.level + 1}/3`, `上限 ${cap} 只`,
      pen.level >= 2 ? '满级' : `${expCost}G`, pen.level >= 2 || state.gold < expCost,
      () => { state.gold -= expCost; pen.level++; const nr = getPenRect(pen); celebrateUpgrade(nr.x + nr.w / 2, nr.y + nr.h / 2, `📐 围栏扩建 Lv.${pen.level + 1}！`); });

    const qCost = pen.qtyLv < 4 ? pen.qtyCosts[pen.qtyLv - 1] : 0;
    addCard(`📦 产量 ×${pen.qtyLv}/4`, `固耗${pen.grassPerMeal}草`,
      pen.qtyLv >= 4 ? '满级' : `${qCost}G`, pen.qtyLv >= 4 || state.gold < qCost,
      () => { state.gold -= qCost; pen.qtyLv++; celebrateUpgrade(r.x + r.w / 2, r.y + r.h / 2, `📦 产量升至 ×${pen.qtyLv}！`); });

    // Slim 1-line footer for dedicated pen helper (hire & speed)
    const bar = document.getElementById('pmHelperBar'); bar.innerHTML = '';
    const info = document.createElement('span');
    info.textContent = `${hCfg.icon} ${hCfg.name} ${hGrp.count}/${hCfg.maxCount}人 (日薪${hCfg.wage}G)`;
    const wrap = document.createElement('div'); wrap.style.display = 'flex'; wrap.style.gap = '5px';

    const hireCost = Math.round(hCfg.baseHire * Math.pow(HP.hire_cost_mult, hGrp.count));
    const bHire = document.createElement('button'); bHire.className = 'btn-green';
    bHire.textContent = hGrp.count >= hCfg.maxCount ? '已满编' : `雇佣 ${hireCost}G`;
    bHire.disabled = hGrp.count >= hCfg.maxCount || state.gold < hireCost;
    bHire.onclick = () => {
      state.gold -= hireCost; hGrp.count++; spawnHelperUnit(rKey);
      initAudio(); sfx.upgrade(); celebrateUpgrade(r.x + 48, r.y + r.h / 2, `🧑‍🌾 +1 ${hCfg.name}！`);
      saveToStorage(SAVE_KEY_AUTO, true); renderPenModal();
    };
    wrap.appendChild(bHire);

    if (hGrp.count > 0) {
      const spdCost = Math.round(hCfg.baseSpdCost * Math.pow(HP.speed_cost_mult, hGrp.speedLv - 1));
      const bSpd = document.createElement('button'); bSpd.className = 'btn-gem';
      bSpd.textContent = hGrp.speedLv >= HP.speed_max_lv ? '满速' : `移速Lv.${hGrp.speedLv + 1} ${spdCost}G`;
      bSpd.disabled = hGrp.speedLv >= HP.speed_max_lv || state.gold < spdCost;
      bSpd.onclick = () => {
        state.gold -= spdCost; hGrp.speedLv++;
        initAudio(); sfx.upgrade(); celebrateUpgrade(r.x + 48, r.y + r.h / 2, `⚡ ${hCfg.name} Lv.${hGrp.speedLv}！`);
        saveToStorage(SAVE_KEY_AUTO, true); renderPenModal();
      };
      wrap.appendChild(bSpd);
    }
    bar.appendChild(info); bar.appendChild(wrap);
  }

  function openHelperModal(roleKey) {
    if (anyModalOpen() || (padInteractCD['hm_' + roleKey] || 0) > 0) return;
    activeHelperRole = roleKey; renderHelperModal(); document.getElementById('helperModal').classList.add('open');
  }
  function closeHelperModal() {
    if (!activeHelperRole) return;
    padInteractCD['hm_' + activeHelperRole] = 2.8; activeHelperRole = null;
    document.getElementById('helperModal').classList.remove('open');
  }
  function renderHelperModal() {
    const rKey = activeHelperRole, cfg = HELPER_ROLES[rKey], grp = state.helperGroups[rKey];
    document.getElementById('hmTitle').textContent = `${cfg.icon} ${cfg.name} (${grp.count}/${cfg.maxCount}人)`;
    document.getElementById('hmDesc').textContent = `${cfg.desc}（基础日薪 ${cfg.wage}G/人，天赋减免后 ${Math.round(cfg.wage * (1 - state.talents.wage * 0.1))}G/人）`;
    const list = document.getElementById('hmList'); list.innerHTML = '';

    const hireCost = Math.round(cfg.baseHire * Math.pow(HP.hire_cost_mult, grp.count));
    const d1 = document.createElement('div'); d1.className = 'row-card';
    d1.innerHTML = `<div><b>➕ 增聘 ${cfg.name} (${grp.count}/${cfg.maxCount})</b><small>08:00 上班，20:00 下班</small></div>`;
    const b1 = document.createElement('button'); b1.className = 'btn-green';
    b1.textContent = grp.count >= cfg.maxCount ? '已满编' : `雇佣 ${hireCost}G`;
    b1.disabled = grp.count >= cfg.maxCount || state.gold < hireCost;
    b1.addEventListener('click', () => {
      state.gold -= hireCost; grp.count++; spawnHelperUnit(rKey);
      initAudio(); sfx.upgrade(); saveToStorage(SAVE_KEY_AUTO, true); renderHelperModal();
    });
    d1.appendChild(b1); list.appendChild(d1);

    const spdCost = Math.round(cfg.baseSpdCost * Math.pow(HP.speed_cost_mult, grp.speedLv - 1));
    const d2 = document.createElement('div'); d2.className = 'row-card';
    d2.innerHTML = `<div><b>⚡ 行动速度 Lv.${grp.speedLv}/${HP.speed_max_lv}</b><small>移速与作业效率 +${(grp.speedLv - 1) * 28}%</small></div>`;
    const b2 = document.createElement('button'); b2.className = 'btn-green';
    b2.textContent = grp.speedLv >= HP.speed_max_lv ? '已满级' : `升级 ${spdCost}G`;
    b2.disabled = grp.count === 0 || grp.speedLv >= HP.speed_max_lv || state.gold < spdCost;
    b2.addEventListener('click', () => {
      state.gold -= spdCost; grp.speedLv++;
      initAudio(); sfx.upgrade(); saveToStorage(SAVE_KEY_AUTO, true); renderHelperModal();
    });
    d2.appendChild(b2); list.appendChild(d2);

    if (rKey === 'cashier') {
      const scCfg = getShopCapCfg();
      const maxed = state.shopCapLv >= scCfg.max_lv;
      const scCost = maxed ? 0 : scCfg.upgrade_costs[state.shopCapLv];
      const nextCap = maxed ? getMaxShopCustomers() : scCfg.caps[state.shopCapLv];
      const d3 = document.createElement('div'); d3.className = 'row-card';
      d3.innerHTML = `<div><b>👥 商店排队上限 Lv.${state.shopCapLv}/${scCfg.max_lv}</b><small>当前上限 ${getMaxShopCustomers()} 人${maxed ? '（已满级）' : ` → 升至 ${nextCap} 人`}</small></div>`;
      const b3 = document.createElement('button'); b3.className = 'btn-green';
      b3.textContent = maxed ? '已满级' : `扩容 ${scCost}G`;
      b3.disabled = maxed || state.gold < scCost;
      b3.addEventListener('click', () => {
        if (maxed || state.gold < scCost) return;
        state.gold -= scCost; state.shopCapLv++;
        initAudio(); sfx.upgrade();
        celebrateUpgrade(CASHIER_POS.x, CASHIER_POS.y - 18, `👥 商店扩容至 ${getMaxShopCustomers()} 人！`);
        saveToStorage(SAVE_KEY_AUTO, true); renderHelperModal();
      });
      d3.appendChild(b3); list.appendChild(d3);
    }
  }

  function openWarehouseModal() {
    if (anyModalOpen() || (padInteractCD.wh_manage || 0) > 0) return;
    whOpen = true; renderWarehouseModal(); document.getElementById('warehouseModal').classList.add('open');
  }
  function closeWarehouseModal() { whOpen = false; padInteractCD.wh_manage = 2.8; document.getElementById('warehouseModal').classList.remove('open'); }
  function renderWarehouseModal() {
    const wh = state.warehouse;
    document.getElementById('whTitle').textContent = `牧场仓库 Lv.${wh.level} (${getWarehouseTotal()}/${wh.cap})`;
    const upgCost = Math.round(SE.warehouse.upgrade_cost_base * Math.pow(SE.warehouse.upgrade_cost_mult, wh.level - 1));
    const upgBtn = document.getElementById('whUpgradeCapBtn');
    upgBtn.textContent = `📦 扩容 +${SE.warehouse.cap_step} (${upgCost}G)`;
    upgBtn.disabled = state.gold < upgCost;
    const list = document.getElementById('whList'); list.innerHTML = '';
    for (const k in PRODUCTS) {
      const cnt = wh.items[k] || 0;
      const div = document.createElement('div'); div.className = 'row-card';
      div.innerHTML = `<div><b>${PRODUCTS[k].icon} ${PRODUCTS[k].name} ×${cnt}</b><small>单价 ${getProductSellPrice(k)}G</small></div>`;
      const takeBtn = document.createElement('button'); takeBtn.className = 'btn-green'; takeBtn.textContent = '取出到背包';
      takeBtn.disabled = cnt <= 0 || getTotalBagCount() >= getMaxCargo();
      takeBtn.addEventListener('click', () => {
        const take = Math.min(getMaxCargo() - getTotalBagCount(), wh.items[k]);
        if (take <= 0) return;
        wh.items[k] -= take; state.player.bag[k] += take; sfx.pop(); renderWarehouseModal();
      });
      div.appendChild(takeBtn); list.appendChild(div);
    }
  }

  function openTalentModal() {
    if (anyModalOpen() || (padInteractCD.talent || 0) > 0) return;
    talentOpen = true; renderTalentModal(); document.getElementById('talentModal').classList.add('open');
  }
  function closeTalentModal() { talentOpen = false; padInteractCD.talent = 2.5; document.getElementById('talentModal').classList.remove('open'); }
  function renderTalentModal() {
    document.getElementById('tlTitle').textContent = `500钻跨关永久天赋 · 当前 ${state.diamonds} 💎`;
    const list = document.getElementById('tlList'); list.innerHTML = '';
    for (const t of DIAMOND_TALENTS) {
      const lv = state.talents[t.key], maxed = lv >= t.maxLv, cost = maxed ? 0 : t.costs[lv];
      const div = document.createElement('div'); div.className = 'row-card';
      div.innerHTML = `<div><b>${t.name} (Lv.${lv}/${t.maxLv})</b><small>${t.desc}</small></div>`;
      const btn = document.createElement('button'); btn.className = 'btn-gem';
      btn.textContent = maxed ? '已满级' : `升级 ${cost}💎`;
      btn.disabled = maxed || state.diamonds < cost;
      btn.addEventListener('click', () => {
        if (maxed || state.diamonds < cost) return;
        state.diamonds -= cost; state.talents[t.key]++;
        initAudio(); sfx.gem(); saveToStorage(SAVE_KEY_AUTO, true); renderTalentModal();
      });
      div.appendChild(btn); list.appendChild(div);
    }
  }

  function openAdModal(adDef, fieldUid) {
    const key = fieldUid || ('ad_' + adDef.id);
    if (anyModalOpen() || (padInteractCD[key] || 0) > 0) return;
    const isField = Boolean(fieldUid);
    if (adDef.id === 'tour_bus') {
      const h = getDayProgressHour();
      const [hMin, hMax] = MO.main_rewarded_ads.tour_bus.allowed_game_hours;
      if (h < hMin || h > hMax) {
        padInteractCD[key] = 3.0;
        showToast(`🚌 旅游团大巴仅限白天 ${hMin}:00–${hMax}:00 召唤！`);
        return;
      }
    }
    if (adDef.id === 'wholesale_2x' && state.truck.todayCount >= WD.max_trucks_per_game_day) {
      padInteractCD[key] = 3.0;
      showToast(`🚚 今日采购车班次已满 (${WD.max_trucks_per_game_day}/${WD.max_trucks_per_game_day})，明早再来！`);
      return;
    }
    const q = checkAdQuota(isField ? key : adDef.id, isField);
    if (!q.ok) { padInteractCD[key] = 3.0; showToast(`⏳ ${q.reason}`); return; }

    activeModalAd = { adDef, fieldUid, isField, cdKey: key };
    document.getElementById('adBadge').textContent = `🎬 激励视频位 · 今日剩余 ${q.left}/${q.cap} 次`;
    document.getElementById('adTitle').textContent = `${adDef.icon} ${adDef.title}`;
    document.getElementById('adDesc').textContent = adDef.desc;
    document.getElementById('adModal').classList.add('open');
  }
  function closeAdModal(confirmed) {
    if (!activeModalAd) return;
    const { adDef, fieldUid, isField, cdKey } = activeModalAd; activeModalAd = null;
    document.getElementById('adModal').classList.remove('open');
    padInteractCD[cdKey] = 3.5;
    if (!confirmed) return;
    initAudio(); sfx.upgrade();
    consumeAdQuota(isField ? fieldUid : adDef.id, isField);
    if (fieldUid) {
      const idx = state.fieldAds.findIndex(f => f.uid === fieldUid);
      if (idx >= 0) state.fieldAds.splice(idx, 1);
    }
    if (adDef.id === 'speed') { state.buffs.speed = adDef.duration; showToast('⚡ 极速疾跑已激活 (180秒)！'); }
    else if (adDef.id === 'drone') { state.buffs.drone = adDef.duration; showToast('🛸 自动割草无人机起飞 (180秒)！'); }
    else if (adDef.id === 'frenzy') { state.buffs.frenzy = adDef.duration; showToast('🔥 狂暴刀片已激活 (60秒)！'); }
    else if (adDef.id === 'tour_bus') {
      // Strictly NO game clock mutation!
      state.touristBus = { x: 60, y: ROAD_RECT.y + 185, phase: 'arrive', timer: 0, dropped: 0 };
      showToast('🚌 旅游观光大巴正在进站（14位游客）！');
    } else if (adDef.id === 'wholesale_2x') {
      state.truck.state = 'ready'; state.truck.stayLeft = state.truck.maxStay; state.truck.cd = 0; state.truck.doubleNext = true;
      showToast('💎 批发采购车已立刻停靠，本车钻石 ×2！');
    }
  }

  function openSaveModal() {
    if (anyModalOpen()) return;
    saveOpen = true; renderSaveModal(); document.getElementById('saveModal').classList.add('open');
  }
  function closeSaveModal() { saveOpen = false; document.getElementById('saveModal').classList.remove('open'); }
  function renderSaveModal() {
    document.getElementById('saveStatusDesc').textContent =
      `第 ${state.dayCount} 天 · ${state.gold}G · 💎${state.diamonds} · 完成度 ${getStageCompletionPct()}%` +
      (lastSavedAt ? `（自动保存：${lastSavedAt}）` : '');
    const list = document.getElementById('saveSlotsList'); list.innerHTML = '';
    for (let slot = 1; slot <= 3; slot++) {
      const saved = loadFromStorage(SAVE_KEY_SLOT(slot));
      const div = document.createElement('div'); div.className = 'row-card';
      const info = saved && saved.meta ? `第${saved.meta.day}天 · ${saved.meta.gold}G · 💎${saved.meta.diamonds} · ${saved.meta.pct}%` : '空槽位';
      div.innerHTML = `<div><b>🗂️ 测试槽位 ${slot}</b><small>${info}</small></div>`;
      const wrap = document.createElement('div'); wrap.style.display = 'flex'; wrap.style.gap = '6px';
      const bS = document.createElement('button'); bS.className = 'btn-green'; bS.textContent = '存入';
      bS.onclick = () => { saveToStorage(SAVE_KEY_SLOT(slot), false); sfx.upgrade(); renderSaveModal(); };
      const bL = document.createElement('button'); bL.className = 'btn-gem'; bL.textContent = '读取'; bL.disabled = !saved;
      bL.onclick = () => { if (saved && applyGameState(saved)) { saveToStorage(SAVE_KEY_AUTO, true); sfx.pop(); closeSaveModal(); } };
      wrap.appendChild(bS); wrap.appendChild(bL); div.appendChild(wrap); list.appendChild(div);
    }
  }

  // =========================================================================
  // 7. HELPERS AI & MAIN SIMULATION UPDATE
  // =========================================================================
  function moveToward(e, tx, ty, spd, dt) {
    const d = dist(e.x, e.y, tx, ty);
    if (d > 2) { e.x += ((tx - e.x) / d) * spd * dt; e.y += ((ty - e.y) / d) * spd * dt; e.walkPhase = (e.walkPhase || 0) + dt * 9; }
    return d;
  }

  function resolveFenceCollisions(ent, radius = 14) {
    for (const pen of state.pens) {
      if (!pen.unlocked) continue;
      const r = getPenRect(pen), gt = r.y + r.h / 2 - 28, gb = r.y + r.h / 2 + 28;
      const segs = [
        [r.x, r.y, r.x + r.w, r.y], [r.x + r.w, r.y, r.x + r.w, r.y + r.h], [r.x, r.y + r.h, r.x + r.w, r.y + r.h],
        [r.x, r.y, r.x, gt], [r.x, gb, r.x, r.y + r.h]
      ];
      for (const [x1, y1, x2, y2] of segs) {
        const dx = x2 - x1, dy = y2 - y1, l2 = dx*dx + dy*dy || 1;
        const t = Math.max(0, Math.min(1, ((ent.x - x1)*dx + (ent.y - y1)*dy) / l2));
        const px = x1 + t * dx, py = y1 + t * dy, dd = dist(ent.x, ent.y, px, py);
        if (dd < radius && dd > 0.001) {
          ent.x += ((ent.x - px) / dd) * (radius - dd);
          ent.y += ((ent.y - py) / dd) * (radius - dd);
        }
      }
    }
  }

  function updateVisibleHelpers(dt) {
    const onShift = isStaffShiftHour();
    const hasShopCustomers = state.customers.some(c => c.state !== 'leaving');
    const shelfCap = getShelfCapacity();
    const matRatio = GS.mature_harvest_hp_ratio;

    for (const rKey in state.helperGroups) {
      const grp = state.helperGroups[rKey];
      const spd = HP.base_speed_px_s * (1 + (grp.speedLv - 1) * HP.speed_bonus_per_lv);
      for (let idx = 0; idx < grp.units.length; idx++) {
        const u = grp.units[idx];
        if (u.speechTimer > 0) u.speechTimer = Math.max(0, u.speechTimer - dt);
        const shouldWork = onShift || (rKey === 'cashier' && hasShopCustomers && !u.offMap);

        if (!shouldWork) {
          if (!u.offMap) {
            if (u.phase !== 'goingHome') { u.phase = 'goingHome'; u.speechText = pickLine(STAFF_OUT_LINES); u.speechTimer = 4.0; }
            if (moveToward(u, SHOP_ENTRANCE_X + (idx * 20 - 10), ROAD_RECT.y + 42, spd * 1.1, dt) < 22) {
              u.offMap = true; u.carryKey = null; u.carryAmt = 0; u.targetTuft = null;
            }
          }
          continue;
        } else if (u.offMap) {
          u.offMap = false; u.x = SHOP_ENTRANCE_X + (idx * 22 - 11); u.y = ROAD_RECT.y + 30; u.phase = 'idle';
          u.speechText = pickLine(STAFF_IN_LINES); u.speechTimer = 3.5;
        }

        if (rKey === 'mower') {
          const maxCarry = HP.mower_carry_base + grp.speedLv * HP.mower_carry_per_lv;
          if (u.phase === 'idle' || u.phase === 'cutting') {
            if (u.carryAmt >= maxCarry) {
              const tp = state.pens.find(p => p.unlocked && p.troughGrass < p.troughCaps[p.troughLv]);
              if (tp) { u.tx = tp.troughPos.cx; u.ty = tp.troughPos.cy; u.targetPen = tp; u.phase = 'toTrough'; }
              else { u.tx = BALER_POS.cx; u.ty = BALER_POS.cy + 14; u.targetPen = null; u.phase = 'toBaler'; }
              continue;
            }
            // Must lock onto a REAL mature tuft (>=75% HP) on any unlocked plot!
            if (!u.targetTuft || !state.plots[u.targetTuft.plotId].unlocked || u.targetTuft.hp < u.targetTuft.maxHp * matRatio) {
              let best = null, bestD = 1e9;
              for (const g of grassTufts) {
                if (state.plots[g.plotId].unlocked && g.hp >= g.maxHp * matRatio) {
                  const d = dist(u.x, u.y, g.x, g.y);
                  if (d < bestD) { bestD = d; best = g; }
                }
              }
              u.targetTuft = best;
            }
            if (!u.targetTuft) {
              if (u.carryAmt > 0) {
                const tp = state.pens.find(p => p.unlocked && p.troughGrass < p.troughCaps[p.troughLv]);
                if (tp) { u.tx = tp.troughPos.cx; u.ty = tp.troughPos.cy; u.targetPen = tp; u.phase = 'toTrough'; }
                else { u.tx = BALER_POS.cx; u.ty = BALER_POS.cy + 14; u.targetPen = null; u.phase = 'toBaler'; }
              } else {
                moveToward(u, 462, 955 + idx * 32, spd * 0.6, dt);
                if (u.speechTimer <= 0) { u.speechText = '🌱 等草长熟(75%)~'; u.speechTimer = 2.4; }
              }
            } else {
              u.phase = 'cutting';
              if (moveToward(u, u.targetTuft.x, u.targetTuft.y, spd, dt) < 18) {
                u.attackCD -= dt;
                if (u.attackCD <= 0) {
                  u.attackCD = GS.hit_interval_sec * 1.35;
                  const hAtk = MB.atk.paired_hp_values[Math.min(4, grp.speedLv - 1)];
                  const effDmg = Math.max(hAtk, Math.ceil(u.targetTuft.maxHp / GS.max_hits_hard_cap));
                  u.targetTuft.hp = Math.max(0, u.targetTuft.hp - effDmg);
                  u.targetTuft.hitFlash = 1;
                  if (u.targetTuft.hp <= 0.05) {
                    u.targetTuft.hp = 0;
                    spawnGrassParticles(u.targetTuft.x, u.targetTuft.y, GRASS_QUALITIES[state.grassLv - 1].light, 3);
                    u.carryKey = 'grass';
                    u.carryAmt += GS.helper_fixed_yield_per_tuft; // Fixed 1 grass/tuft!
                    u.targetTuft = null;
                  }
                }
              }
            }
          } else if (u.phase === 'toTrough') {
            if (moveToward(u, u.tx, u.ty, spd, dt) < 20) {
              if (u.targetPen && u.targetPen.unlocked) {
                const space = u.targetPen.troughCaps[u.targetPen.troughLv] - u.targetPen.troughGrass;
                const give = Math.min(space, u.carryAmt);
                u.targetPen.troughGrass += give; u.carryAmt -= give;
                if (give > 0) addFloat(u.tx, u.ty - 22, `🚜 +${give}🌿`, '#b7f58c');
              }
              if (u.carryAmt > 0) { u.tx = BALER_POS.cx; u.ty = BALER_POS.cy + 14; u.phase = 'toBaler'; }
              else { u.carryKey = null; u.phase = 'idle'; }
            }
          } else if (u.phase === 'toBaler') {
            if (moveToward(u, u.tx, u.ty, spd, dt) < 22) {
              const bCfg = getBalerCfg();
              const give = Math.min(u.carryAmt, bCfg.hopperCap - state.baler.hopper);
              if (give > 0) { state.baler.hopper += give; addFloat(BALER_POS.cx, BALER_POS.cy - 24, `🚜 +${give}🌿`, '#ffe082'); }
              u.carryKey = null; u.carryAmt = 0; u.phase = 'idle';
            }
          }
        } else if (rKey === 'vet') {
          let sickTarget = null;
          for (const p of state.pens) if (p.unlocked) { const s = p.animals.find(a => a.state === 'sick'); if (s) { sickTarget = s; break; } }
          if (sickTarget) {
            if (moveToward(u, sickTarget.x, sickTarget.y, spd * 1.1, dt) < 28) {
              sickTarget.beingHealed = true;
              const vetDur = (PS.vet_heal_duration_sec || 2.6) / (1 + (grp.speedLv - 1) * HP.speed_bonus_per_lv);
              sickTarget.healProgress = (sickTarget.healProgress || 0) + dt / vetDur;
              if (u.speechTimer <= 0) { u.speechText = '🩺 治疗中...'; u.speechTimer = 1.1; }
              if (Math.random() < dt * 3.5) spawnGrassParticles(sickTarget.x, sickTarget.y - 10, '#80e27e', 2);
              if (sickTarget.healProgress >= 1) {
                sickTarget.state = 'hungry'; sickTarget.healProgress = 0; sickTarget.beingHealed = false;
                if (dist(state.player.x, state.player.y, sickTarget.x, sickTarget.y) < 380) sfx.heal();
                spawnGrassParticles(sickTarget.x, sickTarget.y - 8, '#69f0ae', 10);
                addFloat(sickTarget.x, sickTarget.y - 22, '🩺 治愈完成！', '#8ef5a8');
              }
            }
          } else {
            // Priority 2: Vet also cleans animal poops to prevent disease outbreaks!
            let poopPen = null, poopIdx = -1, bestD = 1e9;
            for (const p of state.pens) {
              if (!p.unlocked || !p.poops.length) continue;
              for (let pi = 0; pi < p.poops.length; pi++) {
                const d = dist(u.x, u.y, p.poops[pi].x, p.poops[pi].y);
                if (d < bestD) { bestD = d; poopPen = p; poopIdx = pi; }
              }
            }
            if (poopPen && poopIdx >= 0) {
              const po = poopPen.poops[poopIdx];
              if (moveToward(u, po.x, po.y, spd * 1.05, dt) < 22) {
                poopPen.poops.splice(poopIdx, 1);
                spawnGrassParticles(po.x, po.y, '#a8f5b8', 5);
                addFloat(po.x, po.y - 16, '🩺🧹 清粪防疫', '#a8f5b8');
              }
            } else moveToward(u, PHARMACY_POS.x + 22, PHARMACY_POS.y + 24, spd * 0.65, dt);
          }
        } else if (rKey === 'security') {
          // Merged 保洁保安: Priority 1 chase raccoon -> Priority 2 sweep shop trash -> Priority 3 patrol!
          if (u.attackCD > 0) u.attackCD = Math.max(0, u.attackCD - dt);
          const th = state.thieves.find(t => t.state !== 'defeated');
          if (th) {
            u.duty = 'guard';
            if (moveToward(u, th.x, th.y, spd * 1.25, dt) < 34 && u.attackCD <= 0) {
              u.attackCD = 0.55; damageRaccoon(th, u.x, u.y);
            }
          } else if (state.shopTrash.length > 0) {
            u.duty = 'clean';
            let bestIdx = 0, bestD = 1e9;
            for (let ti = 0; ti < state.shopTrash.length; ti++) {
              const td = dist(u.x, u.y, state.shopTrash[ti].x, state.shopTrash[ti].y);
              if (td < bestD) { bestD = td; bestIdx = ti; }
            }
            const tr = state.shopTrash[bestIdx];
            if (tr && moveToward(u, tr.x, tr.y, spd * 1.1, dt) < 22) {
              state.shopTrash.splice(bestIdx, 1);
              spawnGrassParticles(tr.x, tr.y, '#a8f5b8', 5);
              addFloat(tr.x, tr.y - 16, '🧹 已扫净！', '#a8f5b8');
            }
          } else {
            u.duty = 'patrol';
            const px = SHOP_RECT.x + 200 + idx * 280 + Math.sin(globalTime * 0.9 + idx) * 65;
            moveToward(u, px, SHOP_RECT.y + 275, spd * 0.65, dt);
          }
        } else if (rKey === 'cashier') {
          moveToward(u, CASHIER_POS.x + (idx === 0 ? 16 : -16), CASHIER_POS.y - 4, spd, dt);
        } else if (rKey === 'workshop') {
          if (u.carryKey) {
            if (u.carryRole === 'feedMachine' && u.targetMachine) {
              const tm = u.targetMachine, hCap = tm.hopperCaps[tm.level - 1];
              if (moveToward(u, tm.cx, tm.cy + 22, spd, dt) < 22) {
                const add = Math.min(u.carryAmt, hCap - tm.inBuf);
                tm.inBuf += add;
                if (u.carryAmt > add) state.warehouse.items[u.carryKey] += (u.carryAmt - add);
                u.carryKey = null; u.carryAmt = 0; u.carryRole = null; u.targetMachine = null;
              }
            } else {
              const sh = state.shelves.find(s => s.unlocked && s.items.length < shelfCap);
              const dx = sh ? sh.cx : WH_DEPOSIT_POS.x, dy = sh ? sh.cy + 20 : WH_DEPOSIT_POS.y;
              if (moveToward(u, dx, dy, spd, dt) < 20) {
                if (sh && sh.items.length < shelfCap) sh.items.push(u.carryKey);
                else if (getWarehouseTotal() < state.warehouse.cap) state.warehouse.items[u.carryKey]++;
                u.carryKey = null; u.carryAmt = 0; u.carryRole = null;
              }
            }
          } else {
            const readyM = state.machines.find(m => m.unlocked && m.outBuf > 0);
            const hungryM = state.machines.find(m => m.unlocked && m.inBuf < m.hopperCaps[m.level - 1] - 2 && state.warehouse.items[m.inKey] >= 2);
            if (readyM) {
              if (moveToward(u, readyM.outPilePos.x, readyM.outPilePos.y, spd, dt) < 22) { readyM.outBuf--; u.carryKey = readyM.outKey; u.carryAmt = 1; u.carryRole = 'toShelf'; }
            } else if (state.baler.outBuf > 0 && (state.shelves.some(s => s.unlocked && s.items.length < shelfCap) || getWarehouseTotal() < state.warehouse.cap)) {
              if (moveToward(u, BALER_PILE_POS.x, BALER_PILE_POS.y, spd, dt) < 22 && state.baler.outBuf > 0) {
                state.baler.outBuf--; u.carryKey = 'hay_bale'; u.carryAmt = 1; u.carryRole = 'toShelf';
              }
            } else if (hungryM) {
              if (moveToward(u, WH_MANAGE_POS.x, WH_MANAGE_POS.y, spd, dt) < 24) {
                const hCap = hungryM.hopperCaps[hungryM.level - 1];
                const take = Math.min(HP.workshop_feed_carry_per_trip, state.warehouse.items[hungryM.inKey], hCap - hungryM.inBuf);
                if (take > 0) { state.warehouse.items[hungryM.inKey] -= take; u.carryKey = hungryM.inKey; u.carryAmt = take; u.carryRole = 'feedMachine'; u.targetMachine = hungryM; }
              }
            } else moveToward(u, WORKSHOP_HELPER_POS.x, WORKSHOP_HELPER_POS.y - 26, spd * 0.6, dt);
          }
        } else if (rKey.startsWith('pen_')) {
          const pen = state.pens.find(p => 'pen_' + p.key === rKey), r = getPenRect(pen);
          if (u.carryKey) {
            const mach = state.machines.find(m => m.key === pen.machineKey && m.unlocked && m.inBuf < m.hopperCaps[m.level - 1]);
            const sh = state.shelves.find(s => s.unlocked && s.items.length < shelfCap);
            const dx = mach ? mach.cx : (sh ? sh.cx : WH_DEPOSIT_POS.x);
            const dy = mach ? mach.cy + 22 : (sh ? sh.cy + 20 : WH_DEPOSIT_POS.y);
            if (moveToward(u, dx, dy, spd, dt) < 22) {
              let rem = u.carryAmt;
              if (mach) {
                const hCap = mach.hopperCaps[mach.level - 1];
                const put = Math.min(rem, hCap - mach.inBuf);
                mach.inBuf += put; rem -= put;
              }
              if (rem > 0 && sh && sh.items.length < shelfCap) {
                const put = Math.min(rem, shelfCap - sh.items.length);
                for (let k = 0; k < put; k++) sh.items.push(u.carryKey);
                rem -= put;
              }
              if (rem > 0 && getWarehouseTotal() < state.warehouse.cap) {
                state.warehouse.items[u.carryKey] += Math.min(rem, state.warehouse.cap - getWarehouseTotal());
              }
              u.carryKey = null; u.carryAmt = 0;
            }
          } else {
            let found = false;
            if (pen.harvestType === 'egg' && pen.groundEggs.length > 0) {
              const eg = pen.groundEggs[0]; found = true;
              if (moveToward(u, eg.x, eg.y, spd, dt) < 18) { pen.groundEggs.shift(); u.carryKey = 'egg'; u.carryAmt = 1; }
            } else {
              const rd = pen.animals.find(a => a.state === 'ready');
              if (rd) {
                found = true;
                if (moveToward(u, rd.x, rd.y, spd, dt) < 22) { rd.state = 'hungry'; rd.woolGrow = 0; u.carryKey = pen.prodKey; u.carryAmt = pen.qtyLv; }
              }
            }
            if (!found) moveToward(u, r.x + 40, r.y + r.h / 2, spd * 0.6, dt);
          }
        }
      }
    }
  }

  function roamAnimal(a, r, dt, speed) {
    a.roamTimer -= dt;
    if (a.roamTimer <= 0 || dist(a.x, a.y, a.tx, a.ty) < 10) {
      a.tx = r.x + 24 + Math.random() * (r.w - 48); a.ty = r.y + 24 + Math.random() * (r.h - 48);
      a.roamTimer = 2.5 + Math.random() * 3.5;
    }
    const d = dist(a.x, a.y, a.tx, a.ty);
    if (d > 2) { a.dir = a.tx >= a.x ? 1 : -1; a.x += ((a.tx - a.x)/d)*speed*dt; a.y += ((a.ty - a.y)/d)*speed*dt; a.hopPhase += dt * 6; }
  }

  function dropCashToStack(amount) {
    const off = state.cashStacks.length;
    if (off >= 12) state.cashStacks[off - 1].amount += amount;
    else state.cashStacks.push({ x: CASH_STACK_POS.x - 16 + (off % 3) * 18, y: CASH_STACK_POS.y - 24 + (Math.floor(off / 3) % 4) * 16, amount });
  }

  function getCheckoutSlotPos(qIdx) {
    if (qIdx === 0) return { x: CASHIER_POS.x - 46, y: CASHIER_POS.y + 6 };
    if (qIdx <= 3) return { x: CASHIER_POS.x - 66, y: CASHIER_POS.y + 6 + qIdx * 34 };
    const rest = qIdx - 4;
    const row = Math.floor(rest / 10);
    const col = rest % 10;
    return {
      x: Math.max(SHOP_RECT.x + 36, 636 - col * 48),
      y: Math.min(SHOP_RECT.y + SHOP_RECT.h - 22, 1630 + row * 34)
    };
  }

  function updateTrafficAndCustomers(dt, night) {
    if (!night) {
      state.passerSpawnTimer -= dt;
      if (state.passerSpawnTimer <= 0 && state.passersby.length < 14) { spawnPasserby(); state.passerSpawnTimer = 1.6 + Math.random() * 1.4; }
      state.passiveCustTimer -= dt;
      if (state.passiveCustTimer <= 0) {
        const [pMin, pMax] = SE.passive_customer_interval_sec;
        const mult = getRanchStarCfg().cust_cd_mult || 1.0;
        state.passiveCustTimer = (pMin + Math.random() * (pMax - pMin)) * mult;
        spawnCustomerEntering(SHOP_ENTRANCE_X + (Math.random() * 140 - 70), ROAD_RECT.y + 12, false);
      }
    }
    for (let i = state.passersby.length - 1; i >= 0; i--) {
      const p = state.passersby[i]; p.phase += dt * 7;
      if (p.stopTimer > 0 && !night) p.stopTimer -= dt;
      else p.x += p.dir * p.speed * (night ? 2.2 : 1) * dt;
      if (p.x < -120 || p.x > WORLD_W + 120) state.passersby.splice(i, 1);
    }
    if (state.touristBus) {
      const b = state.touristBus;
      if (b.phase === 'arrive') { b.x += 250 * dt; if (b.x >= SHOP_ENTRANCE_X) { b.phase = 'unload'; b.timer = 0; } }
      else if (b.phase === 'unload') {
        b.timer += dt;
        if (b.timer >= 0.25 && b.dropped < MO.main_rewarded_ads.tour_bus.spawn_customers) {
          // Wait when shop is at capacity so faster cashiers / capacity upgrades visibly speed up unloading!
          if (getActiveInShopCustomers() < getMaxShopCustomers()) {
            b.timer = 0; b.dropped++; spawnCustomerEntering(b.x + (Math.random() * 60 - 30), ROAD_RECT.y - 10, true);
          }
        }
        if (b.dropped >= MO.main_rewarded_ads.tour_bus.spawn_customers) b.phase = 'leave';
      } else { b.x += 270 * dt; if (b.x > WORLD_W + 220) state.touristBus = null; }
    }

    const qList = state.customers.filter(c => c.state === 'checkout'), front = qList[0] || null;
    const atCashier = dist(state.player.x, state.player.y, CASHIER_POS.x, CASHIER_POS.y) < 52;
    const cGrp = state.helperGroups.cashier;
    const activeCashiers = cGrp.units.filter(u => !u.offMap && u.phase !== 'goingHome').length;
    const checkoutRate = Math.min(3.5, (atCashier ? 1 : 0) + activeCashiers * (1 + (cGrp.speedLv - 1) * HP.speed_bonus_per_lv));
    state.checkoutRate = checkoutRate;
    if (front && checkoutRate > 0) {
      state.player.cashierTimer += dt * checkoutRate;
      if (state.player.cashierTimer >= SE.cashier_checkout_sec) {
        state.player.cashierTimer = 0;
        const pay = front.gotQty * getProductSellPrice(front.wantKey);
        dropCashToStack(pay); recordSale(front.wantKey, front.gotQty, pay);
        addFloat(CASHIER_POS.x, CASHIER_POS.y - 28, `💵 +${pay}G`, '#ffe066'); sfx.coin();
        maybeDropShopTrash(front.x - 24, front.y + 18);
        front.state = 'leaving'; front.tx = SHOP_ENTRANCE_X; front.ty = ROAD_RECT.y + 36;
      }
    } else if (!front) state.player.cashierTimer = 0;

    const envScore = getEnvironmentScore();
    const envThr = (SE.shop_environment && SE.shop_environment.dirty_walkout_threshold) || 65;

    for (let i = state.customers.length - 1; i >= 0; i--) {
      const c = state.customers[i];
      if (c.state === 'browsing') {
        moveToward(c, c.tx, c.ty, 76, dt);
        // Once freshly arrived customer steps inside shop floor, check cleanliness!
        if (!c.checkedEnv && c.y <= SHOP_RECT.y + SHOP_RECT.h - 14) {
          c.checkedEnv = true;
          if (envScore < envThr && Math.random() < (envThr - envScore) / envThr) {
            c.angry = true; c.state = 'leaving'; c.tx = SHOP_ENTRANCE_X; c.ty = ROAD_RECT.y + 36;
            addFloat(c.x, c.y - 24, pickLine(DIRTY_LEAVE_LINES), '#ff8a80');
            pushSideAlert('cust_dirty', 'warn', '🤢', '顾客嫌太脏抱怨走了', `商店环境仅 ${envScore}%，快清扫地面垃圾或雇保洁保安！`, c.x, c.y, 7.5);
            continue;
          }
        }
        c.browseTimer -= dt; if (c.browseTimer <= 0) c.state = 'seeking';
      }
      else if (c.state === 'seeking' || c.state === 'waiting') {
        const sh = state.shelves.find(s => s.unlocked && s.items.includes(c.wantKey)) || state.shelves.find(s => s.unlocked);
        if (sh && moveToward(c, sh.cx, sh.cy + 28, 84, dt) < 16) {
          while (c.gotQty < c.wantQty) {
            const idx = sh.items.indexOf(c.wantKey);
            if (idx >= 0) { sh.items.splice(idx, 1); c.gotQty++; } else break;
          }
          if (c.gotQty >= c.wantQty) { maybeDropShopTrash(sh.cx, sh.cy + 34); c.state = 'toCashier'; }
          else {
            c.state = 'waiting'; c.waitTimer -= dt;
            if (c.waitTimer <= 0) {
              if (c.gotQty > 0) c.state = 'toCashier';
              else {
                c.angry = true; c.state = 'leaving'; c.tx = SHOP_ENTRANCE_X; c.ty = ROAD_RECT.y + 36;
                addFloat(c.x, c.y - 22, '💢 缺货走了', '#ff8080');
                const prod = PRODUCTS[c.wantKey];
                pushSideAlert('cust_nostock', 'warn', '💢', '顾客缺货抱怨走了', `想买 ${prod.icon}${prod.name} 没买到，快补货上架！`, c.x, c.y, 7.0);
              }
            }
          }
        }
      } else if (c.state === 'toCashier') {
        const slot = getCheckoutSlotPos(qList.length);
        if (moveToward(c, slot.x, slot.y, 92, dt) < 16) c.state = 'checkout';
      } else if (c.state === 'checkout') {
        const qIdx = qList.indexOf(c);
        if (qIdx >= 0) {
          const slot = getCheckoutSlotPos(qIdx);
          moveToward(c, slot.x, slot.y, 92, dt);
        }
      } else if (c.state === 'leaving') {
        if (moveToward(c, c.tx, c.ty, 108, dt) < 20) state.customers.splice(i, 1);
      }
    }
  }

  function updatePads(dt) {
    if (anyModalOpen()) { state.padHold = { id: null, progress: 0 }; return; }
    const pl = state.player, pads = getActivePads();
    let hit = null;
    for (const p of pads) {
      if ((padInteractCD[p.id] || 0) > 0) continue;
      if (dist(pl.x, pl.y, p.x, p.y) <= p.r + 12) { hit = p; break; }
    }
    if (!hit) { state.padHold = { id: null, progress: 0 }; return; }
    if (hit.cost > 0 && state.gold < hit.cost) { state.padHold = { id: hit.id, progress: 0 }; return; }
    if (state.padHold.id !== hit.id) state.padHold = { id: hit.id, progress: 0 };
    state.padHold.progress += dt / PAD_HOLD_DURATION;
    if (state.padHold.progress >= 1) {
      state.padHold = { id: null, progress: 0 };
      if (hit.cost > 0) state.gold -= hit.cost;
      hit.action();
      if (!anyModalOpen()) padInteractCD[hit.id] = 1.2;
    }
  }

  function getActiveQuest() {
    return CHAPTER_TASKS[state.questIdx] || null;
  }

  function isActiveQuestReady() {
    const q = getActiveQuest();
    if (!q) return false;
    const [cur, tgt] = q.prog();
    return cur >= tgt;
  }

  function claimActiveQuest() {
    const q = getActiveQuest();
    if (!q || !isActiveQuestReady()) return false;
    initAudio(); sfx.upgrade();
    if (q.gold > 0) state.gold += q.gold;
    if (q.gem > 0) state.diamonds += q.gem;
    const rwdTxt = [q.gold > 0 ? `+${q.gold}G` : '', q.gem > 0 ? `+${q.gem}💎` : ''].filter(Boolean).join(' ');
    celebrateUpgrade(state.player.x, state.player.y - 16, `🎉 目标达成 ${rwdTxt}`);
    state.questIdx++;
    if (state.questIdx >= 3 && state.onboardingStep < 3) state.onboardingStep = 3;
    if (q.promoteStar && q.promoteStar > state.ranchStar) {
      state.ranchStar = q.promoteStar;
      const sc = getRanchStarCfg();
      sfx.gem();
      showToast(`⭐ 牧场晋升 ★${sc.star}「${sc.name}」！特权：${sc.perk}`);
      pushSideAlert('star_up_' + sc.star, 'info', '⭐', `晋升 ★${sc.star} ${sc.name}！`, `新特权生效：${sc.perk}`, state.player.x, state.player.y, 9.0);
    } else {
      const nextQ = getActiveQuest();
      if (nextQ && nextQ.ch > q.ch) showToast(`📖 进入第 ${nextQ.ch} 章「${nextQ.chName}」！新设施踩圈已开放！`);
      else showToast(`✅ 完成阶段目标！领奖 ${rwdTxt}`);
    }
    saveToStorage(SAVE_KEY_AUTO, true);
    renderHUD();
    return true;
  }

  function renderQuestCard() {
    const card = document.getElementById('questCard');
    if (!card) return;
    const q = getActiveQuest();
    if (!q) {
      card.classList.remove('ready');
      document.getElementById('qChapter').textContent = `🏆 全章节通关 · ★${state.ranchStar} ${getRanchStarCfg().name}`;
      document.getElementById('qText').textContent = '🎉 第 2 关「风车花田」已解锁！自由经营中';
      document.getElementById('qCount').textContent = 'MAX';
      document.getElementById('qBar').style.width = '100%';
      document.getElementById('qHint').textContent = `⭐ 特权：${getRanchStarCfg().perk}`;
      document.getElementById('qReward').textContent = '已通关';
      return;
    }
    const [cur, tgt] = q.prog();
    const ready = cur >= tgt;
    const pct = Math.max(0, Math.min(100, Math.round((cur / Math.max(1, tgt)) * 100)));
    card.classList.toggle('ready', ready);
    document.getElementById('qChapter').textContent = `📖 第${q.ch}章 · ${q.chName} (${q.step})`;
    document.getElementById('qText').textContent = q.text;
    document.getElementById('qCount').textContent = `${Math.floor(cur)}/${tgt}`;
    document.getElementById('qBar').style.width = `${pct}%`;
    const rwd = [q.gold > 0 ? `+${q.gold}G` : '', q.gem > 0 ? `+${q.gem}💎` : ''].filter(Boolean).join(' ');
    document.getElementById('qHint').textContent = ready
      ? (q.promoteStar ? `⭐ 点击领奖并升至 ★${q.promoteStar}！` : '🎁 目标达成！点击领奖')
      : '📍 点击镜头定位目标';
    document.getElementById('qReward').textContent = ready ? `🎁 领 ${rwd}` : `奖 ${rwd}`;
  }

  function updateOnboarding() {
    // Auto-sync early onboardingStep for legacy helpers/trash checks
    if (state.questIdx >= 3 && state.onboardingStep < 3) state.onboardingStep = 3;
    if (state.onboardingStep < 3) {
      if (state.onboardingStep === 0 && (state.player.grass >= 8 || state.lifetimeMowed >= 8)) state.onboardingStep = 1;
      if (state.onboardingStep === 1 && state.player.bag.egg >= 1) state.onboardingStep = 2;
      if (state.onboardingStep === 2 && (state.daily.revenue > 0 || state.bestDailyRevenue > 0)) state.onboardingStep = 3;
    }
  }

  function update(dt) {
    globalTime += dt;
    for (const k in padInteractCD) if (padInteractCD[k] > 0) padInteractCD[k] = Math.max(0, padInteractCD[k] - dt);
    let adCdChanged = false;
    for (const k in adTracker.cds) if (adTracker.cds[k] > 0) { adTracker.cds[k] = Math.max(0, adTracker.cds[k] - dt); adCdChanged = true; }
    if (adCdChanged && Math.floor(globalTime) % 3 === 0) saveAdTracker();

    if (anyModalOpen()) {
      // Keep celebratory particles, floatTexts & animal hops LIVE while bottom upgrade sheet is open!
      if (isBottomSheetOpen()) {
        for (let i = floatTexts.length - 1; i >= 0; i--) { floatTexts[i].y -= 28 * dt; floatTexts[i].life -= dt; if (floatTexts[i].life <= 0) floatTexts.splice(i, 1); }
        for (let i = particles.length - 1; i >= 0; i--) { const pt = particles[i]; pt.x += pt.vx*dt; pt.y += pt.vy*dt; pt.vy += 170*dt; pt.rot += pt.vrot*dt; pt.life -= dt; if (pt.life <= 0) particles.splice(i, 1); }
        for (let i = flyingDrops.length - 1; i >= 0; i--) { flyingDrops[i].t += dt / flyingDrops[i].dur; if (flyingDrops[i].t >= 1) flyingDrops.splice(i, 1); }
        for (const pen of state.pens) if (pen.unlocked) { const r = getPenRect(pen); for (const a of pen.animals) roamAnimal(a, r, dt, 18); }
      }
      return;
    }

    autoSaveTimer += dt;
    if (autoSaveTimer >= 5.0) { autoSaveTimer = 0; saveToStorage(SAVE_KEY_AUTO, true); }

    state.dayTime += dt;
    if (state.dayTime >= DAY_LENGTH) {
      state.dayTime -= DAY_LENGTH; state.dayCount++; state.settledToday = false; state.truck.todayCount = 0;
      saveToStorage(SAVE_KEY_AUTO, true);
      showToast(`☀️ 第 ${state.dayCount} 天清晨！员工 08:00 到岗！`);
    }
    const curHour = getDayProgressHour();
    if (curHour >= TP.night_start_hour && !state.settledToday) performLightweightSettlement();
    updateSettlementBannerUI();

    const shiftNow = isStaffShiftHour();
    if (shiftNow && !state.wasStaffOnDuty) showToast('🕗 08:00 员工打卡上班啦！');
    state.wasStaffOnDuty = shiftNow;

    const night = isNightTime();
    if (night && !state.wasNight) showToast('🌙 20:00 夜露降临！牧草生长加速 ×1.55（持续30秒）！');
    state.wasNight = night;

    if (state.buffs.speed > 0) state.buffs.speed = Math.max(0, state.buffs.speed - dt);
    if (state.buffs.drone > 0) state.buffs.drone = Math.max(0, state.buffs.drone - dt);
    if (state.buffs.frenzy > 0) state.buffs.frenzy = Math.max(0, state.buffs.frenzy - dt);

    state.fieldAdSpawnTimer -= dt;
    if (state.fieldAdSpawnTimer <= 0) { spawnGrassFieldAd(); state.fieldAdSpawnTimer = 26 + Math.random() * 14; }
    for (let i = state.fieldAds.length - 1; i >= 0; i--) {
      state.fieldAds[i].life -= dt;
      if (state.fieldAds[i].life <= 0) state.fieldAds.splice(i, 1);
    }

    // Player movement
    const pl = state.player;
    let mx = 0, my = 0;
    if (keys.w || keys.arrowup) my -= 1; if (keys.s || keys.arrowdown) my += 1;
    if (keys.a || keys.arrowleft) mx -= 1; if (keys.d || keys.arrowright) mx += 1;
    if (pointerDrag.active) {
      const dx = pointerDrag.cx - pointerDrag.sx, dy = pointerDrag.cy - pointerDrag.sy, d = Math.hypot(dx, dy);
      if (d > 10) { mx = dx / d; my = dy / d; }
    }
    const len = Math.hypot(mx, my);
    if (len > 0.01) {
      if (cameraPeek) cameraPeek = null;
      mx /= len; my /= len; const spd = getPlayerSpeed();
      pl.vx = mx * spd; pl.vy = my * spd;
      pl.x = Math.max(46, Math.min(WORLD_W - 46, pl.x + pl.vx * dt));
      pl.y = Math.max(46, Math.min(WORLD_H - 46, pl.y + pl.vy * dt));
      pl.dir = Math.atan2(my, mx); pl.walkPhase += dt * (pl.inMower ? 16 : 12);
      resolveFenceCollisions(pl, 14);
      if (pl.inMower) {
        pl.trackTick -= dt; if (pl.trackTick <= 0) { pl.trackTick = 0.09; tireTracks.push({ x: pl.x, y: pl.y, dir: pl.dir, life: 2.0 }); }
        pl.smokeTick -= dt; if (pl.smokeTick <= 0) { pl.smokeTick = 0.22; smokePuffs.push({ x: pl.x - Math.cos(pl.dir)*18, y: pl.y - Math.sin(pl.dir)*18, r: 4, life: 0.6, maxLife: 0.6 }); }
      }
    } else { pl.vx = 0; pl.vy = 0; }

    // Stay mounted inside the ENTIRE grass field frame (even over locked plots or paths) to prevent rapid flickering!
    const wasInMower = pl.inMower;
    pl.inMower = (pl.x >= GRASS_FRAME.x && pl.x <= GRASS_FRAME.x + GRASS_FRAME.w && pl.y >= GRASS_FRAME.y && pl.y <= GRASS_FRAME.y + GRASS_FRAME.h);
    if (pl.inMower) {
      pl.bladeAngle += dt * (state.buffs.frenzy > 0 ? 28 : 16);
      if (!wasInMower) {
        state.parkedMower.mode = 'riding';
        spawnGrassParticles(pl.x, pl.y, '#ffe082', 5);
      }
    } else if (wasInMower) {
      // Dismounted: harvester autonomously drives back to the Mower Garage!
      state.parkedMower.x = pl.x;
      state.parkedMower.y = pl.y;
      state.parkedMower.dir = pl.dir;
      state.parkedMower.bladeAngle = pl.bladeAngle;
      state.parkedMower.mode = 'returning';
      addFloat(pl.x, pl.y - 24, '🚜 自动回库~', '#ffe082');
    }

    // Autonomous return animation for parkedMower
    const pm = state.parkedMower;
    if (pm.mode === 'returning') {
      const gx = BENCH_POS.x, gy = BENCH_POS.y - 8;
      const dx = gx - pm.x, dy = gy - pm.y, d = Math.hypot(dx, dy);
      const retSpd = TP.mower_auto_return_speed_px_s || 340;
      if (d <= 10) {
        pm.x = gx; pm.y = gy; pm.dir = 0; pm.mode = 'parked';
      } else {
        pm.dir = Math.atan2(dy, dx);
        pm.x += (dx / d) * Math.min(d, retSpd * dt);
        pm.y += (dy / d) * Math.min(d, retSpd * dt);
        pm.bladeAngle += dt * 4.5;
        pm.trackTick -= dt; if (pm.trackTick <= 0) { pm.trackTick = 0.08; tireTracks.push({ x: pm.x, y: pm.y, dir: pm.dir, life: 1.4 }); }
        pm.smokeTick -= dt; if (pm.smokeTick <= 0) { pm.smokeTick = 0.16; smokePuffs.push({ x: pm.x - Math.cos(pm.dir)*18, y: pm.y - Math.sin(pm.dir)*18, r: 3.5, life: 0.5, maxLife: 0.5 }); }
      }
    }

    pl.onStreet = pl.y >= SE.street_shout.trigger_min_y;
    if (pl.shoutCD > 0) pl.shoutCD = Math.max(0, pl.shoutCD - dt);
    if (pl.onStreet && !night && pl.shoutCD <= 0) { performStreetAutoShout(); pl.shoutCD = SE.street_shout.interval_sec; }

    // Grass Regrowth & 75% Mature Harvest Threshold + Max 3 Hits Cap
    const q = GRASS_QUALITIES[state.grassLv - 1];
    const regenRate = (q.hp / q.regrow) * (1 + state.talents.grass * 0.15) * (night ? TP.night_dew_regrow_mult : 1.0);
    const matRatio = GS.mature_harvest_hp_ratio;
    pl.mowTick -= dt;
    const canMowNow = pl.inMower && pl.mowTick <= 0 && pl.grass < getMaxGrassBin();
    let mowedAny = false;
    const mowRad = getMowerRadius(), rawAtk = getMowerAtk();

    for (const g of grassTufts) {
      if (g.hitFlash > 0) g.hitFlash = Math.max(0, g.hitFlash - dt * 5);
      if (g.scaleBounce > 0) g.scaleBounce = Math.max(0, g.scaleBounce - dt * 6);
      if (g.bend > 0) g.bend = Math.max(0, g.bend - dt * 4);
      if (g.hp < g.maxHp) g.hp = Math.min(g.maxHp, g.hp + regenRate * dt);

      if (!state.plots[g.plotId].unlocked) continue;
      const dPl = dist(pl.x, pl.y, g.x, g.y);
      if (pl.inMower && dPl <= mowRad) {
        if (g.hp >= g.maxHp * matRatio || g.damaged) {
          // Once a mature tuft takes its first hit, allow finishing it within <=3 hits!
          if (canMowNow && g.hp > 0.05) {
            const effDmg = Math.max(rawAtk, Math.ceil(g.maxHp / GS.max_hits_hard_cap));
            g.hp = Math.max(0, g.hp - effDmg);
            g.damaged = g.hp > 0.05;
            g.hitFlash = 1; g.scaleBounce = 1; mowedAny = true;
            spawnGrassParticles(g.x, g.y, q.light, g.hp <= 0.05 ? 5 : 2);
            if (g.hp <= 0.05) { g.hp = 0; g.damaged = false; grantPlayerGrass(1, g.x, g.y, q); }
          }
        } else if (g.hp > 0.5) {
          // Immature sprout: gently bend without cutting!
          g.bend = 1.0;
        }
      }
    }
    if (mowedAny) { pl.mowTick = getMowerTierCfg().tick_sec; sfx.mow(); }

    // Drone buff (also respects 75% mature threshold!)
    if (state.buffs.drone > 0) {
      const dr = state.droneObj; dr.angle += dt * 1.5;
      const ul = state.plots.filter(p => p.unlocked), tp = ul[Math.floor(dr.angle / 3) % ul.length] || state.plots[0];
      dr.x += (tp.x + tp.w / 2 + Math.cos(dr.angle * 1.7) * tp.w * 0.36 - dr.x) * Math.min(1, dt * 3.5);
      dr.y += (tp.y + tp.h / 2 + Math.sin(dr.angle * 1.3) * tp.h * 0.36 - dr.y) * Math.min(1, dt * 3.5);
      dr.tick -= dt;
      if (dr.tick <= 0 && pl.grass < getMaxGrassBin()) {
        dr.tick = 0.24;
        for (const g of grassTufts) {
          if (state.plots[g.plotId].unlocked && (g.hp >= g.maxHp * matRatio || g.damaged) && dist(dr.x, dr.y, g.x, g.y) < 48) {
            const effDmg = Math.max(rawAtk * 1.3, Math.ceil(g.maxHp / GS.max_hits_hard_cap));
            g.hp = Math.max(0, g.hp - effDmg); g.damaged = g.hp > 0.05; g.hitFlash = 1;
            if (g.hp <= 0.05) { g.hp = 0; g.damaged = false; spawnGrassParticles(g.x, g.y, q.light, 3); grantPlayerGrass(1, g.x, g.y, q); }
          }
        }
      }
    }

    // Hay Baler (0.95s confirm ring + tossed output pile)
    const bCfg = getBalerCfg(), dBaler = dist(pl.x, pl.y, BALER_POS.cx, BALER_POS.cy);
    const dBalerPile = dist(pl.x, pl.y, BALER_PILE_POS.x, BALER_PILE_POS.y);
    state.baler.overclocked = dBaler < 56;
    if (dBaler < 52) {
      if (pl.grass > 0 && state.baler.hopper < bCfg.hopperCap) {
        state.baler.dropHold += dt / DROP_HOLD_DURATION;
        if (state.baler.dropHold >= 1) {
          state.baler.dropHold = 0;
          const give = Math.min(pl.grass, bCfg.hopperCap - state.baler.hopper);
          pl.grass -= give; state.baler.hopper += give; sfx.pop();
          addFloat(BALER_POS.cx, BALER_POS.cy - 28, `投草 +${give}🌿`, '#ffe082');
        }
      } else state.baler.dropHold = 0;
    } else state.baler.dropHold = 0;
    if ((dBalerPile < 46 || dBaler < 50) && state.baler.outBuf > 0 && getTotalBagCount() < getMaxCargo()) {
      const take = Math.min(state.baler.outBuf, getMaxCargo() - getTotalBagCount());
      state.baler.outBuf -= take; pl.bag.hay_bale += take; sfx.pop();
      addFloat(BALER_PILE_POS.x, BALER_PILE_POS.y - 18, `捡起 +${take}🌾`, '#ffe699');
    }

    if (state.baler.hopper >= HB_CFG.input_qty && state.baler.outBuf < bCfg.outCap) {
      state.baler.timer += dt * (state.baler.overclocked ? HB_CFG.overclock_mult : 1.0);
      if (state.baler.timer >= bCfg.baseCD) {
        state.baler.timer = 0; state.baler.hopper -= HB_CFG.input_qty; state.baler.outBuf++; sfx.bale();
        spawnFlyingDrop(BALER_POS.cx - 22, BALER_POS.cy - 10, BALER_PILE_POS.x, BALER_PILE_POS.y, '🌾');
      }
    } else if (state.baler.hopper < HB_CFG.input_qty) state.baler.timer = 0;

    if (dist(pl.x, pl.y, PHARMACY_POS.x, PHARMACY_POS.y) < 44 && pl.pills < SE.pharmacy.max_pills_held) {
      pl.pills = SE.pharmacy.max_pills_held; sfx.pop(); addFloat(PHARMACY_POS.x, PHARMACY_POS.y - 24, '💊 领满2颗药', '#ff99aa');
    }

    // Pens & Animals (Fixed grassPerMeal — NOT multiplied by qtyLv!)
    for (const pen of state.pens) {
      if (!pen.unlocked) continue;
      const r = getPenRect(pen), tx = pen.troughPos.cx, ty = pen.troughPos.cy, tCap = pen.troughCaps[pen.troughLv];
      if (pl.grass > 0 && dist(pl.x, pl.y, tx, ty) < 48 && pen.troughGrass < tCap) {
        const give = Math.min(pl.grass, tCap - pen.troughGrass);
        pl.grass -= give; pen.troughGrass += give; sfx.pop();
        addFloat(tx, ty - 22, `+${give}🌿 食槽`, '#b8f285');
      }
      if (pen.harvestType === 'egg') {
        for (let i = pen.groundEggs.length - 1; i >= 0; i--) {
          const eg = pen.groundEggs[i];
          if (dist(pl.x, pl.y, eg.x, eg.y) <= 28 && getTotalBagCount() < getMaxCargo()) {
            pen.groundEggs.splice(i, 1); pl.bag.egg++; sfx.pop(); addFloat(eg.x, eg.y - 12, '+1🥚', '#fff5ba');
          }
        }
      }
      const poopCfg = PS.poop_system || { poop_chance_on_prod: 0.35, max_poops_per_pen: 10, sick_poop_threshold: 4, sick_speed_bonus_per_excess_poop: 0.45, sick_chance_bonus_per_excess_poop: 0.10, max_sick_chance: 0.95, player_clean_radius_px: 38 };
      // Player auto-cleans pen poops on approach
      for (let i = pen.poops.length - 1; i >= 0; i--) {
        const po = pen.poops[i];
        if (dist(pl.x, pl.y, po.x, po.y) <= poopCfg.player_clean_radius_px) {
          pen.poops.splice(i, 1); sfx.pop();
          spawnGrassParticles(po.x, po.y, '#a8f5b8', 5);
          addFloat(po.x, po.y - 16, '🧹 清理粪便', '#a8f5b8');
        }
      }
      const excessPoop = Math.max(0, pen.poops.length - (poopCfg.sick_poop_threshold - 1));
      const sickRateMult = 1 + excessPoop * poopCfg.sick_speed_bonus_per_excess_poop;
      const effSickChance = Math.min(poopCfg.max_sick_chance, PS.sick_chance + excessPoop * poopCfg.sick_chance_bonus_per_excess_poop);

      const eggCap = pen.eggCaps ? pen.eggCaps[pen.level] : 999;
      const mealCost = pen.grassPerMeal; // V9.0 locked: qty upgrade does NOT multiply grass!
      const healDur = PS.heal_duration_sec || 2.4;
      for (const a of pen.animals) {
        a.beingHealed = false;
        if (a.state === 'sick' && pl.pills > 0 && dist(pl.x, pl.y, a.x, a.y) <= 44) {
          a.beingHealed = true;
          a.healProgress = (a.healProgress || 0) + dt / healDur;
          if (Math.random() < dt * 3.5) spawnGrassParticles(a.x, a.y - 10, '#80e27e', 2);
          if (a.healProgress >= 1) {
            pl.pills--; a.state = 'hungry'; a.healProgress = 0; a.beingHealed = false; sfx.heal();
            spawnGrassParticles(a.x, a.y - 8, '#69f0ae', 10);
            addFloat(a.x, a.y - 22, '💚 治愈完成！', '#8ef5a8');
          }
        }
        if (a.state === 'ready' && dist(pl.x, pl.y, a.x, a.y) <= 38 && getTotalBagCount() < getMaxCargo()) {
          const cnt = Math.min(pen.qtyLv, getMaxCargo() - getTotalBagCount());
          pl.bag[pen.prodKey] += cnt; a.state = 'hungry'; a.woolGrow = 0; sfx.pop();
          addFloat(a.x, a.y - 20, `+${cnt}${pen.prodIcon}`, '#fff5ba');
        }
        if (night) continue;
        // Chickens stay safe from base sickness unless poop piles exceed threshold; sheep/cows tick faster & sicker with poop!
        const canGetSick = state.onboardingStep >= 3 && a.state !== 'sick' && (pen.key !== 'chicken' || excessPoop > 0);
        if (canGetSick) {
          a.sickTimer -= dt * sickRateMult;
          if (a.sickTimer <= 0) {
            if (Math.random() < effSickChance) {
              a.state = 'sick'; a.healProgress = 0;
              if (excessPoop > 0) addFloat(a.x, a.y - 24, '🤒 粪便太多生病了！', '#ff8a80');
              pushSideAlert('sick_' + pen.key, 'warn', '🤒', `${pen.name}动物生病了`, excessPoop > 0 ? '粪便堆积致病！带药站旁治疗(2.4s)或雇兽医' : '快去药房拿药站旁治疗(2.4s)或雇兽医！', a.x, a.y, 8.0);
            }
            a.sickTimer = PS.sick_interval_sec[0] + Math.random() * (PS.sick_interval_sec[1] - PS.sick_interval_sec[0]);
          }
        }
        if (a.state === 'hungry') {
          const eggFull = pen.harvestType === 'egg' && pen.groundEggs.length >= eggCap;
          if (!eggFull && pen.troughGrass >= mealCost) {
            const ex = r.x + 24, ey = Math.max(r.y + 22, Math.min(r.y + r.h - 22, ty)), d = dist(a.x, a.y, ex, ey);
            if (d > 14) { a.dir = ex >= a.x ? 1 : -1; a.x += ((ex-a.x)/d)*78*dt; a.y += ((ey-a.y)/d)*78*dt; a.hopPhase += dt * 12; }
            else { pen.troughGrass -= mealCost; a.state = 'producing'; a.cd = pen.prodCD; a.woolGrow = 0; }
          } else roamAnimal(a, r, dt, 24);
        } else if (a.state === 'producing') {
          roamAnimal(a, r, dt, 34); a.cd -= dt; a.woolGrow = Math.min(1, 1 - a.cd / pen.prodCD);
          if (a.cd <= 0) {
            if (state.onboardingStep >= 3 && pen.poops.length < poopCfg.max_poops_per_pen && Math.random() < poopCfg.poop_chance_on_prod) {
              const px = Math.max(r.x + 24, Math.min(r.x + r.w - 24, a.x + (Math.random() * 24 - 12)));
              const py = Math.max(r.y + 26, Math.min(r.y + r.h - 22, a.y + (Math.random() * 24 - 12)));
              pen.poops.push({ x: px, y: py });
              if (pen.poops.length === poopCfg.sick_poop_threshold) {
                showToast(`💩 ${pen.name} 粪便堆积 (${pen.poops.length}处)，动物生病几率大幅上升！`);
                pushSideAlert('poop_' + pen.key, 'info', '💩', `${pen.name}粪便堆积`, `已达 ${pen.poops.length} 处，快去清理以免动物生病！`, r.x + r.w / 2, r.y + r.h / 2, 7.0);
              }
            }
            if (pen.harvestType === 'egg') {
              for (let k = 0; k < pen.qtyLv; k++) {
                if (pen.groundEggs.length < eggCap) pen.groundEggs.push({ x: Math.max(r.x+22, Math.min(r.x+r.w-22, a.x+(Math.random()*28-14))), y: Math.max(r.y+22, Math.min(r.y+r.h-22, a.y+(Math.random()*28-14))) });
              }
              a.state = 'hungry';
            } else { a.state = 'ready'; a.woolGrow = 1; }
          }
        } else if (a.state === 'ready') roamAnimal(a, r, dt, 18);
      }
    }

    // 2->1 Processing Machines (+65%/lv speed, dynamic hopperCaps + tossed output pile)
    for (const m of state.machines) {
      if (!m.unlocked) continue;
      const hCap = m.hopperCaps[m.level - 1];
      const d = dist(pl.x, pl.y, m.cx, m.cy); m.overclocked = d < 54;
      const dPile = dist(pl.x, pl.y, m.outPilePos.x, m.outPilePos.y);
      if (d < 48) {
        if (pl.bag[m.inKey] > 0 && m.inBuf < hCap) {
          m.dropHold += dt / DROP_HOLD_DURATION;
          if (m.dropHold >= 1) {
            m.dropHold = 0;
            const g = Math.min(pl.bag[m.inKey], hCap - m.inBuf);
            pl.bag[m.inKey] -= g; m.inBuf += g; sfx.pop();
            addFloat(m.cx, m.cy - 28, `投料 +${g}${PRODUCTS[m.inKey].icon}`, '#ffe082');
          }
        } else m.dropHold = 0;
      } else m.dropHold = 0;
      if ((dPile < 46 || d < 46) && m.outBuf > 0 && getTotalBagCount() < getMaxCargo()) {
        const t = Math.min(m.outBuf, getMaxCargo() - getTotalBagCount());
        m.outBuf -= t; pl.bag[m.outKey] += t; sfx.pop();
        addFloat(m.outPilePos.x, m.outPilePos.y - 18, `捡起 +${t}${m.outIcon}`, '#ffe699');
      }

      if (m.inBuf >= m.inQty && m.outBuf < m.outCap) {
        m.timer += dt * (1 + (m.level - 1) * PP.machine_speed_bonus_per_lv) * (m.overclocked ? PP.player_overclock_mult : 1.0);
        if (m.timer >= m.baseCD) {
          m.timer = 0; m.inBuf -= m.inQty; m.outBuf++;
          spawnFlyingDrop(m.cx + 22, m.cy - 10, m.outPilePos.x, m.outPilePos.y, m.outIcon);
          if (d < 340) sfx.pop();
        }
      } else if (m.inBuf < m.inQty) m.timer = 0;
    }

    // Stock Shelves
    const shelfCap = getShelfCapacity();
    for (const s of state.shelves) {
      if (s.unlocked && s.items.length < shelfCap && dist(pl.x, pl.y, s.cx, s.cy) < 44) {
        for (const k of ['cheese','sweater','cake','milk','wool','hay_bale','egg']) {
          while (pl.bag[k] > 0 && s.items.length < shelfCap) { pl.bag[k]--; s.items.push(k); sfx.pop(); }
        }
      }
    }

    // Targeted Wholesale Bulk Order Truck (★4 or 35% unlock, pre-forecasted orders, incremental load, 1.15x gold + 1.5x gems!)
    if (isTruckUnlocked()) {
      if (!state.truck.order) state.truck.order = generateWholesaleOrder();
      if (state.truck.todayCount >= WD.max_trucks_per_game_day) {
        state.truck.state = 'away';
      } else if (state.truck.state === 'away') {
        state.truck.cd -= dt;
        if (state.truck.cd <= 0) {
          state.truck.state = 'ready'; state.truck.stayLeft = state.truck.maxStay;
          const ordTxt = state.truck.order.items.map(it => `${PRODUCTS[it.key].icon}×${it.req}`).join(' ');
          showToast(`🚚💎 批发收购车进站！本班收购 ${ordTxt}，完单享 1.15×金币 + 1.5×钻石！`);
          pushSideAlert('truck_ready', 'info', '🚚', '批发收购车进站！', `本班定向收购 ${ordTxt}（停靠${state.truck.maxStay}秒）`, TRUCK_DROP_POS.x, TRUCK_DROP_POS.y, 9.0);
        }
      } else {
        state.truck.stayLeft -= dt;
        if (state.truck.stayLeft <= 0) {
          settleWholesaleTruck(false);
        } else if (dist(pl.x, pl.y, TRUCK_DROP_POS.x, TRUCK_DROP_POS.y) < 52) {
          const ord = state.truck.order;
          let loadedAny = 0;
          for (const it of ord.items) {
            const need = it.req - it.got;
            if (need > 0 && pl.bag[it.key] > 0) {
              const take = Math.min(need, pl.bag[it.key]);
              pl.bag[it.key] -= take;
              it.got += take;
              loadedAny += take;
              addFloat(TRUCK_DROP_POS.x, TRUCK_DROP_POS.y - 26, `📦 装车 +${take}${PRODUCTS[it.key].icon} (${it.got}/${it.req})`, '#9ee8ff');
            }
          }
          if (loadedAny > 0) {
            sfx.pop();
            const allDone = ord.items.every(it => it.got >= it.req);
            if (allDone) settleWholesaleTruck(true);
          }
        }
      }
    }

    updateVisibleHelpers(dt);
    // Gently decay interrupted healing progress if neither player nor vet is treating this frame
    for (const pen of state.pens) {
      if (!pen.unlocked) continue;
      for (const a of pen.animals) {
        if (a.state === 'sick' && !a.beingHealed && a.healProgress > 0) {
          a.healProgress = Math.max(0, a.healProgress - dt * 0.35);
        }
      }
    }
    updateTrafficAndCustomers(dt, night);
    updateRaccoons(dt);

    // Player auto-sweeps shop trash on approach
    const sweepR = (SE.shop_environment && SE.shop_environment.player_sweep_radius_px) || 42;
    for (let i = state.shopTrash.length - 1; i >= 0; i--) {
      const tr = state.shopTrash[i];
      if (dist(pl.x, pl.y, tr.x, tr.y) <= sweepR) {
        state.shopTrash.splice(i, 1); sfx.pop();
        spawnGrassParticles(tr.x, tr.y, '#a8f5b8', 6);
        addFloat(tr.x, tr.y - 16, '🧹 清理垃圾！', '#a8f5b8');
      }
    }

    // 65px Cash Magnet Radius!
    for (let i = state.cashStacks.length - 1; i >= 0; i--) {
      const cs = state.cashStacks[i];
      const d = dist(pl.x, pl.y, cs.x, cs.y);
      if (d <= CASH_MAGNET_R) {
        if (d > 18) { cs.x += ((pl.x - cs.x) / d) * 420 * dt; cs.y += ((pl.y - cs.y) / d) * 420 * dt; }
        else { state.gold += cs.amount; state.cashStacks.splice(i, 1); sfx.coin(); addFloat(pl.x, pl.y - 22, `+${cs.amount}G`, '#ffe066'); }
      }
    }

    updatePads(dt);
    updateOnboarding();
    if (!state.stage2Unlocked) checkStage2Gate();

    for (let i = floatTexts.length - 1; i >= 0; i--) { floatTexts[i].y -= 28 * dt; floatTexts[i].life -= dt; if (floatTexts[i].life <= 0) floatTexts.splice(i, 1); }
    for (let i = soundWaves.length - 1; i >= 0; i--) { soundWaves[i].r += 420 * dt; soundWaves[i].alpha = Math.max(0, 1 - soundWaves[i].r / soundWaves[i].maxR); if (soundWaves[i].r >= soundWaves[i].maxR) soundWaves.splice(i, 1); }
    for (let i = particles.length - 1; i >= 0; i--) { const pt = particles[i]; pt.x += pt.vx*dt; pt.y += pt.vy*dt; pt.vy += 170*dt; pt.rot += pt.vrot*dt; pt.life -= dt; if (pt.life <= 0) particles.splice(i, 1); }
    for (let i = tireTracks.length - 1; i >= 0; i--) { tireTracks[i].life -= dt; if (tireTracks[i].life <= 0) tireTracks.splice(i, 1); }
    for (let i = smokePuffs.length - 1; i >= 0; i--) { const sm = smokePuffs[i]; sm.y -= 22*dt; sm.r += 7*dt; sm.life -= dt; if (sm.life <= 0) smokePuffs.splice(i, 1); }
    for (let i = flyingDrops.length - 1; i >= 0; i--) {
      const fd = flyingDrops[i];
      fd.t += dt / fd.dur;
      if (fd.t >= 1) {
        spawnGrassParticles(fd.tx, fd.ty, '#ffe082', 4);
        flyingDrops.splice(i, 1);
      }
    }
    if (cameraPeek) {
      cameraPeek.left -= dt;
      if (cameraPeek.left <= 0) cameraPeek = null;
    }
    if (sideAlerts.length > 0) {
      let changed = false;
      for (let i = sideAlerts.length - 1; i >= 0; i--) {
        sideAlerts[i].life -= dt;
        if (sideAlerts[i].life <= 0) { sideAlerts.splice(i, 1); changed = true; }
      }
      if (changed || Math.floor((globalTime - dt) * 3) !== Math.floor(globalTime * 3)) renderSideAlerts();
    }
  }

  // =========================================================================
  // 8. COZY 2.5D VECTOR RENDERERS (9:16 PORTRAIT)
  // =========================================================================
  function roundRect(c, x, y, w, h, r) {
    c.beginPath(); c.moveTo(x+r, y); c.lineTo(x+w-r, y); c.quadraticCurveTo(x+w, y, x+w, y+r);
    c.lineTo(x+w, y+h-r); c.quadraticCurveTo(x+w, y+h, x+w-r, y+h);
    c.lineTo(x+r, y+h); c.quadraticCurveTo(x, y+h, x, y+h-r);
    c.lineTo(x, y+r); c.quadraticCurveTo(x, y, x+r, y); c.closePath();
  }

  function drawDropConfirmRing(cx, cy, radius, progress) {
    ctx.save(); ctx.translate(cx, cy);
    ctx.strokeStyle = progress > 0 ? 'rgba(255,152,0,0.45)' : 'rgba(140,94,42,0.28)';
    ctx.lineWidth = 2.2; ctx.setLineDash([5, 4]);
    ctx.beginPath(); ctx.arc(0, 0, radius, 0, Math.PI * 2); ctx.stroke(); ctx.setLineDash([]);
    if (progress > 0) {
      ctx.fillStyle = 'rgba(255,160,0,0.16)'; ctx.beginPath(); ctx.arc(0, 0, radius, 0, Math.PI * 2); ctx.fill();
      ctx.strokeStyle = '#ff9800'; ctx.lineWidth = 4.5;
      ctx.beginPath(); ctx.arc(0, 0, radius, -Math.PI / 2, -Math.PI / 2 + Math.PI * 2 * Math.min(1, progress)); ctx.stroke();
    }
    ctx.restore();
  }

  const PILE_OFFSETS = [
    [-9, 5], [0, 6], [9, 5], [-5, 1], [5, 1], [0, -2],
    [-11, -1], [11, -1], [-6, -5], [6, -5], [0, -8], [3, -11]
  ];
  function drawOutputPile(x, y, icon, count, maxCap) {
    ctx.save(); ctx.translate(x, y);
    // Warm wooden output pallet mat
    ctx.fillStyle = 'rgba(40,26,12,0.18)'; roundRect(ctx, -20, -12, 42, 30, 8); ctx.fill();
    ctx.fillStyle = count > 0 ? '#fdf2d6' : 'rgba(235,214,176,0.72)';
    ctx.strokeStyle = count > 0 ? '#e69d1f' : '#a88452'; ctx.lineWidth = count > 0 ? 2.2 : 1.5;
    if (count === 0) ctx.setLineDash([4, 3]);
    roundRect(ctx, -20, -15, 40, 29, 7); ctx.fill(); ctx.stroke();
    ctx.setLineDash([]);

    if (count > 0) {
      // Gentle pulsing pickup halo so players immediately know they can scoop up the pile!
      const pulse = 0.55 + Math.sin(globalTime * 5) * 0.25;
      ctx.strokeStyle = `rgba(255, 193, 7, ${pulse})`; ctx.lineWidth = 2;
      ctx.beginPath(); ctx.ellipse(0, 0, 23, 17, 0, 0, Math.PI * 2); ctx.stroke();
      const showN = Math.min(PILE_OFFSETS.length, count);
      ctx.font = '13px sans-serif'; ctx.textAlign = 'center';
      for (let i = 0; i < showN; i++) {
        const [ox, oy] = PILE_OFFSETS[i];
        ctx.fillText(icon, ox, oy + 4);
      }
      // Crisp count pill
      const full = count >= maxCap;
      ctx.fillStyle = full ? 'rgba(216,67,21,0.92)' : 'rgba(58,38,16,0.88)';
      roundRect(ctx, -18, 12, 36, 13, 5); ctx.fill();
      ctx.fillStyle = full ? '#fff3e0' : '#ffe89e'; ctx.font = 'bold 9px sans-serif';
      ctx.fillText(full ? `满×${count}` : `捡×${count}`, 0, 21.5);
    } else {
      ctx.fillStyle = '#8c6d46'; ctx.font = 'bold 8.5px sans-serif'; ctx.textAlign = 'center';
      ctx.fillText('成品堆', 0, 3);
    }
    ctx.restore();
  }

  function drawFlyingDrops() {
    for (const fd of flyingDrops) {
      const p = Math.max(0, Math.min(1, fd.t));
      const x = fd.sx + (fd.tx - fd.sx) * p;
      const groundY = fd.sy + (fd.ty - fd.sy) * p;
      const arc = Math.sin(p * Math.PI) * 40;
      ctx.save();
      ctx.fillStyle = 'rgba(35,24,10,0.22)';
      ctx.beginPath(); ctx.ellipse(x, groundY + 4, 7 * (1 - arc / 90), 3.5, 0, 0, Math.PI * 2); ctx.fill();
      ctx.translate(x, groundY - arc);
      ctx.rotate(p * Math.PI * 1.5);
      ctx.font = '16px sans-serif'; ctx.textAlign = 'center';
      ctx.fillText(fd.icon, 0, 5);
      ctx.restore();
    }
  }

  function draw25DBaler() {
    const b = state.baler, cfg = getBalerCfg();
    drawDropConfirmRing(BALER_POS.cx, BALER_POS.cy, 50, b.dropHold);
    drawOutputPile(BALER_PILE_POS.x, BALER_PILE_POS.y, '🌾', b.outBuf, cfg.outCap);
    ctx.save(); ctx.translate(BALER_POS.cx, BALER_POS.cy);
    ctx.fillStyle = 'rgba(40,26,12,0.22)'; roundRect(ctx, -45, -28, 92, 68, 10); ctx.fill();
    ctx.fillStyle = b.overclocked ? '#ffefc2' : '#f7ebd2';
    ctx.strokeStyle = b.overclocked ? '#ff8c00' : '#8c5e2a'; ctx.lineWidth = 2.4;
    roundRect(ctx, -44, -33, 88, 66, 10); ctx.fill(); ctx.stroke();
    ctx.fillStyle = '#c98223'; roundRect(ctx, -48, -41, 96, 15, 6); ctx.fill();
    ctx.font = '18px sans-serif'; ctx.textAlign = 'center'; ctx.fillText('🌾', 0, -4);
    ctx.fillStyle = '#3a2b1c'; ctx.font = 'bold 10px sans-serif'; ctx.fillText(`打包机 Lv.${b.level}`, 0, 12);
    ctx.fillStyle = '#5c3d16'; ctx.font = 'bold 9.5px sans-serif'; ctx.fillText(`${b.hopper}/${cfg.hopperCap}→${b.outBuf}捆`, 0, 25);
    if (b.timer > 0) {
      ctx.fillStyle = 'rgba(0,0,0,0.35)'; roundRect(ctx, -30, -22, 60, 5, 2.5); ctx.fill();
      ctx.fillStyle = '#ff9800'; roundRect(ctx, -30, -22, 60 * (b.timer / cfg.baseCD), 5, 2.5); ctx.fill();
    }
    ctx.restore();
  }

  function draw25DMachine(m) {
    if (m.unlocked) {
      drawDropConfirmRing(m.cx, m.cy, 48, m.dropHold);
      drawOutputPile(m.outPilePos.x, m.outPilePos.y, m.outIcon, m.outBuf, m.outCap);
    }
    ctx.save(); ctx.translate(m.cx, m.cy);
    ctx.fillStyle = 'rgba(40,26,12,0.22)'; roundRect(ctx, -45, -28, 92, 68, 10); ctx.fill();
    ctx.fillStyle = m.unlocked ? (m.overclocked ? '#ffefc2' : '#f7ebd2') : 'rgba(130,105,70,0.28)';
    ctx.strokeStyle = m.overclocked ? '#ff8c00' : '#8c5e2a'; ctx.lineWidth = 2.4;
    roundRect(ctx, -44, -33, 88, 66, 10); ctx.fill(); ctx.stroke();
    ctx.fillStyle = m.unlocked ? (m.key==='bakery'?'#c85a3b':(m.key==='loom'?'#4a7eb3':'#d49a2a')) : '#8c8172';
    roundRect(ctx, -48, -41, 96, 15, 6); ctx.fill();
    ctx.font = '18px sans-serif'; ctx.textAlign = 'center'; ctx.fillText(m.icon, 0, -4);
    ctx.fillStyle = '#3a2b1c'; ctx.font = 'bold 10px sans-serif';
    ctx.fillText(m.unlocked ? `${m.name} Lv.${m.level}` : `${m.name}(未建)`, 0, 12);
    if (m.unlocked) {
      ctx.font = '9.5px sans-serif'; ctx.fillText(`料${m.inBuf}/${m.hopperCaps[m.level-1]}→${m.outBuf}${m.outIcon}`, 0, 25);
      if (m.timer > 0) {
        ctx.fillStyle = 'rgba(0,0,0,0.35)'; roundRect(ctx, -30, -22, 60, 5, 2.5); ctx.fill();
        ctx.fillStyle = '#ff9800'; roundRect(ctx, -30, -22, 60 * Math.min(1, m.timer / m.baseCD), 5, 2.5); ctx.fill();
      }
    }
    ctx.restore();
  }

  // Cute Masked Raccoon Renderer (replaces human thief!)
  function drawRaccoon(th) {
    const bob = Math.abs(Math.sin(th.walkPhase)) * 3.2;
    ctx.save(); ctx.translate(th.x, th.y);
    ctx.fillStyle = 'rgba(0,0,0,0.2)'; ctx.beginPath(); ctx.ellipse(0, 11, 12, 4.8, 0, 0, Math.PI * 2); ctx.fill();
    ctx.save(); ctx.translate(0, -bob);
    // Striped fluffy tail
    ctx.save(); ctx.rotate(-0.4 + Math.sin(globalTime * 8) * 0.18);
    ctx.fillStyle = '#8d7b6d'; ctx.beginPath(); ctx.ellipse(-12, 4, 9, 4.8, -0.3, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = '#3e332c'; ctx.fillRect(-16, 1, 3, 6); ctx.fillRect(-10, 1, 3, 6);
    ctx.restore();
    // Plump raccoon body
    ctx.fillStyle = th.hitFlash > 0.2 ? '#ffab91' : '#8d7b6d';
    ctx.strokeStyle = '#4e4037'; ctx.lineWidth = 1.5;
    ctx.beginPath(); ctx.ellipse(0, 3, 10, 8, 0, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
    // Pointy ears
    ctx.fillStyle = '#5d4d42';
    ctx.beginPath(); ctx.moveTo(-8, -9); ctx.lineTo(-4, -16); ctx.lineTo(-1, -9); ctx.fill();
    ctx.beginPath(); ctx.moveTo(8, -9); ctx.lineTo(4, -16); ctx.lineTo(1, -9); ctx.fill();
    // Head & bandit mask
    ctx.fillStyle = '#bcaaa4'; ctx.beginPath(); ctx.arc(0, -6, 8, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = '#2d241e'; roundRect(ctx, -7.5, -9, 15, 5, 2.5); ctx.fill();
    ctx.fillStyle = '#fff'; ctx.beginPath(); ctx.arc(-3.2, -6.6, 1.5, 0, Math.PI * 2); ctx.arc(3.2, -6.6, 1.5, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = '#222'; ctx.beginPath(); ctx.arc(0, -3, 1.6, 0, Math.PI * 2); ctx.fill();
    if (th.stolen.length > 0) {
      ctx.fillStyle = '#ffe082'; ctx.beginPath(); ctx.arc(10, 1, 6.5, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = '#3b2716'; ctx.font = 'bold 9px sans-serif'; ctx.textAlign = 'center'; ctx.fillText(th.stolen.length, 10, 4);
    }
    ctx.restore();
    ctx.fillStyle = 'rgba(0,0,0,0.5)'; roundRect(ctx, -15, -26, 30, 5, 2.5); ctx.fill();
    ctx.fillStyle = '#ff7043'; roundRect(ctx, -15, -26, 30 * (Math.max(0, th.hp) / th.maxHp), 5, 2.5); ctx.fill();
    ctx.fillStyle = '#ffccbc'; ctx.font = 'bold 9.5px sans-serif'; ctx.textAlign = 'center';
    ctx.fillText(`🦝浣熊 ${th.stolen.length}/${th.targetLoot}`, 0, -29);
    ctx.restore();
  }

  function drawHelperUnit(u, roleKey) {
    if (u.offMap) return;
    const cfg = HELPER_ROLES[roleKey], bob = Math.abs(Math.sin(u.walkPhase || 0)) * 3;
    ctx.save(); ctx.translate(u.x, u.y);
    ctx.fillStyle = 'rgba(0,0,0,0.22)'; ctx.beginPath(); ctx.ellipse(0, 11, 11, 4.5, 0, 0, Math.PI*2); ctx.fill();
    ctx.save(); ctx.translate(0, -bob);
    ctx.fillStyle = cfg.shirt; ctx.strokeStyle = 'rgba(0,0,0,0.35)'; ctx.lineWidth = 1.5; roundRect(ctx, -8, -3, 16, 13, 5); ctx.fill(); ctx.stroke();
    ctx.fillStyle = '#ffdbb5'; ctx.beginPath(); ctx.arc(0, -8, 6.8, 0, Math.PI*2); ctx.fill();
    ctx.fillStyle = cfg.hat; ctx.strokeStyle = 'rgba(0,0,0,0.3)'; ctx.lineWidth = 1.3;
    ctx.beginPath(); ctx.ellipse(0, -13, 10, 4.2, 0, 0, Math.PI*2); ctx.fill(); ctx.stroke();
    ctx.beginPath(); ctx.arc(0, -14, 5.2, Math.PI, 0); ctx.fill(); ctx.stroke();
    if (roleKey === 'security') {
      ctx.font = '11px sans-serif'; ctx.textAlign = 'center';
      ctx.fillText(u.duty === 'guard' ? '🏏' : '🧹', 11, 4);
    }
    ctx.restore();
    if (u.speechTimer > 0 && u.speechText) {
      ctx.save(); ctx.font = 'bold 9.5px sans-serif';
      const tw = Math.max(52, ctx.measureText(u.speechText).width + 12);
      ctx.fillStyle = 'rgba(255,250,232,0.95)'; ctx.strokeStyle = '#c99450'; ctx.lineWidth = 1.5;
      roundRect(ctx, -tw / 2, -42, tw, 17, 6); ctx.fill(); ctx.stroke();
      ctx.fillStyle = '#3b2716'; ctx.textAlign = 'center'; ctx.fillText(u.speechText, 0, -30);
      ctx.restore();
    } else if (u.carryKey) {
      ctx.fillStyle = 'rgba(255,250,232,0.92)'; ctx.beginPath(); ctx.arc(0, -24, 9, 0, Math.PI*2); ctx.fill();
      ctx.font = '11px sans-serif'; ctx.textAlign = 'center';
      ctx.fillText(u.carryKey === 'grass' ? '🌿' : PRODUCTS[u.carryKey].icon, 0, -20);
    }
    ctx.restore();
  }

  function drawGrassTuft(g, q, night) {
    const ratio = g.maxHp > 0 ? g.hp / g.maxHp : 0;
    const mature = ratio >= GS.mature_harvest_hp_ratio;
    const sway = Math.sin(globalTime * 2.4 + g.sway) * 2.3 + g.bend * 6.5;
    ctx.save(); ctx.translate(g.x, g.y);
    if (g.scaleBounce > 0) ctx.scale(1 + g.scaleBounce * 0.16, 1 - g.scaleBounce * 0.18);
    if (g.bend > 0) ctx.scale(1.08, 0.72);
    if (ratio <= 0.10) {
      ctx.fillStyle = 'rgba(42,66,26,0.5)'; ctx.beginPath(); ctx.ellipse(0, 3, 7.5, 3.8, 0, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = q.dark; ctx.fillRect(-4, -1, 2.5, 4); ctx.fillRect(1, -2, 2.5, 4.5);
    } else {
      const h = mature ? 19.5 : (ratio > 0.4 ? 11.5 : 6.8);
      ctx.globalAlpha = mature ? 1.0 : 0.78;
      ctx.fillStyle = 'rgba(20,45,12,0.2)'; ctx.beginPath(); ctx.ellipse(0, 4, 9.5, 4.2, 0, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = g.hitFlash > 0.2 ? '#fff4b8' : q.dark; blade(-8,3,-10+sway*0.7,3-h*0.85,-3,3); blade(3,3,9+sway*0.8,3-h*0.8,9,3);
      ctx.fillStyle = g.hitFlash > 0.2 ? '#fff9d6' : q.mid; blade(-5,4,-4+sway,4-h*1.05,1,4); blade(0,4,4+sway,4-h*0.95,6,4);
      ctx.fillStyle = g.hitFlash > 0.2 ? '#ffffff' : q.light; blade(-2,4,sway*1.15,4-h*1.12,3,4);
      ctx.globalAlpha = 1.0;
      if (night && Math.sin(globalTime * 4 + g.sway) > 0.35) {
        ctx.fillStyle = '#b3e5fc'; ctx.beginPath(); ctx.arc(sway * 0.8, 3 - h * 0.9, 2.2, 0, Math.PI * 2); ctx.fill();
      } else if (mature && q.accent) {
        ctx.fillStyle = q.accent; ctx.beginPath(); ctx.arc(sway * 0.9, 4 - h * 0.96, 2.4, 0, Math.PI * 2); ctx.fill();
      }
    }
    ctx.restore();
  }
  function blade(x1,y1,tx,ty,x2,y2) { ctx.beginPath(); ctx.moveTo(x1,y1); ctx.quadraticCurveTo((x1+tx)/2,(y1+ty)/2-2,tx,ty); ctx.quadraticCurveTo((x2+tx)/2,(y2+ty)/2-2,x2,y2); ctx.closePath(); ctx.fill(); }

  function drawWoodenFence(r) {
    const gt = r.y + r.h/2 - 26, gb = r.y + r.h/2 + 26;
    ctx.strokeStyle = '#8f5a2b'; ctx.lineWidth = 6.5; ctx.lineCap = 'round';
    ctx.beginPath(); ctx.moveTo(r.x, gt); ctx.lineTo(r.x, r.y); ctx.lineTo(r.x+r.w, r.y);
    ctx.lineTo(r.x+r.w, r.y+r.h); ctx.lineTo(r.x, r.y+r.h); ctx.lineTo(r.x, gb); ctx.stroke();
    const dp = (px, py) => { ctx.fillStyle = '#6b3f19'; ctx.beginPath(); ctx.arc(px, py+1.5, 5, 0, Math.PI*2); ctx.fill(); ctx.fillStyle = '#c2884c'; ctx.beginPath(); ctx.arc(px, py, 4, 0, Math.PI*2); ctx.fill(); };
    for (let x = r.x; x <= r.x + r.w; x += 48) { dp(x, r.y); dp(x, r.y + r.h); }
    for (let y = r.y; y <= r.y + r.h; y += 44) { dp(r.x + r.w, y); if (y < gt || y > gb) dp(r.x, y); }
  }

  function drawAnimal(a, pen, night) {
    const sleeping = night && a.state !== 'sick';
    const hop = (sleeping || a.state === 'sick') ? 0 : Math.abs(Math.sin(a.hopPhase)) * 3.2;
    ctx.save(); ctx.translate(a.x, a.y);
    ctx.fillStyle = 'rgba(0,0,0,0.18)'; ctx.beginPath(); ctx.ellipse(0, 10, 12, 5, 0, 0, Math.PI * 2); ctx.fill();
    ctx.save(); ctx.translate(0, -hop); ctx.scale(a.dir, sleeping ? 0.88 : 1);
    if (pen.key === 'chicken') {
      ctx.fillStyle = '#fff9ec'; ctx.strokeStyle = '#c4a97d'; ctx.lineWidth = 1.4; ctx.beginPath(); ctx.ellipse(0,1,10.5,8.5,0,0,Math.PI*2); ctx.fill(); ctx.stroke();
      ctx.beginPath(); ctx.arc(6.5,-5.5,5.5,0,Math.PI*2); ctx.fill(); ctx.stroke();
      ctx.fillStyle = '#e53935'; ctx.beginPath(); ctx.arc(6,-11,2.4,0,Math.PI*2); ctx.fill();
      ctx.fillStyle = '#ff9800'; ctx.beginPath(); ctx.moveTo(11,-6); ctx.lineTo(16,-4.5); ctx.lineTo(11,-2.5); ctx.closePath(); ctx.fill();
    } else if (pen.key === 'sheep') {
      ctx.fillStyle = '#e8dfd1'; ctx.beginPath(); ctx.ellipse(0,0,12,9,0,0,Math.PI*2); ctx.fill();
      const wg = a.state === 'ready' ? 1 : a.woolGrow;
      if (wg > 0.15) { const r = 4.2 + wg * 4.8; ctx.fillStyle = '#fff'; for (const [ox,oy] of [[-6,-3],[0,-5],[6,-3],[-5,3],[2,3]]) { ctx.beginPath(); ctx.arc(ox,oy,r,0,Math.PI*2); ctx.fill(); } }
      ctx.fillStyle = '#4a3f38'; ctx.beginPath(); ctx.ellipse(11,-2,5.8,4.8,0,0,Math.PI*2); ctx.fill();
    } else {
      ctx.fillStyle = '#fff'; ctx.strokeStyle = '#999'; ctx.lineWidth = 1.4; roundRect(ctx,-13,-8,25,16,6.5); ctx.fill(); ctx.stroke();
      ctx.fillStyle = '#3d332d'; ctx.beginPath(); ctx.ellipse(-4,-2,4.8,3.8,0.3,0,Math.PI*2); ctx.fill();
      ctx.fillStyle = '#fff'; ctx.beginPath(); ctx.arc(12,-4,6.5,0,Math.PI*2); ctx.fill(); ctx.stroke();
      ctx.fillStyle = '#f7b2b7'; ctx.beginPath(); ctx.ellipse(16,-1,4.2,3.2,0,0,Math.PI*2); ctx.fill();
    }
    ctx.restore();
    if (a.state === 'sick') {
      const hpct = Math.max(0, Math.min(1, a.healProgress || 0));
      if (hpct > 0.01) {
        // Active timed healing visual: pulsing green ring + live progress bar & remaining seconds
        ctx.strokeStyle = 'rgba(102,187,106,0.82)'; ctx.lineWidth = 2.6;
        ctx.beginPath(); ctx.arc(0, 0, 17, -Math.PI / 2, -Math.PI / 2 + Math.PI * 2 * hpct); ctx.stroke();
        ctx.fillStyle = 'rgba(20,52,28,0.9)'; roundRect(ctx, -24, -36, 48, 18, 5); ctx.fill();
        ctx.fillStyle = '#c8e6c9'; ctx.font = 'bold 8.5px sans-serif'; ctx.textAlign = 'center';
        const remS = Math.max(0, (1 - hpct) * (PS.heal_duration_sec || 2.4));
        ctx.fillText(`💊治疗 ${remS.toFixed(1)}s`, 0, -25.5);
        ctx.fillStyle = 'rgba(255,255,255,0.22)'; roundRect(ctx, -20, -22, 40, 3.5, 2); ctx.fill();
        ctx.fillStyle = '#69f0ae'; roundRect(ctx, -20, -22, 40 * hpct, 3.5, 2); ctx.fill();
      } else {
        ctx.font = '15px sans-serif'; ctx.textAlign = 'center'; ctx.fillText('🤒', 0, -19);
      }
    }
    else if (sleeping) { ctx.fillStyle = '#c9dcff'; ctx.font = 'bold 11px sans-serif'; ctx.textAlign = 'center'; ctx.fillText('💤', 7, -17); }
    else if (a.state === 'ready') { ctx.font = '14px sans-serif'; ctx.textAlign = 'center'; ctx.fillText(pen.harvestType === 'shear' ? '✂️' : '🪣', 0, -20); }
    else if (a.state === 'producing') { const pct = Math.max(0, 1 - a.cd / pen.prodCD); ctx.fillStyle = 'rgba(0,0,0,0.4)'; roundRect(ctx,-13,-21,26,4.5,2); ctx.fill(); ctx.fillStyle = '#8ef582'; roundRect(ctx,-13,-21,26*pct,4.5,2); ctx.fill(); }
    ctx.restore();
  }

  function draw25DPad(pad) {
    const canAfford = pad.cost === 0 || state.gold >= pad.cost;
    const blink = pad.isFieldAd && pad.fieldAdRef.life < MO.field_pickup_ads.blink_last_sec && Math.floor(globalTime * 8) % 2 === 0;
    const hw = pad.compact ? pad.r + 9 : pad.r + 12, hh = pad.compact ? pad.r + 1 : pad.r - 1;
    ctx.save(); ctx.translate(pad.x, pad.y);
    if (blink) ctx.globalAlpha = 0.45;
    ctx.fillStyle = 'rgba(35,24,12,0.32)'; roundRect(ctx, -hw, -hh + 3, hw * 2, hh * 2, pad.compact ? 8 : 11); ctx.fill();
    ctx.fillStyle = pad.isAd ? '#fff3cc' : (canAfford ? '#fdf5e2' : '#cfc5b2');
    ctx.strokeStyle = canAfford ? pad.color : '#8c8170'; ctx.lineWidth = pad.compact ? 2.2 : 2.8;
    roundRect(ctx, -hw, -hh, hw * 2, hh * 2, pad.compact ? 8 : 11); ctx.fill(); ctx.stroke();
    if (state.padHold.id === pad.id && state.padHold.progress > 0) {
      ctx.strokeStyle = '#ff9800'; ctx.lineWidth = 3.5;
      ctx.beginPath(); ctx.arc(0, 0, pad.r + 5, -Math.PI/2, -Math.PI/2 + Math.PI * 2 * state.padHold.progress); ctx.stroke();
    }
    ctx.fillStyle = '#332110'; ctx.font = pad.compact ? 'bold 9px sans-serif' : 'bold 10.5px sans-serif'; ctx.textAlign = 'center';
    ctx.fillText(`${pad.icon || ''}${pad.compact ? '' : ' '}${pad.label}`, 0, pad.compact ? -1 : -2);
    ctx.fillStyle = pad.isAd ? '#b85c00' : (canAfford ? '#2a6b24' : '#853232');
    ctx.font = pad.compact ? 'bold 8.5px sans-serif' : 'bold 9.5px sans-serif'; ctx.fillText(pad.sub, 0, pad.compact ? 9 : 11);
    ctx.restore();
  }

  function drawMowerChassis(tier, bladeAngle, binPct, q, frenzy, withDriver = true) {
    const scale = 1 + (tier - 1) * 0.12;
    ctx.save(); ctx.scale(scale, scale);
    // Shadow
    ctx.fillStyle = 'rgba(0,0,0,0.25)'; roundRect(ctx, -26, -15, 52, 34, 8); ctx.fill();
    // Rear grass bin (grows wider with tier)
    const binH = 18 + tier * 2;
    ctx.fillStyle = '#37474f'; roundRect(ctx, -29, -binH / 2, 13, binH, 4); ctx.fill();
    if (binPct > 0) { ctx.fillStyle = q.light; roundRect(ctx, -27, -binH / 2 + 2, 9 * binPct + 1, binH - 4, 2); ctx.fill(); }

    // Front cutter assembly evolves dramatically from T1 -> T5!
    const drawBlade = (bx, by, r, ang) => {
      ctx.save(); ctx.translate(bx, by);
      ctx.fillStyle = tier >= 5 ? 'rgba(0,229,255,0.45)' : '#455a64';
      ctx.beginPath(); ctx.arc(0, 0, r, 0, Math.PI * 2); ctx.fill();
      ctx.rotate(ang);
      ctx.strokeStyle = (frenzy || tier >= 4) ? '#ffd54f' : '#eceff1'; ctx.lineWidth = 3;
      ctx.beginPath(); ctx.moveTo(-r + 2.5, 0); ctx.lineTo(r - 2.5, 0); ctx.moveTo(0, -r + 2.5); ctx.lineTo(0, r - 2.5); ctx.stroke();
      ctx.restore();
    };
    if (tier === 1) {
      drawBlade(16, 0, 12.5, bladeAngle);
    } else if (tier === 2) {
      drawBlade(16, -9, 10.5, bladeAngle);
      drawBlade(16, 9, 10.5, -bladeAngle);
    } else if (tier === 3) {
      drawBlade(17, -13, 9.5, bladeAngle);
      drawBlade(20, 0, 10.5, -bladeAngle * 1.1);
      drawBlade(17, 13, 9.5, bladeAngle);
    } else {
      // T4 Golden Combine / T5 Star-Turbine Mega Reel Header
      const barH = tier === 5 ? 46 : 38;
      ctx.fillStyle = tier === 5 ? '#00acc1' : '#f9a825';
      ctx.strokeStyle = tier === 5 ? '#e0f7fa' : '#795548'; ctx.lineWidth = 2;
      roundRect(ctx, 13, -barH / 2, 13, barH, 4); ctx.fill(); ctx.stroke();
      // Spinning horizontal reel bars
      ctx.strokeStyle = tier === 5 ? '#80deea' : '#fff8e1'; ctx.lineWidth = 2;
      for (let i = -2; i <= 2; i++) {
        const yy = Math.sin(bladeAngle + i * 1.1) * (barH / 2 - 4);
        ctx.beginPath(); ctx.moveTo(15, yy); ctx.lineTo(24, yy); ctx.stroke();
      }
      if (tier === 5) {
        ctx.strokeStyle = 'rgba(124,240,252,0.65)'; ctx.lineWidth = 2.5;
        ctx.beginPath(); ctx.arc(19, 0, barH / 2 + 3, -Math.PI / 2, Math.PI / 2); ctx.stroke();
      }
    }

    // Wheels (T5 hover wings!)
    if (tier < 5) {
      ctx.fillStyle = '#222';
      roundRect(ctx, -16, -16, 11, 5, 2); ctx.fill(); roundRect(ctx, -16, 11, 11, 5, 2); ctx.fill();
      roundRect(ctx, 4, -15, 9, 4, 2); ctx.fill(); roundRect(ctx, 4, 11, 9, 4, 2); ctx.fill();
    } else {
      ctx.fillStyle = '#00bcd4'; roundRect(ctx, -15, -18, 22, 5, 3); ctx.fill(); roundRect(ctx, -15, 13, 22, 5, 3); ctx.fill();
    }

    // Chassis colors evolve by tier
    const bodyColors = [
      ['#e53935', '#8e1b18'], // T1 Red
      ['#f4511e', '#9a280a'], // T2 Orange-Red
      ['#1e88e5', '#0d47a1'], // T3 Heavy Blue
      ['#ffb300', '#8d5b00'], // T4 Golden Combine
      ['#26c6da', '#006064']  // T5 Star Turbine
    ][tier - 1];
    ctx.fillStyle = bodyColors[0]; ctx.strokeStyle = bodyColors[1]; ctx.lineWidth = 2;
    roundRect(ctx, -18, -11, 31, 22, 6); ctx.fill(); ctx.stroke();
    if (tier >= 3) {
      // Twin chrome exhausts / trim
      ctx.fillStyle = '#cfd8dc'; ctx.fillRect(-14, -13, 6, 3); ctx.fillRect(-14, 10, 6, 3);
    }
    ctx.fillStyle = tier >= 4 ? '#fff59d' : '#ffb300'; ctx.fillRect(7, -6, 5, 12);
    if (withDriver) {
      ctx.fillStyle = '#f4c56a'; ctx.strokeStyle = '#b37a24'; ctx.lineWidth = 1.6;
      ctx.beginPath(); ctx.arc(-4, 0, 8.8, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
      ctx.fillStyle = '#d9483b'; ctx.beginPath(); ctx.arc(-4, 0, 4.6, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = '#f4c56a'; ctx.beginPath(); ctx.arc(-4, 0, 3.2, 0, Math.PI * 2); ctx.fill();
    }
    ctx.restore();
  }

  function draw25DMowerGarage() {
    const g = BENCH_POS, tier = getMowerTier(), tc = getMowerTierCfg(), q = GRASS_QUALITIES[state.grassLv - 1];
    ctx.save(); ctx.translate(g.x, g.y - 10);
    // Floor pad shadow & concrete garage bay
    ctx.fillStyle = 'rgba(38,24,10,0.24)'; roundRect(ctx, -60, -32, 122, 70, 12); ctx.fill();
    ctx.fillStyle = '#ede0c8'; ctx.strokeStyle = '#9c5a18'; ctx.lineWidth = 2.6;
    roundRect(ctx, -58, -36, 116, 68, 12); ctx.fill(); ctx.stroke();
    // Striped workshop awning roof
    for (let x = -58; x < 58; x += 19.3) {
      ctx.fillStyle = ((x + 60) / 19.3 | 0) % 2 === 0 ? '#e67e22' : '#fff5df';
      ctx.fillRect(x, -42, Math.min(19.3, 58 - x), 15);
    }
    ctx.strokeStyle = '#7c3f0c'; ctx.lineWidth = 2; roundRect(ctx, -60, -43, 120, 17, 5); ctx.stroke();
    // Live parked harvester preview inside garage ONLY when parked (or while upgrading) — zero duplicates during auto-return!
    if (state.parkedMower.mode === 'parked' || benchOpen) {
      ctx.save(); ctx.translate(0, 2); ctx.scale(0.85, 0.85);
      drawMowerChassis(tier, globalTime * (benchOpen ? 10 : 2.2), state.player.grass / getMaxGrassBin(), q, state.buffs.frenzy > 0, false);
      ctx.restore();
    }
    ctx.fillStyle = '#4a2a0b'; ctx.font = 'bold 10px sans-serif'; ctx.textAlign = 'center';
    ctx.fillText(`🔧 收割机车库 · T${tier} ${tc.name}`, 0, -29);
    ctx.restore();
  }

  function drawPlayer(pl, night) {
    ctx.save(); ctx.translate(pl.x, pl.y);
    if (pl.swingFlash > 0) { ctx.strokeStyle = `rgba(255,215,64,${pl.swingFlash})`; ctx.lineWidth = 4; ctx.beginPath(); ctx.arc(0,0,42,pl.dir-0.9,pl.dir+0.9); ctx.stroke(); }
    if (pl.onStreet && !night) {
      ctx.strokeStyle = 'rgba(255,193,7,0.26)'; ctx.lineWidth = 2; ctx.setLineDash([6,6]); ctx.beginPath(); ctx.arc(0,0,SHOUT_RANGE,0,Math.PI*2); ctx.stroke(); ctx.setLineDash([]);
    } else {
      ctx.strokeStyle = pl.inMower ? (state.buffs.frenzy > 0 ? 'rgba(255,160,0,0.85)' : (getMowerTier() >= 4 ? 'rgba(255,215,64,0.72)' : 'rgba(138,226,52,0.58)')) : 'rgba(255,255,255,0.3)';
      ctx.lineWidth = pl.inMower && getMowerTier() >= 4 ? 2.8 : 2;
      ctx.beginPath(); ctx.arc(0, 0, pl.inMower ? getMowerRadius() : 26, 0, Math.PI * 2); ctx.stroke();
    }
    const q = GRASS_QUALITIES[state.grassLv - 1];
    if (pl.inMower) {
      ctx.save(); ctx.rotate(pl.dir);
      drawMowerChassis(getMowerTier(), pl.bladeAngle, Math.min(1, pl.grass / getMaxGrassBin()), q, state.buffs.frenzy > 0, true);
      ctx.restore();
    } else {
      const bob = Math.abs(Math.sin(pl.walkPhase)) * 3.2;
      ctx.fillStyle = 'rgba(0,0,0,0.22)'; ctx.beginPath(); ctx.ellipse(0,12,11,4.8,0,0,Math.PI*2); ctx.fill();
      ctx.save(); ctx.translate(0, -bob);
      ctx.fillStyle = '#3b6ea5'; ctx.strokeStyle = '#24476e'; ctx.lineWidth = 1.5; roundRect(ctx,-9,-3,18,13,5); ctx.fill(); ctx.stroke();
      ctx.fillStyle = '#ffdbb5'; ctx.beginPath(); ctx.arc(0,-8,7.2,0,Math.PI*2); ctx.fill();
      ctx.fillStyle = '#f4c56a'; ctx.strokeStyle = '#b37a24'; ctx.lineWidth = 1.5; ctx.beginPath(); ctx.ellipse(0,-13,11.5,4.8,0,0,Math.PI*2); ctx.fill(); ctx.stroke();
      ctx.restore();
    }
    const bagTotal = getTotalBagCount();
    const showGrass = pl.inMower || (bagTotal === 0 && pl.grass > 0);
    if (showGrass ? pl.grass > 0 : bagTotal > 0) {
      ctx.fillStyle = 'rgba(38,25,14,0.88)'; roundRect(ctx, -26, -38, 52, 15, 6); ctx.fill();
      ctx.fillStyle = showGrass ? '#a8f5b8' : '#ffe89e'; ctx.font = 'bold 10px sans-serif'; ctx.textAlign = 'center';
      ctx.fillText(showGrass ? `🌿${pl.grass}/${getMaxGrassBin()}` : `🎒${bagTotal}/${getMaxCargo()}`, 0, -27);
    }
    ctx.restore();
  }

  function drawCustomer(c, qIdx = -1, frontPct = 0, frontRemSec = 0) {
    const bob = Math.abs(Math.sin(c.walkPhase || 0)) * 2.4;
    ctx.save(); ctx.translate(c.x, c.y);
    ctx.fillStyle = 'rgba(0,0,0,0.18)'; ctx.beginPath(); ctx.ellipse(0,10,9.5,4.2,0,0,Math.PI*2); ctx.fill();
    ctx.save(); ctx.translate(0, -bob);
    ctx.fillStyle = c.shirt; roundRect(ctx,-7.5,-2,15,12,5); ctx.fill();
    ctx.fillStyle = '#ffdfc4'; ctx.beginPath(); ctx.arc(0,-7,6.2,0,Math.PI*2); ctx.fill();
    ctx.fillStyle = c.hair; ctx.beginPath(); ctx.arc(0,-9.2,6,Math.PI,0); ctx.fill();
    ctx.restore();
    if (c.state !== 'browsing' && c.state !== 'leaving') {
      const rem = Math.max(0, c.wantQty - c.gotQty);
      const isFront = c.state === 'checkout' && qIdx === 0;
      const bw = isFront ? 58 : 52;
      ctx.fillStyle = isFront && state.checkoutRate <= 0 ? '#ffebee' : '#fffdf7';
      roundRect(ctx, -bw / 2, -34, bw, 18, 6); ctx.fill();
      ctx.strokeStyle = (c.state === 'waiting' || (isFront && state.checkoutRate <= 0)) ? '#e53935' : (isFront ? '#2e7d32' : '#b89a70');
      ctx.lineWidth = isFront ? 1.8 : 1.5; ctx.stroke();
      ctx.fillStyle = '#222'; ctx.font = 'bold 10px sans-serif'; ctx.textAlign = 'center';
      if (rem > 0) {
        ctx.fillText(`${PRODUCTS[c.wantKey].icon}×${rem}`, 0, -21);
      } else if (isFront) {
        if (state.checkoutRate > 0) {
          // Mini progress bar inside front customer bubble + remaining seconds
          ctx.fillStyle = 'rgba(46,125,50,0.22)';
          roundRect(ctx, -bw / 2 + 2, -32, (bw - 4) * frontPct, 14, 4); ctx.fill();
          ctx.fillStyle = '#1b5e20';
          ctx.fillText(`⏱️${frontRemSec.toFixed(1)}s`, 0, -21);
          // Circular countdown ring to the right of bubble
          ctx.strokeStyle = 'rgba(0,0,0,0.2)'; ctx.lineWidth = 2.6;
          ctx.beginPath(); ctx.arc(bw / 2 + 9, -25, 7, 0, Math.PI * 2); ctx.stroke();
          ctx.strokeStyle = '#43a047'; ctx.lineWidth = 2.6;
          ctx.beginPath(); ctx.arc(bw / 2 + 9, -25, 7, -Math.PI / 2, -Math.PI / 2 + Math.PI * 2 * frontPct); ctx.stroke();
        } else {
          ctx.fillStyle = '#c62828';
          ctx.fillText('⏳等收银', 0, -21);
        }
      } else {
        ctx.fillText(qIdx > 0 ? `💵排#${qIdx + 1}` : '💵结账', 0, -21);
      }
    }
    ctx.restore();
  }

  function drawVehicleOrWalker(p) {
    ctx.save(); ctx.translate(p.x, p.y); ctx.scale(p.dir, 1);
    if (p.type === 'car') {
      ctx.fillStyle = p.color; roundRect(ctx, -44, -20, 88, 40, 10); ctx.fill();
      ctx.fillStyle = '#b3e5fc'; roundRect(ctx, -20, -15, 44, 30, 6); ctx.fill();
    } else if (p.type === 'trike') {
      ctx.fillStyle = '#f0b429'; roundRect(ctx, -30, -14, 40, 28, 5); ctx.fill();
      ctx.fillStyle = '#37474f'; roundRect(ctx, 10, -10, 18, 20, 4); ctx.fill();
    } else if (p.type === 'bike') {
      ctx.strokeStyle = '#222'; ctx.lineWidth = 2.2; ctx.beginPath(); ctx.arc(-11, 4, 6, 0, Math.PI*2); ctx.arc(11, 4, 6, 0, Math.PI*2); ctx.stroke();
      ctx.fillStyle = p.shirtColor; roundRect(ctx, -7, -12, 14, 10, 4); ctx.fill();
    } else {
      ctx.fillStyle = p.shirtColor; roundRect(ctx, -7, -2, 14, 11, 4); ctx.fill();
      ctx.fillStyle = '#ffdfc4'; ctx.beginPath(); ctx.arc(0, -7, 6, 0, Math.PI*2); ctx.fill();
    }
    ctx.restore();
  }

  function drawActiveQuestArrow() {
    const q = getActiveQuest();
    if (!q || isActiveQuestReady()) return;
    const tgt = q.target ? q.target() : null;
    if (!tgt) return;
    const dx = tgt.x - state.player.x, dy = tgt.y - state.player.y, d = Math.hypot(dx, dy);
    // Subtle golden directional arrow orbiting player when target is away
    if (d > 75) {
      const ang = Math.atan2(dy, dx);
      ctx.save();
      ctx.translate(state.player.x + Math.cos(ang) * 44, state.player.y + Math.sin(ang) * 44);
      ctx.rotate(ang);
      ctx.fillStyle = 'rgba(255, 224, 102, 0.92)'; ctx.strokeStyle = '#9c5a00'; ctx.lineWidth = 1.8;
      ctx.beginPath(); ctx.moveTo(10, 0); ctx.lineTo(-6, -6.5); ctx.lineTo(-3, 0); ctx.lineTo(-6, 6.5); ctx.closePath();
      ctx.fill(); ctx.stroke();
      ctx.restore();
    }
    // Bouncing beacon right above target location
    const bounce = Math.sin(globalTime * 6) * 7;
    ctx.save(); ctx.translate(tgt.x, tgt.y - 38 + bounce);
    ctx.fillStyle = '#ffeb3b'; ctx.strokeStyle = '#b26a00'; ctx.lineWidth = 2.4;
    ctx.beginPath(); ctx.moveTo(-11, -13); ctx.lineTo(11, -13); ctx.lineTo(0, 4); ctx.closePath(); ctx.fill(); ctx.stroke();
    ctx.restore();
  }

  function drawNorthernMountainVista(night) {
    // Sky backdrop above y = 40 (unwalkable northern mountain horizon)
    const skyGrad = ctx.createLinearGradient(0, -NORTH_EXT - 40, 0, 55);
    if (night) {
      skyGrad.addColorStop(0, '#121d3b'); skyGrad.addColorStop(0.7, '#223561'); skyGrad.addColorStop(1, '#314969');
    } else {
      skyGrad.addColorStop(0, '#8cc8ee'); skyGrad.addColorStop(0.65, '#c8e8f5'); skyGrad.addColorStop(1, '#e8f5d8');
    }
    ctx.fillStyle = skyGrad;
    ctx.fillRect(-40, -NORTH_EXT - 40, WORLD_W + 80, NORTH_EXT + 95);

    if (night) {
      // Twinkling stars & cozy crescent moon
      ctx.fillStyle = '#fff9c4';
      for (let i = 0; i < 28; i++) {
        const sx = (i * 173 + 40) % WORLD_W, sy = -NORTH_EXT + 14 + ((i * 67) % 145);
        const tw = 1.2 + Math.sin(globalTime * 2.5 + i) * 0.7;
        ctx.beginPath(); ctx.arc(sx, sy, tw, 0, Math.PI * 2); ctx.fill();
      }
      ctx.fillStyle = '#fff59d'; ctx.beginPath(); ctx.arc(1060, -NORTH_EXT + 74, 24, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = '#18264a'; ctx.beginPath(); ctx.arc(1070, -NORTH_EXT + 68, 21, 0, Math.PI * 2); ctx.fill();
    } else {
      // Soft warm drifting clouds
      ctx.fillStyle = 'rgba(255,253,245,0.82)';
      for (let i = 0; i < 5; i++) {
        const cx = ((i * 290 + globalTime * (8 + i * 2)) % (WORLD_W + 240)) - 120;
        const cy = -NORTH_EXT + 45 + (i % 3) * 34;
        ctx.beginPath(); ctx.ellipse(cx, cy, 52, 17, 0, 0, Math.PI * 2);
        ctx.ellipse(cx - 28, cy + 5, 32, 13, 0, 0, Math.PI * 2);
        ctx.ellipse(cx + 30, cy + 4, 34, 13, 0, 0, Math.PI * 2); ctx.fill();
      }
    }

    // Far misty alpine peaks + snow caps
    const farPeaks = [
      [-40, -65, 190, -255, 420, -55],
      [250, -55, 510, -285, 790, -50],
      [620, -50, 900, -268, 1180, -55],
      [960, -55, 1170, -235, 1340, -55]
    ];
    for (const [x1, y1, px, py, x2, y2] of farPeaks) {
      ctx.fillStyle = night ? '#2a3d61' : '#7ba6b8';
      ctx.beginPath(); ctx.moveTo(x1, y1); ctx.lineTo(px, py); ctx.lineTo(x2, y2); ctx.closePath(); ctx.fill();
      // Sunlit right slope
      ctx.fillStyle = night ? '#334a73' : '#94bdcc';
      ctx.beginPath(); ctx.moveTo(px, py); ctx.lineTo(x2, y2); ctx.lineTo(px + (x2 - px) * 0.28, y2); ctx.closePath(); ctx.fill();
      // Snow cap
      ctx.fillStyle = night ? '#b8cde0' : '#f7fbff';
      ctx.beginPath(); ctx.moveTo(px, py); ctx.lineTo(px - 44, py + 58); ctx.lineTo(px - 14, py + 44);
      ctx.lineTo(px + 12, py + 56); ctx.lineTo(px + 46, py + 58); ctx.closePath(); ctx.fill();
    }

    // Mid rolling green hills
    ctx.fillStyle = night ? '#26423a' : '#6ca352';
    ctx.beginPath(); ctx.moveTo(-40, 20);
    ctx.quadraticCurveTo(220, -145, 520, -65);
    ctx.quadraticCurveTo(840, -155, 1300, -35);
    ctx.lineTo(1300, 45); ctx.lineTo(-40, 45); ctx.closePath(); ctx.fill();

    // Distant Stage 2 Windmill silhouette on the eastern hill (x=1045)
    ctx.save(); ctx.translate(1045, -108);
    ctx.fillStyle = night ? '#3a4a5e' : '#f2dfc2';
    ctx.beginPath(); ctx.moveTo(-11, 32); ctx.lineTo(-6, -12); ctx.lineTo(6, -12); ctx.lineTo(11, 32); ctx.closePath(); ctx.fill();
    ctx.fillStyle = night ? '#2c384a' : '#c44b3b';
    ctx.beginPath(); ctx.moveTo(-9, -12); ctx.lineTo(0, -24); ctx.lineTo(9, -12); ctx.closePath(); ctx.fill();
    ctx.save(); ctx.translate(0, -10); ctx.rotate(globalTime * 0.9);
    ctx.strokeStyle = night ? '#90a4ae' : '#6d4c41'; ctx.lineWidth = 2.2;
    for (let i = 0; i < 4; i++) { ctx.rotate(Math.PI / 2); ctx.beginPath(); ctx.moveTo(0, 0); ctx.lineTo(0, -24); ctx.stroke(); }
    ctx.restore(); ctx.restore();

    // Foreground sunlit foothills
    ctx.fillStyle = night ? '#2e5237' : '#7cb354';
    ctx.beginPath(); ctx.moveTo(-40, 48);
    ctx.quadraticCurveTo(320, -48, 690, -10);
    ctx.quadraticCurveTo(1020, -56, 1300, 22);
    ctx.lineTo(1300, 60); ctx.lineTo(-40, 60); ctx.closePath(); ctx.fill();

    // Northern pine treeline & wooden boundary fence along y=28..40 (unwalkable edge)
    for (let tx = 36; tx < WORLD_W - 20; tx += 74) {
      const ty = 12 + ((tx * 13) % 14);
      ctx.fillStyle = night ? '#1b3d28' : '#3a7a32';
      ctx.beginPath(); ctx.moveTo(tx, ty - 26); ctx.lineTo(tx - 16, ty + 4); ctx.lineTo(tx + 16, ty + 4); ctx.closePath(); ctx.fill();
      ctx.fillStyle = night ? '#245234' : '#4e963f';
      ctx.beginPath(); ctx.moveTo(tx, ty - 34); ctx.lineTo(tx - 12, ty - 8); ctx.lineTo(tx + 12, ty - 8); ctx.closePath(); ctx.fill();
    }
    ctx.strokeStyle = '#8f5a2b'; ctx.lineWidth = 5;
    ctx.beginPath(); ctx.moveTo(42, 34); ctx.lineTo(WORLD_W - 42, 34); ctx.stroke();
    for (let fx = 48; fx <= WORLD_W - 48; fx += 56) {
      ctx.fillStyle = '#6b3f19'; ctx.fillRect(fx - 3, 27, 6, 14);
    }
  }

  function render() {
    const w = canvas.width, h = canvas.height;
    ctx.clearRect(0, 0, w, h);
    const z = getCameraScale();
    let focusX = state.player.x, focusY = state.player.y;
    if (cameraPeek) {
      focusX = cameraPeek.x; focusY = cameraPeek.y;
    } else if (isBottomSheetOpen()) {
      if (activePenKey) {
        const fp = state.pens.find(p => p.key === activePenKey).footprint;
        focusX = fp.x + fp.w / 2; focusY = fp.y + fp.h / 2;
      } else if (benchOpen) {
        focusX = BENCH_POS.x; focusY = BENCH_POS.y;
      }
      // Shift view down slightly so the upgraded pen/building sits clearly in the upper 65% above the bottom sheet!
      focusY += (h / z) * 0.16;
    }
    const camX = Math.max(0, Math.min(WORLD_W - w / z, focusX - w / (2 * z)));
    const camY = Math.max(-NORTH_EXT, Math.min(WORLD_H - h / z, focusY - h / (2 * z)));
    const night = isNightTime(), shelfCap = getShelfCapacity(), q = GRASS_QUALITIES[state.grassLv - 1];

    ctx.save(); ctx.scale(z, z); ctx.translate(-camX, -camY);

    // Base Meadow, Northern Scenic Mountains & Warm Dirt Ranch Plaza
    ctx.fillStyle = '#7cb354'; ctx.fillRect(0, 0, WORLD_W, WORLD_H);
    drawNorthernMountainVista(night);
    for (const fl of FLOWERS) { ctx.fillStyle = fl.c; ctx.beginPath(); ctx.arc(fl.x, fl.y, 2.5, 0, Math.PI * 2); ctx.fill(); }
    ctx.fillStyle = '#dfc599'; roundRect(ctx, 50, 50, WORLD_W - 100, 1795, 26); ctx.fill();

    // Grass Field Frame + Central Walkable Stone Path (x=448..478)
    ctx.fillStyle = '#6da346'; roundRect(ctx, GRASS_FRAME.x, GRASS_FRAME.y, GRASS_FRAME.w, GRASS_FRAME.h, 18); ctx.fill();
    ctx.fillStyle = '#d7c39e'; roundRect(ctx, 449, GRASS_FRAME.y + 8, 28, GRASS_FRAME.h - 16, 8); ctx.fill();
    for (const pl of state.plots) {
      ctx.fillStyle = pl.unlocked ? '#57913c' : '#4a6b3e'; roundRect(ctx, pl.x, pl.y, pl.w, pl.h, 12); ctx.fill();
      ctx.strokeStyle = pl.unlocked ? '#3e6e28' : 'rgba(255,255,255,0.3)'; ctx.lineWidth = 2.5;
      ctx.setLineDash(pl.unlocked ? [] : [7, 5]); ctx.stroke(); ctx.setLineDash([]);
    }
    for (const tr of tireTracks) { ctx.save(); ctx.translate(tr.x, tr.y); ctx.rotate(tr.dir); ctx.fillStyle = `rgba(42,68,26,${Math.min(0.26, tr.life*0.14)})`; ctx.fillRect(-4,-9,7,3); ctx.fillRect(-4,6,7,3); ctx.restore(); }
    for (const g of grassTufts) {
      if (state.plots[g.plotId].unlocked && g.x > camX - 30 && g.x < camX + w/z + 30 && g.y > camY - 30 && g.y < camY + h/z + 30) drawGrassTuft(g, q, night);
    }

    // Pens & Horizontal Pipelines (Trough -> Pen -> Processor)
    for (const pen of state.pens) {
      const fp = pen.footprint;
      ctx.strokeStyle = 'rgba(110,82,46,0.32)'; ctx.lineWidth = 2; ctx.setLineDash([7,6]); roundRect(ctx, fp.x, fp.y, fp.w, fp.h, 12); ctx.stroke(); ctx.setLineDash([]);
      if (!pen.unlocked) continue;
      const r = getPenRect(pen);
      ctx.fillStyle = '#a8cf74'; roundRect(ctx, r.x, r.y, r.w, r.h, 10); ctx.fill();
      drawWoodenFence(r);
      const poopWarn = pen.poops.length >= ((PS.poop_system && PS.poop_system.sick_poop_threshold) || 4);
      ctx.fillStyle = poopWarn ? '#b71c1c' : '#3a2b1c'; ctx.font = 'bold 11px sans-serif'; ctx.textAlign = 'left';
      ctx.fillText(`${pen.animalIcon} ${pen.name} Lv.${pen.level+1} (${pen.animals.length}/${pen.sizes[pen.level].cap}) · 产×${pen.qtyLv}${pen.poops.length ? ` · 💩${pen.poops.length}${poopWarn ? '(易生病!)' : ''}` : ''}`, r.x + 10, r.y + 19);
      const tx = pen.troughPos.cx, ty = pen.troughPos.cy, tCap = pen.troughCaps[pen.troughLv];
      ctx.fillStyle = '#7d5029'; ctx.strokeStyle = '#523216'; ctx.lineWidth = 2; roundRect(ctx, tx - 24, ty - 34, 48, 68, 8); ctx.fill(); ctx.stroke();
      const pct = Math.min(1, pen.troughGrass / tCap);
      ctx.fillStyle = q.mid; roundRect(ctx, tx - 18, ty + 28 - 54 * pct, 36, 54 * pct, 5); ctx.fill();
      ctx.fillStyle = '#fff'; ctx.font = 'bold 10px sans-serif'; ctx.textAlign = 'center'; ctx.fillText(`${Math.floor(pen.troughGrass)}/${tCap}`, tx, ty + 46);
      for (const po of pen.poops) {
        ctx.fillStyle = 'rgba(70,45,20,0.22)'; ctx.beginPath(); ctx.ellipse(po.x, po.y + 5, 8.5, 4, 0, 0, Math.PI * 2); ctx.fill();
        ctx.font = '13px sans-serif'; ctx.textAlign = 'center'; ctx.fillText('💩', po.x, po.y + 5);
      }
      for (const eg of pen.groundEggs) { ctx.fillStyle = '#fff8e1'; ctx.strokeStyle = '#c8ae82'; ctx.lineWidth = 1.2; ctx.beginPath(); ctx.ellipse(eg.x, eg.y, 5.5, 7, 0, 0, Math.PI*2); ctx.fill(); ctx.stroke(); }
      for (const a of pen.animals) drawAnimal(a, pen, night);
    }

    for (const m of state.machines) draw25DMachine(m);

    // Warehouse & Stage 2 Gate & Pharmacy & Baler
    ctx.save();
    ctx.fillStyle = '#eedcc0'; ctx.strokeStyle = '#9c6833'; ctx.lineWidth = 3;
    roundRect(ctx, WAREHOUSE_RECT.x, WAREHOUSE_RECT.y, WAREHOUSE_RECT.w, WAREHOUSE_RECT.h, 15); ctx.fill(); ctx.stroke();
    ctx.fillStyle = '#b84333'; roundRect(ctx, WAREHOUSE_RECT.x - 4, WAREHOUSE_RECT.y - 6, WAREHOUSE_RECT.w + 8, 40, 11); ctx.fill();
    ctx.fillStyle = '#fff8e7'; ctx.font = 'bold 12.5px sans-serif'; ctx.textAlign = 'center';
    ctx.fillText(`🏚️ 大仓库 Lv.${state.warehouse.level} (${getWarehouseTotal()}/${state.warehouse.cap})`, WAREHOUSE_RECT.x + WAREHOUSE_RECT.w / 2, WAREHOUSE_RECT.y + 19);
    ctx.restore();

    ctx.save(); ctx.translate(STAGE2_GATE_POS.x, STAGE2_GATE_POS.y);
    ctx.fillStyle = state.stage2Unlocked ? 'rgba(94,196,75,0.28)' : 'rgba(120,95,65,0.22)';
    ctx.strokeStyle = state.stage2Unlocked ? '#4caf50' : '#9c7a4c'; ctx.lineWidth = 2.8;
    roundRect(ctx, -84, -54, 168, 108, 14); ctx.fill(); ctx.stroke();
    ctx.fillStyle = '#3b2716'; ctx.font = 'bold 11.5px sans-serif'; ctx.textAlign = 'center';
    ctx.fillText(state.stage2Unlocked ? '🌻 第2关·风车花田已开！' : '🔒 第2关·风车花田', 0, -24);
    ctx.fillStyle = '#7a4b14'; ctx.font = 'bold 10px sans-serif';
    ctx.fillText(`完成度 ${getStageCompletionPct()}%/${STAGE2_MIN_COMP}%`, 0, -4);
    ctx.fillText(`今日营业 ${state.daily.revenue}/${STAGE2_MIN_DAILY_REV}G`, 0, 14);
    ctx.fillStyle = state.bestDailyRevenue >= STAGE2_MIN_DAILY_REV ? '#2e7d32' : '#9c4221';
    ctx.fillText(`🏆 最高日营 ${state.bestDailyRevenue}/${STAGE2_MIN_DAILY_REV}G`, 0, 32);
    ctx.restore();

    ctx.save(); ctx.translate(PHARMACY_POS.x, PHARMACY_POS.y);
    ctx.fillStyle = '#fff7f8'; ctx.strokeStyle = '#d9536f'; ctx.lineWidth = 2.5; roundRect(ctx, -38, -28, 76, 56, 11); ctx.fill(); ctx.stroke();
    ctx.fillStyle = '#e53935'; ctx.fillRect(-4, -12, 8, 20); ctx.fillRect(-10, -6, 20, 8);
    ctx.fillStyle = '#3a2b1c'; ctx.font = 'bold 9.5px sans-serif'; ctx.textAlign = 'center'; ctx.fillText(`药房 ${state.player.pills}/2`, 0, 21);
    ctx.restore();

    draw25DMowerGarage();
    draw25DBaler();

    // Direct Retail Shop
    ctx.fillStyle = '#f2e4c9'; ctx.strokeStyle = '#b88948'; ctx.lineWidth = 3.2;
    roundRect(ctx, SHOP_RECT.x, SHOP_RECT.y, SHOP_RECT.w, SHOP_RECT.h, 16); ctx.fill(); ctx.stroke();
    for (let ax = SHOP_RECT.x + 8; ax < SHOP_RECT.x + SHOP_RECT.w - 16; ax += 28) {
      ctx.fillStyle = ((ax / 28) | 0) % 2 === 0 ? '#d9534f' : '#fff5e1';
      ctx.fillRect(ax, SHOP_RECT.y, Math.min(28, SHOP_RECT.x + SHOP_RECT.w - 8 - ax), 15);
    }
    const inShopNow = getActiveInShopCustomers(), maxShopCust = getMaxShopCustomers(), envNow = getEnvironmentScore();
    ctx.fillStyle = envNow < 65 ? '#c62828' : (inShopNow >= maxShopCust ? '#d84315' : '#5c3d16');
    ctx.font = 'bold 12px sans-serif'; ctx.textAlign = 'left';
    ctx.fillText(`🏪 直营店 · 👥${inShopNow}/${maxShopCust}${inShopNow>=maxShopCust?'(客满!)':''} · ${envNow<65?'🗑️':'✨'}环境${envNow}%${envNow<65?'(太脏会走客!)':''} · 货架${shelfCap}件`, SHOP_RECT.x + 14, SHOP_RECT.y + 34);
    for (const tr of state.shopTrash) {
      ctx.fillStyle = 'rgba(110,80,40,0.22)'; ctx.beginPath(); ctx.ellipse(tr.x, tr.y + 6, 10, 4.5, 0, 0, Math.PI * 2); ctx.fill();
      ctx.font = '14px sans-serif'; ctx.textAlign = 'center'; ctx.fillText(tr.icon, tr.x, tr.y + 5);
    }
    for (const s of state.shelves) {
      if (!s.unlocked) continue;
      ctx.fillStyle = '#8c5a2b'; roundRect(ctx, s.cx - 48, s.cy - 22, 96, 44, 8); ctx.fill();
      ctx.fillStyle = '#d4a36a'; roundRect(ctx, s.cx - 42, s.cy - 17, 84, 34, 5); ctx.fill();
      for (let i = 0; i < Math.min(6, s.items.length); i++) {
        ctx.font = '14px sans-serif'; ctx.textAlign = 'center';
        ctx.fillText(PRODUCTS[s.items[i]].icon, s.cx - 24 + (i % 3) * 24, s.cy - 2 + Math.floor(i / 3) * 16);
      }
      ctx.fillStyle = '#3a2b1c'; ctx.font = 'bold 9.5px sans-serif'; ctx.textAlign = 'center';
      ctx.fillText(`${s.items.length}/${shelfCap}`, s.cx, s.cy + 34);
    }

    ctx.fillStyle = '#5c7c9e'; ctx.strokeStyle = '#39526b'; ctx.lineWidth = 2;
    roundRect(ctx, CASHIER_POS.x - 34, CASHIER_POS.y - 26, 68, 52, 10); ctx.fill(); ctx.stroke();
    ctx.font = '22px sans-serif'; ctx.textAlign = 'center'; ctx.fillText('💵', CASHIER_POS.x, CASHIER_POS.y + 7);
    ctx.fillStyle = '#26384a'; ctx.font = 'bold 10px sans-serif';
    ctx.fillText(state.helperGroups.cashier.count > 0 ? `收银(${state.helperGroups.cashier.count}人)` : '收银台', CASHIER_POS.x, CASHIER_POS.y + 38);

    // Visible Checkout Countdown (CD) Bar right above the Cashier Counter!
    const checkoutQueue = state.customers.filter(c => c.state === 'checkout');
    const frontPct = Math.min(1, state.player.cashierTimer / SE.cashier_checkout_sec);
    const frontRemSec = state.checkoutRate > 0 ? Math.max(0, (SE.cashier_checkout_sec - state.player.cashierTimer) / state.checkoutRate) : SE.cashier_checkout_sec;
    if (checkoutQueue.length > 0) {
      ctx.save();
      if (state.checkoutRate > 0) {
        ctx.fillStyle = 'rgba(24,38,52,0.92)'; ctx.strokeStyle = '#66bb6a'; ctx.lineWidth = 1.6;
        roundRect(ctx, CASHIER_POS.x - 45, CASHIER_POS.y - 54, 90, 24, 6); ctx.fill(); ctx.stroke();
        ctx.fillStyle = '#e8f5e9'; ctx.font = 'bold 9.5px sans-serif'; ctx.textAlign = 'center';
        const spdTag = state.checkoutRate > 1.05 ? ` ×${state.checkoutRate.toFixed(1)}` : ` (${checkoutQueue.length}人)`;
        ctx.fillText(`⏱️ ${frontRemSec.toFixed(1)}s${spdTag}`, CASHIER_POS.x, CASHIER_POS.y - 42);
        ctx.fillStyle = 'rgba(255,255,255,0.22)'; roundRect(ctx, CASHIER_POS.x - 38, CASHIER_POS.y - 38, 76, 5.5, 2.5); ctx.fill();
        ctx.fillStyle = '#66bb6a'; roundRect(ctx, CASHIER_POS.x - 38, CASHIER_POS.y - 38, 76 * frontPct, 5.5, 2.5); ctx.fill();
      } else {
        const pulse = 0.78 + Math.sin(globalTime * 7) * 0.22;
        ctx.globalAlpha = pulse;
        ctx.fillStyle = 'rgba(183,28,28,0.92)'; ctx.strokeStyle = '#ffcdd2'; ctx.lineWidth = 1.5;
        roundRect(ctx, CASHIER_POS.x - 48, CASHIER_POS.y - 50, 96, 19, 6); ctx.fill(); ctx.stroke();
        ctx.fillStyle = '#fff'; ctx.font = 'bold 9.5px sans-serif'; ctx.textAlign = 'center';
        ctx.fillText(`⚠️ 无人收银 (${checkoutQueue.length}人)`, CASHIER_POS.x, CASHIER_POS.y - 37.5);
      }
      ctx.restore();
    }

    ctx.strokeStyle = '#d49a1a'; ctx.lineWidth = 2; ctx.setLineDash([5, 4]);
    roundRect(ctx, CASH_STACK_POS.x - 30, CASH_STACK_POS.y - 30, 60, 64, 10); ctx.stroke(); ctx.setLineDash([]);
    for (const cs of state.cashStacks) {
      ctx.fillStyle = '#43a047'; ctx.strokeStyle = '#1b5e20'; ctx.lineWidth = 1.2;
      roundRect(ctx, cs.x - 9, cs.y - 5, 18, 10, 2); ctx.fill(); ctx.stroke();
    }

    // Targeted Wholesale Bulk Order Truck Bay (★4 or 35% unlock)
    ctx.fillStyle = isTruckUnlocked() ? '#dce6ec' : 'rgba(130,145,160,0.3)';
    ctx.strokeStyle = isTruckUnlocked() ? '#4cc9f0' : '#7e93a6'; ctx.lineWidth = 2.8;
    roundRect(ctx, TRUCK_RECT.x, TRUCK_RECT.y, TRUCK_RECT.w, TRUCK_RECT.h, 16); ctx.fill(); ctx.stroke();
    ctx.fillStyle = '#2d4052'; ctx.font = 'bold 12px sans-serif'; ctx.textAlign = 'center';
    if (!isTruckUnlocked()) {
      ctx.fillText('🔒 定向批量收购车位', TRUCK_RECT.x + TRUCK_RECT.w / 2, TRUCK_RECT.y + 42);
      ctx.font = 'bold 11px sans-serif';
      ctx.fillText(`升至 ★4 或 完成度 ${getStageCompletionPct()}%/35% 解锁`, TRUCK_RECT.x + TRUCK_RECT.w / 2, TRUCK_RECT.y + 70);
    } else {
      ctx.fillText(`🚚💎 批量收购车 (${state.truck.todayCount}/${WD.max_trucks_per_game_day}班)`, TRUCK_RECT.x + TRUCK_RECT.w / 2, TRUCK_RECT.y + 26);
      ctx.save(); ctx.translate(TRUCK_PARK.x + TRUCK_PARK.w / 2, TRUCK_PARK.y + 150);
      ctx.globalAlpha = state.truck.state === 'ready' ? 1 : 0.32;
      ctx.fillStyle = '#e0f7fa'; ctx.strokeStyle = '#0097a7'; ctx.lineWidth = 2; roundRect(ctx, -44, -95, 88, 130, 10); ctx.fill(); ctx.stroke();
      ctx.fillStyle = '#0288d1'; roundRect(ctx, -38, 35, 76, 48, 8); ctx.fill(); ctx.stroke();
      ctx.restore();
      // Live Targeted Order Board inside Truck Bay (Forecast when away, Active Checklist when docked!)
      const ord = state.truck.order;
      if (ord && ord.items) {
        const bx = TRUCK_RECT.x + 12, by = TRUCK_RECT.y + 38, bw = TRUCK_RECT.w - 24, bh = 22 + ord.items.length * 19;
        ctx.fillStyle = state.truck.state === 'ready' ? 'rgba(255,252,235,0.94)' : 'rgba(235,244,248,0.85)';
        ctx.strokeStyle = state.truck.state === 'ready' ? '#0097a7' : '#8aa5b5'; ctx.lineWidth = 1.6;
        roundRect(ctx, bx, by, bw, bh, 8); ctx.fill(); ctx.stroke();
        ctx.fillStyle = state.truck.state === 'ready' ? '#006064' : '#4a6572';
        ctx.font = 'bold 10px sans-serif'; ctx.textAlign = 'center';
        ctx.fillText(state.truck.state === 'ready' ? '📋 本班收购单 (完单1.15×G+1.5×💎)' : '📋 下班预收购 (可先囤仓库)', bx + bw / 2, by + 14);
        ord.items.forEach((it, idx) => {
          const done = it.got >= it.req;
          ctx.fillStyle = done ? '#2e7d32' : '#332415';
          ctx.font = 'bold 11px sans-serif';
          const p = PRODUCTS[it.key];
          ctx.fillText(`${done ? '✅' : '▫️'} ${p.icon} ${p.name} ${it.got}/${it.req}`, bx + bw / 2, by + 32 + idx * 19);
        });
      }
      ctx.fillStyle = state.truck.state === 'ready' ? '#006064' : '#c44536'; ctx.font = 'bold 11px sans-serif';
      const stTxt = state.truck.todayCount >= WD.max_trucks_per_game_day ? '今日班次已满' : (state.truck.state === 'ready' ? `⏳ 停靠 ${Math.ceil(state.truck.stayLeft)}s${state.truck.doubleNext?' · 双倍💎':''}` : `下班车 ${Math.ceil(state.truck.cd)}s 后进站`);
      ctx.fillText(stTxt, TRUCK_PARK.x + TRUCK_PARK.w / 2, TRUCK_RECT.y + TRUCK_RECT.h - 20);
      ctx.strokeStyle = '#0097a7'; ctx.lineWidth = 2.2; ctx.setLineDash([5, 4]);
      roundRect(ctx, TRUCK_DROP_POS.x - 32, TRUCK_DROP_POS.y - 26, 64, 52, 10); ctx.stroke(); ctx.setLineDash([]);
      ctx.fillStyle = '#006064'; ctx.fillText('精准装车', TRUCK_DROP_POS.x, TRUCK_DROP_POS.y + 4);
    }

    for (const dl of state.droppedLoot) {
      ctx.fillStyle = 'rgba(255,238,88,0.45)'; ctx.beginPath(); ctx.arc(dl.x, dl.y, 12, 0, Math.PI * 2); ctx.fill();
      ctx.font = '15px sans-serif'; ctx.textAlign = 'center'; ctx.fillText(PRODUCTS[dl.key].icon, dl.x, dl.y + 5);
    }

    // Street
    ctx.fillStyle = '#c9bfae'; ctx.fillRect(ROAD_RECT.x, ROAD_RECT.y, ROAD_RECT.w, 66);
    ctx.fillStyle = '#4e545e'; ctx.fillRect(ROAD_RECT.x, ROAD_RECT.y + 66, ROAD_RECT.w, ROAD_RECT.h - 66);
    ctx.strokeStyle = '#f5d76e'; ctx.lineWidth = 3; ctx.setLineDash([24, 18]);
    ctx.beginPath(); ctx.moveTo(ROAD_RECT.x, ROAD_RECT.y + 175); ctx.lineTo(ROAD_RECT.x + ROAD_RECT.w, ROAD_RECT.y + 175); ctx.stroke(); ctx.setLineDash([]);
    ctx.fillStyle = 'rgba(58,43,28,0.8)'; ctx.font = 'bold 12px sans-serif'; ctx.textAlign = 'center';
    ctx.fillText(night ? '🌙 夜间露水滋润牧草 ×1.55（仅30秒）' : '🛣️ 门前街道（走入后每6秒自动吆喝揽客）', WORLD_W / 2, ROAD_RECT.y + 24);

    for (const sw of soundWaves) { ctx.strokeStyle = `rgba(255,152,0,${sw.alpha})`; ctx.lineWidth = 4; ctx.beginPath(); ctx.arc(sw.x, sw.y, sw.r, 0, Math.PI * 2); ctx.stroke(); }
    for (const p of state.passersby) drawVehicleOrWalker(p);
    if (state.touristBus) {
      ctx.save(); ctx.translate(state.touristBus.x, state.touristBus.y);
      ctx.fillStyle = '#ff9800'; ctx.strokeStyle = '#a85200'; ctx.lineWidth = 2.5; roundRect(ctx, -85, -28, 170, 56, 12); ctx.fill(); ctx.stroke();
      ctx.fillStyle = '#fff'; ctx.font = 'bold 12px sans-serif'; ctx.textAlign = 'center'; ctx.fillText('🚌 观光大巴 (14客)', 0, 5);
      ctx.restore();
    }

    for (const pad of getActivePads()) draw25DPad(pad);
    for (const c of state.customers) drawCustomer(c, c.state === 'checkout' ? checkoutQueue.indexOf(c) : -1, frontPct, frontRemSec);
    for (const th of state.thieves) drawRaccoon(th);
    for (const rKey in state.helperGroups) for (const u of state.helperGroups[rKey].units) drawHelperUnit(u, rKey);
    drawFlyingDrops();

    if (state.buffs.drone > 0) {
      ctx.save(); ctx.translate(state.droneObj.x, state.droneObj.y);
      ctx.fillStyle = '#29b6f6'; ctx.beginPath(); ctx.arc(0, 0, 12, 0, Math.PI * 2); ctx.fill();
      ctx.font = '14px sans-serif'; ctx.textAlign = 'center'; ctx.fillText('🛸', 0, 5); ctx.restore();
    }

    // Render autonomously returning harvester on its way back to the garage!
    if (state.parkedMower.mode === 'returning') {
      const pm = state.parkedMower;
      ctx.save(); ctx.translate(pm.x, pm.y); ctx.rotate(pm.dir);
      drawMowerChassis(getMowerTier(), pm.bladeAngle, Math.min(1, state.player.grass / getMaxGrassBin()), q, false, false);
      ctx.restore();
      ctx.fillStyle = 'rgba(38,25,14,0.82)'; roundRect(ctx, pm.x - 28, pm.y - 34, 56, 14, 6); ctx.fill();
      ctx.fillStyle = '#ffe082'; ctx.font = 'bold 9.5px sans-serif'; ctx.textAlign = 'center';
      ctx.fillText('🚜 回库中', pm.x, pm.y - 24);
    }

    drawPlayer(state.player, night);
    drawActiveQuestArrow();
    if (cameraPeek) {
      const rPulse = 24 + Math.sin(globalTime * 10) * 8;
      ctx.save(); ctx.strokeStyle = '#ffeb3b'; ctx.lineWidth = 3.5;
      ctx.beginPath(); ctx.arc(cameraPeek.x, cameraPeek.y, rPulse, 0, Math.PI * 2); ctx.stroke();
      ctx.restore();
    }

    for (const sm of smokePuffs) { ctx.fillStyle = `rgba(255,250,240,${(sm.life/sm.maxLife)*0.5})`; ctx.beginPath(); ctx.arc(sm.x, sm.y, sm.r, 0, Math.PI * 2); ctx.fill(); }
    for (const pt of particles) { ctx.save(); ctx.translate(pt.x, pt.y); ctx.rotate(pt.rot); ctx.globalAlpha = Math.max(0, pt.life/pt.maxLife); ctx.fillStyle = pt.color; ctx.fillRect(-pt.size/2,-pt.size/4,pt.size,pt.size*0.55); ctx.restore(); }
    for (const t of DECOR_TREES) {
      ctx.save(); ctx.translate(t.x, t.y); ctx.scale(t.s, t.s);
      ctx.fillStyle = '#734a26'; roundRect(ctx, -5, 0, 10, 16, 3); ctx.fill();
      ctx.fillStyle = '#38762c'; ctx.beginPath(); ctx.arc(0, -4, 21, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = '#5da644'; ctx.beginPath(); ctx.arc(-4, -9, 15, 0, Math.PI * 2); ctx.fill();
      ctx.restore();
    }

    const nAlpha = getNightAlpha();
    if (nAlpha > 0.01) {
      ctx.fillStyle = `rgba(14, 24, 56, ${nAlpha})`;
      ctx.fillRect(camX - 40, camY - 40, w / z + 80, h / z + 80);
      ctx.save(); ctx.globalCompositeOperation = 'lighter';
      for (const l of [{ x: state.player.x, y: state.player.y, r: 165 }, { x: SHOP_RECT.x + 400, y: SHOP_RECT.y + 170, r: 240 }, { x: BALER_POS.cx, y: BALER_POS.cy, r: 130 }]) {
        const grad = ctx.createRadialGradient(l.x, l.y, 10, l.x, l.y, l.r);
        grad.addColorStop(0, `rgba(255,215,125,${nAlpha * 0.52})`); grad.addColorStop(1, 'rgba(255,215,125,0)');
        ctx.fillStyle = grad; ctx.beginPath(); ctx.arc(l.x, l.y, l.r, 0, Math.PI * 2); ctx.fill();
      }
      ctx.restore();
    }

    for (const ft of floatTexts) {
      ctx.save(); ctx.globalAlpha = Math.max(0, ft.life / ft.maxLife);
      ctx.font = 'bold 12.5px sans-serif'; ctx.textAlign = 'center';
      ctx.fillStyle = '#22180c'; ctx.fillText(ft.text, ft.x + 1, ft.y + 1);
      ctx.fillStyle = ft.color; ctx.fillText(ft.text, ft.x, ft.y); ctx.restore();
    }

    ctx.restore();
    renderMinimap(camX, camY, w / z, h / z);
    renderHUD();
  }

  function renderMinimap(camX, camY, vw, vh) {
    const sx = miniCanvas.width / WORLD_W, sy = miniCanvas.height / WORLD_H;
    mctx.clearRect(0, 0, miniCanvas.width, miniCanvas.height);
    mctx.fillStyle = isNightTime() ? '#172236' : '#2e4229'; mctx.fillRect(0, 0, miniCanvas.width, miniCanvas.height);
    for (const p of state.pens) { mctx.fillStyle = p.unlocked ? '#b7d67e' : '#5c5346'; mctx.fillRect(p.footprint.x*sx, p.footprint.y*sy, p.footprint.w*sx, p.footprint.h*sy); }
    for (const pl of state.plots) { mctx.fillStyle = pl.unlocked ? '#6bc24e' : '#3e5437'; mctx.fillRect(pl.x*sx, pl.y*sy, pl.w*sx, pl.h*sy); }
    mctx.fillStyle = '#c45b47'; mctx.fillRect(WAREHOUSE_RECT.x*sx, WAREHOUSE_RECT.y*sy, WAREHOUSE_RECT.w*sx, WAREHOUSE_RECT.h*sy);
    mctx.fillStyle = '#f39c12'; mctx.fillRect((BENCH_POS.x-60)*sx, (BENCH_POS.y-42)*sy, 120*sx, 72*sy);
    mctx.fillStyle = '#f2d9a0'; mctx.fillRect(SHOP_RECT.x*sx, SHOP_RECT.y*sy, SHOP_RECT.w*sx, SHOP_RECT.h*sy);
    mctx.fillStyle = isTruckUnlocked() ? '#4cc9f0' : '#6c7a89'; mctx.fillRect(TRUCK_RECT.x*sx, TRUCK_RECT.y*sy, TRUCK_RECT.w*sx, TRUCK_RECT.h*sy);
    mctx.fillStyle = '#606670'; mctx.fillRect(ROAD_RECT.x*sx, ROAD_RECT.y*sy, ROAD_RECT.w*sx, ROAD_RECT.h*sy);
    for (const th of state.thieves) { mctx.fillStyle = '#ff5722'; mctx.beginPath(); mctx.arc(th.x*sx, th.y*sy, 3, 0, Math.PI*2); mctx.fill(); }
    mctx.fillStyle = '#ffeb3b'; mctx.beginPath(); mctx.arc(state.player.x*sx, state.player.y*sy, 3.2, 0, Math.PI*2); mctx.fill();
    mctx.strokeStyle = 'rgba(255,255,255,0.55)'; mctx.lineWidth = 1;
    mctx.strokeRect(camX * sx, Math.max(0, camY) * sy, Math.min(WORLD_W, vw) * sx, Math.min(WORLD_H, vh + Math.min(0, camY)) * sy);
  }

  function renderHUD() {
    renderQuestCard();
    const starCfg = getRanchStarCfg();
    const starEl = document.getElementById('hudStar');
    if (starEl) { starEl.textContent = `⭐ ★${starCfg.star} ${starCfg.name}`; starEl.title = `当前星级特权：${starCfg.perk}`; }
    const night = isNightTime();
    const clk = document.getElementById('hudClock');
    clk.className = 'pill ' + (night ? 'night' : 'day');
    clk.textContent = `${night ? '🌙' : '☀️'} 第${state.dayCount}天 · ${getClockString()}${isStaffShiftHour() ? ' (在岗)' : ' (夜露)'}`;
    document.getElementById('hudGold').textContent = state.gold;
    document.getElementById('hudDiamonds').textContent = state.diamonds;
    const comp = getStageCompletionPct();
    document.getElementById('hudGoal').textContent = state.stage2Unlocked
      ? `🎉 第2关已开 (${comp}% · 最高日营${state.bestDailyRevenue}G)`
      : `🏆 完成 ${comp}%/${STAGE2_MIN_COMP}% · 日营 ${state.daily.revenue}/${STAGE2_MIN_DAILY_REV}G (最高${state.bestDailyRevenue}G)`;
    const q = GRASS_QUALITIES[state.grassLv - 1];
    document.getElementById('hudGrassLv').textContent = `${q.icon}Lv.${q.lv}(×${q.yield})`;
    document.getElementById('hudCust').textContent = `${getActiveInShopCustomers()}/${getMaxShopCustomers()} · ✨${getEnvironmentScore()}%` + (state.thieves.length ? ` (+${state.thieves.length}🦝)` : '');

    const buffs = [];
    if (state.buffs.speed > 0)  buffs.push(`<div class="pill buff">⚡ 疾跑 ${Math.ceil(state.buffs.speed)}s</div>`);
    if (state.buffs.drone > 0)  buffs.push(`<div class="pill buff">🛸 无人机 ${Math.ceil(state.buffs.drone)}s</div>`);
    if (state.buffs.frenzy > 0) buffs.push(`<div class="pill buff">🔥 狂暴 ${Math.ceil(state.buffs.frenzy)}s</div>`);
    document.getElementById('hudBuffs').innerHTML = buffs.join('');

    const binCur = state.player.grass, binMax = getMaxGrassBin();
    const bagCur = getTotalBagCount(), bagMax = getMaxCargo();
    let html = `<span class="inv-chip grass-bin ${binCur>=binMax?'full':''}">${q.icon} 草箱 ${binCur}/${binMax}</span>`;
    html += `<span class="inv-chip ${bagCur>=bagMax?'full':''}">🎒 产物 ${bagCur}/${bagMax}</span>`;
    html += `<span class="inv-chip">💊 ${state.player.pills}/2</span>`;
    html += `<span class="inv-chip">🏚️ ${getWarehouseTotal()}/${state.warehouse.cap}</span>`;
    for (const k in state.player.bag) if (state.player.bag[k] > 0) html += `<span class="inv-chip">${PRODUCTS[k].icon} ${state.player.bag[k]}</span>`;
    const invEl = document.getElementById('invBar');
    invEl.style.display = isBottomSheetOpen() ? 'none' : 'flex';
    invEl.innerHTML = html;
  }

  // =========================================================================
  // 9. INPUTS & BOOTSTRAP
  // =========================================================================
  const keys = {};
  let pointerDrag = { active: false, sx: 0, sy: 0, cx: 0, cy: 0 };
  window.addEventListener('keydown', e => { keys[e.key.toLowerCase()] = true; });
  window.addEventListener('keyup', e => { keys[e.key.toLowerCase()] = false; });

  const canvas = document.getElementById('gameCanvas'), ctx = canvas.getContext('2d');
  const miniCanvas = document.getElementById('minimap'), mctx = miniCanvas.getContext('2d');
  canvas.addEventListener('pointerdown', e => { initAudio(); pointerDrag = { active: true, sx: e.clientX, sy: e.clientY, cx: e.clientX, cy: e.clientY }; });
  window.addEventListener('pointermove', e => { if (pointerDrag.active) { pointerDrag.cx = e.clientX; pointerDrag.cy = e.clientY; } });
  window.addEventListener('pointerup', () => { pointerDrag.active = false; });
  function resize() { canvas.width = window.innerWidth; canvas.height = window.innerHeight; }
  window.addEventListener('resize', resize);

  document.getElementById('btnCloudSave').addEventListener('click', () => { initAudio(); openSaveModal(); });
  document.getElementById('saveCloseBtn').addEventListener('click', closeSaveModal);
  document.getElementById('btnManualSaveNow').addEventListener('click', () => { initAudio(); saveToStorage(SAVE_KEY_AUTO, false); sfx.upgrade(); renderSaveModal(); });
  document.getElementById('btnCopyCloud').addEventListener('click', () => {
    const code = encodeCloudCode(serializeGameState());
    const box = document.getElementById('cloudCodeInput'); box.value = code; box.select();
    try { navigator.clipboard.writeText(code); } catch (_) {}
    initAudio(); sfx.pop(); showToast('📋 云存档码已复制！');
  });
  document.getElementById('btnImportCloud').addEventListener('click', () => {
    try {
      if (applyGameState(decodeCloudCode(document.getElementById('cloudCodeInput').value))) {
        saveToStorage(SAVE_KEY_AUTO, true); initAudio(); sfx.upgrade(); closeSaveModal(); showToast('☁️ 云存档导入成功！');
      }
    } catch (_) { showToast('❌ 存档码解析失败！'); }
  });
  document.getElementById('btnExportFile').addEventListener('click', () => {
    const blob = new Blob([JSON.stringify(serializeGameState(), null, 2)], { type: 'application/json' });
    const url = URL.createObjectURL(blob), a = document.createElement('a');
    a.href = url; a.download = `cozy_mow_ranch_v9_day${state.dayCount}.json`;
    document.body.appendChild(a); a.click(); a.remove(); URL.revokeObjectURL(url);
  });
  document.getElementById('btnImportFile').addEventListener('click', () => document.getElementById('saveFileInput').click());
  document.getElementById('saveFileInput').addEventListener('change', e => {
    const f = e.target.files && e.target.files[0]; if (!f) return;
    const rd = new FileReader();
    rd.onload = () => { try { if (applyGameState(JSON.parse(String(rd.result)))) { saveToStorage(SAVE_KEY_AUTO, true); closeSaveModal(); showToast('☁️ 存档导入成功！'); } } catch (_) {} };
    rd.readAsText(f); e.target.value = '';
  });

  document.getElementById('hudGemBtn').addEventListener('click', () => { initAudio(); openTalentModal(); });
  document.getElementById('tlCloseBtn').addEventListener('click', closeTalentModal);
  document.getElementById('adConfirmBtn').addEventListener('click', () => closeAdModal(true));
  document.getElementById('adCancelBtn').addEventListener('click', () => closeAdModal(false));
  document.getElementById('benchCloseBtn').addEventListener('click', closeBenchModal);
  document.getElementById('pmCloseBtn').addEventListener('click', closePenModal);
  document.getElementById('whCloseBtn').addEventListener('click', closeWarehouseModal);
  // Tap empty upper ranch area outside any bottom sheet to dismiss it immediately
  for (const [mid, closeFn] of [['benchModal', closeBenchModal], ['penModal', closePenModal], ['warehouseModal', closeWarehouseModal], ['helperModal', closeHelperModal], ['talentModal', closeTalentModal]]) {
    const el = document.getElementById(mid);
    el.addEventListener('click', (e) => { if (e.target === el) closeFn(); });
  }
  document.getElementById('whDepositAllBtn').addEventListener('click', () => { if (depositPlayerToWarehouse() > 0) sfx.pop(); renderWarehouseModal(); });
  document.getElementById('whUpgradeCapBtn').addEventListener('click', () => {
    const c = Math.round(SE.warehouse.upgrade_cost_base * Math.pow(SE.warehouse.upgrade_cost_mult, state.warehouse.level - 1));
    if (state.gold < c) return;
    state.gold -= c; state.warehouse.level++; state.warehouse.cap += SE.warehouse.cap_step;
    initAudio(); sfx.upgrade(); saveToStorage(SAVE_KEY_AUTO, true); renderWarehouseModal();
  });
  document.getElementById('hmCloseBtn').addEventListener('click', closeHelperModal);
  document.getElementById('deCloseBtn').addEventListener('click', () => { dayEndOpen = false; document.getElementById('dayEndModal').classList.remove('open'); });

  // Lightweight Settlement Banner Actions
  document.getElementById('sbDoubleBtn').addEventListener('click', () => {
    const ls = state.lastSettlement; if (!ls || ls.doubleClaimed || ls.net <= 0) return;
    const q = checkAdQuota('settlement_2x', false);
    if (!q.ok) { showToast(`⏳ ${q.reason}`); return; }
    consumeAdQuota('settlement_2x', false);
    ls.doubleClaimed = true;
    state.gold += ls.net;
    initAudio(); sfx.coin(); saveToStorage(SAVE_KEY_AUTO, true); updateSettlementBannerUI();
    showToast(`🎬 日结净利翻倍到账 +${ls.net}G！`);
  });
  document.getElementById('sbDetailBtn').addEventListener('click', () => { initAudio(); openDayDetailModal(); });
  document.getElementById('sbCloseBtn').addEventListener('click', () => {
    if (state.lastSettlement) state.lastSettlement.doubleClaimed = true;
    updateSettlementBannerUI();
  });

  // Offline Earnings Modal Actions
  document.getElementById('offlineClaimBtn').addEventListener('click', () => {
    state.gold += pendingOfflineGold; pendingOfflineGold = 0; offlineOpen = false;
    document.getElementById('offlineModal').classList.remove('open');
    initAudio(); sfx.coin(); saveToStorage(SAVE_KEY_AUTO, true);
  });
  document.getElementById('offlineDoubleBtn').addEventListener('click', () => {
    const q = checkAdQuota('offline_2x', false);
    if (!q.ok) return;
    consumeAdQuota('offline_2x', false);
    const bonus = pendingOfflineGold * 2;
    state.gold += bonus; pendingOfflineGold = 0; offlineOpen = false;
    document.getElementById('offlineModal').classList.remove('open');
    initAudio(); sfx.coin(); saveToStorage(SAVE_KEY_AUTO, true);
    showToast(`🎬 离线收益双倍领取 +${bonus}G！`);
  });

  // Debug / Quick Test Toolbar
  document.getElementById('btnToggleDay').addEventListener('click', () => {
    initAudio(); state.onboardingStep = 3;
    if (!state.settledToday && getDayProgressHour() < TP.night_start_hour) {
      state.dayTime = DAY_PART_LEN + 0.1; performLightweightSettlement();
      showToast('🌙 已跳至 20:00 日结（查看顶部播报条）！');
    } else {
      for (const g of grassTufts) g.hp = Math.min(g.maxHp, g.hp + g.maxHp * 0.55);
      state.dayCount++; state.dayTime = ((TP.day_start_hour - 6) / 14) * DAY_PART_LEN;
      state.settledToday = false; state.wasNight = false; state.truck.todayCount = 0;
      saveToStorage(SAVE_KEY_AUTO, true);
      showToast(`☀️ 已跳至第 ${state.dayCount} 天 08:00！`);
    }
  });
  document.getElementById('btnZoom').addEventListener('click', () => {
    state.zoomMode = ((state.zoomMode || 0) + 1) % 3;
    const labels = ['紧凑700px', '中景940px', '全景1260px'];
    document.getElementById('btnZoom').textContent = `🔍 ${labels[state.zoomMode]}`;
  });
  document.getElementById('btnMute').addEventListener('click', () => { muted = !muted; document.getElementById('btnMute').textContent = muted ? '🔇 静音' : '🔊 音效'; });
  document.getElementById('questCard').addEventListener('click', (e) => {
    if (e && e.target && e.target.id === 'btnSkipGuide') return;
    initAudio();
    if (isActiveQuestReady()) { claimActiveQuest(); return; }
    const q = getActiveQuest();
    const tgt = q && q.target ? q.target() : null;
    if (tgt) {
      cameraPeek = { x: tgt.x, y: tgt.y, left: 2.0, maxLeft: 2.0 };
      showToast(`📍 已定位当前目标：${q.text}`);
    }
  });
  document.getElementById('btnTestGold').addEventListener('click', () => { initAudio(); state.onboardingStep = 3; state.freeExploreUnlocked = true; state.gold += 1000; sfx.coin(); showToast('测试金币 +1000G（已开启全图自由模式）'); });
  document.getElementById('btnSkipGuide').addEventListener('click', () => { initAudio(); state.onboardingStep = 3; state.freeExploreUnlocked = true; sfx.pop(); showToast('⚡ 已解锁全图自由模式（所有阶段踩圈立即可见）！'); });
  document.getElementById('btnTestGem').addEventListener('click', () => { initAudio(); state.onboardingStep = 3; state.freeExploreUnlocked = true; state.diamonds += 20; sfx.gem(); showToast('测试钻石 +20💎'); });
  document.getElementById('btnTestOffline').addEventListener('click', () => { initAudio(); triggerOfflineEarningsCheck(60, true); });
  document.getElementById('btnReset').addEventListener('click', () => {
    try { localStorage.removeItem(SAVE_KEY_AUTO); } catch (_) {}
    state = createInitialState(); state.truck.order = generateWholesaleOrder(); flyingDrops = []; sideAlerts = []; cameraPeek = null; renderSideAlerts(); buildGrassField(); updateSettlementBannerUI();
    showToast('↺ 已重置为 V9.0 初始状态（含6章主线与5星成长体系）');
  });

  window.addEventListener('beforeunload', () => { if (state) saveToStorage(SAVE_KEY_AUTO, true); });

  let lastTime = 0, rafId = null;
  function loop(ts) {
    const dt = Math.min(0.05, (ts - lastTime) / 1000 || 0.016);
    lastTime = ts; update(dt); render();
    rafId = requestAnimationFrame(loop);
  }
  window.onload = () => {
    resize();
    const autoSaved = loadFromStorage(SAVE_KEY_AUTO);
    if (autoSaved && applyGameState(autoSaved)) {
      showToast(`☁️ 已续档：第${state.dayCount}天 · ${state.gold}G`);
      if (autoSaved.savedAtMs) {
        const awayMin = (Date.now() - autoSaved.savedAtMs) / 60000;
        if (awayMin >= 2) triggerOfflineEarningsCheck(awayMin);
      }
    } else {
      state = createInitialState(); state.truck.order = generateWholesaleOrder(); buildGrassField();
    }
    if (rafId) cancelAnimationFrame(rafId);
    lastTime = performance.now(); rafId = requestAnimationFrame(loop);
  };
})();
</script>
</body>
</html>
"""


def main():
    v9 = json.load(open(JSON_PATH, encoding="utf-8"))
    ssot_str = json.dumps(v9, ensure_ascii=False, indent=2)
    html = TEMPLATE.replace("__SSOT_JSON__", ssot_str)
    os.makedirs(os.path.dirname(OUT_HTML), exist_ok=True)
    with open(OUT_HTML, "w", encoding="utf-8") as f:
        f.write(html)
    print("Generated:", OUT_HTML, "bytes:", os.path.getsize(OUT_HTML))


if __name__ == "__main__":
    main()
