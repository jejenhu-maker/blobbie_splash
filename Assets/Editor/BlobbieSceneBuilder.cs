#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BlobbieSceneBuilder
{
    const string ScenePath = "Assets/Scenes/CandyField.unity";

    [MenuItem("Blobbie/Build MVP Scene")]
    public static void BuildScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // --- Camera ---
        var cameraGO = Camera.main != null ? Camera.main.gameObject : new GameObject("Main Camera", typeof(Camera));
        cameraGO.tag = "MainCamera";
        cameraGO.transform.position = new Vector3(0f, 6f, -10f);
        cameraGO.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
        var cam = cameraGO.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.8f, 1f);

        // --- Ground ---
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(5f, 1f, 5f); // 50 x 50
        ground.GetComponent<MeshRenderer>().sharedMaterial = MakeMat("Ground", new Color(0.55f, 0.85f, 0.45f));

        // --- KillFloor (catches anything that falls off the edge) ---
        var killFloor = new GameObject("KillFloor");
        killFloor.transform.position = new Vector3(0f, -10f, 0f);
        var killCol = killFloor.AddComponent<BoxCollider>();
        killCol.isTrigger = true;
        killCol.size = new Vector3(200f, 1f, 200f);
        killFloor.AddComponent<KillFloor>();

        // --- Blobbie ---
        var blobbie = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        blobbie.name = "Blobbie";
        blobbie.transform.position = new Vector3(0f, 0.5f, 0f);
        blobbie.GetComponent<MeshRenderer>().sharedMaterial = MakeMat("Blobbie", new Color(0.45f, 0.75f, 1f));

        var rb = blobbie.AddComponent<Rigidbody>();
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        var eatTrigger = blobbie.AddComponent<SphereCollider>();
        eatTrigger.isTrigger = true;
        eatTrigger.radius = 0.55f;

        var controller = blobbie.AddComponent<BlobbieController>();
        var growth = blobbie.AddComponent<BlobbieGrowth>();
        var eater = blobbie.AddComponent<BlobbieEater>();

        // Make Blobbie eatable by larger AI slimes -> player loss
        var playerEdible = blobbie.AddComponent<EdibleObject>();
        playerEdible.autoSetTrigger = false;
        playerEdible.isPlayerSlime = true;
        playerEdible.growthSource = growth;
        playerEdible.dynamicSizeBuffer = 0.3f;
        playerEdible.dynamicGrowthRatio = 0.5f;
        playerEdible.hintRenderer = blobbie.GetComponent<Renderer>();

        var groundCheck = new GameObject("GroundCheck");
        groundCheck.transform.SetParent(blobbie.transform, false);
        groundCheck.transform.localPosition = new Vector3(0f, -0.5f, 0f);
        controller.groundCheck = groundCheck.transform;
        controller.groundCheckRadius = 0.25f;
        controller.groundMask = ~0;

        var follow = cameraGO.AddComponent<CameraFollow>();
        follow.target = blobbie.transform;
        follow.growth = growth;

        // --- Food spawner (replaces the old static edibles) ---
        var foodSpawnerGO = new GameObject("FoodSpawner");
        var foodSpawner = foodSpawnerGO.AddComponent<FoodSpawner>();
        foodSpawner.areaMin = new Vector2(-20f, -20f);
        foodSpawner.areaMax = new Vector2(20f, 20f);
        foodSpawner.targetCount = 25;
        foodSpawner.templates = new List<FoodSpawner.FoodTemplate>
        {
            new FoodSpawner.FoodTemplate { templateName = "Candy_Pink",   color = new Color(1f, 0.55f, 0.8f),  scale = 0.5f,  requiredSize = 1f, growthValue = 0.25f, weight = 3f },
            new FoodSpawner.FoodTemplate { templateName = "Candy_Yellow", color = new Color(1f, 0.85f, 0.4f),  scale = 0.5f,  requiredSize = 1f, growthValue = 0.25f, weight = 3f },
            new FoodSpawner.FoodTemplate { templateName = "Candy_Purple", color = new Color(0.7f, 0.4f, 1f),   scale = 0.5f,  requiredSize = 1f, growthValue = 0.25f, weight = 3f },
            new FoodSpawner.FoodTemplate { templateName = "Drop_Cyan",    color = new Color(0.45f, 0.9f, 1f),  scale = 0.55f, requiredSize = 1f, growthValue = 0.2f,  weight = 2f },
            new FoodSpawner.FoodTemplate { templateName = "Stone",        color = new Color(0.55f, 0.55f, 0.55f), scale = 0.7f, requiredSize = 1.5f, growthValue = 0.4f, weight = 1f },
            new FoodSpawner.FoodTemplate { templateName = "Fruit",        color = new Color(1f, 0.4f, 0.3f),   scale = 1f,    requiredSize = 3f, growthValue = 1f,    weight = 0.5f },
        };

        // --- AI Slimes spawner ---
        var aiSpawnerGO = new GameObject("AiSpawner");
        var aiSpawner = aiSpawnerGO.AddComponent<AiSpawner>();
        aiSpawner.targetCount = 4;
        aiSpawner.areaMin = new Vector2(-15f, -15f);
        aiSpawner.areaMax = new Vector2(15f, 15f);
        aiSpawner.wanderAreaMin = new Vector2(-22f, -22f);
        aiSpawner.wanderAreaMax = new Vector2(22f, 22f);
        aiSpawner.minStartSize = 0.8f;
        aiSpawner.maxStartSize = 1.8f;

        // --- Traps ---
        var trapsParent = new GameObject("Traps").transform;
        SpawnTrap("Spike_1", new Vector3(2f, 0.1f, 4f), new Vector3(2f, 0.2f, 2f), 1f, trapsParent);
        SpawnTrap("Spike_2", new Vector3(-3f, 0.1f, -2f), new Vector3(2f, 0.2f, 2f), 1f, trapsParent);

        // --- FinishZone ---
        var finish = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        finish.name = "FinishZone";
        finish.transform.position = new Vector3(0f, 0.05f, 12f);
        finish.transform.localScale = new Vector3(3f, 0.1f, 3f);
        finish.GetComponent<MeshRenderer>().sharedMaterial = MakeMat("Finish", new Color(1f, 0.85f, 0.2f));
        var finishCol = finish.GetComponent<Collider>();
        finishCol.isTrigger = true;
        var finishScript = finish.AddComponent<FinishZone>();
        finishScript.requiredSize = 5f;

        // --- GameManager (with 10-level progression) ---
        var gmGO = new GameObject("GameManager");
        var game = gmGO.AddComponent<GameManager>();
        game.blobbie = growth;
        game.foodSpawner = foodSpawner;
        game.aiSpawner = aiSpawner;
        game.playerSpawnPoint = new Vector3(0f, 0.5f, 0f);
        game.timeLimit = 0f;
        game.levelTransitionDelay = 1.8f;
        game.currentLevel = 1;
        game.levels = new[]
        {
            new LevelDef { goalSize = 3f,  aiCount = 2, aiMinSize = 0.6f, aiMaxSize = 1.2f, foodCount = 25 },
            new LevelDef { goalSize = 4f,  aiCount = 3, aiMinSize = 0.7f, aiMaxSize = 1.4f, foodCount = 25 },
            new LevelDef { goalSize = 5f,  aiCount = 4, aiMinSize = 0.8f, aiMaxSize = 1.6f, foodCount = 25 },
            new LevelDef { goalSize = 6f,  aiCount = 4, aiMinSize = 0.9f, aiMaxSize = 1.8f, foodCount = 28 },
            new LevelDef { goalSize = 7f,  aiCount = 5, aiMinSize = 1.0f, aiMaxSize = 2.0f, foodCount = 28 },
            new LevelDef { goalSize = 8f,  aiCount = 5, aiMinSize = 1.0f, aiMaxSize = 2.2f, foodCount = 30 },
            new LevelDef { goalSize = 9f,  aiCount = 6, aiMinSize = 1.0f, aiMaxSize = 2.4f, foodCount = 30 },
            new LevelDef { goalSize = 10f, aiCount = 6, aiMinSize = 1.0f, aiMaxSize = 2.6f, foodCount = 32 },
            new LevelDef { goalSize = 12f, aiCount = 7, aiMinSize = 1.0f, aiMaxSize = 2.8f, foodCount = 34 },
            new LevelDef { goalSize = 15f, aiCount = 8, aiMinSize = 1.0f, aiMaxSize = 3.0f, foodCount = 36 },
        };

        // --- Event System ---
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            // Use the new Input System UI module since the URP template enables Input System
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        // --- Canvas ---
        var canvasGO = new GameObject("Canvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        var levelLabel = MakeTMP("LevelLabel", canvasGO.transform, "Level 1", new Vector2(20f, -20f), new Vector2(300f, 50f), TextAlignmentOptions.Left, 40);
        var sizeLabel  = MakeTMP("SizeLabel",  canvasGO.transform, "Size: 1.0", new Vector2(20f, -70f),  new Vector2(300f, 50f), TextAlignmentOptions.Left, 32);
        var goalLabel  = MakeTMP("GoalLabel",  canvasGO.transform, "Goal: Grow to 3", new Vector2(20f, -115f), new Vector2(400f, 50f), TextAlignmentOptions.Left, 26);

        var slider = MakeProgressBar(canvasGO.transform, new Vector2(20f, -165f), new Vector2(300f, 22f));

        // Transient banner between levels
        var levelCompleteBanner = MakePanel("LevelCompleteBanner", canvasGO.transform, "Level Complete!", new Color(0.15f, 0.55f, 0.3f, 0.75f));
        // Move the banner label up so it doesn't fill the whole screen — use a tall but narrow band
        var bannerRT = levelCompleteBanner.GetComponent<RectTransform>();
        bannerRT.anchorMin = new Vector2(0f, 0.45f);
        bannerRT.anchorMax = new Vector2(1f, 0.65f);
        bannerRT.sizeDelta = Vector2.zero;
        var levelCompleteText = levelCompleteBanner.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
        levelCompleteBanner.SetActive(false);

        // Champion screen — shown after Level 10
        var championPanel = MakePanel("ChampionPanel", canvasGO.transform, "Champion!\nAll 10 Levels Complete", new Color(0.1f, 0.5f, 0.7f, 0.9f));
        championPanel.SetActive(false);
        var championBtn = AddRestartButton(championPanel.transform, "Restart from Level 1");

        var losePanel = MakePanel("LosePanel", canvasGO.transform, "Game Over", new Color(0.55f, 0.2f, 0.2f, 0.85f));
        losePanel.SetActive(false);
        var restartBtn = AddRestartButton(losePanel.transform, "Restart");

        var ui = canvasGO.AddComponent<UIManager>();
        ui.sizeLabel = sizeLabel;
        ui.goalLabel = goalLabel;
        ui.levelLabel = levelLabel;
        ui.progressBar = slider;
        ui.levelCompleteBanner = levelCompleteBanner;
        ui.levelCompleteText = levelCompleteText;
        ui.championPanel = championPanel;
        ui.championRestartButton = championBtn;
        ui.losePanel = losePanel;
        ui.restartButton = restartBtn;
        ui.blobbie = growth;
        ui.game = game;

        // --- Save scene ---
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        EditorSceneManager.SaveScene(scene, ScenePath);

        var buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!buildScenes.Exists(s => s.path == ScenePath))
        {
            buildScenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Blobbie MVP scene built at {ScenePath}. Press Play to test.");
    }

    static GameObject SpawnEdible(string name, Vector3 pos, float scale, float requiredSize, float growthValue, Color color, PrimitiveType prim, Transform parent)
    {
        var go = GameObject.CreatePrimitive(prim);
        go.name = name;
        go.transform.SetParent(parent, true);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = MakeMat(name, color);
        var col = go.GetComponent<Collider>();
        col.isTrigger = true;
        var eo = go.AddComponent<EdibleObject>();
        eo.requiredSize = requiredSize;
        eo.growthValue = growthValue;
        eo.hintRenderer = go.GetComponent<Renderer>();
        return go;
    }

    static GameObject SpawnTrap(string name, Vector3 pos, Vector3 scale, float damage, Transform parent)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, true);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = MakeMat(name, new Color(0.9f, 0.2f, 0.2f));
        var col = go.GetComponent<Collider>();
        col.isTrigger = true;
        var trap = go.AddComponent<Trap>();
        trap.damage = damage;
        return go;
    }

    static Material MakeMat(string name, Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var mat = new Material(shader) { name = name };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        return mat;
    }

    static TMP_Text MakeTMP(string name, Transform parent, string text, Vector2 anchoredTopLeft, Vector2 size, TextAlignmentOptions align, float fontSize)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = anchoredTopLeft;
        rt.sizeDelta = size;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.alignment = align;
        tmp.fontSize = fontSize;
        tmp.color = Color.white;
        return tmp;
    }

    static Slider MakeProgressBar(Transform parent, Vector2 anchoredTopLeft, Vector2 size)
    {
        var rootGO = new GameObject("ProgressBar");
        rootGO.transform.SetParent(parent, false);
        var rootRT = rootGO.AddComponent<RectTransform>();
        rootRT.anchorMin = new Vector2(0f, 1f);
        rootRT.anchorMax = new Vector2(0f, 1f);
        rootRT.pivot = new Vector2(0f, 1f);
        rootRT.anchoredPosition = anchoredTopLeft;
        rootRT.sizeDelta = size;
        var bgImg = rootGO.AddComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.45f);

        var slider = rootGO.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0f;
        slider.targetGraphic = bgImg;

        var fillArea = new GameObject("FillArea");
        fillArea.transform.SetParent(rootGO.transform, false);
        var faRT = fillArea.AddComponent<RectTransform>();
        faRT.anchorMin = Vector2.zero;
        faRT.anchorMax = Vector2.one;
        faRT.sizeDelta = Vector2.zero;
        faRT.anchoredPosition = Vector2.zero;

        var fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        var fillRT = fill.AddComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero;
        fillRT.anchorMax = Vector2.one;
        fillRT.sizeDelta = Vector2.zero;
        fillRT.anchoredPosition = Vector2.zero;
        var fillImg = fill.AddComponent<Image>();
        fillImg.color = new Color(0.5f, 1f, 0.55f, 1f);

        slider.fillRect = fillRT;
        slider.direction = Slider.Direction.LeftToRight;

        return slider;
    }

    static GameObject MakePanel(string name, Transform parent, string text, Color bgColor)
    {
        var panel = new GameObject(name);
        panel.transform.SetParent(parent, false);
        var rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;
        var img = panel.AddComponent<Image>();
        img.color = bgColor;

        var labelGO = new GameObject("Label");
        labelGO.transform.SetParent(panel.transform, false);
        var lrt = labelGO.AddComponent<RectTransform>();
        lrt.anchorMin = new Vector2(0.5f, 0.5f);
        lrt.anchorMax = new Vector2(0.5f, 0.5f);
        lrt.pivot = new Vector2(0.5f, 0.5f);
        lrt.sizeDelta = new Vector2(800f, 200f);
        lrt.anchoredPosition = Vector2.zero;
        var label = labelGO.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 96;
        label.color = Color.white;

        return panel;
    }

    static Button AddRestartButton(Transform parent, string text = "Restart")
    {
        var btnGO = new GameObject("RestartButton");
        btnGO.transform.SetParent(parent, false);
        var rt = btnGO.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(360f, 90f);
        rt.anchoredPosition = new Vector2(0f, -160f);
        var img = btnGO.AddComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0.92f);
        var btn = btnGO.AddComponent<Button>();
        btn.targetGraphic = img;

        var labelGO = new GameObject("Label");
        labelGO.transform.SetParent(btnGO.transform, false);
        var lrt = labelGO.AddComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.sizeDelta = Vector2.zero;
        lrt.anchoredPosition = Vector2.zero;
        var label = labelGO.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 38;
        label.color = new Color(0.1f, 0.1f, 0.1f, 1f);

        return btn;
    }
}
#endif
