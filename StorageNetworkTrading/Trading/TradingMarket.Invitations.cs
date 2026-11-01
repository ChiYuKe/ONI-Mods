using System;
using System.Collections.Generic;
using System.Linq;

namespace StorageNetwork.Trading
{
    internal sealed partial class TradingMarket
    {
        public double NextInvitationCycle;
        public string LastInvitationNotice;
        [System.Runtime.Serialization.IgnoreDataMember]
        internal Func<int, TradingPort> MerchantPosition;

        internal static int PremiumMinimumStay(TradingSupplier supplier) => 5 + (int)(TradingRelationships.Favor(supplier) / 20m);

        private void ReturnDisplacedVoyage(TradingVoyage voyage, double cycle)
        {
            voyage.Visitor.Departure = cycle;
            RegisterMerchant(voyage.Visitor);
            MerchantProfiles[MerchantKey(voyage.Visitor)].LastDeparture = cycle;
            if (voyage.Start > cycle) { Voyages.Remove(voyage); return; }
            var position = MerchantPosition?.Invoke(voyage.Visitor.Id);
            if (position != null) { voyage.FromQ = position.Q; voyage.FromR = position.R; }
            BeginOutbound(voyage, cycle, true);
        }

        private void CancelPaidInvitation(TradingVoyage voyage, double cycle)
        {
            if (voyage.InvitationPaid > 0)
            {
                Balance += voyage.InvitationPaid;
                if (NextInvitationCycle == voyage.InvitationCooldownEnd) NextInvitationCycle = cycle;
                LastInvitationNotice = InvitationText("REFUNDED", voyage.Visitor.Name,
                    TradingText.Argument(voyage.InvitationPaid, "N0"));
                voyage.InvitationPaid = 0;
            }
            voyage.Invited = false;
            ReturnDisplacedVoyage(voyage, cycle);
        }

        internal static TradingSupplier InvitationIdentity(TradingMerchantProfile profile) => new TradingSupplier {
            MerchantId = profile.Id, CharacterId = TradingCharacters.Roster.Any(c => c.Id == profile.Id) ? profile.Id : null,
            IdentitySeed = profile.IdentitySeed, Name = profile.Name, Specialty = profile.Specialty,
            Appearance = profile.Appearance, Persona = profile.Persona, Relationship = profile.Relationship };

        internal static decimal InvitationCost(TradingMerchantProfile profile) =>
            Math.Round(10000m - TradingRelationships.Favor(InvitationIdentity(profile)) * 80m, 2);

        internal static decimal PremiumInvitationCost(TradingMerchantProfile profile) => InvitationCost(profile) * 10;

        private TradingVoyage MerchantVoyage(string merchantId) =>
            Voyages.FirstOrDefault(v => v.Visitor != null && MerchantKey(v.Visitor) == merchantId);

        internal string MerchantInvitationActivity(string merchantId, double cycle, Func<int, string> worldName = null)
        {
            var voyage = Voyages.FirstOrDefault(v => v.Visitor != null && MerchantKey(v.Visitor) == merchantId);
            var docked = Suppliers.FirstOrDefault(s => s.Arrival <= cycle && s.Departure > cycle && MerchantKey(s) == merchantId);
            string World(int id) => worldName?.Invoke(id) ?? InvitationText("WORLD", TradingText.Argument(id));
            string Remaining(double deadline) => TradingText.Argument(Math.Ceiling(Math.Max(0, deadline - cycle) * 10) / 10, "0.0");
            if (voyage != null && voyage.Outbound)
                return voyage.WaitingForDestination ? InvitationText("EXIT_WAIT") : InvitationText("RETURNING", Remaining(voyage.Arrival));
            if (docked != null) return InvitationText("DOCKED", World(docked.VisitWorldId), Remaining(docked.Departure));
            if (voyage == null) return null;
            if (voyage.WaitingForDestination) return InvitationText("WAITING", World(voyage.WorldId));
            if (cycle < voyage.Start) return InvitationText("SCHEDULED", World(voyage.WorldId), Remaining(voyage.Start), Remaining(voyage.Arrival));
            return InvitationText("TRAVELING", World(voyage.WorldId), Remaining(voyage.Arrival));
        }

