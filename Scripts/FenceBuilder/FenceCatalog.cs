using System.Collections.Generic;
using UnityEngine;

namespace Jibbers.MapTools
{

#if UNITY_EDITOR
    using UnityEditor;

    [CustomEditor(typeof(FenceCatalog))]
    public class FenceCatalogEditor : Editor
    {
        const float ThumbnailSize = 56f;

        int duplicateEntryAt = -1;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var entriesProp = serializedObject.FindProperty("entries");

            EditorGUILayout.LabelField("Fence Kinds", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                "Widths are the distance to advance, not the mesh size — rigid sections overlap at the joins.",
                EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(4);

            duplicateEntryAt = -1;
            for (int i = 0; i < entriesProp.arraySize; i++)
            {
                DrawEntry(entriesProp, i);
                EditorGUILayout.Space(6);
            }

            if (duplicateEntryAt >= 0)
                DuplicateEntry(entriesProp, duplicateEntryAt);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Add Fence Kind"))
                entriesProp.arraySize++;
            using (new EditorGUI.DisabledScope(entriesProp.arraySize == 0))
            {
                if (GUILayout.Button("Remove Last", GUILayout.Width(110)))
                    entriesProp.arraySize--;
            }
            EditorGUILayout.EndHorizontal();

            serializedObject.ApplyModifiedProperties();

            if (AssetPreview.IsLoadingAssetPreviews())
                Repaint();
        }

