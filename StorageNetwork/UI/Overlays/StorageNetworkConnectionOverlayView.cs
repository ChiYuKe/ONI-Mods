using System.Collections.Generic;
using StorageNetwork.Components;
using StorageNetwork.Core;
using UnityEngine;
using UnityEngine.UI;

namespace StorageNetwork.UI.Overlays
{
    internal sealed class StorageNetworkConnectionOverlayView
    {
        private const float ConnectionRefreshSeconds = 0.4f;

        private readonly Color outputConnectionColor;
        private readonly List<StorageNetworkConnectionLink> connections = new List<StorageNetworkConnectionLink>();
        private readonly List<StorageNetworkConnectionArrow> arrows = new List<StorageNetworkConnectionArrow>();
        private readonly List<StorageNetworkConnectionHighlight> highlights = new List<StorageNetworkConnectionHighlight>();
        private readonly Dictionary<int, Rect> buildingScreenBounds = new Dictionary<int, Rect>();
        private GameObject root;
        private RectTransform rootRect;
        private Canvas canvas;
        private StorageNetworkConnectionOverlayGraphic graphic;
        private bool active;
        private bool filterIntoNetwork;
        private bool filterOutOfNetwork;
        private float refreshTimer;

        public StorageNetworkConnectionOverlayView(Color outputConnectionColor)
        {
            this.outputConnectionColor = outputConnectionColor;
        }

        public void SetActive(bool value)
        {
            active = value;
            refreshTimer = 0f;

            if (!active)
            {
                arrows.Clear();
                highlights.Clear();
                connections.Clear();
                graphic?.SetConnections(arrows, highlights, outputConnectionColor);
                if (root != null && root.activeSelf)
                {
                    root.SetActive(false);
                }

                return;
            }

            if (EnsureCreated())
            {
                root.SetActive(true);
            }
        }

        public void Update()
        {
            if (!active || !EnsureCreated())
            {
                return;
            }

            if (!root.activeSelf)
            {
                root.SetActive(true);
            }

            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0f)
            {
                refreshTimer = ConnectionRefreshSeconds;
                StorageNetworkConnectionCollector.Collect(connections);
            }

            RefreshArrowPositions();
            graphic.SetConnections(arrows, highlights, outputConnectionColor);
        }

        public void Reset()
        {
            active = false;
            filterIntoNetwork = false;
            filterOutOfNetwork = false;
            connections.Clear();
            arrows.Clear();
            highlights.Clear();
            buildingScreenBounds.Clear();

            if (root != null)
            {
                Object.Destroy(root);
            }

            root = null;
            rootRect = null;
            canvas = null;
            graphic = null;
            refreshTimer = 0f;
        }

        public bool IsDirectionFilterEnabled(StorageNetworkConnectionFlow flow)
        {
            return flow == StorageNetworkConnectionFlow.IntoNetwork ? filterIntoNetwork : filterOutOfNetwork;
        }

        public void SetDirectionFilter(StorageNetworkConnectionFlow flow, bool enabled)
        {
            if (flow == StorageNetworkConnectionFlow.IntoNetwork)
            {
                filterIntoNetwork = enabled;
            }
            else
            {
                filterOutOfNetwork = enabled;
            }
        }

        private bool MatchesDirectionFilter(StorageNetworkConnectionFlow flow)
        {
            return filterIntoNetwork == filterOutOfNetwork || IsDirectionFilterEnabled(flow);
        }

        private bool EnsureCreated()
        {
            if (root != null && rootRect != null && graphic != null)
            {
                return true;
            }

            GameObject parent = GameScreenManager.Instance != null
                ? GameScreenManager.Instance.ssOverlayCanvas
                : null;
            if (parent == null)
            {
                return false;
            }

            root = new GameObject("StorageNetworkConnectionOverlay", typeof(RectTransform));
            root.transform.SetParent(parent.transform, false);
            rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            canvas = parent.GetComponent<Canvas>();
            graphic = root.AddComponent<StorageNetworkConnectionOverlayGraphic>();
            graphic.raycastTarget = false;
            graphic.color = Color.white;

            // Keep direction markers above the world and behind the game's overlay UI.
            root.transform.SetAsFirstSibling();
            root.SetActive(active);
            return true;
        }

