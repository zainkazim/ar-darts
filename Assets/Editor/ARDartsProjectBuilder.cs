using System.IO;
using ARDarts;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARCore;
using UnityEngine.XR.Management;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;

namespace ARDartsEditor
{
    public static class ARDartsProjectBuilder
    {
        private const string ScenePath = "Assets/Scenes/ARDarts.unity";
        private const string BoardPrefabPath = "Assets/Prefabs/Dartboard.prefab";
        private const string DartPrefabPath = "Assets/Prefabs/Dart.prefab";

        [InitializeOnLoadMethod]
        private static void AutoBuildMissingScene()
        {
            if (SessionState.GetBool("ARDarts.AutoBuildAttempted", false))
                return;

            SessionState.SetBool("ARDarts.AutoBuildAttempted", true);
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(ScenePath))
                    Build();
            };
        }

        [MenuItem("Tools/AR Darts/Rebuild Playable Scene")]
        public static void Build()
        {
            EnsureFolders();
            GameObject boardPrefab = CreateBoardPrefab();
            GameObject dartPrefab = CreateDartPrefab();
            CreateScene(boardPrefab, dartPrefab);
            ConfigurePlayer();
            ConfigureXRLoaders();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("Tools/AR Darts/Build Android APK")]
        public static void BuildAndroidApk()
        {
            Build();
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string buildsPath = Path.Combine(projectRoot, "Builds");
            Directory.CreateDirectory(buildsPath);

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(buildsPath, "ARDarts.apk"),
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            BuildPipeline.BuildPlayer(options);
        }

        private static void EnsureFolders()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Prefabs");
        }

        private static GameObject CreateBoardPrefab()
        {
            GameObject root = new GameObject("Dartboard");
            root.AddComponent<DartboardScorer>();

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Board Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.45f, 0.03f, 0.45f);
            body.GetComponent<Renderer>().sharedMaterial = Material("Board Black", new Color(0.02f, 0.02f, 0.018f));
            Object.DestroyImmediate(body.GetComponent<Collider>());
            MeshCollider collider = body.AddComponent<MeshCollider>();
            collider.sharedMesh = body.GetComponent<MeshFilter>().sharedMesh;

            CreateDisc(root.transform, "Outer Double Ring", 0.173f, new Color(0.75f, 0.05f, 0.05f), 0.018f);
            CreateDisc(root.transform, "Triple Ring", 0.108f, new Color(0.05f, 0.45f, 0.18f), 0.02f);
            CreateDisc(root.transform, "Outer Bull", 0.032f, new Color(0.05f, 0.45f, 0.18f), 0.023f);
            CreateDisc(root.transform, "Inner Bull", 0.013f, new Color(0.85f, 0.05f, 0.05f), 0.026f);

            for (int i = 0; i < 20; i++)
            {
                GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                marker.name = "Segment Marker " + i;
                marker.transform.SetParent(root.transform, false);
                marker.transform.localScale = new Vector3(0.0025f, 0.004f, 0.17f);
                marker.transform.localPosition = Vector3.zero;
                marker.transform.localRotation = Quaternion.Euler(0f, i * 18f, 0f);
                marker.GetComponent<Renderer>().sharedMaterial = Material("Segment White", new Color(0.85f, 0.82f, 0.72f));
                Object.DestroyImmediate(marker.GetComponent<Collider>());
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BoardPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void CreateDisc(Transform parent, string name, float radius, Color color, float y)
        {
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = name;
            disc.transform.SetParent(parent, false);
            disc.transform.localPosition = new Vector3(0f, y, 0f);
            disc.transform.localScale = new Vector3(radius * 2f, 0.004f, radius * 2f);
            disc.GetComponent<Renderer>().sharedMaterial = Material(name + " Material", color);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
        }

        private static GameObject CreateDartPrefab()
        {
            GameObject root = new GameObject("Dart");
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.mass = 0.035f;
            body.drag = 0.01f;
            body.angularDrag = 0.05f;
            CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
            collider.direction = 2;
            collider.radius = 0.008f;
            collider.height = 0.24f;
            collider.center = Vector3.zero;
            root.AddComponent<DartProjectile>();

            GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.name = "Shaft";
            shaft.transform.SetParent(root.transform, false);
            shaft.transform.localScale = new Vector3(0.012f, 0.09f, 0.012f);
            shaft.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shaft.GetComponent<Renderer>().sharedMaterial = Material("Dart Blue", new Color(0.05f, 0.25f, 0.95f));
            Object.DestroyImmediate(shaft.GetComponent<Collider>());

            GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            nose.name = "Tip";
            nose.transform.SetParent(root.transform, false);
            nose.transform.localPosition = new Vector3(0f, 0f, 0.12f);
            nose.transform.localScale = new Vector3(0.018f, 0.018f, 0.035f);
            nose.GetComponent<Renderer>().sharedMaterial = Material("Dart Metal", new Color(0.75f, 0.75f, 0.72f));
            Object.DestroyImmediate(nose.GetComponent<Collider>());

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, DartPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void CreateScene(GameObject boardPrefab, GameObject dartPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject arSession = new GameObject("AR Session");
            arSession.AddComponent<ARSession>();

            GameObject origin = new GameObject("AR Session Origin");
            ARSessionOrigin sessionOrigin = origin.AddComponent<ARSessionOrigin>();
            ARRaycastManager raycastManager = origin.AddComponent<ARRaycastManager>();
            ARPlaneManager planeManager = origin.AddComponent<ARPlaneManager>();
            ARAnchorManager anchorManager = origin.AddComponent<ARAnchorManager>();

            GameObject cameraObject = new GameObject("AR Camera");
            cameraObject.transform.SetParent(origin.transform, false);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 50f;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<ARCameraManager>();
            cameraObject.AddComponent<ARCameraBackground>();
            cameraObject.AddComponent<ARPoseDriver>();
            sessionOrigin.camera = camera;

            GameObject canvas = CreateCanvas(out Text status, out Text score, out Text darts, out Button reset);

            GameObject managerObject = new GameObject("AR Darts Game Manager");
            ARDartsGameManager manager = managerObject.AddComponent<ARDartsGameManager>();
            SerializedObject serialized = new SerializedObject(manager);
            serialized.FindProperty("arCamera").objectReferenceValue = camera;
            serialized.FindProperty("raycastManager").objectReferenceValue = raycastManager;
            serialized.FindProperty("planeManager").objectReferenceValue = planeManager;
            serialized.FindProperty("anchorManager").objectReferenceValue = anchorManager;
            serialized.FindProperty("dartboardPrefab").objectReferenceValue = boardPrefab;
            serialized.FindProperty("dartPrefab").objectReferenceValue = dartPrefab;
            serialized.FindProperty("statusText").objectReferenceValue = status;
            serialized.FindProperty("scoreText").objectReferenceValue = score;
            serialized.FindProperty("dartsText").objectReferenceValue = darts;
            serialized.FindProperty("resetButton").objectReferenceValue = reset;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Selection.activeObject = managerObject;
        }

        private static GameObject CreateCanvas(out Text status, out Text score, out Text darts, out Button reset)
        {
            GameObject canvasObject = new GameObject("HUD");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            canvasObject.AddComponent<GraphicRaycaster>();

            status = TextElement(canvasObject.transform, "Status", "Scan a surface, then tap to place the board.", 36, TextAnchor.UpperCenter);
            RectTransform statusRect = status.rectTransform;
            statusRect.anchorMin = new Vector2(0.06f, 0.86f);
            statusRect.anchorMax = new Vector2(0.94f, 0.98f);
            statusRect.offsetMin = Vector2.zero;
            statusRect.offsetMax = Vector2.zero;

            score = TextElement(canvasObject.transform, "Score", "Score 0", 42, TextAnchor.MiddleLeft);
            RectTransform scoreRect = score.rectTransform;
            scoreRect.anchorMin = new Vector2(0.05f, 0.05f);
            scoreRect.anchorMax = new Vector2(0.45f, 0.12f);
            scoreRect.offsetMin = Vector2.zero;
            scoreRect.offsetMax = Vector2.zero;

            darts = TextElement(canvasObject.transform, "Darts", "Darts 0", 42, TextAnchor.MiddleRight);
            RectTransform dartsRect = darts.rectTransform;
            dartsRect.anchorMin = new Vector2(0.55f, 0.05f);
            dartsRect.anchorMax = new Vector2(0.95f, 0.12f);
            dartsRect.offsetMin = Vector2.zero;
            dartsRect.offsetMax = Vector2.zero;

            reset = ButtonElement(canvasObject.transform, "Reset");
            RectTransform resetRect = reset.GetComponent<RectTransform>();
            resetRect.anchorMin = new Vector2(0.36f, 0.14f);
            resetRect.anchorMax = new Vector2(0.64f, 0.20f);
            resetRect.offsetMin = Vector2.zero;
            resetRect.offsetMax = Vector2.zero;

            return canvasObject;
        }

        private static Text TextElement(Transform parent, string name, string value, int size, TextAnchor anchor)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Text text = obj.AddComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = size;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 20;
            text.resizeTextMaxSize = size;
            text.color = Color.white;
            text.alignment = anchor;
            return text;
        }

        private static Button ButtonElement(Transform parent, string label)
        {
            GameObject obj = new GameObject(label + " Button");
            obj.transform.SetParent(parent, false);
            Image image = obj.AddComponent<Image>();
            image.color = new Color(0.04f, 0.04f, 0.04f, 0.72f);
            Button button = obj.AddComponent<Button>();

            Text text = TextElement(obj.transform, "Label", label, 32, TextAnchor.MiddleCenter);
            RectTransform rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            text.color = Color.white;
            return button;
        }

        private static Material Material(string name, Color color)
        {
            Material material = new Material(Shader.Find("Standard"));
            material.name = name;
            material.color = color;
            return material;
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.productName = "AR Darts";
            PlayerSettings.companyName = "Zain Ali";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.zainali.ardarts");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        }

        private static void ConfigureXRLoaders()
        {
            XRGeneralSettingsPerBuildTarget settings = GetOrCreateXRSettings();
            if (!settings.HasSettingsForBuildTarget(BuildTargetGroup.Android))
                settings.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Android);

            if (!settings.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android))
                settings.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);

            XRManagerSettings manager = settings.ManagerSettingsForBuildTarget(BuildTargetGroup.Android);
            XRPackageMetadataStore.AssignLoader(manager, typeof(ARCoreLoader).FullName, BuildTargetGroup.Android);
        }

        private static XRGeneralSettingsPerBuildTarget GetOrCreateXRSettings()
        {
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget settings);
            if (settings != null)
                return settings;

            Directory.CreateDirectory("Assets/XR");
            settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(settings, "Assets/XR/XRGeneralSettings.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, settings, true);
            AssetDatabase.SaveAssets();
            return settings;
        }
    }
}
