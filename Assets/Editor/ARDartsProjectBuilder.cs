using System.IO;
using ARDarts;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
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
        private const string BoardPicturePath = "Assets/Materials/Board Face.png";
        private const string SurfacePrefabPath = "Assets/Prefabs/Surface.prefab";
        private const string DartPrefabPath = "Assets/Prefabs/Dart.prefab";

        [InitializeOnLoadMethod]
        private static void AutoBuildMissingScene()
        {
            if (SessionState.GetBool("ARDarts.AutoBuildAttempted", false))
                return;

            SessionState.SetBool("ARDarts.AutoBuildAttempted", true);
            EditorApplication.delayCall += () =>
            {
                // The painted board is made here, so an old checkout gets the finished scene on first opening.
                if (!File.Exists(ScenePath) || !File.Exists(BoardPicturePath))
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
            BuildApp(BuildTargetGroup.Android, BuildTarget.Android, "ARDarts.apk");
        }

        [MenuItem("Tools/AR Darts/Build PC Version")]
        public static void BuildPcVersion()
        {
            BuildApp(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64, "PC/AR Darts.exe");
        }

        private static void BuildApp(BuildTargetGroup group, BuildTarget target, string file)
        {
            Build();
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string buildsPath = Path.Combine(projectRoot, "Builds");
            Directory.CreateDirectory(buildsPath);

            EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(buildsPath, file),
                target = target,
                targetGroup = group,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.InvalidOperationException(file + " was not built: " + report.summary.totalErrors + " errors.");
        }

        private static void EnsureFolders()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Prefabs");
            Directory.CreateDirectory("Assets/Materials");
            AssetDatabase.Refresh();
        }

        private static GameObject CreateBoardPrefab()
        {
            GameObject root = new GameObject("Dartboard");
            root.AddComponent<DartboardScorer>();

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Board Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.45f, 0.015f, 0.45f);
            body.GetComponent<Renderer>().sharedMaterial = Material("Board Black", new Color(0.02f, 0.02f, 0.018f));
            Object.DestroyImmediate(body.GetComponent<Collider>());
            MeshCollider collider = body.AddComponent<MeshCollider>();
            collider.sharedMesh = body.GetComponent<MeshFilter>().sharedMesh;

            GameObject face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name = "Board Face";
            face.transform.SetParent(root.transform, false);
            face.transform.localPosition = new Vector3(0f, 0.016f, 0f);
            face.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            face.transform.localScale = Vector3.one * DartboardLayout.BoardRadius * 2f;
            face.GetComponent<Renderer>().sharedMaterial = BoardFaceMaterial();
            Object.DestroyImmediate(face.GetComponent<Collider>());

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BoardPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Paints the board from the scoring rules, so the picture and the score cannot disagree.</summary>
        private static Material BoardFaceMaterial()
        {
            const int size = 1024;
            Texture2D picture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            for (int row = 0; row < size; row++)
            {
                for (int column = 0; column < size; column++)
                {
                    float x = ((column + 0.5f) / size - 0.5f) * 2f * DartboardLayout.BoardRadius;
                    float y = ((row + 0.5f) / size - 0.5f) * 2f * DartboardLayout.BoardRadius;
                    int rgb = DartboardLayout.ColorAt(x, y);
                    bool onBoard = x * x + y * y <= DartboardLayout.BoardRadius * DartboardLayout.BoardRadius;
                    pixels[row * size + column] = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)(onBoard ? 255 : 0));
                }
            }

            picture.SetPixels32(pixels);
            File.WriteAllBytes(BoardPicturePath, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(BoardPicturePath);

            Material material = Material("Board Face", Color.white, "Unlit/Transparent Cutout");
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(BoardPicturePath);
            EditorUtility.SetDirty(material);
            return material;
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

        /// <summary>Tints every surface the phone has found, so the player can see where the board can go.</summary>
        private static GameObject CreateSurfacePrefab()
        {
            GameObject root = new GameObject("Surface", typeof(ARPlane), typeof(MeshFilter), typeof(MeshRenderer), typeof(ARPlaneMeshVisualizer));
            root.GetComponent<MeshRenderer>().sharedMaterial = Material("Surface", new Color(0.2f, 0.6f, 1f, 0.25f), "Sprites/Default");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, SurfacePrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void CreateScene(GameObject boardPrefab, GameObject dartPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject arSession = new GameObject("AR Session");
            ARSession session = arSession.AddComponent<ARSession>();

            GameObject origin = new GameObject("AR Session Origin");
            ARSessionOrigin sessionOrigin = origin.AddComponent<ARSessionOrigin>();
            ARRaycastManager raycastManager = origin.AddComponent<ARRaycastManager>();
            ARPlaneManager planeManager = origin.AddComponent<ARPlaneManager>();
            planeManager.planePrefab = CreateSurfacePrefab();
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

            // Without a light the darts look black.
            Light light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, 30f, 0f);

            GameObject canvas = CreateCanvas(out Text status, out Text score, out Text darts, out Button reset, out Button move);

            // Without this the Reset button cannot be pressed.
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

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
            serialized.FindProperty("moveButton").objectReferenceValue = move;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AddPcMode(manager, session, camera, canvas.transform);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Selection.activeObject = managerObject;
        }

        /// <summary>The wall and the aiming mark stay hidden on a phone.</summary>
        private static void AddPcMode(ARDartsGameManager manager, ARSession session, Camera camera, Transform canvas)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Quad);
            wall.name = "PC Wall";
            wall.transform.position = new Vector3(0f, 1.73f, 2.4f);
            wall.transform.localScale = new Vector3(12f, 8f, 1f);
            wall.GetComponent<Renderer>().sharedMaterial = Material("PC Wall", new Color(0.36f, 0.42f, 0.46f), "Unlit/Color");
            Object.DestroyImmediate(wall.GetComponent<Collider>());
            wall.SetActive(false);

            GameObject crosshair = TextElement(canvas, "PC Crosshair", "+", 60, TextAnchor.MiddleCenter).gameObject;
            crosshair.GetComponent<Text>().color = new Color(1f, 0.85f, 0.1f);
            RectTransform rect = crosshair.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(100f, 100f);
            crosshair.SetActive(false);

            SerializedObject serialized = new SerializedObject(new GameObject("PC Mode").AddComponent<PcMode>());
            serialized.FindProperty("game").objectReferenceValue = manager;
            serialized.FindProperty("session").objectReferenceValue = session;
            serialized.FindProperty("playerCamera").objectReferenceValue = camera;
            serialized.FindProperty("room").objectReferenceValue = wall;
            serialized.FindProperty("crosshair").objectReferenceValue = crosshair;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateCanvas(out Text status, out Text score, out Text darts, out Button reset, out Button move)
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
            resetRect.anchorMin = new Vector2(0.54f, 0.14f);
            resetRect.anchorMax = new Vector2(0.94f, 0.20f);
            resetRect.offsetMin = Vector2.zero;
            resetRect.offsetMax = Vector2.zero;

            move = ButtonElement(canvasObject.transform, "Move board");
            RectTransform moveRect = move.GetComponent<RectTransform>();
            moveRect.anchorMin = new Vector2(0.06f, 0.14f);
            moveRect.anchorMax = new Vector2(0.46f, 0.20f);
            moveRect.offsetMin = Vector2.zero;
            moveRect.offsetMax = Vector2.zero;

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
            text.raycastTarget = false;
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

        /// <summary>Saved as a file. A material that exists only in memory is lost when the prefab is saved, and shows up pink.</summary>
        private static Material Material(string name, Color color, string shader = "Standard")
        {
            string path = "Assets/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find(shader);
            if (material.HasProperty("_Color"))
                material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.productName = "AR Darts";
            PlayerSettings.companyName = "Zain Ali";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.zainali.ardarts");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.zainali.ardarts");
            PlayerSettings.iOS.targetOSVersionString = "11.0";
            PlayerSettings.iOS.cameraUsageDescription = "The camera shows the room and the dartboard in it.";
            // Newer phones only install 64-bit apps.
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            // This ARCore version does not support Vulkan.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        }

        private static void ConfigureXRLoaders()
        {
            AssignLoader(BuildTargetGroup.Android, typeof(ARCoreLoader).FullName);
            AssignLoader(BuildTargetGroup.iOS, "UnityEngine.XR.ARKit.ARKitLoader");
        }

        private static void AssignLoader(BuildTargetGroup target, string loader)
        {
            XRGeneralSettingsPerBuildTarget settings = GetOrCreateXRSettings();
            if (!settings.HasSettingsForBuildTarget(target))
                settings.CreateDefaultSettingsForBuildTarget(target);

            if (!settings.HasManagerSettingsForBuildTarget(target))
                settings.CreateDefaultManagerSettingsForBuildTarget(target);

            if (!XRPackageMetadataStore.AssignLoader(settings.ManagerSettingsForBuildTarget(target), loader, target))
                Debug.LogWarning("AR is not set up for " + target + ". Install that build module in Unity Hub if you need it.");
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
