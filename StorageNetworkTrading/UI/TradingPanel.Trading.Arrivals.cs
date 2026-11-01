using System;
using StorageNetwork.Trading;
using UnityEngine;

namespace StorageNetworkTrading.UI
{
    public sealed partial class TradingPanel
    {
        private void RefreshIncomingMerchantCards(StorageNetworkTradingState state, int worldId, double cycle)
        {
            var incoming = state.Market.ExpectedVisitorsAt(StorageNetworkTradingState.TradeWorldId(worldId), cycle);
            for (int slot = 0; slot < supplierLabels.Length; slot++)
            {
                var card = supplierLabels[slot].transform.parent.gameObject;
                bool docked = slot < tradingLocalSuppliers.Count;
                int index = slot - tradingLocalSuppliers.Count;
                bool forecast = !docked && index >= 0 && index < incoming.Count;
                card.SetActive(docked || forecast);
                card.GetComponent<KButton>().isInteractable = docked;
                card.transform.Find("IdentityCard")?.gameObject.SetActive(docked);
                if (docked)
                {
                    supplierLabels[slot].fontSize = 11;
                    supplierLabels[slot].maxVisibleLines = 2;
                    continue;
                }
                supplierTipButtons[slot]?.SetActive(false);
                if (!forecast) continue;
                var voyage = incoming[index];
                supplierPortraits[slot].Bind(voyage.Visitor);
                supplierLabels[slot].fontSize = 11;
                supplierLabels[slot].maxVisibleLines = 3;
                SetStretch(supplierLabels[slot].rectTransform(), 54, 6, 15, 5);
                SetTextIfChanged(supplierLabels[slot], StarMapText("ARRIVAL_CARD", voyage.Visitor.Name,
                    StorageNetworkTradingState.SpecialtyName(voyage.Visitor),
                    TradingText.Argument(Math.Max(0, voyage.Arrival - cycle), "0.0")));
                supplierTimeFills[slot].rectTransform.anchorMax = new Vector2((float)voyage.Progress(cycle), 1);
                supplierTimeFills[slot].color = new Color(.91f, .72f, .35f);
                card.GetComponent<ToolTip>().toolTip = TradingText.Render(StarMapText("ARRIVAL_CARD_HINT",
                    voyage.Visitor.Name, TradingText.Argument(voyage.Arrival + 1, "0.0")));
            }
        }
    }
}
