using System;
using System.Collections.Generic;
using System.Linq;

namespace StorageNetwork.Trading
{
    internal sealed class TradingInvestmentCargo
    {
        public string GoodId, Name;
        public bool ByUnit;
        public decimal Quantity, PurchasePrice, SalePrice;
    }

    internal sealed class TradingInvestment
    {
        public int Id, Plan, WorldId, EventRoll;
        public string MerchantId, MerchantName, Specialty;
        public decimal Principal, Freight, Reserve, Markup, ExpectedReturn, MinimumReturn, MaximumReturn;
        public double Start, Due, SettledCycle;
        public decimal CargoRevenue, MerchantShare, InsurancePaid, CapWithheld, Returned;
        public string RouteEvent;
        public decimal CargoMultiplier, TollPaid, BonusRevenue;
        public bool Settled, RouteReported;
        public List<TradingInvestmentCargo> Cargo = new List<TradingInvestmentCargo>();
        public List<TradingPricePoint> Valuations = new List<TradingPricePoint>();
    }

    internal sealed partial class TradingMarket
    {
        public List<TradingInvestment> Investments = new List<TradingInvestment>();
        public Dictionary<string, double> InvestmentCooldowns = new Dictionary<string, double>();
        public int NextInvestmentId = 1, InvestmentVersion;
        public int InvestmentValuationVersion;
        public string LastInvestmentNotice;
        internal const int MaximumActiveInvestments = 6;
        // Sender marker for caravan-chat route reports posted by an invested merchant instead of a present supplier.
        internal const int MerchantMessageSender = -2;
        internal static readonly decimal[] InvestmentAmounts = { 10000, 50000, 100000, 250000, 500000 };
        private static readonly int[] InvestmentDurations = { 7, 14, 21 };
        private static readonly decimal[] InvestmentLossLimits = { .20m, .35m, .50m };
        private static readonly decimal[] InvestmentGainLimits = { .12m, .25m, .45m };
        private static readonly decimal[] InvestmentMarkups = { .20m, .32m, .48m };
        internal const decimal PirateTollRate = .10m;
        internal const decimal SalvageBonusRate = .08m;

        internal static string InvestmentText(string key, params string[] args) =>
            TradingText.Ref("STRINGS.UI.STORAGENETWORK_TRADING.INVEST_" + key, args);
        internal static string InvestmentPlanName(int plan) => InvestmentText("PLAN_" + plan);
        internal static int InvestmentDuration(int plan) => InvestmentDurations[Math.Max(0, Math.Min(2, plan))];
        internal static decimal InvestmentLossLimit(int plan) => InvestmentLossLimits[Math.Max(0, Math.Min(2, plan))];
        internal static decimal InvestmentGainLimit(int plan) => InvestmentGainLimits[Math.Max(0, Math.Min(2, plan))];
        internal static decimal InvestmentMaximum(TradingMerchantProfile profile) =>
            100000m + TradingRelationships.Favor(InvitationIdentity(profile)) * 4000m;

        internal string InvestmentBlockReason(string merchantId, decimal amount, int plan, int worldId, double cycle)
        {
            if (double.IsNaN(cycle) || double.IsInfinity(cycle) || cycle < 0 || worldId < 0 || plan < 0 || plan > 2 || !InvestmentAmounts.Contains(amount))
                return InvestmentText("INVALID");
            if (MerchantProfiles == null || !MerchantProfiles.TryGetValue(merchantId ?? "", out var profile) || profile.HasVisited == false)
                return InvestmentText("UNKNOWN");
            if (Investments?.Any(i => !i.Settled && i.MerchantId == merchantId) == true) return InvestmentText("MERCHANT_BUSY");
            if ((Investments?.Count(i => !i.Settled) ?? 0) >= MaximumActiveInvestments) return InvestmentText("FULL", TradingText.Argument(MaximumActiveInvestments));
            if (InvestmentCooldowns != null && InvestmentCooldowns.TryGetValue(merchantId, out double next) && cycle < next)
                return InvestmentText("COOLDOWN", TradingText.Argument(next - cycle, "0.0"));
            if (amount > InvestmentMaximum(profile)) return InvestmentText("LIMIT", TradingText.Argument(InvestmentMaximum(profile), "N0"));
            if (Balance < amount) return InvestmentText("NO_MONEY");
            return null;
        }

        private decimal InvestmentReferencePrice(TradingGood good, int worldId, double cycle)
        {
            var neutral = new TradingSupplier { Id = 0, Pressure = Pressure,
                InventoryFactors = WorldInventorySignals != null && WorldInventorySignals.TryGetValue(worldId, out var signal) ? signal.Factors : null };
            return Math.Max(.01m, Math.Round(Price(neutral, good, cycle, true) / (.90m * 1.07m), 2));
        }

