using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using StorageNetwork.API;
using StorageNetwork.Trading;
using UnityEngine;

namespace StorageNetworkTrading.UI
{
    // Runtime projection of the saved voyage: registered in the real ClusterGrid.
    // No UI cards, custom mesh, movement interpolation, or meteor gameplay events.
    internal sealed class TradingMerchantClusterEntity : ClusterGridEntity, ISidescreenButtonControl
    {
        internal TradingVoyage Voyage;
        // AxialI's constructor takes (R, Q), unlike the saved voyage's Q/R fields.
        internal static AxialI FromCoordinates(int q, int r) => new AxialI { Q = q, R = r };
        private ClusterTraveler traveler;
        private ClusterDestinationSelector selector;
        private double legStart = double.NaN;
        private AxialI legDestination;
        private bool registered;
        private string displayedName;
        private readonly List<AnimConfig> animations = new List<AnimConfig>();

        internal bool IdentityKnown => ClusterGrid.Instance != null && ClusterGrid.Instance.IsValidCell(Location) &&
            ClusterGrid.Instance.GetCellRevealLevel(Location) == ClusterRevealLevel.Visible;
        public override string Name => IdentityKnown ? TradingText.Render(Voyage?.Visitor?.Name ?? "") :
            TradingText.Render(TradingText.Ref("STRINGS.UI.STORAGENETWORK_TRADING.STARMAP_UNKNOWN"));
        public override EntityLayer Layer => EntityLayer.Payload;
        public override List<AnimConfig> AnimConfigs => animations;
        public override bool IsVisible => Voyage != null;
        public override ClusterRevealLevel IsVisibleInFOW => ClusterRevealLevel.Peeked;
        public override bool ShowName() => IdentityKnown;
        public override bool SpaceOutInSameHex() => true;
        public override bool KeepRotationWhenSpacingOutInHex() => true;
        public override bool ShowPath() => IdentityKnown && m_selectable != null && m_selectable.IsSelected;
        public override Sprite GetUISprite() => IdentityKnown ? base.GetUISprite() :
            Def.GetUISpriteFromMultiObjectAnim(Assets.GetAnim("shower_question_mark_kanim"), "idle");
        public override void OnClusterMapIconShown(ClusterRevealLevel levelUsed)
        {
            // The native Peeked prefab skips onClustermapVisualizerAnimCreated.
            // Tint its question mark after the native visualizer creates it.
            var controller = ClusterMapScreen.Instance?.GetEntityVisAnim(this)?.GetFirstAnimController();
            if (controller != null) controller.TintColour = MerchantColor(Voyage?.Visitor?.Specialty);
            RefreshDescription();
        }
        public override bool ShowProgressBar() => ShowPath() && traveler != null && traveler.IsTraveling();
        public override float GetProgress() => traveler != null ? traveler.GetMoveProgress() : 0;
        public override void onClustermapVisualizerAnimCreated(KBatchedAnimController controller, AnimConfig config)
        {
            controller.TintColour = MerchantColor(Voyage?.Visitor?.Specialty);
        }

        private static Color MerchantColor(string specialty)
        {
            switch (specialty)
            {
                case "Food": return new Color(.55f, 1f, .65f);
                case "Metal": return new Color(.55f, .8f, 1f);
                case "Seed": return new Color(.8f, 1f, .4f);
                case "Equipment": return new Color(.85f, .65f, 1f);
                case "Liquid": return new Color(.4f, .9f, 1f);
                case "Gas": return new Color(.5f, 1f, .9f);
                case "Industrial": return new Color(1f, .6f, .5f);
                default: return new Color(1f, .78f, .45f);
            }
        }

        internal static TradingMerchantClusterEntity Create(Transform parent, TradingVoyage voyage)
        {
            var template = EntityTemplates.CreateEntity("StorageNetworkTradingMerchant_" + voyage.Visitor.Id,
                TradingText.Render(voyage.Visitor.Name));
            // CreateEntity builds a template; KInstantiate supplies the runtime ID,
            // tracker registration, tags and instantiate callbacks expected by native menus.
            var go = Util.KInstantiate(template, parent.gameObject);
            UnityEngine.Object.Destroy(template);
            go.transform.SetParent(parent, false);
            go.AddOrGet<StateMachineController>();
            go.AddOrGet<InfoDescription>();
            var destination = go.AddOrGet<ClusterDestinationSelector>();
            destination.assignable = false;
            destination.canNavigateFogOfWar = true;
            // Native validation only recognizes revealed asteroids. ApplyLeg validates
            // against the actual destination WorldContainer, including unexplored worlds.
            destination.requireAsteroidDestination = false;
            destination.requireLaunchPadOnAsteroidDestination = false;
            destination.shouldPointTowardsPath = true;
            var travel = go.AddOrGet<ClusterTraveler>();
            travel.revealsFogOfWarAsItTravels = false;
            travel.quickTravelToAsteroidIfInOrbit = false;
            var entity = go.AddOrGet<TradingMerchantClusterEntity>();
            entity.Voyage = voyage;
            entity.traveler = travel;
            entity.selector = destination;
            entity.animations.Add(new AnimConfig { animFile = Assets.GetAnim("rocket01_kanim"),
                initialAnim = "idle_loop", playMode = KAnim.PlayMode.Loop });
            travel.getSpeedCB = entity.Speed;
            travel.getCanTravelCB = _ => entity.Voyage != null && StorageNetworkTradingState.Cycle < entity.Voyage.Arrival;
            entity.ApplyLeg(true);
            go.SetActive(true);
            return entity;
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            registered = true;
            // ClusterMapSelectTool rejects targets that resolve to a colony grid cell.
            // Use world coordinates so the SaveGame parent's position cannot affect this.
            transform.position = new Vector3(-10000f, -10000f, 0f);
            RefreshDescription();
        }

