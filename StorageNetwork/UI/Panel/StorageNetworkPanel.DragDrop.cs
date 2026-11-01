using System.Collections.Generic;
using System.Linq;
using StorageNetwork.Core;
using StorageNetwork.Services;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static StorageNetwork.STRINGS;

namespace StorageNetwork.UI
{
    public sealed partial class StorageNetworkPanel
    {
        private GameObject dragPreviewRoot;
        private Image dragPreviewIcon;
        private TextMeshProUGUI dragPreviewText;
        private Storage dragSourceStorage;
        private string dragSourceItemKey;
        private string dragSourceItemName;
        private GameObject dragSourceRepresentative;
        private bool dragActive;
        private string dragHoverCategory;
        private float dragHoverStarted;
        private float nextDragPreviewUpdate;
        private Storage dragPreviewTarget;
        private StorageDropTarget highlightedDragTarget;
        private readonly Vector3[] dragPreviewCorners = new Vector3[4];
        private readonly List<StorageDropArea> storageDropAreas = new List<StorageDropArea>();
        private readonly List<CategoryDropArea> categoryDropAreas = new List<CategoryDropArea>();

        private bool IsDraggingItem => dragSourceStorage != null && !string.IsNullOrEmpty(dragSourceItemKey);

        private void RegisterItemDragSource(GameObject row, Storage storage, string itemKey, string itemName, GameObject representative)
        {
            if (row == null || storage == null || string.IsNullOrEmpty(itemKey))
            {
                return;
            }

            StorageItemDragSource dragSource = row.GetComponent<StorageItemDragSource>() ?? row.AddComponent<StorageItemDragSource>();
            dragSource.Bind(this, storage, itemKey, itemName, representative);
        }

        private void RegisterStorageDropTarget(GameObject row, Storage storage)
        {
            if (row == null || storage == null)
            {
                return;
            }

            StorageDropTarget dropTarget = row.GetComponent<StorageDropTarget>() ?? row.AddComponent<StorageDropTarget>();
            dropTarget.Bind(this, storage);

            RectTransform rect = row.GetComponent<RectTransform>();
            if (rect != null)
            {
                storageDropAreas.Add(new StorageDropArea(rect, storage));
            }
        }

        private void RegisterCategoryDropTarget(GameObject button, string categoryKey)
        {
            if (button == null || string.IsNullOrEmpty(categoryKey))
            {
                return;
            }

            StorageCategoryDropTarget dropTarget = button.GetComponent<StorageCategoryDropTarget>() ?? button.AddComponent<StorageCategoryDropTarget>();
            dropTarget.Bind(this, categoryKey);

            RectTransform rect = button.GetComponent<RectTransform>();
            if (rect != null)
            {
                categoryDropAreas.Add(new CategoryDropArea(rect, categoryKey));
            }
        }

        private void BeginItemDrag(Storage storage, string itemKey, string itemName, GameObject representative)
        {
            dragSourceStorage = storage;
            dragSourceItemKey = itemKey;
            dragSourceItemName = itemName;
            dragSourceRepresentative = representative;
            dragActive = true;
            dragHoverCategory = null;
            nextDragPreviewUpdate = 0f;
            EnsureDragPreview();
            dragPreviewRoot.SetActive(true);
            dragPreviewText.text = itemName;
            StorageNetworkStorageDisplay.SetStoredItemIcon(dragPreviewIcon, representative);
            UpdateDragPreviewPosition(KInputManager.GetMousePos());
        }

