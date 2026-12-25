using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Jibbers.MapTools
{

#if UNITY_EDITOR
    using UnityEditor;
    using UnityEditorInternal;
    using UnityEditor.ShortcutManagement;

    [CustomEditor(typeof(BetterTerrainEditor))]
    public class BetterTerrainEditorEditor : Editor
    {
        int mirrorMode;
        BetterTerrainEditor editor;

        ReorderableList curveList;
        ReorderableList circleList;
        ReorderableList meshList;
        ReorderableList copyList;
        ReorderableList paintList;

        public static SerializedProperty pickTargetXProp;
        public static SerializedProperty pickTargetYProp;
        public static BetterTerrainEditor pickEditor;
        public static string pickLabel;

        static bool painting;
        static int paintMode;

        static float _snowBrushSize = 10f;
        static float _snowOpacity = 1f;
        static float _snowHardness = 1f;
        static float _markBrushSize = 2f;
        static float _markOpacity = 0.3f;
        static float _markHardness = 0.1f;
        static float _powderBrushSize = 10f;
        static float _powderOpacity = 1f;
        static float _powderHardness = 1f;
        static float _powderPaintDepth = 1f;
        static int _paintMarkingIdx;
        static float _flowBrushSize = 30f;
        static float _flowOpacity = 0.5f;
        static float _flowHardness = 0.5f;
        static bool _flowUseDragDirection = true;
        static float _flowFixedAngle;
        static int _flowSmoothing = 6;
        static bool _brushLagEnabled;
        static float _brushLag = 5f;
        static bool _smoothBrush;
        static int _paintViewChoice;

#if JIBBERS_MAPTOOLS_INTERNAL
        static Material pisteTemplate;
        const string PisteTemplatePrefKey = "Jibbers.BTE.PisteTemplateGUID";
#endif
        static bool _lockDirection;
        static float _lockAngle;
        static bool _stripeBrush;
        static float _stripeAngle;
        static int _stripeCount = 3;
        static float _stripeSpacing = 20f;
        static bool _passFollowStroke;
        static float _passSmoothRadii = 1.5f;
        static bool _paintPrefsLoaded;

        const string CurveLockPrefPrefix = "Jibbers.BTE.CurveLock.";
        static bool _curveLockPrefsLoaded, _curveLockLength, _curveLockHeight, _curveAnchorEnd, _curveLockRepeats;

        static void EnsureCurveLockPrefs()
        {
            if (_curveLockPrefsLoaded) return;
            _curveLockPrefsLoaded = true;
            _curveLockLength = EditorPrefs.GetBool(CurveLockPrefPrefix + "Length", false);
            _curveLockHeight = EditorPrefs.GetBool(CurveLockPrefPrefix + "Height", false);
            _curveAnchorEnd = EditorPrefs.GetBool(CurveLockPrefPrefix + "AnchorEnd", false);
            _curveLockRepeats = EditorPrefs.GetBool(CurveLockPrefPrefix + "Repeats", false);
        }
        static bool CurveLockRepeats
        {
            get { EnsureCurveLockPrefs(); return _curveLockRepeats; }
            set { _curveLockRepeats = value; EditorPrefs.SetBool(CurveLockPrefPrefix + "Repeats", value); }
        }
        static bool CurveLockLength
        {
            get { EnsureCurveLockPrefs(); return _curveLockLength; }
            set { _curveLockLength = value; EditorPrefs.SetBool(CurveLockPrefPrefix + "Length", value); }
        }
        static bool CurveLockHeight
        {
            get { EnsureCurveLockPrefs(); return _curveLockHeight; }
            set { _curveLockHeight = value; EditorPrefs.SetBool(CurveLockPrefPrefix + "Height", value); }
        }
        static bool CurveAnchorEnd
        {
            get { EnsureCurveLockPrefs(); return _curveAnchorEnd; }
            set { _curveAnchorEnd = value; EditorPrefs.SetBool(CurveLockPrefPrefix + "AnchorEnd", value); }
        }

        static Vector3 lockAnchorWorld;
        static bool hasLockAnchor;

        static Vector3 lazyBrushWorld;
        static bool lazyStrokeActive;

        const string PaintPrefPrefix = "BetterTerrainEditor.Paint.";

        static void EnsurePaintPrefsLoaded()
        {
            if (_paintPrefsLoaded) return;
            _paintPrefsLoaded = true;
            _snowBrushSize = EditorPrefs.GetFloat(PaintPrefPrefix + "SnowBrush", 10f);
            _snowOpacity = EditorPrefs.GetFloat(PaintPrefPrefix + "SnowOpacity", 1f);
            _snowHardness = EditorPrefs.GetFloat(PaintPrefPrefix + "SnowHardness", 1f);
            _markBrushSize = EditorPrefs.GetFloat(PaintPrefPrefix + "MarkBrush", 2f);
            _markOpacity = EditorPrefs.GetFloat(PaintPrefPrefix + "MarkOpacity", 0.3f);
            _markHardness = EditorPrefs.GetFloat(PaintPrefPrefix + "MarkHardness", 0.1f);
            _powderBrushSize = EditorPrefs.GetFloat(PaintPrefPrefix + "PowderBrush", 10f);
            _powderOpacity = EditorPrefs.GetFloat(PaintPrefPrefix + "PowderOpacity", 1f);
            _powderHardness = EditorPrefs.GetFloat(PaintPrefPrefix + "PowderHardness", 1f);
            _powderPaintDepth = EditorPrefs.GetFloat(PaintPrefPrefix + "PowderDepth", 1f);
            _flowBrushSize = EditorPrefs.GetFloat(PaintPrefPrefix + "FlowBrush", 30f);
            _flowOpacity = EditorPrefs.GetFloat(PaintPrefPrefix + "FlowOpacity", 0.5f);
            _flowHardness = EditorPrefs.GetFloat(PaintPrefPrefix + "FlowHardness", 0.5f);
            _flowUseDragDirection = EditorPrefs.GetBool(PaintPrefPrefix + "FlowDragDir", true);
            _flowFixedAngle = EditorPrefs.GetFloat(PaintPrefPrefix + "FlowFixedAngle", 0f);
            if (_flowFixedAngle > 180f) _flowFixedAngle -= 360f;
            _flowSmoothing = EditorPrefs.GetInt(PaintPrefPrefix + "FlowSmoothing", 6);
            _brushLagEnabled = EditorPrefs.GetBool(PaintPrefPrefix + "BrushLagOn", false);
            _brushLag = EditorPrefs.GetFloat(PaintPrefPrefix + "BrushLag", 5f);
            _smoothBrush = EditorPrefs.GetBool(PaintPrefPrefix + "SmoothBrush", false);
            _paintViewChoice = EditorPrefs.GetInt(PaintPrefPrefix + "PaintView", 0);
            _paintMarkingIdx = EditorPrefs.GetInt(PaintPrefPrefix + "MarkingIdx", 0);
            _lockDirection = EditorPrefs.GetBool(PaintPrefPrefix + "LockDirection", false);
            _lockAngle = EditorPrefs.GetFloat(PaintPrefPrefix + "LockAngle", 0f);
            _stripeBrush = EditorPrefs.GetBool(PaintPrefPrefix + "StripeBrush", false);
            _stripeAngle = EditorPrefs.GetFloat(PaintPrefPrefix + "StripeAngle", 0f);
            _stripeCount = EditorPrefs.GetInt(PaintPrefPrefix + "StripeCount", 3);
            _stripeSpacing = EditorPrefs.GetFloat(PaintPrefPrefix + "StripeSpacing", 20f);
            _passFollowStroke = EditorPrefs.GetBool(PaintPrefPrefix + "PassFollowStroke", false);
            _passSmoothRadii = EditorPrefs.GetFloat(PaintPrefPrefix + "PassSmoothRadii", 1.5f);
        }

        static void SavePaintPrefs()
        {
            EditorPrefs.SetFloat(PaintPrefPrefix + "SnowBrush", _snowBrushSize);
            EditorPrefs.SetFloat(PaintPrefPrefix + "SnowOpacity", _snowOpacity);
            EditorPrefs.SetFloat(PaintPrefPrefix + "SnowHardness", _snowHardness);
            EditorPrefs.SetFloat(PaintPrefPrefix + "MarkBrush", _markBrushSize);
            EditorPrefs.SetFloat(PaintPrefPrefix + "MarkOpacity", _markOpacity);
            EditorPrefs.SetFloat(PaintPrefPrefix + "MarkHardness", _markHardness);
            EditorPrefs.SetFloat(PaintPrefPrefix + "PowderBrush", _powderBrushSize);
            EditorPrefs.SetFloat(PaintPrefPrefix + "PowderOpacity", _powderOpacity);
            EditorPrefs.SetFloat(PaintPrefPrefix + "PowderHardness", _powderHardness);
            EditorPrefs.SetFloat(PaintPrefPrefix + "PowderDepth", _powderPaintDepth);
            EditorPrefs.SetFloat(PaintPrefPrefix + "FlowBrush", _flowBrushSize);
            EditorPrefs.SetFloat(PaintPrefPrefix + "FlowOpacity", _flowOpacity);
            EditorPrefs.SetFloat(PaintPrefPrefix + "FlowHardness", _flowHardness);
            EditorPrefs.SetBool(PaintPrefPrefix + "FlowDragDir", _flowUseDragDirection);
            EditorPrefs.SetFloat(PaintPrefPrefix + "FlowFixedAngle", _flowFixedAngle);
            EditorPrefs.SetInt(PaintPrefPrefix + "FlowSmoothing", _flowSmoothing);
            EditorPrefs.SetBool(PaintPrefPrefix + "BrushLagOn", _brushLagEnabled);
            EditorPrefs.SetFloat(PaintPrefPrefix + "BrushLag", _brushLag);
            EditorPrefs.SetBool(PaintPrefPrefix + "SmoothBrush", _smoothBrush);
            EditorPrefs.SetInt(PaintPrefPrefix + "PaintView", _paintViewChoice);
            EditorPrefs.SetInt(PaintPrefPrefix + "MarkingIdx", _paintMarkingIdx);
            EditorPrefs.SetBool(PaintPrefPrefix + "LockDirection", _lockDirection);
            EditorPrefs.SetFloat(PaintPrefPrefix + "LockAngle", _lockAngle);
            EditorPrefs.SetBool(PaintPrefPrefix + "StripeBrush", _stripeBrush);
            EditorPrefs.SetFloat(PaintPrefPrefix + "StripeAngle", _stripeAngle);
            EditorPrefs.SetInt(PaintPrefPrefix + "StripeCount", _stripeCount);
            EditorPrefs.SetFloat(PaintPrefPrefix + "StripeSpacing", _stripeSpacing);
            EditorPrefs.SetBool(PaintPrefPrefix + "PassFollowStroke", _passFollowStroke);
            EditorPrefs.SetFloat(PaintPrefPrefix + "PassSmoothRadii", _passSmoothRadii);
        }

        static float paintBrushSize
        {
            get { EnsurePaintPrefsLoaded(); return paintMode == 0 ? _snowBrushSize : paintMode == 2 ? _powderBrushSize : paintMode == 3 ? _flowBrushSize : _markBrushSize; }
            set { if (paintMode == 0) _snowBrushSize = value; else if (paintMode == 2) _powderBrushSize = value; else if (paintMode == 3) _flowBrushSize = value; else _markBrushSize = value; SavePaintPrefs(); }
        }
        static float paintOpacity
        {
            get { EnsurePaintPrefsLoaded(); return paintMode == 0 ? _snowOpacity : paintMode == 2 ? _powderOpacity : paintMode == 3 ? _flowOpacity : _markOpacity; }
            set { if (paintMode == 0) _snowOpacity = value; else if (paintMode == 2) _powderOpacity = value; else if (paintMode == 3) _flowOpacity = value; else _markOpacity = value; SavePaintPrefs(); }
        }
        static float paintHardness
        {
            get { EnsurePaintPrefsLoaded(); return paintMode == 0 ? _snowHardness : paintMode == 2 ? _powderHardness : paintMode == 3 ? _flowHardness : _markHardness; }
            set { if (paintMode == 0) _snowHardness = value; else if (paintMode == 2) _powderHardness = value; else if (paintMode == 3) _flowHardness = value; else _markHardness = value; SavePaintPrefs(); }
        }

        static bool smoothBrush
        {
            get { EnsurePaintPrefsLoaded(); return _smoothBrush; }
            set { _smoothBrush = value; SavePaintPrefs(); }
        }

        static int paintViewChoice
        {
            get { EnsurePaintPrefsLoaded(); return _paintViewChoice; }
            set { _paintViewChoice = value; SavePaintPrefs(); }
        }

        static readonly string[] paintViewNames = { "Auto (Match Paint Mode)", "Off", "Snow", "Markings", "Powder", "Flow" };

        static float PaintViewTargetValue()
        {
            if (paintViewChoice == 1) return 0f;
            if (paintViewChoice >= 2) return paintViewChoice - 1;
            return paintMode == 0 ? 1f : paintMode == 1 ? 2f : paintMode == 2 ? 3f : 4f;
        }

        static void SetPaintView(float value)
        {
            var mat = paintEditor != null && paintEditor.terrain != null ? paintEditor.terrain.materialTemplate : null;
            if (mat != null && mat.HasProperty("_PaintView") && Mathf.Abs(mat.GetFloat("_PaintView") - value) > 0.01f)
                mat.SetFloat("_PaintView", value);
        }
        static float powderPaintDepth
        {
            get { EnsurePaintPrefsLoaded(); return _powderPaintDepth; }
            set { _powderPaintDepth = value; SavePaintPrefs(); }
        }
        static int paintMarkingIdx
        {
            get { EnsurePaintPrefsLoaded(); return _paintMarkingIdx; }
            set { _paintMarkingIdx = value; SavePaintPrefs(); }
        }
        static bool flowUseDragDirection
        {
            get { EnsurePaintPrefsLoaded(); return _flowUseDragDirection; }
            set { _flowUseDragDirection = value; SavePaintPrefs(); }
        }
        static float flowFixedAngle
        {
            get { EnsurePaintPrefsLoaded(); return _flowFixedAngle; }
            set { _flowFixedAngle = value; SavePaintPrefs(); }
        }
        static int flowSmoothing
        {
            get { EnsurePaintPrefsLoaded(); return _flowSmoothing; }
            set { _flowSmoothing = value; SavePaintPrefs(); }
        }
        static bool lockDirection
        {
            get { EnsurePaintPrefsLoaded(); return _lockDirection; }
            set { _lockDirection = value; SavePaintPrefs(); }
        }
        static float lockAngle
        {
            get { EnsurePaintPrefsLoaded(); return _lockAngle; }
            set { _lockAngle = value; SavePaintPrefs(); }
        }
        static bool stripeBrush
        {
            get { EnsurePaintPrefsLoaded(); return _stripeBrush; }
            set { _stripeBrush = value; SavePaintPrefs(); }
        }
        static float stripeAngle
        {
            get { EnsurePaintPrefsLoaded(); return _stripeAngle; }
            set { _stripeAngle = value; SavePaintPrefs(); }
        }
        static int stripeCount
        {
            get { EnsurePaintPrefsLoaded(); return _stripeCount; }
            set { _stripeCount = value; SavePaintPrefs(); }
        }
        static float stripeSpacing
        {
            get { EnsurePaintPrefsLoaded(); return _stripeSpacing; }
            set { _stripeSpacing = value; SavePaintPrefs(); }
        }
        static bool passFollowStroke
        {
            get { EnsurePaintPrefsLoaded(); return _passFollowStroke; }
            set { _passFollowStroke = value; SavePaintPrefs(); }
        }
        static bool brushLagEnabled
        {
            get { EnsurePaintPrefsLoaded(); return _brushLagEnabled; }
            set { _brushLagEnabled = value; SavePaintPrefs(); }
        }
        static float brushLag
        {
            get { EnsurePaintPrefsLoaded(); return _brushLag; }
            set { _brushLag = value; SavePaintPrefs(); }
        }
        static float ActiveBrushLag => brushLagEnabled ? brushLag : 0f;

        static float passSmoothRadii
        {
            get { EnsurePaintPrefsLoaded(); return _passSmoothRadii; }
            set { _passSmoothRadii = value; SavePaintPrefs(); }
        }
        static float EffectiveLag()
        {
            float lag = ActiveBrushLag;
            if (FlowPassModeActive && passSmoothRadii > 0.001f && paintTexture != null)
                lag = Mathf.Max(lag, passSmoothRadii * PassRadiusWorld());
            return lag;
        }

        static readonly string[] paintModeNames = { "Snow", "Markings", "Powder" };
        static readonly string[] paintModeNamesWithFlow = { "Snow", "Markings", "Powder", "Flow" };
        static readonly string[] markingColorNames = { "Red", "Orange", "Gold", "Yellow", "Yellow-Green", "Lime", "Light Green", "Green", "Teal", "Cyan", "Light Blue", "Blue", "Dark Blue", "Purple", "Pink", "Magenta" };
        static readonly float[] markingColorValues = { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f, 0.30f, 0.35f, 0.40f, 0.45f, 0.50f, 0.55f, 0.60f, 0.65f, 0.70f, 0.75f, 0.80f };
        static Texture2D paintTexture;
        static Texture2D paintTexture2;
        static float[] flowPainted;
        static Vector2 lastFlowDir = new Vector2(0f, 1f);
        static Texture2D _powderCheckedTex;
        static bool _powderCheckedHasPowder;
        static BetterTerrainEditor paintEditor;
        static float lastPaintU, lastPaintV;
        static bool hasLastPaint;

        const double FlowPassPeriod = 24.0;
        const int FlowPassTSteps = 16384;
        const int FlowPassSSteps = 1024;
        static bool passActive;
        static int passSign;
        static double passSeedT, passSeedS;
        static bool passErase;
        static readonly List<Vector2> passPoints = new List<Vector2>();
        static readonly List<double> passArcs = new List<double>();
        static readonly System.Random passRandom = new System.Random();
        static Texture2D _flowLegacyCheckedTex;
        static bool _flowLegacyResult;

        const float StrokeDirMinPixels = 8f;
        const float FlowDirMinRadius = 0.5f;
        const float FlowHalfTurnZone = 160f;
        static Vector2 flowDirAnchor;
        static Vector2 flowDirAnchorMouse;
        static bool flowDirKnown;
        static int flowTurnSign;

        const float PassSignChordRadii = 1f;
        const float PassFoldDeadZone = 0.26f;
        static int passPaintedSegs;
        static Vector2 passLastMouse;
        static Vector2 lastPassStoredDir;
        static bool hasLastPassDir;

        static bool flowReverseHeld;

        [ClutchShortcut("Better Terrain Editor/Paint Flow Reversed (hold)", typeof(SceneView), KeyCode.C)]
        static void FlowReverseClutch(ShortcutArguments args)
        {
            flowReverseHeld = args.stage == ShortcutStage.Begin;
            if (painting) SceneView.RepaintAll();
        }

        void OnEnable()
        {
            SceneView.beforeSceneGui -= HandleEscape;
            SceneView.beforeSceneGui += HandleEscape;
            SceneView.duringSceneGui -= OnSceneGUI;
            SceneView.duringSceneGui += OnSceneGUI;
            Undo.undoRedoPerformed -= OnUndoRedo;
            Undo.undoRedoPerformed += OnUndoRedo;
            SceneView.duringSceneGui -= OnMeshPivotSceneGUI;
            SceneView.duringSceneGui += OnMeshPivotSceneGUI;
            SetupLists();
        }

        void OnMeshPivotSceneGUI(SceneView sceneView)
        {
            if (painting || pickTargetXProp != null || meshList == null) return;
            var bte = target as BetterTerrainEditor;
            if (bte == null || bte.terrain == null || bte.resX <= 1 || bte.meshInserts == null) return;
            int i = meshList.index;
            if (i < 0 || i >= bte.meshInserts.Count) return;
            var ins = bte.meshInserts[i];
            if (ins == null || ins.mesh == null) return;

            Vector3 pivot = bte.MeshInsertPivotWorld(ins);
            Quaternion handleRot = Tools.pivotRotation == PivotRotation.Local
                ? BetterTerrainEditor.MeshInsertRotation(ins.rotation)
                : Quaternion.identity;

            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.PositionHandle(pivot, handleRot);
            if (!EditorGUI.EndChangeCheck()) return;

            Undo.RecordObject(bte, "Move Mesh Insert");
            var c = bte.WorldToHeightmapCoord(moved);
            ins.centerX = c.x;
            ins.centerY = c.y;
            Vector3 pixelWorld = bte.HeightmapPixelWorldXZ(c.x, c.y);
            ins.fineOffset = new Vector2(moved.x - pixelWorld.x, moved.z - pixelWorld.z);
            if (Mathf.Abs(moved.y - pivot.y) > 1e-4f)
                ins.heightOffset = Mathf.Max(0f, moved.y - bte.terrain.transform.position.y);
            EditorUtility.SetDirty(bte);
            Repaint();
        }

        void SetupLists()
        {
            curveList = MakeList("curveInserts", "Curve Inserts", () => new TerrainCurveInsert());
            curveList.onReorderCallback = _ => curveSnapshot = null;
            circleList = MakeList("circleInserts", "Circle Inserts", () => new TerrainCircleInsert());
            meshList = MakeList("meshInserts", "Mesh Inserts", () => new TerrainMeshInsert());
            copyList = MakeList("copyInserts", "Copy Inserts", () => new TerrainCopyInsert());
            paintList = MakeList("paintInserts", "Paint Inserts", () => new TerrainPaintInsert());
        }

        ReorderableList MakeList(string propName, string header, System.Func<object> createDefaults)
        {
            var list = new ReorderableList(serializedObject, serializedObject.FindProperty(propName),
                draggable: true, displayHeader: true, displayAddButton: true, displayRemoveButton: true);

            list.drawHeaderCallback = rect => EditorGUI.LabelField(rect, header);

            list.drawElementCallback = (rect, index, isActive, isFocused) =>
                EditorGUI.PropertyField(rect,
                    list.serializedProperty.GetArrayElementAtIndex(index), GUIContent.none, true);

            list.elementHeightCallback = index =>
                EditorGUI.GetPropertyHeight(list.serializedProperty.GetArrayElementAtIndex(index), true);

            list.onAddCallback = l =>
            {
                int newIdx = l.serializedProperty.arraySize;
                l.serializedProperty.arraySize++;
                l.index = newIdx;
                ApplyDefaults(l.serializedProperty.GetArrayElementAtIndex(newIdx), createDefaults());
            };

            return list;
        }

        static void ApplyDefaults(SerializedProperty prop, object instance)
        {
            foreach (var field in instance.GetType().GetFields(
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            {
                var sp = prop.FindPropertyRelative(field.Name);
                if (sp == null) continue;
                var val = field.GetValue(instance);
                if (val == null) continue;
                switch (sp.propertyType)
                {
                    case SerializedPropertyType.Boolean: sp.boolValue = (bool)val; break;
                    case SerializedPropertyType.Integer: sp.intValue = (int)val; break;
                    case SerializedPropertyType.Float: sp.floatValue = (float)val; break;
                    case SerializedPropertyType.String: sp.stringValue = (string)val; break;
                    case SerializedPropertyType.Vector2: sp.vector2Value = (Vector2)val; break;
                    case SerializedPropertyType.Vector3: sp.vector3Value = (Vector3)val; break;
                    case SerializedPropertyType.AnimationCurve: sp.animationCurveValue = (AnimationCurve)val; break;
                    case SerializedPropertyType.Enum: sp.enumValueIndex = (int)val; break;
                }
            }
        }

        void OnDisable()
        {
            SceneView.beforeSceneGui -= HandleEscape;
            SceneView.duringSceneGui -= OnSceneGUI;
            SceneView.duringSceneGui -= OnMeshPivotSceneGUI;
            Undo.undoRedoPerformed -= OnUndoRedo;
            pickTargetXProp = null;
            pickTargetYProp = null;
            if (painting) StopPainting();
        }

        static void HandleEscape(SceneView sceneView)
        {
            var evt = Event.current;
            if (evt.type != EventType.KeyDown || evt.keyCode != KeyCode.Escape) return;

            if (painting)
            {
                StopPainting();
                evt.Use();
            }
            else if (pickTargetXProp != null)
            {
                pickTargetXProp = null;
                pickTargetYProp = null;
                pickLabel = null;
                evt.Use();
            }
        }

        static void OnSceneGUI(SceneView sceneView)
        {
            if (painting) HandlePaintSceneGUI(sceneView);
            else if (pickTargetXProp != null && pickEditor != null) HandlePickSceneGUI(sceneView);
        }

        static void HandlePickSceneGUI(SceneView sceneView)
        {
            int controlId = GUIUtility.GetControlID("TerrainPicker".GetHashCode(), FocusType.Keyboard);
            HandleUtility.AddDefaultControl(controlId);
            sceneView.Repaint();

            var evt = Event.current;

            bool isCurvePick = TryGetCurvePick(out var pickEl, out bool pickingStart);
            bool lockedPick = isCurvePick && (CurveLockLength || CurveLockHeight);

            Handles.BeginGUI();
            var mp = evt.mousePosition;
            GUI.Label(new Rect(mp.x + 15, mp.y - 10, 260, 20),
                lockedPick ? $"Pick {pickLabel} (locked, anchor {(CurveAnchorEnd ? "End" : "Start")})" : $"Pick {pickLabel}",
                EditorStyles.whiteBoldLabel);
            Handles.EndGUI();

            if (lockedPick && evt.type == EventType.Repaint)
            {
                var hoverRay = HandleUtility.GUIPointToWorldRay(evt.mousePosition);
                if (Physics.Raycast(hoverRay, out RaycastHit hoverHit, 50000f))
                {
                    ComputeLockedPick(pickEl, pickEditor, pickingStart,
                        pickEditor.WorldToHeightmapCoord(hoverHit.point), out var gA, out var gB);
                    Vector3 wa = pickEditor.HeightmapCoordToWorld(gA.x, gA.y);
                    Vector3 wb = pickEditor.HeightmapCoordToWorld(gB.x, gB.y);
                    Handles.color = Color.yellow;
                    Handles.DrawDottedLine(wa, wb, 4f);
                    float r = HandleUtility.GetHandleSize(wa) * 0.08f;
                    Handles.DrawWireDisc(wa, Vector3.up, r);
                    Handles.DrawWireDisc(wb, Vector3.up, r);
                }
            }

            if (evt.type == EventType.MouseDown && evt.button == 0)
            {
                var ray = HandleUtility.GUIPointToWorldRay(evt.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit, 50000f))
                {
                    var coord = pickEditor.WorldToHeightmapCoord(hit.point);
                    if (lockedPick)
                        ApplyLockedPick(pickEl, pickEditor, pickingStart, coord);
                    else
                    {
                        pickTargetXProp.intValue = coord.x;
                        pickTargetYProp.intValue = coord.y;
                    }
                    pickTargetXProp.serializedObject.ApplyModifiedProperties();
                    pickTargetXProp = null;
                    pickTargetYProp = null;
                    pickLabel = null;
                }
                evt.Use();
            }
        }

        static bool TryGetCurvePick(out SerializedProperty el, out bool pickingStart)
        {
            el = null;
            pickingStart = false;
            if (pickTargetXProp == null || pickEditor == null || pickEditor.terrain == null || pickEditor.resX <= 1)
                return false;
            string path = pickTargetXProp.propertyPath;
            if (!path.StartsWith("curveInserts.")) return false;
            string n = pickTargetXProp.name;
            if (n == "startX") pickingStart = true;
            else if (n != "endX") return false;
            el = pickTargetXProp.serializedObject.FindProperty(path.Substring(0, path.LastIndexOf('.')));
            return el != null;
        }

        static float FlatDist(Vector3 a, Vector3 b) => new Vector2(b.x - a.x, b.z - a.z).magnitude;

        static float GroundRel(BetterTerrainEditor bte, Vector2Int c)
            => bte.HeightmapCoordToWorld(c.x, c.y).y - bte.terrain.transform.position.y;

        static Vector2Int ClampDelta(Vector2Int d, Vector2Int a, Vector2Int b, BetterTerrainEditor bte)
        {
            int maxX = bte.resX - 1, maxY = bte.resY - 1;
            d.x = Mathf.Clamp(d.x, -Mathf.Min(a.x, b.x), maxX - Mathf.Max(a.x, b.x));
            d.y = Mathf.Clamp(d.y, -Mathf.Min(a.y, b.y), maxY - Mathf.Max(a.y, b.y));
            return d;
        }

        static float WorldLen(BetterTerrainEditor bte, Vector2Int a, Vector2Int b)
            => FlatDist(bte.HeightmapCoordToWorld(a.x, a.y), bte.HeightmapCoordToWorld(b.x, b.y));

        static void ComputeLockedMove(BetterTerrainEditor bte, Vector2Int A, Vector2Int B, bool movingStart,
                                      Vector2Int target, float lockedLen, out Vector2Int newA, out Vector2Int newB)
        {
            bool anchorEnd = CurveAnchorEnd;
            Vector2Int anchor = anchorEnd ? B : A;
            Vector2Int other = anchorEnd ? A : B;
            Vector2Int newAnchor = anchor, newOther = other;

            if (movingStart != anchorEnd)
            {
                if (CurveLockLength)
                {
                    var d = ClampDelta(target - anchor, anchor, other, bte);
                    newAnchor = anchor + d;
                    newOther = other + d;
                }
                else
                    newAnchor = target;
            }
            else
            {
                newOther = target;
                if (CurveLockLength)
                {
                    Vector3 aw = bte.HeightmapCoordToWorld(anchor.x, anchor.y);
                    Vector3 tw = bte.HeightmapCoordToWorld(target.x, target.y);
                    Vector3 dir = tw - aw; dir.y = 0f;
                    newOther = dir.sqrMagnitude > 1e-6f
                        ? bte.WorldToHeightmapCoord(aw + dir.normalized * lockedLen)
                        : other;
                }
            }

            newA = anchorEnd ? newOther : newAnchor;
            newB = anchorEnd ? newAnchor : newOther;
        }

        static void ComputeLockedPick(SerializedProperty el, BetterTerrainEditor bte, bool pickingStart,
                                      Vector2Int clicked, out Vector2Int newA, out Vector2Int newB)
        {
            var A = new Vector2Int(el.FindPropertyRelative("startX").intValue, el.FindPropertyRelative("startY").intValue);
            var B = new Vector2Int(el.FindPropertyRelative("endX").intValue, el.FindPropertyRelative("endY").intValue);
            ComputeLockedMove(bte, A, B, pickingStart, clicked, WorldLen(bte, A, B), out newA, out newB);
        }

        static void ApplyLockedHeightsOnMove(SerializedProperty ho, BetterTerrainEditor bte,
            Vector2Int oldA, Vector2Int oldB, Vector2Int newA, Vector2Int newB)
        {
            if (ho == null) return;
            Vector2Int oldAnchor = CurveAnchorEnd ? oldB : oldA;
            Vector2Int newAnchorPt = CurveAnchorEnd ? newB : newA;
            if (newAnchorPt == oldAnchor) return;

            Vector2 h = ho.vector2Value;
            float top0 = h.x >= 0f ? h.x : GroundRel(bte, oldA);
            float bot0 = h.y >= 0f ? h.y : GroundRel(bte, oldB);
            float drop = top0 - bot0;
            if (!CurveAnchorEnd)
            {
                float top = Mathf.Max(0f, GroundRel(bte, newA));
                ho.vector2Value = new Vector2(top, Mathf.Max(0f, top - drop));
            }
            else
            {
                float bot = Mathf.Max(0f, GroundRel(bte, newB));
                ho.vector2Value = new Vector2(Mathf.Max(0f, bot + drop), bot);
            }
        }

        static void ApplyLockedPick(SerializedProperty el, BetterTerrainEditor bte, bool pickingStart, Vector2Int clicked)
        {
            var sx = el.FindPropertyRelative("startX");
            var sy = el.FindPropertyRelative("startY");
            var ex = el.FindPropertyRelative("endX");
            var ey = el.FindPropertyRelative("endY");
            var oldA = new Vector2Int(sx.intValue, sy.intValue);
            var oldB = new Vector2Int(ex.intValue, ey.intValue);

            ComputeLockedPick(el, bte, pickingStart, clicked, out var newA, out var newB);
            if (CurveLockHeight)
                ApplyLockedHeightsOnMove(el.FindPropertyRelative("heightOverrides"), bte, oldA, oldB, newA, newB);

            sx.intValue = newA.x; sy.intValue = newA.y;
            ex.intValue = newB.x; ey.intValue = newB.y;
            curveSnapshotStale = true;
            SceneView.RepaintAll();
        }

        struct CurveSnap { public Vector2Int a, b; public Vector2 h; public float len; public int reps; }

        static float RepeatSum(int n, float s)
        {
            float total = 0f, cur = 1f;
            for (int i = 0; i < n; i++) { total += cur; cur *= s; }
            return total;
        }

        static float RepeatLengthRatio(int n, int n2, float s, bool anchorEnd)
        {
            n = Mathf.Max(1, n); n2 = Mathf.Max(1, n2);
            if (s <= 0f) return (float)n2 / n;
            float ratio = RepeatSum(n2, s) / RepeatSum(n, s);
            if (anchorEnd) ratio *= Mathf.Pow(s, n - n2);
            return ratio;
        }
        List<CurveSnap> curveSnapshot;
        static bool curveSnapshotStale;

        void SyncCurveLocks()
        {
            var arr = serializedObject.FindProperty("curveInserts");
            var bte = target as BetterTerrainEditor;
            if (arr == null) { curveSnapshot = null; return; }
            bool hasTerrain = bte != null && bte.terrain != null && bte.resX > 1;

            if (curveSnapshot == null || curveSnapshot.Count != arr.arraySize || curveSnapshotStale)
            {
                curveSnapshotStale = false;
                curveSnapshot = new List<CurveSnap>(arr.arraySize);
                for (int i = 0; i < arr.arraySize; i++)
                    curveSnapshot.Add(ReadSnap(arr.GetArrayElementAtIndex(i), bte, hasTerrain));
                return;
            }

            for (int i = 0; i < arr.arraySize; i++)
            {
                var el = arr.GetArrayElementAtIndex(i);
                var sx = el.FindPropertyRelative("startX");
                var sy = el.FindPropertyRelative("startY");
                var ex = el.FindPropertyRelative("endX");
                var ey = el.FindPropertyRelative("endY");
                var ho = el.FindPropertyRelative("heightOverrides");
                var s = curveSnapshot[i];

                var A = new Vector2Int(sx.intValue, sy.intValue);
                var B = new Vector2Int(ex.intValue, ey.intValue);
                bool aMoved = A != s.a, bMoved = B != s.b;
                var rp = el.FindPropertyRelative("repeats");
                int reps = rp != null ? rp.intValue : s.reps;

                if (reps != s.reps && !aMoved && !bMoved && CurveLockRepeats && hasTerrain)
                {
                    var rsp = el.FindPropertyRelative("repeatScaling");
                    float ratio = RepeatLengthRatio(s.reps, reps, rsp != null ? rsp.floatValue : 1f, CurveAnchorEnd);

                    Vector2Int anchor = CurveAnchorEnd ? B : A;
                    Vector2Int other = CurveAnchorEnd ? A : B;
                    Vector3 aw = bte.HeightmapCoordToWorld(anchor.x, anchor.y);
                    Vector3 ow = bte.HeightmapCoordToWorld(other.x, other.y);
                    Vector3 dir = ow - aw; dir.y = 0f;
                    float baseLen = s.len > 0.001f ? s.len : WorldLen(bte, A, B);
                    float newLen = baseLen * ratio;
                    if (dir.sqrMagnitude > 1e-6f)
                    {
                        Vector2Int newOther = bte.WorldToHeightmapCoord(aw + dir.normalized * newLen);
                        if (CurveAnchorEnd) { sx.intValue = newOther.x; sy.intValue = newOther.y; A = newOther; }
                        else { ex.intValue = newOther.x; ey.intValue = newOther.y; B = newOther; }
                    }

                    if (ho != null)
                    {
                        Vector2 h = ho.vector2Value;
                        float top0 = h.x >= 0f ? h.x : GroundRel(bte, s.a);
                        float bot0 = h.y >= 0f ? h.y : GroundRel(bte, s.b);
                        float newDrop = (top0 - bot0) * ratio;
                        ho.vector2Value = CurveAnchorEnd
                            ? new Vector2(Mathf.Max(0f, bot0 + newDrop), bot0)
                            : new Vector2(top0, Mathf.Max(0f, top0 - newDrop));
                    }
                    SceneView.RepaintAll();

                    s.a = A; s.b = B;
                    s.len = newLen;
                    s.h = ho != null ? ho.vector2Value : s.h;
                }
                else if (aMoved != bMoved && hasTerrain && (CurveLockLength || CurveLockHeight))
                {
                    bool movingStart = aMoved;
                    float len = s.len > 0.001f ? s.len : WorldLen(bte, s.a, s.b);
                    ComputeLockedMove(bte, s.a, s.b, movingStart, movingStart ? A : B, len,
                        out var nA, out var nB);
                    if (CurveLockHeight)
                        ApplyLockedHeightsOnMove(ho, bte, s.a, s.b, nA, nB);
                    if (nA != A) { sx.intValue = nA.x; sy.intValue = nA.y; }
                    if (nB != B) { ex.intValue = nB.x; ey.intValue = nB.y; }
                    SceneView.RepaintAll();

                    s.a = nA; s.b = nB;
                    s.len = CurveLockLength ? len : WorldLen(bte, nA, nB);
                    s.h = ho != null ? ho.vector2Value : s.h;
                }
                else if (!aMoved && !bMoved)
                {
                    if (ho != null)
                    {
                        Vector2 prev = s.h, cur = ho.vector2Value;
                        if (CurveLockHeight && prev.x >= 0f && prev.y >= 0f && cur.x >= 0f && cur.y >= 0f)
                        {
                            bool startChanged = !Mathf.Approximately(cur.x, prev.x);
                            bool endChanged = !Mathf.Approximately(cur.y, prev.y);
                            if (startChanged && !endChanged)
                                cur.y = Mathf.Max(0f, prev.y + (cur.x - prev.x));
                            else if (endChanged && !startChanged)
                                cur.x = Mathf.Max(0f, prev.x + (cur.y - prev.y));
                            if (cur != ho.vector2Value)
                            {
                                ho.vector2Value = cur;
                                SceneView.RepaintAll();
                            }
                        }
                        s.h = cur;
                    }
                }
                else
                    s = ReadSnap(el, bte, hasTerrain);

                s.reps = reps;
                curveSnapshot[i] = s;
            }
        }

        static CurveSnap ReadSnap(SerializedProperty el, BetterTerrainEditor bte, bool hasTerrain)
        {
            var s = new CurveSnap
            {
                a = new Vector2Int(el.FindPropertyRelative("startX").intValue, el.FindPropertyRelative("startY").intValue),
                b = new Vector2Int(el.FindPropertyRelative("endX").intValue, el.FindPropertyRelative("endY").intValue),
            };
            var ho = el.FindPropertyRelative("heightOverrides");
            s.h = ho != null ? ho.vector2Value : Vector2.zero;
            s.len = hasTerrain ? WorldLen(bte, s.a, s.b) : 0f;
            var rp = el.FindPropertyRelative("repeats");
            s.reps = rp != null ? rp.intValue : 1;
            return s;
        }

        static void OnUndoRedo() => curveSnapshotStale = true;

        static void DrawCurveLockGUI()
        {
            EditorGUILayout.BeginHorizontal();
            CurveLockLength = EditorGUILayout.ToggleLeft(
                new GUIContent("Lock Length", "Pick on the anchor moves the whole sculpt; Pick on the other point only turns it."),
                CurveLockLength, GUILayout.Width(100));
            CurveLockHeight = EditorGUILayout.ToggleLeft(
                new GUIContent("Lock Height", "Keeps the drop between Start and End; the anchor snaps to the ground at its new spot."),
                CurveLockHeight, GUILayout.Width(100));
            CurveLockRepeats = EditorGUILayout.ToggleLeft(
                new GUIContent("Lock Repeats", "Changing repeats keeps each repeat's length and height: the line grows or shrinks from the anchor."),
                CurveLockRepeats, GUILayout.Width(105));
            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField(
                new GUIContent("Anchor", "The point that carries the sculpt when picked. The other point only changes direction."),
                GUILayout.Width(48));
            CurveAnchorEnd = GUILayout.Toolbar(CurveAnchorEnd ? 1 : 0, new[] { "Start", "End" },
                EditorStyles.miniButton, GUILayout.Width(110)) == 1;
            EditorGUILayout.EndHorizontal();
        }

        static void HandlePaintSceneGUI(SceneView sceneView)
        {
            if (paintEditor == null || paintEditor.terrain == null || paintTexture == null)
            {
                StopPainting();
                return;
            }

            int controlId = GUIUtility.GetControlID("TerrainPainter".GetHashCode(), FocusType.Keyboard);
            HandleUtility.AddDefaultControl(controlId);
            GUIUtility.keyboardControl = controlId;
            sceneView.Repaint();

            var evt = Event.current;
            bool erase = evt.control;
            bool passStroke = FlowPassModeActive;
            bool sampling = evt.alt && (paintMode == 1 || paintMode == 2
                || (paintMode == 3 && !flowUseDragDirection && paintTexture2 != null && !passStroke));

            var ray = HandleUtility.GUIPointToWorldRay(evt.mousePosition);
            var col = paintEditor.terrain.GetComponent<TerrainCollider>();
            if (col != null && col.Raycast(ray, out RaycastHit hit, 50000f))
            {
                Vector3 cursorPos = hit.point;
                if (lockDirection && hasLockAnchor)
                    cursorPos = ProjectOntoLockAxis(hit.point);

                float worldRadius = paintBrushSize * paintEditor.terrain.terrainData.size.x
                    / paintTexture.width;
                if (sampling)
                    Handles.color = new Color(1f, 0.9f, 0.2f, 0.9f);
                else if (erase)
                    Handles.color = new Color(1f, 0.3f, 0.3f, 0.6f);
                else if (paintMode == 1)
                {
                    Color hc = Color.HSVToRGB(markingColorValues[paintMarkingIdx], 1f, 1f);
                    Handles.color = new Color(hc.r, hc.g, hc.b, 0.6f);
                }
                else if (paintMode == 2)
                    Handles.color = new Color(0.6f, 0.8f, 1f, 0.6f);
                else if (paintMode == 3)
                    Handles.color = new Color(1f, 0.6f, 0.1f, 0.6f);
                else
                    Handles.color = new Color(1f, 1f, 1f, 0.6f);

                if (stripeBrush)
                {
                    var stripeOffsets = GetStripeOffsetsWorld();
                    foreach (var off in stripeOffsets)
                        Handles.DrawWireDisc(cursorPos + off, hit.normal, worldRadius);
                }
                else
                {
                    Handles.DrawWireDisc(cursorPos, hit.normal, worldRadius);
                }

                if (sampling)
                {
                    Handles.BeginGUI();
                    GUI.Label(new Rect(evt.mousePosition.x + 15f, evt.mousePosition.y - 10f, 160f, 20f),
                        paintMode == 1 ? "Pick Marking" : paintMode == 2 ? "Pick Powder Depth" : "Pick Flow Angle",
                        EditorStyles.whiteBoldLabel);
                    Handles.EndGUI();
                }
                else if (paintMode == 3 && flowReverseHeld && !erase)
                {
                    Handles.BeginGUI();
                    GUI.Label(new Rect(evt.mousePosition.x + 15f, evt.mousePosition.y + 8f, 160f, 20f),
                        "Reversed", EditorStyles.whiteBoldLabel);
                    Handles.EndGUI();
                }

                if (lazyStrokeActive && EffectiveLag() > 0.001f)
                {
                    Vector3 lazyVis = lazyBrushWorld;
                    lazyVis.y = paintEditor.terrain.SampleHeight(lazyVis) + paintEditor.terrain.transform.position.y;
                    Handles.DrawWireDisc(lazyVis, Vector3.up, worldRadius * 0.9f);
                    Handles.DrawDottedLine(lazyVis, cursorPos, 4f);
                }

                if (paintMode == 3)
                {
                    Vector2 previewDir = flowUseDragDirection || passStroke
                        ? lastFlowDir
                        : new Vector2(Mathf.Sin(flowFixedAngle * Mathf.Deg2Rad), Mathf.Cos(flowFixedAngle * Mathf.Deg2Rad));
                    if (passStroke ? passActive && passSign < 0 : flowReverseHeld && !erase)
                        previewDir = -previewDir;
                    Vector3 d3 = new Vector3(previewDir.x, 0f, previewDir.y) * worldRadius;
                    Handles.DrawLine(cursorPos, cursorPos + d3, 2f);
                    Handles.DrawLine(cursorPos + d3, cursorPos + d3 * 0.7f + Vector3.Cross(d3, Vector3.up).normalized * worldRadius * 0.15f, 2f);
                    Handles.DrawLine(cursorPos + d3, cursorPos + d3 * 0.7f - Vector3.Cross(d3, Vector3.up).normalized * worldRadius * 0.15f, 2f);
                }

                if (lockDirection)
                {
                    Vector3 dir = LockDirVector();
                    Vector3 axisAnchor = hasLockAnchor ? lockAnchorWorld : hit.point;
                    Handles.color = new Color(1f, 1f, 0f, 0.5f);
                    Handles.DrawLine(axisAnchor - dir * 1000f, axisAnchor + dir * 1000f, 1f);
                }

                if (evt.shift && hasLastPaint)
                {
                    Vector3 terrainPos = paintEditor.terrain.transform.position;
                    Vector3 terrainSize = paintEditor.terrain.terrainData.size;
                    Vector3 lastWorld = new Vector3(
                        terrainPos.x + lastPaintU * terrainSize.x,
                        0f,
                        terrainPos.z + lastPaintV * terrainSize.z);
                    lastWorld.y = paintEditor.terrain.SampleHeight(lastWorld) + terrainPos.y;
                    Handles.color = new Color(1f, 1f, 0f, 0.8f);
                    Handles.DrawLine(lastWorld, cursorPos);

                    Vector3 d = cursorPos - lastWorld;
                    float ang;
                    if (paintMode == 3)
                    {
                        ang = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    }
                    else
                    {
                        ang = Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg;
                        if (ang < 0) ang += 180f;
                        if (ang >= 180f) ang -= 180f;
                    }
                    var labelStyle = new GUIStyle(EditorStyles.boldLabel);
                    labelStyle.normal.textColor = Color.yellow;
                    labelStyle.fontSize = 13;
                    Handles.Label((lastWorld + cursorPos) * 0.5f + Vector3.up * 1f, $"{ang:F1}°", labelStyle);
                }
            }

            if (sampling && evt.type == EventType.MouseDown && evt.button == 0)
            {
                if (col != null && col.Raycast(ray, out RaycastHit sampleHit, 50000f))
                {
                    Vector3 sampleLocal = sampleHit.point - paintEditor.terrain.transform.position;
                    Vector3 sampleSize = paintEditor.terrain.terrainData.size;
                    SampleBrushAt(sampleLocal.x / sampleSize.x, sampleLocal.z / sampleSize.z);
                }
                evt.Use();
                return;
            }

            if (evt.type == EventType.MouseDown && evt.button == 0)
            {
                flowTurnSign = 0;
                if (paintMode == 3 && paintTexture2 != null)
                    Undo.RegisterCompleteObjectUndo(paintTexture2, "Paint Flow");
                else
                    Undo.RegisterCompleteObjectUndo(paintTexture, paintMode == 0 ? "Paint Snow" : paintMode == 2 ? "Paint Powder" : "Paint Marking");
                if (lockDirection && col != null && col.Raycast(ray, out RaycastHit anchorHit, 50000f))
                {
                    lockAnchorWorld = anchorHit.point;
                    hasLockAnchor = true;
                }
            }
            if (evt.type == EventType.MouseUp && evt.button == 0)
            {
                if (passActive && passPoints.Count >= 2 && col != null && col.Raycast(ray, out RaycastHit upHit, 50000f))
                {
                    Vector3 up = upHit.point;
                    if (lockDirection && hasLockAnchor) up = ProjectOntoLockAxis(up);
                    Vector2 endP = new Vector2(up.x, up.z);
                    Vector2 lastV = passPoints[passPoints.Count - 1];
                    Vector2 lastDir = (lastV - passPoints[passPoints.Count - 2]).normalized;
                    Vector2 toEnd = endP - lastV;
                    if (toEnd.sqrMagnitude > 1e-6f && Vector2.Dot(toEnd.normalized, lastDir) > 0.87f)
                        AddPassPoint(endP, passErase, evt.mousePosition);
                }
                hasLockAnchor = false;
                lazyStrokeActive = false;
                if (passActive) FinishPass();
            }

            bool shouldPaint = (evt.type == EventType.MouseDown || evt.type == EventType.MouseDrag)
                && evt.button == 0 && !evt.alt;
            if (shouldPaint)
            {
                ray = HandleUtility.GUIPointToWorldRay(evt.mousePosition);
                if (col != null && col.Raycast(ray, out RaycastHit paintHit, 50000f))
                {
                    Vector3 worldPos = paintHit.point;
                    if (lockDirection && hasLockAnchor)
                        worldPos = ProjectOntoLockAxis(worldPos);

                    Vector3 size = paintEditor.terrain.terrainData.size;
                    Vector3 terrainPos = paintEditor.terrain.transform.position;
                    bool isLine = evt.shift && hasLastPaint && evt.type == EventType.MouseDown;

                    float lag = EffectiveLag();
                    Vector2 lazyMoveDir = Vector2.zero;
                    bool lazySkip = false;
                    if (evt.type == EventType.MouseDown)
                    {
                        lazyBrushWorld = worldPos;
                        lazyStrokeActive = true;
                    }
                    else if (lag > 0.001f)
                    {
                        Vector3 pull = worldPos - lazyBrushWorld;
                        pull.y = 0f;
                        float dist = pull.magnitude;
                        if (dist <= lag)
                            lazySkip = true;
                        else
                        {
                            Vector3 move = pull * ((dist - lag) / dist);
                            lazyBrushWorld += move;
                            worldPos = lazyBrushWorld;
                            lazyMoveDir = new Vector2(move.x, move.z).normalized;
                        }
                    }

                    if (passStroke)
                    {
                        Vector2 cur = new Vector2(worldPos.x, worldPos.z);
                        if (isLine)
                        {
                            Vector2 lineStart = new Vector2(
                                terrainPos.x + lastPaintU * size.x,
                                terrainPos.z + lastPaintV * size.z);
                            PaintPassLine(lineStart, cur, erase);
                        }
                        else if (evt.type == EventType.MouseDown)
                            BeginPass(cur, erase, evt.mousePosition);
                        else if (!lazySkip)
                            AddPassPoint(cur, erase, evt.mousePosition);

                        if (!lazySkip)
                        {
                            lastPaintU = (worldPos.x - terrainPos.x) / size.x;
                            lastPaintV = (worldPos.z - terrainPos.z) / size.z;
                            hasLastPaint = true;
                        }
                        evt.Use();
                        return;
                    }

                    bool flowSkip = false;
                    if (paintMode == 3)
                    {
                        if (paintTexture2 == null)
                            flowSkip = true;
                        else if (smoothBrush)
                        {
                        }
                        else if (!flowUseDragDirection)
                            lastFlowDir = new Vector2(Mathf.Sin(flowFixedAngle * Mathf.Deg2Rad), Mathf.Cos(flowFixedAngle * Mathf.Deg2Rad));
                        else
                        {
                            Vector2 cur2 = new Vector2(worldPos.x, worldPos.z);
                            if (evt.type == EventType.MouseDown)
                            {
                                flowDirAnchor = cur2;
                                flowDirAnchorMouse = evt.mousePosition;
                                flowDirKnown = isLine;
                            }
                            else if (!lazySkip)
                            {
                                if (lag > 0.001f)
                                {
                                    if (lazyMoveDir.sqrMagnitude > 0.5f) { lastFlowDir = lazyMoveDir; flowDirKnown = true; }
                                }
                                else if (TryMeasureStrokeDir(cur2, evt.mousePosition, out Vector2 measured))
                                {
                                    lastFlowDir = flowDirKnown ? RotateTowards(lastFlowDir, measured, 0.6f) : measured;
                                    flowDirKnown = true;
                                }
                            }
                            flowSkip = !flowDirKnown;
                        }
                    }

                    Vector3[] offsets = stripeBrush ? GetStripeOffsetsWorld() : new[] { Vector3.zero };

                    Vector3 lastBaseWorld = Vector3.zero;
                    if (isLine)
                    {
                        lastBaseWorld = new Vector3(
                            terrainPos.x + lastPaintU * size.x,
                            0f,
                            terrainPos.z + lastPaintV * size.z);
                    }

                    if (!flowSkip && !lazySkip)
                        foreach (var off in offsets)
                        {
                            Vector3 stripeWorld = worldPos + off;
                            Vector3 stripeLocal = stripeWorld - terrainPos;
                            float u = stripeLocal.x / size.x;
                            float v = stripeLocal.z / size.z;

                            if (isLine)
                            {
                                Vector3 lastStripeWorld = lastBaseWorld + off;
                                Vector3 lastStripeLocal = lastStripeWorld - terrainPos;
                                float lu = lastStripeLocal.x / size.x;
                                float lv = lastStripeLocal.z / size.z;
                                PaintLine(lu, lv, u, v, erase);
                            }
                            else if (paintMode == 3)
                            {
                                PaintFlowAt(u, v, lastFlowDir, erase);
                            }
                            else
                            {
                                PaintAt(u, v, erase);
                            }
                        }

                    if (!lazySkip)
                    {
                        Vector3 baseLocal = worldPos - terrainPos;
                        lastPaintU = baseLocal.x / size.x;
                        lastPaintV = baseLocal.z / size.z;
                        hasLastPaint = true;
                    }
                }
                evt.Use();
            }
        }

        static Vector3[] GetStripeOffsetsWorld()
        {
            if (!stripeBrush || stripeCount <= 1)
                return new[] { Vector3.zero };

            float rad = stripeAngle * Mathf.Deg2Rad;
            Vector3 perp = new Vector3(-Mathf.Sin(rad), 0, Mathf.Cos(rad));
            float spacingWorld = stripeSpacing * paintEditor.terrain.terrainData.size.x / paintTexture.width;

            var result = new Vector3[stripeCount];
            for (int i = 0; i < stripeCount; i++)
                result[i] = perp * i * spacingWorld;
            return result;
        }

        static Vector3 LockDirVector()
        {
            float rad = lockAngle * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(rad), 0, Mathf.Sin(rad));
        }

        static Vector3 ProjectOntoLockAxis(Vector3 worldPos)
        {
            Vector3 dir = LockDirVector();
            Vector3 toMouse = worldPos - lockAnchorWorld;
            toMouse.y = 0;
            float projDist = Vector3.Dot(toMouse, dir);
            Vector3 projected = lockAnchorWorld + dir * projDist;
            projected.y = worldPos.y;
            return projected;
        }

        static void PaintLine(float u0, float v0, float u1, float v1, bool erase)
        {
            int texW = paintTexture.width;
            int texH = paintTexture.height;
            float dx = (u1 - u0) * texW;
            float dy = (v1 - v0) * texH;
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            int steps = Mathf.Max(Mathf.CeilToInt(dist / Mathf.Max(paintBrushSize * 0.3f, 1f)), 1);

            Vector2 lineDir = Vector2.zero;
            if (paintMode == 3)
            {
                Vector3 size = paintEditor.terrain.terrainData.size;
                lineDir = new Vector2((u1 - u0) * size.x, (v1 - v0) * size.z);
                if (lineDir.sqrMagnitude > 1e-6f)
                    lastFlowDir = lineDir.normalized;
            }

            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                if (paintMode == 3)
                    PaintFlowAt(Mathf.Lerp(u0, u1, t), Mathf.Lerp(v0, v1, t), lastFlowDir, erase);
                else
                    PaintAt(Mathf.Lerp(u0, u1, t), Mathf.Lerp(v0, v1, t), erase);
            }
        }

        static void PaintAt(float u, float v, bool erase)
        {
            if (paintMode == 2 && smoothBrush)
            {
                SmoothPowderAt(u, v);
                return;
            }

            int texW = paintTexture.width;
            int texH = paintTexture.height;

            int cx = Mathf.RoundToInt(u * texW);
            int cy = Mathf.RoundToInt((1f - v) * texH);
            int r = Mathf.CeilToInt(paintBrushSize);

            int x0 = Mathf.Max(cx - r, 0);
            int x1 = Mathf.Min(cx + r, texW - 1);
            int y0 = Mathf.Max(cy - r, 0);
            int y1 = Mathf.Min(cy + r, texH - 1);

            var pixels = paintTexture.GetPixels(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
            int w = x1 - x0 + 1;

            for (int py = y0; py <= y1; py++)
            {
                for (int px = x0; px <= x1; px++)
                {
                    float dx = px - cx;
                    float dy = py - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > r) continue;

                    float t = dist / r;
                    float falloff = Mathf.Clamp01((1f - t) / (1f - paintHardness + 0.001f));
                    float strength = falloff * paintOpacity;

                    int idx = (py - y0) * w + (px - x0);
                    Color c = pixels[idx];

                    if (paintMode == 0)
                    {
                        float target = erase ? 0f : 1f;
                        c.r = Mathf.Lerp(c.r, target, strength);
                    }
                    else if (paintMode == 2)
                    {
                        float target = erase ? 0f : _powderPaintDepth;
                        c.a = Mathf.Lerp(c.a, target, strength);
                    }
                    else
                    {
                        if (erase)
                        {
                            c.b = Mathf.Lerp(c.b, 0f, strength);
                        }
                        else
                        {
                            float newColor = markingColorValues[paintMarkingIdx];
                            bool empty = c.g < 0.05f;
                            bool sameColor = Mathf.Abs(c.g - newColor) < 0.05f;
                            if (empty || sameColor || falloff > 0.5f)
                                c.g = newColor;
                            c.b = Mathf.Lerp(c.b, 1f, strength);
                        }
                    }

                    pixels[idx] = c;
                }
            }

            paintTexture.SetPixels(x0, y0, w, y1 - y0 + 1, pixels);
            paintTexture.Apply();

            var mat = paintEditor.terrain.materialTemplate;
            mat.SetTexture("_SnowMask", paintTexture);
            if (paintMode == 2)
            {
                if (mat.HasProperty("_SnowMask4Channel")) mat.SetFloat("_SnowMask4Channel", 1f);
                if (mat.HasProperty("_ThirdFromAlpha")) mat.SetFloat("_ThirdFromAlpha", 1f);
                _powderCheckedTex = null;
            }
            paintEditor.terrain.materialTemplate = mat;
        }

        static void SampleBrushAt(float u, float v)
        {
            if (u < 0f || u > 1f || v < 0f || v > 1f) return;

            if (paintMode == 3)
            {
                if (paintTexture2 == null) return;
                int x = Mathf.Clamp(Mathf.RoundToInt(u * paintTexture2.width), 0, paintTexture2.width - 1);
                int y = Mathf.Clamp(Mathf.RoundToInt((1f - v) * paintTexture2.height), 0, paintTexture2.height - 1);
                float deg = paintTexture2.GetPixel(x, y).r * 360f;
                if (deg > 180f) deg -= 360f;
                flowFixedAngle = deg;
            }
            else
            {
                int x = Mathf.Clamp(Mathf.RoundToInt(u * paintTexture.width), 0, paintTexture.width - 1);
                int y = Mathf.Clamp(Mathf.RoundToInt((1f - v) * paintTexture.height), 0, paintTexture.height - 1);
                Color c = paintTexture.GetPixel(x, y);

                if (paintMode == 2)
                {
                    powderPaintDepth = c.a;
                }
                else if (paintMode == 1)
                {
                    if (c.b > 0.01f)
                        paintOpacity = Mathf.Clamp(c.b, 0.01f, 1f);
                    if (c.g > 0.025f)
                    {
                        int best = 0;
                        for (int i = 1; i < markingColorValues.Length; i++)
                            if (Mathf.Abs(markingColorValues[i] - c.g) < Mathf.Abs(markingColorValues[best] - c.g))
                                best = i;
                        paintMarkingIdx = best;
                    }
                }
            }

            InternalEditorUtility.RepaintAllViews();
        }

        static Texture2D AcquireSnowMask(BetterTerrainEditor editor)
        {
            var mat = editor.terrain.materialTemplate;
            var tex = mat.GetTexture("_SnowMask") as Texture2D;

            if (tex == null)
            {
                Debug.LogError("[BetterTerrainEditor] No _SnowMask texture assigned to the terrain material.");
                return null;
            }

            if (!tex.isReadable)
            {
                Debug.LogError($"[BetterTerrainEditor] Cannot paint: texture '{tex.name}' is not readable. " +
                    "Enable Read/Write in the texture import settings, or use a runtime-created texture.");
                return null;
            }

            try
            {
                var test = tex.GetPixels(0, 0, 1, 1);
                tex.SetPixels(0, 0, 1, 1, test);
            }
            catch (Exception)
            {
                Debug.LogError($"[BetterTerrainEditor] Cannot paint: texture '{tex.name}' " +
                    $"uses unsupported format ({tex.format}). Use an uncompressed format like RGBA32.");
                return null;
            }

            return tex;
        }

        static void StopPainting()
        {
            if (passActive) FinishPass();
            SetPaintView(0f);
            painting = false;
            paintEditor = null;
            paintTexture = null;
            paintTexture2 = null;
            flowPainted = null;
            lazyStrokeActive = false;
            hasLastPaint = false;
            passActive = false;
            flowReverseHeld = false;
        }

        static Texture2D AcquireSnowMask2(BetterTerrainEditor editor)
        {
            var mat = editor.terrain.materialTemplate;
            if (mat == null || !mat.HasProperty("_SnowMask2"))
                return null;
            var tex = mat.GetTexture("_SnowMask2") as Texture2D;
            if (tex == null)
                return null;
            if (!tex.isReadable)
            {
                Debug.LogError($"[BetterTerrainEditor] SnowMask2 '{tex.name}' is not readable — enable Read/Write in its import settings. Flow painting disabled.");
                return null;
            }
            return tex;
        }

        static float EncodeFlowAngle(Vector2 dir)
        {
            float a = Mathf.Atan2(dir.x, dir.y);
            if (a < 0f) a += Mathf.PI * 2f;
            return a / (Mathf.PI * 2f);
        }

        static Vector2 DecodeFlowAngle(float encoded)
        {
            float a = encoded * Mathf.PI * 2f;
            return new Vector2(Mathf.Sin(a), Mathf.Cos(a));
        }

        static Vector2 RotateTowards(Vector2 from, Vector2 to, float t)
        {
            float a0 = Mathf.Atan2(from.x, from.y) * Mathf.Rad2Deg;
            float a1 = Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg;
            float a = (a0 + Mathf.DeltaAngle(a0, a1) * t) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(a), Mathf.Cos(a));
        }

        static Vector2 RotateTowardsStroke(Vector2 from, Vector2 to, float t)
        {
            float a0 = Mathf.Atan2(from.x, from.y) * Mathf.Rad2Deg;
            float a1 = Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg;
            float delta = Mathf.DeltaAngle(a0, a1);
            if (Mathf.Abs(delta) > FlowHalfTurnZone)
            {
                if (flowTurnSign == 0) flowTurnSign = delta >= 0f ? 1 : -1;
                if ((delta >= 0f ? 1 : -1) != flowTurnSign) delta += 360f * flowTurnSign;
            }
            float a = (a0 + delta * t) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(a), Mathf.Cos(a));
        }

        static bool TryMeasureStrokeDir(Vector2 cur, Vector2 mouse, out Vector2 dir)
        {
            dir = Vector2.zero;
            float texel = paintEditor.terrain.terrainData.size.x / paintTexture2.width;
            float minWorld = Mathf.Max(PassRadiusWorld() * FlowDirMinRadius, texel * 2f);
            Vector2 d = cur - flowDirAnchor;
            float len = d.magnitude;
            if (len < minWorld) return false;
            if ((mouse - flowDirAnchorMouse).magnitude < StrokeDirMinPixels) return false;
            dir = d / len;
            flowDirAnchor = cur;
            flowDirAnchorMouse = mouse;
            return true;
        }

        static void PaintFlowAt(float u, float v, Vector2 dir, bool erase)
        {
            if (paintTexture2 == null) return;
            if (smoothBrush)
            {
                SmoothFlowAt(u, v);
                return;
            }

            int texW = paintTexture2.width;
            int texH = paintTexture2.height;
            if (flowPainted == null || flowPainted.Length != texW * texH)
                flowPainted = new float[texW * texH];

            int cx = Mathf.RoundToInt(u * texW);
            int cy = Mathf.RoundToInt((1f - v) * texH);
            int r = Mathf.CeilToInt(paintBrushSize);

            int x0 = Mathf.Max(cx - r, 0);
            int x1 = Mathf.Min(cx + r, texW - 1);
            int y0 = Mathf.Max(cy - r, 0);
            int y1 = Mathf.Min(cy + r, texH - 1);
            if (x0 > x1 || y0 > y1) return;

            var pixels = paintTexture2.GetPixels(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
            int w = x1 - x0 + 1;

            Vector2 target = erase || dir.sqrMagnitude < 1e-6f ? new Vector2(0f, 1f) : dir.normalized;
            if (!erase && flowReverseHeld && dir.sqrMagnitude >= 1e-6f)
                target = -target;

            for (int py = y0; py <= y1; py++)
            {
                for (int px = x0; px <= x1; px++)
                {
                    float dx = px - cx;
                    float dy = py - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > r) continue;

                    float t = dist / r;
                    float falloff = Mathf.Clamp01((1f - t) / (1f - paintHardness + 0.001f));
                    float strength = falloff * paintOpacity;

                    int idx = (py - y0) * w + (px - x0);
                    Color c = pixels[idx];
                    c.r = EncodeFlowAngle(RotateTowardsStroke(DecodeFlowAngle(c.r), target, strength));
                    pixels[idx] = c;
                    int gi = py * texW + px;
                    flowPainted[gi] = erase ? 0f : Mathf.Max(flowPainted[gi], strength);
                }
            }

            paintTexture2.SetPixels(x0, y0, w, y1 - y0 + 1, pixels);
            paintTexture2.Apply();

            var mat = paintEditor.terrain.materialTemplate;
            mat.SetTexture("_SnowMask2", paintTexture2);
            ApplyFlowFlags(mat);
            paintEditor.terrain.materialTemplate = mat;
        }

        static bool IsFlowPassMode(Material mat) =>
            mat != null && mat.HasProperty("_FlowPassMode") && mat.GetFloat("_FlowPassMode") > 0.5f;

        static bool FlowPassModeActive =>
            paintMode == 3 && paintTexture2 != null && paintEditor != null && paintEditor.terrain != null
            && IsFlowPassMode(paintEditor.terrain.materialTemplate);

        static float FlowPassBaseAngleDeg(Material mat) =>
            mat != null && mat.HasProperty("_PisteDirection") ? mat.GetFloat("_PisteDirection") : 0f;

        static float PassRadiusWorld() =>
            paintBrushSize * paintEditor.terrain.terrainData.size.x / paintTexture.width;

        static Color32 ToColor32(Color c) => new Color32(
            (byte)Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255f), (byte)Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255f),
            (byte)Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255f), (byte)Mathf.RoundToInt(Mathf.Clamp01(c.a) * 255f));

        static byte QuantizeFlowAngle(double dirX, double dirZ, out double qx, out double qz)
        {
            double a = Math.Atan2(dirX, dirZ);
            if (a < 0.0) a += 2.0 * Math.PI;
            int k = Math.Min(255, (int)Math.Round(a / (2.0 * Math.PI) * 255.0));
            double aq = k / 255.0 * 2.0 * Math.PI;
            qx = Math.Sin(aq);
            qz = Math.Cos(aq);
            return (byte)k;
        }

        static int WrapFlowPassSteps(double metres, int steps)
        {
            double f = metres / FlowPassPeriod;
            f -= Math.Floor(f);
            int k = (int)Math.Round(f * steps);
            return k >= steps ? k - steps : k;
        }

        static Color32 EncodeFlowPassTexel(double wx, double wz, double dirX, double dirZ, double t, double s)
        {
            byte r = QuantizeFlowAngle(dirX, dirZ, out double dx, out double dz);
            double tRel = t - (wx * dz - wz * dx);
            double sRel = s - (wx * dx + wz * dz);
            int t14 = WrapFlowPassSteps(tRel, FlowPassTSteps);
            int s10 = WrapFlowPassSteps(sRel, FlowPassSSteps);
            return new Color32(r, (byte)(t14 >> 6), (byte)(((t14 & 63) << 2) | (s10 >> 8)), (byte)(s10 & 255));
        }

        static Color32 FlowPassBaseTexel(Material mat)
        {
            float deg = FlowPassBaseAngleDeg(mat) * Mathf.Deg2Rad;
            return new Color32(QuantizeFlowAngle(Mathf.Sin(deg), Mathf.Cos(deg), out _, out _), 0, 0, 0);
        }

        static void BeginPass(Vector2 p, bool erase, Vector2 mouse = default)
        {
            if (passActive) FinishPass();
            passActive = true;
            passErase = erase;
            passSign = 0;
            passPaintedSegs = 0;
            passLastMouse = mouse;
            passSeedT = passRandom.NextDouble() * FlowPassPeriod;
            passSeedS = passRandom.NextDouble() * FlowPassPeriod;
            passPoints.Clear();
            passArcs.Clear();
            passPoints.Add(p);
            passArcs.Add(0.0);
        }

        static void DecidePassSign(Vector2 dragDir)
        {
            if (passFollowStroke)
                passSign = 1;
            else
            {
                var mat = paintEditor.terrain.materialTemplate;
                float fa = mat != null && mat.HasProperty("_SnowFlowFoldAngle") ? mat.GetFloat("_SnowFlowFoldAngle") * Mathf.Deg2Rad : 0f;
                float oq = mat != null && mat.HasProperty("_SnowFlowTexAngle")
                    ? Mathf.Round(mat.GetFloat("_SnowFlowTexAngle") / 90f) * (Mathf.PI * 0.5f) : 0f;
                float oc = Mathf.Round(Mathf.Cos(oq)), os = Mathf.Round(Mathf.Sin(oq));
                var texDir = new Vector2(dragDir.x * oc + dragDir.y * os, dragDir.y * oc - dragDir.x * os);
                var foldRef = new Vector2(Mathf.Sin(fa), Mathf.Cos(fa));
                float side = Vector2.Dot(texDir, foldRef);
                if (Mathf.Abs(side) < PassFoldDeadZone && hasLastPassDir)
                    passSign = Vector2.Dot(dragDir, lastPassStoredDir) >= 0f ? 1 : -1;
                else
                    passSign = side >= 0f ? 1 : -1;
            }
            if (flowReverseHeld) passSign = -passSign;
            if (dragDir.sqrMagnitude > 0.5f)
            {
                lastPassStoredDir = dragDir * passSign;
                hasLastPassDir = true;
            }
        }

        static Vector2 PassSegDir(int i) => (passPoints[i + 1] - passPoints[i]).normalized;

        static Vector2 PassVertexTangent(int i)
        {
            int last = passPoints.Count - 1;
            if (i <= 0) return PassSegDir(0);
            if (i >= last) return PassSegDir(last - 1);
            Vector2 t = PassSegDir(i - 1) + PassSegDir(i);
            return t.sqrMagnitude > 1e-8f ? t.normalized : PassSegDir(i);
        }

        static void AddPassPoint(Vector2 p, bool erase, Vector2 mouse)
        {
            if (!passActive) { BeginPass(p, erase, mouse); return; }
            passErase = erase;
            float r = PassRadiusWorld();
            float texel = paintEditor.terrain.terrainData.size.x / paintTexture2.width;
            float step = Mathf.Max(texel * 1.5f, r * 0.25f);
            Vector2 last = passPoints[passPoints.Count - 1];
            float len = (p - last).magnitude;
            if (len < step) return;
            if (len < r && (mouse - passLastMouse).magnitude < StrokeDirMinPixels) return;
            passLastMouse = mouse;

            lastFlowDir = (p - last) / len;
            passPoints.Add(p);
            passArcs.Add(passArcs[passArcs.Count - 1] + len);

            if (passSign == 0)
            {
                Vector2 chord = p - passPoints[0];
                if (chord.magnitude < r * PassSignChordRadii) return;
                DecidePassSign(chord.normalized);
            }

            int n = passPoints.Count;
            for (; passPaintedSegs <= n - 3; passPaintedSegs++)
            {
                int i = passPaintedSegs;
                PaintPassSegment(passPoints[i], passPoints[i + 1], PassVertexTangent(i), PassVertexTangent(i + 1),
                    passArcs[i], i == 0, false, erase);
            }
        }

        static void FinishPass()
        {
            if (passActive && paintEditor != null && paintEditor.terrain != null
                && paintTexture != null && paintTexture2 != null && passPoints.Count >= 2)
            {
                if (passSign == 0)
                    DecidePassSign((passPoints[passPoints.Count - 1] - passPoints[0]).normalized);
                int lastSeg = passPoints.Count - 2;
                for (int i = passPaintedSegs; i <= lastSeg; i++)
                    PaintPassSegment(passPoints[i], passPoints[i + 1], PassVertexTangent(i), PassVertexTangent(i + 1),
                        passArcs[i], i == 0, i == lastSeg, passErase);
            }
            passActive = false;
            passPaintedSegs = 0;
            passPoints.Clear();
            passArcs.Clear();
        }

        static void PaintPassLine(Vector2 a, Vector2 b, bool erase)
        {
            BeginPass(a, erase);
            Vector2 d = b - a;
            if (d.sqrMagnitude > 1e-6f)
            {
                lastFlowDir = d.normalized;
                DecidePassSign(lastFlowDir);
                PaintPassSegment(a, b, lastFlowDir, lastFlowDir, 0.0, true, true, erase);
            }
            passActive = false;
            passPoints.Clear();
            passArcs.Clear();
        }

        static float Cross2(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        static void PaintPassSegment(Vector2 a, Vector2 b, Vector2 ta, Vector2 tb, double arcAtA,
            bool startCap, bool endCap, bool erase)
        {
            var terrain = paintEditor.terrain;
            Vector3 tp = terrain.transform.position;
            Vector3 size = terrain.terrainData.size;
            int W = paintTexture2.width, H = paintTexture2.height;
            float R = PassRadiusWorld();
            float R2 = R * R;

            Vector2 f = b - a;
            float L = f.magnitude;
            if (L < 1e-4f) return;
            Vector2 na = new Vector2(ta.y, -ta.x);
            Vector2 nb = new Vector2(tb.y, -tb.x);
            Vector2 g = nb - na;
            int sg = passSign != 0 ? passSign : 1;

            float minX = Mathf.Min(a.x, b.x) - R, maxX = Mathf.Max(a.x, b.x) + R;
            float minZ = Mathf.Min(a.y, b.y) - R, maxZ = Mathf.Max(a.y, b.y) + R;
            int x0 = Mathf.Clamp(Mathf.FloorToInt((minX - tp.x) / size.x * W - 0.5f), 0, W - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((maxX - tp.x) / size.x * W - 0.5f), 0, W - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt((1f - (maxZ - tp.z) / size.z) * H - 0.5f), 0, H - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt((1f - (minZ - tp.z) / size.z) * H - 0.5f), 0, H - 1);
            if (x0 > x1 || y0 > y1) return;
            int bw = x1 - x0 + 1, bh = y1 - y0 + 1;

            var src = paintTexture2.GetPixels(x0, y0, bw, bh);
            var px32 = new Color32[src.Length];
            for (int i = 0; i < src.Length; i++)
                px32[i] = ToColor32(src[i]);

            var mat = terrain.materialTemplate;
            Color32 baseTexel = FlowPassBaseTexel(mat);

            float hxg = Cross2(na, g), hxf = Cross2(na, f);

            for (int py = y0; py <= y1; py++)
            {
                double wz = tp.z + (1.0 - (py + 0.5) / H) * size.z;
                for (int px = x0; px <= x1; px++)
                {
                    double wx = tp.x + (px + 0.5) / W * size.x;
                    var e = new Vector2((float)(wx - a.x), (float)(wz - a.y));

                    float across, along;
                    Vector2 dir;
                    if (Vector2.Dot(e, ta) < 0f)
                    {
                        if (!startCap || e.sqrMagnitude > R2) continue;
                        across = Vector2.Dot(e, na);
                        along = Vector2.Dot(e, ta);
                        dir = ta;
                    }
                    else
                    {
                        Vector2 eb = new Vector2((float)(wx - b.x), (float)(wz - b.y));
                        if (Vector2.Dot(eb, tb) > 0f)
                        {
                            if (!endCap || eb.sqrMagnitude > R2) continue;
                            across = Vector2.Dot(eb, nb);
                            along = L + Vector2.Dot(eb, tb);
                            dir = tb;
                        }
                        else
                        {
                            float a2 = -hxg;
                            float a1 = Cross2(e, g) - hxf;
                            float a0 = Cross2(e, f);
                            float bb;
                            if (Mathf.Abs(a2) < 1e-7f * (Mathf.Abs(a1) + 1e-6f))
                            {
                                if (Mathf.Abs(a1) < 1e-9f) continue;
                                bb = -a0 / a1;
                            }
                            else
                            {
                                float disc = a1 * a1 - 4f * a2 * a0;
                                if (disc < 0f) continue;
                                float qq = -0.5f * (a1 + Mathf.Sign(a1) * Mathf.Sqrt(disc));
                                float r1 = qq / a2;
                                float r2 = Mathf.Abs(qq) > 1e-12f ? a0 / qq : r1;
                                bb = Mathf.Abs(r1) < Mathf.Abs(r2) ? r1 : r2;
                            }
                            if (Mathf.Abs(bb) > R) continue;
                            Vector2 fu = f + bb * g;
                            float u = Vector2.Dot(e - bb * na, fu) / Mathf.Max(fu.sqrMagnitude, 1e-12f);
                            if (u < -1e-4f || u > 1f + 1e-4f) continue;
                            across = bb;
                            along = Mathf.Clamp01(u) * L;
                            dir = Vector2.Lerp(ta, tb, Mathf.Clamp01(u)).normalized;
                        }
                    }
                    if (Mathf.Abs(across) > R) continue;

                    int idx = (py - y0) * bw + (px - x0);
                    if (erase)
                    {
                        px32[idx] = baseTexel;
                        continue;
                    }
                    double t = passSeedT + sg * (double)across;
                    double s = passSeedS + sg * (arcAtA + along);
                    px32[idx] = EncodeFlowPassTexel(wx, wz, sg * dir.x, sg * dir.y, t, s);
                }
            }

            paintTexture2.SetPixels32(x0, y0, bw, bh, px32);
            paintTexture2.Apply();

            mat.SetTexture("_SnowMask2", paintTexture2);
            ApplyFlowFlags(mat);
            terrain.materialTemplate = mat;
        }

        static bool FlowMaskIsLegacy(Texture2D tex)
        {
            if (tex == null || !tex.isReadable) return false;
            if (tex == _flowLegacyCheckedTex) return _flowLegacyResult;
            _flowLegacyCheckedTex = tex;
            var px = tex.GetPixels32();
            byte r0 = px.Length > 0 ? px[0].r : (byte)0;
            bool varies = false, hasPass = false;
            for (int i = 0; i < px.Length; i += 61)
            {
                var c = px[i];
                if (c.g != 0 || c.b != 0 || c.a != 0) { hasPass = true; break; }
                if (c.r != r0) varies = true;
            }
            _flowLegacyResult = varies && !hasPass;
            return _flowLegacyResult;
        }

        static void ResetFlowForPasses(BetterTerrainEditor editor)
        {
            var mat = editor.terrain != null ? editor.terrain.materialTemplate : null;
            var tex = mat != null && mat.HasProperty("_SnowMask2") ? mat.GetTexture("_SnowMask2") as Texture2D : null;
            if (tex == null || !tex.isReadable)
            {
                Debug.LogError("[BetterTerrainEditor] SnowMask2 must exist and be readable to reset it for passes.");
                return;
            }
            Undo.RegisterCompleteObjectUndo(tex, "Reset Flow For Passes");
            var c = FlowPassBaseTexel(mat);
            var px = new Color32[tex.width * tex.height];
            for (int i = 0; i < px.Length; i++)
                px[i] = c;
            tex.SetPixels32(px);
            tex.Apply();
            EditorUtility.SetDirty(tex);

            Undo.RecordObject(mat, "Reset Flow For Passes");
            if (mat.HasProperty("_FlowPassMode")) mat.SetFloat("_FlowPassMode", 1f);
            ApplyFlowFlags(mat);
            editor.terrain.materialTemplate = mat;
            EditorUtility.SetDirty(editor.terrain);
            if (flowPainted != null)
                System.Array.Clear(flowPainted, 0, flowPainted.Length);
            _flowLegacyCheckedTex = null;
            Debug.Log($"[BetterTerrainEditor] SnowMask2 '{tex.name}' reset for groomer passes (base direction {FlowPassBaseAngleDeg(mat):F0}°).", tex);
        }

        static int SmoothKernel(int brushR) => Mathf.Clamp(brushR / 6, 1, 12);

        static float[] BoxBlur(float[] src, int w, int h, int k)
        {
            var tmp = new float[src.Length];
            var prefixRow = new float[w + 1];
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++) prefixRow[x + 1] = prefixRow[x] + src[row + x];
                for (int x = 0; x < w; x++)
                {
                    int a = Mathf.Max(0, x - k), b = Mathf.Min(w - 1, x + k);
                    tmp[row + x] = (prefixRow[b + 1] - prefixRow[a]) / (b - a + 1);
                }
            }
            var dst = new float[src.Length];
            var prefixCol = new float[h + 1];
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++) prefixCol[y + 1] = prefixCol[y] + tmp[y * w + x];
                for (int y = 0; y < h; y++)
                {
                    int a = Mathf.Max(0, y - k), b = Mathf.Min(h - 1, y + k);
                    dst[y * w + x] = (prefixCol[b + 1] - prefixCol[a]) / (b - a + 1);
                }
            }
            return dst;
        }

        static void SmoothPowderAt(float u, float v)
        {
            int texW = paintTexture.width;
            int texH = paintTexture.height;

            int cx = Mathf.RoundToInt(u * texW);
            int cy = Mathf.RoundToInt((1f - v) * texH);
            int r = Mathf.CeilToInt(paintBrushSize);
            int k = SmoothKernel(r);

            int x0 = Mathf.Max(cx - r - k, 0);
            int x1 = Mathf.Min(cx + r + k, texW - 1);
            int y0 = Mathf.Max(cy - r - k, 0);
            int y1 = Mathf.Min(cy + r + k, texH - 1);
            if (x0 > x1 || y0 > y1) return;
            int w = x1 - x0 + 1, h = y1 - y0 + 1;

            var pixels = paintTexture.GetPixels(x0, y0, w, h);
            var alpha = new float[w * h];
            for (int i = 0; i < alpha.Length; i++) alpha[i] = pixels[i].a;
            var blurred = BoxBlur(alpha, w, h, k);

            for (int py = Mathf.Max(cy - r, y0); py <= Mathf.Min(cy + r, y1); py++)
            {
                for (int px = Mathf.Max(cx - r, x0); px <= Mathf.Min(cx + r, x1); px++)
                {
                    float dx = px - cx;
                    float dy = py - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > r) continue;

                    float t = dist / r;
                    float falloff = Mathf.Clamp01((1f - t) / (1f - paintHardness + 0.001f));
                    float strength = falloff * paintOpacity;

                    int idx = (py - y0) * w + (px - x0);
                    Color c = pixels[idx];
                    c.a = Mathf.Lerp(c.a, blurred[idx], strength);
                    pixels[idx] = c;
                }
            }

            paintTexture.SetPixels(x0, y0, w, h, pixels);
            paintTexture.Apply();

            var mat = paintEditor.terrain.materialTemplate;
            mat.SetTexture("_SnowMask", paintTexture);
            paintEditor.terrain.materialTemplate = mat;
            _powderCheckedTex = null;
        }

        static void SmoothFlowAt(float u, float v)
        {
            if (paintTexture2 == null) return;

            int texW = paintTexture2.width;
            int texH = paintTexture2.height;
            if (flowPainted == null || flowPainted.Length != texW * texH)
                flowPainted = new float[texW * texH];

            int cx = Mathf.RoundToInt(u * texW);
            int cy = Mathf.RoundToInt((1f - v) * texH);
            int r = Mathf.CeilToInt(paintBrushSize);
            int k = SmoothKernel(r);

            int x0 = Mathf.Max(cx - r - k, 0);
            int x1 = Mathf.Min(cx + r + k, texW - 1);
            int y0 = Mathf.Max(cy - r - k, 0);
            int y1 = Mathf.Min(cy + r + k, texH - 1);
            if (x0 > x1 || y0 > y1) return;
            int w = x1 - x0 + 1, h = y1 - y0 + 1;

            var pixels = paintTexture2.GetPixels(x0, y0, w, h);
            var vx = new float[w * h];
            var vy = new float[w * h];
            for (int i = 0; i < pixels.Length; i++)
            {
                Vector2 d = DecodeFlowAngle(pixels[i].r);
                vx[i] = d.x;
                vy[i] = d.y;
            }
            var bx = BoxBlur(vx, w, h, k);
            var by = BoxBlur(vy, w, h, k);

            for (int py = Mathf.Max(cy - r, y0); py <= Mathf.Min(cy + r, y1); py++)
            {
                for (int px = Mathf.Max(cx - r, x0); px <= Mathf.Min(cx + r, x1); px++)
                {
                    float dx = px - cx;
                    float dy = py - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > r) continue;

                    float t = dist / r;
                    float falloff = Mathf.Clamp01((1f - t) / (1f - paintHardness + 0.001f));
                    float strength = falloff * paintOpacity;

                    int idx = (py - y0) * w + (px - x0);
                    var avg = new Vector2(bx[idx], by[idx]);
                    if (avg.sqrMagnitude < 1e-6f) continue;

                    Color c = pixels[idx];
                    c.r = EncodeFlowAngle(RotateTowards(DecodeFlowAngle(c.r), avg.normalized, strength));
                    pixels[idx] = c;
                    int gi = py * texW + px;
                    flowPainted[gi] = Mathf.Max(flowPainted[gi], strength);
                }
            }

            paintTexture2.SetPixels(x0, y0, w, h, pixels);
            paintTexture2.Apply();

            var mat = paintEditor.terrain.materialTemplate;
            mat.SetTexture("_SnowMask2", paintTexture2);
            ApplyFlowFlags(mat);
            paintEditor.terrain.materialTemplate = mat;
        }

        static void ApplyFlowFlags(Material mat)
        {
            if (mat.HasProperty("_FlowFromMask2")) mat.SetFloat("_FlowFromMask2", 1f);
            if (mat.HasProperty("_SnowFlowEnabled")) mat.SetFloat("_SnowFlowEnabled", 1f);
        }

        static void SmoothFlowField(Vector2[] field, int w, int h, int passes, float[] protect)
        {
            var tmp = new Vector2[field.Length];
            var src = field;
            var dst = tmp;
            for (int p = 0; p < passes; p++)
            {
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        Vector2 sum = Vector2.zero;
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            int ny = Mathf.Clamp(y + dy, 0, h - 1);
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = Mathf.Clamp(x + dx, 0, w - 1);
                                sum += src[ny * w + nx];
                            }
                        }
                        Vector2 avg = sum / 9f;
                        if (avg.sqrMagnitude > 1e-8f) avg.Normalize();
                        else avg = src[y * w + x];
                        int i = y * w + x;
                        float pm = protect != null ? protect[i] : 0f;
                        dst[i] = Vector2.Lerp(avg, src[i], pm);
                    }
                }
                var swap = src; src = dst; dst = swap;
            }
            if (src != field)
                System.Array.Copy(src, field, field.Length);
        }

        static Vector2 SampleFlowFieldBilinear(Vector2[] field, int res, float u, float v)
        {
            float fx = Mathf.Clamp01(u) * (res - 1);
            float fy = Mathf.Clamp01(v) * (res - 1);
            int ix = (int)fx, iy = (int)fy;
            int ix1 = Mathf.Min(ix + 1, res - 1), iy1 = Mathf.Min(iy + 1, res - 1);
            float tx = fx - ix, ty = fy - iy;
            Vector2 a = Vector2.Lerp(field[iy * res + ix], field[iy * res + ix1], tx);
            Vector2 b = Vector2.Lerp(field[iy1 * res + ix], field[iy1 * res + ix1], tx);
            Vector2 d = Vector2.Lerp(a, b, ty);
            return d.sqrMagnitude > 1e-8f ? d.normalized : new Vector2(0f, 1f);
        }

        static void AutoGenerateFlow(BetterTerrainEditor editor)
        {
            var tex = paintTexture2;
            if (tex == null || editor == null || editor.terrain == null) return;

            Undo.RegisterCompleteObjectUndo(tex, "Auto Generate Flow");

            var td = editor.terrain.terrainData;
            var terrainSize = td.size;
            int W = Mathf.Min(1024, tex.width);
            var field = new Vector2[W * W];
            float e = 1f / W;
            for (int y = 0; y < W; y++)
            {
                float v = y / (float)(W - 1);
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)(W - 1);
                    float hL = td.GetInterpolatedHeight(Mathf.Clamp01(u - e), v);
                    float hR = td.GetInterpolatedHeight(Mathf.Clamp01(u + e), v);
                    float hD = td.GetInterpolatedHeight(u, Mathf.Clamp01(v - e));
                    float hU = td.GetInterpolatedHeight(u, Mathf.Clamp01(v + e));
                    Vector2 downhill = new Vector2((hL - hR) / terrainSize.x, (hD - hU) / terrainSize.z);
                    field[y * W + x] = downhill.sqrMagnitude > 1e-16f ? downhill.normalized : new Vector2(0f, 1f);
                }
            }

            int scaledPasses = Mathf.RoundToInt(flowSmoothing * (W / 512f) * (W / 512f));
            SmoothFlowField(field, W, W, scaledPasses, null);

            int tw = tex.width, th = tex.height;
            var pixels = tex.GetPixels();
            for (int ty = 0; ty < th; ty++)
            {
                float vTerr = 1f - ty / (float)(th - 1);
                for (int tx = 0; tx < tw; tx++)
                {
                    float u = tx / (float)(tw - 1);
                    int idx = ty * tw + tx;
                    var c = pixels[idx];
                    c.r = EncodeFlowAngle(SampleFlowFieldBilinear(field, W, u, vTerr));
                    pixels[idx] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();

            if (flowPainted != null)
                System.Array.Clear(flowPainted, 0, flowPainted.Length);

            ApplyFlowFlags(editor.terrain.materialTemplate);
            EditorUtility.SetDirty(tex);
            SceneView.RepaintAll();
        }

        static void ReSmoothFlow(BetterTerrainEditor editor)
        {
            var tex = paintTexture2;
            if (tex == null) return;

            Undo.RegisterCompleteObjectUndo(tex, "Re-Smooth Flow");

            int w = tex.width, h = tex.height;
            var pixels = tex.GetPixels();
            var field = new Vector2[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
                field[i] = DecodeFlowAngle(pixels[i].r);

            float[] protect = flowPainted != null && flowPainted.Length == field.Length ? flowPainted : null;
            SmoothFlowField(field, w, h, Mathf.Max(1, flowSmoothing), protect);

            for (int i = 0; i < pixels.Length; i++)
            {
                var c = pixels[i];
                c.r = EncodeFlowAngle(field[i]);
                pixels[i] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply();
            EditorUtility.SetDirty(tex);
            SceneView.RepaintAll();
        }

        static void CreateSnowMaskTexture(BetterTerrainEditor editor)
        {
            int resolution = editor.terrain.terrainData.heightmapResolution;
            var tex = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false, true);
            tex.name = editor.terrain.name + "_SnowMask";
            tex.wrapMode = TextureWrapMode.Clamp;

            var pixels = new Color[resolution * resolution];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color(1f, 0f, 0f, 0f);
            tex.SetPixels(pixels);
            tex.Apply();

            string terrainPath = AssetDatabase.GetAssetPath(editor.terrain.terrainData);
            string dir = string.IsNullOrEmpty(terrainPath)
                ? "Assets"
                : System.IO.Path.GetDirectoryName(terrainPath);
            string assetPath = AssetDatabase.GenerateUniqueAssetPath(dir + "/" + tex.name + ".asset");
            AssetDatabase.CreateAsset(tex, assetPath);
            AssetDatabase.SaveAssets();

            var mat = editor.terrain.materialTemplate;
            Undo.RecordObject(mat, "Assign SnowMask");
            mat.SetTexture("_SnowMask", tex);
            if (mat.HasProperty("_UseMasks"))
                mat.SetFloat("_UseMasks", 1f);
            if (mat.HasProperty("_SnowMask4Channel"))
                mat.SetFloat("_SnowMask4Channel", 1f);
            editor.terrain.materialTemplate = mat;
            EditorUtility.SetDirty(editor.terrain);

            AssignMaskToExporterChunk(editor, tex, isMask2: false);

            Debug.Log($"[BetterTerrainEditor] Created SnowMask at {assetPath}");
        }

        static void CreateSnowMask2Texture(BetterTerrainEditor editor)
        {
            int resolution = editor.terrain.terrainData.heightmapResolution;
            var tex = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false, true);
            tex.name = editor.terrain.name + "_SnowMask2";
            tex.wrapMode = TextureWrapMode.Clamp;

            var pixels = new Color[resolution * resolution];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color(0f, 0f, 0f, 0f);
            tex.SetPixels(pixels);
            tex.Apply();

            string terrainPath = AssetDatabase.GetAssetPath(editor.terrain.terrainData);
            string dir = string.IsNullOrEmpty(terrainPath)
                ? "Assets"
                : System.IO.Path.GetDirectoryName(terrainPath);
            string assetPath = AssetDatabase.GenerateUniqueAssetPath(dir + "/" + tex.name + ".asset");
            AssetDatabase.CreateAsset(tex, assetPath);
            AssetDatabase.SaveAssets();

            var mat = editor.terrain.materialTemplate;
            Undo.RecordObject(mat, "Assign SnowMask2");
            mat.SetTexture("_SnowMask2", tex);
            ApplyFlowFlags(mat);
            editor.terrain.materialTemplate = mat;
            EditorUtility.SetDirty(editor.terrain);

            AssignMask2ToExporterChunk(editor, tex);

            if (painting && paintEditor == editor)
                paintTexture2 = tex;

            Debug.Log($"[BetterTerrainEditor] Created SnowMask2 at {assetPath}");
        }

        static bool IsMaskSRGB(Texture2D tex) =>
            tex != null && UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsSRGBFormat(tex.graphicsFormat);

        static void FixMaskColorSpace(Material mat, string prop)
        {
            var tex = mat.GetTexture(prop) as Texture2D;
            if (tex == null || !tex.isReadable)
            {
                Debug.LogError("[BetterTerrainEditor] Mask must exist and be readable to fix its color space.");
                return;
            }
            var pixels = tex.GetPixels();
            var fixedTex = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false, true);
            fixedTex.name = tex.name;
            fixedTex.SetPixels(pixels);
            fixedTex.Apply();
            Undo.RegisterCompleteObjectUndo(tex, "Fix Mask Color Space");
            EditorUtility.CopySerialized(fixedTex, tex);
            UnityEngine.Object.DestroyImmediate(fixedTex);
            EditorUtility.SetDirty(tex);
            AssetDatabase.SaveAssets();
            Debug.Log($"[BetterTerrainEditor] '{tex.name}' is now Linear (was sRGB); pixel data unchanged.", tex);
        }

        static void AssignMask2ToExporterChunk(BetterTerrainEditor editor, Texture2D tex)
            => AssignMaskToExporterChunk(editor, tex, isMask2: true);

        static void AssignMaskToExporterChunk(BetterTerrainEditor editor, Texture2D tex, bool isMask2)
        {
            var exporter = editor.GetComponentInParent<MapExporter>();
            if (exporter == null)
            {
                Debug.LogWarning($"[BetterTerrainEditor] No MapExporter above terrain '{editor.terrain.name}' — the new mask was not registered in any export chunk.", editor.terrain);
                return;
            }

            Undo.RecordObject(exporter, "Assign Mask to Chunk");
            exporter.chunks ??= new List<MapTerrainChunk>();
            MapTerrainChunk chunk = null;
            foreach (var c in exporter.chunks)
                if (c.terrain == editor.terrain) { chunk = c; break; }
            if (chunk == null)
            {
                chunk = new MapTerrainChunk { terrain = editor.terrain };
                exporter.chunks.Add(chunk);
                Debug.Log($"[BetterTerrainEditor] Added export chunk for terrain '{editor.terrain.name}'.", exporter);
            }
            if (isMask2) chunk.snowMask2 = tex;
            else chunk.snowMask = tex;
            EditorUtility.SetDirty(exporter);
        }

        static bool IsMask4Channel(BetterTerrainEditor editor)
        {
            var mat = editor.terrain != null ? editor.terrain.materialTemplate : null;
            return mat != null && mat.HasProperty("_SnowMask4Channel") && mat.GetFloat("_SnowMask4Channel") > 0.5f;
        }

        static void ConvertSnowMaskTo4Channel(BetterTerrainEditor editor)
        {
            var mat = editor.terrain.materialTemplate;
            var tex = mat.GetTexture("_SnowMask") as Texture2D;
            if (tex == null) return;

            Undo.RegisterCompleteObjectUndo(tex, "Convert SnowMask to 4-Channel");

            var pixels = tex.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color(pixels[i].r, 0f, 0f, 0f);
            tex.SetPixels(pixels);
            tex.Apply();

            if (mat.HasProperty("_SnowMask4Channel"))
                mat.SetFloat("_SnowMask4Channel", 1f);

            EditorUtility.SetDirty(tex);
            EditorUtility.SetDirty(editor.terrain);
        }

        static bool MaskHasPowder(Material mat)
        {
            var tex = mat != null ? mat.GetTexture("_SnowMask") as Texture2D : null;
            if (tex == null || !tex.isReadable) return false;
            if (tex != _powderCheckedTex)
            {
                _powderCheckedTex = tex;
                _powderCheckedHasPowder = false;
                var px = tex.GetPixels32();
                for (int i = 0; i < px.Length; i += 32)
                    if (px[i].a > 5) { _powderCheckedHasPowder = true; break; }
            }
            return _powderCheckedHasPowder;
        }

        static bool ConvertLegacyMask(BetterTerrainEditor editor)
        {
            var mat = editor.terrain != null ? editor.terrain.materialTemplate : null;
            var tex = mat != null ? mat.GetTexture("_SnowMask") as Texture2D : null;
            if (tex == null)
            {
                Debug.LogError("[BetterTerrainEditor] No _SnowMask texture to convert.");
                return false;
            }

            var maskPath = AssetDatabase.GetAssetPath(tex);
            if (!string.IsNullOrEmpty(maskPath) && AssetImporter.GetAtPath(maskPath) is TextureImporter maskImporter)
            {
                bool changed = false;
                if (!maskImporter.isReadable) { maskImporter.isReadable = true; changed = true; }
                if (maskImporter.textureCompression != TextureImporterCompression.Uncompressed)
                { maskImporter.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (changed)
                {
                    maskImporter.SaveAndReimport();
                    tex = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
                    mat.SetTexture("_SnowMask", tex);
                }
            }

            if (!tex.isReadable)
            {
                Debug.LogError($"[BetterTerrainEditor] SnowMask '{tex.name}' must be readable — enable Read/Write in its import settings.");
                return false;
            }

            Undo.RegisterCompleteObjectUndo(tex, "Convert Legacy SnowMask");

            var pixels = tex.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color(pixels[i].r, pixels[i].g, pixels[i].b, 0f);
            tex.SetPixels(pixels);
            tex.Apply();

            if (mat.HasProperty("_SnowMask4Channel")) mat.SetFloat("_SnowMask4Channel", 1f);
            if (mat.HasProperty("_UseMasks")) mat.SetFloat("_UseMasks", 1f);

            EditorUtility.SetDirty(tex);
            EditorUtility.SetDirty(editor.terrain);
            _powderCheckedTex = null;
            Debug.Log($"[BetterTerrainEditor] Cleared powder on mask '{tex.name}' (kept snow + markings).", tex);
            return true;
        }

        static void InvertPowder(BetterTerrainEditor editor)
        {
            var mat = editor.terrain != null ? editor.terrain.materialTemplate : null;
            var tex = mat != null ? mat.GetTexture("_SnowMask") as Texture2D : null;
            if (tex == null)
            {
                Debug.LogError("[BetterTerrainEditor] No _SnowMask texture to invert.");
                return;
            }
            if (!tex.isReadable)
            {
                Debug.LogError($"[BetterTerrainEditor] SnowMask '{tex.name}' must be readable — enable Read/Write in its import settings.");
                return;
            }

            Undo.RegisterCompleteObjectUndo(tex, "Invert Powder");

            var pixels = tex.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
                pixels[i].a = 1f - pixels[i].a;
            tex.SetPixels(pixels);
            tex.Apply();

            if (mat.HasProperty("_SnowMask4Channel")) mat.SetFloat("_SnowMask4Channel", 1f);
            if (mat.HasProperty("_ThirdFromAlpha")) mat.SetFloat("_ThirdFromAlpha", 1f);

            EditorUtility.SetDirty(tex);
            EditorUtility.SetDirty(editor.terrain);
            _powderCheckedTex = null;
            Debug.Log($"[BetterTerrainEditor] Inverted powder (alpha) channel on mask '{tex.name}'.", tex);
        }

#if JIBBERS_MAPTOOLS_INTERNAL
        static void ConvertToPisteSnow(BetterTerrainEditor editor, Material template)
        {
            var terrain = editor.terrain;
            if (terrain == null || template == null) return;

            var current = terrain.materialTemplate;
            var instance = new Material(template) { name = template.name + " (Instance)" };

            if (current != null)
            {
                CarryTexture(current, instance, "_SnowMask");
                CarryTexture(current, instance, "_SnowMask2");
                CarryFloat(current, instance, "_SnowMask4Channel");
                CarryFloat(current, instance, "_UseMasks");
            }

            if (instance.HasProperty("_ThirdMaskTex")) instance.SetTexture("_ThirdMaskTex", Texture2D.blackTexture);
            if (instance.HasProperty("_ThirdFlowEnabled")) instance.SetFloat("_ThirdFlowEnabled", 0f);
            if (instance.HasProperty("_SnowFlowEnabled")) instance.SetFloat("_SnowFlowEnabled", 0f);
            if (instance.HasProperty("_FlowFromMask2")) instance.SetFloat("_FlowFromMask2", 0f);
            if (instance.HasProperty("_ThirdFromAlpha")) instance.SetFloat("_ThirdFromAlpha", 0f);
            if (instance.HasProperty("_SnowMask2") && instance.GetTexture("_SnowMask2") != null)
                ApplyFlowFlags(instance);

            Undo.RecordObject(terrain, "Convert to PisteSnow");
            terrain.materialTemplate = instance;
            EditorUtility.SetDirty(terrain);
            ConvertLegacyMask(editor);
            Debug.Log($"[BetterTerrainEditor] '{terrain.name}' → scene instance of '{template.name}'; carried SnowMask + flags, powder channel cleared.", terrain);
        }

        static void CarryTexture(Material from, Material to, string prop)
        {
            if (from.HasProperty(prop) && to.HasProperty(prop))
                to.SetTexture(prop, from.GetTexture(prop));
        }

        static void CarryFloat(Material from, Material to, string prop)
        {
            if (from.HasProperty(prop) && to.HasProperty(prop))
                to.SetFloat(prop, from.GetFloat(prop));
        }

        static void CarryVector(Material from, Material to, string prop)
        {
            if (from.HasProperty(prop) && to.HasProperty(prop))
                to.SetVector(prop, from.GetVector(prop));
        }

        static readonly string[] authoredTextures = { "_SnowMask", "_SnowMask2", "_ThirdMaskTex" };
        static readonly string[] authoredFloats =
        {
            "_UseMasks", "_SnowMask4Channel", "_ThirdFromAlpha", "_FlowFromMask2",
            "_SnowFlowEnabled", "_ThirdFlowEnabled", "_ThirdMaskTiling",
            "_FlowPassMode",
        };

        static void RefreshFromTemplate(BetterTerrainEditor editor, Material template)
        {
            var terrain = editor.terrain;
            if (terrain == null || template == null || terrain.materialTemplate == null) return;

            var current = terrain.materialTemplate;
            var instance = new Material(template) { name = template.name + " (Instance)" };

            foreach (var prop in authoredTextures)
                CarryTexture(current, instance, prop);
            foreach (var prop in authoredFloats)
                CarryFloat(current, instance, prop);

            Undo.RecordObject(terrain, "Update Material From Template");
            terrain.materialTemplate = instance;
            EditorUtility.SetDirty(terrain);
            Debug.Log($"[BetterTerrainEditor] '{terrain.name}' material refreshed from template '{template.name}' — masks + feature flags preserved, all other values now match the template.", terrain);
        }
#endif

        static bool IsAssetlessTerrainData(BetterTerrainEditor editor) =>
            editor.terrain != null
            && editor.terrain.terrainData != null
            && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(editor.terrain.terrainData));

        static bool IsAssetlessSnowMask(BetterTerrainEditor editor)
        {
            if (editor.terrain == null) return false;
            var mat = editor.terrain.materialTemplate;
            if (mat == null || !mat.HasProperty("_SnowMask")) return false;
            var tex = mat.GetTexture("_SnowMask") as Texture2D;
            if (tex == null) return false;
            return string.IsNullOrEmpty(AssetDatabase.GetAssetPath(tex));
        }

        static string FindBestSaveDir(BetterTerrainEditor editor)
        {
            if (editor.terrain != null && editor.terrain.terrainData != null)
            {
                string p = AssetDatabase.GetAssetPath(editor.terrain.terrainData);
                if (!string.IsNullOrEmpty(p)) return System.IO.Path.GetDirectoryName(p);
            }
            var scene = editor.gameObject.scene;
            if (scene.IsValid() && !string.IsNullOrEmpty(scene.path))
                return System.IO.Path.GetDirectoryName(scene.path);
            return "Assets";
        }

        static void SaveTerrainDataAsAsset(BetterTerrainEditor editor)
        {
            var data = editor.terrain.terrainData;
            string dir = FindBestSaveDir(editor);
            string baseName = string.IsNullOrEmpty(data.name) ? editor.terrain.name + "_TerrainData" : data.name;
            string path = AssetDatabase.GenerateUniqueAssetPath(dir + "/" + baseName + ".asset");
            AssetDatabase.CreateAsset(data, path);
            AssetDatabase.SaveAssets();
            EditorUtility.SetDirty(editor.terrain);
            Debug.Log($"[BetterTerrainEditor] Saved TerrainData to {path}");
        }

        static void SaveSnowMaskAsAsset(BetterTerrainEditor editor)
        {
            var mat = editor.terrain.materialTemplate;
            var tex = mat.GetTexture("_SnowMask") as Texture2D;
            string dir = FindBestSaveDir(editor);
            string baseName = string.IsNullOrEmpty(tex.name) ? editor.terrain.name + "_SnowMask" : tex.name;
            string path = AssetDatabase.GenerateUniqueAssetPath(dir + "/" + baseName + ".asset");
            AssetDatabase.CreateAsset(tex, path);
            AssetDatabase.SaveAssets();
            Debug.Log($"[BetterTerrainEditor] Saved SnowMask to {path}");
        }

        static int AnimCurveHash(AnimationCurve curve)
        {
            if (curve == null) return 0;
            unchecked
            {
                int h = 17;
                foreach (var k in curve.keys)
                {
                    h = h * 31 + k.time.GetHashCode();
                    h = h * 31 + k.value.GetHashCode();
                    h = h * 31 + k.inTangent.GetHashCode();
                    h = h * 31 + k.outTangent.GetHashCode();
                }
                return h;
            }
        }

        static int ComputeCurveHash(TerrainCurveInsert ins, BetterTerrainEditor editor)
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + ins.startX;
                h = h * 31 + ins.startY;
                h = h * 31 + ins.endX;
                h = h * 31 + ins.endY;
                h = h * 31 + ins.width.GetHashCode();
                h = h * 31 + ins.heightOverrides.GetHashCode();
                h = h * 31 + ins.repeats;
                h = h * 31 + ins.repeatScaling.GetHashCode();
                h = h * 31 + ins.repeatTransitionFade.GetHashCode();
                h = h * 31 + ins.crossSectionDepth.GetHashCode();
                h = h * 31 + ins.crossSectionSideFlatten.GetHashCode();
                h = h * 31 + ins.edgeBlend.GetHashCode();
                h = h * 31 + ins.edgeFalloff.GetHashCode();
                h = h * 31 + (int)ins.edgeBlendMode;
                h = h * 31 + ins.tiltDepth.GetHashCode();
                h = h * 31 + AnimCurveHash(ins.tiltCurve);
                h = h * 31 + AnimCurveHash(ins.curve);
                h = h * 31 + AnimCurveHash(ins.crossSection);
                if (editor.terrain != null)
                {
                    h = h * 31 + editor.terrain.transform.position.GetHashCode();
                    h = h * 31 + editor.terrain.terrainData.size.GetHashCode();
                }
                return h;
            }
        }

        static void BakeCurveCache(TerrainCurveInsert ins, BetterTerrainEditor editor,
            float idxToDist, Vector3 startWorld, Vector3 endWorld, int hash)
        {
            var a = startWorld;
            var b = endWorld;
            if (ins.heightOverrides.x != -1) a.y = editor.terrain.transform.position.y + ins.heightOverrides.x;
            if (ins.heightOverrides.y != -1) b.y = editor.terrain.transform.position.y + ins.heightOverrides.y;

            const int previewRes = 128;
            float[] baked = new float[previewRes];
            for (int i = 0; i < previewRes; i++)
                baked[i] = ins.curve.EvaluateRepeatedScaling((float)i / previewRes, ins.repeatScaling, ins.repeats);
            if (ins.repeatTransitionFade > 0 && ins.repeats > 1)
                BetterTerrainEditor.ApplyRepeatFade(baked, previewRes, ins.repeatScaling, ins.repeats, ins.repeatTransitionFade);

            var points = new Vector3[previewRes];
            for (int i = 0; i < previewRes; i++)
            {
                float t = (float)i / previewRes;
                var p = Vector3.Lerp(a, b, t);
                points[i] = new Vector3(p.x, Mathf.Lerp(a.y, b.y, 1 - baked[i]), p.z);
            }

            var fwd = (b - a).normalized;
            var right = Vector3.Cross(Vector3.up, fwd);
            float halfW = ins.width * 0.5f * idxToDist;
            float flatten = ins.crossSectionSideFlatten;

            Vector3[] leftEdge, rightEdge;
            if (flatten > 0)
            {
                leftEdge = new[] { a - right * halfW, b - right * halfW };
                rightEdge = new[] { a + right * halfW, b + right * halfW };
            }
            else
            {
                float edgeCrossL = ins.crossSection != null ? ins.crossSection.Evaluate(0f) * ins.crossSectionDepth : 0f;
                float edgeCrossR = ins.crossSection != null ? ins.crossSection.Evaluate(1f) * ins.crossSectionDepth : 0f;
                leftEdge = new Vector3[previewRes];
                rightEdge = new Vector3[previewRes];
                for (int i = 0; i < previewRes; i++)
                {
                    leftEdge[i] = points[i] - right * halfW + Vector3.up * edgeCrossL;
                    rightEdge[i] = points[i] + right * halfW + Vector3.up * edgeCrossR;
                }
            }

            Vector3[][] crossSections = null;
            if (ins.crossSection != null)
            {
                const int crossPreviews = 8;
                const int crossRes = 24;
                crossSections = new Vector3[crossPreviews + 1][];
                for (int ci = 0; ci <= crossPreviews; ci++)
                {
                    int idx = Mathf.Clamp(ci * previewRes / crossPreviews, 0, previewRes - 1);
                    float lt = (float)idx / previewRes;
                    float flatY = Mathf.Lerp(a.y, b.y, lt);
                    float curveY = points[idx].y;
                    var baseXZ = new Vector3(points[idx].x, 0, points[idx].z);
                    var section = new Vector3[crossRes + 1];
                    for (int j = 0; j <= crossRes; j++)
                    {
                        float ct = (float)j / crossRes;
                        float sf;
                        if (flatten <= 0) sf = 1f;
                        else
                        {
                            float ed = Mathf.Min(ct, 1f - ct);
                            float f = Mathf.Clamp01(ed / flatten);
                            sf = f * f * (3f - 2f * f);
                        }
                        float crossH = ins.crossSection.Evaluate(ct) * ins.crossSectionDepth;
                        float tiltVal = ins.tiltCurve != null ? ins.tiltCurve.Evaluate(lt) : 0f;
                        float tiltBias = tiltVal * ins.tiltDepth * (ct - 0.5f);
                        float h = Mathf.Lerp(flatY, curveY + crossH + tiltBias, sf);
                        float lateralOffset = (ct - 0.5f) * ins.width * idxToDist;
                        section[j] = baseXZ + right * lateralOffset + Vector3.up * h;
                    }
                    crossSections[ci] = section;
                }
            }

            ins.cache = new TerrainCurveInsert.PreviewCache
            {
                hash = hash,
                labelPos = (a + b) * 0.5f,
                mainLine = points,
                leftEdge = leftEdge,
                rightEdge = rightEdge,
                crossSections = crossSections,
            };
        }

        static void SetAllPreviews(BetterTerrainEditor editor, bool value)
        {
            Undo.RecordObject(editor, value ? "Show All Previews" : "Hide All Previews");
            if (editor.curveInserts != null) foreach (var ins in editor.curveInserts) if (ins != null) ins.drawPreview = value;
            if (editor.circleInserts != null) foreach (var ins in editor.circleInserts) if (ins != null) ins.drawPreview = value;
            if (editor.meshInserts != null) foreach (var ins in editor.meshInserts) if (ins != null) ins.drawPreview = value;
            if (editor.copyInserts != null) foreach (var ins in editor.copyInserts) if (ins != null) ins.drawPreview = value;
            if (editor.paintInserts != null) foreach (var ins in editor.paintInserts) if (ins != null) ins.drawPreview = value;
            EditorUtility.SetDirty(editor);
            SceneView.RepaintAll();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            DrawCurveLockGUI();
            SyncCurveLocks();
            curveList.DoLayoutList();
            SyncCurveLocks();
            EditorGUILayout.Space(4);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("circleOnTerrain"),
                new GUIContent("Circles: Curve On Terrain",
                    "On: a circle adds its radial curve on top of the existing ground, shifted so the rim stays on the ground. " +
                    "The result is the curve exactly as drawn. heightOverride, Normal, edgeBlend and edgeFalloff are not used. " +
                    "Each Apply adds the shape again: undo before applying a second time.\n" +
                    "Off: plane (heightOverride + Normal) + curve, blended into the ground by edgeBlend."));
            circleList.DoLayoutList();
            EditorGUILayout.Space(4);
            meshList.DoLayoutList();
            EditorGUILayout.Space(4);
            copyList.DoLayoutList();
            EditorGUILayout.Space(4);
            paintList.DoLayoutList();

            serializedObject.ApplyModifiedProperties();

            editor = (BetterTerrainEditor)target;

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Show All Previews")) SetAllPreviews(editor, true);
            if (GUILayout.Button("Hide All Previews")) SetAllPreviews(editor, false);
            EditorGUILayout.EndHorizontal();

