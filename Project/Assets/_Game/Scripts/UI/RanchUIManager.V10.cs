using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CozyMowRanch
{
    /// <summary>V10 Option B：1080×2400 SafeArea HUD、Bottom Sheet 与独立世界浮标。</summary>
    public partial class RanchUIManager
    {
        private GameObject _v10HudRoot;
        private TMP_Text _txtV10Resources;
        private TMP_Text _txtV10Bag;
        private Image _v10BagFill;
        private string _cV10Resources = "";
        private string _cV10Bag = "";
        private string _cV10Quest = "";
        private string _cV10QuestStep = "";
        private float _v10ModalRefreshLeft;

        private void BuildV10OptionBHUD()
        {
            var root = JellyUGUI.Rect(_safeAreaRoot, "V10_OptionB_HUD", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _v10HudRoot = root.gameObject;

            var materials = JellyUGUI.Rect(root, "V10_Materials", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(36f, -214f), new Vector2(432f, 56f));
            var materialBg = materials.gameObject.AddComponent<Image>();
            materialBg.sprite = JellyUITheme.HudPillCream != null ? JellyUITheme.HudPillCream : JellyUITheme.Card;
            materialBg.color = Color.white;
            materialBg.raycastTarget = false;
            if (materialBg.sprite != null && materialBg.sprite.border != Vector4.zero) materialBg.type = Image.Type.Sliced;
            _txtV10Resources = JellyUGUI.Text(materials, "Counts", "🪵 0    🪨 0", JellyUITheme.TextNavy, 26f,
                TextAlignmentOptions.Center, autoSize: true, useNumberFont: false);
            _txtV10Resources.fontSizeMin = 19f;
            _txtV10Resources.fontSizeMax = 26f;

            var bag = JellyUGUI.Rect(root, "V10_Bag", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(36f, -280f), new Vector2(432f, 54f));
            var bagBg = bag.gameObject.AddComponent<Image>();
            bagBg.sprite = JellyUITheme.Card;
            bagBg.color = new Color(1f, 0.97f, 0.88f, 0.98f);
            if (bagBg.sprite != null && bagBg.sprite.border != Vector4.zero) bagBg.type = Image.Type.Sliced;
            var bagButton = bag.gameObject.AddComponent<Button>();
            bagButton.transition = Selectable.Transition.None;
            bagButton.onClick.AddListener(() =>
            {
                if (_gm == null || !_gm.IsV10Running) return;
                if (_gm.V10.BarnBuilt) _gm.OpenModal(RanchModalType.V10Barn);
                else _gm.ShowToast("靠近设施自动投料，靠近托盘巡视收货；红谷仓将在 Step 4B 开放");
            });

            var fill = JellyUGUI.Rect(bag, "Fill", new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, -8f));
            fill.offsetMin = new Vector2(4f, 4f);
            fill.offsetMax = new Vector2(0f, -4f);
            _v10BagFill = fill.gameObject.AddComponent<Image>();
            _v10BagFill.color = new Color(0.36f, 0.74f, 0.30f, 0.30f);
            _v10BagFill.raycastTarget = false;
            _txtV10Bag = JellyUGUI.Text(bag, "BagCount", "背包 0/0", JellyUITheme.TextBrown, 25f,
                TextAlignmentOptions.Center, autoSize: true, useNumberFont: false);
            _txtV10Bag.fontSizeMin = 19f;
            _txtV10Bag.fontSizeMax = 25f;
            _txtV10Bag.raycastTarget = false;
        }

        private void UpdateV10OptionBHUD()
        {
            if (_v10HudRoot == null || _gm == null) return;
            bool active = _gm.IsV10Running;
            if (_v10HudRoot.activeSelf != active) _v10HudRoot.SetActive(active);
            if (_toastObj != null)
            {
                var toastRt = (RectTransform)_toastObj.transform;
                float toastY = active ? -354f : -120f;
                if (!Mathf.Approximately(toastRt.anchoredPosition.y, toastY))
                    toastRt.anchoredPosition = new Vector2(toastRt.anchoredPosition.x, toastY);
            }
            if (!active) return;

            var v10 = _gm.V10;
            string resources = $"木板 {v10.Bag[(int)RanchV10Resource.Plank]}   红砖 {v10.Bag[(int)RanchV10Resource.RedBrick]}   石块 {v10.Bag[(int)RanchV10Resource.Stone]}";
            JellyUGUI.SetTextCached(_txtV10Resources, ref _cV10Resources, resources);
            string bag = $"背包 {v10.BagCount}/{v10.BagCapacity}";
            JellyUGUI.SetTextCached(_txtV10Bag, ref _cV10Bag, bag);
            float fill = Mathf.Clamp01((float)v10.BagCount / Mathf.Max(1, v10.BagCapacity));
            _v10BagFill.rectTransform.anchorMax = new Vector2(fill, 1f);
            _v10BagFill.color = fill >= 1f ? new Color(0.90f, 0.26f, 0.18f, 0.36f) : new Color(0.36f, 0.74f, 0.30f, 0.30f);
        }

        private void UpdateV10QuestCard()
        {
            var v10 = _gm.V10;
            string objective = v10.CurrentObjective;
            if (_cV10Quest != objective)
            {
                _cV10Quest = objective;
                _txtQuest.SetText(objective);
            }
            if (_cV10QuestStep != v10.CurrentStep)
            {
                _cV10QuestStep = v10.CurrentStep;
                _txtQuestEarStatus.SetText(v10.CurrentStep);
                _txtQuestEarStatus.color = JellyUITheme.TextNavy;
            }
            if (_questClaimRt != null && _questClaimRt.gameObject.activeSelf) _questClaimRt.gameObject.SetActive(false);
            if (_questCheckBadgeGo != null && _questCheckBadgeGo.activeSelf) _questCheckBadgeGo.SetActive(false);
        }

        private void TickV10ModalRefresh()
        {
            if (_gm == null || !_gm.IsV10Running || !IsV10Modal(_gm.ActiveModal)) return;
            _v10ModalRefreshLeft -= Time.deltaTime;
            if (_v10ModalRefreshLeft > 0f) return;
            _v10ModalRefreshLeft = 0.5f;
            RefreshModalIfOpen();
        }

        private static bool IsV10Modal(RanchModalType type)
        {
            return type == RanchModalType.V10Blacksmith || type == RanchModalType.V10Canteen
                || type == RanchModalType.V10Construction || type == RanchModalType.V10Well
                || type == RanchModalType.V10Barn;
        }

        private void BuildV10BlacksmithModal()
        {
            var v10 = _gm.V10;
            _txtModalTitle.text = "🔨 露天铁匠铺";
            _txtModalSub.text = "复合配方升级工具 · 升阶时触发三连打铁";
            AddV10ToolRow(v10, RanchV10Tool.Mower);
            AddV10ToolRow(v10, RanchV10Tool.Pick);
            AddV10ToolRow(v10, RanchV10Tool.Axe);
            AddModalInfoText("材料从背包消耗；桥头障碍需要对应工具 Lv.2。", JellyUITheme.TextGrayBlue, 23, TextAnchor.MiddleLeft, 52f);
        }

        private void AddV10ToolRow(RanchV10System v10, RanchV10Tool tool)
        {
            int level = v10.GetToolLevel(tool);
            int max = RanchV10Rules.ToolMaxLevel(tool);
            var recipe = v10.GetToolRecipe(tool);
            string label = $"{RanchV10System.GetToolName(tool)} Lv.{level}/{max}\n{(level >= max ? "已满级" : RanchV10System.GetRecipeText(recipe))}";
            AddModalRow(label, level >= max ? "满级" : "升级", level < max && v10.CanAfford(recipe), () => v10.TryUpgradeTool(tool));
        }

        private void BuildV10CanteenModal()
        {
            var v10 = _gm.V10;
            _txtModalTitle.text = $"🍲 员工食堂 Lv.{v10.CanteenLevel}";
            _txtModalSub.text = $"员工 {v10.Workers.Count}/{v10.WorkerCapacity} · 苹果 {v10.CanteenApples}/40 · 无日薪";
            AddModalInfoText(v10.GetWorkerSummary(), JellyUITheme.TextNavy, 24, TextAnchor.MiddleLeft, 52f);
            var next = v10.GetNextCanteenConstruction();
            if (next != null)
            {
                AddModalInfoText($"下一等级：{next.definition.title}\n{RanchV10System.GetRecipeText(next.definition.recipe)}", JellyUITheme.TextBrown, 23, TextAnchor.MiddleLeft, 68f);
                AddV10ConstructionControls(next);
            }
            else AddModalInfoText("食堂已满级：8 名员工，苹果加餐恢复 ×2，离座获得 30 秒 1.3 倍效率。", JellyUITheme.TextGrayBlue, 23, TextAnchor.MiddleLeft, 66f);

            int hireCost = v10.GetHireCost();
            AddModalRow($"🧑‍🌾 雇佣员工 ({v10.Workers.Count}/{v10.WorkerCapacity})", $"雇佣 {hireCost}G",
                v10.Workers.Count < v10.WorkerCapacity && _gm.Gold >= hireCost, () => v10.HireWorker(), btnIcon: "UI_Icon_Cash");
            for (int i = 0; i < v10.Workers.Count; i++)
            {
                int index = i;
                var worker = v10.Workers[i];
                string buff = worker.buffLeft > 0f ? $" · 加速 {worker.buffLeft:0}s" : "";
                AddModalRow($"员工 {i + 1} · {RanchV10System.WorkerAssignmentName(worker.assignment)}\n{worker.StatusText}{buff}",
                    "换岗位", worker.state != "Resting" && worker.state != "ToCanteen", () => v10.CycleWorkerAssignment(index));
            }
            AddModalInfoText("Lv.3 起靠近食堂自动投入苹果；员工休息到满体力后自动返岗。", JellyUITheme.TextGrayBlue, 22, TextAnchor.MiddleLeft, 52f);
        }

        private void BuildV10ConstructionModal()
        {
            var construction = _gm.V10.GetConstruction(_gm.ActivePenKey);
            if (construction == null)
            {
                _txtModalTitle.text = "🏗️ 牧场建造";
                _txtModalSub.text = "建造项目不存在或已关闭";
                return;
            }
            _txtModalTitle.text = "🏗️ " + construction.definition.title;
            _txtModalSub.text = construction.completed ? "设施已建成" : construction.started
                ? $"建造中 · 剩余 {RanchV10Rules.FormatTime(construction.remaining)}"
                : "多次投入背包材料，集齐后自动开始倒计时";
            AddModalInfoText(_gm.V10.GetConstructionDepositText(construction), JellyUITheme.TextBrown, 24, TextAnchor.MiddleLeft, 62f);
            AddV10ConstructionControls(construction);
        }

        private void AddV10ConstructionControls(V10ConstructionRuntime construction)
        {
            var v10 = _gm.V10;
            if (construction.completed)
            {
                AddModalInfoText("✅ 当前等级已建成", JellyUITheme.TextNavy, 25, TextAnchor.MiddleCenter, 52f);
                return;
            }
            if (!construction.started)
            {
                AddModalRow("投入绿钞与背包内全部可用材料", "📦 投料", v10.CanAccessConstruction(construction, out _),
                    () => v10.ContributeConstruction(construction.definition.id), btnIcon: "UI_Icon_Cash");
                return;
            }
            AddModalRow($"剩余 {RanchV10Rules.FormatTime(construction.remaining)} · 激励视频减半", construction.adHalved ? "已减半" : "📺 减半",
                !construction.adHalved, () => v10.HalveConstructionWithAd(construction.definition.id));
            int diamonds = v10.GetDiamondRushCost(construction.definition.id);
            AddModalRow("立即完成当前设施", $"秒建 {diamonds}💎", _gm.Diamonds >= diamonds,
                () => v10.CompleteConstructionWithDiamonds(construction.definition.id));
        }

        private void BuildV10WellModal()
        {
            var v10 = _gm.V10;
            _txtModalTitle.text = "💧 许愿井";
            _txtModalSub.text = v10.WellCooldown > 0f ? $"井泉恢复中 · {v10.WellCooldown:0.0}s" : "投入 20G 绿钞，随机获得木板、石头或钻石";
            AddModalInfoText("轻交互奖励会自动进入背包；背包满时按规则进入对应托盘或红谷仓。", JellyUITheme.TextGrayBlue, 23, TextAnchor.MiddleLeft, 68f);
            AddModalRow("向井中投入 20G 绿钞", v10.WellCooldown > 0f ? "恢复中" : "✨ 许愿", v10.WellCooldown <= 0f && _gm.Gold >= 20,
                () => v10.MakeWish(), btnIcon: "UI_Icon_Cash");
        }

        private void BuildV10BarnModal()
        {
            var v10 = _gm.V10;
            _txtModalTitle.text = "🏚️ 西北红谷仓";
            _txtModalSub.text = $"缓冲库存 {v10.BarnTotal}/{RanchV10Rules.BarnCapacity} · 背包 {v10.BagCount}/{v10.BagCapacity}";
            AddModalRow("将全部背包物资存入谷仓", "📥 全部存入", v10.BagCount > 0 && v10.BarnTotal < RanchV10Rules.BarnCapacity,
                () => v10.DepositBagToBarn());
            for (int resource = 0; resource < RanchV10Rules.ResourceCount; resource++)
            {
                if (resource == (int)RanchV10Resource.Barn) continue;
                if (v10.Barn[resource] <= 0 && resource > (int)RanchV10Resource.Stone) continue;
                int captured = resource;
                AddModalRow($"{RanchV10Rules.ResourceIcons[resource]} {RanchV10Rules.ResourceNames[resource]} ×{v10.Barn[resource]}",
                    "取出", v10.Barn[resource] > 0 && v10.BagCount < v10.BagCapacity, () => v10.WithdrawBarnResource(captured));
            }
        }

        private void UpdateV10WorldBadges(Camera cam, ref int badgeUsed)
        {
            var v10 = _gm.V10;
            // 1. 商店单列竖向排队：严格仅对第 1 位（队首）弹出需求气泡！
            var headCustomer = v10.QueueHeadCustomer;
            if (headCustomer != null && badgeUsed < _badgePool.Length)
            {
                string demand = v10.GetQueueHeadBubbleText();
                if (!string.IsNullOrEmpty(demand))
                    ShowPooledBadge(ref badgeUsed, cam, headCustomer.position + Vector3.up * 2.15f,
                        demand, JellyUITheme.TextNavy, -1f, false);
            }

            // 2. Little Farm Story 三段式 EditablePlotZone 轻气泡（ReadyToPay / Constructing）
            var plotZones = v10.PlotZones;
            for (int i = 0; i < plotZones.Count && badgeUsed < _badgePool.Length; i++)
            {
                var z = plotZones[i];
                if (z == null || z.stage == PlotUnlockStage.Completed) continue;
                if (z.stage == PlotUnlockStage.Wilderness)
                {
                    if (Vector3.Distance(_gm.PlayerPos, z.transform.position) > 7.5f) continue;
                    ShowPooledBadge(ref badgeUsed, cam, z.transform.position + Vector3.up * 1.45f,
                        z.GetWorldBubbleText(), JellyUITheme.TextBrown, -1f, false);
                }
                else if (z.stage == PlotUnlockStage.ReadyToPay)
                {
                    ShowPooledBadge(ref badgeUsed, cam, z.RingWorldPos + Vector3.up * 1.15f,
                        z.GetWorldBubbleText(), new Color(0.14f, 0.50f, 0.22f), z.PayProgress01, false);
                }
                else if (z.stage == PlotUnlockStage.Constructing)
                {
                    ShowPooledBadge(ref badgeUsed, cam, z.transform.position + Vector3.up * 2.1f,
                        z.GetWorldBubbleText(), JellyUITheme.TextBrown, z.BuildProgress01, false);
                }
            }

            // 3. 镇区货运马车与两大枢纽补给消耗台进度气泡
            ShowV103SupplyBadge(v10, v10.CargoOrder, cam, ref badgeUsed);
            ShowV103SupplyBadge(v10, v10.BoatSupply, cam, ref badgeUsed);
            ShowV103SupplyBadge(v10, v10.TrainSupply, cam, ref badgeUsed);

            // 4. V10.3 复合工坊状态气泡
            var wsList = v10.V103Workshops;
            for (int i = 0; i < wsList.Count && badgeUsed < _badgePool.Length; i++)
            {
                var ws = wsList[i];
                if (!ws.built || ws.pad == null || !ws.IsWorking) continue;
                var rec = ws.recipes[ws.activeRecipeIdx];
                ShowPooledBadge(ref badgeUsed, cam, ws.Position + Vector3.up * 1.85f,
                    $"{ws.title} · {RanchV10Rules.ResourceNames[rec.outputResource]} {ws.timer:0.0}/{rec.processSec:0}s",
                    JellyUITheme.TextBrown, Mathf.Clamp01(ws.timer / Mathf.Max(0.1f, rec.processSec)), false);
            }

            for (int i = 0; i < v10.Constructions.Count && badgeUsed < _badgePool.Length; i++)
            {
                var construction = v10.Constructions[i];
                if (!construction.started || construction.completed || construction.pad == null) continue;
                ShowPooledBadge(ref badgeUsed, cam, construction.Position + Vector3.up * 1.6f,
                    $"🏗️ {RanchV10Rules.FormatTime(construction.remaining)}", JellyUITheme.TextBrown, construction.Progress, false);
            }
            for (int i = 0; i < v10.Pallets.Count && badgeUsed < _badgePool.Length; i++)
            {
                var pallet = v10.Pallets[i];
                if (pallet.anchor == null || pallet.resource == (int)RanchV10Resource.Barn || pallet.count <= 0) continue;
                bool full = pallet.count >= pallet.Capacity;
                ShowPooledBadge(ref badgeUsed, cam, pallet.Position + Vector3.up * 1.0f,
                    $"{RanchV10Rules.ResourceIcons[pallet.resource]} {pallet.count}/{pallet.Capacity}{(full ? " 已满" : "")}",
                    full ? new Color(0.78f, 0.20f, 0.12f) : JellyUITheme.TextBrown, (float)pallet.count / pallet.Capacity, false);
            }
            for (int i = 0; i < v10.Shelves.Count && badgeUsed < _badgePool.Length; i++)
            {
                var shelf = v10.Shelves[i];
                if (!shelf.unlocked || shelf.pad == null) continue;
                ShowPooledBadge(ref badgeUsed, cam, shelf.Position + Vector3.up * 1.5f,
                    $"{v10.GetShelfCategory(shelf.id)} {shelf.Total}/{shelf.Capacity}", JellyUITheme.TextNavy,
                    (float)shelf.Total / shelf.Capacity, false);
            }
            for (int i = 0; i < v10.Pens.Count && badgeUsed < _badgePool.Length; i++)
            {
                var pen = v10.Pens[i];
                if (pen.pad == null) continue;
                ShowPooledBadge(ref badgeUsed, cam, pen.pad.position + Vector3.up * 1.1f,
                    $"{pen.key} 饲料 {pen.feed}/{pen.FeedCapacity}", JellyUITheme.TextBrown,
                    (float)pen.feed / pen.FeedCapacity, false);
            }
            for (int i = 0; i < v10.Workers.Count && badgeUsed < _badgePool.Length; i++)
            {
                var worker = v10.Workers[i];
                if (worker.state != "Resting" && worker.state != "IdleFull" && worker.state != "ToCanteen") continue;
                ShowPooledBadge(ref badgeUsed, cam, worker.Position + Vector3.up * 1.8f,
                    worker.StatusText, worker.state == "IdleFull" ? new Color(0.82f, 0.25f, 0.12f) : JellyUITheme.TextNavy,
                    worker.state == "Resting" ? worker.stamina / 100f : -1f, false);
            }
            if (v10.PendingShopCash > 0 && v10.Nodes.CashZone != null && badgeUsed < _badgePool.Length)
            {
                ShowPooledBadge(ref badgeUsed, cam, v10.Nodes.CashZone.position + Vector3.up * 0.8f,
                    $"💵 待收 {v10.PendingShopCash}G", new Color(0.15f, 0.52f, 0.20f), -1f, false);
            }
            var pads = _gm.ActivePads;
            for (int i = 0; i < pads.Count && badgeUsed < _badgePool.Length; i++)
            {
                var pad = pads[i];
                if (_gm.ActivePadHoldId != pad.id || _gm.ActivePadHoldProgress <= 0.01f) continue;
                ShowPooledBadge(ref badgeUsed, cam, pad.worldPos + Vector3.up * 0.35f,
                    pad.label, JellyUITheme.TextBrown, _gm.ActivePadHoldProgress, false);
            }
        }

        private void ShowV103SupplyBadge(RanchV10System v10, V103SupplyOrderRuntime order, Camera cam, ref int badgeUsed)
        {
            if (order == null || badgeUsed >= _badgePool.Length || !v10.IsPlotZoneCompleted(order.requiredPlotId)) return;
            if (!v10.Nodes.TryPadPosition(order.padKey, out Vector3 padPos)) return;
            if (order.IsInVoyage)
            {
                float prog = 1f - Mathf.Clamp01(order.voyageRemaining / Mathf.Max(1f, order.voyageDuration));
                ShowPooledBadge(ref badgeUsed, cam, padPos + Vector3.up * 1.8f,
                    $"🚀 {order.title} {RanchV10Rules.FormatTime(order.voyageRemaining)}", JellyUITheme.TextNavy, prog, false);
                return;
            }
            string summary = $"📦 {order.title} (+{order.rewardCashG}G)";
            for (int i = 0; i < order.items.Count; i++)
            {
                var req = order.items[i];
                if (req.Remaining <= 0) continue;
                int r = (int)req.resource;
                summary += $" {RanchV10Rules.ResourceIcons[r]}{req.Remaining}";
            }
            ShowPooledBadge(ref badgeUsed, cam, padPos + Vector3.up * 1.6f, summary, new Color(0.16f, 0.48f, 0.24f), -1f, false);
        }
    }
}