        private void RefreshArrowPositions()
        {
            arrows.Clear();
            highlights.Clear();
            buildingScreenBounds.Clear();
            Camera worldCamera = Camera.main;
            if (worldCamera == null || rootRect == null || canvas == null)
            {
                return;
            }

            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            GameObject focus = GetSelectedConnectionEndpoint();
            for (int i = 0; i < connections.Count; i++)
            {
                StorageNetworkConnectionLink connection = connections[i];
                if (!MatchesDirectionFilter(connection.Flow) || connection.Source == null || connection.Target == null)
                {
                    continue;
                }

                if (focus != null && connection.Source != focus && connection.Target != focus)
                {
                    continue;
                }

                AddBuildingHighlight(connection.Source, worldCamera, uiCamera);
                AddBuildingHighlight(connection.Target, worldCamera, uiCamera);

                Vector3 sourcePosition = GetObjectWorldPosition(connection.Source);
                Vector3 targetPosition = GetObjectWorldPosition(connection.Target);
                Vector3 direction = targetPosition - sourcePosition;
                float distance = direction.magnitude;
                if (distance <= 0.1f)
                {
                    continue;
                }

                Vector3 sourceScreen = worldCamera.WorldToScreenPoint(sourcePosition);
                Vector3 targetScreen = worldCamera.WorldToScreenPoint(targetPosition);
                if (sourceScreen.z <= 0f || targetScreen.z <= 0f)
                {
                    continue;
                }

                Vector2 screenDirection = new Vector2(targetScreen.x - sourceScreen.x, targetScreen.y - sourceScreen.y);
                float screenDistance = screenDirection.magnitude;
                if (screenDistance <= 2f)
                {
                    continue;
                }

                screenDirection /= screenDistance;
                float sourceClearance = GetEndpointClearance(connection.Source, sourceScreen, screenDirection);
                float targetClearance = GetEndpointClearance(connection.Target, targetScreen, -screenDirection);
                if (screenDistance <= sourceClearance + targetClearance)
                {
                    continue;
                }

                sourceScreen += (Vector3)(screenDirection * sourceClearance);
                targetScreen -= (Vector3)(screenDirection * targetClearance);

                if (!ClipLineToScreen(ref sourceScreen, ref targetScreen))
                {
                    continue;
                }

                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        rootRect,
                        sourceScreen,
                        uiCamera,
                        out Vector2 sourceLocal) ||
                    !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        rootRect,
                        targetScreen,
                        uiCamera,
                        out Vector2 targetLocal))
                {
                    continue;
                }

                arrows.Add(new StorageNetworkConnectionArrow(sourceLocal, targetLocal, connection.Flow, connection.IsActive));
            }
        }

        private GameObject GetSelectedConnectionEndpoint()
        {
            KSelectable selected = SelectTool.Instance != null ? SelectTool.Instance.selected : null;
            if (selected == null)
            {
                return null;
            }

            Building building = selected.GetComponentInParent<Building>();
            GameObject endpoint = building != null ? building.gameObject : selected.gameObject;
            for (int i = 0; i < connections.Count; i++)
            {
                StorageNetworkConnectionLink connection = connections[i];
                if (MatchesDirectionFilter(connection.Flow) &&
                    connection.Source != null && connection.Target != null &&
                    (connection.Source == endpoint || connection.Target == endpoint))
                {
                    return endpoint;
                }
            }

            return null;
        }

        private float GetEndpointClearance(GameObject endpoint, Vector2 center, Vector2 direction)
        {
            const float gap = 6f;
            if (!buildingScreenBounds.TryGetValue(endpoint.GetInstanceID(), out Rect bounds))
            {
                return gap;
            }

            // Find where the direction from the building center exits its footprint.
            float horizontalExit = Mathf.Abs(direction.x) > 0.0001f
                ? ((direction.x > 0f ? bounds.xMax : bounds.xMin) - center.x) / direction.x
                : float.PositiveInfinity;
            float verticalExit = Mathf.Abs(direction.y) > 0.0001f
                ? ((direction.y > 0f ? bounds.yMax : bounds.yMin) - center.y) / direction.y
                : float.PositiveInfinity;
            return Mathf.Max(0f, Mathf.Min(horizontalExit, verticalExit)) + gap;
        }

        private void AddBuildingHighlight(GameObject gameObject, Camera worldCamera, Camera uiCamera)
        {
            int objectId = gameObject.GetInstanceID();
            if (buildingScreenBounds.ContainsKey(objectId))
            {
                return;
            }

            Building building = gameObject.GetComponent<Building>() ?? gameObject.GetComponentInParent<Building>();
            if (building == null)
            {
                return;
            }

            int[] placementCells = building.PlacementCells;
            float halfCell = Grid.HalfCellSizeInMeters * 0.88f;
            float minX = float.PositiveInfinity;
            float minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float maxY = float.NegativeInfinity;
            int projectedCorners = 0;

            for (int i = 0; i < placementCells.Length; i++)
            {
                int cell = placementCells[i];
                if (!Grid.IsValidCell(cell))
                {
                    continue;
                }

                Vector3 center = Grid.CellToPosCCC(cell, Grid.SceneLayer.Building);
                for (int corner = 0; corner < 4; corner++)
                {
                    float xSign = corner == 0 || corner == 3 ? -1f : 1f;
                    float ySign = corner < 2 ? -1f : 1f;
                    Vector3 worldCorner = center + new Vector3(xSign * halfCell, ySign * halfCell, 0f);
                    Vector3 screenCorner = worldCamera.WorldToScreenPoint(worldCorner);
                    if (screenCorner.z <= 0f)
                    {
                        continue;
                    }

                    minX = Mathf.Min(minX, screenCorner.x);
                    minY = Mathf.Min(minY, screenCorner.y);
                    maxX = Mathf.Max(maxX, screenCorner.x);
                    maxY = Mathf.Max(maxY, screenCorner.y);
                    projectedCorners++;
                }
            }

            if (projectedCorners == 0)
            {
                return;
            }

            const float padding = 3f;
            buildingScreenBounds.Add(objectId, Rect.MinMaxRect(
                minX - padding, minY - padding, maxX + padding, maxY + padding));
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    rootRect,
                    new Vector2(minX - padding, minY - padding),
                    uiCamera,
                    out Vector2 bottomLeft) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    rootRect,
                    new Vector2(maxX + padding, minY - padding),
                    uiCamera,
                    out Vector2 bottomRight) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    rootRect,
                    new Vector2(maxX + padding, maxY + padding),
                    uiCamera,
                    out Vector2 topRight) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    rootRect,
                    new Vector2(minX - padding, maxY + padding),
                    uiCamera,
                    out Vector2 topLeft))
            {
                return;
            }

            highlights.Add(new StorageNetworkConnectionHighlight(bottomLeft, bottomRight, topRight, topLeft));
        }

        private static Vector3 GetObjectWorldPosition(GameObject gameObject)
        {
            Building building = gameObject.GetComponent<Building>() ?? gameObject.GetComponentInParent<Building>();
            if (building != null)
            {
                int[] placementCells = building.PlacementCells;
                Vector3 center = Vector3.zero;
                int validCells = 0;
                for (int i = 0; i < placementCells.Length; i++)
                {
                    int cell = placementCells[i];
                    if (!Grid.IsValidCell(cell))
                    {
                        continue;
                    }

                    center += Grid.CellToPosCCC(cell, Grid.SceneLayer.Building);
                    validCells++;
                }

                if (validCells > 0)
                {
                    return center / validCells;
                }
            }

            int objectCell = Grid.PosToCell(gameObject.transform.position);
            return Grid.IsValidCell(objectCell)
                ? Grid.CellToPosCCC(objectCell, Grid.SceneLayer.Building)
                : gameObject.transform.position;
        }

        private static bool ClipLineToScreen(ref Vector3 start, ref Vector3 end)
        {
            const float margin = 18f;
            float left = margin;
            float right = Screen.width - margin;
            float bottom = margin;
            float top = Screen.height - margin;
            float deltaX = end.x - start.x;
            float deltaY = end.y - start.y;
            float startT = 0f;
            float endT = 1f;

            if (!Clip(-deltaX, start.x - left, ref startT, ref endT) ||
                !Clip(deltaX, right - start.x, ref startT, ref endT) ||
                !Clip(-deltaY, start.y - bottom, ref startT, ref endT) ||
                !Clip(deltaY, top - start.y, ref startT, ref endT))
            {
                return false;
            }

            Vector3 originalStart = start;
            Vector3 segment = end - originalStart;
            start = originalStart + segment * startT;
            end = originalStart + segment * endT;
            return true;
        }

        private static bool Clip(float p, float q, ref float startT, ref float endT)
        {
            if (Mathf.Approximately(p, 0f))
            {
                return q >= 0f;
            }

            float ratio = q / p;
            if (p < 0f)
            {
                if (ratio > endT)
                {
                    return false;
                }

                startT = Mathf.Max(startT, ratio);
            }
            else
            {
                if (ratio < startT)
                {
                    return false;
                }

                endT = Mathf.Min(endT, ratio);
            }

            return true;
        }
    }

    internal readonly struct StorageNetworkConnectionLink
    {
        public StorageNetworkConnectionLink(
            GameObject source,
            GameObject target,
            StorageNetworkConnectionFlow flow,
            bool isActive)
        {
            Source = source;
            Target = target;
            Flow = flow;
            IsActive = isActive;
        }

        public GameObject Source { get; }

        public GameObject Target { get; }

        public StorageNetworkConnectionFlow Flow { get; }

        public bool IsActive { get; }
    }

    internal enum StorageNetworkConnectionFlow
    {
        IntoNetwork,
        OutOfNetwork
    }

    internal readonly struct StorageNetworkConnectionArrow
    {
        public StorageNetworkConnectionArrow(
            Vector2 start,
            Vector2 end,
            StorageNetworkConnectionFlow flow,
            bool isActive)
        {
            Start = start;
            End = end;
            Flow = flow;
            IsActive = isActive;
        }

        public Vector2 Start { get; }

        public Vector2 End { get; }

        public StorageNetworkConnectionFlow Flow { get; }

        public bool IsActive { get; }
    }

    internal readonly struct StorageNetworkConnectionHighlight
    {
        public StorageNetworkConnectionHighlight(Vector2 bottomLeft, Vector2 bottomRight, Vector2 topRight, Vector2 topLeft)
        {
            BottomLeft = bottomLeft;
            BottomRight = bottomRight;
            TopRight = topRight;
            TopLeft = topLeft;
        }

        public Vector2 BottomLeft { get; }

        public Vector2 BottomRight { get; }

        public Vector2 TopRight { get; }

        public Vector2 TopLeft { get; }
    }

    internal static class StorageNetworkConnectionCollector
    {
        private static readonly Dictionary<long, int> ConnectionIndices = new Dictionary<long, int>();

        public static void Collect(List<StorageNetworkConnectionLink> destination)
        {
            destination.Clear();
            ConnectionIndices.Clear();

            int activeWorldId = ClusterManager.Instance != null ? ClusterManager.Instance.activeWorldId : -1;

            // A single scene walk is substantially cheaper than querying each component
            // type separately while this overlay is active.
            foreach (KMonoBehaviour component in Object.FindObjectsOfType<KMonoBehaviour>())
            {
                if (component is StorageNetworkSolidOutputPortEgress solidOutput &&
                    solidOutput.CurrentSourceMode == StorageNetworkMaterialRequester.RequestMode.SpecificStorage)
                {
                    AddStorageToComponent(solidOutput.SourceStorageInstanceId, solidOutput, activeWorldId, destination);
                }
                else if (component is StorageNetworkLiquidOutputPortEgress liquidOutput &&
                         liquidOutput.CurrentSourceMode == StorageNetworkMaterialRequester.RequestMode.SpecificStorage)
                {
                    AddStorageToComponent(liquidOutput.SourceStorageInstanceId, liquidOutput, activeWorldId, destination);
                }
                else if (component is StorageNetworkGasOutputPortEgress gasOutput &&
                         gasOutput.CurrentSourceMode == StorageNetworkMaterialRequester.RequestMode.SpecificStorage)
                {
                    AddStorageToComponent(gasOutput.SourceStorageInstanceId, gasOutput, activeWorldId, destination);
                }
                else if (component is StorageNetworkPowerOutputPortGenerator powerOutput &&
                         powerOutput.CurrentSourceMode == StorageNetworkMaterialRequester.RequestMode.SpecificStorage)
                {
                    AddStorageToComponent(powerOutput.SourceStorageInstanceId, powerOutput, activeWorldId, destination);
                }
                else if (component is StorageNetworkParticleOutputPortEgress particleOutput &&
                         particleOutput.CurrentSourceMode == StorageNetworkMaterialRequester.RequestMode.SpecificStorage)
                {
                    AddStorageToComponent(particleOutput.SourceStorageInstanceId, particleOutput, activeWorldId, destination);
                }
                else if (component is StorageNetworkMaterialRequester requester)
                {
                    if (requester.CurrentMode == StorageNetworkMaterialRequester.RequestMode.SpecificStorage)
                    {
                        AddStorageToComponent(requester.SourceStorageInstanceId, requester, activeWorldId, destination);
                    }

                    if (requester.CurrentOutputStoreMode == StorageNetworkMaterialRequester.OutputStoreMode.SpecificStorage)
                    {
                        AddComponentToStorage(requester, requester.OutputStorageInstanceId, activeWorldId, destination);
                    }
                }
                else if (component is StorageNetworkEnergyGeneratorRequester fuelRequester &&
                         fuelRequester.CurrentMode == StorageNetworkMaterialRequester.RequestMode.SpecificStorage)
                {
                    AddStorageToComponent(fuelRequester.SourceStorageInstanceId, fuelRequester, activeWorldId, destination);
                }
                else if (component is StorageNetworkSolidInputPortIngress solidInput &&
                         solidInput.CurrentInputStoreMode == StorageNetworkMaterialRequester.OutputStoreMode.SpecificStorage)
                {
                    AddComponentToStorage(solidInput, solidInput.InputStorageInstanceId, activeWorldId, destination);
                }
                else if (component is StorageNetworkLiquidInputPortIngress liquidInput &&
                         liquidInput.CurrentInputStoreMode == StorageNetworkMaterialRequester.OutputStoreMode.SpecificStorage)
                {
                    AddComponentToStorage(liquidInput, liquidInput.InputStorageInstanceId, activeWorldId, destination);
                }
                else if (component is StorageNetworkGasInputPortIngress gasInput &&
                         gasInput.CurrentInputStoreMode == StorageNetworkMaterialRequester.OutputStoreMode.SpecificStorage)
                {
                    AddComponentToStorage(gasInput, gasInput.InputStorageInstanceId, activeWorldId, destination);
                }
                else if (component is StorageNetworkPowerInputPortConsumer powerInput &&
                         powerInput.CurrentInputStoreMode == StorageNetworkMaterialRequester.OutputStoreMode.SpecificStorage)
                {
                    AddComponentToStorage(powerInput, powerInput.InputStorageInstanceId, activeWorldId, destination);
                }
                else if (component is StorageNetworkStorageConnector connector &&
                         connector.CurrentOutputStoreMode == StorageNetworkMaterialRequester.OutputStoreMode.SpecificStorage)
                {
                    AddComponentToStorage(connector, connector.OutputStorageInstanceId, activeWorldId, destination);
                }
                else if (component is StorageNetworkEnrollment enrollment)
                {
                    if (enrollment.ShouldDirectGeyserOutputToNetwork() &&
                        enrollment.CurrentGeyserOutputStoreMode == StorageNetworkMaterialRequester.OutputStoreMode.SpecificStorage)
                    {
                        AddComponentToStorage(enrollment, enrollment.GeyserOutputStorageInstanceId, activeWorldId, destination);
                    }
                }
            }
        }

        private static void AddStorageToComponent(
            int storageInstanceId,
            Component component,
            int activeWorldId,
            List<StorageNetworkConnectionLink> destination)
        {
            if (storageInstanceId == KPrefabID.InvalidInstanceID ||
                !StorageSceneRegistry.TryGetStorage(storageInstanceId, out Storage storage))
            {
                return;
            }

            Add(
                StorageObject(storage),
                ComponentObject(component),
                StorageNetworkConnectionFlow.OutOfNetwork,
                component.GetInstanceID(),
                activeWorldId,
                destination);
        }

        private static void AddComponentToStorage(
            Component component,
            int storageInstanceId,
            int activeWorldId,
            List<StorageNetworkConnectionLink> destination)
        {
            if (storageInstanceId == KPrefabID.InvalidInstanceID ||
                !StorageSceneRegistry.TryGetStorage(storageInstanceId, out Storage storage))
            {
                return;
            }

            Add(
                ComponentObject(component),
                StorageObject(storage),
                StorageNetworkConnectionFlow.IntoNetwork,
                component.GetInstanceID(),
                activeWorldId,
                destination);
        }

        private static void Add(
            GameObject source,
            GameObject target,
            StorageNetworkConnectionFlow flow,
            int activityComponentInstanceId,
            int activeWorldId,
            List<StorageNetworkConnectionLink> destination)
        {
            if (source == null || target == null || source == target)
            {
                return;
            }

            if (activeWorldId >= 0 &&
                (StorageNetworkWorldUtility.GetObjectWorldId(source) != activeWorldId ||
                 StorageNetworkWorldUtility.GetObjectWorldId(target) != activeWorldId))
            {
                return;
            }

            long key = ((long)source.GetInstanceID() << 32) | (uint)target.GetInstanceID();
            bool isActive = StorageNetworkConnectionActivity.IsActive(activityComponentInstanceId);
            if (ConnectionIndices.TryGetValue(key, out int existingIndex))
            {
                StorageNetworkConnectionLink existing = destination[existingIndex];
                if (isActive && !existing.IsActive)
                {
                    destination[existingIndex] = new StorageNetworkConnectionLink(source, target, flow, true);
                }

                return;
            }

            ConnectionIndices[key] = destination.Count;
            destination.Add(new StorageNetworkConnectionLink(source, target, flow, isActive));
        }

        private static GameObject StorageObject(Storage storage)
        {
            if (storage == null)
            {
                return null;
            }

            Building building = storage.GetComponent<Building>() ?? storage.GetComponentInParent<Building>();
            return building != null ? building.gameObject : storage.gameObject;
        }

        private static GameObject ComponentObject(Component component)
        {
            if (component == null)
            {
                return null;
            }

            Building building = component.GetComponent<Building>() ?? component.GetComponentInParent<Building>();
            return building != null ? building.gameObject : component.gameObject;
        }
    }

    public sealed class StorageNetworkConnectionOverlayGraphic : MaskableGraphic
    {
        private const float AntialiasWidth = 1.2f;
        private const float FlowArrowLength = 16f;
        private const float FlowArrowWidth = 15f;
        private const float FlowArrowSpacing = 24f;
        private const int MaxFlowArrowsPerConnection = 64;
        private const float FlowArrowCycleSeconds = 0.55f;
        private const float ActiveArrowOutlineWidth = 1.6f;
        private static readonly Color32 ActiveInputArrowColor = new Color32(255, 145, 36, 255);
        private static readonly Color32 ActiveOutputArrowColor = new Color32(203, 126, 255, 255);
        private static readonly Color32 ActiveArrowOutlineColor = new Color32(13, 21, 32, 255);

        // Counterclockwise outline. Positive X points in the direction of flow.
        private static readonly Vector2[] FlowArrowOutline =
        {
            new Vector2(FlowArrowLength * 0.5f, 0f),
            new Vector2(FlowArrowLength * 0.05f, FlowArrowWidth * 0.5f),
            new Vector2(-FlowArrowLength * 0.5f, FlowArrowWidth * 0.5f),
            new Vector2(-FlowArrowLength * 0.05f, 0f),
            new Vector2(-FlowArrowLength * 0.5f, -FlowArrowWidth * 0.5f),
            new Vector2(FlowArrowLength * 0.05f, -FlowArrowWidth * 0.5f)
        };
        private readonly List<StorageNetworkConnectionArrow> arrows = new List<StorageNetworkConnectionArrow>();
        private readonly List<StorageNetworkConnectionHighlight> highlights = new List<StorageNetworkConnectionHighlight>();
        private Color outputConnectionColor = new Color32(72, 220, 255, 255);

        internal void SetConnections(
            List<StorageNetworkConnectionArrow> arrowValues,
            List<StorageNetworkConnectionHighlight> highlightValues,
            Color outputColor)
        {
            arrows.Clear();
            if (arrowValues != null)
            {
                arrows.AddRange(arrowValues);
            }

            highlights.Clear();
            if (highlightValues != null)
            {
                highlights.AddRange(highlightValues);
            }

            outputConnectionColor = outputColor;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();
            for (int i = 0; i < highlights.Count; i++)
            {
                AddBuildingHighlight(vertexHelper, highlights[i]);
            }

            float flowPhase = Mathf.Repeat(Time.unscaledTime / FlowArrowCycleSeconds, 1f);
            DrawFlowArrows(vertexHelper, flowPhase, false);
            DrawFlowArrows(vertexHelper, flowPhase, true);
        }

        private void DrawFlowArrows(VertexHelper vertexHelper, float flowPhase, bool active)
        {
            for (int i = 0; i < arrows.Count; i++)
            {
                StorageNetworkConnectionArrow arrow = arrows[i];
                if (arrow.IsActive != active)
                {
                    continue;
                }

                bool input = arrow.Flow == StorageNetworkConnectionFlow.IntoNetwork;
                Color32 arrowColor = input ? GetNativeFlowArrowColor() : (Color32)outputConnectionColor;
                if (active)
                {
                    arrowColor = input ? ActiveInputArrowColor : ActiveOutputArrowColor;
                }

                arrowColor.a = byte.MaxValue;
                AddFlowArrows(vertexHelper, arrow, flowPhase, arrowColor);
            }
        }

        private static void AddBuildingHighlight(VertexHelper vertexHelper, StorageNetworkConnectionHighlight highlight)
        {
            AddQuad(
                vertexHelper,
                highlight.BottomLeft,
                highlight.BottomRight,
                highlight.TopRight,
                highlight.TopLeft,
                new Color32(255, 190, 80, 72));

            Color32 outline = new Color32(5, 13, 24, 232);
            Color32 edge = new Color32(255, 199, 94, 245);
            AddHighlightEdge(vertexHelper, highlight.BottomLeft, highlight.BottomRight, outline, edge);
            AddHighlightEdge(vertexHelper, highlight.BottomRight, highlight.TopRight, outline, edge);
            AddHighlightEdge(vertexHelper, highlight.TopRight, highlight.TopLeft, outline, edge);
            AddHighlightEdge(vertexHelper, highlight.TopLeft, highlight.BottomLeft, outline, edge);
        }

        private static void AddHighlightEdge(
            VertexHelper vertexHelper,
            Vector2 start,
            Vector2 end,
            Color32 outline,
            Color32 edge)
        {
            AddThickSegment(vertexHelper, start, end, 5f, outline);
            AddThickSegment(vertexHelper, start, end, 2f, edge);
        }

        private static void AddFlowArrows(
            VertexHelper vertexHelper,
            StorageNetworkConnectionArrow arrow,
            float flowPhase,
            Color32 color)
        {
            Vector2 start = arrow.Start;
            Vector2 end = arrow.End;
            float length = (end - start).magnitude;
            if (length < 8f)
            {
                return;
            }

            GetCurveControls(start, end, out Vector2 control1, out Vector2 control2);
            int markerCount = Mathf.Clamp(Mathf.RoundToInt(length / FlowArrowSpacing), 1, MaxFlowArrowsPerConnection);
            float markerScale = Mathf.Min(1f, length / (FlowArrowLength + 2f * AntialiasWidth));
            for (int i = 0; i < markerCount; i++)
            {
                float t = (i + flowPhase) / markerCount;
                Vector2 center = EvaluateCurve(start, control1, control2, end, t);
                Vector2 tangent = EvaluateCurveTangent(start, control1, control2, end, t);
                AddFlowArrow(vertexHelper, center, tangent, markerScale, color, arrow.IsActive);
            }
        }

        private static Color32 GetNativeFlowArrowColor()
        {
            ColorSet colorSet = GlobalAssets.Instance != null ? GlobalAssets.Instance.colorSet : null;
            return colorSet != null
                ? colorSet.flowArrowColor
                : new Color32(85, 255, 125, 255);
        }

        private static void AddFlowArrow(
            VertexHelper vertexHelper,
            Vector2 center,
            Vector2 tangent,
            float scale,
            Color32 color,
            bool active)
        {
            if (tangent.sqrMagnitude < 0.01f)
            {
                return;
            }

            tangent.Normalize();
            Vector2 perpendicular = Vector2.Perpendicular(tangent);
            Color32 transparent = active ? ActiveArrowOutlineColor : color;
            transparent.a = 0;

            int firstIndex = vertexHelper.currentVertCount;
            int cornerCount = FlowArrowOutline.Length;
            int verticesPerCorner = active ? 4 : 2;
            for (int i = 0; i < cornerCount; i++)
            {
                Vector2 corner = FlowArrowOutline[i];
                Vector2 previous = FlowArrowOutline[(i + cornerCount - 1) % cornerCount];
                Vector2 next = FlowArrowOutline[(i + 1) % cornerCount];
                Vector2 incomingNormal = Vector2.Perpendicular(previous - corner).normalized;
                Vector2 outgoingNormal = Vector2.Perpendicular(corner - next).normalized;
                Vector2 offset = (incomingNormal + outgoingNormal) /
                    (1f + Vector2.Dot(incomingNormal, outgoingNormal));

                Vector2 inner = center + (tangent * corner.x + perpendicular * corner.y) * scale;
                Vector2 outward = tangent * offset.x + perpendicular * offset.y;
                Vector2 edge = inner;
                vertexHelper.AddVert(inner, color, Vector2.zero);
                if (active)
                {
                    edge += outward * (ActiveArrowOutlineWidth * scale);
                    vertexHelper.AddVert(inner, ActiveArrowOutlineColor, Vector2.zero);
                    vertexHelper.AddVert(edge, ActiveArrowOutlineColor, Vector2.zero);
                }

                vertexHelper.AddVert(edge + outward * AntialiasWidth, transparent, Vector2.zero);
            }

            // The front tip can fan across both arms without filling the rear notch.
            for (int i = 1; i < cornerCount - 1; i++)
            {
                vertexHelper.AddTriangle(firstIndex,
                    firstIndex + verticesPerCorner * i, firstIndex + verticesPerCorner * (i + 1));
            }

            for (int i = 0; i < cornerCount; i++)
            {
                int inner = firstIndex + verticesPerCorner * i;
                int nextInner = firstIndex + verticesPerCorner * ((i + 1) % cornerCount);
                if (active)
                {
                    AddFlowArrowBand(vertexHelper, inner + 1, nextInner + 1);
                    AddFlowArrowBand(vertexHelper, inner + 2, nextInner + 2);
                }
                else
                {
                    AddFlowArrowBand(vertexHelper, inner, nextInner);
                }
            }
        }

        private static void AddFlowArrowBand(VertexHelper vertexHelper, int inner, int nextInner)
        {
            vertexHelper.AddTriangle(inner, inner + 1, nextInner + 1);
            vertexHelper.AddTriangle(inner, nextInner + 1, nextInner);
        }

        private static void GetCurveControls(
            Vector2 start,
            Vector2 end,
            out Vector2 control1,
            out Vector2 control2)
        {
            Vector2 delta = end - start;
            float length = delta.magnitude;
            Vector2 direction = length > 0.01f ? delta / length : Vector2.right;
            Vector2 normal = new Vector2(-direction.y, direction.x);
            float bend = Mathf.Min(length * 0.05f, 24f);
            control1 = start + delta * 0.32f + normal * bend;
            control2 = end - delta * 0.32f + normal * bend;
        }

        private static Vector2 EvaluateCurve(
            Vector2 start,
            Vector2 control1,
            Vector2 control2,
            Vector2 end,
            float t)
        {
            float inverse = 1f - t;
            float inverseSquared = inverse * inverse;
            float tSquared = t * t;
            return inverseSquared * inverse * start +
                   3f * inverseSquared * t * control1 +
                   3f * inverse * tSquared * control2 +
                   tSquared * t * end;
        }

        private static Vector2 EvaluateCurveTangent(
            Vector2 start,
            Vector2 control1,
            Vector2 control2,
            Vector2 end,
            float t)
        {
            float inverse = 1f - t;
            return 3f * inverse * inverse * (control1 - start) +
                   6f * inverse * t * (control2 - control1) +
                   3f * t * t * (end - control2);
        }

        private static void AddThickSegment(
            VertexHelper vertexHelper,
            Vector2 start,
            Vector2 end,
            float thickness,
            Color32 color)
        {
            Vector2 delta = end - start;
            float length = delta.magnitude;
            if (length < 0.1f)
            {
                return;
            }

            Vector2 perpendicular = new Vector2(-delta.y / length, delta.x / length);
            Vector2 halfThickness = perpendicular * (thickness * 0.5f);
            Vector2 outerThickness = perpendicular * (thickness * 0.5f + AntialiasWidth);
            Color32 transparent = color;
            transparent.a = 0;

            int firstIndex = vertexHelper.currentVertCount;
            vertexHelper.AddVert(start + outerThickness, transparent, Vector2.zero);
            vertexHelper.AddVert(start + halfThickness, color, Vector2.zero);
            vertexHelper.AddVert(start - halfThickness, color, Vector2.zero);
            vertexHelper.AddVert(start - outerThickness, transparent, Vector2.zero);
            vertexHelper.AddVert(end + outerThickness, transparent, Vector2.zero);
            vertexHelper.AddVert(end + halfThickness, color, Vector2.zero);
            vertexHelper.AddVert(end - halfThickness, color, Vector2.zero);
            vertexHelper.AddVert(end - outerThickness, transparent, Vector2.zero);

            vertexHelper.AddTriangle(firstIndex + 1, firstIndex + 2, firstIndex + 6);
            vertexHelper.AddTriangle(firstIndex + 6, firstIndex + 5, firstIndex + 1);
            vertexHelper.AddTriangle(firstIndex, firstIndex + 1, firstIndex + 5);
            vertexHelper.AddTriangle(firstIndex + 5, firstIndex + 4, firstIndex);
            vertexHelper.AddTriangle(firstIndex + 2, firstIndex + 3, firstIndex + 7);
            vertexHelper.AddTriangle(firstIndex + 7, firstIndex + 6, firstIndex + 2);
        }

        private static void AddQuad(
            VertexHelper vertexHelper,
            Vector2 first,
            Vector2 second,
            Vector2 third,
            Vector2 fourth,
            Color32 color)
        {
            int firstIndex = vertexHelper.currentVertCount;
            vertexHelper.AddVert(first, color, Vector2.zero);
            vertexHelper.AddVert(second, color, Vector2.zero);
            vertexHelper.AddVert(third, color, Vector2.zero);
            vertexHelper.AddVert(fourth, color, Vector2.zero);
            vertexHelper.AddTriangle(firstIndex, firstIndex + 1, firstIndex + 2);
            vertexHelper.AddTriangle(firstIndex + 2, firstIndex + 3, firstIndex);
        }

    }
}
