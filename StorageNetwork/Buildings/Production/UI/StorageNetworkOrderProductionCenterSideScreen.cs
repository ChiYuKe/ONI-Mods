using System.Linq;
using StorageNetwork.Components;
using StorageNetwork.Core;
using StorageNetwork.Services;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Loc = StorageNetwork.STRINGS;

namespace StorageNetwork.UI
{
    public sealed class StorageNetworkOrderProductionCenterSideScreen : SideScreenContent
    {
        private const float BodyWidth = 280f;
        private const float FallbackBodyHeight = 360f;

        private static Sprite progressFillSprite;
        private StorageNetworkOrderProductionCenter center;
        private Transform root;
        private KButton engraveButton;
        private KButton orderButton;
        private readonly TextMeshProUGUI[] slotLabels = new TextMeshProUGUI[3];
        private readonly KButton[] slotButtons = new KButton[3];
        private readonly TextMeshProUGUI[] slotButtonLabels = new TextMeshProUGUI[3];
        private readonly GameObject[] prefabProgressRows = new GameObject[3];
        private readonly KImage[] prefabProgressFills = new KImage[3];
        private readonly KImage[] prefabProgressIcons = new KImage[3];
        private float refreshTimer;
        private bool forceLiveRefresh = true;
        private string lastLocaleCode;
        private readonly string[] slotTooltipTexts = new string[3];
        private readonly ComplexRecipe[] progressRecipes = new ComplexRecipe[3];

        protected override void OnCmpEnable()
        {
            base.OnCmpEnable();
            forceLiveRefresh = true;
            refreshTimer = 0.5f;
        }

        public StorageNetworkOrderProductionCenterSideScreen()
        {
            titleKey = "STRINGS.UI.STORAGE_NETWORK.ORDER_PRODUCTION_CENTER_TITLE";
            CheckShouldShowTopTitle = () => false;
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            EnsureBuilt();
        }

        public override bool IsValidForTarget(GameObject target)
        {
            return target != null && target.GetComponent<StorageNetworkOrderProductionCenter>() != null;
        }

        public override void SetTarget(GameObject target)
        {
            base.SetTarget(target);
            forceLiveRefresh = true;
            center = target != null ? target.GetComponent<StorageNetworkOrderProductionCenter>() : null;
            EnsureBuilt();
            Refresh();
        }

        public override void ClearTarget()
        {
            center = null;
            forceLiveRefresh = true;
            System.Array.Clear(slotTooltipTexts, 0, slotTooltipTexts.Length);
            System.Array.Clear(progressRecipes, 0, progressRecipes.Length);
            base.ClearTarget();
        }

        public void Update()
        {
            if (center == null)
            {
                return;
            }

            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer < 0.5f)
            {
                return;
            }

            refreshTimer = 0f;
            RefreshPrefabPanel();
        }

        public override int GetSideScreenSortOrder()
        {
            return 25;
        }

        private void Build()
        {
            RectTransform screenRect = gameObject.GetComponent<RectTransform>() ?? gameObject.AddComponent<RectTransform>();
            screenRect.anchorMin = new Vector2(0f, 1f);
            screenRect.anchorMax = new Vector2(1f, 1f);
            screenRect.pivot = new Vector2(0.5f, 1f);
            screenRect.offsetMin = Vector2.zero;
            screenRect.offsetMax = Vector2.zero;

            LayoutElement screenLayout = gameObject.GetComponent<LayoutElement>() ?? gameObject.AddComponent<LayoutElement>();
            screenLayout.minHeight = 0f;
            screenLayout.preferredHeight = -1f;
            screenLayout.flexibleWidth = 1f;

            VerticalLayoutGroup screenGroup = gameObject.GetComponent<VerticalLayoutGroup>() ?? gameObject.AddComponent<VerticalLayoutGroup>();
            screenGroup.childControlWidth = true;
            screenGroup.childControlHeight = true;
            screenGroup.childForceExpandWidth = true;
            screenGroup.childForceExpandHeight = false;

            Transform parent = ContentContainer != null ? ContentContainer.transform : transform;
            GameObject container = new GameObject("OrderProductionCenterContent");
            container.transform.SetParent(parent, false);
            RectTransform containerRect = container.AddComponent<RectTransform>();
            containerRect.anchorMin = new Vector2(0f, 1f);
            containerRect.anchorMax = new Vector2(1f, 1f);
            containerRect.pivot = new Vector2(0.5f, 1f);
            containerRect.offsetMin = Vector2.zero;
            containerRect.offsetMax = Vector2.zero;
            root = container.transform;

            LayoutElement containerLayout = container.AddComponent<LayoutElement>();
            containerLayout.minHeight = 0f;
            containerLayout.preferredHeight = -1f;
            containerLayout.flexibleWidth = 1f;

            VerticalLayoutGroup layout = container.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        private void EnsureBuilt()
        {
            if (root == null)
            {
                Build();
            }
        }

        private void Refresh()
        {
            EnsureBuilt();
            if (root == null || center == null)
            {
                return;
            }

            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Destroy(root.GetChild(i).gameObject);
            }

            CreatePanel();
        }

