namespace StorageNetwork.Trading
{
    internal sealed partial class StorageNetworkTradingState
    {
        internal bool StartInvestment(TradingInvestment quote, int worldId, out string message)
        {
            Refresh(worldId);
            if (tradingInProgress || !worldSpawnComplete)
            { message = TradingMarket.InvestmentText("UNAVAILABLE"); return false; }
            bool started = market.StartInvestment(quote, TradeWorldId(worldId), Cycle, catalog, out message);
            if (started) Persist();
            return started;
        }
    }
}