#if JIBBERS_MAPTOOLS_INTERNAL
            if (editor.terrain != null)
            {
                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("Internal", EditorStyles.boldLabel);

                if (pisteTemplate == null)
                {
                    var guid = EditorPrefs.GetString(PisteTemplatePrefKey, "");
                    if (!string.IsNullOrEmpty(guid))
                        pisteTemplate = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                }

                EditorGUI.BeginChangeCheck();
                pisteTemplate = (Material)EditorGUILayout.ObjectField("PisteSnow Template", pisteTemplate, typeof(Material), false);
                if (EditorGUI.EndChangeCheck())
                    EditorPrefs.SetString(PisteTemplatePrefKey,
                        pisteTemplate != null ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(pisteTemplate)) : "");

                EditorGUI.BeginDisabledGroup(pisteTemplate == null);
                var currentMat = editor.terrain.materialTemplate;
                bool sameShader = pisteTemplate != null && currentMat != null && currentMat.shader == pisteTemplate.shader;
                if (sameShader)
                {
                    if (GUILayout.Button(new GUIContent("Update Material From Template",
                        "New scene instance with the template's current values. Keeps this terrain's authored data: masks (SnowMask/SnowMask2/legacy powder+flow maps) and feature flags. Does NOT touch the powder alpha channel.")))
                        RefreshFromTemplate(editor, pisteTemplate);
                }
                else
                {
                    if (GUILayout.Button(new GUIContent("Convert to PisteSnow",
                        "Replaces this terrain's material with a scene instance of the template; carries SnowMask + flags, starts powder OFF and clears the powder (alpha) channel.")))
                        ConvertToPisteSnow(editor, pisteTemplate);
                }
                EditorGUI.EndDisabledGroup();
                if (pisteTemplate == null)
                    EditorGUILayout.HelpBox("Assign a Custom/PisteSnow template material. Same-shader terrains get 'Update From Template' (refresh values, keep authored masks); other materials get 'Convert to PisteSnow'.", MessageType.Info);
            }