        internal void Synchronize(TradingVoyage voyage)
        {
            Voyage = voyage;
            ApplyLeg(false);
            RefreshDescription();
        }

        private void ApplyLeg(bool initial)
        {
            var target = ClusterManager.Instance.GetWorld(Voyage.WorldId)?.GetComponent<AsteroidGridEntity>();
            var exit = StorageNetworkTradingState.Instance?.Market?.ExitPort;
            if (Voyage.Outbound ? exit == null : target == null) return;
            AxialI to = Voyage.Outbound ? FromCoordinates(exit.Q, exit.R) : target.Location;
            Voyage.ToQ = to.Q; Voyage.ToR = to.R;
            if (!initial && legStart == Voyage.Start && legDestination == to)
            {
                // Market arrival and native movement share a deadline, including large time jumps.
                if (StorageNetworkTradingState.Cycle >= Voyage.Arrival)
                {
                    var end = to;
                    if (Location != end) Location = end;
                    if (selector.GetDestination() != end) selector.SetDestination(end);
                }
                return;
            }
            legStart = Voyage.Start;
            legDestination = to;
            var grid = ClusterGrid.Instance;
            AxialI from = ClosestValid(FromCoordinates(Voyage.FromQ, Voyage.FromR));
            Voyage.FromQ = from.Q; Voyage.FromR = from.R;
            Voyage.ToQ = to.Q; Voyage.ToR = to.R;
            var path = grid.GetPath(from, to, selector);
            AxialI current = from;
            if (path != null && path.Count > 0)
            {
                int completed = Mathf.Clamp((int)Math.Floor(Voyage.Progress(StorageNetworkTradingState.Cycle) * path.Count), 0, path.Count);
                if (completed > 0) current = path[completed - 1];
            }
            if (initial) m_location = current;
            else Location = current;
            selector.SetDestination(to);
        }

        private static AxialI ClosestValid(AxialI requested)
        {
            var grid = ClusterGrid.Instance;
            if (grid.IsValidCell(requested)) return requested;
            return grid.cellContents.Keys.OrderBy(c => (c.ToWorld() - requested.ToWorld()).sqrMagnitude)
                .ThenBy(c => c.Q).ThenBy(c => c.R).First();
        }

        private float Speed()
        {
            double remaining = Voyage.Arrival - StorageNetworkTradingState.Cycle;
            if (remaining <= 0 || traveler.CurrentPath == null) return 0;
            // Native speed is hexes per cycle. Account for a partially completed hex.
            return (float)(Math.Max(0, traveler.CurrentPath.Count - traveler.GetMoveProgress()) / remaining);
        }