        internal TradingInvestment BuildInvestmentQuote(string merchantId, decimal amount, int plan, int worldId,
            double cycle, IReadOnlyList<TradingGood> catalog, out string reason)
        {
            reason = InvestmentBlockReason(merchantId, amount, plan, worldId, cycle);
            if (reason != null) return null;
            var profile = MerchantProfiles[merchantId];
            var identity = InvitationIdentity(profile);
            var choices = catalog.Where(g => TradesCategory(identity, g.Category) && g.BasePrice > 0)
                .OrderBy(g => g.Id, StringComparer.Ordinal).ToList();
            if (choices.Count == 0) { reason = InvestmentText("NO_CARGO"); return null; }
            // Stable within a cycle: opening or refreshing a quote cannot reroll its cargo.
            uint seed = 2166136261;
            foreach (char c in merchantId) seed = unchecked((seed ^ c) * 16777619);
            var random = new Random(unchecked((int)seed ^ (int)Math.Floor(cycle) * 7919 ^ plan * 65537));
            choices = choices.OrderBy(_ => random.Next()).Take(3).ToList();
            var quote = new TradingInvestment { MerchantId = merchantId, MerchantName = profile.Name, Specialty = profile.Specialty,
                Plan = plan, WorldId = worldId, Principal = amount, Start = cycle, Due = cycle + InvestmentDurations[plan],
                Freight = Math.Round(amount * .08m, 2), Markup = InvestmentMarkups[plan] + TradingRelationships.Favor(identity) * .0004m,
                MinimumReturn = amount * (1 - InvestmentLossLimits[plan]), MaximumReturn = amount * (1 + InvestmentGainLimits[plan]) };
            decimal budget = amount * .8m / choices.Count;
            foreach (var good in choices)
            {
                decimal price = InvestmentReferencePrice(good, worldId, cycle);
                decimal quantity = good.ByUnit ? Math.Floor(budget / price) : Math.Floor(budget / price * 1000m) / 1000m;
                if (quantity <= 0) continue;
                quote.Cargo.Add(new TradingInvestmentCargo { GoodId = good.Id, Name = good.Name, ByUnit = good.ByUnit,
                    Quantity = quantity, PurchasePrice = price });
            }
            if (quote.Cargo.Count == 0) { reason = InvestmentText("NO_CARGO"); return null; }
            decimal purchaseCost = quote.Cargo.Sum(c => c.Quantity * c.PurchasePrice);
            quote.Reserve = amount - quote.Freight - purchaseCost;
            quote.ExpectedReturn = InvestmentReturn(quote, purchaseCost * (1 + quote.Markup), out _, out _, out _);
            return quote;
        }

        internal bool StartInvestment(TradingInvestment quote, int worldId, double cycle, IReadOnlyList<TradingGood> catalog, out string message)
        {
            message = InvestmentText("STALE");
            if (quote == null || quote.WorldId != worldId || Math.Floor(cycle) != Math.Floor(quote.Start) || quote.Id != 0) return false;
            var current = BuildInvestmentQuote(quote.MerchantId, quote.Principal, quote.Plan, worldId, cycle, catalog, out string reason);
            if (current == null) { message = reason; return false; }
            if (current.Markup != quote.Markup || current.Reserve != quote.Reserve || current.Freight != quote.Freight ||
                current.MinimumReturn != quote.MinimumReturn || current.MaximumReturn != quote.MaximumReturn ||
                current.Cargo.Count != quote.Cargo.Count || current.Cargo.Where((c, index) =>
                    c.GoodId != quote.Cargo[index].GoodId || c.Quantity != quote.Cargo[index].Quantity || c.PurchasePrice != quote.Cargo[index].PurchasePrice).Any()) return false;
            Investments = Investments ?? new List<TradingInvestment>();
            InvestmentCooldowns = InvestmentCooldowns ?? new Dictionary<string, double>();
            current.Id = NextInvestmentId++;
            // Save the event once on signing. Reloading does not change the expedition's fate.
            uint seed = (uint)current.Id;
            foreach (char c in current.MerchantId) seed = unchecked(seed * 31 + c);
            ApplyRouteEvent(current, new Random(unchecked((int)seed ^ (int)Math.Floor(cycle) * 104729 ^ current.Plan * 7919)).Next(100));
            Balance -= current.Principal;
            Investments.Add(current);
            RecordInvestmentValuation(current, cycle, current.ExpectedReturn);
            InvestmentVersion++;
            message = InvestmentText("SIGNED", current.MerchantName, TradingText.Argument(current.Principal, "N0"), TradingText.Argument(current.Due + 1, "0.0"));
            return true;
        }

