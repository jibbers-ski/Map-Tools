using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Jibbers.MapTools
{

#if UNITY_EDITOR
    using UnityEditor;

    [CustomEditor(typeof(FenceBuilder))]
    public class FenceBuilderEditor : Editor
    {
        const float ThumbnailSize = 72f;

        readonly Dictionary<string, int> placedCountByPrefabName = new Dictionary<string, int>();
        bool editingPoints;
        bool addingPoints;
        int selectedPoint = -1;

        void OnEnable()
        {
            Undo.undoRedoPerformed += SceneView.RepaintAll;
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= SceneView.RepaintAll;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script", "entryIndex", "points");
            serializedObject.ApplyModifiedProperties();

            var builder = (FenceBuilder)target;

            EditorGUILayout.Space(6);
            var path = builder.BakePath();
            EditorGUILayout.LabelField($"Points: {builder.points.Count}   Length: {(path != null ? path.totalLength : 0f):0.0} m", EditorStyles.miniLabel);

            GUI.color = editingPoints ? Color.yellow : Color.white;
            if (GUILayout.Button(editingPoints ? "Stop Editing  (Esc)" : "Edit Points"))
            {
                editingPoints = !editingPoints;
                addingPoints = editingPoints && builder.points.Count == 0;
                selectedPoint = -1;
                if (editingPoints && SceneView.lastActiveSceneView != null)
                    SceneView.lastActiveSceneView.Focus();
                SceneView.RepaintAll();
            }
            GUI.color = Color.white;

            if (editingPoints)
            {
                addingPoints = GUILayout.Toggle(addingPoints, "Add Points (click ground to append)", "Button");
                EditorGUILayout.HelpBox(
                    "Click sphere: select point  ·  Drag selected sphere: slide along the ground\n" +
                    "Arrow handles: exact XYZ  ·  X: delete selected  ·  Hold Ctrl: click point deletes it\n" +
                    "Click ground: append point (Add Points mode)  ·  Ctrl+Click ground: append point\n" +
                    "Shift+Click near line: insert point  ·  Esc: stop",
                    MessageType.Info);

                if (selectedPoint >= 0 && GUILayout.Button("Delete Selected Point"))
                    DeletePoint(builder, selectedPoint);
                if (GUILayout.Button(new GUIContent("Drop Points To Ground", "Snap every point's height onto the terrain below it.")))
                {
                    Undo.RecordObject(builder, "Drop Fence Points To Ground");
                    for (int i = 0; i < builder.points.Count; i++)
                    {
                        Vector3 world = builder.transform.TransformPoint(builder.points[i]);
                        if (FenceBuilder.GroundHeightAt(world, out float height))
                            builder.points[i] = builder.transform.InverseTransformPoint(new Vector3(world.x, height, world.z));
                    }
                    MarkChanged(builder);
                }
            }

            EditorGUILayout.Space(6);
            DrawFencePicker(builder);

            EditorGUILayout.Space(6);
            var entry = builder.Entry;
            using (new EditorGUI.DisabledScope(entry == null || !entry.IsUsable || path == null))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Generate", GUILayout.Height(26))) Generate(builder);
                if (GUILayout.Button("Clear", GUILayout.Height(26), GUILayout.Width(90))) Clear(builder);
                EditorGUILayout.EndHorizontal();

                if (GUILayout.Button("Randomize Seed + Generate"))
                {
                    Undo.RecordObject(builder, "Randomize Fence Seed");
                    builder.seed = Random.Range(0, 999999);
                    EditorUtility.SetDirty(builder);
                    Generate(builder);
                }
            }
            if (path == null)
                EditorGUILayout.HelpBox("Place at least two points to generate a fence.", MessageType.Info);

            if (AssetPreview.IsLoadingAssetPreviews())
                Repaint();
        }

        void OnSceneGUI()
        {
            var builder = (FenceBuilder)target;

            var path = builder.BakePath();
            if (path != null)
            {
                Handles.color = MoreColors.JibbersOrange;
                Handles.DrawAAPolyLine(3f, path.pos);
            }

            if (!editingPoints) return;
            HandleEditInput(builder, path);
            DrawPointHandles(builder);
        }

        void HandleEditInput(FenceBuilder builder, SkiLineBake path)
        {
            int controlId = GUIUtility.GetControlID("FenceBuilder".GetHashCode(), FocusType.Passive);
            HandleUtility.AddDefaultControl(controlId);

            var evt = Event.current;

            if (evt.type == EventType.KeyDown)
            {
                if (evt.keyCode == KeyCode.Escape)
                {
                    if (addingPoints) addingPoints = false;
                    else editingPoints = false;
                    evt.Use();
                    Repaint();
                    return;
                }
                if (evt.keyCode == KeyCode.X && selectedPoint >= 0)
                {
                    DeletePoint(builder, selectedPoint);
                    evt.Use();
                    return;
                }
            }

            if (evt.type != EventType.MouseDown || evt.button != 0 || evt.alt || HandleUtility.nearestControl != controlId) return;

            bool append = addingPoints || evt.control;
            bool insert = evt.shift;
            if ((append || insert) && GroundUnderMouse(evt.mousePosition, out Vector3 hitPoint))
            {
                Undo.RecordObject(builder, "Add Fence Point");
                Vector3 local = builder.transform.InverseTransformPoint(hitPoint);
                if (insert && path != null)
                {
                    float distance = SkiLineSpline.NearestDistance(path, hitPoint, out _);
                    int segment = Mathf.Clamp(SkiLineSpline.IndexAtDistance(path, distance) / FenceBuilder.SamplesPerSegment, 0, builder.points.Count - 2);
                    builder.points.Insert(segment + 1, local);
                    selectedPoint = segment + 1;
                }
                else
                {
                    builder.points.Add(local);
                    selectedPoint = builder.points.Count - 1;
                }
                MarkChanged(builder);
            }
            evt.Use();
        }

        void DrawPointHandles(FenceBuilder builder)
        {
            var evt = Event.current;
            bool deleteMode = evt.control;

            for (int i = 0; i < builder.points.Count; i++)
            {
                Vector3 world = builder.transform.TransformPoint(builder.points[i]);
                float size = HandleUtility.GetHandleSize(world) * 0.15f;
                bool isSelected = i == selectedPoint;

                Handles.color = deleteMode ? MoreColors.Crimson : isSelected ? MoreColors.JibbersOrange : MoreColors.Azure;
                Handles.DrawLine(world, world + Vector3.up * size * 5f, 2f);

                if (deleteMode)
                {
                    if (Handles.Button(world, Quaternion.identity, size, size * 2f, Handles.SphereHandleCap))
                    {
                        DeletePoint(builder, i);
                        break;
                    }
                }
                else if (isSelected)
                {
                    EditorGUI.BeginChangeCheck();
                    Vector3 dragged = Handles.FreeMoveHandle(world, size * 1.2f, Vector3.zero, Handles.SphereHandleCap);
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(builder, "Move Fence Point");
                        builder.points[i] = builder.transform.InverseTransformPoint(GroundUnderMouse(evt.mousePosition, out Vector3 hitPoint) ? hitPoint : dragged);
                        MarkChanged(builder);
                    }

                    EditorGUI.BeginChangeCheck();
                    Vector3 exact = Handles.PositionHandle(world, Quaternion.identity);
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(builder, "Move Fence Point");
                        builder.points[i] = builder.transform.InverseTransformPoint(exact);
                        MarkChanged(builder);
                    }
                }
                else if (Handles.Button(world, Quaternion.identity, size, size * 2.5f, Handles.SphereHandleCap))
                {
                    selectedPoint = i;
                    Repaint();
                }
                Handles.Label(world + Vector3.up * size * 6f, i.ToString(), EditorStyles.whiteBoldLabel);
            }
        }

        void DeletePoint(FenceBuilder builder, int index)
        {
            if (index < 0 || index >= builder.points.Count) return;
            Undo.RecordObject(builder, "Delete Fence Point");
            builder.points.RemoveAt(index);
            if (selectedPoint == index) selectedPoint = -1;
            else if (selectedPoint > index) selectedPoint--;
            MarkChanged(builder);
        }

        void MarkChanged(FenceBuilder builder)
        {
            EditorUtility.SetDirty(builder);
            SceneView.RepaintAll();
            Repaint();
        }

        void DrawFencePicker(FenceBuilder builder)
        {
            if (builder.catalog == null)
            {
                EditorGUILayout.HelpBox("Assign a Fence Catalog to choose a fence.", MessageType.Info);
                return;
            }
            if (builder.catalog.entries.Count == 0)
            {
                EditorGUILayout.HelpBox("The catalog has no entries yet.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField("Fence Kind", EditorStyles.boldLabel);

            float available = EditorGUIUtility.currentViewWidth - 40f;
            int perRow = Mathf.Max(1, Mathf.FloorToInt(available / (ThumbnailSize + 8f)));
            var labelStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.UpperCenter, wordWrap = true };

            int i = 0;
            while (i < builder.catalog.entries.Count)
            {
                EditorGUILayout.BeginHorizontal();
                for (int column = 0; column < perRow && i < builder.catalog.entries.Count; column++, i++)
                {
                    var entry = builder.catalog.entries[i];
                    EditorGUILayout.BeginVertical(GUILayout.Width(ThumbnailSize));

                    var rect = GUILayoutUtility.GetRect(ThumbnailSize, ThumbnailSize, GUILayout.Width(ThumbnailSize), GUILayout.Height(ThumbnailSize));
                    if (i == builder.entryIndex)
                        EditorGUI.DrawRect(new Rect(rect.x - 2, rect.y - 2, rect.width + 4, rect.height + 4), new Color(0.3f, 0.6f, 1f, 0.9f));
                    EditorGUI.DrawRect(rect, new Color(0f, 0f, 0f, 0.2f));

                    var thumbnailPrefab = entry != null ? entry.Thumbnail : null;
                    var preview = thumbnailPrefab != null ? AssetPreview.GetAssetPreview(thumbnailPrefab) : null;
                    if (preview != null)
                        GUI.DrawTexture(rect, preview, ScaleMode.ScaleToFit);

                    if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                    {
                        Undo.RecordObject(builder, "Select Fence");
                        builder.entryIndex = i;
                        EditorUtility.SetDirty(builder);
                    }

                    EditorGUILayout.LabelField(entry != null ? entry.Label : "?", labelStyle, GUILayout.Width(ThumbnailSize));
                    EditorGUILayout.EndVertical();
                }
                EditorGUILayout.EndHorizontal();
            }

            var selected = builder.Entry;
            if (selected == null)
                EditorGUILayout.HelpBox("No fence selected.", MessageType.Warning);
            else if (!selected.IsUsable)
                EditorGUILayout.HelpBox($"'{selected.Label}' cannot be generated: {selected.Problem}.", MessageType.Warning);
            else
                EditorGUILayout.LabelField($"Selected: {selected.Label}  ({selected.type})", EditorStyles.miniLabel);
        }

        static void Clear(FenceBuilder builder)
        {
            var holder = builder.GetHolder(false);
            if (holder != null) Undo.DestroyObjectImmediate(holder.gameObject);
        }

        void Generate(FenceBuilder builder)
        {
            var path = builder.BakePath();
            var entry = builder.Entry;
            if (path == null || path.totalLength <= 0.0001f || entry == null || !entry.IsUsable) return;

            Clear(builder);
            Undo.RecordObject(builder, "Generate Fence");
            var holder = builder.GetHolder(true);
            Undo.RegisterCreatedObjectUndo(holder.gameObject, "Generate Fence");

            placedCountByPrefabName.Clear();
            var rng = new System.Random(builder.seed);
            float length = path.totalLength;
            float totalWeight = entry.TotalWeight();
            float fenceScale = Mathf.Max(0.01f, entry.fenceScale);

            float distance = 0f;
            int guard = 0;

            if (entry.type == FenceCatalog.FenceType.Net)
            {
                while (guard++ < 100000)
                {
                    Place(builder, holder, entry.post, path, distance, 0f, rng, builder.randomizePosts,
                          entry.postForwardAxis, entry.postUpAxis, entry.postScale * fenceScale, rise: entry.postHeightOffset);

                    var panel = PickWeighted(rng, entry, totalWeight);
                    if (panel == null) break;

                    float panelWidth = Mathf.Max(0.001f, panel.width) * fenceScale;
                    float step = panelWidth + builder.spacing;
                    if (distance + step > length) break;

                    Place(builder, holder, panel.prefab, path, distance, panelWidth, rng, true,
                          entry.forwardAxis, entry.upAxis, fenceScale, rise: entry.panelHeightOffset);
                    distance += step;
                }
            }
            else if (entry.segments != null && entry.segments.Count > 0 && entry.SegmentWeight() > 0f)
            {
                bool phaseLeft = rng.NextDouble() < 0.5;
                int phaseLength = RandomInt(rng, entry.sidePhasePieces.x, entry.sidePhasePieces.y);
                int phaseCount = 0;

                while (distance < length && guard++ < 100000)
                {
                    if (phaseCount >= phaseLength)
                    {
                        phaseLeft = !phaseLeft;
                        phaseLength = RandomInt(rng, entry.sidePhasePieces.x, entry.sidePhasePieces.y);
                        phaseCount = 0;
                    }

                    var segment = PickSegmentPhased(rng, entry, phaseLeft);
                    if (segment == null) break;

                    int count = RandomInt(rng, segment.count.x, segment.count.y);
                    float leanSign = segment.leanSide == FenceCatalog.Side.Random
                        ? (phaseLeft ? 1f : -1f)
                        : SideSign(rng, segment.leanSide, true);
                    float lean = RandomRange(rng, segment.leanDeg) * leanSign;
                    float lateral = RandomRange(rng, segment.lateralOffset) * SideSign(rng, segment.offsetSide, false) * Mathf.Max(0f, entry.offsetScale);
                    float longitudinal = RandomRange(rng, segment.longitudinalOffset);

                    distance = Mathf.Max(0f, distance + longitudinal);

                    for (int k = 0; k < count && distance < length; k++)
                    {
                        var piece = PickWeighted(rng, entry, totalWeight);
                        if (piece == null) break;

                        float lateralEnd = (k == count - 1 && segment.returnToSpline) ? 0f : lateral;
                        float width = Mathf.Max(0.001f, piece.width) * fenceScale;
                        Place(builder, holder, piece.prefab, path, distance, width, rng, true,
                              entry.forwardAxis, entry.upAxis, fenceScale, lateral, lateralEnd, lean, entry.panelHeightOffset);
                        phaseCount++;
                        distance += width + builder.spacing;
                    }
                }
            }
            else
            {
                while (distance < length && guard++ < 100000)
                {
                    var piece = PickWeighted(rng, entry, totalWeight);
                    if (piece == null) break;

                    float width = Mathf.Max(0.001f, piece.width) * fenceScale;
                    Place(builder, holder, piece.prefab, path, distance, width, rng, true,
                          entry.forwardAxis, entry.upAxis, fenceScale, rise: entry.panelHeightOffset);
                    distance += width + builder.spacing;
                }
            }

            Debug.Log($"[FenceBuilder] '{entry.Label}' ({entry.type}): {placedCountByPrefabName.Values.Sum()} pieces along {length:0.0} m (seed {builder.seed})\n" +
                      string.Join("\n", placedCountByPrefabName.Select(pair => $"   {pair.Key}: {pair.Value}")));
        }

        void Place(FenceBuilder builder, Transform holder, GameObject prefab, SkiLineBake path, float distance, float span,
                   System.Random rng, bool randomise, FenceCatalog.Axis forwardAxis, FenceCatalog.Axis upAxis, float extraScale = 1f,
                   float lateralStart = 0f, float lateralEnd = 0f, float rollDegrees = 0f, float rise = 0f)
        {
            if (prefab == null) return;

            bool isPost = span <= 0.0001f;
            float probe = isPost ? Mathf.Min(0.5f, path.totalLength * 0.01f) : span;
            Vector3 start = SkiLineSpline.PointAtDistance(path, distance);
            Vector3 end = SkiLineSpline.PointAtDistance(path, distance + probe);

            if (Mathf.Abs(lateralStart) > 0.0001f || Mathf.Abs(lateralEnd) > 0.0001f)
            {
                Vector3 flat = end - start; flat.y = 0f;
                if (flat.sqrMagnitude < 1e-6f) flat = Vector3.forward;
                Vector3 right = Vector3.Cross(Vector3.up, flat.normalized).normalized;
                start += right * lateralStart;
                end += right * lateralEnd;
            }

            if (builder.followGround)
            {
                if (FenceBuilder.GroundHeightAt(start, out float startHeight)) start.y = startHeight;
                if (FenceBuilder.GroundHeightAt(end, out float endHeight)) end.y = endHeight;
            }

            Vector3 tangent = end - start;
            if (isPost) tangent.y = 0f;
            if (tangent.sqrMagnitude < 1e-6f) tangent = Vector3.forward;
            tangent.Normalize();

            Vector3 position = (isPost || builder.pivotAtStart) ? start : (start + end) * 0.5f;
            position += Vector3.up * rise;

            Quaternion rotation = Quaternion.identity;
            if (builder.alignToLine)
            {
                Quaternion frame = Quaternion.LookRotation(tangent, Vector3.up);
                Vector3 prefabForward = FenceCatalog.AxisToVector(forwardAxis);
                Vector3 prefabUp = FenceCatalog.AxisToVector(upAxis);
                rotation = Mathf.Abs(Vector3.Dot(prefabForward, prefabUp)) > 0.999f
                    ? frame
                    : frame * Quaternion.Inverse(Quaternion.LookRotation(prefabForward, prefabUp));
            }

            if (Mathf.Abs(rollDegrees) > 0.001f)
                rotation = Quaternion.AngleAxis(rollDegrees, tangent) * rotation;

            float yaw = builder.yawOffset;
            if (randomise && builder.randomYaw > 0f)
                yaw += ((float)rng.NextDouble() * 2f - 1f) * builder.randomYaw;
            rotation *= Quaternion.Euler(0f, yaw, 0f);

            var placed = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
            placedCountByPrefabName.TryGetValue(prefab.name, out int placedCount);
            placedCountByPrefabName[prefab.name] = placedCount + 1;
            placed.transform.SetPositionAndRotation(position, rotation);

            float scale = extraScale;
            if (randomise && (builder.randomScale.x != 1f || builder.randomScale.y != 1f))
                scale *= Mathf.Lerp(builder.randomScale.x, builder.randomScale.y, (float)rng.NextDouble());
            if (!Mathf.Approximately(scale, 1f))
                placed.transform.localScale *= scale;

            Undo.RegisterCreatedObjectUndo(placed, "Generate Fence Piece");
        }

        static bool GroundUnderMouse(Vector2 mousePosition, out Vector3 hitPoint)
        {
            var ray = HandleUtility.GUIPointToWorldRay(mousePosition);
            float nearest = float.MaxValue;
            hitPoint = Vector3.zero;
            foreach (var terrain in Terrain.activeTerrains)
            {
                var terrainCollider = terrain.GetComponent<TerrainCollider>();
                if (terrainCollider != null && terrainCollider.Raycast(ray, out RaycastHit hit, 100000f) && hit.distance < nearest)
                {
                    nearest = hit.distance;
                    hitPoint = hit.point;
                }
            }
            if (nearest < float.MaxValue) return true;
            return HandleUtility.PlaceObject(mousePosition, out hitPoint, out _);
        }

        static FenceCatalog.Piece PickWeighted(System.Random rng, FenceCatalog.Entry entry, float totalWeight)
        {
            if (entry.useDefaultPieceOnly) return entry.DefaultPiece();
            if (totalWeight <= 0f) return null;

            double remaining = rng.NextDouble() * totalWeight;
            FenceCatalog.Piece lastValid = null;
            foreach (var piece in entry.pieces)
            {
                if (piece == null || !piece.IsValid) continue;
                float weight = Mathf.Max(0f, piece.weight);
                if (weight <= 0f) continue;
                lastValid = piece;
                remaining -= weight;
                if (remaining <= 0.0) return piece;
            }
            return lastValid;
        }

        static FenceCatalog.Segment PickSegmentPhased(System.Random rng, FenceCatalog.Entry entry, bool phaseLeft)
        {
            float total = 0f;
            foreach (var segment in entry.segments)
                if (segment != null && FitsPhase(segment, phaseLeft)) total += Mathf.Max(0f, segment.weight);
            if (total <= 0f)
                return PickSegment(rng, entry, entry.SegmentWeight());

            double remaining = rng.NextDouble() * total;
            foreach (var segment in entry.segments)
            {
                if (segment == null || !FitsPhase(segment, phaseLeft)) continue;
                remaining -= Mathf.Max(0f, segment.weight);
                if (remaining <= 0.0) return segment;
            }
            return null;
        }

        static bool FitsPhase(FenceCatalog.Segment segment, bool phaseLeft)
        {
            bool straight = Mathf.Max(Mathf.Abs(segment.leanDeg.x), Mathf.Abs(segment.leanDeg.y)) < 0.01f;
            if (straight || segment.leanSide == FenceCatalog.Side.Random) return true;
            return (segment.leanSide == FenceCatalog.Side.Left) == phaseLeft;
        }

        static FenceCatalog.Segment PickSegment(System.Random rng, FenceCatalog.Entry entry, float total)
        {
            double remaining = rng.NextDouble() * total;
            foreach (var segment in entry.segments)
            {
                if (segment == null) continue;
                remaining -= Mathf.Max(0f, segment.weight);
                if (remaining <= 0.0) return segment;
            }
            return null;
        }

        static int RandomInt(System.Random rng, int a, int b)
        {
            int low = Mathf.Max(1, Mathf.Min(a, b)), high = Mathf.Max(low, Mathf.Max(a, b));
            return low + (int)(rng.NextDouble() * (high - low + 1));
        }

        static float RandomRange(System.Random rng, Vector2 range) =>
            Mathf.Lerp(Mathf.Min(range.x, range.y), Mathf.Max(range.x, range.y), (float)rng.NextDouble());

        static float SideSign(System.Random rng, FenceCatalog.Side side, bool isLean)
        {
            if (side == FenceCatalog.Side.Random) return rng.NextDouble() < 0.5 ? 1f : -1f;
            bool left = side == FenceCatalog.Side.Left;
            return isLean ? (left ? 1f : -1f) : (left ? -1f : 1f);
        }
    }
