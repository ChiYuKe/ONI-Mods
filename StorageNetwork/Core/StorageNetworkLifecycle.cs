using StorageNetwork.API;
using StorageNetwork.Components;
using StorageNetwork.ModConfig;
using StorageNetwork.ProductionOrders;
using StorageNetwork.Services;
using StorageNetwork.UI;
using StorageNetwork.UI.Overlays;

namespace StorageNetwork.Core
{
    /// <summary>
    /// Centralizes runtime-only cleanup so static state does not leak between save games.
    /// </summary>
    public static class StorageNetworkLifecycle
    {
        public static void ResetRuntimeState()
        {
            StorageNetworkPanel.ResetRuntimeState();
            API.StorageNetworkUiAccess.ResetRightClickGesture();
            StorageNetworkLiquidOutputPortSideScreen.ResetRuntimeStyles();
            ModConfigDialog.ResetRuntimeState();
            StorageSceneRegistry.ResetRuntimeState();
            StorageSceneCollector.ResetRuntimeState();
            ProductionOrderService.ResetRuntimeState();
            StorageNetworkWorldPanelRegistry.ResetRuntimeState();
            StorageNetworkWorldTextPanel.ResetRuntimeState();
            StorageNetworkConnectionActivity.ResetRuntimeState();
            StorageNetworkConnectionOverlay.ResetRuntimeState();
            StorageNetworkModInfoResolver.ResetRuntimeState();
            StorageNetworkInterfaceResolver.ResetRuntimeState();
            StorageNetworkInputTargetReservationService.ResetRuntimeState();
            StorageNetworkFarmingSupplyService.ResetRuntimeState();
            StorageNetworkRocketRelayService.ResetRuntimeState();
            StorageNetworkPowerService.InvalidateAggregate();
            StorageNetworkPowerOverlayBattery.ResetRuntimeState();
            StorageNetworkEngravingDisk.ResetRuntimeState();
            StorageNetworkFluidStorageCompactor.ResetRuntimeState();
            StorageTargetSelector.ResetRuntimeState();
            StorageNetworkPerformanceCounters.ResetRuntimeState();
            StorageNetworkFrameProfileTool.ResetRuntimeState();
            StorageNetworkRecipeHeatProfile.ResetRuntimeState();
        }
    }
}
