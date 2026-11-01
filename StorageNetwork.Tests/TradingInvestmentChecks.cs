using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using StorageNetwork.Trading;

internal static class TradingInvestmentChecks
{
    private static readonly TradingGood[] Goods = {
        new TradingGood { Id = "Iron", Name = "Iron", Category = "Metal", BasePrice = 100 },
        new TradingGood { Id = "Gold", Name = "Gold", Category = "Metal", BasePrice = 400 },
        new TradingGood { Id = "Ore", Name = "Ore", Category = "Metal", BasePrice = 10 },
        new TradingGood { Id = "Food", Name = "Food", Category = "Food", BasePrice = 20, ByUnit = true }
    };
    private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { IncludeFields = true };
    private static TradingMarket Create()
    {
        var market = new TradingMarket { Balance = 10000000, NextFleetDispatch = 999 };
        for (int i = 1; i <= 7; i++) market.MerchantProfiles["visitor:" + i] = new TradingMerchantProfile {
            Id = "visitor:" + i, Name = "Merchant " + i, Specialty = "Metal", HasVisited = true,
            IdentitySeed = i, Relationship = new TradingDialogueMemory { Affection = 50 }
        };
        market.WorldInventorySignals[1] = new TradingWorldInventorySignal();
        market.WorldInventorySignals[2] = new TradingWorldInventorySignal();
        return market;
    }
    private static TradingInvestment Quote(TradingMarket market, string merchant = "visitor:1", int plan = 0, double cycle = 10, decimal amount = 10000) =>
        market.BuildInvestmentQuote(merchant, amount, plan, 1, cycle, Goods, out _);
    private static TradingMarket Clone(TradingMarket market) => JsonSerializer.Deserialize<TradingMarket>(JsonSerializer.Serialize(market, Options), Options);
    // Fixtures that assert exact settlement timing or liquidation amounts need the standard route, whatever the signing seed rolled.
    private static void PinNormal(TradingMarket market)
    {
        foreach (var contract in market.Investments.Where(i => !i.Settled))
        {
            if (contract.RouteEvent == "CUSTOMS") contract.Due -= 3;
            contract.RouteEvent = "NORMAL";
            contract.CargoMultiplier = 1m;
        }
    }

