using System;
using UnityEngine;

namespace Jibbers.MapTools
{

#if UNITY_EDITOR
    using UnityEditor;

    [CustomPropertyDrawer(typeof(TerrainMeshInsert))]
    public class TerrainMeshInsertDrawer : TerrainInsertDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (!BeginInsertGUI(position, property, label)) return;

            DrawNameRow(property);

            EditorGUI.PropertyField(Row(10), property.FindPropertyRelative("mesh"), new GUIContent("mesh"));

            var centerXProp = property.FindPropertyRelative("centerX");
            var centerYProp = property.FindPropertyRelative("centerY");

            DrawCoordinatePicker("Center", centerXProp, centerYProp);

            EditorGUI.PropertyField(Row(10), property.FindPropertyRelative("rotation"),
                new GUIContent("rotation"));

            DrawScaleRow(property);

            DrawFineOffsetRow(property);

            DrawPivotRows(property);

            DrawHeightOverride(property.FindPropertyRelative("heightOffset"),
                "heightOffset", centerXProp, centerYProp);

            EditorGUI.Slider(Row(), property.FindPropertyRelative("blendFalloff"),
                0f, 1f, "blendFalloff");

            EditorGUI.PropertyField(Row(), property.FindPropertyRelative("onlyAboveTerrain"), onlyAboveLabel);

            EditorGUI.PropertyField(Row(), property.FindPropertyRelative("bakeResolution"),
                new GUIContent("bakeResolution"));

            DrawApplyButton(
                editor != null && editor.terrain != null
                    && listIdx >= 0
                    && editor.meshInserts != null && listIdx < editor.meshInserts.Count
                    && editor.meshInserts[listIdx].mesh != null,
                () => editor.BuildMesh(editor.meshInserts[listIdx]));

            EditorGUI.EndProperty();
        }

        static readonly GUIContent[] xyzLabels = { new GUIContent("X"), new GUIContent("Y"), new GUIContent("Z") };
        static readonly GUIContent separateLabel = new GUIContent("XYZ",
            "Separate XYZ: scale along the mesh's own axes (before rotation), like Transform scale. " +
            "Off: one uniform scale.");

        void DrawScaleRow(SerializedProperty property)
        {
            var scaleProp = property.FindPropertyRelative("scale");
            var sepProp = property.FindPropertyRelative("separateScale");
            var xyzProp = property.FindPropertyRelative("scaleXYZ");

            Rect row = Row();
            const float toggleW = 46f;
            var fieldRect = new Rect(row.x, row.y, row.width - toggleW - 4f, row.height);
            var toggleRect = new Rect(row.xMax - toggleW, row.y, toggleW, row.height);

            if (sepProp.boolValue)
            {
                Vector3 v = xyzProp.vector3Value;
                float[] values = { v.x, v.y, v.z };
                EditorGUI.BeginChangeCheck();
                EditorGUI.MultiFloatField(fieldRect, new GUIContent("scale"), xyzLabels, values);
                if (EditorGUI.EndChangeCheck())
                {
                    xyzProp.vector3Value = new Vector3(
                        Mathf.Clamp(values[0], TerrainMeshInsert.MinScale, TerrainMeshInsert.MaxScale),
                        Mathf.Clamp(values[1], TerrainMeshInsert.MinScale, TerrainMeshInsert.MaxScale),
                        Mathf.Clamp(values[2], TerrainMeshInsert.MinScale, TerrainMeshInsert.MaxScale));
                }
            }
            else
            {
                EditorGUI.Slider(fieldRect, scaleProp, TerrainMeshInsert.MinScale, TerrainMeshInsert.MaxScale, "scale");
            }

            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            EditorGUI.BeginChangeCheck();
            bool separate = EditorGUI.ToggleLeft(toggleRect, separateLabel, sepProp.boolValue);
            if (EditorGUI.EndChangeCheck())
            {
                Vector3 cur = xyzProp.vector3Value;
                if (separate && (cur == Vector3.one || cur == Vector3.zero))
                    xyzProp.vector3Value = Vector3.one * scaleProp.floatValue;
                sepProp.boolValue = separate;
            }
            EditorGUI.indentLevel = indent;
        }

        static readonly GUIContent pivotLabel = new GUIContent("pivot",
            "Which point of the mesh sits on Center at heightOffset, and what the scene handle moves.\n" +
            "Mesh Origin: the pivot from the modelling app.\n" +
            "Bounds Center: middle of the box around the rotated mesh.\n" +
            "Bottom Center: middle of the bottom of that box (Auto height = mesh stands on the ground).\n" +
            "Custom: a point in the mesh's own units.");
        static readonly GUIContent customPivotLabel = new GUIContent("pivot point",
            "Custom pivot in the mesh's own units, before scale and rotation.");

        static readonly GUIContent[] xzLabels = { new GUIContent("X"), new GUIContent("Z") };
        static readonly GUIContent fineOffsetLabel = new GUIContent("fine offset (m)",
            "Extra shift of the pivot from the Center pixel, in metres along world X / Z. " +
            "Center moves in whole heightmap pixels; this places the mesh anywhere in between. " +
            "The scene handle sets it automatically.");
        static readonly GUIContent onlyAboveLabel = new GUIContent("only above terrain",
            "On: the mesh only raises the terrain. Where the mesh is lower than the existing ground, the ground is kept.");

        void DrawFineOffsetRow(SerializedProperty property)
        {
            var offProp = property.FindPropertyRelative("fineOffset");
            Vector2 v = offProp.vector2Value;
            float[] values = { v.x, v.y };
            EditorGUI.BeginChangeCheck();
            EditorGUI.MultiFloatField(Row(), fineOffsetLabel, xzLabels, values);
            if (EditorGUI.EndChangeCheck())
                offProp.vector2Value = new Vector2(values[0], values[1]);
        }

        void DrawPivotRows(SerializedProperty property)
        {
            var pivotProp = property.FindPropertyRelative("pivot");
            EditorGUI.PropertyField(Row(), pivotProp, pivotLabel);

            if (pivotProp.enumValueIndex != (int)MeshInsertPivot.Custom) return;
            var customProp = property.FindPropertyRelative("customPivot");
            Vector3 v = customProp.vector3Value;
            float[] values = { v.x, v.y, v.z };
            EditorGUI.BeginChangeCheck();
            EditorGUI.MultiFloatField(Row(), customPivotLabel, xyzLabels, values);
            if (EditorGUI.EndChangeCheck())
                customProp.vector3Value = new Vector3(values[0], values[1], values[2]);
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float line = EditorGUIUtility.singleLineHeight;
            if (!property.isExpanded) return line;
            var pivotProp = property.FindPropertyRelative("pivot");
            int rows = 15;
            if (pivotProp != null && pivotProp.enumValueIndex == (int)MeshInsertPivot.Custom) rows++;
            return line + (rows * (line + Spacing)) + 50f;
        }
    }