        void DrawEntry(SerializedProperty entriesProp, int index)
        {
            var entryProp = entriesProp.GetArrayElementAtIndex(index);
            var typeProp = entryProp.FindPropertyRelative("type");
            var piecesProp = entryProp.FindPropertyRelative("pieces");

            var entry = ((FenceCatalog)target).Get(index);

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();
            entryProp.isExpanded = EditorGUILayout.Foldout(entryProp.isExpanded,
                entry != null ? entry.Label : $"Entry {index}", true, EditorStyles.foldoutHeader);
            if (GUILayout.Button(new GUIContent("Duplicate", "Copy this fence kind to the end of the list."), GUILayout.Width(75)))
                duplicateEntryAt = index;
            EditorGUILayout.EndHorizontal();

            if (entry != null && !entry.IsUsable)
                EditorGUILayout.HelpBox($"Will be skipped: {entry.Problem}.", MessageType.Warning);

            if (!entryProp.isExpanded)
            {
                EditorGUILayout.EndVertical();
                return;
            }

            EditorGUILayout.PropertyField(entryProp.FindPropertyRelative("displayName"), new GUIContent("Name"));
            EditorGUILayout.PropertyField(typeProp, new GUIContent("Type"));
            EditorGUILayout.PropertyField(entryProp.FindPropertyRelative("fenceScale"), new GUIContent("Fence Scale"));

            bool isNet = typeProp.enumValueIndex == (int)FenceCatalog.FenceType.Net;

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Orientation", EditorStyles.miniBoldLabel);
            EditorGUILayout.PropertyField(entryProp.FindPropertyRelative("forwardAxis"),
                new GUIContent(isNet ? "Panel Forward" : "Section Forward"));
            EditorGUILayout.PropertyField(entryProp.FindPropertyRelative("upAxis"),
                new GUIContent(isNet ? "Panel Up" : "Section Up"));
            if (isNet)
            {
                EditorGUILayout.PropertyField(entryProp.FindPropertyRelative("postForwardAxis"), new GUIContent("Post Forward"));
                EditorGUILayout.PropertyField(entryProp.FindPropertyRelative("postUpAxis"), new GUIContent("Post Up"));

                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("Post", EditorStyles.miniBoldLabel);
                DrawPrefabRow(entryProp.FindPropertyRelative("post"), null, null, null, false, 0f);
                EditorGUILayout.PropertyField(entryProp.FindPropertyRelative("postScale"), new GUIContent("Post Scale"));
                EditorGUILayout.PropertyField(entryProp.FindPropertyRelative("postHeightOffset"), new GUIContent("Post Height Offset (m)"));
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField(isNet ? "Panels" : "Sections", EditorStyles.miniBoldLabel);
            EditorGUILayout.PropertyField(entryProp.FindPropertyRelative("panelHeightOffset"),
                new GUIContent(isNet ? "Panel Height Offset (m)" : "Section Height Offset (m)"));

            var useDefaultProp = entryProp.FindPropertyRelative("useDefaultPieceOnly");
            EditorGUILayout.PropertyField(useDefaultProp, new GUIContent("Use Default Piece Only"));
            bool useDefault = useDefaultProp.boolValue;
            if (useDefault)
                EditorGUILayout.HelpBox(
                    "Weights are IGNORED. Every " + (isNet ? "panel" : "section") + " uses the piece marked " +
                    "'Default' - or the first piece in the list if none is marked.", MessageType.Warning);

            float totalWeight = 0f;
            for (int p = 0; p < piecesProp.arraySize; p++)
            {
                var piece = piecesProp.GetArrayElementAtIndex(p);
                if (piece.FindPropertyRelative("prefab").objectReferenceValue != null)
                    totalWeight += Mathf.Max(0f, piece.FindPropertyRelative("weight").floatValue);
            }

            int removeAt = -1;
            for (int p = 0; p < piecesProp.arraySize; p++)
            {
                var piece = piecesProp.GetArrayElementAtIndex(p);
                EditorGUILayout.BeginHorizontal();
                DrawPrefabRow(piece.FindPropertyRelative("prefab"), piece.FindPropertyRelative("width"),
                    piece.FindPropertyRelative("weight"), piece.FindPropertyRelative("isDefault"), useDefault, totalWeight);
                if (GUILayout.Button("X", GUILayout.Width(22), GUILayout.Height(ThumbnailSize)))
                    removeAt = p;
                EditorGUILayout.EndHorizontal();
            }
            if (removeAt >= 0)
                piecesProp.DeleteArrayElementAtIndex(removeAt);

            if (GUILayout.Button(isNet ? "Add Panel" : "Add Section"))
            {
                piecesProp.arraySize++;
                var added = piecesProp.GetArrayElementAtIndex(piecesProp.arraySize - 1);
                if (added.FindPropertyRelative("width").floatValue <= 0.0001f)
                    added.FindPropertyRelative("width").floatValue = 1f;
                if (added.FindPropertyRelative("weight").floatValue <= 0f)
                    added.FindPropertyRelative("weight").floatValue = 1f;
            }

            if (!isNet)
            {
                EditorGUILayout.Space(6);
                EditorGUILayout.LabelField("Damage Rhythm (segments)", EditorStyles.miniBoldLabel);
                EditorGUILayout.PropertyField(entryProp.FindPropertyRelative("sidePhasePieces"), new GUIContent("Side Phase (sections)"));
                EditorGUILayout.PropertyField(entryProp.FindPropertyRelative("offsetScale"), new GUIContent("Offset Scale"));
                var segmentsProp = entryProp.FindPropertyRelative("segments");
                EditorGUILayout.PropertyField(segmentsProp, new GUIContent($"Segments ({segmentsProp.arraySize})"), true);

                if (GUILayout.Button("Fill Default Segments"))
                {
                    serializedObject.ApplyModifiedProperties();
                    Undo.RecordObject(target, "Fill Default Segments");
                    var catalog = (FenceCatalog)target;
                    catalog.entries[index].segments = FenceCatalog.DefaultSegments();
                    EditorUtility.SetDirty(catalog);
                    serializedObject.Update();
                }
            }

            EditorGUILayout.EndVertical();
        }

        void DuplicateEntry(SerializedProperty entriesProp, int index)
        {
            var source = ((FenceCatalog)target).Get(index);
            string label = source != null ? source.Label : $"Entry {index}";

            entriesProp.InsertArrayElementAtIndex(index);
            entriesProp.MoveArrayElement(index + 1, entriesProp.arraySize - 1);

            var copy = entriesProp.GetArrayElementAtIndex(entriesProp.arraySize - 1);
            copy.FindPropertyRelative("displayName").stringValue = label + " Copy";
            copy.isExpanded = true;
        }

        void DrawPrefabRow(SerializedProperty prefabProp, SerializedProperty widthProp, SerializedProperty weightProp,
            SerializedProperty isDefaultProp, bool weightIgnored, float totalWeight)
        {
            EditorGUILayout.BeginHorizontal();

            var rect = GUILayoutUtility.GetRect(ThumbnailSize, ThumbnailSize, GUILayout.Width(ThumbnailSize), GUILayout.Height(ThumbnailSize));
            var prefab = prefabProp.objectReferenceValue as GameObject;
            Texture2D preview = prefab != null ? AssetPreview.GetAssetPreview(prefab) : null;
            if (preview != null)
                GUI.DrawTexture(rect, preview, ScaleMode.ScaleToFit);
            else
                EditorGUI.DrawRect(rect, new Color(0f, 0f, 0f, 0.15f));

            EditorGUILayout.BeginVertical();
            EditorGUILayout.PropertyField(prefabProp, GUIContent.none);
            if (widthProp != null)
            {
                EditorGUIUtility.labelWidth = 50f;
                EditorGUILayout.PropertyField(widthProp, new GUIContent("Width"));

                EditorGUILayout.BeginHorizontal();
                using (new EditorGUI.DisabledScope(weightIgnored))
                    EditorGUILayout.PropertyField(weightProp, new GUIContent("Weight"));
                if (!weightIgnored && totalWeight > 0f && prefabProp.objectReferenceValue != null)
                {
                    float share = Mathf.Max(0f, weightProp.floatValue) / totalWeight * 100f;
                    GUILayout.Label($"~{share:0}%", EditorStyles.miniLabel, GUILayout.Width(40));
                }
                if (isDefaultProp != null)
                {
                    EditorGUIUtility.labelWidth = 45f;
                    EditorGUILayout.PropertyField(isDefaultProp, new GUIContent("Default"), GUILayout.Width(65));
                }
                EditorGUILayout.EndHorizontal();

                EditorGUIUtility.labelWidth = 0f;
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndHorizontal();
        }
    }
#endif

    [CreateAssetMenu(fileName = "FenceCatalog", menuName = "Jibbers/Fence Catalog")]
    public class FenceCatalog : ScriptableObject
    {
        public enum FenceType
        {
            Rigid = 0,
            Net = 1,
        }

        public enum Side { Left, Right, Random }

        public enum Axis { XPlus, XMinus, YPlus, YMinus, ZPlus, ZMinus }

        [System.Serializable]
        public class Segment
        {
            public string name;
            [Min(0f)] public float weight = 1f;
            [Tooltip("How many sections in a row, min/max.")]
            public Vector2Int count = new Vector2Int(1, 1);
            [Tooltip("Tilt sideways off the line, degrees, min/max. Rolled once for the whole group.")]
            public Vector2 leanDeg = Vector2.zero;
            public Side leanSide = Side.Left;
            [Tooltip("Sideways shift off the line in meters, min/max. Rolled once for the whole group.")]
            public Vector2 lateralOffset = Vector2.zero;
            public Side offsetSide = Side.Right;
            [Tooltip("Applied once at the START of the group, in meters. Positive opens a gap forward, " +
                     "negative steps back so the group overlaps the previous one.")]
            public Vector2 longitudinalOffset = Vector2.zero;
            [Tooltip("Bring the far end of the LAST section back onto the line. The rest of the group " +
                     "stays offset; only the last section angles back in.")]
            public bool returnToSpline = false;

            public Segment() { }
            public Segment(string segmentName, float segmentWeight, int countMin, int countMax, float leanMin, float leanMax, Side leanTowards,
                           float offsetMin, float offsetMax, Side offsetTowards, float gapMin, float gapMax, bool returnToLine)
            {
                name = segmentName; weight = segmentWeight; count = new Vector2Int(countMin, countMax);
                leanDeg = new Vector2(leanMin, leanMax); leanSide = leanTowards;
                lateralOffset = new Vector2(offsetMin, offsetMax); offsetSide = offsetTowards;
                longitudinalOffset = new Vector2(gapMin, gapMax); returnToSpline = returnToLine;
            }
        }

        [System.Serializable]
        public class Piece
        {
            public GameObject prefab;
            [Tooltip("How far along the line to advance after placing this piece. This is NOT the mesh " +
                     "footprint — rigid sections overlap at their joins, so the advance is smaller than " +
                     "the model, and it cannot be read off the bounds.")]
            [Min(0.001f)] public float width = 1f;
            [Tooltip("Relative frequency against the other pieces in the same list. Ignored while the " +
                     "entry's 'Use Default Piece Only' is on.")]
            [Min(0f)] public float weight = 1f;
            [Tooltip("Marks this as the piece to use when the entry ignores weights (see 'Use Default " +
                     "Piece Only' on the entry). If several pieces are marked, the first one wins.")]
            public bool isDefault = false;

            public bool IsValid => prefab != null && width > 0.0001f;
        }

        [System.Serializable]
        public class Entry
        {
            [Tooltip("Shown in the picker. Leave blank to fall back to the first prefab's name.")]
            public string displayName;
            public FenceType type = FenceType.Rigid;
            [Tooltip("One scale for the whole fence kind: every prefab AND every width (the advance " +
                     "between pieces) is multiplied by it, so a larger fence still butts together at the " +
                     "joins. Gaps and sideways offsets are NOT scaled — they stay in real meters.")]
            [Min(0.01f)] public float fenceScale = 1f;
            [Tooltip("Raises (+) or sinks (-) every panel (Net) or section (Rigid), in meters. Like gaps " +
                     "and offsets it stays in real meters and is NOT multiplied by Fence Scale. Posts have " +
                     "their own Post Height Offset.")]
            public float panelHeightOffset = 0f;

            [Tooltip("Rigid: the sections, mixed by weight. Net: the panels that span between posts.")]
            public List<Piece> pieces = new List<Piece>();

            [Tooltip("Skip the weighted random pick entirely and always use the piece marked 'Is Default' " +
                     "above (falls back to the first valid piece if none is marked). Every piece's " +
                     "'weight' field is ignored while this is on.")]
            public bool useDefaultPieceOnly = false;

            [Tooltip("Rigid only. When this list has entries, the fence is laid out as a sequence of " +
                     "these groups instead of one piece at a time. Empty = the plain random layout.")]
            public List<Segment> segments = new List<Segment>();

            [Tooltip("Lean works in PHASES: for this many sections (min/max) only left-leaning groups and " +
                     "straight runs are placed, then the side flips for the next phase. Straights count " +
                     "toward the phase but never break it. Without phases every group picks its side " +
                     "independently and the fence flickers left-right.")]
            public Vector2Int sidePhasePieces = new Vector2Int(10, 20);
            [Tooltip("Multiplies every segment's sideways offset. Quicker than editing each segment when " +
                     "the offsets as a whole read too small or too large.")]
            [Min(0f)] public float offsetScale = 1f;

            [Header("Orientation")]
            [Tooltip("Which local axis of the SECTION / PANEL prefab points along the line.")]
            public Axis forwardAxis = Axis.YMinus;
            [Tooltip("Which local axis of the SECTION / PANEL prefab points up.")]
            public Axis upAxis = Axis.YPlus;
            [Tooltip("Forward axis of the POST prefab. Separate from the panel's because posts are often " +
                     "modelled on different axes, or carry a compensating rotation inside the prefab.")]
            public Axis postForwardAxis = Axis.ZPlus;
            [Tooltip("Up axis of the POST prefab.")]
            public Axis postUpAxis = Axis.YPlus;

            [Header("Net only")]
            [Tooltip("The post that opens the run, repeats between every panel, and closes it. Never " +
                     "randomised — one post model per fence kind. It sits at the joins and advances " +
                     "nothing; only the panels carry a width.")]
            public GameObject post;
            [Tooltip("Uniform scale applied to the post, on top of whatever scale the prefab already has.")]
            [Min(0.01f)] public float postScale = 1f;
            [Tooltip("Raises (+) or sinks (-) every post, in meters. Like gaps and offsets it stays in " +
                     "real meters and is NOT multiplied by Fence Scale.")]
            public float postHeightOffset = 0f;

            public GameObject Thumbnail
            {
                get
                {
                    if (useDefaultPieceOnly)
                    {
                        var defaultPiece = DefaultPiece();
                        if (defaultPiece != null) return defaultPiece.prefab;
                    }
                    foreach (var piece in pieces)
                        if (piece != null && piece.prefab != null) return piece.prefab;
                    return type == FenceType.Net ? post : null;
                }
            }

            public string Label
            {
                get
                {
                    if (!string.IsNullOrEmpty(displayName)) return displayName;
                    var thumbnail = Thumbnail;
                    return thumbnail != null ? thumbnail.name : "(empty)";
                }
            }

            public bool IsUsable => TotalWeight() > 0f && (type != FenceType.Net || post != null);

            public string Problem
            {
                get
                {
                    if (TotalWeight() <= 0f) return "no pieces with a prefab and a weight above zero";
                    if (type == FenceType.Net && post == null) return "Net type with no post assigned";
                    return null;
                }
            }

            public Piece DefaultPiece()
            {
                if (pieces == null) return null;
                foreach (var piece in pieces)
                    if (piece != null && piece.isDefault && piece.IsValid) return piece;
                foreach (var piece in pieces)
                    if (piece != null && piece.IsValid) return piece;
                return null;
            }

            public float SegmentWeight()
            {
                float total = 0f;
                if (segments != null)
                    foreach (var segment in segments) if (segment != null) total += Mathf.Max(0f, segment.weight);
                return total;
            }

            public float TotalWeight()
            {
                float total = 0f;
                foreach (var piece in pieces)
                    if (piece != null && piece.IsValid) total += Mathf.Max(0f, piece.weight);
                return total;
            }
        }

        public List<Entry> entries = new List<Entry>();

        public Entry Get(int index) => (index >= 0 && index < entries.Count) ? entries[index] : null;

        public static Vector3 AxisToVector(Axis axis)
        {
            switch (axis)
            {
                case Axis.XPlus: return Vector3.right;
                case Axis.XMinus: return Vector3.left;
                case Axis.YPlus: return Vector3.up;
                case Axis.YMinus: return Vector3.down;
                case Axis.ZPlus: return Vector3.forward;
                default: return Vector3.back;
            }
        }

        public static List<Segment> DefaultSegments() => new List<Segment>
        {
            new Segment("Straight",                               7f,   3, 6,   0,  0, Side.Left,   0,    0,    Side.Right,  0,    0,    false),
            new Segment("Lean L 10-17",                           1f,   1, 1,  10, 17, Side.Left,   0,    0,    Side.Right,  0,    0,    false),
            new Segment("Lean L 26",                              0.5f, 1, 1,  26, 26, Side.Left,   0,    0,    Side.Right,  0,    0,    false),
            new Segment("Lean R 17",                              0.5f, 1, 1,  17, 17, Side.Right,  0,    0,    Side.Right,  0,    0,    false),
            new Segment("Gap 25-50cm, Lean L 10-17",              2f,   1, 1,  10, 17, Side.Left,   0,    0,    Side.Right,  0.25f,0.5f, false),
            new Segment("Gap 0.5-1m, Straight x4",                2f,   4, 4,   0,  0, Side.Left,   0,    0,    Side.Right,  0.5f, 1f,   false),
            new Segment("Gap 25-50cm, Lean R 5 x2",               2f,   2, 2,   5,  5, Side.Right,  0,    0,    Side.Right,  0.25f,0.5f, false),
            new Segment("Gap 25-50cm, Lean L 10-17",              2f,   1, 1,  10, 17, Side.Left,   0,    0,    Side.Right,  0.25f,0.5f, false),
            new Segment("R 60cm, back 1m, Lean L 20-26 x3",       1f,   2, 3,  20, 26, Side.Left,   0.6f, 0.6f, Side.Right, -1f,  -1f,   true),
            new Segment("R 40cm, Lean L 17-21 x2",                1f,   2, 2,  17, 21, Side.Left,   0.4f, 0.4f, Side.Right,  0,    0,    true),
            new Segment("R 40cm, back 50cm, Lean R 15-20",        1f,   2, 3,  15, 20, Side.Right,  0.4f, 0.4f, Side.Right, -0.5f,-0.5f, true),
            new Segment("R 25cm, back 30-50cm, Lean R 15-20",     1f,   2, 3,  15, 20, Side.Right,  0.25f,0.25f,Side.Right, -0.5f,-0.3f, true),
            new Segment("L 40cm, Straight, no return",            0.5f, 1, 1,   0,  0, Side.Left,   0.4f, 0.4f, Side.Left,   0,    0,    false),
        };
    }
}