        private void RefreshDescription()
        {
            string name = Name;
            if (displayedName != name && m_selectable != null)
            {
                displayedName = name;
                m_selectable.SetName(name);
                ClusterNameDisplayScreen.Instance?.UpdateName(this);
            }
            double cycle = StorageNetworkTradingState.Cycle;
            string key = Voyage.WaitingForDestination ? "WAITING_ROUTE" : Voyage.Outbound ? "OUTBOUND" : cycle < Voyage.Arrival ? "INBOUND" : "DOCKED";
            double remaining = Voyage.Outbound || cycle < Voyage.Arrival ? Voyage.Arrival - cycle : Voyage.Visitor.Departure - cycle;
            GetComponent<InfoDescription>().description = !IdentityKnown ?
                TradingText.Render(TradingText.Ref("STRINGS.UI.STORAGENETWORK_TRADING.STARMAP_UNKNOWN_DESCRIPTION")) : TradingText.Render(TradingText.Ref(
                "STRINGS.UI.STORAGENETWORK_TRADING.STARMAP_" + key, DetailValue(Voyage.Visitor.Name, "753D69"),
                DetailValue(StorageNetworkInventoryAccess.GetWorldName(Voyage.WorldId), "245C87"),
                DetailValue(TradingText.Argument(Math.Max(0, remaining), "0.0"), "805315")));
            if (IdentityKnown)
            {
                var supplier = Voyage.Visitor;
                bool local = StorageNetworkTradingState.Instance.Market.IsVisiting(supplier,
                    StorageNetworkTradingState.TradeWorldId(StorageNetworkUiAccess.CurrentWorldId), cycle) &&
                    StorageNetworkInventoryAccess.HasOnlineCoreInWorld(StorageNetworkUiAccess.CurrentWorldId);
                string details = TradingText.Render(TradingText.Ref("STRINGS.UI.STORAGENETWORK_TRADING.STARMAP_DETAILS",
                    DetailValue(TradingText.Argument(supplier.Id), "666666"),
                    DetailValue(StorageNetworkTradingState.SpecialtyName(supplier), "245C87"),
                    DetailValue(TradingText.Argument(supplier.Stock.Count(p => p.Value > 0)), "28684B"),
                    DetailValue(TradingText.Argument(Math.Max(0m, TradingMarket.RemainingBuyBudget(supplier)), "N1"), TradingMarket.RemainingBuyBudget(supplier) > 0 ? "28684B" : "A63D32"),
                    DetailValue(TradingText.Argument(Math.Max(0m, TradingMarket.RemainingSellBudget(supplier)), "N1"), TradingMarket.RemainingSellBudget(supplier) > 0 ? "28684B" : "A63D32"),
                    DetailValue(TradingText.Argument(TradingRelationships.Favor(supplier), "0.#"), "753D69"),
                    DetailValue(TradingText.Ref("STRINGS.UI.STORAGENETWORK_TRADING.STARMAP_" + (local ? "CAN_TRADE" : "CANNOT_TRADE")), local ? "28684B" : "A63D32")));
                GetComponent<InfoDescription>().description += "\n\n" + StyleDetailHeadings(details);
                if (!Voyage.Outbound && !Voyage.WaitingForDestination)
                    GetComponent<InfoDescription>().description += "\n\n" + StyleDetailHeadings(TradingText.Render(TradingText.Ref(
                        "STRINGS.UI.STORAGENETWORK_TRADING.STARMAP_SCHEDULE", DetailValue(TradingText.Argument(supplier.Arrival + 1, "0.0"), "805315"),
                        DetailValue(TradingText.Argument(supplier.Departure + 1, "0.0"), "805315"))));
            }
            if (m_selectable != null && m_selectable.IsSelected && DetailsScreen.Instance != null)
                DetailsScreen.Instance.Refresh(gameObject);
        }

        private static string DetailValue(string value, string color) =>
            "<color=#" + color + ">" + TradingText.Render(value) + "</color>";

        private static string StyleDetailHeadings(string text) =>
            text.Replace("<b>", "<b><color=#753D69>").Replace("</b>", "</color></b>");

        protected override void OnCleanUp()
        {
            if (registered && ClusterGrid.Instance != null) base.OnCleanUp();
            registered = false;
        }

        public string SidescreenButtonText => TradingText.Render(TradingText.Ref("STRINGS.UI.STORAGENETWORK_TRADING.STARMAP_TRADE"));
        public string SidescreenButtonTooltip => SidescreenButtonInteractable() ? SidescreenButtonText :
            TradingText.Render(TradingText.Ref("STRINGS.UI.STORAGENETWORK_TRADING.STARMAP_NOT_DOCKED"));
        public bool SidescreenEnabled() => IdentityKnown && Voyage != null;
        public bool SidescreenButtonInteractable() => IdentityKnown && Voyage != null && !Voyage.WaitingForDestination && StorageNetworkTradingState.Instance != null &&
            StorageNetworkTradingState.Instance.Market.IsVisiting(Voyage.Visitor,
                StorageNetworkTradingState.TradeWorldId(StorageNetworkUiAccess.CurrentWorldId), StorageNetworkTradingState.Cycle);
        public void OnSidescreenButtonPressed()
        {
            if (SidescreenButtonInteractable()) TradingPanel.ShowNativeTradingSupplier(Voyage.Visitor.Id);
        }
        public void SetButtonTextOverride(ButtonMenuTextOverride textOverride) { }
        public int HorizontalGroupID() => -1;
        public int ButtonSideScreenSortOrder() => 20;
    }

    [HarmonyPatch(typeof(ClusterMapScreen), nameof(ClusterMapScreen.GetRevealLevel))]
    internal static class TradingMerchantFogIconPatch
    {
        private static void Postfix(ClusterGridEntity entity, ref ClusterRevealLevel __result)
        {
            // Peeked uses the native unknown-object prefab. Hidden cells still show
            // a mysterious contact, without revealing the cell or the merchant's identity.
            if (entity is TradingMerchantClusterEntity merchant && !merchant.IdentityKnown)
                __result = ClusterRevealLevel.Peeked;
        }
    }

    [HarmonyPatch(typeof(ClusterMapSelectTool), nameof(ClusterMapSelectTool.Select))]
    internal static class TradingMerchantDetailsSelectionPatch
    {
        private static void Postfix(KSelectable new_selected)
        {
            if (new_selected == null || !new_selected.IsSelected ||
                new_selected.GetComponent<TradingMerchantClusterEntity>() == null) return;
            var details = DetailsScreen.Instance;
            if (details == null) return;
            // Refresh alone only changes content. Show the native details screen
            // after the select tool and RootMenu have completed their normal selection events.
            details.Refresh(new_selected.gameObject);
            details.Show();
        }
    }
}
