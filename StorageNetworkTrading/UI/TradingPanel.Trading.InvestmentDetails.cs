using System;
using System.Collections.Generic;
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
        private GameObject investmentDetailRoot;
        private System.Action refreshInvestmentDetails;
        private TradingInvestment investmentViewedContract;
        private bool investmentViewedSettled;

        private void ShowInvestmentDetails(TradingInvestment contract, bool signing)
        {
            var state = StorageNetworkTradingState.Instance;
            if (state == null) return;
            state.Refresh();
            investmentDetailRoot = CreateInvestmentWindow(TradingMarket.InvestmentText(signing ? "CONFIRM_TITLE" : "DETAILS"), out GameObject body);
            investmentViewedContract = contract;
            investmentViewedSettled = contract.Settled;
            refreshInvestmentDetails = null;
            var hero = CreatePlainImage("MerchantHeader", body.transform, InvestmentCardColor);
            hero.AddComponent<LayoutElement>().preferredHeight = 64;
            var identity = state.Market.MerchantProfiles.TryGetValue(contract.MerchantId, out var profile)
                ? TradingMarket.InvitationIdentity(profile) : new TradingSupplier { Name = contract.MerchantName };
            AddInvestmentPortrait(hero.transform, identity, 46);
            InvitationCardText(hero.transform, "Merchant", StorageNetworkTradingState.DisplaySupplierName(identity), 17, FontStyles.Bold, StorageNetworkPanelPalette.HeadingText, 78, 210, 6, 34);
            InvitationCardText(hero.transform, "Origin", TradingMarket.InvestmentPlanName(contract.Plan) + " · " + StorageNetworkInventoryAccess.GetWorldName(contract.WorldId),
                12, FontStyles.Normal, StorageNetworkPanelPalette.MutedText, 78, 210, 40, 20);
            var phase = InvitationCardText(hero.transform, "Phase", "", 14, FontStyles.Bold, StorageNetworkPanelPalette.PositiveStatus, 0, 14, 18, 28);
            phase.rectTransform().anchorMin = new Vector2(1, 1);
            phase.rectTransform().offsetMin = new Vector2(-210, -46);
            phase.alignment = TextAlignmentOptions.MidlineRight;
            var metrics = AddAmountModalRow(body.transform, 10, 72);
            InvestmentMetric(metrics.transform, TradingMarket.InvestmentText("PRINCIPAL"), "¥" + TradingText.Argument(contract.Principal, "N0"), StorageNetworkPanelPalette.HeadingText);
            var estimate = InvestmentMetric(metrics.transform, TradingMarket.InvestmentText(signing ? "EXPECTED_PROFIT" : contract.Settled ? "NET_RESULT" : "CURRENT_PROFIT"), "", StorageNetworkPanelPalette.PositiveStatus);
            InvestmentMetric(metrics.transform, TradingMarket.InvestmentText("MAX_LOSS"), "−¥" + TradingText.Argument(contract.Principal - contract.MinimumReturn, "N0"), StorageNetworkPanelPalette.DangerStatus);
            var maturity = InvestmentMetric(metrics.transform, TradingMarket.InvestmentText(contract.Settled ? "SETTLED_CAPTION" : "MATURITY"), "", StorageNetworkPanelPalette.MetricAccent);
            var workspace = InvestmentWorkspace(body.transform);
            var financial = InvestmentColumn(workspace.transform, "FinancialSummary", 248);
            var financialScroll = CreatePlainImage("FinancialScroll", financial.transform, StorageNetworkPanelPalette.CardBackground);
            financialScroll.AddComponent<LayoutElement>().flexibleHeight = 1;
            var financialViewport = CreateScrollViewport(financialScroll.transform, "Financial", out RectTransform financialContent, 0, 0, 0, 0, 10);
            financialViewport.GetComponent<Image>().color = StorageNetworkPanelPalette.CardBackground;
            WireScrollRect(financialViewport.gameObject, financialContent, CreateScrollbar(financialScroll.transform, 0, 0), 24);
            BuildInvestmentAllocation(financialContent, contract);
            var right = InvestmentColumn(workspace.transform, "InvestmentAnalysis");
            bool marketSeries = signing;
            var chartFrame = CreatePlainImage("InvestmentChart", right.transform, InvestmentCardColor);
            var chartLayout = chartFrame.AddComponent<LayoutElement>();
            chartLayout.minHeight = 160;
            chartLayout.flexibleHeight = 1;
            var chartTitle = InvitationCardText(chartFrame.transform, "ChartTitle", "", 13, FontStyles.Bold, StorageNetworkPanelPalette.HeadingText, 14, 200, 8, 22);
            // The shared button builder omits its label when initialized with empty text.
            var series = CreateGameButton("ChartSeries", chartFrame.transform,
                TradingMarket.InvestmentText(marketSeries ? "SWITCH_VALUE" : "SWITCH_MARKET"),
                () => { marketSeries = !marketSeries; refreshInvestmentDetails?.Invoke(); });
            series.SetActive(!signing);
            if (signing) chartTitle.rectTransform().offsetMax = new Vector2(-12, -8);
            var seriesRect = series.GetComponent<RectTransform>();
            seriesRect.anchorMin = seriesRect.anchorMax = seriesRect.pivot = new Vector2(1, 1);
            seriesRect.anchoredPosition = new Vector2(-12, -7);
            seriesRect.sizeDelta = new Vector2(170, 24);
            var seriesLabel = series.GetComponentInChildren<TextMeshProUGUI>(true);
            series.GetComponent<KButton>().isInteractable = !signing;
            var readout = InvitationCardText(chartFrame.transform, "Readout", "", 11, FontStyles.Normal, StorageNetworkPanelPalette.MutedText, 14, 12, 34, 18);
            var plot = new GameObject("InvestmentCurve", typeof(RectTransform), typeof(CanvasRenderer), typeof(StorageNetworkPriceChart));
            plot.transform.SetParent(chartFrame.transform, false);
            SetStretch(plot.GetComponent<RectTransform>(), 72, 20, 32, 58);
            var chart = plot.GetComponent<StorageNetworkPriceChart>();
            chart.raycastTarget = true;
            chart.SellColor = StorageNetworkPanelPalette.MetricAccent;
            var priceLabels = new TextMeshProUGUI[5];
            var cycleLabels = new TextMeshProUGUI[3];
            for (int i = 0; i < 5; i++)
            {
                var label = CreateText("ValueTick", chartFrame.transform, "", 10, TextAlignmentOptions.MidlineRight);
                label.color = StorageNetworkPanelPalette.MutedText;
                label.raycastTarget = false;
                var rect = label.rectTransform();
                float fraction = i / 4f;
                rect.anchorMin = rect.anchorMax = new Vector2(0, fraction);
                rect.pivot = new Vector2(0, .5f); rect.sizeDelta = new Vector2(62, 18);
                rect.anchoredPosition = new Vector2(4, 32 - 90 * fraction);
                priceLabels[i] = label;
            }
            for (int i = 0; i < 3; i++)
            {
                var label = CreateText("CycleTick", chartFrame.transform, "", 10, TextAlignmentOptions.Center);
                label.color = StorageNetworkPanelPalette.MutedText;
                label.raycastTarget = false;
                label.rectTransform().anchorMin = label.rectTransform().anchorMax = new Vector2(i / 2f, 0);
                label.rectTransform().pivot = new Vector2(.5f, 0);
                label.rectTransform().sizeDelta = new Vector2(88, 22);
                cycleLabels[i] = label;
            }
            var chartNote = InvestmentLabel(right.transform, "", 11, 22);
            chartNote.gameObject.AddComponent<ToolTip>();
            BuildInvestmentCargoTable(right.transform, contract);
            List<TradingPricePoint> data = null;
            int chartVersion = -1;
            bool previousSeries = !marketSeries;
            System.Action<int> showPoint = index =>
            {
                if (data == null || index < 0 || index >= data.Count) return;
                var point = data[index];
                SetTextIfChanged(readout, marketSeries
                    ? TradingMarket.InvestmentText("INDEX_POINT", TradingText.Argument(point.Cycle + 1), TradingText.Argument(point.Buy, "N2"))
                    : TradingMarket.InvestmentText("VALUE_POINT", TradingText.Argument(point.Cycle + 1), TradingText.Argument(point.Buy, "N2"),
                        TradingText.Argument(point.Buy - contract.Principal, "+0.00;-0.00;0.00")));
            };
            chart.OnSelection = index => showPoint(index);
            refreshInvestmentDetails += () =>
            {
                double now = StorageNetworkTradingState.Cycle;
                decimal latest = signing ? contract.ExpectedReturn : contract.Settled ? contract.Returned : contract.Valuations?.LastOrDefault()?.Buy ?? contract.ExpectedReturn;
                decimal pnl = latest - contract.Principal;
                SetTextIfChanged(estimate, "¥" + TradingText.Argument(pnl, "+#,0.00;-#,0.00;0.00"));
                estimate.color = pnl < 0 ? StorageNetworkPanelPalette.DangerStatus : StorageNetworkPanelPalette.PositiveStatus;
                SetTextIfChanged(maturity, TradingMarket.InvestmentText("CYCLE_NUMBER", TradingText.Argument((contract.Settled ? contract.SettledCycle : contract.Due) + 1, "0.0")));
                SetTextIfChanged(phase, signing ? TradingMarket.InvestmentText("AWAITING_SIGNATURE") : contract.Settled ? TradingMarket.InvestmentText("SETTLED_SHORT") : InvestmentStage(contract, now));
                int version = marketSeries ? state.Market.QuoteVersion : state.Market.InvestmentValuationVersion;
                if (chartVersion == version && previousSeries == marketSeries) return;
                chartVersion = version; previousSeries = marketSeries;
                data = marketSeries ? state.Market.InvestmentCargoHistory(contract, now) : (contract.Valuations ?? new List<TradingPricePoint>()).ToList();
                SetTextIfChanged(chartTitle, TradingMarket.InvestmentText(marketSeries ? "CARGO_INDEX" : "VALUE_HISTORY"));
                SetTextIfChanged(seriesLabel, TradingMarket.InvestmentText(marketSeries ? "SWITCH_VALUE" : "SWITCH_MARKET"));
                SetTextIfChanged(chartNote, TradingMarket.InvestmentText(marketSeries ? "INDEX_NOTE" : "VALUE_NOTE"));
                chartNote.GetComponent<ToolTip>().toolTip = TradingText.Render(chartNote.text);
                if (data.Count == 0)
                {
                    chart.Configure(data, 0, 1);
                    SetTextIfChanged(readout, TradingMarket.InvestmentText("NO_CURVE"));
                    foreach (var label in priceLabels) SetTextIfChanged(label, "");
                    foreach (var label in cycleLabels) SetTextIfChanged(label, "");
                    return;
                }
                decimal low = data.Min(p => Math.Min(p.Buy, marketSeries ? p.Buy : p.Sell));
                decimal high = data.Max(p => Math.Max(p.Buy, marketSeries ? p.Buy : p.Sell));
                decimal margin = Math.Max(1m, (high - low) * .15m);
                decimal minimum = Math.Max(0, low - margin), maximum = high + margin;
                chart.SingleSeries = marketSeries;
                chart.BuyColor = marketSeries ? StorageNetworkPanelPalette.PinkButtonNormal : pnl < 0 ? StorageNetworkPanelPalette.DangerStatus : StorageNetworkPanelPalette.PositiveStatus;
                chart.Configure(data, minimum, maximum);
                for (int i = 0; i < 5; i++) SetTextIfChanged(priceLabels[i], (marketSeries ? "" : "¥") + TradingText.Argument(minimum + (maximum - minimum) * i / 4, "0.0"));
                for (int i = 0; i < 3; i++)
                {
                    int index = (int)Math.Round((data.Count - 1) * i / 2d);
                    float fraction = data.Count == 1 ? .5f : (data[index].Cycle - data[0].Cycle) / (float)Math.Max(1, data.Last().Cycle - data[0].Cycle);
                    cycleLabels[i].rectTransform().anchorMin = cycleLabels[i].rectTransform().anchorMax = new Vector2(fraction, 0);
                    cycleLabels[i].rectTransform().anchoredPosition = new Vector2(72 - 92 * fraction, 5);
                    SetTextIfChanged(cycleLabels[i], (i > 0 && index == (int)Math.Round((data.Count - 1) * (i - 1) / 2d)) ? "" :
                        TradingMarket.InvestmentText("CYCLE_NUMBER", TradingText.Argument(data[index].Cycle + 1)));
                }
                showPoint(data.Count - 1);
            };
            var footer = AddAmountModalRow(body.transform, 8, 30);
            AddAmountModalButton(footer.transform, TradingMarket.InvestmentText("BACK"), 86, () => ShowTradingInvestments());
            AddAmountModalButton(footer.transform, TradingMarket.InvestmentText("RULES_BUTTON"), 94, ShowInvestmentRules);
            var warning = InvestmentLabel(footer.transform, TradingMarket.InvestmentText(signing ? "SIGN_HINT" : "CHART_KEY"), 11, 28);
            warning.gameObject.AddComponent<ToolTip>().toolTip = TradingText.Render(TradingMarket.InvestmentText("DISCLAIMER"));
            if (signing)
            {
                var confirm = AddAmountModalButton(footer.transform, TradingMarket.InvestmentText("FUND_AMOUNT", TradingText.Argument(contract.Principal, "N0")), 166, () =>
                {
                    int world = StorageNetworkTradingState.TradeWorldId(GetActiveWorldFilterId());
                    bool started = state.StartInvestment(contract, world, out string message);
                    investmentTab = started ? 1 : 0;
                    ShowTradingInvestments(message);
                    RefreshTradingWindow();
                });
                confirm.GetComponent<KImage>().colorStyleSetting = KleiPinkStyle();
                confirm.GetComponent<KImage>().ApplyColorStyleSetting();
                var originalRefresh = refreshInvestmentDetails;
                refreshInvestmentDetails = () =>
                {
                    originalRefresh();
                    bool valid = StorageNetworkTradingState.TradeWorldId(GetActiveWorldFilterId()) == contract.WorldId &&
                        Math.Floor(StorageNetworkTradingState.Cycle) == Math.Floor(contract.Start);
                    confirm.GetComponent<KButton>().isInteractable = valid;
                    if (!valid) SetTextIfChanged(warning, TradingMarket.InvestmentText("STALE"));
                };
            }
            refreshInvestmentDetails?.Invoke();
        }

        private void BuildInvestmentAllocation(Transform parent, TradingInvestment contract)
        {
            InvestmentLabel(parent, TradingMarket.InvestmentText(contract.Settled ? "SETTLEMENT_SUMMARY" : "ALLOCATION"), 15, 26, true);
            decimal purchase = contract.Cargo.Sum(c => c.Quantity * c.PurchasePrice);
            var track = CreatePlainImage("AllocationBar", parent, StorageNetworkPanelPalette.MetricBackground);
            track.AddComponent<LayoutElement>().preferredHeight = 12;
            decimal[] amounts = { purchase, contract.Freight, contract.Reserve };
            Color[] colors = { StorageNetworkPanelPalette.PinkButtonNormal, StorageNetworkPanelPalette.WarningStatus, StorageNetworkPanelPalette.MetricAccent };
            decimal offset = 0;
            for (int i = 0; i < 3; i++)
            {
                var segment = CreatePlainImage("Allocation", track.transform, colors[i]);
                var rect = segment.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2((float)(offset / contract.Principal), 0);
                offset += amounts[i];
                rect.anchorMax = new Vector2((float)(offset / contract.Principal), 1);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            InvestmentMoneyRow(parent, "CARGO_COST", purchase, colors[0]);
            InvestmentMoneyRow(parent, "FREIGHT", contract.Freight, colors[1]);
            InvestmentMoneyRow(parent, "RESERVE", contract.Reserve, colors[2]);
            var divider = CreatePlainImage("AllocationDivider", parent, StorageNetworkPanelPalette.MetricBackground);
            divider.AddComponent<LayoutElement>().preferredHeight = 1;
            InvestmentMoneyRow(parent, "MAX_GAIN", contract.MaximumReturn - contract.Principal);
            InvestmentLabel(parent, TradingMarket.InvestmentText("PROFIT_SHARE"), 12, 40);
            if (contract.Settled)
            {
                InvestmentMoneyRow(parent, "REVENUE", contract.CargoRevenue);
                InvestmentMoneyRow(parent, "BONUS", contract.BonusRevenue);
                InvestmentMoneyRow(parent, "TOLL", -contract.TollPaid);
                InvestmentMoneyRow(parent, "MERCHANT_SHARE", contract.MerchantShare);
                InvestmentMoneyRow(parent, "INSURANCE", contract.InsurancePaid);
                InvestmentMoneyRow(parent, "CAP_WITHHELD", contract.CapWithheld);
                InvestmentMoneyRow(parent, "PAID_CAPTION", contract.Returned);
            }
            var report = InvestmentLabel(parent, "", 12, 86);
            refreshInvestmentDetails += () => SetTextIfChanged(report, contract.Id == 0 ? TradingMarket.InvestmentText("PREVIEW_NOTE") : contract.Settled || StorageNetworkTradingState.Cycle >= contract.Start + (contract.Due - contract.Start) * .5
                ? TradingMarket.InvestmentText("EVENT_" + contract.RouteEvent) : TradingMarket.InvestmentText("AWAITING_REPORT"));
        }

        private static void InvestmentMoneyRow(Transform parent, string key, decimal amount, Color? legendColor = null)
        {
            var row = AddAmountModalRow(parent, 6, 28);
            if (legendColor.HasValue)
            {
                var swatch = CreatePlainImage("AllocationLegend", row.transform, legendColor.Value);
                swatch.GetComponent<Image>().raycastTarget = false;
                var layout = swatch.AddComponent<LayoutElement>();
                layout.minWidth = layout.preferredWidth = 10;
                layout.minHeight = layout.preferredHeight = 10;
                layout.flexibleWidth = layout.flexibleHeight = 0;
            }
            var name = InvestmentLabel(row.transform, TradingMarket.InvestmentText(key), 12, 28);
            name.color = StorageNetworkPanelPalette.MutedText;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.gameObject.AddComponent<ToolTip>().toolTip = TradingText.Render(TradingMarket.InvestmentText(key));
            var value = InvestmentLabel(row.transform, "¥" + TradingText.Argument(amount, "N2"), 13, 28, true);
            value.alignment = TextAlignmentOptions.MidlineRight;
        }

        private void BuildInvestmentCargoTable(Transform parent, TradingInvestment contract)
        {
            var frame = InvestmentColumn(parent, "CargoTable");
            var element = frame.GetComponent<LayoutElement>();
            element.flexibleHeight = 0;
            element.preferredHeight = 192;
            var layout = frame.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = 4;
            InvestmentLabel(frame.transform, TradingMarket.InvestmentText("CARGO_TABLE"), 14, 22, true);
            var header = AddAmountModalRow(frame.transform, 6, 18);
            InvestmentLabel(header.transform, TradingMarket.InvestmentText("GOOD"), 11, 18);
            InvestmentTableCell(header.transform, TradingMarket.InvestmentText("QUANTITY"), 84, 11);
            InvestmentTableCell(header.transform, TradingMarket.InvestmentText(contract.Settled ? "SALE_UNIT" : "PURCHASE_UNIT"), 80, 11);
            InvestmentTableCell(header.transform, TradingMarket.InvestmentText(contract.Settled ? "REVENUE" : "CARGO_COST"), 92, 11);
            foreach (var cargo in contract.Cargo)
            {
                var row = AddAmountModalRow(frame.transform, 6, 30);
                var image = CreatePlainImage("CargoIcon", row.transform, Color.white).GetComponent<Image>();
                var sprite = Def.GetUISprite(cargo.GoodId.ToTag(), "ui", false);
                image.sprite = sprite?.first ?? Assets.GetSprite("unknown");
                image.preserveAspect = true;
                var iconLayout = image.gameObject.AddComponent<LayoutElement>();
                iconLayout.minWidth = iconLayout.preferredWidth = 24;
                iconLayout.preferredHeight = 24;
                var label = InvestmentLabel(row.transform, cargo.Name, 12, 28);
                label.gameObject.AddComponent<ToolTip>().toolTip = TradingText.Render(cargo.Name);
                InvestmentTableCell(row.transform, TradingText.Argument(cargo.Quantity, "0.###") + (cargo.ByUnit ? " " + TradingText.Ref("STRINGS.UI.STORAGENETWORK_TRADING.TEXT_7C0025557708") : " kg"), 84, 12);
                decimal price = contract.Settled ? cargo.SalePrice : cargo.PurchasePrice;
                InvestmentTableCell(row.transform, "¥" + TradingText.Argument(price, "0.00"), 80, 12);
                InvestmentTableCell(row.transform, "¥" + TradingText.Argument(cargo.Quantity * price, "N2"), 92, 12);
            }
        }

        private static void InvestmentTableCell(Transform parent, string text, float width, int size)
        {
            var label = InvestmentLabel(parent, text, size, 24);
            label.alignment = TextAlignmentOptions.MidlineRight;
            label.GetComponent<LayoutElement>().preferredWidth = width;
            label.GetComponent<LayoutElement>().minWidth = width;
            label.GetComponent<LayoutElement>().flexibleWidth = 0;
            label.gameObject.AddComponent<ToolTip>().toolTip = TradingText.Render(text);
        }
    }
}