        internal string InvitationBlockReason(string merchantId, int worldId, double cycle, Func<int, string> worldName = null, bool premium = false)
        {
            var active = premium ? MerchantVoyage(merchantId) : null;
            if (!FleetEnabled || (ExitPort == null && active == null)) return InvitationText("NO_ROUTE");
            if (!TradePorts.Any(p => p.WorldId == worldId && p.Eligible)) return InvitationText("NO_PORT");
            if (!MerchantProfiles.TryGetValue(merchantId, out var profile) || profile.HasVisited == false) return InvitationText("UNKNOWN");
            if (cycle < NextInvitationCycle) return InvitationText("COOLDOWN", TradingText.Argument(NextInvitationCycle - cycle, "0.0"));
            string activity = MerchantInvitationActivity(merchantId, cycle, worldName);
            if (!premium && activity != null) return activity;
            if (premium && Suppliers.Any(s => MerchantKey(s) == merchantId && IsVisiting(s, worldId, cycle)))
                return InvitationText("ALREADY_HERE");
            if (Balance < (premium ? PremiumInvitationCost(profile) : InvitationCost(profile))) return InvitationText("NO_MONEY");
            if (active == null && Voyages.Count >= MaximumStarMapMerchants &&
                !InvitationReplacements(worldId, cycle).Any(v => v.Start > cycle)) return InvitationText("FULL_RETURN");
            return null;
        }

        private List<TradingVoyage> InvitationReplacements(int worldId, double cycle) => Voyages.Where(v =>
            v.Visitor != null && !v.Outbound && !v.Invited && !Suppliers.Contains(v.Visitor) &&
            v.WorldId == worldId && v.Arrival > cycle).ToList();

        internal bool InviteMerchant(string merchantId, int worldId, double cycle, IReadOnlyList<TradingGood> catalog, out string message, bool premium = false)
        {
            message = InvitationBlockReason(merchantId, worldId, cycle, premium: premium);
            if (message != null) return false;
            var profile = MerchantProfiles[merchantId];
            var port = TradePorts.First(p => p.WorldId == worldId && p.Eligible);
            var random = new Random(unchecked(NextId * 7919 ^ (int)(cycle * 1000)));
            var active = premium ? MerchantVoyage(merchantId) : null;
            var replacements = InvitationReplacements(worldId, cycle).Where(v => v != active).ToList();
            if (active == null && Voyages.Count >= MaximumStarMapMerchants)
                replacements = replacements.Where(v => v.Start > cycle).ToList();
            int reserved = DockedCount(worldId, cycle) + Voyages.Count(v => v.Visitor != null && !v.Outbound &&
                v != active && v.WorldId == worldId && v.Arrival > cycle);
            var displaced = replacements.Count > 0 && (reserved >= MaximumVisitorsPerWorld || (active == null && Voyages.Count >= MaximumStarMapMerchants))
                ? replacements[random.Next(replacements.Count)] : null;
            var existing = premium ? Suppliers.FirstOrDefault(s => MerchantKey(s) == merchantId && s.Departure > cycle) : null;
            var visitor = existing ?? active?.Visitor ?? InvitationIdentity(profile);
            bool relocating = existing != null || active != null;
            int fromQ = active?.FromQ ?? ExitPort?.Q ?? port.Q;
            int fromR = active?.FromR ?? ExitPort?.R ?? port.R;
            if (existing != null)
            {
                var origin = TradePorts.Find(p => p.WorldId == existing.VisitWorldId);
                fromQ = origin?.Q ?? fromQ;
                fromR = origin?.R ?? fromR;
            }
            double stay = Math.Max(1, visitor.Departure - Math.Max(cycle, visitor.Arrival));
            if (premium) stay = Math.Max(stay, PremiumMinimumStay(visitor));
            if (!relocating) visitor.Id = NextId++;
            visitor.VisitWorldId = worldId;
            visitor.Arrival = cycle + 1;
            if (relocating)
            {
                // Charter the existing ship; retain its stock, turnover and remaining quotas.
                double departure = visitor.Arrival + stay;
                visitor.BaseDeparture += departure - visitor.Departure;
                visitor.Departure = departure;
                Suppliers.RemoveAll(s => MerchantKey(s) == merchantId);
                if (active != null) Voyages.Remove(active);
            }
            else
            {
                visitor.BuyLimit = random.Next(20, 81) * 1000m;
                visitor.SellLimit = random.Next(20, 81) * 1000m;
                TradingRelationships.RollVisit(this, visitor);
                TradingRelationships.Initialize(this, visitor);
                TradingDialogue.Assign(visitor);
                FillStock(visitor, catalog, random);
                visitor.InitialStock = new Dictionary<string, double>(visitor.Stock);
                if (premium)
                {
                    visitor.Departure = Math.Max(visitor.Departure, visitor.Arrival + PremiumMinimumStay(visitor));
                    visitor.BaseDeparture = visitor.Departure;
                }
            }
            if (premium) ApplyPremiumInvitationBenefits(visitor, catalog);
            visitor.LastRestockCycle = (int)Math.Floor(visitor.Arrival);
            // Cancel a competing itinerary before reserving the priority ship's map slot.
            if (displaced != null) ReturnDisplacedVoyage(displaced, cycle);
            decimal fee = premium ? PremiumInvitationCost(profile) : InvitationCost(profile);
            Balance -= fee;
            NextInvitationCycle = cycle + 7;
            LastInvitationNotice = null;
            Voyages.Add(new TradingVoyage { Visitor = visitor, WorldId = worldId, Invited = true,
                InvitationPaid = fee, InvitationCooldownEnd = NextInvitationCycle,
                FromQ = relocating ? fromQ : ExitPort.Q, FromR = relocating ? fromR : ExitPort.R,
                ToQ = port.Q, ToR = port.R, Start = cycle, Arrival = visitor.Arrival });
            message = InvitationText("SUCCESS", visitor.Name, TradingText.Argument(visitor.Arrival + 1, "0.0"));
            return true;
        }

