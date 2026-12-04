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

        private readonly Color inputConnectionColor;
        private readonly Color outputConnectionColor;
        private readonly List<StorageNetworkConnectionLink> connections = new List<StorageNetworkConnectionLink>();
        private readonly List<StorageNetworkConnectionArrow> arrows = new List<StorageNetworkConnectionArrow>();
        private readonly List<StorageNetworkConnectionHighlight> highlights = new List<StorageNetworkConnectionHighlight>();
        private readonly HashSet<int> highlightedObjectIds = new HashSet<int>();
        private GameObject root;
        private RectTransform rootRect;
        private Canvas canvas;
        private StorageNetworkConnectionOverlayGraphic graphic;
        private bool active;
        private float refreshTimer;

        public StorageNetworkConnectionOverlayView(Color inputConnectionColor, Color outputConnectionColor)
        {
            this.inputConnectionColor = inputConnectionColor;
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
                graphic?.SetConnections(arrows, highlights, inputConnectionColor, outputConnectionColor);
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
            graphic.SetConnections(arrows, highlights, inputConnectionColor, outputConnectionColor);
        }

        public void Reset()
        {
            active = false;
            connections.Clear();
            arrows.Clear();
            highlights.Clear();
            highlightedObjectIds.Clear();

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

            // Keep guide lines behind the game's overlay UI while still above the world.
            root.transform.SetAsFirstSibling();
            root.SetActive(active);
            return true;
        }

        private void RefreshArrowPositions()
        {
            arrows.Clear();
            highlights.Clear();
            highlightedObjectIds.Clear();
            Camera worldCamera = Camera.main;
            if (worldCamera == null || rootRect == null || canvas == null)
            {
                return;
            }

            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            for (int i = 0; i < connections.Count; i++)
            {
                StorageNetworkConnectionLink connection = connections[i];
                if (connection.Source == null || connection.Target == null)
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
                sourceScreen.x += screenDirection.x * 12f;
                sourceScreen.y += screenDirection.y * 12f;
                targetScreen.x -= screenDirection.x * 20f;
                targetScreen.y -= screenDirection.y * 20f;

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

                arrows.Add(new StorageNetworkConnectionArrow(sourceLocal, targetLocal, connection.Flow));
            }
        }

        private void AddBuildingHighlight(GameObject gameObject, Camera worldCamera, Camera uiCamera)
        {
            if (gameObject == null || !highlightedObjectIds.Add(gameObject.GetInstanceID()))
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
        public StorageNetworkConnectionLink(GameObject source, GameObject target, StorageNetworkConnectionFlow flow)
        {
            Source = source;
            Target = target;
            Flow = flow;
        }

        public GameObject Source { get; }

        public GameObject Target { get; }

        public StorageNetworkConnectionFlow Flow { get; }
    }

    internal enum StorageNetworkConnectionFlow
    {
        IntoNetwork,
        OutOfNetwork
    }

    internal readonly struct StorageNetworkConnectionArrow
    {
        public StorageNetworkConnectionArrow(Vector2 start, Vector2 end, StorageNetworkConnectionFlow flow)
        {
            Start = start;
            End = end;
            Flow = flow;
        }

        public Vector2 Start { get; }

        public Vector2 End { get; }

        public StorageNetworkConnectionFlow Flow { get; }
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
        private static readonly HashSet<long> ConnectionKeys = new HashSet<long>();

        public static void Collect(List<StorageNetworkConnectionLink> destination)
        {
            destination.Clear();
            ConnectionKeys.Clear();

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
                activeWorldId,
                destination);
        }

        private static void Add(
            GameObject source,
            GameObject target,
            StorageNetworkConnectionFlow flow,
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
            if (ConnectionKeys.Add(key))
            {
                destination.Add(new StorageNetworkConnectionLink(source, target, flow));
            }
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
        private const int CurveSegments = 28;
        private const float OutlineThickness = 8f;
        private const float LineThickness = 4f;
        private const float OutlineArrowWidth = 21f;
        private const float ArrowWidth = 14f;
        private const float ArrowLength = 19f;
        private readonly List<StorageNetworkConnectionArrow> arrows = new List<StorageNetworkConnectionArrow>();
        private readonly List<StorageNetworkConnectionHighlight> highlights = new List<StorageNetworkConnectionHighlight>();
        private Color inputConnectionColor = new Color32(151, 229, 104, 255);
        private Color outputConnectionColor = new Color32(72, 220, 255, 255);

        internal void SetConnections(
            List<StorageNetworkConnectionArrow> arrowValues,
            List<StorageNetworkConnectionHighlight> highlightValues,
            Color inputColor,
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

            inputConnectionColor = inputColor;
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

            for (int i = 0; i < arrows.Count; i++)
            {
                StorageNetworkConnectionArrow arrow = arrows[i];
                Color32 arrowColor = (Color32)(arrow.Flow == StorageNetworkConnectionFlow.IntoNetwork
                    ? inputConnectionColor
                    : outputConnectionColor);
                float arcSide = i % 2 == 0 ? 1f : -1f;
                AddCurvedArrow(
                    vertexHelper,
                    arrow.Start,
                    arrow.End,
                    new Color32(5, 13, 24, 242),
                    OutlineThickness,
                    OutlineArrowWidth,
                    ArrowLength + 4f,
                    arcSide);
                AddCurvedArrow(
                    vertexHelper,
                    arrow.Start,
                    arrow.End,
                    arrowColor,
                    LineThickness,
                    ArrowWidth,
                    ArrowLength,
                    arcSide);
                AddFlowMarkers(vertexHelper, arrow.Start, arrow.End, arcSide);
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

        private static void AddCurvedArrow(
            VertexHelper vertexHelper,
            Vector2 start,
            Vector2 end,
            Color32 color,
            float thickness,
            float headWidth,
            float headLength,
            float arcSide)
        {
            GetCurveControls(start, end, arcSide, out Vector2 control1, out Vector2 control2);
            Vector2 endTangent = (end - control2).normalized;
            float length = (end - start).magnitude;
            if (length < 2f)
            {
                return;
            }

            headLength = Mathf.Min(headLength, length * 0.45f);
            Vector2 shoulder = end - endTangent * headLength;
            Vector2 previous = start;
            for (int segment = 1; segment <= CurveSegments; segment++)
            {
                float t = (float)segment / CurveSegments;
                Vector2 point = EvaluateCurve(start, control1, control2, end, t);
                if (segment == CurveSegments)
                {
                    point = shoulder;
                }

                AddThickSegment(vertexHelper, previous, point, thickness, color);
                previous = point;
            }

            Vector2 perpendicular = new Vector2(-endTangent.y, endTangent.x);
            Vector2 halfHead = perpendicular * (headWidth * 0.5f);
            AddTriangle(
                vertexHelper,
                end,
                shoulder + halfHead,
                shoulder - halfHead,
                color);
        }

        private static void AddFlowMarkers(VertexHelper vertexHelper, Vector2 start, Vector2 end, float arcSide)
        {
            GetCurveControls(start, end, arcSide, out Vector2 control1, out Vector2 control2);
            float phase = (Time.unscaledTime * 0.16f) % 0.28f;
            AddFlowMarker(vertexHelper, start, control1, control2, end, 0.25f + phase);
            AddFlowMarker(vertexHelper, start, control1, control2, end, 0.55f + phase);
        }

        private static void AddFlowMarker(
            VertexHelper vertexHelper,
            Vector2 start,
            Vector2 control1,
            Vector2 control2,
            Vector2 end,
            float t)
        {
            Vector2 center = EvaluateCurve(start, control1, control2, end, t);
            Vector2 tangent = EvaluateCurveTangent(start, control1, control2, end, t).normalized;
            if (tangent.sqrMagnitude < 0.01f)
            {
                return;
            }

            Vector2 perpendicular = new Vector2(-tangent.y, tangent.x);
            const float markerLength = 12f;
            const float markerWidth = 8f;
            Vector2 basePoint = center - tangent * markerLength * 0.5f;
            Vector2 halfWidth = perpendicular * (markerWidth * 0.5f);
            AddTriangle(
                vertexHelper,
                center + tangent * markerLength * 0.5f,
                basePoint + halfWidth,
                basePoint - halfWidth,
                new Color32(224, 250, 255, 255));
        }

        private static void GetCurveControls(
            Vector2 start,
            Vector2 end,
            float arcSide,
            out Vector2 control1,
            out Vector2 control2)
        {
            Vector2 delta = end - start;
            float length = delta.magnitude;
            Vector2 direction = length > 0.01f ? delta / length : Vector2.right;
            Vector2 normal = new Vector2(-direction.y, direction.x);
            float bend = Mathf.Clamp(length * 0.14f, 20f, 72f) * arcSide;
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

            Vector2 perpendicular = new Vector2(-delta.y / length, delta.x / length) * (thickness * 0.5f);
            AddQuad(
                vertexHelper,
                start + perpendicular,
                start - perpendicular,
                end - perpendicular,
                end + perpendicular,
                color);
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

        private static void AddTriangle(
            VertexHelper vertexHelper,
            Vector2 first,
            Vector2 second,
            Vector2 third,
            Color32 color)
        {
            int firstIndex = vertexHelper.currentVertCount;
            vertexHelper.AddVert(first, color, Vector2.zero);
            vertexHelper.AddVert(second, color, Vector2.zero);
            vertexHelper.AddVert(third, color, Vector2.zero);
            vertexHelper.AddTriangle(firstIndex, firstIndex + 1, firstIndex + 2);
        }
    }
}
