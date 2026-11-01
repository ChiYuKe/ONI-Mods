using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using StorageNetwork.Trading;

internal static class TradingInvitationFailureChecks
{
    private static readonly List<TradingGood> Goods = new List<TradingGood> {
        new TradingGood { Id = "Sandstone", Category = "Mineral", BasePrice = 100 }
    };

    private static TradingMarket Create()
    {
        var market = new TradingMarket { Balance = 1000000, ExitPort = new TradingPort { Q = 8, R = 0 } };
        market.ConfigureFleet(new List<TradingPort> { new TradingPort { WorldId = 1, Q = 0, R = 0 },
            new TradingPort { WorldId = 2, Q = 4, R = 0 } }, 1, 0);
        market.NextFleetDispatch = 999;
        market.MerchantProfiles["visitor:52"] = new TradingMerchantProfile {
            Id = "visitor:52", Name = "Audit", Specialty = "Mineral", HasVisited = true, IdentitySeed = 52
        };
        return market;
    }

    internal static void Verify(Action<bool, string> check)
    {
        var options = new JsonSerializerOptions { IncludeFields = true };
        foreach (bool premium in new[] { false, true })
        {
            var market = Create();
            decimal original = market.Balance;
            check(market.InviteMerchant("visitor:52", 1, 10, Goods, out _, premium), "failure fixture invitation succeeds");
            market = JsonSerializer.Deserialize<TradingMarket>(JsonSerializer.Serialize(market, options), options);
            market.TradePorts[0].Eligible = false;
            market.MerchantPosition = _ => new TradingPort { Q = 2, R = -1 };
            market.Refresh(10.1, Goods);
            var canceled = market.Voyages.Single();
            check(market.Balance == original && market.NextInvitationCycle <= 10.1 && market.LastInvitationNotice != null,
                "failed destination refunds the actual fee and cooldown after loading, premium=" + premium);
            check(canceled.Outbound && !canceled.Invited && canceled.InvitationPaid == 0 &&
                canceled.FromQ == 2 && canceled.FromR == -1 && canceled.WorldId == 1,
                "failed paid voyage returns from its current hex rather than rerouting to another world");
            check(market.MerchantProfiles["visitor:52"].LastDeparture == 10.1,
                "cancellation removes the future planned departure from the ordinary revisit cooldown");
            market = JsonSerializer.Deserialize<TradingMarket>(JsonSerializer.Serialize(market, options), options);
            market.Refresh(10.2, Goods);
            check(market.Balance == original, "refund cannot repeat on refresh or reload");
        }

        var later = Create();
        later.InviteMerchant("visitor:52", 1, 10, Goods, out _);
        // A later invitation's global cooldown must never be released by an older failed voyage.
        later.NextInvitationCycle = 24;
        later.TradePorts.RemoveAt(0);
        later.Refresh(10.1, Goods);
        check(later.Balance == 1000000 && later.NextInvitationCycle == 24,
            "missing destinations refund fees without clearing a newer global cooldown");

        var fulfilled = Create();
        fulfilled.InviteMerchant("visitor:52", 1, 10, Goods, out _, true);
        fulfilled.Refresh(11, Goods);
        decimal afterDock = fulfilled.Balance;
        check(fulfilled.Suppliers.Count == 1 && fulfilled.Voyages.Single().InvitationPaid == 0,
            "successful docking completes the paid invitation exactly once");
        fulfilled.TradePorts[0].Eligible = false;
        fulfilled.Refresh(11.1, Goods);
        check(fulfilled.Balance == afterDock && fulfilled.Suppliers.Count == 1,
            "removing the core after a successful visit does not grant a free refund");

        var expired = Create();
        expired.InviteMerchant("visitor:52", 1, 10, Goods, out _, true);
        expired.Refresh(100, Goods);
        check(expired.Balance == 1000000 && expired.Voyages.Single().Outbound,
            "a time jump past the entire undelivered visit refunds instead of silently charging for no docking");

        var returning = Create();
        var visitor = new TradingSupplier { Id = 52, MerchantId = "visitor:52", Specialty = "Mineral",
            VisitWorldId = 2, Arrival = 0, Departure = 9, BuyLimit = 20000, SellLimit = 20000,
            Bought = 15000, Sold = 20000 };
        returning.Voyages.Add(new TradingVoyage { Visitor = visitor, WorldId = 2, Outbound = true, Start = 9, Arrival = 15 });
        returning.InviteMerchant("visitor:52", 1, 10, Goods, out _, true);
        check(visitor.Departure - visitor.Arrival >= 5 && TradingMarket.RemainingSellBudget(visitor) >= 200000 &&
            visitor.Sold == 20000 && visitor.Bought == 15000,
            "returning premium charters guarantee minimum stay and useful fresh capacity without resetting turnover");
        decimal sellLimit = visitor.SellLimit;
        decimal buyLimit = visitor.BuyLimit;
        TradingMarket.ApplyPremiumInvitationBenefits(visitor, Goods);
        check(visitor.SellLimit == sellLimit && visitor.BuyLimit == buyLimit,
            "premium quota guarantees do not stack on the same visit");

        var highFavor = Create();
        highFavor.MerchantProfiles["visitor:52"].Relationship = new TradingDialogueMemory { Affection = 100 };
        highFavor.InviteMerchant("visitor:52", 1, 10, Goods, out _, true);
        var friendly = highFavor.Voyages.Single().Visitor;
        check(friendly.Departure - friendly.Arrival >= 10, "highest affection guarantees at least ten cycles for a premium visit");

        var displaced = Create();
        for (int i = 0; i < 5; i++) displaced.Voyages.Add(new TradingVoyage {
            Visitor = new TradingSupplier { Id = 100 + i, Specialty = "Mineral", Arrival = 20, Departure = 40 },
            WorldId = 1, Start = 1, Arrival = 20 });
        displaced.MerchantPosition = _ => new TradingPort { Q = 3, R = 0 };
        displaced.InviteMerchant("visitor:52", 1, 10, Goods, out _);
        check(displaced.Voyages.Count == 6 && displaced.Voyages.Count(v => v.Outbound) == 1 &&
            displaced.Voyages.Single(v => v.Outbound).FromQ == 3,
            "replaced launched ships remain visible and return from their actual location");
        var full = Create();
        for (int i = 0; i < 25; i++) full.Voyages.Add(new TradingVoyage {
            Visitor = new TradingSupplier { Id = 100 + i, Specialty = "Mineral", Arrival = 20, Departure = 40 },
            WorldId = 1, Start = 1, Arrival = 20 });
        check(!full.InviteMerchant("visitor:52", 1, 10, Goods, out _) && full.Balance == 1000000 && full.Voyages.Count == 25,
            "full maps cannot erase launched ships or exceed the map cap to accept an invitation");
        full.Voyages[0].Start = 15;
        check(full.InviteMerchant("visitor:52", 1, 10, Goods, out _) && full.Voyages.Count == 25,
            "an unlaunched itinerary can safely release a full map slot for an invitation");
    }
}