        internal static string InvitationText(string key, params string[] args) =>
            TradingText.Ref("STRINGS.UI.STORAGENETWORK_TRADING.INVITE_" + key, args);

        internal static void ApplyPremiumInvitationBenefits(TradingSupplier visitor, IReadOnlyList<TradingGood> catalog)
        {
            if (!visitor.PremiumQuotaBoosted)
            {
                visitor.PremiumQuotaBoosted = true;
                visitor.BuyLimit *= 1.5m;
                visitor.BaseBuyLimit *= 1.5m;
                visitor.BaseSellLimit *= 1.5m;
                decimal fee = (10000m - TradingRelationships.Favor(visitor) * 80m) * 10m;
                visitor.SellLimit = Math.Max(visitor.SellLimit * 1.5m, visitor.Sold - visitor.RestoredSellBudget + fee * 2m);
            }
            // A visit receives this consignment once, including across saves and repeat charters.
            if (visitor.PremiumInvited) return;
            visitor.PremiumInvited = true;
            visitor.InitialStock = visitor.InitialStock ?? new Dictionary<string, double>();
            foreach (var good in catalog)
            {
                if (!visitor.InitialStock.TryGetValue(good.Id, out double initial))
                {
                    if (!visitor.Stock.TryGetValue(good.Id, out initial)) continue;
                }
                if (initial <= 0) continue;
                double increased = good.ByUnit ? Math.Ceiling(initial * 1.5) : Math.Floor(initial * 1500) / 1000;
                visitor.Stock.TryGetValue(good.Id, out double current);
                visitor.Stock[good.Id] = current + increased - initial;
                visitor.InitialStock[good.Id] = increased;
            }
        }

        private void MakeRoomForInvitedVisitor(TradingVoyage voyage, double cycle)
        {
            var docked = VisitorsAt(voyage.WorldId, cycle);
            if (docked.Count < MaximumVisitorsPerWorld) return;
            var normal = docked.Where(s => !Voyages.Any(v => v.Visitor?.Id == s.Id && v.Invited)).ToList();
            if (normal.Count == 0) normal = docked;
            var displaced = normal[new Random(unchecked(voyage.Visitor.Id * 7919)).Next(normal.Count)];
            displaced.Departure = cycle;
            RegisterMerchant(displaced);
            MerchantProfiles[MerchantKey(displaced)].LastDeparture = cycle;
            Suppliers.Remove(displaced);
            var departure = Voyages.Find(v => v.Visitor?.Id == displaced.Id);
            if (departure != null) BeginOutbound(departure, cycle);
        }
    }
}
