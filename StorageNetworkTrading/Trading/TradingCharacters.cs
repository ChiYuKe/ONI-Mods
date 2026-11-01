using System;
using System.Collections.Generic;
using System.Linq;

namespace StorageNetwork.Trading
{
    internal sealed class TradingMerchantProfile
    {
        public string Id, Name, Specialty;
        public int IdentitySeed;
        public TradingAppearance Appearance;
        public TradingPersona Persona;
        public TradingDialogueMemory Relationship;
        public double LastDeparture;
        // Null identifies an archive written before invitations were introduced.
        public bool? HasVisited;
    }
    // Stable narrative identities are separate from the IDs of individual visits.
    internal sealed class TradingCharacter
    {
        public string Id, Name, Specialty, Description;
        public int AppearanceSeed;
        public decimal PriceFactor;
    }

    internal static class TradingCharacters
    {
        internal static readonly TradingCharacter[] Roster =
        {
            new TradingCharacter { Id = "greyfinch", Name = TradingText.Ref("STRINGS.UI.STORAGENETWORK_TRADING.TEXT_9A0978CADA18"), Specialty = "Metal", AppearanceSeed = 73013, PriceFactor = 0.78m,
                Description = TradingText.Ref("STRINGS.UI.STORAGENETWORK_TRADING.TEXT_7FC1636FB23A") },
            new TradingCharacter { Id = "oldmi", Name = TradingText.Ref("STRINGS.UI.STORAGENETWORK_TRADING.TEXT_E2F733CE5B02"), Specialty = "Industrial", AppearanceSeed = 91337, PriceFactor = 0.84m,
                Description = TradingText.Ref("STRINGS.UI.STORAGENETWORK_TRADING.TEXT_FAC4810B54C7") },
            new TradingCharacter { Id = "lamplow", Name = TradingText.Ref("STRINGS.UI.STORAGENETWORK_TRADING.TEXT_D0343657F859"), Specialty = "Food", AppearanceSeed = 57149, PriceFactor = 0.92m,
                Description = TradingText.Ref("STRINGS.UI.STORAGENETWORK_TRADING.TEXT_F3BC96B5F906") }
        };

        internal static TradingCharacter Find(TradingSupplier supplier) =>
            supplier == null ? null : Roster.FirstOrDefault(c => c.Id == supplier.CharacterId);

        internal static string Description(TradingSupplier supplier) => Find(supplier)?.Description;

        internal static void Assign(TradingSupplier supplier, IEnumerable<TradingSupplier> visitors, double cycle, bool reserveEveryVisitor = false)
        {
            var random = new Random(unchecked(supplier.Id * 65537 ^ 0x26f73));
            // Draw only on arrival. Ordinary categories continue to be sampled with replacement.
            if (random.Next(100) >= 18) return;
            TradingCharacter character = Roster.FirstOrDefault(c => c.Specialty == supplier.Specialty &&
                !visitors.Any(s => (reserveEveryVisitor || s.Departure > cycle) && s.CharacterId == c.Id));
            if (character == null) return;
            supplier.CharacterId = character.Id;
            supplier.Name = character.Name;
            supplier.BuyLimit = random.Next(18, 41) * 1000m;
            supplier.SellLimit = random.Next(25, 61) * 1000m;
        }

        internal static decimal PriceFactor(TradingSupplier supplier, TradingGood good)
        {
            TradingCharacter character = Find(supplier);
            if (character == null) return 1m;
            // Batch-specific discounts and premiums, shared by bid and ask to retain the spread.
            uint hash = (uint)character.AppearanceSeed;
            foreach (char c in good.Id) hash = unchecked(hash * 31 + c);
            return character.PriceFactor * (0.88m + hash % 33 / 100m);
        }
    }

    internal sealed partial class TradingMarket
    {
        internal const int MaximumMerchantCount = 60;
        public Dictionary<string, TradingMerchantProfile> MerchantProfiles = new Dictionary<string, TradingMerchantProfile>();

        internal static string MerchantKey(TradingSupplier supplier) => supplier.CharacterId ?? supplier.MerchantId ?? "visitor:" + supplier.Id;
        internal static int IdentitySeed(TradingSupplier supplier) => supplier.IdentitySeed > 0 ? supplier.IdentitySeed : supplier.Id;

        internal void RegisterMerchant(TradingSupplier supplier)
        {
            if (supplier == null) return;
            if (supplier.IdentitySeed <= 0) supplier.IdentitySeed = supplier.Id;
            if (supplier.MerchantId == null) supplier.MerchantId = MerchantKey(supplier);
            MerchantProfiles = MerchantProfiles ?? new Dictionary<string, TradingMerchantProfile>();
            string key = MerchantKey(supplier);
            Memory(supplier);
            if (!MerchantProfiles.TryGetValue(key, out var profile))
                MerchantProfiles[key] = profile = new TradingMerchantProfile { Id = key, HasVisited = false };
            profile.Name = supplier.Name ?? profile.Name;
            profile.Specialty = supplier.Specialty;
            profile.IdentitySeed = supplier.IdentitySeed;
            profile.Appearance = supplier.Appearance ?? profile.Appearance;
            profile.Persona = supplier.Persona ?? profile.Persona;
            profile.Relationship = supplier.Relationship;
            if (Suppliers.Contains(supplier)) profile.HasVisited = true;
            profile.LastDeparture = Math.Max(profile.LastDeparture, supplier.Departure);
        }

