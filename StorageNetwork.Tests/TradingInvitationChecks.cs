using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using StorageNetwork.Trading;

internal static class TradingInvitationChecks
{
    internal static void Verify(Action<bool, string> check)
    {
        var goods = new List<TradingGood> { new TradingGood { Id = "Sandstone", Category = "Mineral", BasePrice = 1 } };
        var market = new TradingMarket { Balance = 20000, NextId = 100, ExitPort = new TradingPort { Q = 8, R = -3 } };
        market.ConfigureFleet(new List<TradingPort> { new TradingPort { WorldId = 1, Q = 0, R = 0 } }, 1, 0);
        market.NextFleetDispatch = 999;
        var profile = new TradingMerchantProfile { Id = "visitor:70", Name = "Known", Specialty = "Mineral", IdentitySeed = 70,
            HasVisited = true, Relationship = new TradingDialogueMemory { Affection = 50 } };
        market.MerchantProfiles[profile.Id] = profile;
        check(TradingMarket.InvitationCost(profile) == 6000, "invitation costs decrease with persistent affection");
        profile.Relationship.Affection = 1000;
        check(TradingMarket.InvitationCost(profile) == 2000, "invitation price clamps affection to its supported range");
        profile.Relationship.Affection = 50;
        profile.HasVisited = false;
        check(!market.InviteMerchant(profile.Id, 1, 0.25, goods, out _) && market.Balance == 20000 && market.NextId == 100,
            "a planned merchant who has never visited cannot be invited or charge money");
        profile.HasVisited = true;
        market.Balance = 5000;
        check(!market.InviteMerchant(profile.Id, 1, 0.25, goods, out _) && market.NextInvitationCycle == 0,
            "insufficient funds do not consume invitation cooldown");
        market.Balance = 20000;
        for (int i = 0; i < 5; i++) market.Voyages.Add(new TradingVoyage {
            Visitor = new TradingSupplier { Id = i + 1, Specialty = "Mineral", Arrival = 10, Departure = 20 },
            WorldId = 1, Start = 5, Arrival = 10 });
        check(market.InviteMerchant(profile.Id, 1, 0.25, goods, out _), "known merchant can be invited");
        var invited = market.Voyages.Single(v => v.Invited);
        check(market.Voyages.Count == 5 && market.Balance == 14000 && market.NextInvitationCycle == 7.25,
            "invitation replaces one random competing incoming visit and charges once with a fractional seven-cycle cooldown");
        check(invited.FromQ == 8 && invited.FromR == -3 && invited.Start == 0.25 && invited.Arrival == 1.25 &&
            invited.Visitor.IdentitySeed == 70 && invited.Visitor.Relationship.Affection == 50,
            "invited merchant preserves identity and relationship and leaves the tear immediately for a one-cycle voyage");
        check(!market.InviteMerchant(profile.Id, 1, 0.25, goods, out _) && market.Balance == 14000,
            "repeated clicks cannot charge a second invitation");
        var options = new JsonSerializerOptions { IncludeFields = true };
        market = JsonSerializer.Deserialize<TradingMarket>(JsonSerializer.Serialize(market, options), options);
        check(market.NextInvitationCycle == 7.25 && market.Voyages.Single(v => v.Invited).Arrival == 1.25,
            "invitation priority and cooldown survive save round trips");
        for (int i = 0; i < 5; i++)
        {
            var docked = new TradingSupplier { Id = 200 + i, VisitWorldId = 1, Specialty = "Mineral", Arrival = 0, Departure = 50 };
            market.Suppliers.Add(docked);
            market.Voyages.Add(new TradingVoyage { Visitor = docked, WorldId = 1, Arrival = 0 });
        }
        market.Refresh(1.25, goods);
        check(market.VisitorsAt(1, 1.25).Count == 5 && market.VisitorsAt(1, 1.25).Any(s => s.Id == invited.Visitor.Id) &&
            market.Voyages.Count(v => v.Outbound) == 1,
            "priority arrival takes a berth and sends one ordinary docked merchant toward the tear");
        check(market.InvitationBlockReason(profile.Id, 1, 7.249) != null &&
            market.InvitationBlockReason(profile.Id, 1, 7.25) != null,
            "cooldown cannot be shortened and active merchants cannot be duplicated after cooldown");
        market.Suppliers.Clear(); market.Voyages.Clear(); market.UpcomingVisit = null;
        for (int i = 0; i < 25; i++) market.Voyages.Add(new TradingVoyage {
            Visitor = new TradingSupplier { Id = 300 + i, Arrival = 100, Departure = 120 },
            WorldId = 2, Arrival = 100 });
        check(!market.InviteMerchant(profile.Id, 1, 7.25, goods, out _) && market.Balance == 14000,
            "full map without a local replacement blocks invitations without charging");
        market.Voyages[0].WorldId = 1;
        market.Voyages[0].Start = 50;
        check(market.InviteMerchant(profile.Id, 1, 7.25, goods, out _) && market.Voyages.Count == 25,
            "priority invitation replaces a local incoming itinerary without exceeding twenty-five map slots");
        market.Suppliers.Clear(); market.Voyages.Clear(); market.UpcomingVisit = null;
        market.NextInvitationCycle = 7.25;
        market.Balance = 14000;
        check(market.InviteMerchant(profile.Id, 1, 7.25, goods, out _), "next invitation unlocks at exactly seven cycles");
        market.TradePorts[0].Eligible = false;
        check(!market.InviteMerchant(profile.Id, 1, 20, goods, out _), "ineligible destination cannot accept invitations");

        var statusMarket = new TradingMarket();
        var statusVisitor = new TradingSupplier { Id = 700, MerchantId = "visitor:status", VisitWorldId = 1, Arrival = 5, Departure = 10 };
        var statusVoyage = new TradingVoyage { Visitor = statusVisitor, WorldId = 1, Start = 3, Arrival = 5 };
        statusMarket.Voyages.Add(statusVoyage);
        string scheduled = statusMarket.MerchantInvitationActivity("visitor:status", 1, _ => "Test port");
        string traveling = statusMarket.MerchantInvitationActivity("visitor:status", 3, _ => "Test port");
        check(scheduled != traveling && TradingText.Render(scheduled).Contains("Test port") && TradingText.Render(traveling).Contains("2.0"),
            "invitation status distinguishes a scheduled launch from travel and reports the destination and remaining time");
        statusMarket.Suppliers.Add(statusVisitor);
        string dockedStatus = statusMarket.MerchantInvitationActivity("visitor:status", 5, _ => "Test port");
        check(dockedStatus != traveling && TradingText.Render(dockedStatus).Contains("5.0"),
            "a completed inbound voyage reports the actual docked visit and departure countdown");
        statusMarket.Suppliers.Clear();
        statusVoyage.Outbound = true;
        statusVoyage.Arrival = 12;
        string returning = statusMarket.MerchantInvitationActivity("visitor:status", 10);
        check(returning != dockedStatus && TradingText.Render(returning).Contains("2.0"),
            "return travel reports its own deadline rather than the preceding arrival or departure");
        statusVoyage.WaitingForDestination = true;
        string waitingExit = statusMarket.MerchantInvitationActivity("visitor:status", 10);
        statusVoyage.Outbound = false;
        string waitingBerth = statusMarket.MerchantInvitationActivity("visitor:status", 10, _ => "Test port");
        check(waitingExit != returning && waitingBerth != waitingExit && TradingText.Render(waitingBerth).Contains("Test port"),
            "unresolved exit routes and waiting berths have separate status without a fabricated countdown");
        statusMarket.Voyages.Clear();
        check(statusMarket.MerchantInvitationActivity("visitor:status", 12) == null,
            "completed return travel leaves the merchant idle instead of permanently busy");
        foreach (string phase in new[] { "docked", "incoming", "outbound", "waiting", "exit-wait", "scheduled" })
        {
            var charter = new TradingMarket { Balance = 1000000, ExitPort = new TradingPort { Q = 9, R = -2 } };
            charter.ConfigureFleet(new List<TradingPort> { new TradingPort { WorldId = 1, Q = 0, R = 0 },
                new TradingPort { WorldId = 2, Q = 6, R = 0 } }, 1, 0);
            charter.NextFleetDispatch = 999;
            var merchant = new TradingSupplier { Id = 52, MerchantId = "visitor:premium", VisitWorldId = 2, Specialty = "Mineral",
                Arrival = phase == "docked" ? 0 : 15, Departure = 30, BuyLimit = 20000, SellLimit = 30000,
                Bought = 1234, Sold = 5678, RestoredBuyBudget = 234, RestoredSellBudget = 678,
                Relationship = new TradingDialogueMemory { Affection = 50 } };
            merchant.Stock["Sandstone"] = 7;
            merchant.InitialStock["Sandstone"] = 100;
            if (phase == "docked") charter.Suppliers.Add(merchant);
            charter.RegisterMerchant(merchant);
            charter.MerchantProfiles["visitor:premium"].HasVisited = true;
            charter.Voyages.Add(new TradingVoyage { Visitor = merchant, WorldId = 2, FromQ = 4, FromR = -1,
                ToQ = 6, ToR = 0, Start = phase == "scheduled" ? 12 : 0, Arrival = merchant.Arrival,
                Outbound = phase == "outbound" || phase == "exit-wait", WaitingForDestination = phase == "waiting" || phase == "exit-wait" });
            // A charter reuses an existing slot even with a completely occupied map.
            for (int i = 0; i < 24; i++) charter.Voyages.Add(new TradingVoyage {
                Visitor = new TradingSupplier { Id = 800 + i }, WorldId = 2, Start = 100, Arrival = 200 });
            check(!charter.InviteMerchant("visitor:premium", 1, 10.5, goods, out _),
                "standard invitation still rejects an active merchant: " + phase);
            charter.Balance = 59999;
            check(!charter.InviteMerchant("visitor:premium", 1, 10.5, goods, out _, true) &&
                charter.Balance == 59999 && charter.NextInvitationCycle == 0 && charter.Voyages.Count == 25,
                "insufficient premium funds cannot redirect the ship or consume cooldown: " + phase);
            charter.Balance = 1000000;
            if (phase == "docked")
                check(!charter.InviteMerchant("visitor:premium", 2, 10.5, goods, out _, true) && charter.Balance == 1000000,
                    "merchant already docked at the target cannot charge an unnecessary premium invitation");
            check(charter.InviteMerchant("visitor:premium", 1, 10.5, goods, out _, true),
                "premium charter accepts an active merchant: " + phase);
            var redirected = charter.Voyages.Single(v => v.Visitor.Id == 52);
            check(charter.Balance == 940000 && charter.NextInvitationCycle == 17.5 && charter.Voyages.Count == 25 &&
                charter.Suppliers.Count == 0 && redirected.WorldId == 1 && redirected.Invited && !redirected.Outbound &&
                !redirected.WaitingForDestination && redirected.Start == 10.5 && redirected.Arrival == 11.5,
                "premium charter charges ten times the fee, shares cooldown and redirects one existing ship: " + phase);
            check(merchant.Stock["Sandstone"] == 57 && merchant.InitialStock["Sandstone"] == 150 && merchant.PremiumInvited &&
                merchant.BuyLimit == 30000 && merchant.SellLimit == 125000 &&
                merchant.Bought == 1234 && merchant.Sold == 5678 && merchant.RestoredBuyBudget == 234 && merchant.RestoredSellBudget == 678,
                "premium charter adds its extra consignment and increases stock baseline without resetting used trade quotas: " + phase);
            merchant.PremiumInvited = false;
            decimal ordinaryPrice = TradingMarket.Price(merchant, goods[0], 11.5, true);
            merchant.PremiumInvited = true;
            decimal premiumPrice = TradingMarket.Price(merchant, goods[0], 11.5, true);
            check(premiumPrice == Math.Max(.02m, Math.Round(ordinaryPrice * .88m, 2)) &&
                TradingMarket.Price(merchant, goods[0], 11.5, false) < premiumPrice,
                "premium invitation gives a twelve-percent purchase discount while retaining a safe bid-ask spread: " + phase);
            check(redirected.FromQ == (phase == "docked" ? 6 : 4) && redirected.FromR == (phase == "docked" ? 0 : -1),
                "charter starts at the dock or existing in-flight origin: " + phase);
            check(!charter.InviteMerchant("visitor:premium", 1, 10.5, goods, out _, true) && charter.Balance == 940000,
                "repeated premium clicks do not charge or create another ship: " + phase);
            charter = JsonSerializer.Deserialize<TradingMarket>(JsonSerializer.Serialize(charter, options), options);
            var restoredMerchant = charter.Voyages.Single(v => v.Visitor.Id == 52).Visitor;
            check(restoredMerchant.Stock["Sandstone"] == 57 && restoredMerchant.PremiumInvited && charter.NextInvitationCycle == 17.5 &&
                TradingMarket.Price(restoredMerchant, goods[0], 11.5, true) == premiumPrice,
                "redirected premium charter retains inventory and cooldown after saving: " + phase);
            TradingMarket.ApplyPremiumInvitationBenefits(restoredMerchant, goods);
            check(restoredMerchant.Stock["Sandstone"] == 57 && restoredMerchant.InitialStock["Sandstone"] == 150,
                "reapplying premium benefits after loading never compounds the extra consignment: " + phase);
        }
        var unitGood = new TradingGood { Id = "Seed", ByUnit = true, Category = "Seed", BasePrice = 100 };
        var unitVisitor = new TradingSupplier();
        unitVisitor.Stock["Seed"] = unitVisitor.InitialStock["Seed"] = 1;
        TradingMarket.ApplyPremiumInvitationBenefits(unitVisitor, new[] { unitGood });
        check(unitVisitor.Stock["Seed"] == 2 && unitVisitor.InitialStock["Seed"] == 2,
            "premium consignments of countable goods stay integral and increase even a single-item cargo");
    }
}
