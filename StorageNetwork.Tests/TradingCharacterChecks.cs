using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using StorageNetwork.Trading;

internal static class TradingCharacterChecks
{
    internal static void Verify(Action<bool, string> check)
    {
        for (int seed = 0; seed < 100; seed++)
        {
            double common = TradingMarket.GasInitialStock("Oxygen", new Random(seed));
            double regular = TradingMarket.GasInitialStock("Hydrogen", new Random(seed));
            double rare = TradingMarket.GasInitialStock("GoldGas", new Random(seed));
            double exceptional = TradingMarket.GasInitialStock("Helium", new Random(seed));
            check(common <= 8000 && exceptional >= 2000 && common > regular && regular > rare && rare > exceptional,
                "gas cargo stays within two to eight tonnes and decreases monotonically by rarity band");
        }
        var gasCatalog = new[] { "Oxygen", "Hydrogen", "GoldGas", "Helium" }.Select(id =>
            new TradingGood { Id = id, Category = "Gas", BasePrice = 1m }).ToArray();
        var largeGasCatalog = Enumerable.Range(0, 32).Select(i => new TradingGood {
            Id = "TestGas" + i, Category = "Gas", BasePrice = 100m + i }).Concat(new[] {
                new TradingGood { Id = "Oxygen", Category = "Gas", BasePrice = .1m }
            }).ToArray();
        for (int batch = 0; batch < 12; batch++)
        {
            var gasMarket = new TradingMarket { NextId = batch * 5 + 1 };
            var oxygenMarket = new TradingMarket { NextId = batch * 5 + 1 };
            oxygenMarket.Refresh(0, largeGasCatalog);
            check(oxygenMarket.Suppliers.All(s => s.Stock.Count == 12 &&
                s.Stock.TryGetValue("Oxygen", out double oxygen) && oxygen >= 6500 && oxygen <= 8000),
                "all gas merchant profiles reserve an oxygen slot even when premium filtering excludes cheap gases");
            gasMarket.Refresh(0, gasCatalog);
            check(gasMarket.Suppliers.All(s => s.Stock.Values.All(q => q >= 2000 && q <= 8000)),
                "all merchant profiles respect gas stock bounds after stock generation");
            string savedGas = JsonSerializer.Serialize(gasMarket, new JsonSerializerOptions { IncludeFields = true });
            var loadedGas = JsonSerializer.Deserialize<TradingMarket>(savedGas, new JsonSerializerOptions { IncludeFields = true });
            check(loadedGas.Suppliers.SelectMany(s => s.Stock.Values).SequenceEqual(gasMarket.Suppliers.SelectMany(s => s.Stock.Values)),
                "gas stock quantities survive saving without rerolling");
        }
        var catalog = TradingCharacters.Roster.SelectMany(c => Enumerable.Range(1, 24).Select(i =>
            new TradingGood { Id = c.Specialty + i, Category = c.Specialty, BasePrice = i * 10m, ByUnit = c.Specialty == "Food" })).ToArray();
        var archive = new TradingMarket();
        var original = new TradingSupplier { Id = 99, Name = "Returning trader", Specialty = "Metal", Departure = 10,
            Appearance = new TradingAppearance { BasePersonalityId = "P", Hair = "H", Eyes = "E" },
            Relationship = new TradingDialogueMemory { Affection = 75, SuccessfulTrades = 12, TotalTradeValue = 12345m } };
        TradingPersonas.Ensure(original);
        archive.RegisterMerchant(original);
        var archiveOptions = new JsonSerializerOptions { IncludeFields = true };
        var restoredArchive = JsonSerializer.Deserialize<TradingMarket>(JsonSerializer.Serialize(archive, archiveOptions), archiveOptions);
        TradingSupplier returningTrader = null;
        bool sawNewTrader = false;
        for (int id = 100; id < 200; id++)
        {
            var candidate = new TradingSupplier { Id = id, Specialty = "Food", Arrival = 20,
                BuyLimit = 50000, SellLimit = 30000 };
            restoredArchive.AssignMerchantForVisit(candidate, 20, catalog);
            if (candidate.MerchantId == original.MerchantId) { returningTrader = candidate; break; }
            sawNewTrader = true;
        }
        check(returningTrader != null && sawNewTrader, "ordinary dispatch can select either new traders or archived returning traders");
        if (returningTrader != null)
        {
            check(returningTrader.Id != original.Id && returningTrader.Name == original.Name &&
                returningTrader.Appearance.Hair == original.Appearance.Hair && returningTrader.Specialty == original.Specialty &&
                returningTrader.Persona.IdentityId == original.Persona.IdentityId &&
                TradingMarket.Profile(returningTrader) == TradingMarket.Profile(original) &&
                TradingRelationships.Temperament(returningTrader) == TradingRelationships.Temperament(original),
                "ordinary revisits preserve identity, face, specialty and personality across save/load");
            TradingRelationships.RollVisit(restoredArchive, returningTrader);
            TradingRelationships.Initialize(restoredArchive, returningTrader);
            check(returningTrader.Relationship.Affection == 75 && returningTrader.Relationship.SuccessfulTrades == 12 &&
                returningTrader.Bought == 0 && returningTrader.Sold == 0 && returningTrader.Stock.Count == 0 &&
                returningTrader.RelationshipBaselineSet && returningTrader.VisitMinimumCycles == 4,
                "returning affection carries forward while visit cargo, budgets and stay are freshly initialized");
            restoredArchive.Voyages.Add(new TradingVoyage { Visitor = returningTrader, Arrival = 21 });
            bool duplicate = false;
            for (int id = 300; id < 400; id++)
            {
                var candidate = new TradingSupplier { Id = id, Specialty = "Food" };
                restoredArchive.AssignMerchantForVisit(candidate, 20, catalog);
                duplicate |= candidate.MerchantId == original.MerchantId;
            }
            check(!duplicate, "an identity already reserved by a voyage cannot be dispatched twice");
        }
        var migratedMarket = new TradingMarket();
        migratedMarket.Suppliers.Add(original);
        migratedMarket.CaptureMerchantProfiles();
        check(migratedMarket.MerchantProfiles[original.MerchantId].Relationship.Affection == 75,
            "legacy ordinary traders are archived with their existing affection intact");
        var recurringFleet = new TradingMarket { ExitPort = new TradingPort { Q = 8, R = -3 } };
        recurringFleet.ConfigureFleet(new System.Collections.Generic.List<TradingPort> {
            new TradingPort { WorldId = 1, Q = 0, R = 0 }
        }, 1, 0);
        var previousVisits = new System.Collections.Generic.Dictionary<string, int>();
        bool sawFleetReturn = false;
        for (int cycle = 0; cycle < 160; cycle++)
        {
            recurringFleet.Refresh(cycle, catalog);
            check(recurringFleet.Voyages.Select(v => TradingMarket.MerchantKey(v.Visitor)).Distinct().Count() == recurringFleet.Voyages.Count,
                "fleet scheduling never places the same permanent merchant on concurrent voyages");
            foreach (var trip in recurringFleet.Voyages.Where(v => v.Visitor.CharacterId == null))
            {
                string key = trip.Visitor.MerchantId;
                if (previousVisits.TryGetValue(key, out int previousId) && previousId != trip.Visitor.Id)
                {
                    sawFleetReturn = true;
                    check(trip.Visitor.Stock.Count > 0 && trip.Visitor.InitialStock.Count > 0,
                        "returning ordinary merchants receive fresh cargo in the real fleet dispatch path");
                }
                previousVisits[key] = trip.Visitor.Id;
            }
            if (cycle == 80)
                recurringFleet = JsonSerializer.Deserialize<TradingMarket>(JsonSerializer.Serialize(recurringFleet, archiveOptions), archiveOptions);
        }
        check(sawFleetReturn, "real fleet dispatch continues ordinary merchant revisits across save/load");
        var cappedMarket = new TradingMarket();
        for (int id = 1; id <= 57; id++)
            cappedMarket.RegisterMerchant(new TradingSupplier { Id = id, Specialty = "Metal", Departure = 1 });
        foreach (var character in TradingCharacters.Roster)
            cappedMarket.RegisterMerchant(new TradingSupplier { Id = 1000 + character.AppearanceSeed,
                CharacterId = character.Id, Specialty = character.Specialty });
        var cappedSave = JsonSerializer.Deserialize<TradingMarket>(JsonSerializer.Serialize(cappedMarket, archiveOptions), archiveOptions);
        var originalKeys = cappedSave.MerchantProfiles.Keys.ToHashSet();
        bool allReturned = true;
        for (int id = 200; id < 400; id++)
        {
            var candidate = new TradingSupplier { Id = id, Specialty = "Food" };
            allReturned &= cappedSave.AssignMerchantForVisit(candidate, 20, catalog) && originalKeys.Contains(candidate.MerchantId);
        }
        check(allReturned && cappedSave.MerchantProfiles.Count == 60,
            "a full sixty-person pool survives reload and dispatches only existing merchants");
        cappedSave.Voyages = cappedSave.MerchantProfiles.Values.Where(p => p.Id.StartsWith("visitor:"))
            .Select(p => new TradingVoyage { Visitor = new TradingSupplier { MerchantId = p.Id, Id = p.IdentitySeed } }).ToList();
        var blockedCandidate = new TradingSupplier { Id = 9999, Specialty = "Metal" };
        check(!cappedSave.AssignMerchantForVisit(blockedCandidate, 20, catalog) && cappedSave.MerchantProfiles.Count == 60,
            "when all identities are occupied dispatch waits rather than creating a sixty-first merchant");
        var seen = new HashSet<string>();
        bool reservedNarrativeIdentity = false;
        for (int id = 1; id < 100; id++)
        {
            var unreserved = new TradingSupplier { Id = id, Specialty = "Metal" };
            TradingCharacters.Assign(unreserved, Array.Empty<TradingSupplier>(), 100);
            if (unreserved.CharacterId == null) continue;
            var occupied = new TradingSupplier { CharacterId = unreserved.CharacterId, Departure = 1 };
            var reserved = new TradingSupplier { Id = id, Specialty = "Metal" };
            TradingCharacters.Assign(reserved, new[] { occupied }, 100, true);
            reservedNarrativeIdentity = reserved.CharacterId == null;
            break;
        }
        check(reservedNarrativeIdentity, "narrative merchants remain reserved while flying out even after their trading departure time");
        bool ordinary = false;
        for (int batch = 0; batch < 100; batch++)
        {
            var market = new TradingMarket { NextId = batch * 5 + 1 };
            market.Refresh(20, catalog);
            var characters = market.Suppliers.Where(s => TradingCharacters.Find(s) != null).ToArray();
            check(characters.Select(s => s.CharacterId).Distinct().Count() == characters.Length,
                "one narrative character cannot occupy two active supplier slots");
            ordinary |= market.Suppliers.Any(s => string.IsNullOrEmpty(s.CharacterId));
            foreach (var supplier in characters)
            {
                seen.Add(supplier.CharacterId);
                var character = TradingCharacters.Find(supplier);
                check(supplier.Name == character.Name && supplier.Specialty == character.Specialty &&
                    supplier.Departure - supplier.Arrival >= 1 && supplier.Departure - supplier.Arrival <= 30,
                    "recurring characters retain names and specialties within the common visit range");
                check(supplier.Stock.Count == 24 && supplier.Stock.Keys.Select(id => catalog.Single(g => g.Id == id).Category).Distinct().Count() == 3,
                    "each character carries twenty-four mixed goods spanning every available category");
                var crossCategory = catalog.First(g => g.Category != supplier.Specialty && supplier.Stock.ContainsKey(g.Id));
                market.Balance = 1000000m;
                check(market.Maximum(supplier, crossCategory, 20, true, supplier.Stock[crossCategory.Id]) > 0 &&
                    market.Quote(supplier, crossCategory, 20, true, 1, supplier.Stock[crossCategory.Id]).Amount == 1,
                    "mixed character cargo can actually be quoted and purchased across categories");
                check(supplier.Stock.All(pair => pair.Value >= (catalog.Single(g => g.Id == pair.Key).ByUnit ? 5 : 500)),
                    "character cargo quantities are increased from the former small consignments");
                check(supplier.BuyLimit > 0 && supplier.SellLimit > 0 && supplier.Bought == 0 && supplier.Sold == 0,
                    "character visits start with independent finite turnover limits");
                check(!TradingText.Source(character.Description).Contains("黑商") && !TradingText.Source(character.Description).Contains("非法"),
                    "player-facing clues do not expose a hidden role label");
                check(catalog.Where(g => g.Category == supplier.Specialty).All(g =>
                    TradingMarket.Price(supplier, g, 20, true) > TradingMarket.Price(supplier, g, 20, false)),
                    "unusual character prices preserve the bid ask spread");
            }
        }
        check(seen.Count == 3 && ordinary, "all three built-in characters can appear among ordinary merchants");
        var templates = Enumerable.Range(0, 10).Select(i => new TradingIdentityTemplate
            { PersonalityId = "P" + i, Name = "N" + i, HeadShape = "H" + i, Hair = "R" + i, Eyes = "E" + i, Mouth = "M" + i }).ToArray();
        var identityMarket = new TradingMarket();
        var first = new TradingSupplier { Id = 10, CharacterId = TradingCharacters.Roster[0].Id };
        identityMarket.Suppliers.Add(first);
        check(identityMarket.EnsureIdentity(first, templates), "a character's first appearance is cached for later visits");
        var jsonOptions = new JsonSerializerOptions { IncludeFields = true };
        var restored = JsonSerializer.Deserialize<TradingMarket>(JsonSerializer.Serialize(identityMarket, jsonOptions), jsonOptions);
        var next = new TradingSupplier { Id = 300, CharacterId = first.CharacterId };
        restored.EnsureIdentity(next, templates.Reverse().ToArray());
        check(next.Name == first.Name && next.Appearance.HeadShape == first.Appearance.HeadShape &&
            next.Appearance.Hair == first.Appearance.Hair && next.Appearance.Eyes == first.Appearance.Eyes &&
            next.Appearance.Mouth == first.Appearance.Mouth && restored.Suppliers[0].CharacterId == first.CharacterId,
            "saved character faces remain stable across visits, reload and resource reorder");
        var direct = new TradingSupplier { Id = 500, CharacterId = first.CharacterId };
        TradingIdentity.Ensure(direct, templates);
        check(direct.Appearance.Hair == first.Appearance.Hair && direct.Appearance.Eyes == first.Appearance.Eyes,
            "character appearance generation uses identity rather than visit number");
        var legacy = new TradingMarket { NextId = 500 };
        legacy.Suppliers.Add(new TradingSupplier { Id = 100, Specialty = "Metal", Name = "Existing", Departure = 100, Bought = 9m });
        legacy.Refresh(20, catalog);
        check(legacy.Suppliers[0].Name == "Existing" && legacy.Suppliers[0].Bought == 9m && legacy.Suppliers[0].CharacterId == null,
            "existing visitors are not retroactively converted into narrative characters");
    }
}
