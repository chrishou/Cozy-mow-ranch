using UnityEngine;
using UnityEngine.UI;

namespace CozyMowRanch
{
    /// <summary>
    /// 果冻弹窗宿主：场景根级独立 PopupCanvas（Screen Space - Overlay，sortingOrder 100，
    /// CanvasScaler 1080×1920 Match 0.5；不挂任何场景节点，杜绝世界空间/缩放污染）。
    /// 以 RanchGameManager 的模态状态为唯一真相源：
    ///  - Talent              → TalentUpgradePopup
    ///  - Ad(tour_bus)        → TourBusBoostPopup
    ///  - PenExpand           → PenUpgradePopup（RanchUIManager 从 Pen 面板跳转）
    ///  - Offline             → OfflineEarningsPopup（离线收益：金胶囊 + 双倍/直接领取）
    ///  - 日结可见             → DailySummaryPopup 自动弹出一次（横幅已迁出主界面）
    /// 弹窗关闭回调统一走 gm.CloseModal / DismissSettlementBanner，保证踩圈 CD 与存档一致。
    /// </summary>
    public class JellyPopupHost : MonoBehaviour
    {
        RanchGameManager _gm;
        DailySummaryPopup _daily;
        StaffPopup _staff;
        TalentUpgradePopup _talent;
        PenUpgradePopup _pen;
        TourBusBoostPopup _bus;
        OfflineEarningsPopup _offline;
        int _dailyShownDay = -1;

        public bool AnyPopupOpen =>
            (_daily != null && _daily.IsOpen) || (_staff != null && _staff.IsOpen)
            || (_talent != null && _talent.IsOpen)
            || (_pen != null && _pen.IsOpen) || (_bus != null && _bus.IsOpen)
            || (_offline != null && _offline.IsOpen);

        public static JellyPopupHost Create(RanchGameManager gm)
        {
            // 独立顶层 PopupCanvas：场景根级对象，不挂任何场景节点（含世界空间 Canvas / 带缩放父级），
            // 杜绝「弹窗变得巨大、穿插进 3D 场景」一类父节点污染。
            var go = new GameObject("PopupCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(JellyPopupHost));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100; // 永远盖在 3D 场景与主 HUD(10) 之上
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            // 2026-12-22 1080×2400 全量红线基准：Match Width Or Height, Match = 1.0
            scaler.referenceResolution = new Vector2(1080f, 2400f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1.0f;
            var host = go.GetComponent<JellyPopupHost>();
            host.Init(gm);
            return host;
        }

        void Init(RanchGameManager gm)
        {
            _gm = gm;
            var t = (Transform)transform;
            _daily = BasePopupView.Create<DailySummaryPopup>(t, "DailySummaryPopup", new Vector2(848f, 780f));
            _staff = BasePopupView.Create<StaffPopup>(t, "StaffPopup", new Vector2(848f, 1420f));
            // UI_Redline_03：内容宽 784px + 左右内边距各 32px = 卡片总宽 848px
            _talent = BasePopupView.Create<TalentUpgradePopup>(t, "TalentUpgradePopup", new Vector2(848f, 1520f));
            _pen = BasePopupView.Create<PenUpgradePopup>(t, "PenUpgradePopup", new Vector2(860f, 1180f));
            _bus = BasePopupView.Create<TourBusBoostPopup>(t, "TourBusBoostPopup", new Vector2(860f, 860f));
            _offline = BasePopupView.Create<OfflineEarningsPopup>(t, "OfflineEarningsPopup", new Vector2(860f, 720f));
            _daily.Attach(gm);
            _staff.Attach(gm);
            _talent.Attach(gm);
            _pen.Attach(gm);
            _bus.Attach(gm);
            _offline.Attach(gm);
        }

        /// <summary>RanchUIManager 的慢速 UI tick（0.15s）里调用：同步弹窗与 gm 模态状态。</summary>
        public void Tick()
        {
            if (_gm == null) return;

            // 1. 模态驱动弹窗：gm 状态为唯一真相源，弹窗关闭统一回写 gm
            if (_gm.ActiveModal == RanchModalType.PenExpand) _pen.SetPenKey(_gm.ActivePenKey);
            SyncModal(_staff, _gm.ActiveModal == RanchModalType.Staff, () => _gm.CloseModal());
            SyncModal(_talent, _gm.ActiveModal == RanchModalType.Talent, () => _gm.CloseModal());
            SyncModal(_bus, _gm.ActiveModal == RanchModalType.Ad && _gm.PendingAdSlot == "tour_bus", () => _gm.CloseModal());
            SyncModal(_pen, _gm.ActiveModal == RanchModalType.PenExpand, () => _gm.CloseModal());
            SyncModal(_offline, _gm.ActiveModal == RanchModalType.Offline, () => _gm.CloseModal());

            // 2. 日结双倍弹窗：横幅迁出主界面后自动弹出（每天一次）
            if (_daily.IsOpen)
            {
                if (!_gm.IsDoubleSettleBannerVisible()) _daily.Close();
                else _daily.RefreshData();
            }
            else if (!_gm.AnyModalOpen() && !AnyPopupOpen
                     && _gm.IsDoubleSettleBannerVisible() && _dailyShownDay != _gm.LastSettleDay)
            {
                _dailyShownDay = _gm.LastSettleDay;
                _daily.RefreshAndOpen(() => _gm.DismissSettlementBanner());
            }
        }

        void SyncModal<T>(T popup, bool shouldOpen, System.Action onClose) where T : BasePopupView
        {
            if (shouldOpen)
            {
                if (!popup.IsOpen) popup.RefreshAndOpen(onClose);
                else popup.RefreshData();
            }
            else if (popup.IsOpen)
            {
                // gm 侧已关闭（例如广告确认后 CloseModal）：同步收起弹窗
                popup.Close();
            }
        }

        /// <summary>RanchUIManager 判断底层 BottomSheet 模态框是否应隐藏（由果冻弹窗接管）。</summary>
        public static bool IsPopupModal(RanchGameManager gm)
        {
            if (gm == null) return false;
            if (gm.ActiveModal == RanchModalType.Staff) return true;
            if (gm.ActiveModal == RanchModalType.Talent) return true;
            if (gm.ActiveModal == RanchModalType.Ad && gm.PendingAdSlot == "tour_bus") return true;
            if (gm.ActiveModal == RanchModalType.PenExpand) return true;
            if (gm.ActiveModal == RanchModalType.Offline) return true;
            return false;
        }
    }
}
