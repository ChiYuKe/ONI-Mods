using System;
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
        private GameObject tradingInvestmentsRoot;
        private System.Action refreshTradingInvestments;
        private int investmentPlan, investmentAmountIndex, investmentTab, investmentWindowWorld, investmentWindowVersion;
        private static readonly Color InvestmentCardColor = new Color(.88f, .87f, .82f, 1);

        private void RefreshOpenTradingInvestments()
        {
            if (investmentDetailRoot != null && investmentDetailRoot.activeInHierarchy)
            {
                if (investmentViewedContract != null && investmentViewedSettled != investmentViewedContract.Settled)
                { ShowInvestmentDetails(investmentViewedContract, false); return; }
                refreshInvestmentDetails?.Invoke(); return;
            }
            if (tradingInvestmentsRoot == null || !tradingInvestmentsRoot.activeInHierarchy)
            { refreshTradingInvestments = null; return; }
            var market = StorageNetworkTradingState.Instance?.Market;
            if (market == null) return;
            if (investmentWindowWorld != StorageNetworkTradingState.TradeWorldId(GetActiveWorldFilterId()) || investmentWindowVersion != market.InvestmentVersion)
            { ShowTradingInvestments(); return; }
            refreshTradingInvestments?.Invoke();
        }

        private GameObject CreateInvestmentWindow(string title, out GameObject body)
        {
            if (modalRoot != null) modalRoot.SetActive(false);
            CloseModal();
            Canvas canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null ? Mathf.Max(.01f, canvas.scaleFactor) : 1;
            modalRoot = CreateAmountModalFrame(title, Mathf.Min(1180, Screen.width / scale - 32), Mathf.Min(880, Screen.height / scale - 32), out body);
            var dialog = modalRoot.transform.Find("AmountDialog");
            dialog.Find("Header").gameObject.AddComponent<StorageNetworkWindowDrag>().Configure(dialog.GetComponent<RectTransform>(), "caravanInvestments");
            return modalRoot;
        }

        private static GameObject InvestmentColumn(Transform parent, string name, float width = -1)
        {
            var panel = CreatePlainImage(name, parent, StorageNetworkPanelPalette.CardBackground);
            var element = panel.AddComponent<LayoutElement>();
            element.minWidth = 0;
            element.preferredWidth = width < 0 ? 0 : width;
            element.flexibleWidth = width < 0 ? 1 : 0;
            element.flexibleHeight = 1;
            var layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 12, 12);
            layout.spacing = 8;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return panel;
        }

        private static GameObject InvestmentWorkspace(Transform parent)
        {
            var row = AddAmountModalRow(parent, 12, 0);
            row.GetComponent<LayoutElement>().flexibleHeight = 1;
            row.GetComponent<LayoutElement>().minHeight = 160;
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            return row;
        }

        private static TextMeshProUGUI InvestmentLabel(Transform parent, string text, int size = 13, float height = 24, bool bold = false)
        {
            var label = CreateAmountModalText(parent, text, size, bold ? FontStyles.Bold : FontStyles.Normal);
            label.color = StorageNetworkPanelPalette.BodyText;
            var element = label.GetComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minWidth = 0;
            element.preferredWidth = 0;
            element.flexibleWidth = 1;
            return label;
        }

        private TextMeshProUGUI InvestmentMetric(Transform parent, string caption, string value, Color color)
        {
            var card = CreatePlainImage("Metric", parent, InvestmentCardColor);
            var element = card.AddComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = 0;
            element.flexibleWidth = 1;
            element.minHeight = element.preferredHeight = 72;
            InvitationCardText(card.transform, "Caption", caption, 12, FontStyles.Normal, StorageNetworkPanelPalette.MutedText, 14, 10, 9, 20);
            // Leave room for the native CJK font's taller line metrics, including cycle labels.
            return InvitationCardText(card.transform, "Value", value, 19, FontStyles.Bold, color, 14, 10, 30, 36);
        }

        private static RectTransform InvestmentListViewport(Transform parent, out RectTransform content, TradingPanel panel)
        {
            var viewport = panel.CreateScrollViewport(parent, "List", out content, 0, 0, 0, 0, 12);
            var image = viewport.GetComponent<Image>();
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.color = StorageNetworkPanelPalette.RowBackground;
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            WireScrollRect(viewport.gameObject, content, CreateScrollbar(parent, 4, 4), 26);
            content.GetComponent<VerticalLayoutGroup>().spacing = 6;
            content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(6, 6, 6, 6);
            return viewport;
        }

        private static void AddInvestmentPortrait(Transform parent, TradingSupplier identity, float size = 60)
        {
            var frame = CreatePlainImage("PortraitFrame", parent, new Color(.76f, .75f, .69f, 1));
            var rect = frame.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(16, -16);
            rect.sizeDelta = new Vector2(size, size);
            var portrait = new GameObject("Portrait", typeof(RectTransform), typeof(StorageNetworkTradingPortrait));
            portrait.transform.SetParent(frame.transform, false);
            Stretch(portrait.GetComponent<RectTransform>(), 6, 6);
            portrait.GetComponent<StorageNetworkTradingPortrait>().Bind(identity);
        }

        private void ShowTradingInvestments(string feedback = null)
        {
            var state = StorageNetworkTradingState.Instance;
            state?.Refresh();
            var market = state?.Market;
            if (market == null) return;
            tradingInvestmentsRoot = CreateInvestmentWindow(TradingMarket.InvestmentText("TITLE"), out GameObject body);
            refreshTradingInvestments = null;
            investmentWindowWorld = StorageNetworkTradingState.TradeWorldId(GetActiveWorldFilterId());
            investmentWindowVersion = market.InvestmentVersion;
            var metrics = AddAmountModalRow(body.transform, 10, 72);
            var balance = InvestmentMetric(metrics.transform, TradingMarket.InvestmentText("AVAILABLE_CASH"), "", StorageNetworkPanelPalette.HeadingText);
            var locked = InvestmentMetric(metrics.transform, TradingMarket.InvestmentText("LOCKED"), "", StorageNetworkPanelPalette.WarningStatus);
            var valuation = InvestmentMetric(metrics.transform, TradingMarket.InvestmentText("ACTIVE_TOTAL_VALUE"), "", StorageNetworkPanelPalette.MetricAccent);
            var unrealized = InvestmentMetric(metrics.transform, TradingMarket.InvestmentText("UNREALIZED"), "", StorageNetworkPanelPalette.PositiveStatus);
            var profit = InvestmentMetric(metrics.transform, TradingMarket.InvestmentText("REALIZED"), "", StorageNetworkPanelPalette.PositiveStatus);
            refreshTradingInvestments += () =>
            {
                SetTextIfChanged(balance, "¥" + TradingText.Argument(market.Balance, "N0"));
                var active = market.Investments.Where(i => !i.Settled).ToList();
                decimal principal = active.Sum(i => i.Principal);
                decimal totalValue = active.Sum(i => i.Valuations?.LastOrDefault()?.Buy ?? i.ExpectedReturn);
                SetTextIfChanged(locked, "¥" + TradingText.Argument(principal, "N0"));
                UpdateInvitationText(valuation, "¥" + TradingText.Argument(totalValue, "N2"));
                UpdateInvitationText(unrealized, "¥" + TradingText.Argument(totalValue - principal, "+#,0.00;-#,0.00;0.00"));
                unrealized.color = totalValue < principal ? StorageNetworkPanelPalette.DangerStatus : StorageNetworkPanelPalette.PositiveStatus;
                decimal result = market.Investments.Where(i => i.Settled).Sum(i => i.Returned - i.Principal);
                SetTextIfChanged(profit, "¥" + TradingText.Argument(result, "+#,0.00;-#,0.00;0.00"));
                profit.color = result < 0 ? StorageNetworkPanelPalette.DangerStatus : StorageNetworkPanelPalette.PositiveStatus;
            };
            var tabs = AddAmountModalRow(body.transform, 8, 32);
            var offers = AddAmountModalButton(tabs.transform, TradingMarket.InvestmentText("OFFERS"), 140, () => { investmentTab = 0; ShowTradingInvestments(); });
            var contracts = AddAmountModalButton(tabs.transform, TradingMarket.InvestmentText("CONTRACTS"), 140, () => { investmentTab = 1; ShowTradingInvestments(); });
            var settled = AddAmountModalButton(tabs.transform, TradingMarket.InvestmentText("SETTLED_TAB"), 140, () => { investmentTab = 2; ShowTradingInvestments(); });
            offers.GetComponent<KImage>().colorStyleSetting = investmentTab == 0 ? KleiPinkStyle() : KleiBlueStyle();
            contracts.GetComponent<KImage>().colorStyleSetting = investmentTab == 1 ? KleiPinkStyle() : KleiBlueStyle();
            settled.GetComponent<KImage>().colorStyleSetting = investmentTab == 2 ? KleiPinkStyle() : KleiBlueStyle();
            offers.GetComponent<KImage>().ApplyColorStyleSetting();
            contracts.GetComponent<KImage>().ApplyColorStyleSetting();
            settled.GetComponent<KImage>().ApplyColorStyleSetting();
            AddFooterSpacer(tabs.transform);
            InvestmentLabel(tabs.transform, TradingMarket.InvestmentText("ACTIVE_COUNT", TradingText.Argument(market.Investments.Count(i => !i.Settled)), TradingText.Argument(TradingMarket.MaximumActiveInvestments)), 12);
            var workspace = InvestmentWorkspace(body.transform);
            var pane = InvestmentColumn(workspace.transform, "MerchantPane");
            if (investmentTab == 0) BuildInvestmentSettings(pane.transform);
            InvestmentLabel(pane.transform, TradingMarket.InvestmentText(investmentTab == 0 ? "CHOOSE_MERCHANT" : investmentTab == 2 ? "SETTLED_TAB" : "CONTRACTS"), 15, 24, true);
            var frame = CreatePlainImage("InvestmentList", pane.transform, StorageNetworkPanelPalette.RowBackground);
            frame.AddComponent<LayoutElement>().flexibleHeight = 1;
            InvestmentListViewport(frame.transform, out RectTransform content, this);
            if (investmentTab == 0)
            {
                var known = market.MerchantProfiles.Values.Where(p => p.HasVisited != false)
                    .OrderBy(p => market.InvestmentBlockReason(p.Id, TradingMarket.InvestmentAmounts[investmentAmountIndex], investmentPlan, investmentWindowWorld, StorageNetworkTradingState.Cycle) != null)
                    .ThenByDescending(p => TradingRelationships.Favor(TradingMarket.InvitationIdentity(p))).ToList();
                if (known.Count == 0) InvestmentLabel(content, TradingMarket.InvestmentText("UNKNOWN"), 14, 100);
                foreach (var profile in known) BuildInvestmentOfferCard(content, state, profile);
            }
            else
            {
                bool showSettled = investmentTab == 2;
                var all = market.Investments.Where(c => c.Settled == showSettled)
                    .OrderByDescending(c => showSettled ? c.SettledCycle : c.Start).ThenByDescending(c => c.Id).ToList();
                if (all.Count == 0) InvestmentLabel(content, TradingMarket.InvestmentText(showSettled ? "EMPTY_SETTLED" : "EMPTY_ACTIVE"), 14, 100);
                foreach (var contract in all) BuildInvestmentContractCard(content, contract);
            }
            var footer = AddAmountModalRow(body.transform, 8, 30);
            AddAmountModalButton(footer.transform, TradingMarket.InvestmentText("REFRESH"), 80, () => ShowTradingInvestments());
            AddAmountModalButton(footer.transform, TradingMarket.InvestmentText("RULES_BUTTON"), 94, ShowInvestmentRules);
            var message = InvestmentLabel(footer.transform, feedback ?? market.LastInvestmentNotice ?? TradingMarket.InvestmentText("SHORT_INTRO"), 11, 28);
            message.gameObject.AddComponent<ToolTip>().toolTip = TradingText.Render(message.text);
            AddAmountModalButton(footer.transform, TradingMarket.InvestmentText("CLOSE"), 80, CloseModal);
            refreshTradingInvestments?.Invoke();
        }

        private void BuildInvestmentSettings(Transform controls)
        {
            var plans = AddAmountModalRow(controls, 8, 30);
            var planCaption = InvestmentLabel(plans.transform, TradingMarket.InvestmentText("ROUTE"), 12, 28);
            planCaption.GetComponent<LayoutElement>().preferredWidth = 80;
            planCaption.GetComponent<LayoutElement>().flexibleWidth = 0;
            for (int i = 0; i < 3; i++)
            {
                int plan = i;
                var button = AddAmountModalButton(plans.transform, TradingMarket.InvestmentPlanName(i), 148, () => { investmentPlan = plan; ShowTradingInvestments(); });
                button.GetComponent<LayoutElement>().preferredHeight = 28;
                button.GetComponent<KImage>().colorStyleSetting = investmentPlan == i ? KleiPinkStyle() : KleiBlueStyle();
                button.GetComponent<KImage>().ApplyColorStyleSetting();
            }
            var risk = InvestmentLabel(plans.transform, TradingMarket.InvestmentText("RISK_INLINE", TradingText.Argument(TradingMarket.InvestmentGainLimit(investmentPlan) * 100, "0"),
                TradingText.Argument(TradingMarket.InvestmentLossLimit(investmentPlan) * 100, "0")), 11, 28);
            risk.gameObject.AddComponent<ToolTip>().toolTip = TradingText.Render(TradingMarket.InvestmentText("SETTINGS_HINT"));
            var amounts = AddAmountModalRow(controls, 8, 30);
            var amountCaption = InvestmentLabel(amounts.transform, TradingMarket.InvestmentText("PRINCIPAL"), 12, 28);
            amountCaption.GetComponent<LayoutElement>().preferredWidth = 80;
            amountCaption.GetComponent<LayoutElement>().flexibleWidth = 0;
            for (int i = 0; i < TradingMarket.InvestmentAmounts.Length; i++)
            {
                int index = i;
                var button = AddAmountModalButton(amounts.transform, "¥" + TradingText.Argument(TradingMarket.InvestmentAmounts[i], "N0"), 104,
                    () => { investmentAmountIndex = index; ShowTradingInvestments(); });
                button.GetComponentInChildren<TextMeshProUGUI>().fontSize = 12;
                button.GetComponent<KImage>().colorStyleSetting = investmentAmountIndex == i ? KleiPinkStyle() : KleiBlueStyle();
                button.GetComponent<KImage>().ApplyColorStyleSetting();
            }
        }

        private void BuildInvestmentOfferCard(Transform parent, StorageNetworkTradingState state, TradingMerchantProfile profile)
        {
            int plan = investmentPlan, world = investmentWindowWorld;
            decimal amount = TradingMarket.InvestmentAmounts[investmentAmountIndex];
            var identity = TradingMarket.InvitationIdentity(profile);
            var card = CreatePlainImage("InvestmentOffer", parent, InvestmentCardColor);
            card.AddComponent<LayoutElement>().preferredHeight = 102;
            AddInvestmentPortrait(card.transform, identity, 48);
            InvitationCardText(card.transform, "Merchant", StorageNetworkTradingState.DisplaySupplierName(identity), 16, FontStyles.Bold, StorageNetworkPanelPalette.HeadingText, 78, 144, 4, 30);
            InvitationCardText(card.transform, "Category", TradingPersonas.Specialty(identity), 12, FontStyles.Normal, StorageNetworkPanelPalette.MutedText, 78, 144, 34, 20);
            var terms = InvitationCardText(card.transform, "Terms", "", 11, FontStyles.Normal, StorageNetworkPanelPalette.BodyText, 78, 144, 59, 18);
            var status = InvitationCardText(card.transform, "Status", "", 11, FontStyles.Normal, StorageNetworkPanelPalette.MutedText, 16, 14, 80, 18);
            var principal = InvitationCardText(card.transform, "Principal", "¥" + TradingText.Argument(amount, "N0"), 16, FontStyles.Bold, StorageNetworkPanelPalette.HeadingText, 0, 16, 14, 24);
            principal.rectTransform().anchorMin = new Vector2(1, 1);
            principal.rectTransform().offsetMin = new Vector2(-140, -38);
            principal.alignment = TextAlignmentOptions.MidlineRight;
            var preview = CreateGameButton("ReviewInvestment", card.transform, TradingMarket.InvestmentText("REVIEW"), () =>
            {
                if (world != StorageNetworkTradingState.TradeWorldId(GetActiveWorldFilterId())) { ShowTradingInvestments(); return; }
                state.Refresh(world);
                var quote = state.Market.BuildInvestmentQuote(profile.Id, amount, plan, world, StorageNetworkTradingState.Cycle, state.Catalog, out string reason);
                if (quote == null) { ShowTradingInvestments(reason); return; }
                ShowInvestmentDetails(quote, true);
            });
            var rect = preview.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 1);
            rect.anchoredPosition = new Vector2(-14, -46);
            rect.sizeDelta = new Vector2(116, 28);
            preview.AddComponent<ToolTip>();
            refreshTradingInvestments += () =>
            {
                string reason = state.Market.InvestmentBlockReason(profile.Id, amount, plan, world, StorageNetworkTradingState.Cycle);
                SetTextIfChanged(terms, TradingMarket.InvestmentText("OFFER_TERMS", TradingText.Argument(TradingMarket.InvestmentDuration(plan)),
                    TradingText.Argument(TradingRelationships.Favor(TradingMarket.InvitationIdentity(profile)), "0.#"), TradingText.Argument(TradingMarket.InvestmentMaximum(profile), "N0")));
                SetTextIfChanged(status, reason ?? TradingMarket.InvestmentText("READY_SHORT"));
                status.GetComponent<ToolTip>().toolTip = TradingText.Render(reason ?? TradingMarket.InvestmentText("REVIEW_HINT"));
                preview.GetComponent<KButton>().isInteractable = reason == null;
                preview.GetComponent<ToolTip>().toolTip = TradingText.Render(reason ?? TradingMarket.InvestmentText("REVIEW_HINT"));
            };
        }

        private void BuildInvestmentContractCard(Transform parent, TradingInvestment contract)
        {
            var market = StorageNetworkTradingState.Instance.Market;
            var identity = market.MerchantProfiles.TryGetValue(contract.MerchantId, out var profile)
                ? TradingMarket.InvitationIdentity(profile) : new TradingSupplier { Name = contract.MerchantName };
            var card = CreatePlainImage("InvestmentContract", parent, InvestmentCardColor);
            card.AddComponent<LayoutElement>().preferredHeight = 112;
            AddInvestmentPortrait(card.transform, identity, 48);
            InvestmentRowText(card.transform, "Merchant", StorageNetworkTradingState.DisplaySupplierName(identity), 16, .0f, .27f, 5, 30, 76);
            InvestmentRowText(card.transform, "Plan", TradingMarket.InvestmentText("CONTRACT_TAG", TradingText.Argument(contract.Id), TradingMarket.InvestmentPlanName(contract.Plan)), 11, .0f, .27f, 38, 20, 76);
            InvestmentRowText(card.transform, "Principal", TradingMarket.InvestmentText("PRINCIPAL_SHORT", TradingText.Argument(contract.Principal, "N0")), 12, .0f, .27f, 65, 22, 76);
            InvestmentRowText(card.transform, "Caption", TradingMarket.InvestmentText(contract.Settled ? "PAID_CAPTION" : "ESTIMATE_CAPTION"), 11, .28f, .51f, 5, 20);
            var value = InvestmentRowText(card.transform, "Value", "", 18, .28f, .51f, 27, 32);
            var pnlLabel = InvestmentRowText(card.transform, "Profit", "", 12, .28f, .51f, 65, 24);
            InvestmentRowText(card.transform, "CurveCaption", TradingMarket.InvestmentText("VALUE_HISTORY"), 11, .52f, .76f, 5, 20);
            var curveObject = new GameObject("ValuationSparkline", typeof(RectTransform), typeof(CanvasRenderer), typeof(StorageNetworkPriceChart));
            curveObject.transform.SetParent(card.transform, false);
            var curveRect = curveObject.GetComponent<RectTransform>();
            curveRect.anchorMin = new Vector2(.52f, 1); curveRect.anchorMax = new Vector2(.76f, 1);
            curveRect.offsetMin = new Vector2(8, -84); curveRect.offsetMax = new Vector2(-8, -30);
            var curve = curveObject.GetComponent<StorageNetworkPriceChart>();
            curve.raycastTarget = false;
            curve.SellColor = StorageNetworkPanelPalette.MetricAccent;
            var phase = InvestmentRowText(card.transform, "Phase", "", 12, .78f, 1, 7, 22);
            var remaining = InvestmentRowText(card.transform, "Remaining", "", 12, .78f, 1, 33, 22);
            var track = CreatePlainImage("ProgressTrack", card.transform, StorageNetworkPanelPalette.MetricBackground);
            SetTopStretch(track.GetComponent<RectTransform>(), 16, 14, 101, 4);
            var fill = CreatePlainImage("Progress", track.transform, StorageNetworkPanelPalette.PinkButtonNormal);
            var fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero; fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            var detail = CreateGameButton("Details", card.transform, TradingMarket.InvestmentText("DETAILS"), () => ShowInvestmentDetails(contract, false));
            var rect = detail.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 1);
            rect.anchoredPosition = new Vector2(-14, -65); rect.sizeDelta = new Vector2(116, 26);
            var tooltip = card.AddComponent<ToolTip>();
            int recordedCount = -1;
            decimal recordedClose = -1;
            refreshTradingInvestments += () =>
            {
                double now = StorageNetworkTradingState.Cycle;
                decimal latest = contract.Settled ? contract.Returned : contract.Valuations?.LastOrDefault()?.Buy ?? contract.ExpectedReturn;
                decimal pnl = latest - contract.Principal;
                Color color = pnl < 0 ? StorageNetworkPanelPalette.DangerStatus : StorageNetworkPanelPalette.PositiveStatus;
                SetTextIfChanged(value, "¥" + TradingText.Argument(latest, "N2"));
                SetTextIfChanged(pnlLabel, TradingMarket.InvestmentText("PNL_SHORT", TradingText.Argument(pnl, "+0.00;-0.00;0.00"), TradingText.Argument(pnl / contract.Principal * 100, "+0.0;-0.0;0.0")));
                value.color = pnlLabel.color = color;
                fillRect.anchorMax = new Vector2(Mathf.Clamp01((float)((now - contract.Start) / Math.Max(.001, contract.Due - contract.Start))), 1);
                SetTextIfChanged(phase, contract.Settled ? TradingMarket.InvestmentText("SETTLED_SHORT") : InvestmentStage(contract, now));
                SetTextIfChanged(remaining, contract.Settled ? TradingMarket.InvestmentText("CYCLE_NUMBER", TradingText.Argument(contract.SettledCycle + 1, "0.0"))
                    : TradingMarket.InvestmentText("REMAINING_SHORT", TradingText.Argument(Math.Max(0, contract.Due - now), "0.0")));
                tooltip.toolTip = TradingText.Render(TradingMarket.InvestmentText("CHART_KEY"));
                int count = contract.Valuations?.Count ?? 0;
                decimal close = count == 0 ? 0 : contract.Valuations[count - 1].Buy;
                if (recordedCount == count && recordedClose == close) return;
                recordedCount = count; recordedClose = close;
                var points = contract.Valuations ?? new System.Collections.Generic.List<TradingPricePoint>();
                curve.BuyColor = color;
                ConfigureInvestmentMiniCurve(curve, points);
            };
        }

        private static string InvestmentStage(TradingInvestment contract, double cycle)
        {
            double progress = (cycle - contract.Start) / Math.Max(.001, contract.Due - contract.Start);
            return TradingMarket.InvestmentText(progress < .15 ? "BUYING" : progress < .65 ? "SAILING" : progress < .9 ? "SELLING" : "RETURNING");
        }

        private void ShowInvestmentRules()
        {
            var root = CreateInvestmentWindow(TradingMarket.InvestmentText("RULES_BUTTON"), out GameObject body);
            var frame = CreatePlainImage("Rules", body.transform, StorageNetworkPanelPalette.RowBackground);
            frame.AddComponent<LayoutElement>().flexibleHeight = 1;
            var viewport = CreateScrollViewport(frame.transform, "Rules", out RectTransform content, 0, 0, 0, 0, 12);
            WireScrollRect(viewport.gameObject, content, CreateScrollbar(frame.transform, 4, 4), 26);
            var text = InvestmentLabel(content, TradingMarket.InvestmentText("RULES"), 14, 0);
            Canvas canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null ? Mathf.Max(.01f, canvas.scaleFactor) : 1;
            float width = Mathf.Min(1180, Screen.width / scale - 32) - 100;
            text.GetComponent<LayoutElement>().preferredHeight = text.GetPreferredValues(text.text, width, 0).y + 24;
            var footer = AddAmountModalRow(body.transform, 8, 30);
            AddAmountModalButton(footer.transform, TradingMarket.InvestmentText("BACK"), 100, () => ShowTradingInvestments());
        }
    }
}