        private void UpdateItemDrag(Vector2 screenPosition)
        {
            if (dragPreviewRoot == null || !dragPreviewRoot.activeSelf)
            {
                return;
            }

            UpdateDragPreviewPosition(screenPosition);
            SelectCategoryAt(screenPosition);
            Storage target = FindStorageDropTargetAt(screenPosition);
            if (target != dragPreviewTarget || Time.unscaledTime >= nextDragPreviewUpdate)
            {
                dragPreviewTarget = target;
                nextDragPreviewUpdate = Time.unscaledTime + 0.15f;
                string hint = Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.DRAG_TRANSFER_HINT);
                bool allowed = true;
                if (target != null)
                {
                    allowed = TryGetManualTransferAmount(dragSourceStorage, dragSourceItemKey, target, out float amount, out string reason);
                    if (allowed)
                    {
                        hint = string.Format(Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.DRAG_TRANSFER_PREVIEW),
                            GameUtil.GetFormattedMass(amount), GameUtil.GetFormattedMass(Mathf.Max(0f, target.RemainingCapacity())));
                    }
                    else
                    {
                        hint = reason;
                    }
                }
                dragPreviewText.text = dragSourceItemName + "\n" + hint;
                dragPreviewText.color = allowed ? Color.white : new Color(1f, 0.65f, 0.60f);
                UpdateDropTargetHighlight(target, allowed);
            }
        }

        private void CompleteItemDrag(Vector2 screenPosition)
        {
            if (!dragActive)
            {
                return;
            }

            Storage target = FindStorageDropTargetAt(screenPosition);
            if (target != null)
            {
                TryDropDraggedItem(target);
            }

            CancelItemDrag();
        }

        private void CancelItemDrag()
        {
            if (dragPreviewRoot != null)
            {
                dragPreviewRoot.SetActive(false);
            }

            dragSourceStorage = null;
            dragSourceItemKey = null;
            dragSourceItemName = null;
            dragSourceRepresentative = null;
            dragActive = false;
            dragHoverCategory = null;
            dragPreviewTarget = null;
            UpdateDropTargetHighlight(null, false);
        }

        private void UpdatePanelDrag()
        {
            UpdateOperationToast();
            if (!dragActive)
            {
                return;
            }

            if (dragSourceStorage == null || windowRect == null || !windowRect.gameObject.activeInHierarchy)
            {
                CancelItemDrag();
                return;
            }
            Vector2 mousePosition = KInputManager.GetMousePos();
            UpdateItemDrag(mousePosition);
            if (Input.GetMouseButtonUp(0))
            {
                CompleteItemDrag(mousePosition);
            }
        }

        private void TryDropDraggedItem(Storage targetStorage)
        {
            Storage source = dragSourceStorage;
            string itemKey = dragSourceItemKey;
            string itemName = dragSourceItemName;
            if (!TryGetManualTransferAmount(source, itemKey, targetStorage, out float amount, out string reason))
            {
                ShowOperationToast(reason);
                return;
            }
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            {
                ShowAmountDialog(Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.TRANSFER_AMOUNT_TITLE), itemName,
                    string.Format(Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.TARGET_PREFIX), targetStorage.GetProperName()),
                    amount, requested => TransferSelectedItem(source, itemKey, targetStorage, requested));
                return;
            }
            TransferSelectedItem(source, itemKey, targetStorage, amount);
        }

        private static bool TryGetManualTransferAmount(Storage source, string itemKey, Storage target, out float amount, out string reason)
        {
            List<GameObject> items = FindStoredItems(source, itemKey);
            return TryGetManualTransferAmount(source, items.FirstOrDefault(), GetStoredItemsMass(items), target, out amount, out reason);
        }

        private static bool TryGetManualTransferAmount(Storage source, GameObject representative, float sourceMass, Storage target, out float amount, out string reason)
        {
            amount = 0f;
            reason = Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.TRANSFER_UNAVAILABLE);
            if (source == null || target == null) return false;
            if (source == target)
            {
                reason = Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.TRANSFER_SAME_STORAGE);
                return false;
            }
            if (!StorageNetworkStorageRules.IsModStorageOnline(source) || !StorageNetworkStorageRules.IsModStorageOnline(target))
            {
                reason = Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.TRANSFER_OFFLINE);
                return false;
            }
            // Dragging also supports enrolled ordinary containers and production buffers.
            if (!StorageNetworkMembership.IsCollectableStorage(target) ||
                StorageNetworkStorageRules.IsMinionStorage(target) ||
                StorageNetworkStorageRules.IsPowerStorageServer(target) ||
                StorageNetworkStorageRules.IsParticleStorageServer(target) ||
                StorageNetworkStorageRules.HasPowerPortTag(target) ||
                StorageNetworkStorageRules.HasParticlePortTag(target) ||
                !StorageTargetSelector.IsStorageReachableFromWorld(target, StorageNetworkWorldUtility.GetObjectWorldId(source.gameObject)))
                return false;
            if (representative == null || !GetStoredItemTag(representative).IsValid)
            {
                reason = Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.TRANSFER_SOURCE_EMPTY);
                return false;
            }
            if (!StorageTargetSelector.CanManuallyStoreItem(target, representative))
            {
                reason = Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.TRANSFER_INCOMPATIBLE);
                return false;
            }
            if (sourceMass <= PICKUPABLETUNING.MINIMUM_PICKABLE_AMOUNT)
            {
                reason = Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.TRANSFER_SOURCE_EMPTY);
                return false;
            }
            amount = Mathf.Min(sourceMass, Mathf.Max(0f, target.RemainingCapacity()));
            if (amount <= PICKUPABLETUNING.MINIMUM_PICKABLE_AMOUNT)
            {
                reason = Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.TARGET_NOT_ENOUGH_CAPACITY);
                return false;
            }
            reason = null;
            return true;
        }

        private void UpdateDropTargetHighlight(Storage target, bool allowed)
        {
            StorageDropTarget next = null;
            if (target != null)
                foreach (StorageDropArea area in storageDropAreas)
                    if (area.Storage == target && area.Rect != null && area.Rect.gameObject.activeInHierarchy)
                    {
                        next = area.Rect.GetComponent<StorageDropTarget>();
                        break;
                    }
            if (highlightedDragTarget != next)
            {
                if (highlightedDragTarget != null) highlightedDragTarget.SetHighlight(false, false);
                highlightedDragTarget = next;
            }
            if (highlightedDragTarget != null) highlightedDragTarget.SetHighlight(true, allowed);
        }

        private void SelectCategoryDuringDrag(string categoryKey)
        {
            if (!IsDraggingItem || string.IsNullOrEmpty(categoryKey) || selectedCategoryKey == categoryKey)
            {
                return;
            }

            selectedCategoryKey = categoryKey;
            selectedItemStorage = null;
            selectedItemKey = null;
            lastListSignature = null;
            RefreshStoragePanel(StoragePanelRefreshMode.Structure);

            if (dragPreviewRoot != null)
            {
                dragPreviewRoot.transform.SetAsLastSibling();
            }
        }

        private void SelectCategoryAt(Vector2 screenPosition)
        {
            if (!IsDraggingItem)
            {
                return;
            }

            for (int i = categoryDropAreas.Count - 1; i >= 0; i--)
            {
                CategoryDropArea area = categoryDropAreas[i];
                if (area.Rect == null || !area.Rect.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (RectTransformUtility.RectangleContainsScreenPoint(area.Rect, screenPosition))
                {
                    if (dragHoverCategory != area.CategoryKey)
                    {
                        dragHoverCategory = area.CategoryKey;
                        dragHoverStarted = Time.unscaledTime;
                    }
                    else if (Time.unscaledTime - dragHoverStarted >= 0.4f)
                    {
                        SelectCategoryDuringDrag(area.CategoryKey);
                    }
                    return;
                }
            }
            dragHoverCategory = null;
        }

        private void ClearStorageDropAreas()
        {
            storageDropAreas.Clear();
            categoryDropAreas.Clear();
        }

        private void RebuildStorageDropAreasFromActiveRows()
        {
            ClearStorageDropAreas();
            if (listContent != null)
            {
                foreach (StorageDropTarget target in listContent.GetComponentsInChildren<StorageDropTarget>(false))
                {
                    RectTransform rect = target.GetComponent<RectTransform>();
                    if (rect != null && target.Storage != null)
                    {
                        storageDropAreas.Add(new StorageDropArea(rect, target.Storage));
                    }
                }
            }

            if (categoryContent != null)
            {
                foreach (StorageCategoryDropTarget target in categoryContent.GetComponentsInChildren<StorageCategoryDropTarget>(false))
                {
                    RectTransform rect = target.GetComponent<RectTransform>();
                    if (rect != null && !string.IsNullOrEmpty(target.CategoryKey))
                    {
                        categoryDropAreas.Add(new CategoryDropArea(rect, target.CategoryKey));
                    }
                }
            }
        }

        private Storage FindStorageDropTargetAt(Vector2 screenPosition)
        {
            if (listScrollRect?.viewport != null && !ContainsScreenPoint(listScrollRect.viewport, screenPosition)) return null;
            for (int i = storageDropAreas.Count - 1; i >= 0; i--)
            {
                StorageDropArea area = storageDropAreas[i];
                if (area.Storage == null || area.Rect == null || !area.Rect.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (RectTransformUtility.RectangleContainsScreenPoint(area.Rect, screenPosition))
                {
                    return area.Storage;
                }
            }

            return null;
        }

        private void EnsureDragPreview()
        {
            if (dragPreviewRoot != null)
            {
                return;
            }

            dragPreviewRoot = CreatePlainImage("DragPreview", transform, new Color(0.18f, 0.20f, 0.24f, 0.92f));
            RectTransform rect = dragPreviewRoot.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(360f, 76f);
            dragPreviewRoot.transform.SetAsLastSibling();
            dragPreviewRoot.AddComponent<CanvasGroup>().blocksRaycasts = false;

            HorizontalLayoutGroup layout = dragPreviewRoot.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 3, 3);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            GameObject iconObject = new GameObject("Icon");
            iconObject.transform.SetParent(dragPreviewRoot.transform, false);
            iconObject.AddComponent<RectTransform>();
            LayoutElement iconLayout = iconObject.AddComponent<LayoutElement>();
            iconLayout.preferredWidth = 22f;
            iconLayout.preferredHeight = 22f;
            dragPreviewIcon = iconObject.AddComponent<Image>();
            dragPreviewIcon.raycastTarget = false;
            dragPreviewIcon.preserveAspect = true;

            dragPreviewText = CreateText("Text", dragPreviewRoot.transform, string.Empty, 12, TextAlignmentOptions.MidlineLeft);
            dragPreviewText.color = Color.white;
            dragPreviewText.textWrappingMode = TextWrappingModes.Normal;
            dragPreviewText.overflowMode = TextOverflowModes.Ellipsis;
            dragPreviewText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            dragPreviewRoot.SetActive(false);
        }

        private void UpdateDragPreviewPosition(Vector2 screenPosition)
        {
            if (dragPreviewRoot == null)
            {
                return;
            }

            RectTransform rect = dragPreviewRoot.GetComponent<RectTransform>();
            rect.position = screenPosition + new Vector2(18f, -18f);
            rect.GetWorldCorners(dragPreviewCorners);
            float offsetX = dragPreviewCorners[2].x > Screen.width
                ? Screen.width - dragPreviewCorners[2].x
                : Mathf.Max(0f, -dragPreviewCorners[0].x);
            float offsetY = dragPreviewCorners[0].y < 0f
                ? -dragPreviewCorners[0].y
                : Mathf.Min(0f, Screen.height - dragPreviewCorners[2].y);
            rect.position += new Vector3(offsetX, offsetY, 0f);
        }

        private sealed class StorageItemDragSource : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            private StorageNetworkPanel panel;
            private Storage storage;
            private string itemKey;
            private string itemName;
            private GameObject representative;

            public void Bind(StorageNetworkPanel owner, Storage sourceStorage, string sourceItemKey, string sourceItemName, GameObject sourceRepresentative)
            {
                panel = owner;
                storage = sourceStorage;
                itemKey = sourceItemKey;
                itemName = sourceItemName;
                representative = sourceRepresentative;
            }

            public void OnBeginDrag(PointerEventData eventData)
            {
                if (eventData.button == PointerEventData.InputButton.Left)
                    panel?.BeginItemDrag(storage, itemKey, itemName, representative);
            }

            public void OnDrag(PointerEventData eventData)
            {
                panel?.UpdateItemDrag(eventData.position);
            }

            public void OnEndDrag(PointerEventData eventData)
            {
                panel?.CompleteItemDrag(eventData.position);
            }
        }

        private sealed class StorageDropTarget : MonoBehaviour
        {
            private Storage storage;
            private Image background;
            private Color originalColor;
            private bool highlighted;

            public Storage Storage => storage;

            public void Bind(StorageNetworkPanel owner, Storage targetStorage)
            {
                storage = targetStorage;
                background = GetComponent<Image>();
                if (background != null)
                {
                    originalColor = background.color;
                }
            }

            public void SetHighlight(bool active, bool allowed)
            {
                if (background == null) return;
                if (active)
                {
                    if (!highlighted) originalColor = background.color;
                    background.color = allowed ? new Color(0.66f, 0.84f, 0.69f, 1f) : new Color(0.91f, 0.67f, 0.62f, 1f);
                }
                else if (highlighted)
                {
                    background.color = originalColor;
                }
                highlighted = active;
            }
        }

        private sealed class StorageCategoryDropTarget : MonoBehaviour
        {
            private string categoryKey;

            public string CategoryKey => categoryKey;

            public void Bind(StorageNetworkPanel owner, string key)
            {
                categoryKey = key;
            }

        }

        private readonly struct StorageDropArea
        {
            public StorageDropArea(RectTransform rect, Storage storage)
            {
                Rect = rect;
                Storage = storage;
            }

            public RectTransform Rect { get; }

            public Storage Storage { get; }
        }

        private readonly struct CategoryDropArea
        {
            public CategoryDropArea(RectTransform rect, string categoryKey)
            {
                Rect = rect;
                CategoryKey = categoryKey;
            }

            public RectTransform Rect { get; }

            public string CategoryKey { get; }
        }
    }
}

