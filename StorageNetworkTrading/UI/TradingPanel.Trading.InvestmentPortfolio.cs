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
        private TextMeshProUGUI InvestmentRowText(Transform parent, string name, string text, int size,
            float from, float to, float top, float height, float inset = 8)
        {
            var label = InvitationCardText(parent, name, text, size, size >= 16 ? FontStyles.Bold : FontStyles.Normal,
                size >= 16 ? StorageNetworkPanelPalette.HeadingText : StorageNetworkPanelPalette.MutedText, 0, 0, top, height);
            var rect = label.rectTransform();
            rect.anchorMin = new Vector2(from, 1); rect.anchorMax = new Vector2(to, 1);
            rect.offsetMin = new Vector2(inset, -top - height); rect.offsetMax = new Vector2(-8, -top);
            return label;
        }

        private static void ConfigureInvestmentMiniCurve(StorageNetworkPriceChart chart, IReadOnlyList<TradingPricePoint> points)
        {
            if (points.Count == 0) { chart.Configure(points, 0, 1); return; }
            decimal low = points.Min(p => Math.Min(p.Buy, p.Sell));
            decimal high = points.Max(p => Math.Max(p.Buy, p.Sell));
            decimal margin = Math.Max(1, (high - low) * .15m);
            chart.Configure(points, Math.Max(0, low - margin), high + margin);
        }

    }
}
