using System.Linq;
using StorageNetwork.Core;
using StorageNetwork.ProductionOrders;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static StorageNetwork.STRINGS;

namespace StorageNetwork.UI
{
    public sealed partial class StorageNetworkPanel
    {
        private void ShowOrderDiagnosis(ProductionOrderRecord record)
        {
            if (record == null) return;
            record = productionOrderService.Orders.FirstOrDefault(current => current.Key == record.Key) ?? record;
            CloseModal();
            modalRoot = CreateModalFrame(Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.ORDER_DIAGNOSIS), 700f, 510f, out GameObject body);
            AddModalText(body.transform, "#" + record.DisplayId + " " + record.ProductName, 14, FontStyles.Bold);
            RectTransform content = CreateModalScrollList(body.transform, 340f);
            TextMeshProUGUI status = AddModalText(content, StorageNetworkOrderTrackingRules.GetDetailLine(record,
                productionOrderService.GetMissingMaterialsSummary(record)), 12, FontStyles.Normal);
            status.textWrappingMode = TextWrappingModes.Normal;
            status.gameObject.GetComponent<LayoutElement>().preferredHeight = 60f;

            var missingMaterials = productionOrderService.GetMissingMaterials(record);
            foreach (var missing in missingMaterials)
            {
                GameObject row = AddHorizontalRow(content, 8f);
                row.GetComponent<LayoutElement>().preferredHeight = 44f;
                TextMeshProUGUI label = AddModalText(row.transform,
                    string.Format(Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.TRACKING_MISSING_MATERIAL_LINE), missing.Name,
                        GameUtil.GetFormattedMass(missing.Available), GameUtil.GetFormattedMass(missing.Required), GameUtil.GetFormattedMass(missing.Missing)),
                    11, FontStyles.Normal);
                label.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
                label.gameObject.GetComponent<LayoutElement>().preferredHeight = 40f;
                label.textWrappingMode = TextWrappingModes.Normal;
                string materialName = missing.Name;
                AddModalButton(row.transform, Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.ORDER_VIEW_STOCK), 94f, () => ShowMaterialStock(materialName));
            }
            if (missingMaterials.Count == 0)
                AddModalText(content, Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.ORDER_NO_MISSING_MATERIALS), 11, FontStyles.Normal);

            var assignments = record.QueueAssignments
                .Where(assignment => assignment != null && assignment.Fabricator != null)
                .ToList();
            foreach (var assignment in assignments)
            {
                ComplexFabricator fabricator = assignment.Fabricator;
                GameObject row = AddHorizontalRow(content, 8f);
                row.GetComponent<LayoutElement>().preferredHeight = 52f;
                TextMeshProUGUI label = AddModalText(row.transform,
                    fabricator.GetProperName() + "\n" + GetBuildingStateLabel(record, assignment), 11, FontStyles.Normal);
                label.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
                AddModalButton(row.transform, Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.ORDER_LOCATE_BUILDING), 72f, () =>
                {
                    if (fabricator == null) return;
                    Close();
                    FocusObject(fabricator.gameObject, 0f);
                });
                AddModalButton(row.transform, Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.BUILDING_SETTINGS_TITLE), 94f, () =>
                {
                    if (fabricator == null) return;
                    Storage storage = fabricator.inStorage ?? fabricator.GetComponent<Storage>();
                    if (storage == null) return;
                    CloseModal();
                    CloseHeaderWindow();
                    ShowSettings(storage);
                    if (productionSettingsRoot != null) productionSettingsRoot.transform.SetAsLastSibling();
                });
            }
            if (assignments.Count == 0)
                AddModalText(content, Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.ORDER_NO_EQUIPMENT), 11, FontStyles.Normal);

            GameObject footer = AddHorizontalRow(body.transform, 6f);
            AddModalButton(footer.transform, Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.ORDER_OPEN_ENROLLMENT), 112f, () =>
            {
                CloseModal();
                CloseHeaderWindow();
                Show();
                ShowEnrollableBuildingsDialog();
            });
            AddFooterSpacer(footer.transform);
            AddModalButton(footer.transform, Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.ORDER_REFRESH_DIAGNOSIS), 88f, () => ShowOrderDiagnosis(record));
            AddModalButton(footer.transform, Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.CLOSE), 80f, CloseModal);
            modalRoot.transform.SetAsLastSibling();
        }

        private void ShowMaterialStock(string materialName)
        {
            CloseModal();
            CloseHeaderWindow();
            CloseEnrollableWindow();
            CloseProductionSettingsPanel();
            mainSearchText = StorageNetworkTextFormatting.CleanDisplayName(materialName);
            mainSearchInput?.SetTextWithoutNotify(mainSearchText);
            mainSearchDebounce.Cancel();
            mainWorldFilterId = AllEnrollableWorldsFilterId;
            selectedCategoryKey = null;
            Show();
            RefreshStoragePanel(StoragePanelRefreshMode.Structure);
            if (currentSnapshot != null)
            {
                foreach (var storage in FilterStorageInfosBySearch(currentSnapshot.Storages))
                {
                    if (storage.Storage == null) continue;
                    expandedStorageTypes[StorageNetworkStorageDisplay.GetPrefabKey(storage.Storage)] = true;
                    expandedStorages[storage.Storage] = true;
                }
            }
            lastListSignature = null;
            RefreshStoragePanel(StoragePanelRefreshMode.Structure);
        }
    }
}
