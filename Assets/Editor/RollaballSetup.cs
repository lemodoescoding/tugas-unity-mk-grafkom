using System.Collections.Generic;
using System.IO;

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;
using UnityEditor.Events;
using UnityEngine.Events;

// One-click setup for the remaining Roll-a-Ball work.
// Run it from: Tools > Roll-a-Ball > Run Full Setup
public static class RollaballSetup
{
    const string ScenePath = "Assets/Scenes/MiniGame.unity";
    const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
    const string EnemyTag = "Enemy";
    const string DynamicMaterialPath = "Assets/Materials/DynamicObstacle.mat";
    const string DynamicPrefabPath = "Assets/Prefabs/DynamicBox.prefab";

    [MenuItem("Tools/Roll-a-Ball/Run Full Setup", priority = 0)]
    public static void RunFullSetup()
    {
        if (!EnsureSceneOpen())
            return;

        AddTag(EnemyTag);
        FixPlayerInput();
        FixEnemy();
        ReparentGeometryUnderGround();
        ConfigurePlayerSettings();
        ConfigureBuildSettings();
        BakeNavMesh();
        CreateDynamicObstacles();
        CreateRestartButton();
        SaveScene();

        Debug.Log("[Roll-a-Ball] Full setup complete: enemy fixed and moved to (0, 0, 5), " +
                  "geometry parented under Ground, NavMesh baked, Enemy tag added, dynamic boxes created, " +
                  "build scene list and windowed player settings configured.");
    }

    [MenuItem("Tools/Roll-a-Ball/Bake NavMesh", priority = 20)]
    public static void BakeNavMeshMenu()
    {
        if (!EnsureSceneOpen())
            return;
        BakeNavMesh();
        SaveScene();
        Debug.Log("[Roll-a-Ball] NavMesh re-baked.");
    }

    [MenuItem("Tools/Roll-a-Ball/Add Restart Button", priority = 10)]
    public static void AddRestartButtonMenu()
    {
        if (!EnsureSceneOpen())
            return;
        CreateRestartButton();
        SaveScene();
        Debug.Log("[Roll-a-Ball] Restart button created and wired.");
    }

    [MenuItem("Tools/Roll-a-Ball/Move Enemy Spawn", priority = 30)]
    public static void MoveEnemySpawnMenu()
    {
        if (!EnsureSceneOpen())
            return;

        GameObject enemy = GameObject.Find("Enemy");
        if (enemy == null)
        {
            Debug.LogError("[Roll-a-Ball] Could not find the Enemy GameObject.");
            return;
        }

        Undo.RecordObject(enemy.transform, "Move enemy spawn");
        enemy.transform.position = new Vector3(0f, 0f, 5f);
        EditorUtility.SetDirty(enemy);
        SaveScene();
        Debug.Log("[Roll-a-Ball] Enemy spawn moved to (0, 0, 5).");
    }

