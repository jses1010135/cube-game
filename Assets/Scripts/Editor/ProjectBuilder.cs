using System.IO;
using CubeRhythm.Application;
using CubeRhythm.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CubeRhythm.EditorTools
{
    /// <summary>讓 GameSessionController.Quit 在 Editor 停止播放，而不讓 Application 組件參考 UnityEditor。</summary>
    [InitializeOnLoad]
    internal static class EditorPlayModeStop
    {
        static EditorPlayModeStop()
        {
            GameSessionController.StopPlayMode = () => EditorApplication.isPlaying = false;
        }
    }

    /// <summary>
    /// X-11。一次把貼圖、PlayfieldLayout、三個預製物、Main 場景與 Player Settings 建好。
    /// 可從選單執行，也可用 batchmode：-executeMethod CubeRhythm.EditorTools.ProjectBuilder.BuildAll
    /// 重複執行會覆寫場景與預製物，不會清除 PlayerPrefs。
    /// </summary>
    public static class ProjectBuilder
    {
        private const string ArtDir = "Assets/Art/Generated";
        private const string SettingsDir = "Assets/Settings";
        private const string PrefabDir = "Assets/Prefabs";
        private const string SceneDir = "Assets/Scenes";
        private const string ScenePath = SceneDir + "/Main.unity";
        private const string LayoutPath = SettingsDir + "/PlayfieldLayout.asset";
        private const int TextureSize = 128;

        private struct Sprites
        {
            public Sprite Square;
            public Sprite Circle;
            public Sprite Triangle;
            public Sprite GroundTile;
        }

        [MenuItem("Cube Rhythm/Build Project (sprites, prefabs, scene, settings)")]
        public static void BuildAll()
        {
            EnsureFolders();
            Sprites sprites = GenerateSprites();
            PlayfieldLayout layout = EnsureLayoutAsset();
            BuildPlayerPrefab(sprites);
            BuildMobPrefab(sprites);
            BuildBossPrefab(sprites);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            BuildScene();
            ApplyProjectSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Cube Rhythm: project build complete.");
        }

        /// <summary>
        /// 網頁版 demo，輸出到 docs/page/web。batchmode：-executeMethod CubeRhythm.EditorTools.ProjectBuilder.BuildWebGL
        /// 不壓縮，任何靜態伺服器都能直接放，不必設定 Content-Encoding。
        /// </summary>
        [MenuItem("Cube Rhythm/Build WebGL Demo")]
        public static void BuildWebGL()
        {
            ApplyProjectSettings();
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "docs/page/web",
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                throw new System.Exception("WebGL build failed: " + report.summary.result);
            }
        }

        [MenuItem("Cube Rhythm/Apply Project Settings Only")]
        public static void ApplyProjectSettings()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.defaultScreenWidth = 960;
            PlayerSettings.defaultScreenHeight = 540;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            int current = QualitySettings.GetQualityLevel();
            int count = QualitySettings.names.Length;
            for (int i = 0; i < count; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.vSyncCount = 0;
            }

            QualitySettings.SetQualityLevel(current, false);

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// 第一次在編輯器打開專案、Main 場景還不存在時，自動建一次。之後不再自動執行；
        /// 需要重建時用選單。
        /// </summary>
        [InitializeOnLoadMethod]
        private static void AutoBuildOnFirstLoad()
        {
            const string flag = "CubeRhythm.AutoBuildChecked";
            if (SessionState.GetBool(flag, false))
            {
                return;
            }

            SessionState.SetBool(flag, true);
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                return;
            }

            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                {
                    SessionState.SetBool(flag, false);
                    return;
                }

                Debug.Log("Cube Rhythm: Main.unity 不存在，自動建置專案資產。");
                BuildAll();
            };
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Art");
            EnsureFolder(ArtDir);
            EnsureFolder(SettingsDir);
            EnsureFolder(PrefabDir);
            EnsureFolder(SceneDir);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string name = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, name);
        }

        // ---------- 貼圖 ----------

        private static Sprites GenerateSprites()
        {
            var sprites = new Sprites
            {
                Square = WriteShape("square", (u, v) => true),
                Circle = WriteShape("circle", (u, v) =>
                {
                    float dx = u - 0.5f;
                    float dy = v - 0.5f;
                    return dx * dx + dy * dy <= 0.25f;
                }),
                Triangle = WriteShape("triangle", (u, v) => Mathf.Abs(v - 0.5f) <= 0.5f * u),
                GroundTile = WriteGroundTile()
            };
            return sprites;
        }

        private static Sprite WriteShape(string name, System.Func<float, float, bool> inside)
        {
            var tex = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
            const int sub = 4;
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < sub; sy++)
                    {
                        for (int sx = 0; sx < sub; sx++)
                        {
                            float u = (x + (sx + 0.5f) / sub) / TextureSize;
                            float v = (y + (sy + 0.5f) / sub) / TextureSize;
                            if (inside(u, v))
                            {
                                hit++;
                            }
                        }
                    }

                    float a = hit / (float)(sub * sub);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }

            return SaveSprite(name, tex);
        }

        private static Sprite WriteGroundTile()
        {
            var tex = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    tex.SetPixel(x, y, x < 4 ? Palette.GroundStripe : Palette.Ground);
                }
            }

            return SaveSprite("ground_tile", tex);
        }

        private static Sprite SaveSprite(string name, Texture2D tex)
        {
            tex.Apply();
            string path = ArtDir + "/" + name + ".png";
            string absolute = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", path));
            File.WriteAllBytes(absolute, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 1f;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new System.InvalidOperationException("Sprite import failed: " + path);
            }

            return sprite;
        }

        // ---------- 版面資產 ----------

        private static PlayfieldLayout EnsureLayoutAsset()
        {
            var layout = AssetDatabase.LoadAssetAtPath<PlayfieldLayout>(LayoutPath);
            if (layout == null)
            {
                layout = ScriptableObject.CreateInstance<PlayfieldLayout>();
                AssetDatabase.CreateAsset(layout, LayoutPath);
            }

            EditorUtility.SetDirty(layout);
            return layout;
        }

        // ---------- 預製物 ----------

        private static SpriteRenderer AddSpriteChild(Transform parent, string name, Sprite sprite, Color color, float worldSize, Vector2 localPos, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
            float scale = worldSize / TextureSize;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        private static T SavePrefab<T>(GameObject root, string path) where T : Component
        {
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            var component = saved != null ? saved.GetComponent<T>() : null;
            if (component == null)
            {
                throw new System.InvalidOperationException(
                    "Cube Rhythm: 預製物 " + path + " 存檔後缺少 " + typeof(T).Name
                    + "。MonoBehaviour 類別名稱必須與 .cs 檔名相同才能序列化。");
            }

            return component;
        }

        private static PlayerMotor BuildPlayerPrefab(Sprites s)
        {
            var root = new GameObject("Player");
            var motor = root.AddComponent<PlayerMotor>();
            AddSpriteChild(root.transform, "Body", s.Square, Palette.PlayerStroke, 52f, Vector2.zero, 30);
            AddSpriteChild(root.transform, "BodyFill", s.Square, Palette.PlayerFill, 48f, Vector2.zero, 31);
            AddSpriteChild(root.transform, "LampFrame", s.Square, Palette.LampFrame, 12f, new Vector2(0f, 10f), 32);
            SpriteRenderer lampFill = AddSpriteChild(root.transform, "LampFill", s.Square, Palette.PlayerFill, 8f, new Vector2(0f, 10f), 33);
            motor.Configure(lampFill);
            return SavePrefab<PlayerMotor>(root, PrefabDir + "/Player.prefab");
        }

        private static MobEnemy BuildMobPrefab(Sprites s)
        {
            var root = new GameObject("MobEnemy");
            var mob = root.AddComponent<MobEnemy>();
            SpriteRenderer outline = AddSpriteChild(root.transform, "Outline", s.Circle, Palette.Red, 44f, Vector2.zero, 10);
            SpriteRenderer fill = AddSpriteChild(root.transform, "Fill", s.Circle, Palette.EnemyFill, 38f, Vector2.zero, 11);
            mob.Configure(outline, fill, s.Triangle, s.Circle, s.Square);
            return SavePrefab<MobEnemy>(root, PrefabDir + "/MobEnemy.prefab");
        }

        private static BossView BuildBossPrefab(Sprites s)
        {
            var root = new GameObject("Boss");
            var view = root.AddComponent<BossView>();
            SpriteRenderer outline = AddSpriteChild(root.transform, "Outline", s.Square, Palette.Red, 104f, Vector2.zero, 20);
            SpriteRenderer fill = AddSpriteChild(root.transform, "Fill", s.Square, Palette.EnemyFill, 96f, Vector2.zero, 21);
            SpriteRenderer lamp = AddSpriteChild(root.transform, "Lamp", s.Square, Palette.Red, 20f, new Vector2(0f, 18f), 22);
            view.Configure(outline, fill, lamp, s.Triangle, s.Circle, s.Square);
            return SavePrefab<BossView>(root, PrefabDir + "/Boss.prefab");
        }

        // ---------- 場景 ----------

        private static T LoadRequired<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new System.InvalidOperationException("Cube Rhythm: 找不到資產 " + path + "，請先執行 Cube Rhythm/Build Project。");
            }

            return asset;
        }

        private static T InstantiatePrefab<T>(string path, Transform parent) where T : Component
        {
            var prefab = LoadRequired<GameObject>(path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (instance == null)
            {
                throw new System.InvalidOperationException("Cube Rhythm: 無法實例化預製物 " + path);
            }

            instance.transform.SetParent(parent, false);
            var component = instance.GetComponent<T>();
            if (component == null)
            {
                throw new System.InvalidOperationException("Cube Rhythm: 預製物 " + path + " 缺少元件 " + typeof(T).Name);
            }

            return component;
        }

        [MenuItem("Cube Rhythm/Rebuild Main Scene Only")]
        public static void BuildScene()
        {
            // 新場景會卸載未被引用的物件，所以所有資產都在這裡重新依路徑載入，
            // 不沿用前面步驟回傳的物件參考。
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var layout = LoadRequired<PlayfieldLayout>(LayoutPath);
            var s = new Sprites
            {
                Square = LoadRequired<Sprite>(ArtDir + "/square.png"),
                Circle = LoadRequired<Sprite>(ArtDir + "/circle.png"),
                Triangle = LoadRequired<Sprite>(ArtDir + "/triangle.png"),
                GroundTile = LoadRequired<Sprite>(ArtDir + "/ground_tile.png"),
            };
            var mobPrefab = LoadRequired<GameObject>(PrefabDir + "/MobEnemy.prefab").GetComponent<MobEnemy>();
            if (mobPrefab == null)
            {
                throw new System.InvalidOperationException("Cube Rhythm: MobEnemy.prefab 缺少 MobEnemy 元件。");
            }

            // Systems
            var systems = new GameObject("Systems");
            var controllerGo = new GameObject("GameSessionController");
            controllerGo.transform.SetParent(systems.transform, false);
            var controller = controllerGo.AddComponent<GameSessionController>();
            var bootstrapGo = new GameObject("LandscapeBootstrap");
            bootstrapGo.transform.SetParent(systems.transform, false);
            bootstrapGo.AddComponent<LandscapeBootstrap>();
            var keyboardGo = new GameObject("KeyboardInputBinder");
            keyboardGo.transform.SetParent(systems.transform, false);
            keyboardGo.AddComponent<KeyboardInputBinder>().Configure(controller);

            // World
            var world = new GameObject("World");
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.SetParent(world.transform, false);
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 270f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 100f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.CameraClear;
            cameraGo.AddComponent<AudioListener>();

            var groundGo = new GameObject("Ground");
            groundGo.transform.SetParent(world.transform, false);
            groundGo.AddComponent<GroundView>().Configure(controller, camera, s.GroundTile);

            PlayerMotor playerInstance = InstantiatePrefab<PlayerMotor>(PrefabDir + "/Player.prefab", world.transform);
            playerInstance.transform.position = new Vector3(layout.playerX, layout.lowY, 0f);

            var mobRoot = new GameObject("MobRoot");
            mobRoot.transform.SetParent(world.transform, false);

            var bossRoot = new GameObject("BossRoot");
            bossRoot.transform.SetParent(world.transform, false);
            BossView bossInstance = InstantiatePrefab<BossView>(PrefabDir + "/Boss.prefab", bossRoot.transform);
            bossInstance.transform.position = new Vector3(layout.bossAnchorX, layout.lowY, 0f);
            bossInstance.gameObject.SetActive(false);

            controller.Configure(layout, camera, playerInstance, mobPrefab, mobRoot.transform, bossInstance);

            // Canvas
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960f, 540f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<StandaloneInputModule>();

            BuildHud(canvasGo.transform, controller, font);
            BuildVirtualPad(canvasGo.transform, controller, font);
            BuildKeyboardHint(canvasGo.transform, controller, font);
            BuildPause(canvasGo.transform, controller, font);
            BuildResult(canvasGo.transform, controller, font);

            // C-24、DEC-59。最後一個子物件，蓋在其他面板上；按鈕與設定頁由 StartMenuView.Awake 在執行時建立。
            RectTransform startMenu = CreateRect("StartMenu", canvasGo.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            startMenu.gameObject.AddComponent<StartMenuView>().Configure(controller, null, null);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void BuildHud(Transform canvas, GameSessionController controller, Font font)
        {
            RectTransform hud = CreateRect("HUD", canvas, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var view = hud.gameObject.AddComponent<HUDView>();

            RectTransform bar = CreateRect("Bar", hud, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 56f));
            var barImage = bar.gameObject.AddComponent<Image>();
            barImage.color = Palette.HudBackground;
            barImage.raycastTarget = false;

            // 暫停鈕在頂欄左（原分數位置），FR-10、DEC-49。
            Button pause = CreateButton("PauseButton", hud, font, "暫停", 14, Palette.PadFill, Palette.PadStroke, Palette.HudText,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(20f, -28f), new Vector2(72f, 32f));

            // 分數標籤、分數值、公尺整組置中（規格書 1.6 §6.2）。
            RectTransform center = CreateRect("CenterGroup", hud, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -28f), new Vector2(0f, 30f));
            var layoutGroup = center.gameObject.AddComponent<HorizontalLayoutGroup>();
            layoutGroup.spacing = 24f;
            layoutGroup.childAlignment = TextAnchor.MiddleCenter;
            layoutGroup.childControlWidth = true;
            layoutGroup.childControlHeight = true;
            layoutGroup.childForceExpandWidth = false;
            layoutGroup.childForceExpandHeight = true;
            var fitter = center.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            Text scoreLabel = CreateText("ScoreLabel", center, font, "分數", 13, Palette.HudMuted, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 30f));
            Text scoreValue = CreateText("ScoreValue", center, font, "0", 18, Palette.HudText, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 30f));
            Text distanceValue = CreateText("DistanceValue", center, font, "0 m", 16, Palette.HudText, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 30f));
            scoreLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            scoreValue.horizontalOverflow = HorizontalWrapMode.Wrap;
            distanceValue.horizontalOverflow = HorizontalWrapMode.Wrap;

            RectTransform lives = CreateRect("Lives", hud, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            var cells = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform cell = CreateRect("Life" + (i + 1), lives, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                    new Vector2(-91f + i * 26f, -27f), new Vector2(18f, 18f));
                var img = cell.gameObject.AddComponent<Image>();
                img.color = Palette.HudText;
                img.raycastTarget = false;
                cells[i] = img;
            }

            scoreLabel.raycastTarget = false;
            scoreValue.raycastTarget = false;
            distanceValue.raycastTarget = false;
            view.Configure(controller, scoreValue, distanceValue, cells, hud.gameObject, pause);
        }

        /// <summary>C-22、FR-11。桌面輸入引導：與虛擬鍵同矩形的半透明提示（DEC-50）。</summary>
        private static void BuildKeyboardHint(Transform canvas, GameSessionController controller, Font font)
        {
            RectTransform hint = CreateRect("KeyboardHint", canvas, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var view = hint.gameObject.AddComponent<KeyboardHintView>();

            Color panel = Palette.HudBackground;
            panel.a = 0.18f;
            Color textColor = Palette.HudText;
            textColor.a = 0.55f;
            Color red = Palette.Red;
            red.a = 0.7f;
            Color green = Palette.Green;
            green.a = 0.7f;

            CreateHintBlock("LeftHint", hint, font, "空白鍵\n切換上下", 14, panel, textColor,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -200f), new Vector2(92f, 180f));
            // DEC-60。與紅綠虛擬鍵同矩形；文字在執行時由 ColorKeySettings 依設定改寫。
            Vector2 bottomRight = new Vector2(1f, 0f);
            CreateHintBlock("RedHint", hint, font, ColorKeySettings.RedHint(), 16, panel, red,
                bottomRight, bottomRight, bottomRight, VirtualPadView.RedKeyPosition, VirtualPadView.ColorKeySize);
            CreateHintBlock("GreenHint", hint, font, ColorKeySettings.GreenHint(), 16, panel, green,
                bottomRight, bottomRight, bottomRight, VirtualPadView.GreenKeyPosition, VirtualPadView.ColorKeySize);

            view.Configure(controller, hint.gameObject);
        }

        private static void CreateHintBlock(string name, Transform parent, Font font, string label, int fontSize, Color panelColor, Color textColor,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            RectTransform rt = CreateRect(name, parent, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = panelColor;
            image.raycastTarget = false;
            CreateText("Label", rt, font, label, fontSize, textColor, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        }

        /// <summary>C-21、FR-10。暫停面板，配色沿用結束畫面（DEC-49）。</summary>
        private static void BuildPause(Transform canvas, GameSessionController controller, Font font)
        {
            RectTransform pause = CreateRect("Pause", canvas, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var view = pause.gameObject.AddComponent<PauseView>();

            RectTransform panel = CreateRect("Panel", pause, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var panelImage = panel.gameObject.AddComponent<Image>();
            Color backdrop = Palette.CameraClear;
            backdrop.a = 0.94f;
            panelImage.color = backdrop;

            CreateText("Caption", panel, font, "當前積分", 14, Palette.HudMuted, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(300f, 24f));
            Text scoreValue = CreateText("ScoreValue", panel, font, "0", 24, Palette.HudText, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(300f, 40f));
            Button resume = CreateButton("Resume", panel, font, "繼續遊戲", 16, Palette.RestartButton, Palette.RestartButton, Palette.RestartText,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(220f, 48f));
            Button returnToMenu = CreateButton("ReturnToMenu", panel, font, "回到開始介面", 16, Palette.RestartButton, Palette.RestartButton, Palette.RestartText,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(220f, 48f));
            Button quit = CreateButton("Quit", panel, font, "退出", 16, Palette.RestartButton, Palette.RestartButton, Palette.RestartText,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -160f), new Vector2(220f, 48f));

            panel.gameObject.SetActive(false);

            RectTransform countdown = CreateRect("Countdown", pause, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var countdownImage = countdown.gameObject.AddComponent<Image>();
            countdownImage.color = backdrop;
            Text countdownValue = CreateText("Value", countdown, font, "3", 72, Palette.HudText, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 120f));
            countdown.gameObject.SetActive(false);

            view.Configure(controller, panel.gameObject, scoreValue, resume, quit, countdown.gameObject, countdownValue, returnToMenu);
        }

        private static void BuildVirtualPad(Transform canvas, GameSessionController controller, Font font)
        {
            RectTransform pad = CreateRect("VirtualPad", canvas, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var view = pad.gameObject.AddComponent<VirtualPadView>();

            RectTransform left = CreateRect("LeftGroup", pad, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            Button switchHeight = CreateButton("SwitchHeight", left, font, "換高", 16, Palette.PadFill, Palette.PadStroke, Palette.HudText,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -200f), new Vector2(92f, 180f));

            // DEC-60。紅綠鍵在右下角左右排列：紅左、綠右。
            Vector2 bottomRight = new Vector2(1f, 0f);
            RectTransform right = CreateRect("RightGroup", pad, bottomRight, bottomRight, bottomRight, Vector2.zero, Vector2.zero);
            Button red = CreateButton("Red", right, font, "紅", 16, Palette.PadFill, Palette.Red, Palette.Red,
                bottomRight, bottomRight, bottomRight, VirtualPadView.RedKeyPosition, VirtualPadView.ColorKeySize);
            Button green = CreateButton("Green", right, font, "綠", 16, Palette.PadFill, Palette.Green, Palette.Green,
                bottomRight, bottomRight, bottomRight, VirtualPadView.GreenKeyPosition, VirtualPadView.ColorKeySize);

            view.Configure(controller, switchHeight, red, green, left, right, pad.gameObject);
        }

        private static void BuildResult(Transform canvas, GameSessionController controller, Font font)
        {
            RectTransform result = CreateRect("Result", canvas, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var view = result.gameObject.AddComponent<ResultView>();

            RectTransform panel = CreateRect("Panel", result, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var panelImage = panel.gameObject.AddComponent<Image>();
            Color backdrop = Palette.CameraClear;
            backdrop.a = 0.94f;
            panelImage.color = backdrop;

            CreateText("ScoreCaption", panel, font, "本次分數", 14, Palette.HudMuted, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 102f), new Vector2(300f, 24f));
            Text scoreValue = CreateText("ScoreValue", panel, font, "0", 24, Palette.HudText, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 56f), new Vector2(300f, 40f));
            CreateText("HighCaption", panel, font, "最高分", 14, Palette.HudMuted, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(300f, 24f));
            Text highValue = CreateText("HighValue", panel, font, "0", 24, Palette.HudText, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -52f), new Vector2(300f, 40f));
            Button restart = CreateButton("Restart", panel, font, "重來", 16, Palette.RestartButton, Palette.RestartButton, Palette.RestartText,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -126f), new Vector2(160f, 48f));

            panel.gameObject.SetActive(false);
            view.Configure(controller, panel.gameObject, scoreValue, highValue, restart);
        }

        // ---------- UI 小工具 ----------

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return rt;
        }

        private static Text CreateText(string name, Transform parent, Font font, string content, int size, Color color, TextAnchor alignment,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            RectTransform rt = CreateRect(name, parent, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(string name, Transform parent, Font font, string label, int fontSize, Color fill, Color stroke, Color textColor,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            RectTransform rt = CreateRect(name, parent, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = fill;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = stroke;
            outline.effectDistance = new Vector2(2f, -2f);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            button.colors = colors;

            CreateText("Label", rt, font, label, fontSize, textColor, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return button;
        }
    }
}
