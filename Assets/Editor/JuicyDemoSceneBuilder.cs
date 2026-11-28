using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class JuicyDemoSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/JuicyPrototype.unity";
    private const string RootFolder = "Assets/JuicyDemo";
    private const string MaterialFolder = RootFolder + "/Materials";
    private const string StudentPrefabPath = "Assets/Characters/Student/Student.prefab";

    private static readonly Vector3[] CrystalPositions =
    {
        new Vector3(-6f, 0f, 0f),
        new Vector3(6f, 0f, 0f),
        new Vector3(0f, 0f, 6f),
        new Vector3(0f, 0f, -6f),
        new Vector3(-4.5f, 0f, 4.5f),
        new Vector3(4.5f, 0f, -4.5f)
    };

    [MenuItem("Tools/Juicy Demo/Crear escena nueva")]
    public static void BuildScene()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Juicy Demo", "Detén Play Mode antes de generar la escena.", "Aceptar");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            EditorUtility.DisplayDialog(
                "La escena ya existe",
                "No se sobrescribió ningún archivo. Abre Assets/Scenes/JuicyPrototype.unity para continuar.",
                "Aceptar");
            return;
        }

        Scene currentScene = SceneManager.GetActiveScene();
        if (currentScene.isDirty)
        {
            EditorUtility.DisplayDialog(
                "Escena actual sin guardar",
                "Guarda o descarta los cambios de la escena actual antes de crear la escena nueva.",
                "Aceptar");
            return;
        }

        GameObject studentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StudentPrefabPath);
        if (studentPrefab == null)
        {
            EditorUtility.DisplayDialog("Falta el personaje", "No se encontró " + StudentPrefabPath, "Aceptar");
            return;
        }

        EnsureFolder(MaterialFolder);
        Material floorMaterial = CreateMaterial(
            "ArenaAzul",
            new Color(0.07f, 0.12f, 0.22f),
            new Color(0.015f, 0.035f, 0.08f));
        Material rimMaterial = CreateMaterial(
            "BordeTurquesa",
            new Color(0.08f, 0.56f, 0.63f),
            new Color(0.02f, 0.35f, 0.43f));
        Material padMaterial = CreateMaterial(
            "BaseDorada",
            new Color(0.95f, 0.48f, 0.13f),
            new Color(0.3f, 0.09f, 0.015f));
        Material crystalMaterial = CreateMaterial(
            "CristalCian",
            new Color(0.14f, 0.86f, 0.95f),
            new Color(0.08f, 1.35f, 1.7f));
        Material crystalAccentMaterial = CreateMaterial(
            "CristalCoral",
            new Color(1f, 0.3f, 0.47f),
            new Color(1.2f, 0.08f, 0.19f));
        Mesh crystalMesh = CreateCrystalMesh();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SceneManager.SetActiveScene(scene);

        GameObject world = new GameObject("Aula de cristales");
        GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
        platform.name = "Plataforma principal";
        platform.transform.SetParent(world.transform, false);
        platform.transform.position = new Vector3(0f, -0.35f, 0f);
        platform.transform.localScale = new Vector3(18.5f, 0.7f, 18.5f);
        platform.GetComponent<Renderer>().sharedMaterial = floorMaterial;

        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Piso jugable";
        floor.transform.SetParent(world.transform, false);
        floor.transform.position = new Vector3(0f, 0.01f, 0f);
        floor.transform.localScale = new Vector3(1.8f, 1f, 1.8f);
        floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;

        CreateRim(world.transform, rimMaterial);
        CreateDecorativePillars(world.transform, rimMaterial);
        CreateCrystalPads(world.transform, padMaterial);

        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(studentPrefab);
        player.name = "Estudiante";
        player.transform.position = new Vector3(0f, 0.02f, 0f);
        player.transform.rotation = Quaternion.identity;
        if (player.GetComponent<PlayerLandingSquash>() == null)
        {
            player.AddComponent<PlayerLandingSquash>();
        }

        CameraShake cameraShake = CreateCamera(player);

        GameObject systems = new GameObject("Sistemas Juicy Demo");
        ParticleSystem burst = CreatePickupParticles(systems.transform);
        CreateHud(out Text counterLabel, out Text statusLabel, out GameObject completionPanel, out RectTransform counterBadge);

        JuicyDemoController controller = systems.AddComponent<JuicyDemoController>();
        SerializedObject controllerData = new SerializedObject(controller);
        controllerData.FindProperty("crystalsToCollect").intValue = CrystalPositions.Length;
        controllerData.FindProperty("counterLabel").objectReferenceValue = counterLabel;
        controllerData.FindProperty("statusLabel").objectReferenceValue = statusLabel;
        controllerData.FindProperty("completionPanel").objectReferenceValue = completionPanel;
        controllerData.FindProperty("counterBadge").objectReferenceValue = counterBadge;
        controllerData.FindProperty("cameraShake").objectReferenceValue = cameraShake;
        controllerData.FindProperty("collectionBurst").objectReferenceValue = burst;
        controllerData.ApplyModifiedPropertiesWithoutUndo();

        for (int i = 0; i < CrystalPositions.Length; i++)
        {
            Material material = i % 2 == 0 ? crystalMaterial : crystalAccentMaterial;
            CreateCrystal(world.transform, crystalMesh, material, controller, i, CrystalPositions[i]);
        }

        CreateLighting(world.transform);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.23f, 0.3f, 0.44f);
        RenderSettings.ambientEquatorColor = new Color(0.12f, 0.18f, 0.28f);
        RenderSettings.ambientGroundColor = new Color(0.04f, 0.06f, 0.1f);

        EditorSceneManager.MarkSceneDirty(scene);
        bool sceneSaved = EditorSceneManager.SaveScene(scene, ScenePath);
        if (!sceneSaved)
        {
            Debug.LogError("Juicy Demo: la escena nueva no pudo guardarse en " + ScenePath);
            return;
        }

        AddSceneToBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        SceneView.lastActiveSceneView?.LookAt(
            new Vector3(0f, 0.6f, 0f),
            Quaternion.Euler(52f, -35f, 0f),
            15f);
        Selection.activeGameObject = player;

        Debug.Log("Juicy Demo creada: " + ScenePath + ". SampleScene se mantuvo intacta y conserva su posición en Build Settings.");
        EditorUtility.DisplayDialog(
            "Juicy Demo lista",
            "Se creó JuicyPrototype.unity con el personaje, seis cristales, HUD y efectos. SampleScene no se modificó.",
            "Aceptar");
    }

    private static void CreateRim(Transform parent, Material material)
    {
        CreateCube("Borde norte", parent, new Vector3(0f, 0.05f, 9.05f), new Vector3(18.1f, 0.22f, 0.22f), material);
        CreateCube("Borde sur", parent, new Vector3(0f, 0.05f, -9.05f), new Vector3(18.1f, 0.22f, 0.22f), material);
        CreateCube("Borde este", parent, new Vector3(9.05f, 0.05f, 0f), new Vector3(0.22f, 0.22f, 18.1f), material);
        CreateCube("Borde oeste", parent, new Vector3(-9.05f, 0.05f, 0f), new Vector3(0.22f, 0.22f, 18.1f), material);
    }

    private static void CreateDecorativePillars(Transform parent, Material material)
    {
        Vector3[] positions =
        {
            new Vector3(-8.1f, 0.7f, -8.1f),
            new Vector3(-8.1f, 0.7f, 8.1f),
            new Vector3(8.1f, 0.7f, -8.1f),
            new Vector3(8.1f, 0.7f, 8.1f)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "Baliza " + (i + 1).ToString("00");
            pillar.transform.SetParent(parent, false);
            pillar.transform.position = positions[i];
            pillar.transform.localScale = new Vector3(0.38f, 0.7f, 0.38f);
            pillar.GetComponent<Renderer>().sharedMaterial = material;
        }
    }

    private static void CreateCrystalPads(Transform parent, Material material)
    {
        for (int i = 0; i < CrystalPositions.Length; i++)
        {
            Vector3 position = CrystalPositions[i];
            GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pad.name = "Pedestal cristal " + (i + 1).ToString("00");
            pad.transform.SetParent(parent, false);
            pad.transform.position = position + new Vector3(0f, 0.16f, 0f);
            pad.transform.localScale = new Vector3(0.9f, 0.16f, 0.9f);
            pad.GetComponent<Renderer>().sharedMaterial = material;
        }
    }

    private static void CreateCrystal(
        Transform parent,
        Mesh mesh,
        Material material,
        JuicyDemoController controller,
        int index,
        Vector3 position)
    {
        GameObject crystal = new GameObject("Cristal " + (index + 1).ToString("00"));
        crystal.transform.SetParent(parent, false);
        crystal.transform.position = position + new Vector3(0f, 0.98f, 0f);
        crystal.AddComponent<MeshFilter>().sharedMesh = mesh;
        crystal.AddComponent<MeshRenderer>().sharedMaterial = material;

        SphereCollider trigger = crystal.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.58f;

        Rigidbody body = crystal.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        CollectibleCrystal pickup = crystal.AddComponent<CollectibleCrystal>();
        SerializedObject pickupData = new SerializedObject(pickup);
        pickupData.FindProperty("demoController").objectReferenceValue = controller;
        pickupData.FindProperty("display").objectReferenceValue = crystal.transform;
        pickupData.ApplyModifiedPropertiesWithoutUndo();
    }

    private static CameraShake CreateCamera(GameObject player)
    {
        GameObject rig = new GameObject("Camara seguimiento");
        Transform target = player.transform;
        Vector3 offset = new Vector3(0f, 4f, -7f);
        rig.transform.position = target.position + offset;
        rig.transform.LookAt(target.position + Vector3.up * 1.35f);

        StudentCameraFollow follow = rig.AddComponent<StudentCameraFollow>();
        SerializedObject followData = new SerializedObject(follow);
        followData.FindProperty("target").objectReferenceValue = target;
        followData.FindProperty("offset").vector3Value = offset;
        followData.FindProperty("lookHeight").floatValue = 1.35f;
        followData.ApplyModifiedPropertiesWithoutUndo();

        GameObject cameraObject = new GameObject("Camara principal");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(rig.transform, false);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 58f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 120f;
        cameraObject.AddComponent<AudioListener>();
        return cameraObject.AddComponent<CameraShake>();
    }

    private static ParticleSystem CreatePickupParticles(Transform parent)
    {
        GameObject particleObject = new GameObject("Particulas de recoleccion");
        particleObject.transform.SetParent(parent, false);
        ParticleSystem particles = particleObject.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = particles.main;
        main.duration = 0.65f;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.72f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
        main.startColor = new Color(0.2f, 0.92f, 1f, 1f);
        main.maxParticles = 160;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.12f;

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.18f, 0.92f, 1f), 0f),
                new GradientColorKey(new Color(1f, 0.42f, 0.22f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = gradient;

        ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particles.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(1f, 0f));
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        return particles;
    }

    private static GameObject CreateHud(
        out Text counterLabel,
        out Text statusLabel,
        out GameObject completionPanel,
        out RectTransform counterBadge)
    {
        GameObject canvasObject = new GameObject("HUD Juicy Demo", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        counterBadge = CreateRect(
            "Panel de objetivo",
            canvasObject.transform,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(670f, 235f),
            new Vector2(26f, -26f));
        Image panelImage = counterBadge.gameObject.AddComponent<Image>();
        panelImage.color = new Color(0.035f, 0.075f, 0.14f, 0.9f);

        Text title = CreateText(
            "Titulo",
            counterBadge,
            "AULA DE CRISTALES",
            38,
            FontStyle.Bold,
            new Color(0.5f, 0.94f, 1f),
            TextAnchor.MiddleLeft,
            new Vector2(620f, 48f),
            new Vector2(26f, -26f));
        title.horizontalOverflow = HorizontalWrapMode.Overflow;

        counterLabel = CreateText(
            "Contador",
            counterBadge,
            "CRISTALES  00 / 06",
            31,
            FontStyle.Bold,
            Color.white,
            TextAnchor.MiddleLeft,
            new Vector2(620f, 45f),
            new Vector2(26f, -78f));

        statusLabel = CreateText(
            "Instrucciones",
            counterBadge,
            "Encuentra los cristales brillantes por toda el aula.",
            22,
            FontStyle.Normal,
            new Color(0.82f, 0.88f, 0.97f),
            TextAnchor.MiddleLeft,
            new Vector2(620f, 42f),
            new Vector2(26f, -126f));

        CreateText(
            "Controles",
            counterBadge,
            "WASD mover    SHIFT correr    SPACE saltar",
            19,
            FontStyle.Bold,
            new Color(1f, 0.72f, 0.38f),
            TextAnchor.MiddleLeft,
            new Vector2(620f, 38f),
            new Vector2(26f, -176f));

        RectTransform completionRect = CreateRect(
            "Panel de victoria",
            canvasObject.transform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(700f, 250f),
            Vector2.zero);
        Image completionImage = completionRect.gameObject.AddComponent<Image>();
        completionImage.color = new Color(0.025f, 0.07f, 0.12f, 0.96f);
        CreateText(
            "Mensaje de victoria",
            completionRect,
            "¡AULA RECARGADA!\nPresiona R para jugar otra vez",
            34,
            FontStyle.Bold,
            Color.white,
            TextAnchor.MiddleCenter,
            new Vector2(640f, 210f),
            Vector2.zero);
        completionPanel = completionRect.gameObject;
        completionPanel.SetActive(false);

        return canvasObject;
    }

    private static RectTransform CreateRect(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 size,
        Vector2 anchoredPosition)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = anchorMin == new Vector2(0f, 1f) ? new Vector2(0f, 1f) : new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = anchoredPosition;
        return rect;
    }

    private static Text CreateText(
        string name,
        Transform parent,
        string value,
        int fontSize,
        FontStyle style,
        Color color,
        TextAnchor alignment,
        Vector2 size,
        Vector2 anchoredPosition)
    {
        Vector2 anchor = alignment == TextAnchor.MiddleCenter
            ? new Vector2(0.5f, 0.5f)
            : new Vector2(0f, 1f);
        RectTransform rect = CreateRect(
            name,
            parent,
            anchor,
            anchor,
            size,
            anchoredPosition);
        Text text = rect.gameObject.AddComponent<Text>();
        text.text = value;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private static void CreateLighting(Transform parent)
    {
        GameObject lightObject = new GameObject("Luz principal");
        lightObject.transform.SetParent(parent, false);
        lightObject.transform.rotation = Quaternion.Euler(47f, -28f, 0f);
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(0.78f, 0.88f, 1f);
        light.intensity = 1.15f;
        light.shadows = LightShadows.Soft;
    }

    private static GameObject CreateCube(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.position = position;
        cube.transform.localScale = scale;
        cube.GetComponent<Renderer>().sharedMaterial = material;
        return cube;
    }

    private static Material CreateMaterial(string assetName, Color baseColor, Color emissionColor)
    {
        string path = MaterialFolder + "/" + assetName + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            material = new Material(shader);
            material.name = assetName;
            AssetDatabase.CreateAsset(material, path);
        }

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", baseColor);
        }
        else
        {
            material.color = baseColor;
        }

        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emissionColor);
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static Mesh CreateCrystalMesh()
    {
        const string meshPath = MaterialFolder + "/CristalOctaedro.asset";
        Mesh existingMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (existingMesh != null)
        {
            return existingMesh;
        }

        Mesh mesh = new Mesh { name = "Cristal octaedro" };
        mesh.vertices = new[]
        {
            new Vector3(0f, 0.75f, 0f),
            new Vector3(0f, -0.75f, 0f),
            new Vector3(0.45f, 0f, 0f),
            new Vector3(0f, 0f, 0.45f),
            new Vector3(-0.45f, 0f, 0f),
            new Vector3(0f, 0f, -0.45f)
        };
        mesh.triangles = new[]
        {
            0, 3, 2, 0, 4, 3, 0, 5, 4, 0, 2, 5,
            1, 2, 3, 1, 3, 4, 1, 4, 5, 1, 5, 2
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, meshPath);
        return mesh;
    }

    private static void AddSceneToBuildSettings()
    {
        EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
        foreach (EditorBuildSettingsScene buildScene in current)
        {
            if (buildScene.path == ScenePath)
            {
                return;
            }
        }

        EditorBuildSettingsScene[] updated = new EditorBuildSettingsScene[current.Length + 1];
        for (int i = 0; i < current.Length; i++)
        {
            updated[i] = current[i];
        }

        updated[current.Length] = new EditorBuildSettingsScene(ScenePath, true);
        EditorBuildSettings.scenes = updated;
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        string parentPath = Path.GetDirectoryName(folderPath).Replace("\\", "/");
        string folderName = Path.GetFileName(folderPath);
        EnsureFolder(parentPath);
        AssetDatabase.CreateFolder(parentPath, folderName);
    }
}
