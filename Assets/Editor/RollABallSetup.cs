using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Script editor untuk membangun scene Roll-a-Ball sesuai tutorial secara otomatis.
// Menu: Tools > Roll-a-Ball > Build Scene
public static class RollABallSetup
{
    const string ScenePath = "Assets/Scenes/MiniGame.unity";

    [MenuItem("Tools/Roll-a-Ball/Import TMP Essentials")]
    public static void ImportTMPEssentials()
    {
        if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
        {
            Debug.Log("TMP Essentials sudah ada.");
            return;
        }
        AssetDatabase.ImportPackage("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage", false);
        AssetDatabase.Refresh();
        Debug.Log("TMP Essentials diimport.");
    }

    [MenuItem("Tools/Roll-a-Ball/Build Scene")]
    public static void BuildScene()
    {
        AddTag("PickUp");
        AddTag("Enemy");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // ---------- Materials ----------
        Material bgMat = MakeMaterial("Background", new Color(0.13f, 0.23f, 0.33f), 0.05f);
        Material playerMat = MakeMaterial("Player", new Color(0.0f, 0.75f, 1.0f), 0.8f);
        Material wallMat = MakeMaterial("Wall", new Color(0.55f, 0.55f, 0.6f));
        Material pickUpMat = MakeMaterial("PickUp", new Color(1.0f, 0.85f, 0.1f), 0.6f);
        Material enemyMat = MakeMaterial("Enemy", new Color(0.9f, 0.15f, 0.15f));
        Material obstacleMat = MakeMaterial("Obstacle", new Color(0.35f, 0.3f, 0.45f));

        // ---------- Play area (Ground + Walls + Obstacles) ----------
        var level = new GameObject("Level");

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.SetParent(level.transform);
        ground.transform.localScale = new Vector3(2, 1, 2);
        ground.GetComponent<Renderer>().sharedMaterial = bgMat;
        ground.isStatic = true;

        var walls = new GameObject("Walls");
        walls.transform.SetParent(level.transform);
        MakeCube("West Wall", walls.transform, new Vector3(-10, 1, 0), new Vector3(0.5f, 2, 20.5f), wallMat);
        MakeCube("East Wall", walls.transform, new Vector3(10, 1, 0), new Vector3(0.5f, 2, 20.5f), wallMat);
        MakeCube("North Wall", walls.transform, new Vector3(0, 1, 10), new Vector3(20.5f, 2, 0.5f), wallMat);
        MakeCube("South Wall", walls.transform, new Vector3(0, 1, -10), new Vector3(20.5f, 2, 0.5f), wallMat);

        var obstacles = new GameObject("Obstacles");
        obstacles.transform.SetParent(level.transform);
        MakeCube("Obstacle 1", obstacles.transform, new Vector3(-3, 0.5f, 3), new Vector3(3, 1, 0.5f), obstacleMat, 45);
        MakeCube("Obstacle 2", obstacles.transform, new Vector3(3, 0.5f, -3), new Vector3(3, 1, 0.5f), obstacleMat, 45);
        MakeCube("Obstacle 3", obstacles.transform, new Vector3(3, 0.5f, 3), new Vector3(3, 1, 0.5f), obstacleMat, -45);
        MakeCube("Obstacle 4", obstacles.transform, new Vector3(-3, 0.5f, -3), new Vector3(3, 1, 0.5f), obstacleMat, -45);

        // Bake NavMesh untuk Enemy.
        var surface = level.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        AssetDatabase.DeleteAsset("Assets/Scenes/NavMesh-Level.asset");
        AssetDatabase.CreateAsset(surface.navMeshData, "Assets/Scenes/NavMesh-Level.asset");

        // ---------- Player ----------
        var player = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        player.name = "Player";
        player.transform.position = new Vector3(0, 0.5f, 0);
        player.GetComponent<Renderer>().sharedMaterial = playerMat;
        player.AddComponent<Rigidbody>();
        var playerInput = player.AddComponent<PlayerInput>();
        playerInput.actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
        playerInput.defaultActionMap = "Player";
        playerInput.notificationBehavior = PlayerNotifications.SendMessages;
        var pc = player.AddComponent<PlayerController>();
        pc.speed = 10;

        // ---------- Camera ----------
        var cam = Camera.main.gameObject;
        cam.transform.position = new Vector3(0, 10, -10);
        cam.transform.rotation = Quaternion.Euler(45, 0, 0);
        cam.AddComponent<CameraController>().player = player;

        // ---------- PickUp prefab + 12 instances ----------
        var pickUpTemplate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pickUpTemplate.name = "PickUp";
        pickUpTemplate.tag = "PickUp";
        pickUpTemplate.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        pickUpTemplate.transform.rotation = Quaternion.Euler(45, 45, 45);
        pickUpTemplate.GetComponent<BoxCollider>().isTrigger = true;
        pickUpTemplate.GetComponent<Renderer>().sharedMaterial = pickUpMat;
        pickUpTemplate.AddComponent<Rotator>();
        var pickUpPrefab = PrefabUtility.SaveAsPrefabAsset(pickUpTemplate, "Assets/Prefabs/PickUp.prefab");
        Object.DestroyImmediate(pickUpTemplate);

        var pickUpParent = new GameObject("PickUp Parent");
        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI * 2f / 12f;
            var p = (GameObject)PrefabUtility.InstantiatePrefab(pickUpPrefab, pickUpParent.transform);
            p.transform.position = new Vector3(Mathf.Cos(angle) * 6.5f, 0.5f, Mathf.Sin(angle) * 6.5f);
            p.name = "PickUp (" + i + ")";
        }

