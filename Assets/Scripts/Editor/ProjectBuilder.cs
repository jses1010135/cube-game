using System.Collections.Generic;
using System.IO;
using CubeRhythm.Application;
using CubeRhythm.Presentation;
using UnityEditor;
using UnityEditor.Build;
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
    /// X-11。一次把貼圖匯入設定、PlayfieldLayout、三個預製物、Main 場景與 Player Settings 建好。
    /// 可從選單執行，也可用 batchmode：-executeMethod CubeRhythm.EditorTools.ProjectBuilder.BuildAll
    /// 重複執行會覆寫場景與預製物，不會清除 PlayerPrefs。
    /// </summary>
    public static class ProjectBuilder
    {
        private const string ArtDir = "Assets/Art/Pixel";
        private const string SettingsDir = "Assets/Settings";
        private const string PrefabDir = "Assets/Prefabs";
        private const string SceneDir = "Assets/Scenes";
        private const string ScenePath = SceneDir + "/Main.unity";
        private const string LayoutPath = SettingsDir + "/PlayfieldLayout.asset";

        [MenuItem("Cube Rhythm/Build Project (sprite import, prefabs, scene, settings)")]
        public static void BuildAll()
        {
            EnsureFolders();
            ImportPixelArt();
            ImportFont();
            PlayfieldLayout layout = EnsureLayoutAsset();
            BuildPlayerPrefab();
            BuildMobPrefab();
            BuildBossPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            BuildScene();
            ApplyProjectSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Cube Rhythm: project build complete.");
        }

        /// <summary>
        /// 網頁版 demo，輸出到 docs/page/main（GitHub Pages）。batchmode：-executeMethod CubeRhythm.EditorTools.ProjectBuilder.BuildWebGL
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
                locationPathName = "docs/page/main",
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
            PlayerSettings.productName = StartMenuView.GameName;
            // 識別碼預設由產品名稱推導，中文名稱會推導出無效的識別碼。固定成改名前的值（DEC-80）。
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.DefaultCompany.cube-game");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.DefaultCompany.cube-game");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.DefaultCompany.cubegame");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.defaultScreenWidth = 960;
            PlayerSettings.defaultScreenHeight = 540;
            PlayerSettings.defaultWebScreenWidth = 960;
            PlayerSettings.defaultWebScreenHeight = 540;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            int current = QualitySettings.GetQualityLevel();
            int count = QualitySettings.names.Length;
            for (int i = 0; i < count; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.vSyncCount = 1;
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

        /// <summary>
        /// DEC-74。圖由 docs/implement/art/export.py 產生，這裡只設定匯入：1 個 texel＝2 個世界單位、不平滑、不壓縮。
        /// </summary>
        private static void ImportPixelArt()
        {
            AssetDatabase.Refresh();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtDir }))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 0.5f;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        }

        /// <summary>DEC-74。不做平滑，字的點才和圖一樣銳利。</summary>
        private static void ImportFont()
        {
            var importer = (TrueTypeFontImporter)AssetImporter.GetAtPath("Assets/Resources/" + UiFont.ResourcePath + ".ttf");
            importer.fontRenderingMode = FontRenderingMode.HintedRaster;
            importer.fontSize = 24;
            importer.SaveAndReimport();
        }

        private static Sprite Pixel(string name)
        {
            return LoadRequired<Sprite>(ArtDir + "/" + name + ".png");
        }

        /// <summary>依序載入 name_0、name_1…</summary>
        private static Sprite[] PixelFrames(string name, int count)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                frames[i] = Pixel(name + "_" + i);
            }

            return frames;
        }

        /// <summary>順序同 EnemyShape，再依 colors。</summary>
        private static Sprite[] ShapeColors(string[] shapes, params string[] colors)
        {
            var sprites = new List<Sprite>();
            foreach (string shape in shapes)
            {
                foreach (string color in colors)
                {
                    sprites.Add(Pixel(shape + "_" + color));
                }
            }

            return sprites.ToArray();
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

        /// <summary>圖不縮放（DEC-74），大小由圖本身決定。</summary>
        private static SpriteRenderer AddSpriteChild(Transform parent, string name, Sprite sprite, Vector2 localPos, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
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

        private static PlayerMotor BuildPlayerPrefab()
        {
            var swing = new List<Sprite>();
            var slashes = new List<Sprite>();
            foreach (string color in new[] { "red", "green" })
            {
                foreach (string motion in new[] { "down", "up", "side" })
                {
                    swing.Add(Pixel("ronin_" + motion + "_0_" + color));
                    swing.Add(Pixel("ronin_" + motion + "_1_" + color));
                    slashes.AddRange(PixelFrames("slash_" + motion + "_" + color, 5));
                }
            }

            var art = new PlayerArt
            {
                idle = PixelFrames("ronin_idle", 4),
                air = PixelFrames("ronin_air", 4),
                swing = swing.ToArray(),
                slash = slashes.ToArray(),
                fall = PixelFrames("ronin_fall", 8),
                ghost = PixelFrames("teleport_ghost", 3),
                flash = PixelFrames("teleport_flash", 3),
                heal = PixelFrames("heal_ring", 7)
            };

            var root = new GameObject("Player");
            var motor = root.AddComponent<PlayerMotor>();
            // 圖的身體中心在圖中央下方 2 點，往上 4 單位對齊判定中心。判定仍由 PlayfieldLayout.playerSize 決定。
            var bodyOffset = new Vector2(0f, 4f);
            SpriteRenderer body = AddSpriteChild(root.transform, "Body", art.idle[0], bodyOffset, 30);
            SpriteRenderer slash = AddSpriteChild(root.transform, "Slash", art.slash[0], Vector2.zero, 5);
            SpriteRenderer ghost = AddSpriteChild(root.transform, "Ghost", art.ghost[0], bodyOffset, 5);
            SpriteRenderer flash = AddSpriteChild(root.transform, "Flash", art.flash[0], Vector2.zero, 5);
            SpriteRenderer heal = AddSpriteChild(root.transform, "Heal", art.heal[0], bodyOffset, 31);
            heal.enabled = false;
            slash.enabled = false;
            ghost.enabled = false;
            flash.enabled = false;
            motor.Configure(body, slash, ghost, flash, heal, art);
            return SavePrefab<PlayerMotor>(root, PrefabDir + "/Player.prefab");
        }

        private static MobEnemy BuildMobPrefab()
        {
            Sprite[] sprites = ShapeColors(new[] { "umbrella", "lantern", "wall" }, "red", "green");
            var root = new GameObject("MobEnemy");
            var mob = root.AddComponent<MobEnemy>();
            mob.Configure(AddSpriteChild(root.transform, "Body", sprites[0], Vector2.zero, 10), sprites);
            return SavePrefab<MobEnemy>(root, PrefabDir + "/MobEnemy.prefab");
        }

        private static BossView BuildBossPrefab()
        {
            Sprite[] sprites = ShapeColors(new[] { "tengu", "wheel", "skeleton" }, "gray", "red", "green");
            var root = new GameObject("Boss");
            var view = root.AddComponent<BossView>();
            view.Configure(AddSpriteChild(root.transform, "Body", sprites[0], Vector2.zero, 20), sprites);
            return SavePrefab<BossView>(root, PrefabDir + "/Boss.prefab");
        }

        /// <summary>C-27、系統規格書 §6.10。倍率、順序與週期都在這裡。</summary>
        private static void BuildScenery(Transform world, GameSessionController controller, Camera camera)
        {
            var go = new GameObject("Scenery");
            go.transform.SetParent(world, false);
            const float screen = 960f;
            // 太陽、月亮只有一個：週期大到第二個永遠在畫面外。
            const float single = 100000f;
            var sunPosition = new Vector2(320f, 154f);
            var layers = new[]
            {
                SceneryLayer("Sky", "sky_day", "sky_night", 0f, screen, -100),
                SceneryLayer("Stars", null, "stars", 0f, screen, -90),
                SceneryLayer("Sun", "sun", null, 0f, single, -88, sunPosition),
                SceneryLayer("Moon", null, "moon", 0f, single, -88, sunPosition),
                SceneryLayer("Mountains", "mountains_day", "mountains_night", 0.06f, screen, -80),
                SceneryLayer("FarClouds", "clouds_far_day", "clouds_far_night", 0.12f, screen * 2f, -70, default, true),
                SceneryLayer("Castle", "castle_day", "castle_night", 0.25f, 2880f, -60, new Vector2(346f, -160f)),
                SceneryLayer("Town", "town_day", "town_night", 0.35f, screen * 2f, -50),
                SceneryLayer("NearClouds", "clouds_near_day", "clouds_near_night", 1.2f, screen * 2f, -40, default, true)
            };

            // 屋脊在 canvas y 384，主角站在上面。
            SpriteRenderer roof = AddSpriteChild(go.transform, "Roof", Pixel("roof"), new Vector2(-224f, -150f), -20);
            Sprite white = Pixel("white");
            SpriteRenderer dim = AddSpriteChild(go.transform, "Dim", white, Vector2.zero, -10);
            dim.color = new Color32(10, 12, 34, 140);
            go.AddComponent<SceneryView>().Configure(controller, camera, layers, roof, dim, white);
        }

        private static SceneryView.Layer SceneryLayer(string name, string day, string night, float factor, float period, int order,
            Vector2 position = default, bool driftsInMenu = false)
        {
            return new SceneryView.Layer
            {
                name = name,
                day = day != null ? Pixel(day) : null,
                night = night != null ? Pixel(night) : null,
                factor = factor,
                period = period,
                order = order,
                position = position,
                driftsInMenu = driftsInMenu
            };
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

            BuildScenery(world.transform, controller, camera);

            PlayerMotor playerInstance = InstantiatePrefab<PlayerMotor>(PrefabDir + "/Player.prefab", world.transform);
            playerInstance.transform.position = new Vector3(layout.playerX, layout.roofY, 0f);

            var mobRoot = new GameObject("MobRoot");
            mobRoot.transform.SetParent(world.transform, false);

            var bossRoot = new GameObject("BossRoot");
            bossRoot.transform.SetParent(world.transform, false);
            BossView bossInstance = InstantiatePrefab<BossView>(PrefabDir + "/Boss.prefab", bossRoot.transform);
            bossInstance.transform.position = new Vector3(layout.bossAnchorX, layout.lowY, 0f);
            bossInstance.gameObject.SetActive(false);

            controller.Configure(layout, camera, playerInstance, mobPrefab, mobRoot.transform, bossInstance);

            // Canvas
            Font font = CubeRhythm.Presentation.UiFont.Get();
            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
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
            RectTransform line = CreateRect("Line", bar, Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 2f));
            var lineImage = line.gameObject.AddComponent<Image>();
            lineImage.color = Palette.HudGold;
            lineImage.raycastTarget = false;

            // 暫停鈕在頂欄左（原分數位置），FR-10、DEC-49。
            Button pause = CreateButton("PauseButton", hud, font, "暫停", 24, Palette.PadFill, Palette.PadStroke, Palette.HudText,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(20f, -28f), new Vector2(72f, 32f));

            // 分數標籤、分數值、公尺整組置中（規格書 1.6 §6.2）。
            RectTransform center = CreateRect("CenterGroup", hud, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -28f), new Vector2(0f, 30f));
            var layoutGroup = center.gameObject.AddComponent<HorizontalLayoutGroup>();
            layoutGroup.spacing = 16f;
            layoutGroup.childAlignment = TextAnchor.MiddleCenter;
            layoutGroup.childControlWidth = true;
            layoutGroup.childControlHeight = true;
            layoutGroup.childForceExpandWidth = false;
            layoutGroup.childForceExpandHeight = true;
            var fitter = center.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            Text scoreValue = CreateText("ScoreValue", center, font, "分數 0", 24, Palette.HudGold, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 30f));
            Text distanceValue = CreateText("DistanceValue", center, font, "0 m", 24, Palette.HudText, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 30f));
            scoreValue.horizontalOverflow = HorizontalWrapMode.Wrap;
            distanceValue.horizontalOverflow = HorizontalWrapMode.Wrap;

            RectTransform lives = CreateRect("Lives", hud, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            var cells = new Image[3];
            Sprite heart = Pixel("heart");
            for (int i = 0; i < 3; i++)
            {
                RectTransform cell = CreateRect("Life" + (i + 1), lives, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                    new Vector2(-91f + i * 26f, -27f), new Vector2(18f, 18f));
                var img = cell.gameObject.AddComponent<Image>();
                img.sprite = heart;
                img.raycastTarget = false;
                cells[i] = img;
            }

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
            panel.a = 0.6f;
            Color textColor = Palette.HudText;
            Color red = Palette.RedText;
            Color green = Palette.GreenText;

            CreateHintBlock("LeftHint", hint, font, ColorKeySettings.Hint(PadKey.SwitchHeight), 24, panel, textColor,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -200f), new Vector2(92f, 180f));
            // DEC-60。與紅綠虛擬鍵同矩形；文字在執行時由 ColorKeySettings 依設定改寫。
            Vector2 bottomRight = new Vector2(1f, 0f);
            CreateHintBlock("RedHint", hint, font, ColorKeySettings.Hint(PadKey.Red), 24, panel, red,
                bottomRight, bottomRight, bottomRight, VirtualPadView.RedKeyPosition, VirtualPadView.ColorKeySize);
            CreateHintBlock("GreenHint", hint, font, ColorKeySettings.Hint(PadKey.Green), 24, panel, green,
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
            backdrop.a = 0.75f;
            panelImage.color = backdrop;

            CreateText("Caption", panel, font, "當前積分", 24, Palette.HudMuted, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(300f, 24f));
            Text scoreValue = CreateText("ScoreValue", panel, font, "0", 48, Palette.HudText, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(300f, 40f));
            Button resume = CreateButton("Resume", panel, font, "繼續遊戲", 24, Palette.RestartButton, Palette.RestartButton, Palette.RestartText,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(220f, 48f));
            Button settings = CreateButton("Settings", panel, font, "設定", 24, Palette.RestartButton, Palette.RestartButton, Palette.RestartText,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(220f, 48f));
            Button returnToMenu = CreateButton("ReturnToMenu", panel, font, "回到開始介面", 24, Palette.RestartButton, Palette.RestartButton, Palette.RestartText,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -160f), new Vector2(220f, 48f));
            Button quit = CreateButton("Quit", panel, font, "退出", 24, Palette.RestartButton, Palette.RestartButton, Palette.RestartText,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -220f), new Vector2(220f, 48f));

            panel.gameObject.SetActive(false);

            RectTransform countdown = CreateRect("Countdown", pause, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var countdownImage = countdown.gameObject.AddComponent<Image>();
            countdownImage.color = backdrop;
            Text countdownValue = CreateText("Value", countdown, font, "3", 72, Palette.HudText, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 120f));
            countdown.gameObject.SetActive(false);

            view.Configure(controller, panel.gameObject, scoreValue, resume, quit, countdown.gameObject, countdownValue, returnToMenu, settings);
        }

        private static void BuildVirtualPad(Transform canvas, GameSessionController controller, Font font)
        {
            RectTransform pad = CreateRect("VirtualPad", canvas, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var view = pad.gameObject.AddComponent<VirtualPadView>();

            RectTransform left = CreateRect("LeftGroup", pad, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            Button switchHeight = CreateButton("SwitchHeight", left, font, "換高", 24, Palette.PadFill, Palette.PadStroke, Palette.HudText,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -200f), new Vector2(92f, 180f));

            // DEC-60。紅綠鍵在右下角左右排列：紅左、綠右。
            Vector2 bottomRight = new Vector2(1f, 0f);
            RectTransform right = CreateRect("RightGroup", pad, bottomRight, bottomRight, bottomRight, Vector2.zero, Vector2.zero);
            Button red = CreateButton("Red", right, font, "紅", 24, Palette.PadFill, Palette.Red, Palette.RedText,
                bottomRight, bottomRight, bottomRight, VirtualPadView.RedKeyPosition, VirtualPadView.ColorKeySize);
            Button green = CreateButton("Green", right, font, "綠", 24, Palette.PadFill, Palette.Green, Palette.GreenText,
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
            backdrop.a = 0.75f;
            panelImage.color = backdrop;

            CreateText("ScoreCaption", panel, font, "本次分數", 24, Palette.HudMuted, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 102f), new Vector2(300f, 24f));
            Text scoreValue = CreateText("ScoreValue", panel, font, "0", 48, Palette.HudText, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 56f), new Vector2(300f, 40f));
            CreateText("HighCaption", panel, font, "最高分", 24, Palette.HudMuted, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(300f, 24f));
            Text highValue = CreateText("HighValue", panel, font, "0", 48, Palette.HudText, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -52f), new Vector2(300f, 40f));
            Button restart = CreateButton("Restart", panel, font, "重來", 24, Palette.RestartButton, Palette.RestartButton, Palette.RestartText,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -126f), new Vector2(220f, 48f));
            Button menu = CreateButton("ReturnToMenu", panel, font, "回到主畫面", 24, Palette.RestartButton, Palette.RestartButton, Palette.RestartText,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -186f), new Vector2(220f, 48f));

            panel.gameObject.SetActive(false);
            view.Configure(controller, panel.gameObject, scoreValue, highValue, restart, menu);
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
            // 否則按空白鍵會再觸發上次點過的按鈕，例如點過「暫停」後換高會又暫停。
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            button.colors = colors;

            CreateText("Label", rt, font, label, fontSize, textColor, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return button;
        }
    }
}
