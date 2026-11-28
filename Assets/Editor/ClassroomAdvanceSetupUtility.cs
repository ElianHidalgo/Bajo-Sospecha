#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Builds the small classroom/exam milestone without replacing the existing movement demo.
/// It is intentionally idempotent so it can be run again from the Unity menu during class.
/// </summary>
public static class ClassroomAdvanceSetupUtility
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string MaterialsFolder = "Assets/Environment/Materials";
    private const string ControllerPath = "Assets/Characters/Student/Controllers/StudentAnimatorController.controller";
    [MenuItem("Tools/Student Prototype/Build Classroom Advance")]
    public static void BuildClassroomAdvance()
    {
        EnsureFolders();
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject environment = GetOrCreateRoot("Environment");
        Transform classroom = GetOrCreateChild(environment.transform, "Classroom").transform;
        BuildClassroom(classroom);

        GameObject student = GameObject.Find("Student");
        if (student == null) throw new InvalidOperationException("Student GameObject is missing.");
        student.transform.SetPositionAndRotation(new Vector3(0f, 0f, -3.2f), Quaternion.identity);

        GameObject mainCamera = GameObject.Find("Main Camera");
        if (mainCamera == null) throw new InvalidOperationException("Main Camera is missing.");
        ConfigureCamera(mainCamera, student);
        EnsureSittingAnimatorParameter(student);

        Transform playerDesk = classroom.Find("StudentDesks/PlayerDesk");
        if (playerDesk == null) throw new InvalidOperationException("PlayerDesk was not created.");

        SeatInteraction seatInteraction = GetOrAddComponent<SeatInteraction>(playerDesk.gameObject);
        Transform sitPoint = playerDesk.Find("SitPoint");
        Transform standPoint = playerDesk.Find("StandPoint");
        Animator animator = student.GetComponentsInChildren<Animator>(true).FirstOrDefault();
        SetReference(seatInteraction, "sitPoint", sitPoint);
        SetReference(seatInteraction, "standPoint", standPoint);
        SetReference(seatInteraction, "player", student.transform);
        SetReference(seatInteraction, "playerMovement", student.GetComponent<StudentMovement>());
        SetReference(seatInteraction, "playerController", student.GetComponent<CharacterController>());
        SetReference(seatInteraction, "playerAnimator", animator);
        SetReference(seatInteraction, "playerCamera", mainCamera.GetComponent<StudentCameraFollow>());

        LookWhileSeated lookWhileSeated = GetOrAddComponent<LookWhileSeated>(student);
        SetReference(lookWhileSeated, "seatInteraction", seatInteraction);
        SetReference(lookWhileSeated, "cameraFollow", mainCamera.GetComponent<StudentCameraFollow>());

        GameObject systems = GetOrCreateRoot("ClassroomSystems");
        ExamTimer examTimer = GetOrAddComponent<ExamTimer>(systems);
        SuspicionSystem suspicionSystem = GetOrAddComponent<SuspicionSystem>(systems);

        GameObject canvas = BuildCanvas();
        Transform examPanel = canvas.transform.Find("ExamPanel");
        Text timerText = canvas.transform.Find("TimerText")?.GetComponent<Text>();
        Text statusText = examPanel != null ? examPanel.Find("StatusText")?.GetComponent<Text>() : null;
        Image suspicionFill = canvas.transform.Find("SuspicionBar/Fill")?.GetComponent<Image>();
        Text suspicionText = canvas.transform.Find("SuspicionText")?.GetComponent<Text>();
        Text discoveredMessage = canvas.transform.Find("DiscoveredMessage")?.GetComponent<Text>();
        Text promptText = canvas.transform.Find("PromptText")?.GetComponent<Text>();

        SetReference(examTimer, "timerText", timerText);
        SetReference(examTimer, "examPanel", examPanel?.gameObject);
        SetReference(examTimer, "statusText", statusText);
        SetReference(suspicionSystem, "suspicionFill", suspicionFill);
        SetReference(suspicionSystem, "suspicionText", suspicionText);
        SetReference(suspicionSystem, "discoveredMessage", discoveredMessage);

        Transform examPaper = playerDesk.Find("ExamPaper");
        if (examPaper == null) throw new InvalidOperationException("ExamPaper was not created.");
        ExamInteraction examInteraction = GetOrAddComponent<ExamInteraction>(examPaper.gameObject);
        SetReference(examInteraction, "seatInteraction", seatInteraction);
        SetReference(examInteraction, "examTimer", examTimer);
        SetReference(examInteraction, "player", student.transform);

        PrototypeHUD hud = GetOrAddComponent<PrototypeHUD>(canvas);
        SetReference(hud, "seatInteraction", seatInteraction);
        SetReference(hud, "examInteraction", examInteraction);
        SetReference(hud, "promptText", promptText);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.Refresh();

        Debug.Log("Classroom advance created. Controls: E seat/stand, Q/R look, F exam, P suspicion.");
    }

    [MenuItem("Tools/Student Prototype/Validate Classroom Advance")]
    public static void ValidateClassroomAdvance()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject student = GameObject.Find("Student");
        GameObject classroom = GameObject.Find("Environment/Classroom");
        GameObject playerDesk = GameObject.Find("Environment/Classroom/StudentDesks/PlayerDesk");
        GameObject canvas = GameObject.Find("Canvas");
        GameObject systems = GameObject.Find("ClassroomSystems");

        if (student == null) throw new InvalidOperationException("Student is missing.");
        if (student.GetComponent<StudentMovement>() == null) throw new InvalidOperationException("Existing StudentMovement is missing.");
        if (student.GetComponent<CharacterController>() == null) throw new InvalidOperationException("Existing CharacterController is missing.");
        if (classroom == null) throw new InvalidOperationException("Classroom is missing.");
        if (classroom.transform.Find("Walls") == null) throw new InvalidOperationException("Classroom walls are missing.");
        if (classroom.transform.Find("Board") == null) throw new InvalidOperationException("Board is missing.");
        if (classroom.transform.Find("TeacherDesk") == null) throw new InvalidOperationException("TeacherDesk is missing.");
        if (classroom.transform.Find("StudentDesks") == null) throw new InvalidOperationException("StudentDesks are missing.");
        if (playerDesk == null || playerDesk.GetComponent<SeatInteraction>() == null) throw new InvalidOperationException("PlayerDesk seat interaction is missing.");
        if (playerDesk.transform.Find("SitPoint") == null || playerDesk.transform.Find("StandPoint") == null) throw new InvalidOperationException("Seat points are missing.");
        if (playerDesk.transform.Find("ExamPaper")?.GetComponent<ExamInteraction>() == null) throw new InvalidOperationException("ExamPaper interaction is missing.");
        if (canvas == null || canvas.GetComponent<PrototypeHUD>() == null) throw new InvalidOperationException("Prototype Canvas/HUD is missing.");
        if (systems == null || systems.GetComponent<ExamTimer>() == null || systems.GetComponent<SuspicionSystem>() == null) throw new InvalidOperationException("Exam systems are missing.");

        Animator animator = student.GetComponentsInChildren<Animator>(true).FirstOrDefault();
        if (animator == null || !(animator.runtimeAnimatorController is AnimatorController controller)) throw new InvalidOperationException("Student Animator Controller is missing.");
        if (!controller.parameters.Any(parameter => parameter.name == "IsSitting")) throw new InvalidOperationException("Animator parameter IsSitting is missing.");

        int deskCount = classroom.transform.Find("StudentDesks").GetComponentsInChildren<Transform>(true).Count(transform => transform.name.StartsWith("StudentDesk", StringComparison.OrdinalIgnoreCase) || transform.name == "PlayerDesk");
        if (deskCount < 6) throw new InvalidOperationException($"Expected at least 6 student desks, found {deskCount}.");

        Debug.Log($"Classroom advance validation passed: scene={scene.path}, desks={deskCount}, student={student.name}.");
    }

    private static void BuildClassroom(Transform classroom)
    {
        Material wallMaterial = GetOrCreateMaterial("ClassroomWall", new Color(0.78f, 0.82f, 0.86f));
        Material woodMaterial = GetOrCreateMaterial("ClassroomWood", new Color(0.38f, 0.20f, 0.08f));
        Material chairMaterial = GetOrCreateMaterial("ClassroomChair", new Color(0.14f, 0.26f, 0.48f));
        Material boardMaterial = GetOrCreateMaterial("ClassroomBoard", new Color(0.04f, 0.18f, 0.12f));
        Material doorMaterial = GetOrCreateMaterial("ClassroomDoor", new Color(0.28f, 0.12f, 0.05f));
        Material paperMaterial = GetOrCreateMaterial("ExamPaper", new Color(0.96f, 0.96f, 0.90f));
        Material trimMaterial = GetOrCreateMaterial("ClassroomTrim", new Color(0.22f, 0.11f, 0.045f));
        Material glassMaterial = GetOrCreateMaterial("ClassroomGlass", new Color(0.12f, 0.38f, 0.62f));
        Material lightMaterial = GetOrCreateMaterial("ClassroomLight", new Color(0.92f, 0.86f, 0.66f));

        Transform walls = GetOrCreateChild(classroom, "Walls").transform;
        CreateBlock(walls, "BackWall", new Vector3(0f, 1.5f, 4.9f), new Vector3(12f, 3f, 0.2f), wallMaterial);
        CreateBlock(walls, "LeftWall", new Vector3(-5.9f, 1.5f, 0f), new Vector3(0.2f, 3f, 10f), wallMaterial);
        CreateBlock(walls, "RightWall", new Vector3(5.9f, 1.5f, 0f), new Vector3(0.2f, 3f, 10f), wallMaterial);
        Transform frontWall = GetOrCreateChild(walls, "FrontWall").transform;
        CreateBlock(frontWall, "LeftSection", new Vector3(-4.5f, 1.5f, -4.9f), new Vector3(3f, 3f, 0.2f), wallMaterial);
        CreateBlock(frontWall, "RightSection", new Vector3(4.5f, 1.5f, -4.9f), new Vector3(3f, 3f, 0.2f), wallMaterial);
        GameObject door = CreateBlock(walls, "Door", new Vector3(0f, 1.1f, -4.82f), new Vector3(2f, 2.2f, 0.12f), doorMaterial, false);
        door.GetComponent<Collider>().enabled = false;

        CreateBlock(classroom, "Board", new Vector3(0f, 2.2f, 4.72f), new Vector3(5.6f, 1.9f, 0.08f), boardMaterial);
        CreateDesk(classroom, "TeacherDesk", new Vector3(0f, 0f, 3.35f), woodMaterial, chairMaterial, paperMaterial, false);

        Transform desks = GetOrCreateChild(classroom, "StudentDesks").transform;
        CreateDesk(desks, "PlayerDesk", new Vector3(0f, 0f, -0.4f), woodMaterial, chairMaterial, paperMaterial, true);
        CreateDesk(desks, "StudentDesk_01", new Vector3(-3f, 0f, -0.4f), woodMaterial, chairMaterial, paperMaterial, false);
        CreateDesk(desks, "StudentDesk_02", new Vector3(3f, 0f, -0.4f), woodMaterial, chairMaterial, paperMaterial, false);
        CreateDesk(desks, "StudentDesk_03", new Vector3(-3f, 0f, 1.9f), woodMaterial, chairMaterial, paperMaterial, false);
        CreateDesk(desks, "StudentDesk_04", new Vector3(0f, 0f, 1.9f), woodMaterial, chairMaterial, paperMaterial, false);
        CreateDesk(desks, "StudentDesk_05", new Vector3(3f, 0f, 1.9f), woodMaterial, chairMaterial, paperMaterial, false);

        BuildClassroomDecor(classroom, trimMaterial, glassMaterial, lightMaterial);
    }

    private static void BuildClassroomDecor(Transform classroom, Material trimMaterial, Material glassMaterial, Material lightMaterial)
    {
        Transform decor = GetOrCreateChild(classroom, "Decor").transform;

        Transform boardFrame = GetOrCreateChild(decor, "BoardFrame").transform;
        CreateBlock(boardFrame, "Top", new Vector3(0f, 3.2f, 4.60f), new Vector3(5.95f, 0.12f, 0.14f), trimMaterial, false);
        CreateBlock(boardFrame, "Bottom", new Vector3(0f, 1.2f, 4.60f), new Vector3(5.95f, 0.12f, 0.14f), trimMaterial, false);
        CreateBlock(boardFrame, "Left", new Vector3(-2.92f, 2.2f, 4.60f), new Vector3(0.12f, 2.1f, 0.14f), trimMaterial, false);
        CreateBlock(boardFrame, "Right", new Vector3(2.92f, 2.2f, 4.60f), new Vector3(0.12f, 2.1f, 0.14f), trimMaterial, false);
        CreateBlock(decor, "BoardTray", new Vector3(0f, 1.13f, 4.47f), new Vector3(5.65f, 0.08f, 0.28f), trimMaterial, false);

        Transform doorFrame = GetOrCreateChild(decor, "DoorFrame").transform;
        CreateBlock(doorFrame, "Left", new Vector3(-1.08f, 1.1f, -4.62f), new Vector3(0.14f, 2.35f, 0.16f), trimMaterial, false);
        CreateBlock(doorFrame, "Right", new Vector3(1.08f, 1.1f, -4.62f), new Vector3(0.14f, 2.35f, 0.16f), trimMaterial, false);
        CreateBlock(doorFrame, "Top", new Vector3(0f, 2.25f, -4.62f), new Vector3(2.3f, 0.14f, 0.16f), trimMaterial, false);

        Transform windows = GetOrCreateChild(decor, "Windows").transform;
        CreateWindow(windows, "WindowLeft", new Vector3(-5.76f, 2.05f, 1.65f), glassMaterial, trimMaterial);
        CreateWindow(windows, "WindowRight", new Vector3(5.76f, 2.05f, 1.65f), glassMaterial, trimMaterial);

        Transform ceilingLights = GetOrCreateChild(decor, "CeilingLights").transform;
        CreateCeilingLight(ceilingLights, "LightLeft", new Vector3(-3f, 2.92f, 1.7f), lightMaterial);
        CreateCeilingLight(ceilingLights, "LightCenter", new Vector3(0f, 2.92f, 1.7f), lightMaterial);
        CreateCeilingLight(ceilingLights, "LightRight", new Vector3(3f, 2.92f, 1.7f), lightMaterial);
    }

    private static void CreateWindow(Transform parent, string name, Vector3 position, Material glassMaterial, Material trimMaterial)
    {
        Transform window = GetOrCreateChild(parent, name).transform;
        window.localPosition = position;
        window.localRotation = Quaternion.identity;
        window.localScale = Vector3.one;

        CreateBlock(window, "Glass", Vector3.zero, new Vector3(0.08f, 1.5f, 2.4f), glassMaterial, false);
        CreateBlock(window, "TopFrame", new Vector3(0f, 0.82f, 0f), new Vector3(0.12f, 0.10f, 2.6f), trimMaterial, false);
        CreateBlock(window, "BottomFrame", new Vector3(0f, -0.82f, 0f), new Vector3(0.12f, 0.10f, 2.6f), trimMaterial, false);
        CreateBlock(window, "LeftFrame", new Vector3(0f, 0f, -1.25f), new Vector3(0.12f, 1.6f, 0.10f), trimMaterial, false);
        CreateBlock(window, "RightFrame", new Vector3(0f, 0f, 1.25f), new Vector3(0.12f, 1.6f, 0.10f), trimMaterial, false);
        CreateBlock(window, "MiddleFrame", new Vector3(0f, 0f, 0f), new Vector3(0.12f, 1.5f, 0.08f), trimMaterial, false);
    }

    private static void CreateCeilingLight(Transform parent, string name, Vector3 position, Material lightMaterial)
    {
        GameObject fixture = CreateBlock(parent, name, position, new Vector3(1.25f, 0.08f, 0.35f), lightMaterial, false);
        Light light = GetOrAddComponent<Light>(fixture);
        light.type = LightType.Point;
        light.color = new Color(1f, 0.88f, 0.68f);
        light.intensity = 1.2f;
        light.range = 5f;
        light.shadows = LightShadows.None;
    }

    private static void CreateDesk(
        Transform parent,
        string name,
        Vector3 position,
        Material deskMaterial,
        Material chairMaterial,
        Material paperMaterial,
        bool isPlayerDesk)
    {
        Transform root = GetOrCreateChild(parent, name).transform;
        root.localPosition = position;
        root.localRotation = Quaternion.identity;
        root.localScale = Vector3.one;

        Transform desk = GetOrCreateChild(root, "Desk").transform;
        CreateBlock(desk, "DeskTop", new Vector3(0f, 1.05f, 0f), new Vector3(1.6f, 0.15f, 1.1f), deskMaterial);
        CreateBlock(desk, "LegLeft", new Vector3(-0.62f, 0.5f, 0f), new Vector3(0.12f, 1f, 0.12f), deskMaterial);
        CreateBlock(desk, "LegRight", new Vector3(0.62f, 0.5f, 0f), new Vector3(0.12f, 1f, 0.12f), deskMaterial);

        Transform chair = GetOrCreateChild(root, "Chair").transform;
        chair.localPosition = new Vector3(0f, 0f, -0.82f);
        CreateBlock(chair, "Seat", new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.12f, 0.9f), chairMaterial);
        // The chair is in front of the desk (negative Z), so its back must be
        // behind the seated player, away from the desk.
        CreateBlock(chair, "Back", new Vector3(0f, 0.9f, -0.35f), new Vector3(0.9f, 0.9f, 0.12f), chairMaterial);

        if (!isPlayerDesk) return;

        Transform sitPoint = GetOrCreateChild(root, "SitPoint").transform;
        sitPoint.localPosition = new Vector3(0f, 0f, -0.82f);
        sitPoint.localRotation = Quaternion.identity;
        Transform standPoint = GetOrCreateChild(root, "StandPoint").transform;
        standPoint.localPosition = new Vector3(0f, 0f, -1.65f);
        standPoint.localRotation = Quaternion.identity;
        Transform lookPivot = GetOrCreateChild(root, "LookPivot").transform;
        lookPivot.localPosition = new Vector3(0f, 1.15f, -0.82f);
        lookPivot.localRotation = Quaternion.identity;

        GameObject paper = CreateBlock(root, "ExamPaper", new Vector3(0f, 1.16f, 0f), new Vector3(0.85f, 0.025f, 0.55f), paperMaterial);
        paper.GetComponent<Collider>().isTrigger = true;
    }

    private static GameObject BuildCanvas()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null)
        {
            canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.layer = LayerMask.NameToLayer("UI");
        }

        Canvas canvasComponent = canvas.GetComponent<Canvas>();
        canvasComponent.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasComponent.sortingOrder = 10;
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        canvasRect.localPosition = Vector3.zero;
        canvasRect.localRotation = Quaternion.identity;
        canvasRect.localScale = Vector3.one;
        canvasRect.anchorMin = Vector2.zero;
        canvasRect.anchorMax = Vector2.zero;
        canvasRect.pivot = Vector2.zero;
        canvasRect.sizeDelta = new Vector2(1280f, 720f);
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);

        Text timer = CreateText(canvas.transform, "TimerText", "Tiempo: 40:00", 24, Color.white, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-420f, 300f), new Vector2(300f, 45f));
        Text suspicion = CreateText(canvas.transform, "SuspicionText", "Sospecha: 0%", 24, Color.white, TextAnchor.MiddleRight, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(420f, 300f), new Vector2(300f, 45f));
        CreateImage(canvas.transform, "SuspicionBar", new Color(0.08f, 0.08f, 0.08f, 0.85f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(420f, 265f), new Vector2(280f, 18f));
        Transform bar = canvas.transform.Find("SuspicionBar");
        Image fill = CreateImage(bar, "Fill", new Color(0.85f, 0.16f, 0.12f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).GetComponent<Image>();
        RectTransform fillRect = fill.rectTransform;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.fillAmount = 0f;

        Text prompt = CreateText(canvas.transform, "PromptText", string.Empty, 22, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(760f, 100f));
        prompt.gameObject.SetActive(false);

        GameObject examPanel = CreateImage(canvas.transform, "ExamPanel", new Color(0.04f, 0.05f, 0.08f, 0.94f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 260f));
        CreateText(examPanel.transform, "Title", "EXAMEN", 30, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(500f, 55f));
        CreateText(examPanel.transform, "StatusText", "El examen ha comenzado", 22, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500f, 80f));
        examPanel.SetActive(false);

        Text discovered = CreateText(canvas.transform, "DiscoveredMessage", "Has sido descubierto", 26, new Color(1f, 0.18f, 0.15f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(520f, 45f));
        discovered.gameObject.SetActive(false);
        return canvas;
    }

    private static void ConfigureCamera(GameObject cameraObject, GameObject student)
    {
        StudentCameraFollow follow = cameraObject.GetComponent<StudentCameraFollow>();
        if (follow == null) follow = cameraObject.AddComponent<StudentCameraFollow>();
        Transform target = student.transform.Find("CameraTarget");
        SetReference(follow, "target", target);

        SerializedObject serializedFollow = new SerializedObject(follow);
        serializedFollow.FindProperty("offset").vector3Value = new Vector3(0f, 2.8f, -4.2f);
        serializedFollow.FindProperty("firstPersonSeatedOffset").vector3Value = new Vector3(0f, 0.05f, -0.04f);
        serializedFollow.FindProperty("positionSmoothTime").floatValue = 0.12f;
        serializedFollow.FindProperty("lookHeight").floatValue = 1.1f;
        serializedFollow.FindProperty("seatedLookDownAngle").floatValue = 10f;
        serializedFollow.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureSittingAnimatorParameter(GameObject student)
    {
        Animator animator = student.GetComponentsInChildren<Animator>(true).FirstOrDefault();
        AnimatorController controller = animator != null ? animator.runtimeAnimatorController as AnimatorController : null;
        if (controller == null) return;
        if (!controller.parameters.Any(parameter => parameter.name == "IsSitting")) controller.AddParameter("IsSitting", AnimatorControllerParameterType.Bool);
        EditorUtility.SetDirty(controller);
    }

    private static Text CreateText(Transform parent, string name, string text, int fontSize, Color color, TextAnchor alignment, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        Transform existing = parent.Find(name);
        GameObject gameObject = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Text));
        gameObject.transform.SetParent(parent, false);
        Text component = gameObject.GetComponent<Text>();
        component.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        component.text = text;
        component.fontSize = fontSize;
        component.color = color;
        component.alignment = alignment;
        component.horizontalOverflow = HorizontalWrapMode.Wrap;
        component.verticalOverflow = VerticalWrapMode.Overflow;
        RectTransform rect = component.rectTransform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return component;
    }

    private static GameObject CreateImage(Transform parent, string name, Color color, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        Transform existing = parent.Find(name);
        GameObject gameObject = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
        gameObject.transform.SetParent(parent, false);
        Image image = gameObject.GetComponent<Image>();
        image.color = color;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return gameObject;
    }

    private static GameObject CreateBlock(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material, bool colliderEnabled = true)
    {
        Transform existing = parent.Find(name);
        GameObject gameObject = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
        gameObject.name = name;
        gameObject.transform.SetParent(parent, false);
        gameObject.transform.localPosition = localPosition;
        gameObject.transform.localRotation = Quaternion.identity;
        gameObject.transform.localScale = localScale;

        Renderer renderer = gameObject.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        Collider collider = gameObject.GetComponent<Collider>();
        if (collider != null) collider.enabled = colliderEnabled;
        return gameObject;
    }

    private static Material GetOrCreateMaterial(string name, Color color)
    {
        string path = $"{MaterialsFolder}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }

        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void EnsureFolders()
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(Application.dataPath, "Environment/Materials"));
        AssetDatabase.Refresh();
    }

    private static GameObject GetOrCreateRoot(string name)
    {
        GameObject existing = GameObject.Find(name);
        return existing != null ? existing : new GameObject(name);
    }

    private static GameObject GetOrCreateChild(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null) return existing.gameObject;

        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        return child;
    }

    private static T GetOrAddComponent<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }

    private static void SetReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null) return;
        property.objectReferenceValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
