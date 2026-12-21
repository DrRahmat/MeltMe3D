#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using MeltMe.Core;
using MeltMe.Environment;
using MeltMe.Player;
using MeltMe.UI;

namespace MeltMe.EditorTools
{
    public static class KitchenLevelBuilder
    {
        private const string ScenePath = "Assets/Scenes/Level01_Kitchen.unity";
        private const string MatFolder = "Assets/Materials";

        [MenuItem("MELT ME!/Build Playable Kitchen Level")]
        public static void BuildKitchenLevel()
        {
            EnsureFolder("Assets/Scenes");
            EnsureFolder(MatFolder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Materials
            Material iceMat = CreateOrLoadMaterial("M_HyperIce.mat", "MeltMe/HyperIceURP", new Color(0.78f, 0.94f, 1f, 0.6f));
            Material wetTrailMat = CreateOrLoadMaterial("M_WetTrail.mat", "MeltMe/WetTrailURP", new Color(0.72f, 0.9f, 1f, 0.42f));
            Material marbleMat = CreateLitMaterial("M_MarbleCounter.mat", new Color(0.86f, 0.87f, 0.89f), 0.82f, 0.05f);
            Material woodWallMat = CreateLitMaterial("M_KitchenBackWall.mat", new Color(0.24f, 0.27f, 0.31f), 0.35f, 0.0f);
            Material stoveMat = CreateLitMaterial("M_StoveBurner.mat", new Color(1f, 0.32f, 0.06f), 0.4f, 0.1f, true);
            Material frostMat = CreateLitMaterial("M_FrostCrystal.mat", new Color(0.45f, 0.95f, 1f), 0.92f, 0.1f, true);
            Material coinMat = CreateLitMaterial("M_CoinGold.mat", new Color(1f, 0.82f, 0.18f), 0.9f, 0.85f);
            Material steelMat = CreateLitMaterial("M_StainlessSteel.mat", new Color(0.72f, 0.76f, 0.8f), 0.85f, 0.92f);
            Material hazardMat = CreateLitMaterial("M_HotPan.mat", new Color(0.2f, 0.18f, 0.18f), 0.65f, 0.75f);
            Material checkpointMat = CreateLitMaterial("M_ColdPad.mat", new Color(0.2f, 0.72f, 0.98f), 0.8f, 0.15f);
            Material freezerMat = CreateLitMaterial("M_Freezer.mat", new Color(0.82f, 0.91f, 0.98f), 0.88f, 0.45f);

            // Lighting & Sky
            var sunGo = new GameObject("SunLight");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(46f, -32f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.48f, 0.56f);

            // Countertop Deck (long sleek kitchen track: Z from -4 to 44)
            var counter = CreateBox("KitchenCounter", new Vector3(0f, -0.5f, 20f), new Vector3(7.2f, 1f, 48f), marbleMat);
            // Side backsplash & edge guardrails
            CreateBox("BackRail_Left", new Vector3(-3.85f, 0.4f, 20f), new Vector3(0.5f, 1.2f, 48f), woodWallMat);
            CreateBox("BackRail_Right", new Vector3(3.85f, 0.4f, 20f), new Vector3(0.5f, 1.2f, 48f), woodWallMat);

            // Spawn point
            var spawnGo = new GameObject("SpawnPoint");
            spawnGo.transform.position = new Vector3(0f, 0.8f, 0f);

            // Player Ice Cube
            var player = GameObject.CreatePrimitive(PrimitiveType.Cube);
            player.name = "Player_IceCube";
            player.transform.position = spawnGo.transform.position;
            player.transform.localScale = Vector3.one * 0.85f;
            player.GetComponent<Renderer>().sharedMaterial = iceMat;
            var rb = player.AddComponent<Rigidbody>();
            rb.mass = 1.0f;
            var controller = player.AddComponent<IceCubeController>();
            var melt = player.AddComponent<IceMeltSystem>();

            // Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.14f, 0.18f);
            camGo.AddComponent<AudioListener>();
            var cineCam = camGo.AddComponent<CinematicCamera>();
            cineCam.SetTarget(player.transform);

            // Wet Trail Pool
            var poolGo = new GameObject("WetTrailPool");
            poolGo.AddComponent<WetTrailPool>();

            // Heat Zones (Stove Burners)
            CreateHeatZone("StoveBurner_1", new Vector3(-1.3f, 0.03f, 9f), new Vector3(2.8f, 0.12f, 2.8f), stoveMat);
            CreateHeatZone("StoveBurner_2", new Vector3(1.4f, 0.03f, 21f), new Vector3(3.0f, 0.12f, 3.0f), stoveMat);
            CreateHeatZone("SunlightPatch", new Vector3(0f, 0.03f, 31f), new Vector3(5.8f, 0.12f, 4.2f), stoveMat);

            // Frost Pickups
            CreateFrostPickup("Frost_1", new Vector3(1.6f, 0.65f, 5.5f), frostMat);
            CreateFrostPickup("Frost_2", new Vector3(-1.8f, 0.65f, 16.5f), frostMat);
            CreateFrostPickup("Frost_3", new Vector3(0f, 0.65f, 27.5f), frostMat);
            CreateFrostPickup("Frost_4", new Vector3(-1.5f, 0.65f, 35.5f), frostMat);

            // Coins
            for (int i = 0; i < 6; i++)
            {
                float x = (i % 2 == 0) ? -1.4f : 1.4f;
                CreateCoin($"Coin_{i + 1}", new Vector3(x, 0.55f, 4f + i * 5.6f), coinMat);
            }

            // Moving Hazard (Patrolling Utensil / Hot Pan Block)
            var hazard = CreateBox("Hazard_SlidingPan", new Vector3(0f, 0.55f, 13.5f), new Vector3(1.6f, 1.0f, 1.6f), hazardMat);
            hazard.AddComponent<HazardObstacle>();

            // Checkpoint (Cold Pad)
            var cp = CreateBox("Checkpoint_ColdPad", new Vector3(0f, 0.04f, 18.5f), new Vector3(4.2f, 0.08f, 2.2f), checkpointMat);
            cp.GetComponent<Collider>().isTrigger = true;
            cp.AddComponent<CheckpointZone>();

            // Narrow Low Gap (Encourages intentional melting near Burner 2!)
            var gateRoot = new GameObject("NarrowGapGate");
            gateRoot.transform.position = new Vector3(0f, 0f, 25f);
            CreateBox("Gate_PillarL", new Vector3(-2.6f, 1.2f, 25f), new Vector3(1.2f, 2.4f, 1.2f), steelMat).transform.SetParent(gateRoot.transform);
            CreateBox("Gate_PillarR", new Vector3(2.6f, 1.2f, 25f), new Vector3(1.2f, 2.4f, 1.2f), steelMat).transform.SetParent(gateRoot.transform);
            var lowBar = CreateBox("Gate_LowBar", new Vector3(0f, 1.42f, 25f), new Vector3(4.2f, 1.55f, 1.0f), steelMat);
            lowBar.transform.SetParent(gateRoot.transform);
            gateRoot.AddComponent<NarrowGapGate>();

            // Freezer Finish Line
            var freezerRoot = new GameObject("FreezerFinish");
            freezerRoot.transform.position = new Vector3(0f, 0f, 40.5f);
            var fBody = CreateBox("Freezer_Body", new Vector3(0f, 1.6f, 41.8f), new Vector3(4.4f, 3.2f, 1.8f), freezerMat);
            fBody.transform.SetParent(freezerRoot.transform);
            var doorPivot = new GameObject("Freezer_DoorPivot");
            doorPivot.transform.SetParent(freezerRoot.transform);
            doorPivot.transform.position = new Vector3(-2.1f, 1.6f, 40.7f);
            var doorMesh = CreateBox("Freezer_Door", new Vector3(0f, 1.6f, 40.7f), new Vector3(4.2f, 3.0f, 0.25f), steelMat);
            doorMesh.transform.SetParent(doorPivot.transform, true);

            var finishTrigger = new GameObject("FinishTrigger");
            finishTrigger.transform.SetParent(freezerRoot.transform);
            finishTrigger.transform.position = new Vector3(0f, 1.0f, 39.2f);
            var fCol = finishTrigger.AddComponent<BoxCollider>();
            fCol.isTrigger = true;
            fCol.size = new Vector3(4.6f, 2.2f, 2.0f);
            var finishZone = finishTrigger.AddComponent<FreezerFinishZone>();
            var soFinish = new SerializedObject(finishZone);
            soFinish.FindProperty("freezerDoor").objectReferenceValue = doorPivot.transform;
            soFinish.ApplyModifiedPropertiesWithoutUndo();

            // Wire HeatZone glow renderers & NarrowGapGate indicator
            var soGate = new SerializedObject(gateRoot.GetComponent<NarrowGapGate>());
            soGate.FindProperty("indicatorRenderer").objectReferenceValue = lowBar.GetComponent<Renderer>();
            soGate.ApplyModifiedPropertiesWithoutUndo();

            // Wet Trail Pool material
            var soPool = new SerializedObject(poolGo.GetComponent<WetTrailPool>());
            soPool.FindProperty("wetTrailMaterial").objectReferenceValue = wetTrailMat;
            soPool.ApplyModifiedPropertiesWithoutUndo();

            // Managers
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gmGo.AddComponent<AudioManager>();
            gmGo.AddComponent<AdaptiveQualityManager>();
            gm.SetReferences(spawnGo.transform, controller, melt);

            // UI Canvas
            BuildCanvasUI(gm);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[MELT ME!] Playable kitchen level built and saved to {ScenePath}");
        }

        private static GameObject CreateBox(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void CreateHeatZone(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Collider>().isTrigger = true;
            go.AddComponent<HeatZone>();
        }

        private static void CreateFrostPickup(string name, Vector3 pos, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(45f, 45f, 0f);
            go.transform.localScale = Vector3.one * 0.48f;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Collider>().isTrigger = true;
            go.AddComponent<FrostPickup>();
        }

        private static void CreateCoin(string name, Vector3 pos, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(0.45f, 0.06f, 0.45f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Collider>().isTrigger = true;
            go.AddComponent<CoinPickup>();
        }

        private static void BuildCanvasUI(GameManager gm)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();

            var canvasGo = new GameObject("UICanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            canvasGo.AddComponent<GraphicRaycaster>();
            var ui = canvasGo.AddComponent<UIManager>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Main Menu Panel
            var menu = CreatePanel("MainMenuPanel", canvasGo.transform, new Color(0.05f, 0.09f, 0.14f, 0.65f));
            CreateLabel(menu.transform, "MELT ME! 3D", font, 72, new Vector2(0, 320), Color.white);
            var totalCoins = CreateLabel(menu.transform, "COINS: 0", font, 34, new Vector2(0, 210), new Color(1f, 0.86f, 0.35f));
            var skinTxt = CreateLabel(menu.transform, "SKIN: Crystal Clear", font, 30, new Vector2(0, -140), Color.cyan);
            var gfxTxt = CreateLabel(menu.transform, "GFX: Ultra60", font, 28, new Vector2(0, -290), Color.white);
            CreateButton(menu.transform, "PLAY", font, 46, new Vector2(0, 40), new Vector2(420, 120), new Color(0.18f, 0.72f, 0.96f), ui.OnPlayPressed);
            CreateButton(menu.transform, "NEXT SKIN", font, 30, new Vector2(0, -205), new Vector2(360, 80), new Color(0.2f, 0.38f, 0.52f), ui.OnCycleSkinPressed);
            CreateButton(menu.transform, "QUALITY", font, 28, new Vector2(0, -355), new Vector2(300, 74), new Color(0.2f, 0.25f, 0.32f), ui.OnCycleQualityPressed);

            // HUD Panel
            var hud = CreatePanel("HUDPanel", canvasGo.transform, new Color(0, 0, 0, 0));
            var timer = CreateLabel(hud.transform, "0.0s", font, 42, new Vector2(0, 840), Color.white);
            var coins = CreateLabel(hud.transform, "0", font, 38, new Vector2(-380, 840), new Color(1f, 0.85f, 0.2f));
            CreateButton(hud.transform, "II", font, 36, new Vector2(400, 840), new Vector2(100, 90), new Color(0.15f, 0.22f, 0.3f, 0.85f), ui.OnPausePressed);

            var iceSlider = CreateSimpleSlider(hud.transform, "IceVolumeBar", new Vector2(0, 740), new Vector2(680, 36), new Color(0.38f, 0.9f, 1f), out var iceFill);
            var heatSlider = CreateSimpleSlider(hud.transform, "HeatBar", new Vector2(0, 690), new Vector2(520, 22), new Color(1f, 0.42f, 0.12f), out _);

            // Pause Panel
            var pause = CreatePanel("PausePanel", canvasGo.transform, new Color(0.05f, 0.08f, 0.12f, 0.78f));
            CreateLabel(pause.transform, "PAUSED", font, 64, new Vector2(0, 180), Color.white);
            CreateButton(pause.transform, "RESUME", font, 38, new Vector2(0, 20), new Vector2(360, 100), new Color(0.18f, 0.72f, 0.96f), ui.OnPausePressed);
            CreateButton(pause.transform, "RESTART", font, 34, new Vector2(0, -110), new Vector2(360, 90), new Color(0.28f, 0.34f, 0.42f), ui.OnRestartPressed);

            // Victory Panel
            var victory = CreatePanel("VictoryPanel", canvasGo.transform, new Color(0.05f, 0.16f, 0.24f, 0.82f));
            CreateLabel(victory.transform, "FROZEN SAFE!", font, 62, new Vector2(0, 260), new Color(0.55f, 0.96f, 1f));
            var vSummary = CreateLabel(victory.transform, "TIME: 0.0s", font, 38, new Vector2(0, 60), Color.white);
            CreateButton(victory.transform, "PLAY AGAIN", font, 38, new Vector2(0, -160), new Vector2(400, 110), new Color(0.2f, 0.82f, 0.65f), ui.OnRestartPressed);

            // Game Over Panel
            var gameOver = CreatePanel("GameOverPanel", canvasGo.transform, new Color(0.22f, 0.06f, 0.05f, 0.82f));
            CreateLabel(gameOver.transform, "MELTED!", font, 66, new Vector2(0, 240), new Color(1f, 0.48f, 0.35f));
            CreateButton(gameOver.transform, "REVIVE (AD)", font, 34, new Vector2(0, 40), new Vector2(400, 100), new Color(0.95f, 0.62f, 0.12f), ui.OnRevivePressed);
            CreateButton(gameOver.transform, "RETRY", font, 38, new Vector2(0, -100), new Vector2(400, 100), new Color(0.25f, 0.32f, 0.4f), ui.OnRestartPressed);

            ui.SetRefs(menu, hud, pause, victory, gameOver, iceSlider, iceFill, heatSlider, timer, coins, gfxTxt, vSummary, totalCoins, skinTxt);
        }

        private static GameObject CreatePanel(string name, Transform parent, Color bg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = bg;
            return go;
        }

        private static Text CreateLabel(Transform parent, string text, Font font, int size, Vector2 pos, Color color)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(900, 180);
            rt.anchoredPosition = pos;
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.text = text;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            return t;
        }

        private static void CreateButton(Transform parent, string label, Font font, int size, Vector2 pos, Vector2 dims, Color bg, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = dims;
            rt.anchoredPosition = pos;
            go.GetComponent<Image>().color = bg;
            var btn = go.GetComponent<Button>();
            btn.onClick.AddListener(action);

            var lbl = CreateLabel(go.transform, label, font, size, Vector2.zero, Color.white);
            lbl.GetComponent<RectTransform>().sizeDelta = dims;
        }

        private static Slider CreateSimpleSlider(Transform parent, string name, Vector2 pos, Vector2 dims, Color fillColor, out Image fillImg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = dims;
            rt.anchoredPosition = pos;

            var bg = new GameObject("BG", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.18f, 0.72f);

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(go.transform, false);
            var fillRt = fill.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            fillImg = fill.GetComponent<Image>();
            fillImg.color = fillColor;

            var slider = go.GetComponent<Slider>();
            slider.fillRect = fillRt;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.interactable = false;
            return slider;
        }

        private static Material CreateOrLoadMaterial(string fileName, string shaderName, Color tint)
        {
            string path = $"{MatFolder}/{fileName}";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find(shaderName) ?? Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(shader);
            if (mat.HasProperty("_IceTint")) mat.SetColor("_IceTint", tint);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material CreateLitMaterial(string fileName, Color color, float smoothness, float metallic, bool emissive = false)
        {
            string path = $"{MatFolder}/{fileName}";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 1.8f);
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void EnsureFolder(string path)
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
        }
    }
}
#endif