#endif

    public class FenceBuilder : MonoBehaviour
    {
        public const int SamplesPerSegment = 32;
        const string HolderName = "__FenceOutput";

        public List<Vector3> points = new List<Vector3>();

        [Tooltip("Set each piece onto the terrain below it instead of the line's own height.")]
        public bool followGround = true;

        [Header("Fence")]
        [Tooltip("Catalog holding every fence kind. Pick the kind with the thumbnails below.")]
        public FenceCatalog catalog;
        public int entryIndex = 0;

        [Header("Placement")]
        [Tooltip("Extra gap added after each piece's width.")]
        public float spacing = 0f;
        [Tooltip("Align each piece's forward to the line direction.")]
        public bool alignToLine = true;
        [Tooltip("Pivot at the piece's START (ends butt together). Off = piece centered on its segment. Match your prefab's pivot.")]
        public bool pivotAtStart = true;
        [Tooltip("Extra Y rotation offset applied to every piece (degrees).")]
        public float yawOffset = 0f;
        [Tooltip("Parent spawned objects under this transform (kept tidy, easy to clear).")]
        public bool parentUnderThis = true;

        [Header("Randomizer")]
        public int seed = 0;
        [Tooltip("Random extra yaw per piece (+/- degrees). 0 = none.")]
        public float randomYaw = 0f;
        [Tooltip("Random uniform scale range. (1,1) = no scaling.")]
        public Vector2 randomScale = new Vector2(1f, 1f);
        [Tooltip("Apply the random yaw and scale to net POSTS as well.")]
        public bool randomizePosts = false;

        [SerializeField, HideInInspector] Transform holder;

        public FenceCatalog.Entry Entry => catalog != null ? catalog.Get(entryIndex) : null;

#if UNITY_EDITOR
        void Reset()
        {
            if (catalog != null) return;
            string bestPath = UnityEditor.AssetDatabase.FindAssets("t:FenceCatalog")
                .Select(UnityEditor.AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path.StartsWith("Assets/") ? 0 : 1)
                .ThenBy(path => System.IO.Path.GetFileNameWithoutExtension(path) == "FenceCatalog" ? 0 : 1)
                .ThenBy(path => path, System.StringComparer.Ordinal)
                .FirstOrDefault();
            if (bestPath != null)
                catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<FenceCatalog>(bestPath);
        }
#endif

        public SkiLineBake BakePath()
        {
            if (points == null || points.Count < 2) return null;

            int count = (points.Count - 1) * SamplesPerSegment + 1;
            var path = new SkiLineBake { pos = new Vector3[count], cumDist = new float[count] };
            for (int i = 0; i < count; i++)
            {
                int segment = Mathf.Min(i / SamplesPerSegment, points.Count - 2);
                float u = (i - segment * SamplesPerSegment) / (float)SamplesPerSegment;
                path.pos[i] = transform.TransformPoint(SkiLineSpline.GetPoint(points, segment, u));
                if (i > 0) path.cumDist[i] = path.cumDist[i - 1] + Vector3.Distance(path.pos[i - 1], path.pos[i]);
            }
            path.totalLength = path.cumDist[count - 1];
            return path;
        }

        public Transform GetHolder(bool createIfMissing)
        {
            if (holder != null) return holder;
            if (!createIfMissing) return null;
            var holderObject = new GameObject(HolderName);
            holderObject.transform.SetParent(parentUnderThis ? transform : null, false);
            holder = holderObject.transform;
            return holder;
        }

        public static bool GroundHeightAt(Vector3 world, out float height)
        {
            foreach (var terrain in Terrain.activeTerrains)
            {
                Vector3 local = world - terrain.transform.position;
                Vector3 size = terrain.terrainData.size;
                if (local.x < 0f || local.z < 0f || local.x > size.x || local.z > size.z) continue;
                height = terrain.SampleHeight(world) + terrain.transform.position.y;
                return true;
            }
            height = world.y;
            return false;
        }
    }
}