        // ---------- Enemy ----------
        var enemy = GameObject.CreatePrimitive(PrimitiveType.Cube);
        enemy.name = "Enemy";
        enemy.tag = "Enemy";
        enemy.transform.position = new Vector3(8, 0.5f, 8);
        enemy.GetComponent<Renderer>().sharedMaterial = enemyMat;
        var rbEnemy = enemy.AddComponent<Rigidbody>();
        rbEnemy.isKinematic = true;
        var agent = enemy.AddComponent<NavMeshAgent>();
        agent.speed = 1.5f;
        agent.baseOffset = 0.5f;
        agent.radius = 0.5f;
        agent.height = 1f;
        enemy.AddComponent<EnemyMovement>().player = player.transform;

        // ---------- UI ----------
        var canvasGO = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var countText = MakeText("CountText", canvasGO.transform, "Count: 0", 48, TextAlignmentOptions.TopLeft);
        var crt = countText.rectTransform;
        crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0, 1);
        crt.anchoredPosition = new Vector2(30, -20);
        crt.sizeDelta = new Vector2(500, 80);

        var helpText = MakeText("HelpText", canvasGO.transform, "WASD/Panah: gerak  |  Space: lompat  |  R: restart", 28, TextAlignmentOptions.BottomLeft);
        var hrt = helpText.rectTransform;
        hrt.anchorMin = hrt.anchorMax = hrt.pivot = new Vector2(0, 0);
        hrt.anchoredPosition = new Vector2(30, 20);
        hrt.sizeDelta = new Vector2(1200, 60);

        var winText = MakeText("WinText", canvasGO.transform, "You Win!", 120, TextAlignmentOptions.Center);
        var wrt = winText.rectTransform;
        wrt.anchorMin = wrt.anchorMax = wrt.pivot = new Vector2(0.5f, 0.5f);
        wrt.anchoredPosition = Vector2.zero;
        wrt.sizeDelta = new Vector2(1200, 400);
        winText.color = Color.white;

        // MODIFIKASI (QoL): timer + best time di pojok kanan atas.
        var timerText = MakeText("TimerText", canvasGO.transform, "Time: 0.00 s\nBest: -", 40, TextAlignmentOptions.TopRight);
        var trt = timerText.rectTransform;
        trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(1, 1);
        trt.anchoredPosition = new Vector2(-30, -20);
        trt.sizeDelta = new Vector2(500, 120);

        pc.countText = countText;
        pc.winTextObject = winText.gameObject;
        pc.timerText = timerText;

        // ---------- Save ----------
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Roll-a-Ball scene dibuat: " + ScenePath);
    }

    // Build game ke folder Builds/ (unit terakhir tutorial: Building the game).
    [MenuItem("Tools/Roll-a-Ball/Build Windows Player")]
    public static void BuildWindows()
    {
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/Windows/RollABall.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        Debug.Log("Build result: " + report.summary.result + " errors=" + report.summary.totalErrors);
        if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
        }
    }

    static Material MakeMaterial(string name, Color color, float smoothness = 0.3f)
    {
        string path = "Assets/Materials/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        // MODIFIKASI: semua material memakai toon shader buatan sendiri.
        var toon = Shader.Find("RollABall/Toon");
        if (mat == null)
        {
            mat = new Material(toon);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = toon;
        mat.color = color;
        mat.SetFloat("_OutlineWidth", 0.07f);
        // Box outline untuk semua objek kubus (bukan bola Player dan lantai).
        mat.SetFloat("_OutlineBox", (name == "Player" || name == "Background") ? 0f : 1f);
        mat.SetFloat("_Glossiness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static GameObject MakeCube(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, float yRot = 0)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, yRot, 0);
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.isStatic = true;
        return go;
    }

    static TextMeshProUGUI MakeText(string name, Transform parent, string text, float size, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = align;
        return tmp;
    }

    static void AddTag(string tag)
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = tagManager.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
        }
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedProperties();
    }
}