        // Pure band table so tests can drive every route event without relying on the signing seed.
        internal static void ApplyRouteEvent(TradingInvestment contract, int roll)
        {
            int danger = contract.Plan == 0 ? 10 : contract.Plan == 1 ? 20 : 35;
            contract.EventRoll = roll;
            contract.RouteEvent = roll < danger ? "DAMAGE" : roll < danger + 8 ? "PIRATES" : roll < danger + 16 ? "SLUMP" :
                roll < danger + 26 ? "DELAY" : roll < danger + 34 ? "CUSTOMS" : roll >= 96 ? "BOOM" :
                roll >= 90 ? "TAILWIND" : roll >= 82 ? "SALVAGE" : "NORMAL";
            contract.CargoMultiplier = contract.RouteEvent == "DAMAGE" ? (contract.Plan == 0 ? .85m : contract.Plan == 1 ? .70m : .45m) :
                contract.RouteEvent == "SLUMP" ? .90m : contract.RouteEvent == "DELAY" ? .96m :
                contract.RouteEvent == "TAILWIND" ? 1.05m : contract.RouteEvent == "BOOM" ? 1.15m : 1m;
            if (contract.RouteEvent == "CUSTOMS") contract.Due += 3;
        }

        private static decimal InvestmentReturn(TradingInvestment contract, decimal revenue, out decimal share, out decimal insurance, out decimal withheld)
        {
            decimal gross = revenue + contract.Reserve;
            share = Math.Round(Math.Max(0, gross - contract.Principal) * .30m, 2);
            decimal raw = gross - share;
            insurance = Math.Max(0, contract.MinimumReturn - raw);
            withheld = Math.Max(0, raw - contract.MaximumReturn);
            return Math.Round(Math.Max(contract.MinimumReturn, Math.Min(contract.MaximumReturn, raw)), 2);
        }

        private bool RecordInvestmentValuation(TradingInvestment contract, double cycle, decimal value, bool final = false)
        {
            contract.Valuations = contract.Valuations ?? new List<TradingPricePoint>();
            int day = (int)Math.Floor(cycle);
            var last = contract.Valuations.LastOrDefault();
            if (!final && last != null && last.Cycle >= day) return false;
            var point = new TradingPricePoint { Cycle = day, Buy = value, Sell = contract.Principal };
            if (last != null && last.Cycle == day) contract.Valuations[contract.Valuations.Count - 1] = point;
            else contract.Valuations.Add(point);
            if (contract.Valuations.Count > 64) contract.Valuations.RemoveRange(0, contract.Valuations.Count - 64);
            InvestmentValuationVersion++;
            return true;
        }

        internal decimal EstimateInvestmentValue(TradingInvestment contract, double cycle, IReadOnlyList<TradingGood> catalog)
        {
            if (contract.Settled) return contract.Returned;
            bool reported = cycle >= contract.Start + (contract.Due - contract.Start) * .5;
            decimal multiplier = reported ? contract.CargoMultiplier : 1m;
            decimal revenue = 0;
            foreach (var cargo in contract.Cargo)
            {
                var good = catalog.FirstOrDefault(g => g.Id == cargo.GoodId);
                decimal price = good == null ? cargo.PurchasePrice : InvestmentReferencePrice(good, contract.WorldId, cycle) * (1 + contract.Markup) * multiplier;
                revenue += cargo.Quantity * price;
            }
            if (reported)
            {
                // Mirror the settlement surcharges only after the route report is public, never before.
                if (contract.RouteEvent == "SALVAGE") revenue += Math.Round(contract.Principal * SalvageBonusRate, 2);
                if (contract.RouteEvent == "PIRATES") revenue -= Math.Round(revenue * PirateTollRate, 2);
            }
            return InvestmentReturn(contract, Math.Round(revenue, 2), out _, out _, out _);
        }