#endif

            if (editor.terrain != null && editor.terrain.materialTemplate != null
                && !editor.terrain.materialTemplate.name.Contains("(Instance)"))
            {
                EditorGUILayout.Space(8);
                if (GUILayout.Button("Create Instanced Material"))
                {
                    var instance = new Material(editor.terrain.materialTemplate);
                    instance.name = editor.terrain.materialTemplate.name + " (Instance)";
                    Undo.RecordObject(editor.terrain, "Create Instanced Material");
                    editor.terrain.materialTemplate = instance;
                    EditorUtility.SetDirty(editor.terrain);
                }
            }

            if (editor.terrain != null && editor.terrain.materialTemplate != null
                && editor.terrain.materialTemplate.name.Contains("(Instance)")
                && editor.terrain.materialTemplate.HasProperty("_SnowMask"))
            {
                var maskTex = editor.terrain.materialTemplate.GetTexture("_SnowMask");
                if (maskTex == null)
                {
                    EditorGUILayout.Space(8);
                    if (GUILayout.Button("Create SnowMask Texture"))
                        CreateSnowMaskTexture(editor);
                }
                else if (!IsMask4Channel(editor))
                {
                    EditorGUILayout.Space(8);
                    if (GUILayout.Button("Convert SnowMask to 4-Channel"))
                        ConvertSnowMaskTo4Channel(editor);
                }
                else if (editor.terrain.materialTemplate.HasProperty("_SnowMask2")
                    && editor.terrain.materialTemplate.GetTexture("_SnowMask2") == null)
                {
                    EditorGUILayout.Space(8);
                    if (GUILayout.Button(new GUIContent("Create SnowMask2 Texture",
                        "Adds the secondary mask (R = powder flow direction) and unlocks the Flow paint mode.")))
                        CreateSnowMask2Texture(editor);
                }
            }

            if (editor.terrain != null && editor.terrain.materialTemplate != null)
            {
                var fixMat = editor.terrain.materialTemplate;
                var m2 = fixMat.HasProperty("_SnowMask2") ? fixMat.GetTexture("_SnowMask2") as Texture2D : null;
                if (IsMaskSRGB(m2))
                {
                    EditorGUILayout.Space(8);
                    EditorGUILayout.HelpBox("SnowMask2 is flagged sRGB — in Linear color space the GPU gamma-warps the angle channel, so flow rotations decode wrong (the broken-half bug). The fix keeps the exact same pixel data.", MessageType.Warning);
                    if (GUILayout.Button("Fix SnowMask2 Color Space (sRGB → Linear)"))
                        FixMaskColorSpace(fixMat, "_SnowMask2");
                }
                var m1 = fixMat.HasProperty("_SnowMask") ? fixMat.GetTexture("_SnowMask") as Texture2D : null;
                if (IsMaskSRGB(m1))
                {
                    EditorGUILayout.Space(8);
                    EditorGUILayout.HelpBox("SnowMask is flagged sRGB — marking IDs (G) decode warped in Linear color space. Note: fixing also changes how the painted snow (R) channel reads (brighter coverage) — review the terrain afterwards.", MessageType.Info);
                    if (GUILayout.Button("Fix SnowMask Color Space (sRGB → Linear)"))
                        FixMaskColorSpace(fixMat, "_SnowMask");
                }
            }

            if (editor.terrain != null && editor.terrain.materialTemplate != null
                && editor.terrain.materialTemplate.HasProperty("_SnowMask")
                && MaskHasPowder(editor.terrain.materialTemplate))
            {
                EditorGUILayout.Space(8);
                if (GUILayout.Button(new GUIContent("Clear Powder",
                    "Sets the whole powder (alpha) channel to none, keeping snow + markings.")))
                    ConvertLegacyMask(editor);
            }

            if (editor.terrain != null && editor.terrain.materialTemplate != null
                && editor.terrain.materialTemplate.HasProperty("_SnowMask")
                && editor.terrain.materialTemplate.GetTexture("_SnowMask") is Texture2D
                && IsMask4Channel(editor))
            {
                EditorGUILayout.Space(8);
                if (GUILayout.Button(new GUIContent("Invert Powder",
                    "Inverts the powder (alpha) channel: depth becomes 1 - depth everywhere, keeping snow + markings.")))
                    InvertPowder(editor);
            }

            if (IsAssetlessTerrainData(editor))
            {
                EditorGUILayout.Space(8);
                EditorGUILayout.HelpBox("TerrainData is scene-embedded (saved inline with the scene file, not a separate asset). Extract it into an asset file for portability.", MessageType.Info);
                if (GUILayout.Button("Save TerrainData as Asset"))
                    SaveTerrainDataAsAsset(editor);
            }

            if (IsAssetlessSnowMask(editor))
            {
                EditorGUILayout.Space(8);
                EditorGUILayout.HelpBox("SnowMask is scene-embedded (saved inline with the scene file, not a separate asset). Extract it into an asset file for portability.", MessageType.Info);
                if (GUILayout.Button("Save SnowMask as Asset"))
                    SaveSnowMaskAsAsset(editor);
            }

            EditorGUILayout.Space(8);

            mirrorMode = EditorGUILayout.Popup("Mirror Mode", mirrorMode,
                new[] { "Horizontal", "Vertical", "Both" });
            if (GUILayout.Button("Mirror"))
                editor.Mirror(mirrorMode);

            EditorGUILayout.Space(20);
            EditorGUILayout.LabelField("Paint Terrain", EditorStyles.boldLabel);

            if (!painting)
            {
                bool hasMask = editor.terrain != null
                    && editor.terrain.materialTemplate != null
                    && editor.terrain.materialTemplate.HasProperty("_SnowMask");
                EditorGUI.BeginDisabledGroup(!hasMask);
                if (GUILayout.Button("Paint Terrain"))
                {
                    var tex = AcquireSnowMask(editor);
                    if (tex != null)
                    {
                        painting = true;
                        paintEditor = editor;
                        paintTexture = tex;
                        paintTexture2 = AcquireSnowMask2(editor);
                        flowPainted = null;
                        if (SceneView.lastActiveSceneView != null)
                            SceneView.lastActiveSceneView.Focus();
                    }
                }
                EditorGUI.EndDisabledGroup();
                if (!hasMask)
                    EditorGUILayout.HelpBox("Terrain material has no _SnowMask property.", MessageType.Warning);

                var idleMat = editor.terrain != null ? editor.terrain.materialTemplate : null;
                if (idleMat != null && idleMat.HasProperty("_PaintView") && idleMat.GetFloat("_PaintView") > 0.5f)
                    idleMat.SetFloat("_PaintView", 0f);
            }
            else
            {
                EditorGUILayout.HelpBox(
                    "Painting active — click/drag on terrain in Scene View.\nCtrl = erase, Shift+Click = straight line, Alt+Click = pick brush values from terrain. Esc to stop.",
                    MessageType.Info);
                bool is4ch = IsMask4Channel(paintEditor);
                bool hasFlowMask = paintTexture2 != null;
                if (is4ch)
                    paintMode = EditorGUILayout.Popup("Paint Mode", paintMode, hasFlowMask ? paintModeNamesWithFlow : paintModeNames);
                else
                    paintMode = 0;
                if (paintMode == 3 && !hasFlowMask)
                    paintMode = 0;
                paintBrushSize = EditorGUILayout.Slider("Brush Size", paintBrushSize, 1f, 500f);
                paintOpacity = EditorGUILayout.Slider("Opacity", paintOpacity, 0.01f, 1f);
                paintHardness = EditorGUILayout.Slider("Hardness", paintHardness, 0f, 1f);
                paintViewChoice = EditorGUILayout.Popup("Highlight View", paintViewChoice, paintViewNames);
                SetPaintView(PaintViewTargetValue());
                if (paintMode == 1)
                {
                    EditorGUILayout.Space(8);
                    paintMarkingIdx = EditorGUILayout.Popup("Marking Color", paintMarkingIdx, markingColorNames);
                }
                else if (paintMode == 2)
                {
                    powderPaintDepth = EditorGUILayout.Slider("Powder Depth", powderPaintDepth, 0f, 1f);
                    smoothBrush = EditorGUILayout.Toggle(new GUIContent("Smooth Brush",
                        "Blurs the powder depth under the brush instead of depositing — evens out hard depth edges."), smoothBrush);
                    var previewTerrain = paintEditor.terrain;
                    if (previewTerrain != null && previewTerrain.materialTemplate != null
                        && previewTerrain.materialTemplate.shader != null
                        && previewTerrain.materialTemplate.shader.name == "Custom/BasicSnowTerrain"
                        && (previewTerrain.heightmapPixelError > 1.01f || previewTerrain.heightmapMinimumLODSimplification < 5))
                    {
                        EditorGUILayout.HelpBox("The preview shader displaces powder per vertex (no tessellation), so displacement detail is capped by the terrain mesh density.\nSet Pixel Error to 1 and Minimum Detail Limit to 5 while painting powder to see a better preview of the actual height.", MessageType.Info);
                        if (GUILayout.Button("Set Max Terrain Mesh Detail (Pixel Error 1, Min Detail Limit 5)"))
                        {
                            Undo.RecordObject(previewTerrain, "Set Max Terrain Mesh Detail");
                            previewTerrain.heightmapPixelError = 1f;
                            previewTerrain.heightmapMinimumLODSimplification = 5;
                            EditorUtility.SetDirty(previewTerrain);
                        }
                    }
                }
                else if (paintMode == 3)
                {
                    EditorGUILayout.Space(8);
                    var flowMat = paintEditor.terrain.materialTemplate;
                    bool passCapable = flowMat != null && flowMat.HasProperty("_FlowPassMode");
                    bool passOn = passCapable && IsFlowPassMode(flowMat);
                    if (passCapable)
                    {
                        EditorGUI.BeginChangeCheck();
                        bool newPass = EditorGUILayout.Toggle(new GUIContent("Groomer Passes",
                            "Each stroke is one groomer pass (width = brush). The piste texture and grooves follow the pass and bend with it; a new stroke lies on top of older ones, and the shader blends their seam (Pass Seam Softness on the material)."), passOn);
                        if (EditorGUI.EndChangeCheck())
                        {
                            Undo.RecordObject(flowMat, "Toggle Groomer Passes");
                            flowMat.SetFloat("_FlowPassMode", newPass ? 1f : 0f);
                            EditorUtility.SetDirty(flowMat);
                        }
                    }
                }
                if (paintMode == 3 && FlowPassModeActive)
                {
                    if (FlowMaskIsLegacy(paintTexture2))
                        EditorGUILayout.HelpBox("This SnowMask2 holds an old angle-only flow map. Passes cannot read it (seams everywhere). Reset it first; the reset can be undone.", MessageType.Warning);
                    if (GUILayout.Button(new GUIContent("Reset Flow For Passes",
                        "Fills SnowMask2 with one straight pass along the material's Piste Direction — the starting canvas for painting passes. Undoable.")))
                        ResetFlowForPasses(paintEditor);
                    passFollowStroke = EditorGUILayout.Popup(new GUIContent("Pass Orientation",
                        "Fold Angle: a pass dragged away from the material's Snow Flow Fold Angle is written reversed, so the texture looks the same whichever way you drag; within ~15° of the fold line the previous pass's way is kept. The scene arrow shows the way the pass is written.\nAlong Stroke: every pass is written the way you drag it."),
                        passFollowStroke ? 1 : 0,
                        new[] { new GUIContent("Fold Angle (Auto)"), new GUIContent("Along Stroke") }) == 1;
                    passSmoothRadii = EditorGUILayout.Slider(new GUIContent("Pass Path Smoothing (radii)",
                        "The pass centreline trails the cursor by this many brush radii (a larger Brush Lag wins), so it cannot turn tighter than the pass is wide. 1.5 = no notches in sharp turns; lower follows the cursor more closely; 0 = off. Sharper turns fold the strip: notches and fans of streaks on the inner side of the bend."),
                        passSmoothRadii, 0f, 3f);
                    float passAngle = Mathf.Atan2(lastFlowDir.x, lastFlowDir.y) * Mathf.Rad2Deg;
                    EditorGUILayout.LabelField("Brush Direction", $"{passAngle:F0}° (0 = +Z, east positive)");
                    EditorGUILayout.HelpBox("Drag = one pass, Brush Size = half its width. Hold C (Edit > Shortcuts > Better Terrain Editor) at the start of a stroke = the pass is written the other way round; the orientation is fixed after the first brush radius, so turning back inside one stroke turns the pattern with the pass. Shift+Click = straight pass from the last point. Ctrl = erase back to the base direction. Opacity / Hardness are not used: passes are written whole, the shader softens the seams. Brush Lag gives the cleanest curves.", MessageType.None);
                }
                else if (paintMode == 3)
                {
                    smoothBrush = EditorGUILayout.Toggle(new GUIContent("Smooth Brush",
                        "Blurs the flow directions under the brush instead of painting a direction."), smoothBrush);
                    if (!smoothBrush)
                    {
                        flowUseDragDirection = EditorGUILayout.Toggle("Use Drag Direction", flowUseDragDirection);
                        if (!flowUseDragDirection)
                            flowFixedAngle = EditorGUILayout.Slider("Fixed Angle (°)", flowFixedAngle, -180f, 180f);
                        else
                        {
                            float brushAngle = Mathf.Atan2(lastFlowDir.x, lastFlowDir.y) * Mathf.Rad2Deg;
                            EditorGUILayout.LabelField("Brush Direction", $"{brushAngle:F0}° (0 = +Z, east positive)");
                        }
                    }
                    EditorGUILayout.Space(4);
                    flowSmoothing = EditorGUILayout.IntSlider("Smoothing Passes", flowSmoothing, 0, 32);
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("Auto Generate (Downhill)"))
                        AutoGenerateFlow(paintEditor);
                    if (GUILayout.Button("Re-Smooth"))
                        ReSmoothFlow(paintEditor);
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.HelpBox("Flow aligns the piste surface (texture + grooming grooves) along the painted direction; powder rotation is a per-material opt-in. Hold C = paint the opposite direction. Ctrl = reset to 0°. Re-Smooth keeps this session's hand-painted strokes.", MessageType.None);
                }

                EditorGUILayout.Space(8);
                brushLagEnabled = EditorGUILayout.Toggle(new GUIContent("Brush Lag",
                    "Drags the painted point behind the cursor for smooth strokes and stable flow directions."), brushLagEnabled);
                if (brushLagEnabled)
                    brushLag = EditorGUILayout.Slider("Lag Distance (m)", brushLag, 0.5f, 50f);
                lockDirection = EditorGUILayout.Toggle("Lock Direction", lockDirection);
                if (lockDirection)
                    lockAngle = EditorGUILayout.Slider("Lock Angle (°)", lockAngle, 0f, 180f);
                stripeBrush = EditorGUILayout.Toggle("Stripe Brush", stripeBrush);
                if (stripeBrush)
                {
                    stripeAngle = EditorGUILayout.Slider("Stripe Angle (°)", stripeAngle, 0f, 180f);
                    stripeCount = EditorGUILayout.IntSlider("Stripe Count", stripeCount, 1, 16);
                    stripeSpacing = EditorGUILayout.Slider("Stripe Spacing", stripeSpacing, 1f, 500f);
                }

                EditorGUILayout.Space(8);
                if (GUILayout.Button("Stop Painting"))
                    StopPainting();
            }

            editor.gizmo = () =>
            {
                if (editor.terrain == null || editor.resX <= 1) return;

                float idxToDist = editor.terrain.terrainData.size.x / (editor.resX - 1);

                if (editor.curveInserts != null)
                {
                    foreach (var ins in editor.curveInserts)
                    {
                        if (ins.startX == ins.endX && ins.startY == ins.endY) continue;
                        if (ins.curve == null || ins.curve.length == 0) continue;

                        var startWorld = editor.HeightmapCoordToWorld(ins.startX, ins.startY);
                        var endWorld = editor.HeightmapCoordToWorld(ins.endX, ins.endY);

                        if (!ins.drawPreview)
                        {
                            if (!string.IsNullOrEmpty(ins.name))
                                Handles.Label((startWorld + endWorld) * 0.5f, ins.name);
                            Handles.color = MoreColors.Violet;
                            Handles.DrawLine(startWorld, endWorld, 2f);
                            continue;
                        }

                        int hash = ComputeCurveHash(ins, editor);
                        if (ins.cache == null || ins.cache.hash != hash)
                            BakeCurveCache(ins, editor, idxToDist, startWorld, endWorld, hash);

                        var cache = ins.cache;
                        if (!string.IsNullOrEmpty(ins.name))
                            Handles.Label(cache.labelPos, ins.name);

                        Handles.color = MoreColors.Mint;
                        if (cache.mainLine != null) Handles.DrawAAPolyLine(2f, cache.mainLine);

                        Handles.color = MoreColors.Indigo;
                        if (cache.leftEdge != null) Handles.DrawAAPolyLine(2f, cache.leftEdge);
                        if (cache.rightEdge != null) Handles.DrawAAPolyLine(2f, cache.rightEdge);

                        if (cache.crossSections != null)
                        {
                            Handles.color = MoreColors.Forest;
                            foreach (var cs in cache.crossSections)
                                Handles.DrawAAPolyLine(2f, cs);
                        }
                    }
                }

                if (editor.circleInserts != null)
                {
                    const int ringRes = 48;
                    var ringPts = new List<Vector3>(ringRes + 1);

                    foreach (var ins in editor.circleInserts)
                    {
                        if (ins.radius <= 0) continue;

                        var centerWorld = editor.HeightmapCoordToWorld(ins.centerX, ins.centerY);
                        float radiusWorld = ins.radius * idxToDist;

                        if (!string.IsNullOrEmpty(ins.name))
                            Handles.Label(centerWorld, ins.name);

                        bool onTerrain = editor.circleOnTerrain;
                        Vector2 tiltSlope = onTerrain ? Vector2.zero : ins.TiltSlope;

                        ringPts.Clear();
                        for (int i = 0; i <= ringRes; i++)
                        {
                            float angle = (float)i / ringRes * Mathf.PI * 2f;
                            float ca = Mathf.Cos(angle);
                            float sa = Mathf.Sin(angle);
                            float aSlope = ca * tiltSlope.x + sa * tiltSlope.y;
                            float rr = radiusWorld / Mathf.Sqrt(1f + aSlope * aSlope);
                            float rx = centerWorld.x + ca * rr;
                            float rz = centerWorld.z + sa * rr;
                            var hc = editor.WorldToHeightmapCoord(new Vector3(rx, 0, rz));
                            float ry = editor.HeightmapCoordToWorld(hc.x, hc.y).y;
                            ringPts.Add(new Vector3(rx, ry, rz));
                        }
                        Gizmos.color = MoreColors.Violet;
                        Utility.DrawLineGizmo(ringPts, sphereRadius: 0.5f);

                        if (ins.drawPreview && ins.radialCurve != null && ins.radialCurve.length > 0)
                        {
                            float baseY = ins.heightOverride >= 0
                                ? editor.terrain.transform.position.y + ins.heightOverride
                                : centerWorld.y;

                            const int profRes = 48;
                            Gizmos.color = MoreColors.Mint;

                            for (int dir = 0; dir < 4; dir++)
                            {
                                float ax = dir == 0 ? 1 : dir == 1 ? -1 : 0;
                                float az = dir == 2 ? 1 : dir == 3 ? -1 : 0;
                                float aSlope = ax * tiltSlope.x + az * tiltSlope.y;
                                float denom = Mathf.Sqrt(1f + aSlope * aSlope);
                                var profPts = new List<Vector3>(profRes);
                                for (int i = 0; i < profRes; i++)
                                {
                                    float t = (float)i / (profRes - 1);
                                    float r = t * radiusWorld / denom;
                                    float wx = centerWorld.x + ax * r;
                                    float wz = centerWorld.z + az * r;
                                    float h;
                                    if (onTerrain)
                                    {
                                        var td = editor.terrain.terrainData;
                                        Vector3 tp = editor.terrain.transform.position;
                                        float groundY = tp.y + td.GetInterpolatedHeight(
                                            (wx - tp.x) / td.size.x, (wz - tp.z) / td.size.z);
                                        h = groundY + (ins.radialCurve.Evaluate(t) - ins.radialCurve.Evaluate(1f)) * ins.depth;
                                        profPts.Add(new Vector3(wx, h, wz));
                                        continue;
                                    }
                                    h = baseY - aSlope * r + ins.radialCurve.Evaluate(t) * ins.depth;
                                    if (ins.edgeBlend > 0)
                                    {
                                        float u = Mathf.Clamp01((1f - t) / ins.edgeBlend);
                                        u = u * u * (3f - 2f * u);
                                        float blend = Mathf.Pow(u, ins.edgeFalloff);
                                        var hcP = editor.WorldToHeightmapCoord(new Vector3(wx, 0, wz));
                                        float terrY = editor.HeightmapCoordToWorld(hcP.x, hcP.y).y;
                                        h = Mathf.Lerp(terrY, h, blend);
                                    }
                                    profPts.Add(new Vector3(wx, h, wz));
                                }
                                Utility.DrawLineGizmo(profPts, sphereRadius: 0.3f);
                            }
                        }
                    }
                }

                if (editor.meshInserts != null)
                {
                    foreach (var ins in editor.meshInserts)
                    {
                        if (ins.mesh == null) continue;

                        var pivotWorld = editor.MeshInsertPivotWorld(ins);
                        var rot = BetterTerrainEditor.MeshInsertRotation(ins.rotation);
                        var scl = ins.LocalScale;
                        var pos = ins.MeshOriginFromPivot(pivotWorld, rot);

                        if (!string.IsNullOrEmpty(ins.name))
                            Handles.Label(pivotWorld, ins.name);

                        Gizmos.color = Color.yellow;
                        Gizmos.DrawWireSphere(pivotWorld, HandleUtility.GetHandleSize(pivotWorld) * 0.08f);

                        if (ins.drawPreview)
                        {
                            Gizmos.color = MoreColors.Mint;
                            Gizmos.DrawWireMesh(ins.mesh, pos, rot, scl);
                        }

                        Gizmos.color = MoreColors.Violet;
                        var bounds = ins.mesh.bounds;
                        Gizmos.matrix = Matrix4x4.TRS(pos, rot, scl);
                        Gizmos.DrawWireCube(bounds.center, bounds.size);
                        Gizmos.matrix = Matrix4x4.identity;
                    }
                }

                if (editor.copyInserts != null)
                {
                    foreach (var ins in editor.copyInserts)
                    {
                        if (ins.sourceTerrain == null) continue;

                        var src = ins.sourceTerrain;
                        var srcData = src.terrainData;
                        int srcRes = srcData.heightmapResolution;
                        int sx0 = Mathf.Clamp(ins.srcStartX, 0, srcRes - 1);
                        int sy0 = Mathf.Clamp(ins.srcStartY, 0, srcRes - 1);
                        int sw = Mathf.Clamp(ins.srcSizeX, 1, srcRes - sx0);
                        int sh = Mathf.Clamp(ins.srcSizeY, 1, srcRes - sy0);

                        Vector3 srcOrigin = src.transform.position;
                        float srcPxX = srcData.size.x / (srcRes - 1);
                        float srcPxZ = srcData.size.z / (srcRes - 1);

                        Vector3 sa = srcOrigin + new Vector3(sx0 * srcPxX, 0, sy0 * srcPxZ);
                        Vector3 sb = srcOrigin + new Vector3((sx0 + sw - 1) * srcPxX, 0, sy0 * srcPxZ);
                        Vector3 sc = srcOrigin + new Vector3((sx0 + sw - 1) * srcPxX, 0, (sy0 + sh - 1) * srcPxZ);
                        Vector3 sd = srcOrigin + new Vector3(sx0 * srcPxX, 0, (sy0 + sh - 1) * srcPxZ);
                        sa.y = srcOrigin.y + srcData.GetHeights(sx0, sy0, 1, 1)[0, 0] * srcData.size.y;
                        sb.y = srcOrigin.y + srcData.GetHeights(sx0 + sw - 1, sy0, 1, 1)[0, 0] * srcData.size.y;
                        sc.y = srcOrigin.y + srcData.GetHeights(sx0 + sw - 1, sy0 + sh - 1, 1, 1)[0, 0] * srcData.size.y;
                        sd.y = srcOrigin.y + srcData.GetHeights(sx0, sy0 + sh - 1, 1, 1)[0, 0] * srcData.size.y;

                        if (!string.IsNullOrEmpty(ins.name))
                            Handles.Label((sa + sc) * 0.5f, ins.name + " (source)");

                        Handles.color = MoreColors.Violet;
                        Handles.DrawLine(sa, sb, 2f);
                        Handles.DrawLine(sb, sc, 2f);
                        Handles.DrawLine(sc, sd, 2f);
                        Handles.DrawLine(sd, sa, 2f);

                        var dstData = editor.terrain.terrainData;
                        int dstRes = dstData.heightmapResolution;

                        float worldW = (sw - 1) * srcPxX;
                        float worldD = (sh - 1) * srcPxZ;
                        float dstPxX = dstData.size.x / (dstRes - 1);
                        float dstPxZ = dstData.size.z / (dstRes - 1);
                        int dw = Mathf.Max(1, Mathf.RoundToInt(worldW / dstPxX) + 1);
                        int dh = Mathf.Max(1, Mathf.RoundToInt(worldD / dstPxZ) + 1);

                        int dx0 = Mathf.Clamp(ins.dstStartX, 0, dstRes - 1);
                        int dy0 = Mathf.Clamp(ins.dstStartY, 0, dstRes - 1);
                        dw = Mathf.Min(dw, dstRes - dx0);
                        dh = Mathf.Min(dh, dstRes - dy0);

                        Vector3 dstOrigin = editor.terrain.transform.position;
                        Vector3 da = dstOrigin + new Vector3(dx0 * dstPxX, 0, dy0 * dstPxZ);
                        Vector3 db = dstOrigin + new Vector3((dx0 + dw - 1) * dstPxX, 0, dy0 * dstPxZ);
                        Vector3 dc = dstOrigin + new Vector3((dx0 + dw - 1) * dstPxX, 0, (dy0 + dh - 1) * dstPxZ);
                        Vector3 dd = dstOrigin + new Vector3(dx0 * dstPxX, 0, (dy0 + dh - 1) * dstPxZ);
                        da.y = dstOrigin.y + dstData.GetHeights(dx0, dy0, 1, 1)[0, 0] * dstData.size.y;
                        db.y = dstOrigin.y + dstData.GetHeights(dx0 + dw - 1, dy0, 1, 1)[0, 0] * dstData.size.y;
                        dc.y = dstOrigin.y + dstData.GetHeights(dx0 + dw - 1, dy0 + dh - 1, 1, 1)[0, 0] * dstData.size.y;
                        dd.y = dstOrigin.y + dstData.GetHeights(dx0, dy0 + dh - 1, 1, 1)[0, 0] * dstData.size.y;

                        if (!string.IsNullOrEmpty(ins.name))
                            Handles.Label((da + dc) * 0.5f, ins.name + " (dest)");

                        Handles.color = MoreColors.Mint;
                        Handles.DrawLine(da, db, 2f);
                        Handles.DrawLine(db, dc, 2f);
                        Handles.DrawLine(dc, dd, 2f);
                        Handles.DrawLine(dd, da, 2f);
                    }
                }

                if (editor.paintInserts != null)
                {
                    foreach (var ins in editor.paintInserts)
                    {
                        if (ins.startX == ins.endX && ins.startY == ins.endY) continue;
                        if (ins.lengthCurve == null || ins.crossSectionCurve == null) continue;

                        Vector3 a = editor.HeightmapCoordToWorld(ins.startX, ins.startY);
                        Vector3 b = editor.HeightmapCoordToWorld(ins.endX, ins.endY);
                        Vector3 baseDir = b - a;
                        baseDir.y = 0;
                        if (baseDir.sqrMagnitude < 1e-4f) continue;
                        baseDir.Normalize();
                        Vector3 perpDir = Vector3.Cross(Vector3.up, baseDir);

                        float halfWidthWorld = ins.width * 0.5f * idxToDist;

                        Color paintColor;
                        if (ins.target == PaintTarget.Marking)
                        {
                            int idx = Mathf.Clamp(ins.markingColorIdx, 0, 15);
                            float h = 0.05f + idx * 0.05f;
                            Color rgb = Color.HSVToRGB(h, 1f, 1f);
                            paintColor = new Color(rgb.r, rgb.g, rgb.b, 0.9f);
                        }
                        else
                        {
                            paintColor = new Color(1f, 1f, 1f, 0.9f);
                        }

                        if (!string.IsNullOrEmpty(ins.name))
                            Handles.Label((a + b) * 0.5f, ins.name);

                        Handles.color = paintColor;
                        Handles.DrawLine(a - perpDir * halfWidthWorld, b - perpDir * halfWidthWorld, 1.5f);
                        Handles.DrawLine(a + perpDir * halfWidthWorld, b + perpDir * halfWidthWorld, 1.5f);

                        if (ins.drawPreview)
                        {
                            const int sampleCount = 200;
                            bool wasAbove = false;
                            for (int i = 0; i < sampleCount; i++)
                            {
                                float t = (float)i / (sampleCount - 1);
                                float val = BetterTerrainEditor.EvalCurveRepeated(ins.lengthCurve, t, ins.repeatScaling, ins.repeats);
                                bool isAbove = val > 0.5f;
                                if (isAbove && !wasAbove)
                                {
                                    Vector3 center = Vector3.Lerp(a, b, t);
                                    Handles.DrawLine(center - perpDir * halfWidthWorld, center + perpDir * halfWidthWorld, 1f);
                                }
                                wasAbove = isAbove;
                            }
                        }
                    }
                }
            };
        }
    }