#endif

    [Serializable]
    public class TerrainMeshInsert : TerrainInsert
    {
        public TerrainMeshInsert() { name = "New Mesh"; }

        public Mesh mesh;

        public int centerX;
        public int centerY;

        public Vector3 rotation = Vector3.zero;
        public float scale = 1f;
        public bool separateScale = false;
        public Vector3 scaleXYZ = Vector3.one;
        public float heightOffset = -1f;
        public float blendFalloff = 0.1f;

        public Vector2 fineOffset = Vector2.zero;

        public bool onlyAboveTerrain = false;

        public Vector3 LocalScale
        {
            get
            {
                if (!separateScale) return Vector3.one * scale;
                return new Vector3(
                    Mathf.Max(Mathf.Abs(scaleXYZ.x), MinScale),
                    Mathf.Max(Mathf.Abs(scaleXYZ.y), MinScale),
                    Mathf.Max(Mathf.Abs(scaleXYZ.z), MinScale));
            }
        }

        public const float MinScale = 0.01f;
        public const float MaxScale = 10000f;

        public MeshInsertPivot pivot = MeshInsertPivot.MeshOrigin;
        public Vector3 customPivot = Vector3.zero;

        public Vector3 PivotOffset(Quaternion rot)
        {
            if (mesh == null || pivot == MeshInsertPivot.MeshOrigin) return Vector3.zero;
            Vector3 s = LocalScale;
            if (pivot == MeshInsertPivot.Custom) return rot * Vector3.Scale(customPivot, s);

            Bounds b = mesh.bounds;
            var box = new Bounds(rot * Vector3.Scale(b.center, s), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = b.center + Vector3.Scale(b.extents,
                    new Vector3((i & 1) != 0 ? 1f : -1f, (i & 2) != 0 ? 1f : -1f, (i & 4) != 0 ? 1f : -1f));
                box.Encapsulate(rot * Vector3.Scale(corner, s));
            }
            return pivot == MeshInsertPivot.BoundsCenter
                ? box.center
                : new Vector3(box.center.x, box.min.y, box.center.z);
        }

        public Vector3 MeshOriginFromPivot(Vector3 pivotWorld, Quaternion rot) => pivotWorld - PivotOffset(rot);
    }

    public enum MeshInsertPivot
    {
        MeshOrigin,
        BoundsCenter,
        BottomCenter,
        Custom,
    }

}