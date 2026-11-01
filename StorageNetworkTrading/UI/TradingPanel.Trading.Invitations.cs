using System.Linq;
using StorageNetwork.API;
using StorageNetwork.Trading;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StorageNetworkTrading.UI
{
    public sealed partial class TradingPanel
    {
        private GameObject tradingInvitationsRoot;
        private System.Action refreshTradingInvitations;
        private int tradingInvitationWorld;

        private void RefreshOpenTradingInvitations()
        {
            if (tradingInvitationsRoot == null || !tradingInvitationsRoot.activeInHierarchy)
            { refreshTradingInvitations = null; return; }
            if (StorageNetworkTradingState.TradeWorldId(GetActiveWorldFilterId()) != tradingInvitationWorld)
            { ShowTradingInvitations(); return; }
            refreshTradingInvitations?.Invoke();
        }

        private void ShowTradingInvitations(string feedback = null)
        {
            var state = StorageNetworkTradingState.Instance;
            state?.Refresh();
            var market = state?.Market;
            if (market == null) return;
            if (modalRoot != null) modalRoot.SetActive(false);
            CloseModal();
            modalRoot = CreateAmountModalFrame(TradingMarket.InvitationText("TITLE"), 760, 650, out GameObject body);
            tradingInvitationsRoot = modalRoot;
            refreshTradingInvitations = null;
            int worldId = StorageNetworkTradingState.TradeWorldId(GetActiveWorldFilterId());
            tradingInvitationWorld = worldId;
            double cycle = StorageNetworkTradingState.Cycle;
            var known = market.MerchantProfiles.Values.Where(p => p.HasVisited != false)
                .OrderBy(p => market.InvitationBlockReason(p.Id, worldId, cycle) != null &&
                    market.InvitationBlockReason(p.Id, worldId, cycle, premium: true) != null)
                .ThenByDescending(p => TradingRelationships.Favor(TradingMarket.InvitationIdentity(p)))
                .ThenBy(p => TradingText.Render(p.Name)).ToList();

            var summary = CreatePlainImage("InvitationSummary", body.transform, StorageNetworkPanelPalette.CardBackground);
            summary.AddComponent<LayoutElement>().minHeight = 52;
            summary.GetComponent<LayoutElement>().preferredHeight = 52;
            string availability = cycle < market.NextInvitationCycle
                ? TradingMarket.InvitationText("COOLDOWN", TradingText.Argument(market.NextInvitationCycle - cycle, "0.0"))
                : TradingMarket.InvitationText("READY");
            var balanceLabel = InvitationCardText(summary.transform, "Balance", TradingMarket.InvitationText("BALANCE", TradingText.Argument(market.Balance, "N0")),
                16, FontStyles.Bold, StorageNetworkPanelPalette.HeadingText, 12, 12, 4, 28);
            var availabilityLabel = InvitationCardText(summary.transform, "Availability", availability,
                11, FontStyles.Normal, StorageNetworkPanelPalette.MutedText, 12, 12, 32, 18);
            summary.AddComponent<ToolTip>().toolTip = TradingText.Render(TradingMarket.InvitationText("RULES"));
            var explanation = CreateAmountModalText(body.transform, feedback ?? market.LastInvitationNotice ?? TradingMarket.InvitationText("SHORT_RULES"), 12, FontStyles.Normal);
            explanation.color = feedback == null ? StorageNetworkPanelPalette.MutedText : StorageNetworkPanelPalette.PositiveStatus;
            explanation.GetComponent<LayoutElement>().minHeight = 24;
            explanation.GetComponent<LayoutElement>().preferredHeight = 24;
            explanation.gameObject.AddComponent<ToolTip>().toolTip = TradingText.Render(TradingMarket.InvitationText("RULES"));
            var benefits = CreateAmountModalText(body.transform, TradingMarket.InvitationText("PREMIUM_SUMMARY"), 12, FontStyles.Bold);
            benefits.color = StorageNetworkPanelPalette.PositiveStatus;
            benefits.GetComponent<LayoutElement>().preferredHeight = 22;
            benefits.gameObject.AddComponent<ToolTip>().toolTip = TradingText.Render(TradingMarket.InvitationText("PREMIUM_TERMS"));
            refreshTradingInvitations += () =>
            {
                double now = StorageNetworkTradingState.Cycle;
                UpdateInvitationText(balanceLabel, TradingMarket.InvitationText("BALANCE", TradingText.Argument(market.Balance, "N0")));
                UpdateInvitationText(availabilityLabel, now < market.NextInvitationCycle
                    ? TradingMarket.InvitationText("COOLDOWN", TradingText.Argument(market.NextInvitationCycle - now, "0.0"))
                    : TradingMarket.InvitationText("READY"));
                if (market.LastInvitationNotice != null) SetTextIfChanged(explanation, market.LastInvitationNotice);
            };

            GameObject frame = CreatePlainImage("KnownMerchants", body.transform, StorageNetworkPanelPalette.RowBackground);
            var frameLayout = frame.AddComponent<LayoutElement>();
            frameLayout.minHeight = 180;
            frameLayout.preferredHeight = 0;
            frameLayout.flexibleHeight = 1;
            var viewport = CreateScrollViewport(frame.transform, "Merchants", out RectTransform content, 0, 0, 0, 0, 12);
            // Animated portraits require stencil masking in addition to rectangular text clipping.
            var viewportImage = viewport.GetComponent<Image>();
            viewportImage.sprite = null;
            viewportImage.type = Image.Type.Simple;
            viewportImage.color = StorageNetworkPanelPalette.RowBackground;
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(6, 6, 6, 6);
            content.GetComponent<VerticalLayoutGroup>().spacing = 6;
            WireScrollRect(viewport.gameObject, content, CreateScrollbar(frame.transform, 4, 4), 26);
            if (known.Count == 0)
            {
                var empty = CreateAmountModalText(content, TradingMarket.InvitationText("EMPTY"), 14, FontStyles.Normal);
                empty.alignment = TextAlignmentOptions.Center;
                empty.color = StorageNetworkPanelPalette.MutedText;
                empty.GetComponent<LayoutElement>().preferredHeight = 160;
            }
            foreach (var profile in known) BuildInvitationCard(content, state, profile, worldId, cycle);

            var footer = AddAmountModalRow(body.transform, 8, 28);
            AddAmountModalButton(footer.transform, TradingMarket.InvitationText("REFRESH"), 88, () => ShowTradingInvitations());
            var count = CreateAmountModalText(footer.transform, TradingMarket.InvitationText("COUNT", TradingText.Argument(known.Count)), 12, FontStyles.Normal);
            count.color = StorageNetworkPanelPalette.MutedText;
            count.GetComponent<LayoutElement>().flexibleWidth = 1;
            count.alignment = TextAlignmentOptions.Center;
            AddAmountModalButton(footer.transform, TradingMarket.InvitationText("CLOSE"), 88, CloseModal);
        }

        private void BuildInvitationCard(Transform parent, StorageNetworkTradingState state, TradingMerchantProfile profile, int worldId, double cycle)
        {
            var identity = TradingMarket.InvitationIdentity(profile);
            string reason = state.Market.InvitationBlockReason(profile.Id, worldId, cycle, StorageNetworkInventoryAccess.GetWorldName);
            string activity = state.Market.MerchantInvitationActivity(profile.Id, cycle, StorageNetworkInventoryAccess.GetWorldName);
            string premiumReason = state.Market.InvitationBlockReason(profile.Id, worldId, cycle, StorageNetworkInventoryAccess.GetWorldName, true);
            bool available = reason == null;
            Color accent = available || premiumReason == null ? StorageNetworkPanelPalette.PositiveStatus : StorageNetworkPanelPalette.NeutralStatus;
            var card = CreatePlainImage("MerchantCard", parent, new Color(.87f, .86f, .81f, 1));
            card.AddComponent<LayoutElement>().minHeight = 128;
            card.GetComponent<LayoutElement>().preferredHeight = 128;
            var stripe = CreatePlainImage("StatusAccent", card.transform, accent);
            SetStretch(stripe.GetComponent<RectTransform>(), 0, 0, 0, 0);
            stripe.GetComponent<RectTransform>().anchorMax = new Vector2(0, 1);
            stripe.GetComponent<RectTransform>().offsetMax = new Vector2(4, 0);
            var portraitFrame = CreatePlainImage("PortraitFrame", card.transform, new Color(.76f, .75f, .68f, 1));
            var portraitRect = portraitFrame.GetComponent<RectTransform>();
            portraitRect.anchorMin = portraitRect.anchorMax = portraitRect.pivot = new Vector2(0, 1);
            portraitRect.anchoredPosition = new Vector2(14, -12);
            portraitRect.sizeDelta = new Vector2(48, 48);
            var avatar = new GameObject("Portrait", typeof(RectTransform), typeof(StorageNetworkTradingPortrait));
            avatar.transform.SetParent(portraitFrame.transform, false);
            Stretch(avatar.GetComponent<RectTransform>(), 6, 6);
            avatar.GetComponent<StorageNetworkTradingPortrait>().Bind(identity);
            InvitationCardText(card.transform, "Name", StorageNetworkTradingState.DisplaySupplierName(identity), 16, FontStyles.Bold,
                StorageNetworkPanelPalette.HeadingText, 76, 276, 4, 30);
            InvitationCardText(card.transform, "Specialty", TradingPersonas.Specialty(identity), 12, FontStyles.Normal,
                StorageNetworkPanelPalette.MutedText, 76, 276, 34, 20);
            decimal favor = TradingRelationships.Favor(identity);
            var favorLabel = InvitationCardText(card.transform, "Affection", TradingMarket.InvitationText("FAVOR", TradingText.Argument(favor, "0.#")), 11, FontStyles.Normal,
                StorageNetworkPanelPalette.BodyText, 76, 276, 56, 18);
            var track = CreatePlainImage("AffectionTrack", card.transform, new Color(.73f, .72f, .66f, 1));
            SetTopStretch(track.GetComponent<RectTransform>(), 76, 276, 76, 3);
            var fill = CreatePlainImage("AffectionFill", track.transform, StorageNetworkPanelPalette.PinkButtonNormal);
            var fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2((float)(favor / 100m), 1);
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            string status = InvitationCardStatus(activity, reason);
            var statusLabel = InvitationCardText(card.transform, "Status", status, 11, FontStyles.Normal,
                available ? StorageNetworkPanelPalette.PositiveStatus : StorageNetworkPanelPalette.MutedText, 14, 12, 85, 36);
            statusLabel.textWrappingMode = TextWrappingModes.Normal;
            statusLabel.maxVisibleLines = 2;
            statusLabel.alignment = TextAlignmentOptions.TopLeft;

            var actions = new GameObject("InvitationAction", typeof(RectTransform));
            actions.transform.SetParent(card.transform, false);
            var actionsRect = actions.GetComponent<RectTransform>();
            actionsRect.anchorMin = actionsRect.anchorMax = actionsRect.pivot = new Vector2(1, 1);
            actionsRect.anchoredPosition = new Vector2(-12, -8);
            actionsRect.sizeDelta = new Vector2(248, 72);
            var normalColumn = InvitationActionColumn(actions.transform, false);
            var premiumColumn = InvitationActionColumn(actions.transform, true);
            InvitationCardText(normalColumn, "FeeLabel", TradingMarket.InvitationText("FEE"), 11, FontStyles.Normal,
                StorageNetworkPanelPalette.MutedText, 0, 0, 0, 18).alignment = TextAlignmentOptions.Center;
            InvitationCardText(premiumColumn, "FeeLabel", TradingMarket.InvitationText("PREMIUM_BUTTON"), 11, FontStyles.Normal,
                StorageNetworkPanelPalette.WarningStatus, 0, 0, 0, 18).alignment = TextAlignmentOptions.Center;
            var feeLabel = InvitationCardText(normalColumn, "Fee", "¥" + TradingText.Argument(TradingMarket.InvitationCost(profile), "N0"), 16, FontStyles.Bold,
                StorageNetworkPanelPalette.HeadingText, 0, 0, 18, 28);
            feeLabel.alignment = TextAlignmentOptions.Center;
            var button = CreateGameButton("Invite", normalColumn, TradingMarket.InvitationText("BUTTON"), () =>
            {
                SubmitTradingInvitation(profile.Id, worldId, false);
            });
            SetTopStretch(button.GetComponent<RectTransform>(), 0, 0, 46, 26);
            button.GetComponent<KButton>().isInteractable = available;
            button.AddComponent<ToolTip>().toolTip = TradingText.Render(reason ?? TradingMarket.InvitationText("RULES"));
            var premiumFeeLabel = InvitationCardText(premiumColumn, "PremiumFee", "¥" + TradingText.Argument(TradingMarket.PremiumInvitationCost(profile), "N0"), 16, FontStyles.Bold,
                StorageNetworkPanelPalette.WarningStatus, 0, 0, 18, 28);
            premiumFeeLabel.alignment = TextAlignmentOptions.Center;
            var premiumButton = CreateGameButton("PremiumInvite", premiumColumn, TradingMarket.InvitationText("PREMIUM_BUTTON"), () =>
            {
                SubmitTradingInvitation(profile.Id, worldId, true);
            });
            SetTopStretch(premiumButton.GetComponent<RectTransform>(), 0, 0, 46, 26);
            premiumButton.GetComponent<KButton>().isInteractable = premiumReason == null;
            premiumButton.AddComponent<ToolTip>().toolTip = TradingText.Render(
                TradingMarket.InvitationText("PREMIUM_RULES") + "\n" + TradingMarket.InvitationText("PREMIUM_TERMS") +
                (premiumReason == null ? "" : "\n" + premiumReason));
            refreshTradingInvitations += () =>
            {
                double now = StorageNetworkTradingState.Cycle;
                string currentReason = state.Market.InvitationBlockReason(profile.Id, worldId, now, StorageNetworkInventoryAccess.GetWorldName);
                string currentPremiumReason = state.Market.InvitationBlockReason(profile.Id, worldId, now, StorageNetworkInventoryAccess.GetWorldName, true);
                string currentActivity = state.Market.MerchantInvitationActivity(profile.Id, now, StorageNetworkInventoryAccess.GetWorldName);
                bool ready = currentReason == null;
                string currentStatus = InvitationCardStatus(currentActivity, currentReason);
                SetTextIfChanged(statusLabel, currentStatus);
                statusLabel.color = ready ? StorageNetworkPanelPalette.PositiveStatus : StorageNetworkPanelPalette.MutedText;
                UpdateInvitationText(feeLabel, "¥" + TradingText.Argument(TradingMarket.InvitationCost(profile), "N0"));
                UpdateInvitationText(premiumFeeLabel, "¥" + TradingText.Argument(TradingMarket.PremiumInvitationCost(profile), "N0"));
                decimal currentFavor = TradingRelationships.Favor(TradingMarket.InvitationIdentity(profile));
                UpdateInvitationText(favorLabel, TradingMarket.InvitationText("FAVOR", TradingText.Argument(currentFavor, "0.#")));
                fillRect.anchorMax = new Vector2((float)(currentFavor / 100m), 1);
                statusLabel.GetComponent<ToolTip>().toolTip = TradingText.Render(currentStatus);
                button.GetComponent<KButton>().isInteractable = ready;
                button.GetComponent<ToolTip>().toolTip = TradingText.Render(currentReason ?? TradingMarket.InvitationText("RULES"));
                premiumButton.GetComponent<KButton>().isInteractable = currentPremiumReason == null;
                premiumButton.GetComponent<ToolTip>().toolTip = TradingText.Render(TradingMarket.InvitationText("PREMIUM_RULES") + "\n" +
                    TradingMarket.InvitationText("PREMIUM_TERMS") + (currentPremiumReason == null ? "" : "\n" + currentPremiumReason));
                stripe.GetComponent<Image>().color = ready || currentPremiumReason == null ? StorageNetworkPanelPalette.PositiveStatus : StorageNetworkPanelPalette.NeutralStatus;
            };
        }

        private static Transform InvitationActionColumn(Transform parent, bool premium)
        {
            var column = new GameObject(premium ? "Premium" : "Standard", typeof(RectTransform));
            column.transform.SetParent(parent, false);
            var rect = column.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(120, 72);
            rect.anchoredPosition = new Vector2(premium ? 128 : 0, 0);
            return column.transform;
        }

        private static string InvitationCardStatus(string activity, string reason)
        {
            if (activity == null) return reason ?? TradingMarket.InvitationText("AVAILABLE");
            string status = TradingMarket.InvitationText("NORMAL_STATUS", activity);
            return reason == null || reason == activity ? status : status + "\n" + reason;
        }

        private void SubmitTradingInvitation(string merchantId, int worldId, bool premium)
        {
            if (StorageNetworkTradingState.TradeWorldId(GetActiveWorldFilterId()) != worldId)
            { ShowTradingInvitations(); return; }
            var state = StorageNetworkTradingState.Instance;
            if (state == null) return;
            state.InviteMerchant(merchantId, worldId, out string message, premium);
            ShowTradingInvitations(message);
            RefreshTradingWindow();
        }

        private static void UpdateInvitationText(TextMeshProUGUI label, string text)
        {
            SetTextIfChanged(label, text);
            var tooltip = label.GetComponent<ToolTip>();
            if (tooltip != null) tooltip.toolTip = TradingText.Render(text);
        }

        private TextMeshProUGUI InvitationCardText(Transform parent, string name, string text, int size, FontStyles style,
            Color color, float left, float right, float top, float height)
        {
            var label = CreateText(name, parent, text, size, TextAlignmentOptions.MidlineLeft);
            label.fontStyle = style;
            label.color = color;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            SetTopStretch(label.rectTransform(), left, right, top, height);
            label.raycastTarget = true;
            label.gameObject.AddComponent<ToolTip>().toolTip = TradingText.Render(text);
            return label;
        }
    }
}