    static bool EnsureSceneOpen()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("[Roll-a-Ball] Exit Play Mode before running the setup.");
            return false;
        }

        Scene active = EditorSceneManager.GetActiveScene();
        if (active.path == ScenePath)
            return true;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return false;

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        return true;
    }

    static void SaveScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.IsValid())
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        AssetDatabase.SaveAssets();
    }

    static void AddTag(string tag)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0)
        {
            Debug.LogWarning("[Roll-a-Ball] Could not load TagManager.asset.");
            return;
        }

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");

        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == tag)
                return;
        }

        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    static void FixPlayerInput()
    {
        GameObject player = GameObject.Find("Player");
        if (player == null)
            return;

        var playerInput = player.GetComponent<UnityEngine.InputSystem.PlayerInput>();
        if (playerInput != null && string.IsNullOrEmpty(playerInput.defaultActionMap))
        {
            Undo.RecordObject(playerInput, "Set PlayerInput default map");
            playerInput.defaultActionMap = "Player";
            EditorUtility.SetDirty(playerInput);
        }

        // Persist the visual smoothing on the player Rigidbody as well.
        Rigidbody body = player.GetComponent<Rigidbody>();
        if (body != null)
        {
            Undo.RecordObject(body, "Set player interpolation");
            body.interpolation = RigidbodyInterpolation.Interpolate;
            EditorUtility.SetDirty(body);
        }
    }

    static void FixEnemy()
    {
        GameObject player = GameObject.Find("Player");
        GameObject enemy = GameObject.Find("Enemy");
        GameObject enemyBody = GameObject.Find("EnemyBody");

        if (enemy == null || enemyBody == null)
        {
            Debug.LogError("[Roll-a-Ball] Could not find the Enemy / EnemyBody GameObjects.");
            return;
        }

        // The movement script and the agent belong on the Enemy parent, not on EnemyBody.
        foreach (var movement in enemyBody.GetComponents<EnemyMovement>())
            Undo.DestroyObjectImmediate(movement);
        foreach (var agent in enemyBody.GetComponents<NavMeshAgent>())
            Undo.DestroyObjectImmediate(agent);

        var agents = enemy.GetComponents<NavMeshAgent>();
        NavMeshAgent enemyAgent = agents.Length > 0 ? agents[0] : Undo.AddComponent<NavMeshAgent>(enemy);
        for (int i = 1; i < agents.Length; i++)
            Undo.DestroyObjectImmediate(agents[i]);

        var movements = enemy.GetComponents<EnemyMovement>();
        EnemyMovement enemyMovement = movements.Length > 0 ? movements[0] : Undo.AddComponent<EnemyMovement>(enemy);
        for (int i = 1; i < movements.Length; i++)
            Undo.DestroyObjectImmediate(movements[i]);

        Undo.RecordObject(enemyAgent, "Configure NavMeshAgent");
        enemyAgent.speed = 2.5f;
        enemyAgent.acceleration = 8f;

        Undo.RecordObject(enemyMovement, "Assign enemy player");
        if (player != null)
            enemyMovement.player = player.transform;

        // Spawn the enemy a little away from the player instead of on top of it.
        Undo.RecordObject(enemy.transform, "Move enemy spawn");
        enemy.transform.position = new Vector3(0f, 0f, 5f);

        // Make sure the body keeps its tutorial shape and stays on the ground.
        Undo.RecordObject(enemyBody.transform, "Reset enemy body transform");
        enemyBody.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        enemyBody.transform.localScale = new Vector3(0.5f, 1f, 0.5f);

        // The collider that kills the player must carry the Enemy tag.
        if (enemyBody.tag != EnemyTag)
            enemyBody.tag = EnemyTag;

        EditorUtility.SetDirty(enemy);
        EditorUtility.SetDirty(enemyBody);
    }

    static void ReparentGeometryUnderGround()
    {
        GameObject ground = GameObject.Find("Ground");
        if (ground == null)
        {
            Debug.LogError("[Roll-a-Ball] Could not find the Ground GameObject.");
            return;
        }

        string[] names = { "Obstacle", "Obstacle (1)", "Obstacle (2)", "Obstacle (3)", "Obstacle (4)", "Walls" };
        int moved = 0;

        foreach (string name in names)
        {
            GameObject go = GameObject.Find(name);
            if (go == null || go.transform.parent == ground.transform)
                continue;

            Vector3 worldPosition = go.transform.position;
            Quaternion worldRotation = go.transform.rotation;

            Undo.RecordObject(go.transform, "Reparent " + name);
            Undo.SetTransformParent(go.transform, ground.transform, "Reparent " + name);
            go.transform.position = worldPosition;
            go.transform.rotation = worldRotation;
            moved++;
        }

        Debug.Log($"[Roll-a-Ball] Reparented {moved} object(s) under Ground.");
        EditorUtility.SetDirty(ground);
    }

    static void ConfigurePlayerSettings()
    {
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultIsNativeResolution = false;
        PlayerSettings.defaultScreenWidth = 1024;
        PlayerSettings.defaultScreenHeight = 768;

        SetFixedTimestep(0.01f);
    }

    static void SetFixedTimestep(float value)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset");
        if (assets == null || assets.Length == 0)
            return;

        SerializedObject timeManager = new SerializedObject(assets[0]);
        SerializedProperty fixedTimestep = timeManager.FindProperty("Fixed Timestep");
        if (fixedTimestep != null)
        {
            fixedTimestep.floatValue = value;
            timeManager.ApplyModifiedProperties();
        }
    }

    static void ConfigureBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true),
            new EditorBuildSettingsScene(SampleScenePath, false)
        };
    }

    static void BakeNavMesh()
    {
        GameObject ground = GameObject.Find("Ground");
        NavMeshSurface surface = ground != null ? ground.GetComponent<NavMeshSurface>() : null;
        if (surface == null)
        {
            Debug.LogError("[Roll-a-Ball] Could not find a NavMeshSurface on Ground.");
            return;
        }

        // "Children" is shown as "Current Object Hierarchy" in this package version.
        surface.collectObjects = CollectObjects.Children;
        surface.BuildNavMesh();

        if (surface.navMeshData == null)
        {
            Debug.LogError("[Roll-a-Ball] NavMesh bake failed (no NavMeshData was produced).");
            return;
        }

        string sceneFolder = Path.Combine(
            Path.GetDirectoryName(ScenePath) ?? "Assets",
            Path.GetFileNameWithoutExtension(ScenePath));
        string assetPath = Path.Combine(sceneFolder, "NavMesh-" + ground.name + ".asset").Replace('\\', '/');

        if (AssetDatabase.LoadAssetAtPath<NavMeshData>(assetPath) != null)
            AssetDatabase.DeleteAsset(assetPath);

        AssetDatabase.CreateAsset(surface.navMeshData, assetPath);
        EditorUtility.SetDirty(surface);
        EditorSceneManager.MarkSceneDirty(surface.gameObject.scene);
        AssetDatabase.SaveAssets();
    }

    static void CreateDynamicObstacles()
    {
        if (GameObject.Find("DynamicObstacles") != null)
            return;

        Material material = AssetDatabase.LoadAssetAtPath<Material>(DynamicMaterialPath);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");

            material = new Material(shader);
            Color color = new Color(0.95f, 0.55f, 0.15f);
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            else
                material.SetColor("_Color", color);
            AssetDatabase.CreateAsset(material, DynamicMaterialPath);
        }

        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = "DynamicBox";
        box.transform.position = new Vector3(-2.5f, 0.5f, 2f);
        box.GetComponent<MeshRenderer>().sharedMaterial = material;

        Rigidbody body = box.AddComponent<Rigidbody>();
        body.mass = 0.1f;

        NavMeshObstacle obstacle = box.AddComponent<NavMeshObstacle>();
        obstacle.carving = true;

        if (AssetDatabase.LoadAssetAtPath<GameObject>(DynamicPrefabPath) != null)
            AssetDatabase.DeleteAsset(DynamicPrefabPath);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(box, DynamicPrefabPath);
        Object.DestroyImmediate(box);

        GameObject parent = new GameObject("DynamicObstacles");
        Undo.RegisterCreatedObjectUndo(parent, "Create DynamicObstacles");

        Vector3[] positions =
        {
            new Vector3(-2.5f, 0.5f, 2f),
            new Vector3(2.5f, 0.5f, 2.5f),
            new Vector3(-3f, 0.5f, -3f),
            new Vector3(3.5f, 0.5f, -1.5f)
        };

        foreach (Vector3 position in positions)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.transform);
            instance.transform.position = position;
            Undo.RegisterCreatedObjectUndo(instance, "Create DynamicBox");
        }

        EditorUtility.SetDirty(parent);
        AssetDatabase.SaveAssets();
        Debug.Log("[Roll-a-Ball] Created 4 dynamic boxes under DynamicObstacles.");
    }

    static void CreateRestartButton()
    {
        GameObject canvas = GameObject.Find("Canvas");
        GameObject player = GameObject.Find("Player");
        if (canvas == null || player == null)
        {
            Debug.LogError("[Roll-a-Ball] Could not find the Canvas or Player GameObject.");
            return;
        }

        Transform existingButton = canvas.transform.Find("RestartButton");
        GameObject buttonObject = existingButton != null ? existingButton.gameObject : null;
        TextMeshProUGUI label = null;
        bool created = false;

        if (buttonObject == null)
        {
            created = true;

            buttonObject = new GameObject("RestartButton", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(buttonObject, "Create Restart Button");
            buttonObject.transform.SetParent(canvas.transform, false);

            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, 40f);
            rect.sizeDelta = new Vector2(220f, 60f);

            Image image = buttonObject.AddComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.color = new Color(0.92f, 0.92f, 0.92f, 1f);

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;

            GameObject labelObject = new GameObject("Text (TMP)", typeof(RectTransform));
            labelObject.transform.SetParent(buttonObject.transform, false);

            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            label = labelObject.AddComponent<TextMeshProUGUI>();
            label.text = "Restart";
            label.fontSize = 32f;
            label.color = Color.black;
            label.alignment = TextAlignmentOptions.Center;

            GameObject winTextObject = GameObject.Find("WinText");
            if (winTextObject != null)
            {
                TextMeshProUGUI winText = winTextObject.GetComponent<TextMeshProUGUI>();
                if (winText != null)
                    label.font = winText.font;
            }
        }
        else
        {
            label = buttonObject.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        // Restart logic lives on the Canvas, which survives the player's destruction.
        RestartGame restartGame = canvas.GetComponent<RestartGame>();
        if (restartGame == null)
            restartGame = Undo.AddComponent<RestartGame>(canvas);

        Button buttonComponent = buttonObject.GetComponent<Button>();
        if (buttonComponent == null)
            buttonComponent = Undo.AddComponent<Button>(buttonObject);

        if (buttonComponent.onClick.GetPersistentEventCount() == 0 && restartGame != null)
            UnityEventTools.AddPersistentListener(buttonComponent.onClick, restartGame.Restart);

        PlayerController controller = player.GetComponent<PlayerController>();
        if (controller != null)
        {
            Undo.RecordObject(controller, "Assign restart button");
            controller.restartButton = buttonObject;
            if (label != null)
                controller.restartButtonLabel = label;
            EditorUtility.SetDirty(controller);
        }

        buttonObject.SetActive(false);
        EditorUtility.SetDirty(canvas);
        EditorSceneManager.MarkSceneDirty(canvas.scene);

        Debug.Log(created
            ? "[Roll-a-Ball] Created and wired the RestartButton."
            : "[Roll-a-Ball] RestartButton already exists; references updated.");
    }
}
