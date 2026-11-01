using System;
using StorageNetwork.API;
using StorageNetwork.Trading;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StorageNetworkTrading.UI
{
    public sealed partial class TradingPanel
    {
        private readonly GameObject[] supplierTipButtons = new GameObject[5];
        private GameObject merchantTipRoot;
        private int merchantTipSupplierId = -1;
        private int merchantTipWindow = -1;
        private void BuildMerchantTipButton(Transform parent, int slot)
        {
            var button = CreateTradingAlertButton("MerchantIntelligence", parent, () => ShowMerchantTip(slot), 1);
            supplierTipButtons[slot] = button;
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 1);
            rect.sizeDelta = new Vector2(22, 22);
            rect.anchoredPosition = new Vector2(-31, -5);
            button.AddComponent<ToolTip>().toolTip = TradingText.Render(WeeklyLabel("TIP_HINT"));
            button.SetActive(false);
        }

        private void ShowMerchantTip(int slot, bool refreshOpen = false)
        {
            var state = StorageNetworkTradingState.Instance;
            state?.Refresh();
            var visitors = state?.LocalVisitors(GetActiveWorldFilterId());
            if (visitors == null || slot >= visitors.Count) return;
            var supplier = visitors[slot];
            var tip = refreshOpen && state.Market.MerchantTips.TryGetValue(supplier.Id, out var latest)
                ? latest : state.Market.PendingMerchantTip(supplier.Id, StorageNetworkTradingState.Cycle);
            if (tip == null) { RefreshTradingWindow(); return; }
            state.ReadMerchantTip(tip);
            supplierTipButtons[slot].SetActive(false);
            if (modalRoot != null) modalRoot.SetActive(false);
            CloseModal();
            modalRoot = CreateAmountModalFrame(WeeklyLabel("TIP_TITLE", supplier.Name), 660, 530, out GameObject body);
            merchantTipRoot = modalRoot;
            merchantTipSupplierId = supplier.Id;
            merchantTipWindow = tip.Window;
            var heading = AddAmountModalRow(body.transform, 12, 48);
            var avatar = new GameObject("SourcePortrait", typeof(RectTransform), typeof(LayoutElement), typeof(StorageNetworkTradingPortrait));
            avatar.transform.SetParent(heading.transform, false);
            var avatarLayout = avatar.GetComponent<LayoutElement>();
            avatarLayout.minWidth = avatarLayout.preferredWidth = 44;
            avatarLayout.preferredHeight = 44;
            avatar.GetComponent<StorageNetworkTradingPortrait>().Bind(supplier);
            var name = CreateAmountModalText(heading.transform, supplier.Name + "\n" + TradingPersonas.Specialty(supplier), 13, FontStyles.Bold);
            name.color = StorageNetworkPanelPalette.BodyText;
            var frame = CreatePlainImage("MerchantMessage", body.transform, StorageNetworkPanelPalette.RowBackground);
            var frameLayout = frame.AddComponent<LayoutElement>();
            frameLayout.preferredHeight = 330;
            frameLayout.flexibleHeight = 1;
            var viewport = CreateScrollViewport(frame.transform, "Message", out RectTransform content, 8, 12, 4, 8, 12);
            WireScrollRect(viewport.gameObject, content, CreateScrollbar(frame.transform, 8, 8), 26);
            foreach (var article in tip.Articles)
            {
                var title = CreateAmountModalText(content, article.Title, 14, FontStyles.Bold);
                title.color = StorageNetworkPanelPalette.HeaderBackground;
                title.GetComponent<LayoutElement>().preferredHeight = 28;
                var text = CreateAmountModalText(content, FormatTradingNewsBody(article.Body), 13, FontStyles.Normal);
                text.color = StorageNetworkPanelPalette.BodyText;
                text.alignment = TextAlignmentOptions.TopLeft;
                text.GetComponent<LayoutElement>().preferredHeight = Math.Max(48, text.GetPreferredValues(text.text, 540, 0).y + 16);
            }
            var note = CreateAmountModalText(body.transform, WeeklyLabel("TIP_NOTE", TradingText.Argument(tip.Cycle + 1, "0.0")), 11, FontStyles.Normal);
            note.color = StorageNetworkPanelPalette.MutedText;
            note.GetComponent<LayoutElement>().preferredHeight = 36;
        }

        private void RefreshOpenMerchantTip()
        {
            if (merchantTipRoot == null || modalRoot != merchantTipRoot) return;
            var state = StorageNetworkTradingState.Instance;
            if (state?.Market == null || !state.Market.MerchantTips.TryGetValue(merchantTipSupplierId, out var tip) ||
                tip.Expires <= StorageNetworkTradingState.Cycle)
            { CloseModal(); return; }
            if (tip.Window == merchantTipWindow) return;
            int slot = state.LocalVisitors(GetActiveWorldFilterId()).FindIndex(s => s.Id == merchantTipSupplierId);
            if (slot < 0) { CloseModal(); return; }
            ShowMerchantTip(slot, true);
        }
    }
}