        internal void CaptureMerchantProfiles()
        {
            foreach (var supplier in Suppliers) RegisterMerchant(supplier);
            foreach (var voyage in Voyages) RegisterMerchant(voyage.Visitor);
            if (UpcomingVisit?.Visitor != null) RegisterMerchant(UpcomingVisit.Visitor);
        }

        internal bool AssignMerchantForVisit(TradingSupplier supplier, double cycle, IReadOnlyList<TradingGood> catalog)
        {
            if (supplier.MerchantId != null || TradingCharacters.Find(supplier) != null)
            { RegisterMerchant(supplier); return true; }
            // Reserve the three narrative identities even before their first visit.
            bool full = (MerchantProfiles?.Values.Count(p => p.Id.StartsWith("visitor:", StringComparison.Ordinal)) ?? 0)
                >= MaximumMerchantCount - TradingCharacters.Roster.Length;
            var active = new HashSet<string>(Suppliers.Where(s => s.Departure > cycle).Select(MerchantKey));
            foreach (var voyage in Voyages) if (voyage.Visitor != null) active.Add(MerchantKey(voyage.Visitor));
            if (UpcomingVisit?.Visitor != null) active.Add(MerchantKey(UpcomingVisit.Visitor));
            var random = new Random(unchecked(supplier.Id * 49999 ^ 0x29b73));
            var returning = (MerchantProfiles ?? new Dictionary<string, TradingMerchantProfile>()).Values
                .Where(p => p.Id.StartsWith("visitor:", StringComparison.Ordinal) && !active.Contains(p.Id) &&
                    p.LastDeparture + 2 <= cycle && catalog.Any(g => g.Category == p.Specialty))
                .OrderBy(p => p.Id, StringComparer.Ordinal).ToList();
            // Reserve the identity when planning the voyage, so forecasts and saves
            // cannot reroll it or dispatch the same person on two concurrent voyages.
            if (full && returning.Count == 0) return false;
            if (returning.Count > 0 && (full || random.Next(100) < 40))
            {
                var profile = returning[random.Next(returning.Count)];
                supplier.MerchantId = profile.Id;
                supplier.IdentitySeed = profile.IdentitySeed;
                supplier.Name = profile.Name;
                supplier.Specialty = profile.Specialty;
                supplier.Appearance = profile.Appearance;
                supplier.Persona = profile.Persona;
                supplier.Relationship = profile.Relationship;
            }
            RegisterMerchant(supplier);
            return true;
        }

        public Dictionary<string, TradingAppearance> CharacterAppearances = new Dictionary<string, TradingAppearance>();
        public Dictionary<string, TradingPersona> CharacterPersonas = new Dictionary<string, TradingPersona>();

        internal bool EnsurePersona(TradingSupplier supplier)
        {
            CharacterPersonas = CharacterPersonas ?? new Dictionary<string, TradingPersona>();
            TradingCharacter character = TradingCharacters.Find(supplier);
            bool changed = false;
            if (character != null && supplier.Persona == null && CharacterPersonas.TryGetValue(character.Id, out TradingPersona saved) &&
                saved?.Public != null && saved.Private != null)
            {
                supplier.Persona = saved;
                changed = true;
            }
            changed |= TradingPersonas.Ensure(supplier);
            if (character != null && (!CharacterPersonas.TryGetValue(character.Id, out TradingPersona cached) || cached == null))
            {
                CharacterPersonas[character.Id] = supplier.Persona;
                changed = true;
            }
            return changed;
        }

        internal bool EnsureIdentity(TradingSupplier supplier, IReadOnlyList<TradingIdentityTemplate> templates)
        {
            CharacterAppearances = CharacterAppearances ?? new Dictionary<string, TradingAppearance>();
            TradingCharacter character = TradingCharacters.Find(supplier);
            bool changed = false;
            if (character != null && supplier.Appearance == null &&
                CharacterAppearances.TryGetValue(character.Id, out TradingAppearance saved) && saved != null)
            {
                supplier.Appearance = saved;
                changed = true;
            }
            changed |= TradingIdentity.Ensure(supplier, templates, Suppliers);
            if (character != null && supplier.Appearance != null &&
                (!CharacterAppearances.TryGetValue(character.Id, out TradingAppearance cached) || cached == null))
            {
                CharacterAppearances[character.Id] = supplier.Appearance;
                changed = true;
            }
            return changed;
        }
    }
}