        internal List<TradingPricePoint> InvestmentCargoHistory(TradingInvestment contract, double cycle)
        {
            var source = WorldInventorySignals != null && WorldInventorySignals.TryGetValue(contract.WorldId, out var signal) ? signal.History :
                inventoryWorld < 0 || inventoryWorld == contract.WorldId ? History : new Dictionary<string, List<TradingPricePoint>>();
            var result = new List<TradingPricePoint>();
            decimal basis = contract.Cargo.Sum(c => c.Quantity * c.PurchasePrice);
            if (basis <= 0 || contract.Cargo.Count == 0) return result;
            double through = contract.Settled ? Math.Min(cycle, contract.SettledCycle) : cycle;
            var cycles = contract.Cargo.Select(c => source.TryGetValue(c.GoodId, out var records)
                ? records.Where(p => p.Cycle <= Math.Floor(through)).Select(p => p.Cycle).ToList() : new List<int>()).ToList();
            foreach (int day in cycles[0].Where(d => cycles.All(days => days.Contains(d))).Distinct().OrderBy(d => d).TakeLast(30))
            {
                decimal value = contract.Cargo.Sum(c => c.Quantity * source[c.GoodId].Last(p => p.Cycle == day).Buy);
                result.Add(new TradingPricePoint { Cycle = day, Buy = Math.Round(value / basis * 100m, 2), Sell = 100 });
            }
            // The procurement quote itself is a real observation, even with no older price history.
            int purchaseDay = (int)Math.Floor(contract.Start);
            if (contract.Id == 0 && purchaseDay <= Math.Floor(cycle))
            {
                result.RemoveAll(p => p.Cycle == purchaseDay);
                result.Add(new TradingPricePoint { Cycle = purchaseDay, Buy = 100, Sell = 100 });
                result = result.OrderBy(p => p.Cycle).TakeLast(30).ToList();
            }
            return result;
        }

        internal bool RefreshInvestments(double cycle, IReadOnlyList<TradingGood> catalog)
        {
            if (double.IsNaN(cycle) || double.IsInfinity(cycle)) return false;
            Investments = Investments ?? new List<TradingInvestment>();
            InvestmentCooldowns = InvestmentCooldowns ?? new Dictionary<string, double>();
            bool changed = false;
            foreach (var contract in Investments)
            {
                if (contract.Settled)
                {
                    if (contract.Valuations == null || contract.Valuations.Count == 0)
                        changed |= RecordInvestmentValuation(contract, contract.SettledCycle, contract.Returned, true);
                }
                else
                {
                    if (!contract.RouteReported && cycle >= contract.Start + (contract.Due - contract.Start) * .5)
                    {
                        // The route report becomes public at the halfway mark, once, and lands in the caravan chat.
                        contract.RouteReported = true;
                        if (MerchantProfiles != null && MerchantProfiles.TryGetValue(contract.MerchantId, out var reporter))
                            GroupChat.Add(new TradingGroupMessage { SupplierId = MerchantMessageSender, Name = reporter.Name, Specialty = reporter.Specialty,
                                Appearance = reporter.Appearance, Text = InvestmentText("EVENT_" + contract.RouteEvent), Cycle = cycle });
                        GroupChat.Version++;
                        changed = true;
                    }
                    if (cycle < contract.Due && (contract.Valuations == null || contract.Valuations.Count == 0 || contract.Valuations.Last().Cycle < Math.Floor(cycle)))
                        changed |= RecordInvestmentValuation(contract, cycle, EstimateInvestmentValue(contract, cycle, catalog));
                }
            }
            foreach (var contract in Investments.Where(i => !i.Settled && cycle >= i.Due))
            {
                decimal revenue = 0;
                foreach (var cargo in contract.Cargo)
                {
                    var good = catalog.FirstOrDefault(g => g.Id == cargo.GoodId);
                    // A removed mod item is liquidated at its saved cost rather than causing a missing-item crash.
                    decimal price = good == null ? cargo.PurchasePrice : InvestmentReferencePrice(good, contract.WorldId, cycle);
                    cargo.SalePrice = good == null ? cargo.PurchasePrice : Math.Round(price * (1 + contract.Markup) * contract.CargoMultiplier, 4);
                    revenue += cargo.Quantity * cargo.SalePrice;
                }
                contract.CargoRevenue = Math.Round(revenue, 2);
                contract.TollPaid = contract.RouteEvent == "PIRATES" ? Math.Round(contract.CargoRevenue * PirateTollRate, 2) : 0;
                contract.BonusRevenue = contract.RouteEvent == "SALVAGE" ? Math.Round(contract.Principal * SalvageBonusRate, 2) : 0;
                contract.Returned = InvestmentReturn(contract, contract.CargoRevenue + contract.BonusRevenue - contract.TollPaid, out contract.MerchantShare, out contract.InsurancePaid, out contract.CapWithheld);
                contract.Settled = true;
                contract.SettledCycle = cycle;
                RecordInvestmentValuation(contract, cycle, contract.Returned, true);
                Balance += contract.Returned;
                InvestmentCooldowns[contract.MerchantId] = cycle + 7;
                InvestmentVersion++;
                LastInvestmentNotice = InvestmentText("PAID", contract.MerchantName, TradingText.Argument(contract.Returned, "N2"),
                    TradingText.Argument(contract.Returned - contract.Principal, "+0.00;-0.00;0.00"));
                changed = true;
            }
            var history = Investments.Where(i => i.Settled).OrderByDescending(i => i.Id).Skip(32).ToList();
            foreach (var old in history) Investments.Remove(old);
            return changed || history.Count > 0;
        }
    }
}