    internal static void Verify(Action<bool, string> check)
    {
        var market = Create();
        var quote = Quote(market);
        check(quote != null && quote.Cargo.Count == 3 && quote.Cargo.All(c => c.Quantity > 0 && c.GoodId != "Food"),
            "investment procurement uses the merchant's actual specialty and real catalog goods");
        decimal purchase = quote.Cargo.Sum(c => c.Quantity * c.PurchasePrice);
        check(purchase + quote.Reserve + quote.Freight == quote.Principal && quote.Freight == 800 && purchase <= 8000,
            "investment principal is conserved across purchased cargo, transport insurance and cash reserve");
        check(JsonSerializer.Serialize(quote, Options) == JsonSerializer.Serialize(Quote(market), Options) && market.Balance == 10000000 && market.Investments.Count == 0,
            "viewing or refreshing a quote neither charges money nor rerolls its cargo");
        check(quote.ExpectedReturn > quote.Principal && quote.MinimumReturn == 8000 && quote.MaximumReturn == 11200,
            "cautious contracts disclose an unchanged-market estimate and explicit twenty-percent loss and twelve-percent gain bounds");

        foreach (decimal amount in new[] { -1m, 0m, 10001m })
            check(market.BuildInvestmentQuote("visitor:1", amount, 0, 1, 10, Goods, out _) == null,
                "unsupported investment amount cannot create a contract");
        check(market.BuildInvestmentQuote("visitor:1", 10000, 3, 1, 10, Goods, out _) == null &&
            market.BuildInvestmentQuote("visitor:1", 10000, 0, -1, 10, Goods, out _) == null &&
            market.BuildInvestmentQuote("missing", 10000, 0, 1, 10, Goods, out _) == null,
            "invalid plans, origin worlds and unknown merchants are rejected");
        check(market.BuildInvestmentQuote("visitor:1", 10000, 0, 1, double.NaN, Goods, out _) == null &&
            market.BuildInvestmentQuote("visitor:1", 10000, 0, 1, 10, Array.Empty<TradingGood>(), out _) == null,
            "invalid clock values or missing cargo cannot consume principal");
        market.MerchantProfiles["visitor:1"].Relationship.Affection = 0;
        check(Quote(market, amount: 250000) == null && Quote(market, amount: 100000) != null,
            "low-affection merchants enforce the disclosed single-contract capacity");
        market.MerchantProfiles["visitor:1"].Relationship.Affection = 100;
        check(Quote(market, amount: 500000) != null, "high affection unlocks five-hundred-thousand investment capacity");

        market = Create(); quote = Quote(market);
        check(!market.StartInvestment(quote, 1, 11, Goods, out _) && !market.StartInvestment(quote, 2, 10, Goods, out _) && market.Balance == 10000000,
            "confirmation across a cycle boundary or after switching worlds requires reviewing a new contract");
        market.MerchantProfiles["visitor:1"].Relationship.Affection = 60;
        check(!market.StartInvestment(quote, 1, 10, Goods, out _), "changed merchant terms invalidate the reviewed quote");
        market = Create(); quote = Quote(market);
        market.WorldInventorySignals[1].Factors["Iron"] = .9m;
        check(!market.StartInvestment(quote, 1, 10, Goods, out _) && market.Investments.Count == 0,
            "changed procurement prices cannot silently accept stale investment terms");
        market = Create(); quote = Quote(market); market.Balance = 9999;
        check(!market.StartInvestment(quote, 1, 10, Goods, out _) && market.Balance == 9999 && market.NextInvestmentId == 1,
            "insufficient funds reject a signed quote without consuming cash or contract IDs");

        market = Create(); quote = Quote(market);
        check(market.StartInvestment(quote, 1, 10.2, Goods, out _), "signing accepts the reviewed quote");
        PinNormal(market);
        check(market.Balance == 9990000 &&
            market.Investments.Single().Start == 10.2 && market.Investments.Single().Due == 17.2,
            "signing deducts principal once and starts an exact fractional-cycle investment term");
        check(!market.StartInvestment(quote, 1, 10.2, Goods, out _) && market.Balance == 9990000 && market.Investments.Count == 1,
            "double-clicking the confirmation cannot charge twice or fund the same merchant twice");
        for (int i = 2; i <= 6; i++)
            check(market.StartInvestment(Quote(market, "visitor:" + i), 1, 10.2, Goods, out _), "different merchants can accept independent investments");
        check(Quote(market, "visitor:7") == null && market.Investments.Count == 6,
            "the colony-wide limit prevents more than six concurrent investments");
        PinNormal(market);
        decimal escrowed = market.Balance;
        market.RefreshInvestments(17.2, Goods);
        check(market.Investments.All(i => i.Settled) && market.Balance == escrowed + market.Investments.Sum(i => i.Returned),
            "six contracts maturing together each credit their own payout exactly once");
        decimal simultaneousBalance = market.Balance;
        market.RefreshInvestments(18, Goods);
        check(market.Balance == simultaneousBalance, "a batch settlement cannot be repeated on the next simulation update");

        market = Create(); market.StartInvestment(Quote(market), 1, 10.2, Goods, out _);
        PinNormal(market);
        var restored = Clone(market);
        check(restored.Investments[0].EventRoll == market.Investments[0].EventRoll &&
            restored.Investments[0].CargoMultiplier == market.Investments[0].CargoMultiplier &&
            restored.Investments[0].RouteEvent == market.Investments[0].RouteEvent &&
            restored.Investments[0].TollPaid == 0 && restored.Investments[0].BonusRevenue == 0 && restored.Investments[0].RouteReported == market.Investments[0].RouteReported,
            "saving retains the committed route event, risk outcome and report flag");
        market.RefreshInvestments(17.19, Goods);
        check(market.Balance == 9990000 && !market.Investments[0].Settled,
            "principal cannot unlock early by rounding a fractional maturity down");
        market.RefreshInvestments(17.2, Goods); restored.RefreshInvestments(17.2, Goods);
        check(market.Investments[0].Returned == restored.Investments[0].Returned && market.Balance == restored.Balance,
            "reloading before maturity cannot reroll the actual investment payout");
        decimal once = market.Balance;
        restored = Clone(market); restored.RefreshInvestments(100, Goods); market.RefreshInvestments(17.3, Goods);
        check(restored.Balance == once && market.Balance == once && market.Investments[0].Settled,
            "settled investments cannot pay twice after repeated updates, time jumps or reloads");
        check(Quote(market, cycle: 24.19) == null && Quote(market, cycle: 24.2) != null,
            "each merchant's investment cooldown lasts seven full cycles after actual settlement");
        var paid = market.Investments[0];
        decimal ledger = paid.CargoRevenue + paid.BonusRevenue - paid.TollPaid + paid.Reserve - paid.MerchantShare + paid.InsurancePaid - paid.CapWithheld;
        check(Math.Round(ledger, 2) == paid.Returned && paid.SettledCycle == 17.2,
            "the detailed settlement ledger reconciles to the exact credited return, including salvage and ransom lines");

        foreach (var (roll, name, multiplier) in new[] {
            (9, "DAMAGE", .85m), (17, "PIRATES", 1m), (25, "SLUMP", .90m), (35, "DELAY", .96m), (43, "CUSTOMS", 1m),
            (81, "NORMAL", 1m), (82, "SALVAGE", 1m), (90, "TAILWIND", 1.05m), (96, "BOOM", 1.15m) })
        {
            var probe = new TradingInvestment { Plan = 0, Due = 17 };
            TradingMarket.ApplyRouteEvent(probe, roll);
            check(probe.RouteEvent == name && probe.CargoMultiplier == multiplier && probe.EventRoll == roll &&
                (name == "CUSTOMS" ? probe.Due == 20 : probe.Due == 17),
                "route roll " + roll + " lands in the " + name + " band with its committed effect");
        }
        var planProbe = new TradingInvestment { Plan = 2, Due = 31 };
        TradingMarket.ApplyRouteEvent(planProbe, 34);
        check(planProbe.RouteEvent == "DAMAGE" && planProbe.CargoMultiplier == .45m, "venturesome storms keep their heavy cargo loss");
        TradingMarket.ApplyRouteEvent(planProbe, 35);
        check(planProbe.RouteEvent == "PIRATES", "the venturesome danger threshold feeds the pirate band right after storms");

        var pirateRun = Create(); pirateRun.StartInvestment(Quote(pirateRun), 1, 10, Goods, out _);
        var pirateContract = pirateRun.Investments[0];
        pirateContract.RouteEvent = "PIRATES";
        pirateRun.RefreshInvestments(17.2, Goods);
        decimal pirateLedger = pirateContract.CargoRevenue + pirateContract.BonusRevenue - pirateContract.TollPaid + pirateContract.Reserve -
            pirateContract.MerchantShare + pirateContract.InsurancePaid - pirateContract.CapWithheld;
        check(pirateContract.TollPaid == Math.Round(pirateContract.CargoRevenue * TradingMarket.PirateTollRate, 2) && pirateContract.BonusRevenue == 0 &&
            Math.Round(pirateLedger, 2) == pirateContract.Returned,
            "pirate ransoms take a tenth of cargo proceeds and reconcile inside the settlement ledger");
        var salvageRun = Create(); salvageRun.StartInvestment(Quote(salvageRun), 1, 10, Goods, out _);
        var salvageContract = salvageRun.Investments[0];
        salvageContract.RouteEvent = "SALVAGE";
        salvageRun.RefreshInvestments(17.2, Goods);
        check(salvageContract.BonusRevenue == salvageContract.Principal * TradingMarket.SalvageBonusRate && salvageContract.TollPaid == 0 &&
            salvageRun.Balance == 10000000 - 10000 + salvageContract.Returned,
            "salvaged wreckage pays a fixed eight-percent-of-principal windfall straight into the credited return");

        var reportRun = Create(); reportRun.StartInvestment(Quote(reportRun), 1, 10, Goods, out _);
        var reporting = reportRun.Investments[0];
        reportRun.RefreshInvestments(13.4, Goods);
        check(reportRun.GroupChat.Messages.Count == 0 && !reporting.RouteReported,
            "the caravan stays silent until the route report passes the halfway mark");
        reportRun.RefreshInvestments(13.6, Goods);
        var bulletin = reportRun.GroupChat.Messages.SingleOrDefault();
        check(reporting.RouteReported && bulletin != null && bulletin.SupplierId == TradingMarket.MerchantMessageSender &&
            bulletin.Name == "Merchant 1" && !bulletin.Player && bulletin.Cycle == 13.6 &&
            bulletin.Text == TradingMarket.InvestmentText("EVENT_" + reporting.RouteEvent),
            "halfway through the voyage the merchant posts exactly one route report in the caravan chat");
        reportRun.RefreshInvestments(14, Goods); reportRun.RefreshInvestments(100, Goods);
        check(reportRun.GroupChat.Messages.Count == 1 && reporting.Settled,
            "repeat refreshes and settlement never repost the route report");

        for (int plan = 0; plan < 3; plan++)
        {
            foreach (decimal factor in new[] { .001m, 10m })
            {
                var stress = Create(); stress.StartInvestment(Quote(stress, plan: plan), 1, 10, Goods, out _);
                PinNormal(stress);
                foreach (var good in Goods) stress.WorldInventorySignals[1].Factors[good.Id] = factor;
                stress.RefreshInvestments(10 + TradingMarket.InvestmentDuration(plan), Goods);
                var contract = stress.Investments[0];
                check(contract.Returned >= contract.MinimumReturn && contract.Returned <= contract.MaximumReturn &&
                    (factor < 1 ? contract.InsurancePaid > 0 : contract.CapWithheld > 0),
                    "actual market shocks respect the disclosed insured loss floor and profit cap for plan " + plan);
            }
        }
        var selectedWorld = Create(); selectedWorld.StartInvestment(Quote(selectedWorld), 1, 10, Goods, out _);
        PinNormal(selectedWorld);
        var otherWorld = Clone(selectedWorld);
        foreach (var good in Goods) otherWorld.WorldInventorySignals[2].Factors[good.Id] = 10;
        otherWorld.SelectInventoryWorld(2);
        selectedWorld.RefreshInvestments(17, Goods); otherWorld.RefreshInvestments(17, Goods);
        check(selectedWorld.Investments[0].Returned == otherWorld.Investments[0].Returned,
            "changing the active world cannot change prices for a contract tied to its original world");
        var removedGoods = Create(); removedGoods.StartInvestment(Quote(removedGoods), 1, 10, Goods, out _);
        PinNormal(removedGoods);
        removedGoods.RefreshInvestments(17, Array.Empty<TradingGood>());
        check(removedGoods.Investments[0].Returned == 9200 && removedGoods.Investments[0].MerchantShare == 0,
            "removed mod goods are liquidated at saved purchase cost instead of crashing or inventing trading profit");
        var skipped = Create(); skipped.StartInvestment(Quote(skipped), 1, 10, Goods, out _);
        skipped.RefreshInvestments(100, Goods);
        check(skipped.Investments[0].SettledCycle == 100 && skipped.InvestmentCooldowns["visitor:1"] == 107,
            "time jumps use actual settlement time rather than backdating quotes or post-settlement cooldown");
        var history = Create();
        for (int i = 0; i < 40; i++)
        {
            double start = i * 14;
            check(history.StartInvestment(Quote(history, cycle: start), 1, start, Goods, out _), "successive contract starts after its cooldown");
            PinNormal(history);
            history.RefreshInvestments(start + 7, Goods);
        }
        check(history.Investments.Count == 32 && history.Investments.Min(c => c.Id) == 9 && history.NextInvestmentId == 41,
            "bounded settlement history keeps the latest contracts without resetting sequence numbers");
        check(Clone(history).InvestmentCooldowns["visitor:1"] == 560,
            "merchant investment cooldowns survive pruning old contract history and saving");
        check(history.StartInvestment(Quote(history, cycle: 560), 1, 560, Goods, out _), "active contract can coexist with a full settlement archive");
        history.RefreshInvestments(561, Goods);
        check(history.Investments.Count == 33 && history.Investments.Count(i => !i.Settled) == 1,
            "bounded history pruning never removes active escrowed contracts");

        var chartMarket = Create();
        var preview = Quote(chartMarket, cycle: 10.25);
        chartMarket.StartInvestment(preview, 1, 10.25, Goods, out _);
        PinNormal(chartMarket);
        var chartContract = chartMarket.Investments.Single();
        check(chartContract.Valuations.Count == 1 && chartContract.Valuations[0].Cycle == 10 &&
            chartContract.Valuations[0].Buy == chartContract.ExpectedReturn && chartContract.Valuations[0].Sell == chartContract.Principal,
            "funding starts an observed valuation series with a separate principal baseline");
        decimal lockedBalance = chartMarket.Balance;
        string originalPoint = JsonSerializer.Serialize(chartContract.Valuations[0], Options);
        chartMarket.RefreshInvestments(10.9, Goods);
        chartMarket.RefreshInvestments(11.1, Goods);
        check(chartContract.Valuations.Count == 2 && chartMarket.Balance == lockedBalance &&
            JsonSerializer.Serialize(chartContract.Valuations[0], Options) == originalPoint,
            "valuation updates observe each cycle once without paying out or rewriting earlier observations");
        chartMarket = Clone(chartMarket); chartContract = chartMarket.Investments.Single();
        chartMarket.RefreshInvestments(16, Goods);
        check(chartContract.Valuations.Select(p => p.Cycle).SequenceEqual(new[] { 10, 11, 16 }),
            "valuation history survives loading and leaves skipped periods empty");
        chartContract.CargoMultiplier = .45m;
        check(chartMarket.EstimateInvestmentValue(chartContract, 13.5, Goods) > chartMarket.EstimateInvestmentValue(chartContract, 13.9, Goods),
            "valuation before the route report cannot reveal a hidden future damage event");
        var leakRun = Create(); leakRun.StartInvestment(Quote(leakRun), 1, 10, Goods, out _);
        var leakContract = leakRun.Investments[0];
        var twinRun = Clone(leakRun); var twin = twinRun.Investments[0];
        twin.RouteEvent = "NORMAL"; twin.CargoMultiplier = 1m;
        leakContract.RouteEvent = "SALVAGE"; leakContract.CargoMultiplier = 1m;
        check(leakRun.EstimateInvestmentValue(leakContract, 13.4, Goods) == twinRun.EstimateInvestmentValue(twin, 13.4, Goods) &&
            leakRun.EstimateInvestmentValue(leakContract, 13.6, Goods) > twinRun.EstimateInvestmentValue(twin, 13.6, Goods),
            "salvage windfalls stay hidden from valuations until the route report passes the halfway mark");
        leakContract.RouteEvent = "PIRATES";
        check(leakRun.EstimateInvestmentValue(leakContract, 13.4, Goods) == twinRun.EstimateInvestmentValue(twin, 13.4, Goods) &&
            leakRun.EstimateInvestmentValue(leakContract, 13.6, Goods) < twinRun.EstimateInvestmentValue(twin, 13.6, Goods),
            "pirate ransoms stay hidden from valuations until the route report passes the halfway mark");
        chartMarket.RefreshInvestments(17.25, Goods);
        check(chartContract.Valuations.Last().Buy == chartContract.Returned && chartContract.Valuations.Last().Cycle == 17,
            "final valuation records the actual credited settlement, not the preliminary estimate");
        int completedPoints = chartContract.Valuations.Count;
        chartMarket.RefreshInvestments(100, Goods);
        check(chartContract.Valuations.Count == completedPoints, "settled investments stop generating valuation samples");
        chartContract.Valuations.Clear(); chartMarket.RefreshInvestments(100, Goods);
        check(chartContract.Valuations.Count == 1 && chartContract.Valuations[0].Cycle == 17 && chartContract.Valuations[0].Buy == chartContract.Returned,
            "legacy completed contracts recover only their known settlement point without backfilling a profit curve");
        var legacyActive = Create(); legacyActive.StartInvestment(Quote(legacyActive), 1, 10, Goods, out _);
        legacyActive.Investments[0].Valuations.Clear(); legacyActive.RefreshInvestments(12, Goods);
        check(legacyActive.Investments[0].Valuations.Count == 1 && legacyActive.Investments[0].Valuations[0].Cycle == 12,
            "legacy active contracts begin observing now instead of manufacturing past valuations");
        var indexMarket = Create(); var basket = Quote(indexMarket);
        foreach (var cargo in basket.Cargo)
            indexMarket.WorldInventorySignals[1].History[cargo.GoodId] = new List<TradingPricePoint> {
                new TradingPricePoint { Cycle = 8, Buy = cargo.PurchasePrice * .9m },
                new TradingPricePoint { Cycle = 10, Buy = cargo.PurchasePrice * .95m }
            };
        indexMarket.WorldInventorySignals[1].History[basket.Cargo[0].GoodId].Add(new TradingPricePoint { Cycle = 9, Buy = 1 });
        var indexHistory = indexMarket.InvestmentCargoHistory(basket, 10.5);
        check(indexHistory.Select(p => p.Cycle).SequenceEqual(new[] { 8, 10 }) && indexHistory[0].Buy == 90 && indexHistory[1].Buy == 100,
            "cargo index combines actual common quote dates, normalizes the reviewed purchase basket to 100 and skips missing components");
        check(indexMarket.Balance == 10000000 && indexMarket.Investments.Count == 0,
            "reading an investment chart cannot place an order or change account funds");
        basket.Id = 1; basket.Settled = true; basket.SettledCycle = 8;
        check(indexMarket.InvestmentCargoHistory(basket, 20).All(p => p.Cycle <= 8),
            "completed investment cargo charts cannot append market observations after settlement");
    }
}
