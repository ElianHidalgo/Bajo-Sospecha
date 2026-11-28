#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-time editor setup for the simple student movement milestone.
/// This file only helps build the scene; the playable runtime uses the two scripts in Scripts/Player.
/// </summary>
public static class StudentSetupUtility
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string ModelPath = "Assets/Characters/Student/Model/Ty.fbx";
    private const string AnimationFolder = "Assets/Characters/Student/Animations";
    private const string ControllerPath = "Assets/Characters/Student/Controllers/StudentAnimatorController.controller";
    private const string FloorMaterialPath = "Assets/Environment/Materials/FloorMaterial.mat";
    private const string FallbackClipPath = "Assets/Characters/Student/Animations/FallbackPose.anim";

    [MenuItem("Tools/Student Prototype/Build Movement Demo")]
    public static void BuildStudentMovementDemo()
    {
        EnsureFolders();
        ConfigureMainModel();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureAnimationImports();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject environment = GetOrCreateRoot("Environment");
        GameObject classroom = GetOrCreateChild(environment.transform, "Classroom");
        GameObject floor = GetOrCreateFloor(classroom.transform);

        Material floorMaterial = GetOrCreateFloorMaterial();
        floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;

        GameObject student = GetOrCreateRoot("Student");
        ConfigureStudent(student);

        GameObject mainCamera = FindOrCreateMainCamera();
        ConfigureCamera(mainCamera, student.transform.Find("CameraTarget"));

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.Refresh();

        Debug.Log("Student movement demo created in SampleScene. Controls: WASD, Shift, Space.");
    }

    [MenuItem("Tools/Student Prototype/Open Movement Demo")]
    public static void OpenMovementDemoForPresentation()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject student = GameObject.Find("Student");
        if (student != null) Selection.activeGameObject = student;
    }

    [MenuItem("Tools/Student Prototype/Validate Movement Demo")]
    public static void ValidateStudentMovementDemo()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject student = GameObject.Find("Student");
        GameObject floor = GameObject.Find("Environment/Classroom/Floor");
        GameObject camera = GameObject.Find("Main Camera");

        if (student == null) throw new InvalidOperationException("Student GameObject is missing.");
        if (floor == null) throw new InvalidOperationException("Floor GameObject is missing.");
        if (camera == null) throw new InvalidOperationException("Main Camera is missing.");
        if (student.GetComponent<CharacterController>() == null) throw new InvalidOperationException("Student CharacterController is missing.");
        if (student.GetComponent<StudentMovement>() == null) throw new InvalidOperationException("StudentMovement is missing.");
        if (floor.GetComponent<Collider>() == null) throw new InvalidOperationException("Floor Collider is missing.");
        if (camera.GetComponent<StudentCameraFollow>() == null) throw new InvalidOperationException("StudentCameraFollow is missing.");

        Animator animator = student.GetComponentsInChildren<Animator>(true).FirstOrDefault();
        if (animator == null || animator.runtimeAnimatorController == null) throw new InvalidOperationException("Student Animator Controller is missing.");

        AnimatorController controller = animator.runtimeAnimatorController as AnimatorController;
        if (controller == null) throw new InvalidOperationException("Student Animator Controller asset is invalid.");

        string[] expectedStates = { "Idle", "Walk", "Run", "Jump" };
        AnimatorState[] states = controller.layers[0].stateMachine.states.Select(state => state.state).ToArray();
        string[] stateNames = states.Select(state => state.name).ToArray();
        foreach (string expectedState in expectedStates)
        {
            if (!stateNames.Contains(expectedState)) throw new InvalidOperationException($"Animator state '{expectedState}' is missing.");
        }

        foreach (AnimatorState state in states.Where(state => expectedStates.Contains(state.name)))
        {
            if (state.motion == null) throw new InvalidOperationException($"Animator state '{state.name}' has no animation clip.");
        }

        int uniqueMotionCount = states
            .Where(state => expectedStates.Contains(state.name))
            .Select(state => state.motion)
            .Distinct()
            .Count();
        if (uniqueMotionCount < expectedStates.Length) throw new InvalidOperationException("Idle, Walk, Run and Jump are not using four distinct animation clips.");

        string[] expectedParameters = { "Speed", "IsGrounded", "Jump" };
        foreach (string expectedParameter in expectedParameters)
        {
            if (!controller.parameters.Any(parameter => parameter.name == expectedParameter))
                throw new InvalidOperationException($"Animator parameter '{expectedParameter}' is missing.");
        }

        Debug.Log($"Validation passed: scene={scene.path}, student={student.name}, floor={floor.name}, camera={camera.name}, controller={controller.name}.");
    }

    private static void EnsureFolders()
    {
        Directory.CreateDirectory(Path.Combine(Application.dataPath, "Characters/Student/Animations"));
        Directory.CreateDirectory(Path.Combine(Application.dataPath, "Characters/Student/Controllers"));
        Directory.CreateDirectory(Path.Combine(Application.dataPath, "Characters/Student/Materials"));
        Directory.CreateDirectory(Path.Combine(Application.dataPath, "Environment/Materials"));
        Directory.CreateDirectory(Path.Combine(Application.dataPath, "Editor"));
        AssetDatabase.Refresh();
    }

    private static void ConfigureMainModel()
    {
        ModelImporter importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        if (importer == null)
        {
            Debug.LogWarning($"Could not find model importer at {ModelPath}.");
            return;
        }

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.SaveAndReimport();

        Avatar avatar = FindValidAvatar(ModelPath);
        Debug.Log(avatar != null && avatar.isValid
            ? $"Humanoid avatar valid: {avatar.name}"
            : "Humanoid avatar was not validated yet.");
    }

    private static void ConfigureAnimationImports()
    {
        Avatar avatar = FindValidAvatar(ModelPath);
        if (avatar == null || !avatar.isValid)
        {
            Debug.LogWarning("Animation imports were not configured because the main Humanoid Avatar is invalid.");
            return;
        }

        string[] animationPaths = AssetDatabase.FindAssets("t:Model", new[] { AnimationFolder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .ToArray();

        foreach (string path in animationPaths)
        {
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = avatar;
            importer.importAnimation = true;

            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;

            bool isJump = Path.GetFileNameWithoutExtension(path).IndexOf("jump", StringComparison.OrdinalIgnoreCase) >= 0;
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i].loopTime = !isJump;
                clips[i].loopPose = !isJump;
            }

            if (clips.Length > 0) importer.clipAnimations = clips;
            importer.SaveAndReimport();
            Debug.Log($"Configured animation import: {path} using {avatar.name}; loop={!isJump}.");
        }
    }

    private static void ConfigureStudent(GameObject student)
    {
        student.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        Transform visual = student.transform.Find("Ty");
        if (visual == null)
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (modelAsset != null)
            {
                GameObject modelInstance = PrefabUtility.InstantiatePrefab(modelAsset, student.transform) as GameObject;
                if (modelInstance != null)
                {
                    modelInstance.name = "Ty";
                    visual = modelInstance.transform;
                    visual.localPosition = Vector3.zero;
                    visual.localRotation = Quaternion.identity;
                    visual.localScale = Vector3.one;
                }
            }
        }

        if (visual == null)
        {
            Debug.LogError("The Ty model could not be instantiated.");
            return;
        }

        AlignModelFeetToFloor(student.transform, visual);

        CharacterController controller = student.GetComponent<CharacterController>();
        if (controller == null) controller = student.AddComponent<CharacterController>();

        Bounds bounds = GetRendererBounds(student.gameObject);
        float modelHeight = Mathf.Max(1.5f, bounds.size.y);
        controller.height = modelHeight;
        controller.radius = Mathf.Clamp(modelHeight * 0.2f, 0.25f, 0.45f);
        controller.center = new Vector3(0f, modelHeight * 0.5f, 0f);
        controller.stepOffset = Mathf.Min(0.3f, controller.height * 0.25f);
        controller.slopeLimit = 45f;

        Animator animator = student.GetComponentsInChildren<Animator>(true).FirstOrDefault();
        if (animator == null) animator = student.AddComponent<Animator>();

        Avatar avatar = FindValidAvatar(ModelPath);
        if (avatar != null) animator.avatar = avatar;
        animator.applyRootMotion = false;

        AnimatorController controllerAsset = CreateAnimatorController(animator);
        animator.runtimeAnimatorController = controllerAsset;

        StudentMovement movement = student.GetComponent<StudentMovement>();
        if (movement == null) movement = student.AddComponent<StudentMovement>();

        Transform cameraTransform = FindOrCreateMainCamera().transform;
        SetReference(movement, "animator", animator);
        SetReference(movement, "cameraTransform", cameraTransform);

        Transform cameraTarget = student.transform.Find("CameraTarget");
        if (cameraTarget == null)
        {
            cameraTarget = new GameObject("CameraTarget").transform;
            cameraTarget.SetParent(student.transform);
        }

        cameraTarget.localPosition = new Vector3(0f, modelHeight * 0.65f, 0f);
        cameraTarget.localRotation = Quaternion.identity;
        cameraTarget.localScale = Vector3.one;

        string prefabPath = "Assets/Characters/Student/Student.prefab";
        PrefabUtility.SaveAsPrefabAsset(student, prefabPath);
    }

    private static void ConfigureCamera(GameObject cameraObject, Transform target)
    {
        Camera camera = cameraObject.GetComponent<Camera>();
        if (camera == null) camera = cameraObject.AddComponent<Camera>();

        cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 2.8f, -5.5f), Quaternion.identity);
        camera.fieldOfView = 60f;

        StudentCameraFollow follow = cameraObject.GetComponent<StudentCameraFollow>();
        if (follow == null) follow = cameraObject.AddComponent<StudentCameraFollow>();
        SetReference(follow, "target", target);

        SerializedObject serializedFollow = new SerializedObject(follow);
        serializedFollow.FindProperty("offset").vector3Value = new Vector3(0f, 2.8f, -5.5f);
        serializedFollow.FindProperty("positionSmoothTime").floatValue = 0.12f;
        serializedFollow.FindProperty("lookHeight").floatValue = 1.1f;
        serializedFollow.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject FindOrCreateMainCamera()
    {
        GameObject camera = GameObject.Find("Main Camera");
        if (camera != null) return camera;

        camera = new GameObject("Main Camera");
        camera.tag = "MainCamera";
        camera.AddComponent<Camera>();
        return camera;
    }

    private static GameObject GetOrCreateFloor(Transform parent)
    {
        Transform existing = parent.Find("Floor");
        GameObject floor = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(parent);
        floor.transform.SetPositionAndRotation(new Vector3(0f, -0.1f, 0f), Quaternion.identity);
        floor.transform.localScale = new Vector3(12f, 0.2f, 10f);

        BoxCollider collider = floor.GetComponent<BoxCollider>();
        if (collider == null) collider = floor.AddComponent<BoxCollider>();
        collider.isTrigger = false;
        return floor;
    }

    private static Material GetOrCreateFloorMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(FloorMaterialPath);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { name = "FloorMaterial" };
            AssetDatabase.CreateAsset(material, FloorMaterialPath);
        }

        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", new Color(0.32f, 0.38f, 0.45f));
        if (material.HasProperty("_Color")) material.SetColor("_Color", new Color(0.32f, 0.38f, 0.45f));
        EditorUtility.SetDirty(material);
        return material;
    }

    private static AnimatorController CreateAnimatorController(Animator animator)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        }

        EnsureParameter(controller, "Speed", AnimatorControllerParameterType.Float);
        EnsureParameter(controller, "IsGrounded", AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, "Jump", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        AnimatorState idle = GetOrCreateState(stateMachine, "Idle");
        AnimatorState walk = GetOrCreateState(stateMachine, "Walk");
        AnimatorState run = GetOrCreateState(stateMachine, "Run");
        AnimatorState jump = GetOrCreateState(stateMachine, "Jump");

        idle.motion = FindStudentClip("idle") ?? FindEmbeddedModelClip() ?? GetFallbackClip();
        walk.motion = FindStudentClip("walk") ?? FindStudentClip("walking") ?? idle.motion;
        run.motion = FindStudentClip("run") ?? FindStudentClip("jog") ?? walk.motion;
        jump.motion = FindStudentClip("jump") ?? idle.motion;

        stateMachine.defaultState = idle;

        if (stateMachine.anyStateTransitions.Length == 0)
        {
            AnimatorStateTransition jumpTransition = stateMachine.AddAnyStateTransition(jump);
            jumpTransition.hasExitTime = false;
            jumpTransition.duration = 0.1f;
            jumpTransition.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

            AddTransition(idle, walk, AnimatorConditionMode.Greater, 0.1f, "Speed");
            AddTransition(idle, run, AnimatorConditionMode.Greater, 0.75f, "Speed");
            AddTransition(walk, idle, AnimatorConditionMode.Less, 0.1f, "Speed");
            AddTransition(walk, run, AnimatorConditionMode.Greater, 0.75f, "Speed");
            AddTransition(run, idle, AnimatorConditionMode.Less, 0.1f, "Speed");
            AddTransition(run, walk, AnimatorConditionMode.Less, 0.75f, "Speed");

            AddGroundedTransition(jump, idle, AnimatorConditionMode.Less, 0.1f);
            AddGroundedTransition(jump, walk, AnimatorConditionMode.Greater, 0.1f, AnimatorConditionMode.Less, 0.75f);
            AddGroundedTransition(jump, run, AnimatorConditionMode.Greater, 0.75f);
        }

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void EnsureParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        if (!controller.parameters.Any(parameter => parameter.name == name)) controller.AddParameter(name, type);
    }

    private static AnimatorState GetOrCreateState(AnimatorStateMachine stateMachine, string name)
    {
        AnimatorState existing = stateMachine.states.Select(state => state.state).FirstOrDefault(state => state.name == name);
        return existing ?? stateMachine.AddState(name);
    }

    private static void AddTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, string parameter)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = 0.12f;
        transition.AddCondition(mode, threshold, parameter);
    }

    private static void AddGroundedTransition(
        AnimatorState from,
        AnimatorState to,
        AnimatorConditionMode speedMode,
        float speedThreshold,
        AnimatorConditionMode? secondMode = null,
        float secondThreshold = 0f)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = true;
        transition.exitTime = 0.8f;
        transition.duration = 0.15f;
        transition.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
        transition.AddCondition(speedMode, speedThreshold, "Speed");
        if (secondMode.HasValue) transition.AddCondition(secondMode.Value, secondThreshold, "Speed");
    }

    private static AnimationClip FindStudentClip(string keyword)
    {
        string[] paths = AssetDatabase.FindAssets("t:AnimationClip", new[] { AnimationFolder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Distinct()
            .ToArray();

        foreach (string path in paths)
        {
            if (!Path.GetFileNameWithoutExtension(path).ToLowerInvariant().Contains(keyword)) continue;
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip != null && !clip.name.Contains("__preview__")) return clip;
            AnimationClip subClip = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<AnimationClip>()
                .FirstOrDefault(candidate => !candidate.name.Contains("__preview__"));
            if (subClip != null) return subClip;
        }

        return null;
    }

    private static AnimationClip FindEmbeddedModelClip()
    {
        return AssetDatabase.LoadAllAssetsAtPath(ModelPath)
            .OfType<AnimationClip>()
            .FirstOrDefault(clip => !clip.name.Contains("__preview__"));
    }

    private static AnimationClip GetFallbackClip()
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(FallbackClipPath);
        if (clip != null) return clip;

        clip = new AnimationClip { name = "FallbackPose", legacy = false, wrapMode = WrapMode.Loop };
        AssetDatabase.CreateAsset(clip, FallbackClipPath);
        return clip;
    }

    private static Avatar FindValidAvatar(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<Avatar>()
            .FirstOrDefault(avatar => avatar != null && avatar.isValid);
    }

    private static void AlignModelFeetToFloor(Transform student, Transform visual)
    {
        Bounds bounds = GetRendererBounds(student.gameObject);
        visual.localPosition += Vector3.down * bounds.min.y;
    }

    private static Bounds GetRendererBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(root.transform.position, new Vector3(1f, 2f, 1f));

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static GameObject GetOrCreateRoot(string name)
    {
        GameObject existing = GameObject.Find(name);
        if (existing != null) return existing;
        return new GameObject(name);
    }

    private static GameObject GetOrCreateChild(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null) return existing.gameObject;

        GameObject child = new GameObject(name);
        child.transform.SetParent(parent);
        child.transform.localPosition = Vector3.zero;
        child.transform.localRotation = Quaternion.identity;
        child.transform.localScale = Vector3.one;
        return child;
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