#endif

    [ExecuteInEditMode]
    public class BetterTerrainEditor : MonoBehaviour
    {

        public List<TerrainCurveInsert> curveInserts;
        public List<TerrainCircleInsert> circleInserts;
        public List<TerrainMeshInsert> meshInserts;
        public List<TerrainCopyInsert> copyInserts;
        public List<TerrainPaintInsert> paintInserts;

        public bool circleOnTerrain;

        public void NotifyFloorMoved(float lift)
        {
            if (Mathf.Abs(lift) < 0.0001f) return;
#if UNITY_EDITOR
            UnityEditor.Undo.RecordObject(this, "Change Terrain Height Range");
#endif
            if (curveInserts != null)
                foreach (var ins in curveInserts)
                {
                    if (ins == null) continue;
                    if (ins.heightOverrides.x >= 0f) ins.heightOverrides.x = Mathf.Max(0f, ins.heightOverrides.x + lift);
                    if (ins.heightOverrides.y >= 0f) ins.heightOverrides.y = Mathf.Max(0f, ins.heightOverrides.y + lift);
                }
            if (circleInserts != null)
                foreach (var ins in circleInserts)
                    if (ins != null && ins.heightOverride >= 0f)
                        ins.heightOverride = Mathf.Max(0f, ins.heightOverride + lift);
            if (meshInserts != null)
                foreach (var ins in meshInserts)
                    if (ins != null && ins.heightOffset >= 0f)
                        ins.heightOffset = Mathf.Max(0f, ins.heightOffset + lift);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        [HideInInspector] public Terrain terrain;
        TerrainData data;

        [HideInInspector] public int resX;
        [HideInInspector] public int resY;

        public Vector3 Size => data.size;

        public Action gizmo;

        ComputeShader terrainEditShader;
        int curveKernel;
        int mirrorKernel;
        int circleKernel;
        int meshStampKernel;

        RenderTexture heightRT;

        ComputeBuffer curveBakeBuffer;
        ComputeBuffer crossSectionBakeBuffer;
        ComputeBuffer tiltBakeBuffer;

        void OnEnable()
        {
            if (Application.isPlaying)
            {
                Destroy(this);
                return;
            }

#if UNITY_EDITOR
            if (terrainEditShader == null)
            {
                foreach (var guid in UnityEditor.AssetDatabase.FindAssets("TerrainEdit t:ComputeShader"))
                {
                    var candidate = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>(
                        UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                    if (candidate != null) { terrainEditShader = candidate; break; }
                }
            }
#endif
            if (terrainEditShader == null)
            {
                Debug.LogError("[BetterTerrainEditor] TerrainEdit compute shader not found.");
                enabled = false;
                return;
            }

            curveKernel = terrainEditShader.FindKernel("Curve");
            mirrorKernel = terrainEditShader.FindKernel("Mirror");
            circleKernel = terrainEditShader.FindKernel("Circle");
            meshStampKernel = terrainEditShader.FindKernel("MeshStamp");

            terrain = GetComponent<Terrain>();
            data = terrain.terrainData;
            resX = data.heightmapResolution;
            resY = data.heightmapResolution;

            heightRT = new RenderTexture(resX, resY, 0, RenderTextureFormat.RFloat);
            heightRT.enableRandomWrite = true;
            heightRT.Create();

            Reload();
        }

        void OnDisable()
        {
            if (heightRT != null) { heightRT.Release(); heightRT = null; }
            if (curveBakeBuffer != null) { curveBakeBuffer.Release(); curveBakeBuffer = null; }
            if (crossSectionBakeBuffer != null) { crossSectionBakeBuffer.Release(); crossSectionBakeBuffer = null; }
            if (tiltBakeBuffer != null) { tiltBakeBuffer.Release(); tiltBakeBuffer = null; }
        }

        public void BakeCurve(AnimationCurve curve, int resolution, float repeatScaling, int repeats, float transitionFade = 0f)
        {
            float[] d = new float[resolution];
            for (int i = 0; i < resolution; i++)
                d[i] = curve.EvaluateRepeatedScaling((float)i / resolution, repeatScaling, repeats);

            if (transitionFade > 0 && repeats > 1)
                ApplyRepeatFade(d, resolution, repeatScaling, repeats, transitionFade);

            curveBakeBuffer?.Release();
            curveBakeBuffer = new ComputeBuffer(resolution, sizeof(float));
            curveBakeBuffer.SetData(d);
            terrainEditShader.SetInt("bakedCurveRes", resolution);
        }

        public static void ApplyRepeatFade(float[] d, int resolution, float scalePerRepeat, int repeats, float fade)
        {
            float total = 0, current = 1;
            float[] scales = new float[repeats];
            for (int i = 0; i < repeats; i++) { total += current; scales[i] = current; current *= scalePerRepeat; }
            for (int i = 0; i < repeats; i++) scales[i] /= total;

            float[] boundaries = new float[repeats + 1];
            boundaries[0] = 0;
            for (int i = 0; i < repeats; i++)
                boundaries[i + 1] = boundaries[i] + scales[i];

            float[] original = (float[])d.Clone();

            for (int b = 1; b < repeats; b++)
            {
                int fadePixelsPrev = Mathf.Max(Mathf.RoundToInt(scales[b - 1] * fade * resolution), 1);
                int fadePixelsNext = Mathf.Max(Mathf.RoundToInt(scales[b] * fade * resolution), 1);
                int boundaryIdx = Mathf.RoundToInt(boundaries[b] * resolution);

                int fadeStart = Mathf.Max(boundaryIdx - fadePixelsPrev, 0);
                int fadeEnd = Mathf.Min(boundaryIdx + fadePixelsNext, resolution - 1);
                if (fadeStart >= fadeEnd) continue;

                float valStart = original[fadeStart];
                float valEnd = original[fadeEnd];

                for (int i = fadeStart; i <= fadeEnd; i++)
                {
                    float t = (float)(i - fadeStart) / (fadeEnd - fadeStart);
                    float smooth = t * t * (3f - 2f * t);
                    d[i] = Mathf.Lerp(valStart, valEnd, smooth);
                }
            }
        }

        public void BakeCrossSection(AnimationCurve crossSection, int resolution)
        {
            float[] d = new float[resolution];
            for (int i = 0; i < resolution; i++)
                d[i] = crossSection.Evaluate((float)i / resolution);

            crossSectionBakeBuffer?.Release();
            crossSectionBakeBuffer = new ComputeBuffer(resolution, sizeof(float));
            crossSectionBakeBuffer.SetData(d);
            terrainEditShader.SetInt("bakedCrossSectionRes", resolution);
        }

        public void BakeTilt(AnimationCurve tilt, int resolution)
        {
            float[] d = new float[resolution];
            for (int i = 0; i < resolution; i++)
                d[i] = tilt.Evaluate((float)i / resolution);

            tiltBakeBuffer?.Release();
            tiltBakeBuffer = new ComputeBuffer(resolution, sizeof(float));
            tiltBakeBuffer.SetData(d);
            terrainEditShader.SetInt("bakedTiltRes", resolution);
        }

        public void Reload()
        {
            var rawData = data.GetHeights(0, 0, resX, resY);
            Texture2D temp = new Texture2D(resX, resY, TextureFormat.RFloat, false);
            for (int y = 0; y < resY; y++)
                for (int x = 0; x < resX; x++)
                    temp.SetPixel(x, y, new Color(rawData[y, x], 0, 0, 0));
            temp.Apply();
            Graphics.Blit(temp, heightRT);
            DestroyImmediate(temp);
        }

        public Vector2Int WorldToHeightmapCoord(Vector3 worldPos)
        {
            Vector3 local = worldPos - terrain.transform.position;
            float nx = local.x / data.size.x;
            float nz = local.z / data.size.z;
            int x = Mathf.Clamp(Mathf.RoundToInt(nx * (resX - 1)), 0, resX - 1);
            int y = Mathf.Clamp(Mathf.RoundToInt(nz * (resY - 1)), 0, resY - 1);
            return new Vector2Int(x, y);
        }

        public Vector3 HeightmapCoordToWorld(int x, int y)
        {
            float nx = (float)x / (resX - 1);
            float nz = (float)y / (resY - 1);
            float wx = terrain.transform.position.x + nx * data.size.x;
            float wz = terrain.transform.position.z + nz * data.size.z;
            float wy = terrain.transform.position.y + data.GetHeights(x, y, 1, 1)[0, 0] * data.size.y;
            return new Vector3(wx, wy, wz);
        }

        public Vector2 GetTerrainNormalXZ(int x, int y)
        {
            var n = data.GetInterpolatedNormal((float)x / (resX - 1), (float)y / (resY - 1));
            return new Vector2(n.x, n.z);
        }

        public float GetHeightAtWorldPos(Vector3 worldPos)
        {
            var uv = WorldToHeightmapCoord(worldPos);
            return data.GetHeights(uv.x, uv.y, 1, 1)[0, 0] * data.size.y;
        }

        public float GetHeight(int x, int y)
        {
            return data.GetHeights(x, y, 1, 1)[0, 0] * data.size.y;
        }

        public void SetHeight(int x, int y, float worldHeight)
        {
            float[,] h = new float[1, 1] { { worldHeight / data.size.y } };
            data.SetHeights(x, y, h);
        }

        void OnDrawGizmosSelected()
        {
            gizmo?.Invoke();
        }

        public void Mirror(int mode)
        {
#if UNITY_EDITOR
            UnityEditor.Undo.RegisterCompleteObjectUndo(terrain.terrainData, "Mirror Terrain");
#endif
            Reload();

            RenderTexture temp = new RenderTexture(resX, resY, 0, RenderTextureFormat.RFloat);
            temp.enableRandomWrite = true;
            temp.Create();

            Graphics.Blit(heightRT, temp);

            terrainEditShader.SetTexture(mirrorKernel, "Heightmap", heightRT);
            terrainEditShader.SetTexture(mirrorKernel, "Src", temp);
            terrainEditShader.SetInt("res", resX);
            terrainEditShader.SetInt("mode", mode);

            int groups = Mathf.CeilToInt(resX / 8f);
            terrainEditShader.Dispatch(mirrorKernel, groups, groups, 1);

            ReadBackRTData();
            temp.Release();
        }

        public void BuildCurve(TerrainCurveInsert insert)
        {
#if UNITY_EDITOR
            UnityEditor.Undo.RegisterCompleteObjectUndo(terrain.terrainData, "Build Curve: " + insert.name);
#endif
            Reload();
            BakeCurve(insert.curve, insert.bakeResolution, insert.repeatScaling, insert.repeats, insert.repeatTransitionFade);
            BakeCrossSection(insert.crossSection, insert.crossSectionBakeRes);
            BakeTilt(insert.tiltCurve, insert.bakeResolution);

            terrainEditShader.SetTexture(curveKernel, "Heightmap", heightRT);
            terrainEditShader.SetBuffer(curveKernel, "BakedCurve", curveBakeBuffer);
            terrainEditShader.SetBuffer(curveKernel, "BakedCrossSection", crossSectionBakeBuffer);
            terrainEditShader.SetBuffer(curveKernel, "BakedTilt", tiltBakeBuffer);
            terrainEditShader.SetInts("start", insert.startX, insert.startY);
            terrainEditShader.SetInts("end", insert.endX, insert.endY);
            terrainEditShader.SetFloat("topOverride", insert.heightOverrides.x < 0
                ? GroundHeight01(insert.startX, insert.startY) : insert.heightOverrides.x / data.size.y);
            terrainEditShader.SetFloat("bottomOverride", insert.heightOverrides.y < 0
                ? GroundHeight01(insert.endX, insert.endY) : insert.heightOverrides.y / data.size.y);
            terrainEditShader.SetFloat("curveWidth", insert.width);
            terrainEditShader.SetFloat("crossSectionDepth", insert.crossSectionDepth / data.size.y);
            terrainEditShader.SetFloat("crossSectionSideFlatten", insert.crossSectionSideFlatten);
            terrainEditShader.SetFloat("edgeBlend", insert.edgeBlend);
            terrainEditShader.SetFloat("edgeFalloff", insert.edgeFalloff);
            terrainEditShader.SetInt("edgeBlendMode", (int)insert.edgeBlendMode);
            terrainEditShader.SetFloat("tiltDepth", insert.tiltDepth / data.size.y);
            terrainEditShader.SetInt("slopeRelative", insert.slopeRelative ? 1 : 0);
            terrainEditShader.SetVector("groundStart", insert.GroundProfile(false, GroundHeight01));
            terrainEditShader.SetVector("groundEnd", insert.GroundProfile(true, GroundHeight01));
            terrainEditShader.SetInt("res", resX);

            int groups = Mathf.CeilToInt(resX / 8f);
            terrainEditShader.Dispatch(curveKernel, groups, groups, 1);

            ReadBackRTData();
        }

        float GroundHeight01(int x, int y)
        {
            x = Mathf.Clamp(x, 0, resX - 1);
            y = Mathf.Clamp(y, 0, resY - 1);
            return Mathf.Max(0f, data.GetHeights(x, y, 1, 1)[0, 0]);
        }

        public void BuildCircle(TerrainCircleInsert insert)
        {
#if UNITY_EDITOR
            UnityEditor.Undo.RegisterCompleteObjectUndo(terrain.terrainData, "Build Circle: " + insert.name);
#endif
            Reload();
            BakeRadialCurve(insert.radialCurve, insert.bakeResolution);

            if (crossSectionBakeBuffer == null)
            {
                crossSectionBakeBuffer = new ComputeBuffer(1, sizeof(float));
                crossSectionBakeBuffer.SetData(new float[] { 0f });
                terrainEditShader.SetInt("bakedCrossSectionRes", 1);
            }
            terrainEditShader.SetBuffer(circleKernel, "BakedCrossSection", crossSectionBakeBuffer);

            if (tiltBakeBuffer == null)
            {
                tiltBakeBuffer = new ComputeBuffer(1, sizeof(float));
                tiltBakeBuffer.SetData(new float[] { 0f });
                terrainEditShader.SetInt("bakedTiltRes", 1);
            }
            terrainEditShader.SetBuffer(circleKernel, "BakedTilt", tiltBakeBuffer);

            float normalizedOverride = insert.heightOverride < 0
                ? GroundHeight01(insert.centerX, insert.centerY)
                : insert.heightOverride / data.size.y;

            terrainEditShader.SetTexture(circleKernel, "Heightmap", heightRT);
            terrainEditShader.SetBuffer(circleKernel, "BakedCurve", curveBakeBuffer);
            terrainEditShader.SetInts("circleCenter", insert.centerX, insert.centerY);
            terrainEditShader.SetFloat("circleRadius", insert.radius);
            terrainEditShader.SetFloat("circleHeightOverride", normalizedOverride);
            terrainEditShader.SetFloat("circleDepth", insert.depth / data.size.y);
            terrainEditShader.SetVector("circleTiltSlope", insert.TiltSlope);
            terrainEditShader.SetFloat("circleTiltHeightScale", data.size.x / (resX - 1) / data.size.y);
            terrainEditShader.SetFloat("edgeBlend", insert.edgeBlend);
            terrainEditShader.SetFloat("edgeFalloff", insert.edgeFalloff);
            terrainEditShader.SetInt("circleOnTerrain", circleOnTerrain ? 1 : 0);
            terrainEditShader.SetFloat("circleEdgeValue", insert.radialCurve.Evaluate(1f));
            terrainEditShader.SetInt("res", resX);

            int groups = Mathf.CeilToInt(resX / 8f);
            terrainEditShader.Dispatch(circleKernel, groups, groups, 1);

            ReadBackRTData();

#if UNITY_EDITOR
            if (circleOnTerrain && insert.drawPreview)
            {
                UnityEditor.Undo.RecordObject(this, "Build Circle: " + insert.name);
                insert.drawPreview = false;
                UnityEditor.EditorUtility.SetDirty(this);
            }
#endif
        }

        void BakeRadialCurve(AnimationCurve curve, int resolution)
        {
            resolution = Mathf.Max(resolution, 2);
            float[] d = new float[resolution];
            for (int i = 0; i < resolution; i++)
                d[i] = curve.Evaluate((float)i / (resolution - 1));

            curveBakeBuffer?.Release();
            curveBakeBuffer = new ComputeBuffer(resolution, sizeof(float));
            curveBakeBuffer.SetData(d);
            terrainEditShader.SetInt("bakedCurveRes", resolution);
        }

        public static Quaternion MeshInsertRotation(Vector3 euler)
            => Quaternion.AngleAxis(euler.y, Vector3.up)
             * Quaternion.AngleAxis(euler.z, Vector3.forward)
             * Quaternion.AngleAxis(euler.x, Vector3.right);

        public Vector3 MeshInsertPivotWorld(TerrainMeshInsert insert)
        {
            Vector3 c = HeightmapCoordToWorld(insert.centerX, insert.centerY);
            float y = insert.heightOffset >= 0 ? terrain.transform.position.y + insert.heightOffset : c.y;
            return new Vector3(c.x + insert.fineOffset.x, y, c.z + insert.fineOffset.y);
        }

        public Vector3 HeightmapPixelWorldXZ(int x, int y)
        {
            Vector3 p = terrain.transform.position;
            return new Vector3(p.x + (float)x / (resX - 1) * data.size.x, p.y,
                               p.z + (float)y / (resY - 1) * data.size.z);
        }

        static void RemoveSilhouetteDips(Color[] pixels, int res)
        {
            var src = new float[pixels.Length];
            for (int i = 0; i < src.Length; i++) src[i] = pixels[i].r;

            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float c = src[y * res + x];
                    if (c <= 0f) continue;

                    bool edge = false;
                    int hits = 0;
                    float minHit = float.MaxValue;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int ny = y + dy;
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            int nx = x + dx;
                            if (nx < 0 || nx >= res || ny < 0 || ny >= res) { edge = true; continue; }
                            float n = src[ny * res + nx];
                            if (n <= 0f) { edge = true; continue; }
                            hits++;
                            if (n < minHit) minHit = n;
                        }
                    }

                    if (edge && hits > 0 && c < minHit)
                        pixels[y * res + x] = new Color(minHit, 0, 0, 0);
                }
            }
        }

        public void BuildMesh(TerrainMeshInsert insert)
        {
#if UNITY_EDITOR
            UnityEditor.Undo.RegisterCompleteObjectUndo(terrain.terrainData, "Build Mesh: " + insert.name);
#endif
            Reload();

            int bakeRes = Mathf.Max(insert.bakeResolution, 16);
            var depthTex = new Texture2D(bakeRes, bakeRes, TextureFormat.RFloat, false, true);
            depthTex.filterMode = FilterMode.Point;
            depthTex.wrapMode = TextureWrapMode.Clamp;

            Quaternion rot = MeshInsertRotation(insert.rotation);
            Vector3 meshScale = insert.LocalScale;
            Bounds meshBounds = insert.mesh.bounds;

            Vector3 meshPos = insert.MeshOriginFromPivot(MeshInsertPivotWorld(insert), rot);

            var tempGO = new GameObject("_MeshStampTemp") { hideFlags = HideFlags.HideAndDontSave };
            tempGO.transform.position = meshPos;
            tempGO.transform.rotation = rot;
            tempGO.transform.localScale = meshScale;
            var mf = tempGO.AddComponent<MeshFilter>();
            mf.sharedMesh = insert.mesh;
            var mc = tempGO.AddComponent<MeshCollider>();
            mc.sharedMesh = insert.mesh;

            Bounds worldAABB = new Bounds(meshPos + rot * Vector3.Scale(meshBounds.center, meshScale), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = meshBounds.center + Vector3.Scale(meshBounds.extents,
                    new Vector3((i & 1) != 0 ? 1f : -1f,
                                (i & 2) != 0 ? 1f : -1f,
                                (i & 4) != 0 ? 1f : -1f));
                worldAABB.Encapsulate(meshPos + rot * Vector3.Scale(corner, meshScale));
            }

            Vector3 aabbCenter = worldAABB.center;
            float halfSizeX = worldAABB.extents.x;
            float halfSizeZ = worldAABB.extents.z;

            float rayHeight = worldAABB.max.y + 100f;
            float maxDist = worldAABB.size.y + 200f;
            float terrainBaseY = terrain.transform.position.y;
            float terrainSizeY = data.size.y;

            var pixels = new Color[bakeRes * bakeRes];
            for (int py = 0; py < bakeRes; py++)
            {
                for (int px = 0; px < bakeRes; px++)
                {
                    float u = ((float)px / (bakeRes - 1)) * 2f - 1f;
                    float v = ((float)py / (bakeRes - 1)) * 2f - 1f;
                    Vector3 origin = new Vector3(
                        aabbCenter.x + u * halfSizeX,
                        rayHeight,
                        aabbCenter.z + v * halfSizeZ);

                    float h = 0f;
                    if (mc.Raycast(new Ray(origin, Vector3.down), out RaycastHit hit, maxDist)
                        && hit.normal.y > 0.02f)
                    {
                        h = (hit.point.y - terrainBaseY) / terrainSizeY;
                        h = Mathf.Max(h, 0.0001f);
                    }
                    pixels[py * bakeRes + px] = new Color(h, 0, 0, 0);
                }
            }

            DestroyImmediate(tempGO);

            RemoveSilhouetteDips(pixels, bakeRes);

            depthTex.SetPixels(pixels);
            depthTex.Apply();

            Vector3 terrainPos = terrain.transform.position;
            float pxSizeX = data.size.x / (resX - 1);
            float pxSizeZ = data.size.z / (resY - 1);
            float aabbMinX = aabbCenter.x - halfSizeX;
            float aabbMinZ = aabbCenter.z - halfSizeZ;
            float spanX = Mathf.Max(halfSizeX * 2f, 1e-4f);
            float spanZ = Mathf.Max(halfSizeZ * 2f, 1e-4f);
            float texPerWorld = bakeRes - 1;
            var meshTexMap = new Vector4(
                pxSizeX / spanX * texPerWorld,
                (terrainPos.x - aabbMinX) / spanX * texPerWorld,
                pxSizeZ / spanZ * texPerWorld,
                (terrainPos.z - aabbMinZ) / spanZ * texPerWorld);

            int minX = Mathf.Clamp(Mathf.CeilToInt((aabbMinX - terrainPos.x) / pxSizeX), 0, resX - 1);
            int maxX = Mathf.Clamp(Mathf.FloorToInt((aabbMinX + spanX - terrainPos.x) / pxSizeX), 0, resX - 1);
            int minY = Mathf.Clamp(Mathf.CeilToInt((aabbMinZ - terrainPos.z) / pxSizeZ), 0, resY - 1);
            int maxY = Mathf.Clamp(Mathf.FloorToInt((aabbMinZ + spanZ - terrainPos.z) / pxSizeZ), 0, resY - 1);
            int sizeX = Mathf.Max(0, maxX - minX + 1);
            int sizeY = Mathf.Max(0, maxY - minY + 1);

            if (curveBakeBuffer == null)
            {
                curveBakeBuffer = new ComputeBuffer(1, sizeof(float));
                curveBakeBuffer.SetData(new float[] { 0f });
                terrainEditShader.SetInt("bakedCurveRes", 1);
            }
            if (crossSectionBakeBuffer == null)
            {
                crossSectionBakeBuffer = new ComputeBuffer(1, sizeof(float));
                crossSectionBakeBuffer.SetData(new float[] { 0f });
                terrainEditShader.SetInt("bakedCrossSectionRes", 1);
            }
            if (tiltBakeBuffer == null)
            {
                tiltBakeBuffer = new ComputeBuffer(1, sizeof(float));
                tiltBakeBuffer.SetData(new float[] { 0f });
                terrainEditShader.SetInt("bakedTiltRes", 1);
            }
            terrainEditShader.SetBuffer(meshStampKernel, "BakedCurve", curveBakeBuffer);
            terrainEditShader.SetBuffer(meshStampKernel, "BakedCrossSection", crossSectionBakeBuffer);
            terrainEditShader.SetBuffer(meshStampKernel, "BakedTilt", tiltBakeBuffer);

            terrainEditShader.SetTexture(meshStampKernel, "Heightmap", heightRT);
            terrainEditShader.SetTexture(meshStampKernel, "MeshDepthTex", depthTex);
            terrainEditShader.SetInts("stampMin", minX, minY);
            terrainEditShader.SetInts("stampSize", sizeX, sizeY);
            terrainEditShader.SetVector("meshTexMap", meshTexMap);
            terrainEditShader.SetInt("meshDepthRes", bakeRes);
            terrainEditShader.SetFloat("stampFalloff", insert.blendFalloff);
            terrainEditShader.SetInt("stampOnlyAbove", insert.onlyAboveTerrain ? 1 : 0);
            terrainEditShader.SetInt("res", resX);

            int groups = Mathf.CeilToInt(resX / 8f);
            terrainEditShader.Dispatch(meshStampKernel, groups, groups, 1);

            DestroyImmediate(depthTex);
            ReadBackRTData();
        }

        public void BuildPaint(TerrainPaintInsert insert)
        {
#if UNITY_EDITOR
            var mat = terrain.materialTemplate;
            if (mat == null || !mat.HasProperty("_SnowMask"))
            {
                Debug.LogError("[BetterTerrainEditor] Terrain material has no _SnowMask property.");
                return;
            }
            var tex = mat.GetTexture("_SnowMask") as Texture2D;
            if (tex == null)
            {
                Debug.LogError("[BetterTerrainEditor] Terrain has no snow mask texture assigned.");
                return;
            }
            if (!tex.isReadable)
            {
                Debug.LogError($"[BetterTerrainEditor] Snow mask '{tex.name}' must be readable.");
                return;
            }
            if (insert.lengthCurve == null || insert.crossSectionCurve == null) return;

            UnityEditor.Undo.RegisterCompleteObjectUndo(tex, "Paint Insert: " + insert.name);

            int maskW = tex.width;
            int maskH = tex.height;
            var pixels = tex.GetPixels();

            Vector2 a = HeightmapToMaskPixel(insert.startX, insert.startY, maskW, maskH);
            Vector2 b = HeightmapToMaskPixel(insert.endX, insert.endY, maskW, maskH);

            Vector2 dirVec = b - a;
            if (dirVec.sqrMagnitude < 1e-4f) return;
            float lenMask = dirVec.magnitude;
            Vector2 dir = dirVec / lenMask;
            Vector2 perp = new Vector2(-dir.y, dir.x);

            float hToMask = (float)maskW / (resX - 1);
            float widthMask = insert.width * hToMask;
            float halfWidthMask = widthMask * 0.5f;

            float[] bucketValues = { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f, 0.30f, 0.35f, 0.40f, 0.45f, 0.50f, 0.55f, 0.60f, 0.65f, 0.70f, 0.75f, 0.80f };
            int colorIdx = Mathf.Clamp(insert.markingColorIdx, 0, bucketValues.Length - 1);
            float markColor = bucketValues[colorIdx];

            float minX = Mathf.Min(a.x, b.x) - halfWidthMask;
            float maxX = Mathf.Max(a.x, b.x) + halfWidthMask;
            float minY = Mathf.Min(a.y, b.y) - halfWidthMask;
            float maxY = Mathf.Max(a.y, b.y) + halfWidthMask;

            int px0 = Mathf.Max(0, Mathf.FloorToInt(minX));
            int px1 = Mathf.Min(maskW - 1, Mathf.CeilToInt(maxX));
            int py0 = Mathf.Max(0, Mathf.FloorToInt(minY));
            int py1 = Mathf.Min(maskH - 1, Mathf.CeilToInt(maxY));

            for (int py = py0; py <= py1; py++)
            {
                for (int px = px0; px <= px1; px++)
                {
                    Vector2 p = new Vector2(px + 0.5f, py + 0.5f);
                    Vector2 toP = p - a;
                    float along = Vector2.Dot(toP, dir) / lenMask;
                    if (along < 0f || along > 1f) continue;

                    float across = Vector2.Dot(toP, perp);
                    if (Mathf.Abs(across) > halfWidthMask) continue;
                    float ct = (across + halfWidthMask) / widthMask;

                    float lengthVal = EvalCurveRepeated(insert.lengthCurve, along, insert.repeatScaling, insert.repeats);
                    float crossVal = insert.crossSectionCurve.Evaluate(ct);
                    float cov = Mathf.Clamp01(lengthVal * crossVal * insert.coverage);
                    if (cov <= 0f) continue;

                    int idx = py * maskW + px;
                    var c = pixels[idx];

                    if (insert.target == PaintTarget.Snow)
                    {
                        float t = insert.erase ? 0f : 1f;
                        c.r = Mathf.Lerp(c.r, t, cov);
                    }
                    else if (insert.target == PaintTarget.Powder)
                    {
                        float t = insert.erase ? 0f : insert.powderDepth;
                        c.a = Mathf.Lerp(c.a, t, cov);
                    }
                    else
                    {
                        if (insert.erase)
                        {
                            c.b = Mathf.Lerp(c.b, 0f, cov);
                        }
                        else
                        {
                            c.g = markColor;
                            c.b = Mathf.Lerp(c.b, 1f, cov);
                        }
                    }

                    pixels[idx] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            UnityEditor.EditorUtility.SetDirty(tex);

            if (insert.target == PaintTarget.Powder)
            {
                UnityEditor.Undo.RecordObject(mat, "Enable Powder Layer");
                if (mat.HasProperty("_SnowMask4Channel")) mat.SetFloat("_SnowMask4Channel", 1f);
                if (mat.HasProperty("_ThirdFromAlpha")) mat.SetFloat("_ThirdFromAlpha", 1f);
                UnityEditor.EditorUtility.SetDirty(mat);
            }
#endif
        }

        Vector2 HeightmapToMaskPixel(int hx, int hy, int maskW, int maskH)
        {
            float u = (float)hx / (resX - 1);
            float v = (float)hy / (resY - 1);
            return new Vector2(u * maskW, (1f - v) * maskH);
        }

        public static float EvalCurveRepeated(AnimationCurve curve, float t, float scalePerRepeat, int repeats)
        {
            if (curve == null) return 0f;
            if (repeats <= 1) return curve.Evaluate(t);

            float[] scales = new float[repeats];
            float total = 0f;
            float current = 1f;
            for (int i = 0; i < repeats; i++)
            {
                scales[i] = current;
                total += current;
                current *= scalePerRepeat;
            }
            for (int i = 0; i < repeats; i++) scales[i] /= total;

            float cumStart = 0f;
            int section = repeats - 1;
            for (int i = 0; i < repeats; i++)
            {
                float cumEnd = cumStart + scales[i];
                if (t < cumEnd) { section = i; break; }
                cumStart = cumEnd;
            }
            float sectionEnd = cumStart + scales[section];
            float sectionT = sectionEnd > cumStart ? Mathf.InverseLerp(cumStart, sectionEnd, t) : 0f;
            return curve.Evaluate(sectionT);
        }

        public void BuildCopy(TerrainCopyInsert insert)
        {
            if (insert.sourceTerrain == null) return;
#if UNITY_EDITOR
            UnityEditor.Undo.RegisterCompleteObjectUndo(terrain.terrainData, "Build Copy: " + insert.name);
#endif

            var srcData = insert.sourceTerrain.terrainData;
            var dstData = terrain.terrainData;

            int srcRes = srcData.heightmapResolution;
            int dstRes = dstData.heightmapResolution;

            int sx0 = Mathf.Clamp(insert.srcStartX, 0, srcRes - 1);
            int sy0 = Mathf.Clamp(insert.srcStartY, 0, srcRes - 1);
            int sw = Mathf.Clamp(insert.srcSizeX, 1, srcRes - sx0);
            int sh = Mathf.Clamp(insert.srcSizeY, 1, srcRes - sy0);

            float srcPxX = srcData.size.x / (srcRes - 1);
            float srcPxZ = srcData.size.z / (srcRes - 1);
            float dstPxX = dstData.size.x / (dstRes - 1);
            float dstPxZ = dstData.size.z / (dstRes - 1);
            float stepX = dstPxX / srcPxX;
            float stepZ = dstPxZ / srcPxZ;

            int dx0 = Mathf.Clamp(insert.dstStartX, 0, dstRes - 1);
            int dy0 = Mathf.Clamp(insert.dstStartY, 0, dstRes - 1);
            int dw = Mathf.Min(Mathf.RoundToInt((sw - 1) / stepX) + 1, dstRes - dx0);
            int dh = Mathf.Min(Mathf.RoundToInt((sh - 1) / stepZ) + 1, dstRes - dy0);
            if (dw < 1 || dh < 1) return;

            float[,] srcHeights = srcData.GetHeights(sx0, sy0, sw, sh);
            float[,] dstHeights = dstData.GetHeights(dx0, dy0, dw, dh);

            float srcBaseY = insert.sourceTerrain.transform.position.y;
            float dstBaseY = terrain.transform.position.y;
            float srcSizeY = srcData.size.y;
            float dstSizeY = dstData.size.y;
            float ho = insert.heightOffset;
            float fall = insert.blendFalloff;
            bool convert = Mathf.Abs(srcSizeY - dstSizeY) > 0.001f
                || Mathf.Abs(srcBaseY - dstBaseY) > 0.001f
                || Mathf.Abs(ho) > 0.0001f;
            bool flushX0 = dx0 <= 0, flushX1 = dx0 + dw >= dstRes;
            bool flushY0 = dy0 <= 0, flushY1 = dy0 + dh >= dstRes;

            for (int y = 0; y < dh; y++)
            {
                float sy = Mathf.Min(y * stepZ, sh - 1);
                if (insert.mirrorZ) sy = (sh - 1) - sy;
                int syi = Mathf.FloorToInt(sy);
                int syj = Mathf.Min(syi + 1, sh - 1);
                float ty = sy - syi;

                for (int x = 0; x < dw; x++)
                {
                    float sx = Mathf.Min(x * stepX, sw - 1);
                    if (insert.mirrorX) sx = (sw - 1) - sx;
                    int sxi = Mathf.FloorToInt(sx);
                    int sxj = Mathf.Min(sxi + 1, sw - 1);
                    float tx = sx - sxi;

                    float h = Mathf.Lerp(
                        Mathf.Lerp(srcHeights[syi, sxi], srcHeights[syi, sxj], tx),
                        Mathf.Lerp(srcHeights[syj, sxi], srcHeights[syj, sxj], tx), ty);
                    if (convert)
                        h = Mathf.Clamp01((srcBaseY + h * srcSizeY + ho - dstBaseY) / dstSizeY);

                    float w = 1f;
                    if (fall > 0)
                    {
                        float uX = (dw <= 1) ? 0.5f : (float)x / (dw - 1);
                        float uY = (dh <= 1) ? 0.5f : (float)y / (dh - 1);
                        float edge = Mathf.Min(
                            Mathf.Min(flushX0 ? 1f : uX, flushX1 ? 1f : 1f - uX),
                            Mathf.Min(flushY0 ? 1f : uY, flushY1 ? 1f : 1f - uY));
                        float u = Mathf.Clamp01(edge / fall);
                        w = u * u * (3f - 2f * u);
                    }

                    dstHeights[y, x] = w >= 1f ? h : Mathf.Lerp(dstHeights[y, x], h, w);
                }
            }

            dstData.SetHeights(dx0, dy0, dstHeights);

            Debug.Log($"[BetterTerrainEditor] Copy '{insert.name}': '{insert.sourceTerrain.name}' [{sx0},{sy0} {sw}x{sh}] -> '{terrain.name}' [{dx0},{dy0} {dw}x{dh}]"
                + (insert.sourceTerrain == terrain ? " — WARNING: source is the target terrain, copying onto itself" : ""));

            if (insert.copySnowmask)
                CopySnowmaskRect(insert, sx0, sy0, sw, sh, dx0, dy0, dw, dh, srcRes, dstRes);
        }

        void CopySnowmaskRect(TerrainCopyInsert insert, int sx0, int sy0, int sw, int sh,
            int dx0, int dy0, int dw, int dh, int srcRes, int dstRes)
        {
            var srcMat = insert.sourceTerrain.materialTemplate;
            var dstMat = terrain.materialTemplate;
            var srcMask = srcMat != null && srcMat.HasProperty("_SnowMask") ? srcMat.GetTexture("_SnowMask") as Texture2D : null;
            var dstMask = dstMat != null && dstMat.HasProperty("_SnowMask") ? dstMat.GetTexture("_SnowMask") as Texture2D : null;
            if (srcMask == null || dstMask == null)
            {
                Debug.LogWarning("[BetterTerrainEditor] Copy snowmask skipped — source or destination terrain has no _SnowMask texture.");
                return;
            }
            if (!srcMask.isReadable || !dstMask.isReadable)
            {
                Debug.LogWarning("[BetterTerrainEditor] Copy snowmask skipped — enable Read/Write on both snow mask textures.");
                return;
            }

#if UNITY_EDITOR
            UnityEditor.Undo.RegisterCompleteObjectUndo(dstMask, "Build Copy Snowmask: " + insert.name);
#endif

            int smw = srcMask.width, smh = srcMask.height;
            int dmw = dstMask.width, dmh = dstMask.height;

            float maskStepX = (terrain.terrainData.size.x / (dstRes - 1)) / (insert.sourceTerrain.terrainData.size.x / (srcRes - 1));
            float maskStepZ = (terrain.terrainData.size.z / (dstRes - 1)) / (insert.sourceTerrain.terrainData.size.z / (srcRes - 1));

            float u0 = (float)dx0 / (dstRes - 1);
            float u1 = (float)(dx0 + dw - 1) / (dstRes - 1);
            float v0 = (float)dy0 / (dstRes - 1);
            float v1 = (float)(dy0 + dh - 1) / (dstRes - 1);

            int px0 = Mathf.Clamp(Mathf.RoundToInt(u0 * dmw), 0, dmw - 1);
            int px1 = Mathf.Clamp(Mathf.RoundToInt(u1 * dmw), 0, dmw - 1);
            int py0 = Mathf.Clamp(Mathf.RoundToInt((1f - v1) * dmh), 0, dmh - 1);
            int py1 = Mathf.Clamp(Mathf.RoundToInt((1f - v0) * dmh), 0, dmh - 1);
            if (px1 < px0 || py1 < py0) return;

            int rw = px1 - px0 + 1;
            int rh = py1 - py0 + 1;
            var dstPixels = dstMask.GetPixels(px0, py0, rw, rh);
            var srcPixels = srcMask.GetPixels();

            for (int py = py0; py <= py1; py++)
            {
                float v = 1f - (float)py / dmh;
                float fy = Mathf.Clamp01((v - v0) / Mathf.Max(1e-6f, v1 - v0));
                float sySample = Mathf.Min(fy * (dh - 1) * maskStepZ, sh - 1);
                if (insert.mirrorZ) sySample = (sh - 1) - sySample;
                float sv = (sy0 + sySample) / (srcRes - 1);
                int spy = Mathf.Clamp(Mathf.RoundToInt((1f - sv) * smh), 0, smh - 1);

                for (int px = px0; px <= px1; px++)
                {
                    float u = (float)px / dmw;
                    float fx = Mathf.Clamp01((u - u0) / Mathf.Max(1e-6f, u1 - u0));
                    float sxSample = Mathf.Min(fx * (dw - 1) * maskStepX, sw - 1);
                    if (insert.mirrorX) sxSample = (sw - 1) - sxSample;
                    float su = (sx0 + sxSample) / (srcRes - 1);
                    int spx = Mathf.Clamp(Mathf.RoundToInt(su * smw), 0, smw - 1);

                    dstPixels[(py - py0) * rw + (px - px0)] = srcPixels[spy * smw + spx];
                }
            }

            dstMask.SetPixels(px0, py0, rw, rh, dstPixels);
            dstMask.Apply();
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(dstMask);
#endif
        }

        void ReadBackRTData()
        {
            AsyncGPUReadback.Request(heightRT, 0, request =>
            {
                if (request.hasError) return;

                var raw = request.GetData<float>();
                float[,] heights = new float[resX, resY];
                for (int y = 0; y < resY; y++)
                    for (int x = 0; x < resX; x++)
                        heights[y, x] = raw[y * resX + x];

                data.SetHeightsDelayLOD(0, 0, heights);
                terrain.terrainData.SyncHeightmap();
            });
        }

    }

}