        private void CreatePanel()
        {
            // The shipped bundle contains Direct3D shader data, which Unity reads during LoadAsset.
            var graphicsApi = SystemInfo.graphicsDeviceType;
            GameObject prefab = Application.platform == RuntimePlatform.WindowsPlayer
                && (graphicsApi == UnityEngine.Rendering.GraphicsDeviceType.Direct3D11
                    || graphicsApi == UnityEngine.Rendering.GraphicsDeviceType.Direct3D12)
                ? StorageNetworkAssetBundles.GetEngravingOrderPanelPrefab()
                : null;
            GameObject holder = CreateEmbeddedPrefabHolder();
            GameObject panel = prefab != null
                ? Instantiate(prefab, holder.transform, false)
                : BuildPlatformIndependentPanel(holder.transform);
            if (prefab != null)
            {
                ConfigureEmbeddedPrefabLayout(holder, panel);
            }

            PreparePrefabText(panel);
            SetStaticPrefabText(panel);

            for (int i = 0; i < slotLabels.Length; i++)
            {
                int slotIndex = i;
                slotLabels[i] = FindChildComponent<TextMeshProUGUI>(panel, "Slot" + i + "Label");
                slotButtons[i] = FindChildComponent<KButton>(panel, "Slot" + i + "Button");
                slotButtonLabels[i] = slotButtons[i] != null ? FindChildComponent<TextMeshProUGUI>(slotButtons[i].gameObject, "Label") : null;
                if (slotLabels[i] != null && slotLabels[i].gameObject.GetComponent<ToolTip>() == null)
                {
                    slotLabels[i].gameObject.AddComponent<ToolTip>();
                }

                if (slotButtons[i] != null)
                {
                    slotButtons[i].ClearOnClick();
                    slotButtons[i].onClick += () => OnPrefabSlotButtonPressed(slotIndex);
                    ConfigureButtonVisualFeedback(slotButtons[i]);
                }

                prefabProgressRows[i] = FindPrefabProgressRow(panel, i);
                prefabProgressFills[i] = FindPrefabProgressFill(prefabProgressRows[i]);
                prefabProgressIcons[i] = FindPrefabProgressIcon(prefabProgressRows[i]);
            }

            engraveButton = FindChildComponent<KButton>(panel, "EngraveButton");
            orderButton = FindChildComponent<KButton>(panel, "OrderButton");
            if (engraveButton == null || orderButton == null || slotLabels.Any(label => label == null) || slotButtons.Any(button => button == null) || slotButtonLabels.Any(label => label == null))
            {
                Debug.LogError("[StorageNetwork][AB] Order center side screen embedded prefab structure validation failed. Missing: " + GetMissingPrefabParts());
                Destroy(holder);
                return;
            }

            engraveButton.ClearOnClick();
            ConfigureButtonVisualFeedback(engraveButton);
            SetButtonTooltip(engraveButton, Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_ENGRAVE_TOOLTIP));
            TextMeshProUGUI engraveBtnLabel = FindChildComponent<TextMeshProUGUI>(engraveButton.gameObject, "Label") ?? engraveButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (engraveBtnLabel != null)
            {
                engraveBtnLabel.text = Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_ENGRAVE_BUTTON);
                engraveBtnLabel.ForceMeshUpdate(true);
            }
            engraveButton.onClick += () =>
            {
                center?.BeginEngraving();
                Refresh();
            };
            SetButtonInteractable(engraveButton, center != null && center.HasBlankDiskSlot);

            orderButton.ClearOnClick();
            ConfigureButtonVisualFeedback(orderButton);
            SetButtonTooltip(orderButton, Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_OPEN_TOOLTIP));
            TextMeshProUGUI orderBtnLabel = FindChildComponent<TextMeshProUGUI>(orderButton.gameObject, "Label") ?? orderButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (orderBtnLabel != null)
            {
                orderBtnLabel.text = Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_OPEN_BUTTON);
                orderBtnLabel.ForceMeshUpdate(true);
            }
            orderButton.onClick += () =>
            {
                if (center != null)
                {
                    StorageNetworkPanel.ShowOrderProductionCenter(center);
                }
            };
            SetButtonInteractable(orderButton, true);

            RefreshPrefabPanel();
        }

        private static GameObject BuildPlatformIndependentPanel(Transform parent)
        {
            GameObject panel = new GameObject("OrderProductionCenterPanel", typeof(RectTransform));
            panel.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)panel.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            VerticalLayoutGroup layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 6, 6);
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            CreatePanelLabel(CreatePanelRow(panel.transform, "EngraveHeader", 20f).transform, "TitleLabel", TextAlignmentOptions.Left);
            CreatePanelButton(panel.transform, "EngraveButton", 0f);
            CreatePanelLabel(CreatePanelRow(panel.transform, "DiskHeader", 20f).transform, "TitleLabel", TextAlignmentOptions.Left);
            for (int i = 0; i < 3; i++)
            {
                GameObject slot = CreatePanelRow(panel.transform, "Slot" + i + "Row", 28f);
                HorizontalLayoutGroup slotLayout = slot.AddComponent<HorizontalLayoutGroup>();
                slotLayout.spacing = 6f;
                slotLayout.childControlWidth = true;
                slotLayout.childControlHeight = true;
                slotLayout.childForceExpandWidth = false;
                slotLayout.childForceExpandHeight = true;
                TextMeshProUGUI label = CreatePanelLabel(slot.transform, "Slot" + i + "Label", TextAlignmentOptions.Left);
                LayoutElement labelLayout = label.gameObject.AddComponent<LayoutElement>();
                labelLayout.minWidth = 0f;
                labelLayout.preferredWidth = 0f;
                labelLayout.flexibleWidth = 1f;
                CreatePanelButton(slot.transform, "Slot" + i + "Button", 94f);
            }

            CreatePanelLabel(CreatePanelRow(panel.transform, "OrderHeader", 20f).transform, "TitleLabel", TextAlignmentOptions.Left);
            CreatePanelButton(panel.transform, "OrderButton", 0f);
            CreatePanelLabel(CreatePanelRow(panel.transform, "ProgressBarHeader", 20f).transform, "TitleLabel", TextAlignmentOptions.Left);
            for (int i = 0; i < 3; i++)
            {
                CreatePanelProgressRow(panel.transform, i);
            }

            return panel;
        }

        private static GameObject CreatePanelRow(Transform parent, string name, float height)
        {
            GameObject row = new GameObject(name, typeof(RectTransform));
            row.transform.SetParent(parent, false);
            row.AddComponent<LayoutElement>().preferredHeight = height;
            return row;
        }

        private static TextMeshProUGUI CreatePanelLabel(Transform parent, string name, TextAlignmentOptions alignment)
        {
            GameObject labelObject = new GameObject(name, typeof(RectTransform));
            labelObject.transform.SetParent(parent, false);
            TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
            label.alignment = alignment;
            label.fontSize = 13f;
            label.enableAutoSizing = true;
            label.fontSizeMin = 9f;
            label.fontSizeMax = 13f;
            label.overflowMode = TextOverflowModes.Ellipsis;
            StretchTextToParent(label);
            return label;
        }

        private static void CreatePanelButton(Transform parent, string name, float width)
        {
            GameObject buttonObject = CreatePanelRow(parent, name, 28f);
            buttonObject.GetComponent<LayoutElement>().preferredWidth = width;
            KImage image = buttonObject.AddComponent<KImage>();
            KButton button = buttonObject.AddComponent<KButton>();
            button.bgImage = image;
            button.additionalKImages = new KImage[0];
            button.soundPlayer = new ButtonSoundPlayer();
            button.isInteractable = true;
            CreatePanelLabel(buttonObject.transform, "Label", TextAlignmentOptions.Center);
        }

        private static void CreatePanelProgressRow(Transform parent, int index)
        {
            GameObject row = CreatePanelRow(parent, "Slot" + index + "RowProgressBar", 24f);
            GameObject track = new GameObject("Track", typeof(RectTransform), typeof(Image));
            track.transform.SetParent(row.transform, false);
            RectTransform trackRect = (RectTransform)track.transform;
            trackRect.anchorMin = Vector2.zero;
            trackRect.anchorMax = Vector2.one;
            trackRect.offsetMin = new Vector2(28f, 4f);
            trackRect.offsetMax = new Vector2(0f, -4f);
            Image background = track.GetComponent<Image>();
            background.color = new Color(0.15f, 0.17f, 0.21f);
            background.raycastTarget = false;

            GameObject fillObject = new GameObject("Fill", typeof(RectTransform));
            fillObject.transform.SetParent(track.transform, false);
            RectTransform fillRect = (RectTransform)fillObject.transform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            if (progressFillSprite == null)
            {
                Texture2D texture = Texture2D.whiteTexture;
                progressFillSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            }
            KImage fill = fillObject.AddComponent<KImage>();
            fill.sprite = progressFillSprite;
            fill.color = new Color(0.27f, 0.68f, 0.91f);
            fill.raycastTarget = false;

            GameObject iconObject = new GameObject("ProgressBarIcon", typeof(RectTransform));
            iconObject.transform.SetParent(row.transform, false);
            RectTransform iconRect = (RectTransform)iconObject.transform;
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = iconRect.anchorMin;
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(24f, 24f);
            iconObject.AddComponent<KImage>().raycastTarget = false;
        }

        private static void SetButtonTooltip(KButton button, string text)
        {
            if (button == null)
            {
                return;
            }

            ToolTip tooltip = button.GetComponent<ToolTip>() ?? button.gameObject.AddComponent<ToolTip>();
            tooltip.SetSimpleTooltip(text ?? string.Empty);
        }

        private static void PreparePrefabText(GameObject panel)
        {
            TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
            foreach (TextMeshProUGUI text in panel.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (text == null)
                {
                    continue;
                }

                if (defaultFont != null)
                {
                    text.font = defaultFont;
                    text.fontSharedMaterial = defaultFont.material;
                }

                if (text.transform.parent != null && text.transform.parent.GetComponent<KButton>() != null)
                {
                    StretchTextToParent(text);
                }

                text.raycastTarget = false;
                text.ForceMeshUpdate(true);
            }
        }

        private static void SetStaticPrefabText(GameObject panel)
        {
            SetChildLabel(panel, "EngraveHeader", Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_ENGRAVE_SECTION_TITLE));
            SetChildLabel(panel, "DiskHeader", Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_DISK_CONFIG_TITLE));
            SetChildLabel(panel, "OrderHeader", Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_ORDER_SECTION_TITLE));
            SetChildLabel(panel, "EngraveButton", Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_ENGRAVE_BUTTON));
            SetChildLabel(panel, "OrderButton", Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_OPEN_BUTTON));

            string progressTitle = Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_PROGRESS_SECTION_TITLE);
            SetChildLabel(panel, "ProgressBarHeader", progressTitle);
            SetChildLabel(panel, "ProgressHeader", progressTitle);

            foreach (TextMeshProUGUI tmp in panel.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp == null || string.IsNullOrEmpty(tmp.text))
                {
                    continue;
                }

                string trimmed = tmp.text.Trim();
                if (trimmed == "刻录")
                {
                    tmp.text = Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_ENGRAVE_BUTTON);
                    tmp.ForceMeshUpdate(true);
                }
                else if (trimmed == "订单")
                {
                    tmp.text = Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_OPEN_BUTTON);
                    tmp.ForceMeshUpdate(true);
                }
                else if (trimmed == "运行进度")
                {
                    tmp.text = progressTitle;
                    tmp.ForceMeshUpdate(true);
                }
                else if (trimmed == "刻录盘")
                {
                    tmp.text = Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_DISK_CONFIG_TITLE);
                    tmp.ForceMeshUpdate(true);
                }
            }
        }

        private GameObject CreateEmbeddedPrefabHolder()
        {
            GameObject holder = new GameObject("OrderProductionCenterEmbeddedAssetBundleHolder");
            holder.transform.SetParent(root, false);
            RectTransform rect = holder.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            holder.AddComponent<RectMask2D>();

            LayoutElement layout = holder.AddComponent<LayoutElement>();
            layout.minWidth = BodyWidth;
            layout.preferredWidth = BodyWidth;
            layout.minHeight = FallbackBodyHeight;
            layout.preferredHeight = FallbackBodyHeight;
            layout.flexibleWidth = 1f;
            layout.flexibleHeight = 0f;
            return holder;
        }

        private void ConfigureEmbeddedPrefabLayout(GameObject holder, GameObject panel)
        {
            foreach (CanvasScaler scaler in panel.GetComponentsInChildren<CanvasScaler>(true))
            {
                scaler.enabled = false;
            }

            foreach (GraphicRaycaster raycaster in panel.GetComponentsInChildren<GraphicRaycaster>(true))
            {
                raycaster.enabled = false;
            }

            foreach (Canvas canvas in panel.GetComponentsInChildren<Canvas>(true))
            {
                canvas.overrideSorting = false;
                canvas.enabled = false;
            }

            RectTransform holderRect = holder.GetComponent<RectTransform>();
            float prefabHeight = GetEmbeddedPrefabHeight(panel);
            ApplyEmbeddedPrefabSize(holder, prefabHeight);
            holderRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, BodyWidth);
            holderRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, prefabHeight);

            RectTransform rect = panel.GetComponent<RectTransform>() ?? panel.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private void ApplyEmbeddedPrefabSize(GameObject holder, float height)
        {
            ApplyLayoutSize(holder, height);

            if (root != null)
            {
                ApplyLayoutSize(root.gameObject, height);
            }

            ApplyLayoutSize(gameObject, height);
        }

        private static float GetEmbeddedPrefabHeight(GameObject panel)
        {
            RectTransform rect = panel != null ? panel.GetComponent<RectTransform>() : null;
            if (rect == null)
            {
                return FallbackBodyHeight;
            }

            float preferred = LayoutUtility.GetPreferredHeight(rect);
            if (preferred > 100f)
            {
                return Mathf.Max(preferred, FallbackBodyHeight);
            }

            float rootHeight = rect.rect.height;
            if (rootHeight <= 0.01f)
            {
                rootHeight = Mathf.Abs(rect.sizeDelta.y);
            }

            return rootHeight > 100f ? Mathf.Max(rootHeight, FallbackBodyHeight) : FallbackBodyHeight;
        }

        private static void ApplyLayoutSize(GameObject target, float height)
        {
            if (target == null)
            {
                return;
            }

            LayoutElement layout = target.GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.minHeight = height;
                layout.preferredHeight = height;
                layout.flexibleHeight = 0f;
            }

            RectTransform rect = target.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            }
        }

        private void RefreshPrefabPanel()
        {
            if (center == null)
            {
                return;
            }

            string localeCode = Localization.GetLocale()?.Code ?? "en";
            if (lastLocaleCode != localeCode)
            {
                forceLiveRefresh = true;
                lastLocaleCode = localeCode;
            }
            SetButtonInteractable(engraveButton, center.HasBlankDiskSlot);
            SetButtonInteractable(orderButton, true);
            for (int i = 0; i < slotLabels.Length; i++)
            {
                StorageNetworkOrderProductionCenter.EngravingDiskSlot slot = i < center.DiskSlots.Count ? center.DiskSlots[i] : null;
                bool waitingDelivery = center.IsSlotWaitingForDiskDelivery(i);
                SetLiveText(slotLabels[i], string.Format("{0}. {1}", i + 1, GetSlotLabel(slot, waitingDelivery)));
                string tooltip = GetSlotTooltip(slot, waitingDelivery);
                if (forceLiveRefresh || slotTooltipTexts[i] != tooltip)
                {
                    slotLabels[i].gameObject.GetComponent<ToolTip>()?.SetSimpleTooltip(tooltip);
                    slotTooltipTexts[i] = tooltip;
                }
                string buttonText = waitingDelivery
                    ? Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_DISK_CANCEL_DELIVERY)
                    : slot != null && slot.HasDisk
                    ? Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_DISK_EJECT)
                    : Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_DISK_INSERT);
                SetLiveText(slotButtonLabels[i], buttonText);
                SetButtonInteractable(slotButtons[i], true);
            }

            RefreshPrefabProgressBars();
            forceLiveRefresh = false;
        }

        private void SetLiveText(TextMeshProUGUI label, string text)
        {
            if (label != null && (forceLiveRefresh || label.text != text))
            {
                label.text = text;
                label.ForceMeshUpdate(true);
                StorageNetworkPerformanceCounters.RecordTextMeshRebuilds();
            }
        }

        private void RefreshPrefabProgressBars()
        {
            StorageNetworkOrderProductionCenterFabricator fabricator = center != null
                ? center.GetComponent<StorageNetworkOrderProductionCenterFabricator>()
                : null;

            for (int i = 0; i < prefabProgressFills.Length; i++)
            {
                StorageNetworkOrderProductionCenterFabricator.CoreState core = fabricator != null && i < fabricator.Cores.Count
                    ? fabricator.Cores[i]
                    : null;
                ComplexRecipe recipe = GetCoreRecipe(core);
                bool hasRecipe = recipe != null;
                if (prefabProgressRows[i] != null && (forceLiveRefresh || prefabProgressRows[i].activeSelf != hasRecipe))
                {
                    prefabProgressRows[i].SetActive(hasRecipe);
                }

                KImage fill = prefabProgressFills[i];
                float progress = hasRecipe && core != null ? Mathf.Clamp01(core.Progress) : 0f;
                if (fill != null && (forceLiveRefresh || fill.fillAmount != progress))
                {
                    fill.type = Image.Type.Filled;
                    fill.fillMethod = Image.FillMethod.Horizontal;
                    fill.fillOrigin = 0;
                    fill.fillAmount = progress;
                }

                KImage icon = prefabProgressIcons[i];
                if (icon != null && hasRecipe && (forceLiveRefresh || progressRecipes[i] != recipe))
                {
                    ApplyRecipeIcon(icon, recipe);
                    icon.raycastTarget = false;
                }
                progressRecipes[i] = recipe;
            }
        }



        private static void ApplyRecipeIcon(KImage icon, ComplexRecipe recipe)
        {
            if (icon == null)
            {
                return;
            }

            icon.type = Image.Type.Simple;
            icon.fillAmount = 1f;
            icon.preserveAspect = true;
            icon.sprite = recipe != null ? recipe.GetUIIcon() : Assets.GetSprite("unknown");
            icon.color = Color.white;
            icon.ColorState = KImage.ColorSelector.Inactive;
        }

        private static ComplexRecipe GetCoreRecipe(StorageNetworkOrderProductionCenterFabricator.CoreState core)
        {
            return core != null && core.IsWorking && !string.IsNullOrEmpty(core.RecipeId)
                ? ComplexRecipeManager.Get().GetRecipe(core.RecipeId)
                : null;
        }

        private void SetButtonInteractable(KButton button, bool interactable)
        {
            if (button == null)
            {
                return;
            }

            if (!forceLiveRefresh && button.isInteractable == interactable) return;
            button.isInteractable = interactable;
            KImage image = button.bgImage ?? button.GetComponent<KImage>();
            if (image != null)
            {
                if (!image.raycastTarget) image.raycastTarget = true;
                KImage.ColorSelector state = interactable ? KImage.ColorSelector.Inactive : KImage.ColorSelector.Disabled;
                image.ColorState = state;
            }
        }

        private static void ConfigureButtonVisualFeedback(KButton button)
        {
            if (button == null)
            {
                return;
            }

            KImage image = button.bgImage ?? button.GetComponent<KImage>();
            if (image == null)
            {
                return;
            }

            image.raycastTarget = true;
            image.colorStyleSetting = CreateButtonStyle();
            image.ColorState = button.isInteractable ? KImage.ColorSelector.Inactive : KImage.ColorSelector.Disabled;
            button.bgImage = image;
            button.additionalKImages = new KImage[0];

            EventTrigger trigger = button.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = button.gameObject.AddComponent<EventTrigger>();
            }

            trigger.triggers.Clear();
            AddButtonTrigger(trigger, EventTriggerType.PointerEnter, () => SetButtonState(button, KImage.ColorSelector.Hover));
            AddButtonTrigger(trigger, EventTriggerType.PointerExit, () => SetButtonState(button, KImage.ColorSelector.Inactive));
            AddButtonTrigger(trigger, EventTriggerType.PointerDown, () => SetButtonState(button, KImage.ColorSelector.Active));
            AddButtonTrigger(trigger, EventTriggerType.PointerUp, () => SetButtonState(button, KImage.ColorSelector.Hover));
        }

        private static void AddButtonTrigger(EventTrigger trigger, EventTriggerType type, System.Action action)
        {
            EventTrigger.Entry entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => action());
            trigger.triggers.Add(entry);
        }

        private static void SetButtonState(KButton button, KImage.ColorSelector state)
        {
            if (button == null || !button.isInteractable)
            {
                return;
            }

            KImage image = button.bgImage ?? button.GetComponent<KImage>();
            if (image != null)
            {
                image.ColorState = state;
            }
        }

        private static ColorStyleSetting CreateButtonStyle()
        {
            ColorStyleSetting style = ScriptableObject.CreateInstance<ColorStyleSetting>();
            style.inactiveColor = new Color(0.22f, 0.25f, 0.34f, 1f);
            style.hoverColor = new Color(0.36f, 0.41f, 0.55f, 1f);
            style.activeColor = new Color(0.16f, 0.19f, 0.27f, 1f);
            style.disabledColor = new Color(0.42f, 0.41f, 0.40f, 1f);
            style.disabledActiveColor = style.disabledColor;
            style.disabledhoverColor = style.disabledColor;
            return style;
        }

        private string GetMissingPrefabParts()
        {
            System.Collections.Generic.List<string> missing = new System.Collections.Generic.List<string>();
            if (engraveButton == null)
            {
                missing.Add("EngraveButton(KButton)");
            }

            if (orderButton == null)
            {
                missing.Add("OrderButton(KButton)");
            }

            for (int i = 0; i < slotLabels.Length; i++)
            {
                if (slotLabels[i] == null)
                {
                    missing.Add("Slot" + i + "Label(TextMeshProUGUI)");
                }

                if (slotButtons[i] == null)
                {
                    missing.Add("Slot" + i + "Button(KButton)");
                }

                if (slotButtonLabels[i] == null)
                {
                    missing.Add("Slot" + i + "Button/Label(TextMeshProUGUI)");
                }
            }

            return missing.Count == 0 ? "<none>" : string.Join(", ", missing);
        }

        private void OnPrefabSlotButtonPressed(int slotIndex)
        {
            if (center == null || slotIndex < 0 || slotIndex >= center.DiskSlots.Count)
            {
                return;
            }

            StorageNetworkOrderProductionCenter.EngravingDiskSlot slot = center.DiskSlots[slotIndex];
            if (center.IsSlotWaitingForDiskDelivery(slotIndex))
            {
                center.CancelPendingDiskInstall(slotIndex);
            }
            else if (slot != null && slot.HasDisk)
            {
                if (center.EjectDisk(slotIndex))
                {
                    StorageNetworkNotifications.ShowSuccess(center.gameObject, Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_DISK_EJECTED));
                }
            }
            else
            {
                StorageNetworkPanel.ShowOrderCenterDiskPicker(center, slotIndex);
            }

            refreshTimer = 0f;
            Refresh();
        }

        private static string GetSlotLabel(StorageNetworkOrderProductionCenter.EngravingDiskSlot slot, bool waitingDelivery)
        {
            if (waitingDelivery)
            {
                return Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_DISK_WAITING_DELIVERY);
            }

            if (slot == null || !slot.HasDisk)
            {
                return Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_DISK_SLOT_EMPTY);
            }

            int count = slot.RecipeIds?.Count(id => !string.IsNullOrEmpty(id)) ?? 0;
            return count == 0
                ? Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_DISK_SLOT_BLANK)
                : StorageNetworkEngravingDisk.GetRecipeSummary(slot.RecipeIds);
        }

        private static string GetSlotTooltip(StorageNetworkOrderProductionCenter.EngravingDiskSlot slot, bool waitingDelivery)
        {
            if (waitingDelivery)
            {
                return Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_DISK_WAITING_DELIVERY_TOOLTIP);
            }

            if (slot == null || !slot.HasDisk)
            {
                return Loc.Get(Loc.UI.STORAGE_NETWORK.ORDER_CENTER_DISK_SLOT_EMPTY);
            }

            return StorageNetworkEngravingDisk.GetRecipeDetails(slot.RecipeIds);
        }

        private static T FindChildComponent<T>(GameObject panel, string childName) where T : Component
        {
            foreach (T component in panel.GetComponentsInChildren<T>(true))
            {
                if (component != null && component.gameObject.name == childName)
                {
                    return component;
                }
            }

            return null;
        }

        private static GameObject FindPrefabProgressRow(GameObject panel, int slotIndex)
        {
            return FindChildObject(panel, "Slot" + slotIndex + "RowProgressBar");
        }

        private static KImage FindPrefabProgressFill(GameObject row)
        {
            return row != null ? FindChildComponent<KImage>(row, "Fill") : null;
        }

        private static KImage FindPrefabProgressIcon(GameObject row)
        {
            if (row == null)
            {
                return null;
            }

            foreach (KImage image in row.GetComponentsInChildren<KImage>(true))
            {
                if (image != null && image.gameObject.name.Contains("ProgressBarIcon"))
                {
                    return image;
                }
            }

            return FindChildComponent<KImage>(row, "Slot0Slot0ProgressBarIcon");
        }

        private static void SetChildLabel(GameObject panel, string parentName, string text)
        {
            GameObject parent = FindChildObject(panel, parentName);
            if (parent == null)
            {
                return;
            }

            TextMeshProUGUI label = FindChildComponent<TextMeshProUGUI>(parent, "TitleLabel")
                ?? FindChildComponent<TextMeshProUGUI>(parent, "Label")
                ?? FindChildComponent<TextMeshProUGUI>(parent, "Text")
                ?? parent.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label == null)
            {
                return;
            }

            label.text = text ?? string.Empty;
            if (label.transform.parent != null && label.transform.parent.GetComponent<KButton>() != null)
            {
                StretchTextToParent(label);
            }

            label.ForceMeshUpdate(true);
        }

        private static void StretchTextToParent(TextMeshProUGUI text)
        {
            RectTransform rect = text.GetComponent<RectTransform>();
            if (rect == null)
            {
                return;
            }

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }

        private static GameObject FindChildObject(GameObject parent, string childName)
        {
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child != null && child.gameObject.name == childName)
                {
                    return child.gameObject;
                }
            }

            return null;
        }
    }
}
