namespace StorageNetwork.Trading
{
    internal sealed partial class StorageNetworkTradingState
    {
        internal bool InviteMerchant(string merchantId, int worldId, out string message, bool premium = false)
        {
            Refresh(worldId);
            if (tradingInProgress || !worldSpawnComplete)
            { message = TradingMarket.InvitationText("NO_ROUTE"); return false; }
            message = market.InvitationBlockReason(merchantId, TradeWorldId(worldId), Cycle, premium: premium);
            if (message != null) return false;
            // Use the current native hex when chartering a ship that is already in flight.
            var voyage = market.Voyages.Find(v => v.Visitor != null && TradingMarket.MerchantKey(v.Visitor) == merchantId);
            if (premium && voyage != null && nativeMerchantEntities.TryGetValue(voyage.Visitor.Id, out var ship) && ship != null)
            { voyage.FromQ = ship.Location.Q; voyage.FromR = ship.Location.R; }
            bool invited = market.InviteMerchant(merchantId, TradeWorldId(worldId), Cycle, catalog, out message, premium);
            if (!invited) return false;
            lastRefreshTime = -1;
            Refresh(worldId);
            Persist();
            return true;
        }
    }
}
