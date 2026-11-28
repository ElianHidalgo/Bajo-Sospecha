#if UNITY_EDITOR
using System.IO;
using System.Linq;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BajoSospecha.EditorTools
{
    /// <summary>
    /// Construye el juego final "Bajo Sospecha" a partir de la escena del avance (SampleScene):
    /// genera los grafos de Visual Scripting, los prefabs (chivo, partículas), la escena de juego,
    /// el menú principal y la configuración de build para WebGL / itch.io.
    /// Se puede ejecutar varias veces: siempre reconstruye desde SampleScene.
    /// </summary>
    public static class BajoSospechaBuilder
    {
        private const string SourceScene = "Assets/Scenes/SampleScene.unity";
        private const string GameScene = "Assets/Scenes/BajoSospecha.unity";
        private const string MenuScene = "Assets/Scenes/MenuPrincipal.unity";
        private const string PrefabFolder = "Assets/VisualScripting/Prefabs";
        private const string MaterialFolder = "Assets/VisualScripting/Materials";
        private const string AudioFolder = "Assets/Audio";

        private const float ExamSeconds = 150f;

        private class Graphs
        {
            public ScriptGraphAsset Game, Teacher, Copy, Spawner, Note, Pause, LoadScene, TogglePanel, Resume, Quit, ClickSound;
        }

        [MenuItem("Bajo Sospecha/1. Construir juego completo", priority = 0)]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolders();
            ConfigureAudioImports();
            Graphs graphs = BuildGraphs();

            GameObject fx = BuildFxPrefab();
            GameObject note = BuildNotePrefab(graphs.Note, fx);

            BuildGameScene(graphs, note);
            BuildMenuScene(graphs);
            ConfigureBuild();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            Debug.Log("<b>Bajo Sospecha</b>: juego construido. Abre MenuPrincipal y presiona Play.");
        }

        [MenuItem("Bajo Sospecha/2. Abrir escena de juego", priority = 20)]
        public static void OpenGame() => EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);

        [MenuItem("Bajo Sospecha/3. Abrir menú principal", priority = 21)]
        public static void OpenMenu() => EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);

        // =====================================================================
        // Grafos
        // =====================================================================
        private static Graphs BuildGraphs()
        {
            Graphs g = new Graphs
            {
                Game = BajoSospechaGraphs.GameManager(),
                Teacher = BajoSospechaGraphs.Teacher(),
                Copy = BajoSospechaGraphs.Copy(),
                Spawner = BajoSospechaGraphs.Spawner(),
                Note = BajoSospechaGraphs.Note(),
                Pause = BajoSospechaGraphs.Pause(),
                LoadScene = BajoSospechaGraphs.ButtonLoadScene(),
                TogglePanel = BajoSospechaGraphs.ButtonTogglePanel(),
                Resume = BajoSospechaGraphs.ButtonResume(),
                Quit = BajoSospechaGraphs.ButtonQuit(),
                ClickSound = BajoSospechaGraphs.ButtonClickSound(),
            };
            AssetDatabase.SaveAssets();
            return g;
        }

        // =====================================================================
        // Prefabs
        // =====================================================================
        private static GameObject BuildFxPrefab()
        {
            GameObject go = new GameObject("FX_Chivo");
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.8f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.3f), new Color(1f, 1f, 1f));
            main.gravityModifier = 0.6f;
            main.playOnAwake = true;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 35) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = GetOrCreateMaterial("FX_Particula", new Color(1f, 0.95f, 0.5f), "Universal Render Pipeline/Particles/Unlit");

            string path = $"{PrefabFolder}/FX_Chivo.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject BuildNotePrefab(ScriptGraphAsset graph, GameObject fx)
        {
            GameObject root = new GameObject("Chivo");
            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(0.9f, 1.2f, 0.9f);
            trigger.center = new Vector3(0f, 0.5f, 0f);
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paper.name = "Papel";
            Object.DestroyImmediate(paper.GetComponent<Collider>());
            paper.transform.SetParent(root.transform, false);
            paper.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            paper.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            paper.transform.localScale = new Vector3(0.38f, 0.03f, 0.48f);
            paper.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("Chivo_Papel", new Color(1f, 0.93f, 0.55f), null, new Color(0.6f, 0.5f, 0.1f));

            GameObject glow = new GameObject("Brillo");
            glow.transform.SetParent(root.transform, false);
            glow.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            Light light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.85f, 0.35f);
            light.range = 1.6f;
            light.intensity = 2f;

            VSGraph.Attach(root, graph);
            VariableDeclarations vars = ObjectVars(root);
            vars.Set("Valor", 12f);
            vars.Set("Fx", fx);
            vars.Set("Sonido", LoadClip("Sfx_Chivo"));

            string path = $"{PrefabFolder}/Chivo.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // =====================================================================
        // Escena de juego
        // =====================================================================
        private static void BuildGameScene(Graphs graphs, GameObject notePrefab)
        {
            if (File.Exists(GameScene)) AssetDatabase.DeleteAsset(GameScene);
            if (!AssetDatabase.CopyAsset(SourceScene, GameScene))
            {
                throw new System.InvalidOperationException("No se pudo copiar SampleScene a BajoSospecha.");
            }

            Scene scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);

            GameObject student = GameObject.Find("Student");
            GameObject canvas = GameObject.Find("Canvas");
            SeatInteraction seat = Object.FindFirstObjectByType<SeatInteraction>();
            if (student == null || canvas == null || seat == null)
            {
                throw new System.InvalidOperationException("Falta Student, Canvas o SeatInteraction en SampleScene. Ejecuta antes 'Tools/Student Prototype/Build Classroom Advance'.");
            }

            student.tag = "Player";
            RemovePrototypeScripts();

            // ---------- UI ----------
            Transform canvasT = canvas.transform;
            Text promptText = canvasT.Find("PromptText").GetComponent<Text>();
            promptText.gameObject.SetActive(true);
            promptText.fontSize = 20;

            Image overlay = CreateImage(canvasT, "OverlayPeligro", new Color(1f, 0f, 0f, 0f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            overlay.rectTransform.anchorMin = Vector2.zero;
            overlay.rectTransform.anchorMax = Vector2.one;
            overlay.rectTransform.offsetMin = Vector2.zero;
            overlay.rectTransform.offsetMax = Vector2.zero;
            overlay.raycastTarget = false;
            overlay.transform.SetAsFirstSibling();

            Text progressText = CreateText(canvasT, "ProgressText", "Examen: 0%", 24, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(300f, 45f));
            Image progressBg = CreateImage(canvasT, "ProgressBar", new Color(0.08f, 0.08f, 0.08f, 0.85f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 265f), new Vector2(280f, 18f));
            Image progressFill = CreateFill(progressBg.transform, new Color(0.2f, 0.85f, 0.35f));
            Image suspicionFill = canvasT.Find("SuspicionBar/Fill").GetComponent<Image>();

            GameObject winPanel = CreatePanel(canvasT, "PanelVictoria", "¡APROBASTE!", new Color(0.05f, 0.25f, 0.1f, 0.95f),
                "Terminaste el examen sin que el profesor te descubriera.", out _);
            GameObject losePanel = CreatePanel(canvasT, "PanelDerrota", "REPROBADO", new Color(0.3f, 0.04f, 0.04f, 0.95f),
                "", out Text loseReason);
            GameObject pausePanel = CreatePanel(canvasT, "PanelPausa", "PAUSA", new Color(0.04f, 0.05f, 0.1f, 0.95f),
                "Esc para continuar", out _);

            EnsureEventSystem();

            // ---------- GameManager + audio ----------
            GameObject manager = new GameObject("GameManager");
            AudioSource alarm = manager.AddComponent<AudioSource>();
            alarm.clip = LoadClip("Sfx_Alarma");
            alarm.loop = true;
            alarm.playOnAwake = true;
            alarm.volume = 0f;
            AudioSource fxAudio = manager.AddComponent<AudioSource>();
            fxAudio.playOnAwake = false;
            VSGraph.Attach(manager, graphs.Game);

            // Botones de los paneles
            AddButton(winPanel.transform, "BtnReintentar", "Reintentar", new Vector2(-110f, -100f), graphs, fxAudio, b => SetupLoadScene(b, graphs, "BajoSospecha"));
            AddButton(winPanel.transform, "BtnMenu", "Menú", new Vector2(110f, -100f), graphs, fxAudio, b => SetupLoadScene(b, graphs, "MenuPrincipal"));
            AddButton(losePanel.transform, "BtnReintentar", "Reintentar", new Vector2(-110f, -100f), graphs, fxAudio, b => SetupLoadScene(b, graphs, "BajoSospecha"));
            AddButton(losePanel.transform, "BtnMenu", "Menú", new Vector2(110f, -100f), graphs, fxAudio, b => SetupLoadScene(b, graphs, "MenuPrincipal"));
            AddButton(pausePanel.transform, "BtnContinuar", "Continuar", new Vector2(-110f, -100f), graphs, fxAudio, b => VSGraph.Attach(b, graphs.Resume));
            AddButton(pausePanel.transform, "BtnMenu", "Menú", new Vector2(110f, -100f), graphs, fxAudio, b => SetupLoadScene(b, graphs, "MenuPrincipal"));
            winPanel.SetActive(false);
            losePanel.SetActive(false);
            pausePanel.SetActive(false);

            VSGraph.Attach(canvas, graphs.Pause);

            // ---------- Profesor ----------
            BuildTeacher(student, graphs.Teacher);

            // ---------- Copiar (en el estudiante) ----------
            VSGraph.Attach(student, graphs.Copy);
            ObjectVars(student).Set("VelocidadCopia", 4f);

            // Exámenes de los compañeros (a quienes se les copia)
            Material paperMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Environment/Materials/ExamPaper.mat");
            foreach (string deskName in new[] { "StudentDesk_01", "StudentDesk_02" })
            {
                GameObject desk = GameObject.Find($"Environment/Classroom/StudentDesks/{deskName}");
                if (desk == null) continue;
                GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
                paper.name = "ExamenCompanero";
                Object.DestroyImmediate(paper.GetComponent<Collider>());
                paper.transform.SetParent(desk.transform, false);
                paper.transform.localPosition = new Vector3(0f, 1.14f, 0f);
                paper.transform.localScale = new Vector3(0.85f, 0.025f, 0.55f);
                if (paperMat != null) paper.GetComponent<Renderer>().sharedMaterial = paperMat;
            }

            // ---------- Spawner de chivos (instanciación) ----------
            GameObject spawner = new GameObject("SpawnerChivos");
            Vector3[] points =
            {
                new Vector3(-1.5f, 0.05f, -2.6f), new Vector3(1.5f, 0.05f, -2.6f),
                new Vector3(-4.6f, 0.05f, -1.2f), new Vector3(4.6f, 0.05f, -1.2f),
                new Vector3(-1.5f, 0.05f, 0.75f), new Vector3(1.5f, 0.05f, 0.75f),
                new Vector3(-4.6f, 0.05f, 2.6f), new Vector3(4.6f, 0.05f, 2.6f),
                new Vector3(-1.6f, 0.05f, 3.0f), new Vector3(1.6f, 0.05f, 3.0f),
            };
            for (int i = 0; i < points.Length; i++)
            {
                GameObject p = new GameObject($"Punto_{i + 1:00}");
                p.transform.SetParent(spawner.transform, false);
                p.transform.position = points[i];
            }
            VSGraph.Attach(spawner, graphs.Spawner);
            VariableDeclarations spawnVars = ObjectVars(spawner);
            spawnVars.Set("Prefab", notePrefab);
            spawnVars.Set("Maximo", 3f);
            spawnVars.Set("Intervalo", 4f);

            // ---------- Variables de escena ----------
            VariableDeclarations sv = Variables.Scene(scene);
            sv.Set("Estado", 0);
            sv.Set("Tiempo", ExamSeconds);
            sv.Set("Sospecha", 0f);
            sv.Set("Progreso", 0f);
            sv.Set("Copiando", false);
            sv.Set("Mirando", false);
            sv.Set("Aviso", false);
            sv.Set("ChivosActivos", 0f);
            sv.Set("Pausado", false);
            sv.Set("Asiento", seat);
            sv.Set("TxtTiempo", canvasT.Find("TimerText").GetComponent<Text>());
            sv.Set("TxtSospecha", canvasT.Find("SuspicionText").GetComponent<Text>());
            sv.Set("BarraSospecha", suspicionFill);
            sv.Set("TxtProgreso", progressText);
            sv.Set("BarraProgreso", progressFill);
            sv.Set("TxtAyuda", promptText);
            sv.Set("Overlay", overlay);
            sv.Set("PanelVictoria", winPanel);
            sv.Set("PanelDerrota", losePanel);
            sv.Set("TxtDerrota", loseReason);
            sv.Set("PanelPausa", pausePanel);
            sv.Set("AudioFx", fxAudio);
            sv.Set("AudioAlarma", alarm);
            sv.Set("SndVictoria", LoadClip("Sfx_Victoria"));
            sv.Set("SndDerrota", LoadClip("Sfx_Derrota"));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void BuildTeacher(GameObject student, ScriptGraphAsset graph)
        {
            Animator studentAnimator = student.GetComponentsInChildren<Animator>(true).FirstOrDefault();
            if (studentAnimator == null) throw new System.InvalidOperationException("El estudiante no tiene Animator.");

            float footOffset = studentAnimator.transform.localPosition.y;
            GameObject teacher = Object.Instantiate(studentAnimator.gameObject);
            teacher.name = "Profesor";
            teacher.transform.SetParent(null);
            teacher.transform.localScale = studentAnimator.transform.lossyScale * 1.12f;
            Vector3 a = new Vector3(-2.4f, footOffset, 4.25f);
            Vector3 b = new Vector3(2.4f, footOffset, 4.25f);
            teacher.transform.SetPositionAndRotation(a, Quaternion.identity);

            Animator animator = teacher.GetComponent<Animator>();
            animator.applyRootMotion = false;

            // Ropa más oscura para diferenciarlo del alumno.
            foreach (Renderer r in teacher.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    mats[i] = GetTintedCopy(mats[i], new Color(0.55f, 0.6f, 0.85f));
                }
                r.sharedMaterials = mats;
            }

            CapsuleCollider body = teacher.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0f, 0.9f / teacher.transform.localScale.y, 0f);
            body.height = 1.8f / teacher.transform.localScale.y;
            body.radius = 0.3f / teacher.transform.localScale.x;

            Bounds bounds = new Bounds(teacher.transform.position, Vector3.zero);
            foreach (Renderer r in teacher.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);

            GameObject indicator = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            indicator.name = "Indicador";
            Object.DestroyImmediate(indicator.GetComponent<Collider>());
            indicator.transform.SetParent(teacher.transform, true);
            indicator.transform.position = new Vector3(a.x, bounds.max.y + 0.35f, a.z);
            indicator.transform.localScale = Vector3.one * (0.22f / teacher.transform.localScale.x);
            indicator.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("Profesor_Indicador", new Color(0.2f, 0.9f, 0.3f));

            GameObject focus = new GameObject("Foco");
            focus.transform.SetParent(teacher.transform, false);
            focus.transform.position = new Vector3(a.x, bounds.max.y + 0.2f, a.z);
            focus.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
            Light spot = focus.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.25f, 0.2f);
            spot.range = 14f;
            spot.spotAngle = 75f;
            spot.intensity = 12f;
            spot.enabled = false;

            AudioSource voice = teacher.AddComponent<AudioSource>();
            voice.clip = LoadClip("Sfx_Giro");
            voice.playOnAwake = false;

            VSGraph.Attach(teacher, graph);
            VariableDeclarations vars = ObjectVars(teacher);
            vars.Set("PuntoA", a);
            vars.Set("PuntoB", b);
            vars.Set("Avance", 0f);
            vars.Set("Semilla", 37.3f);
            vars.Set("MirandoAntes", false);
            vars.Set("Indicador", indicator.GetComponent<Renderer>());
            vars.Set("Foco", spot);
            vars.Set("Voz", voice);
        }

        private static void RemovePrototypeScripts()
        {
            // La lógica del examen, la sospecha y el HUD ahora viven en grafos de Visual Scripting.
            foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mb is ExamTimer || mb is SuspicionSystem || mb is ExamInteraction || mb is PrototypeHUD)
                {
                    Object.DestroyImmediate(mb);
                }
            }
        }

        // =====================================================================
        // Menú principal
        // =====================================================================
        private static void BuildMenuScene(Graphs graphs)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cam.tag = "MainCamera";
            Camera camera = cam.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.06f, 0.08f, 0.14f);

            GameObject audioGo = new GameObject("AudioUI");
            AudioSource ui = audioGo.AddComponent<AudioSource>();
            ui.playOnAwake = false;

            GameObject canvas = CreateCanvas();
            Transform c = canvas.transform;

            CreateImage(c, "Pizarra", new Color(0.05f, 0.2f, 0.13f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(760f, 220f));
            CreateText(c, "Titulo", "BAJO SOSPECHA", 72, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(760f, 100f)).fontStyle = FontStyle.Bold;
            CreateText(c, "Subtitulo", "Copia en el examen... sin que el profesor te vea.", 24, new Color(0.85f, 0.95f, 0.85f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 95f), new Vector2(760f, 40f));

            GameObject howTo = CreatePanel(c, "PanelComoJugar", "CÓMO JUGAR", new Color(0.04f, 0.05f, 0.1f, 0.97f),
                "WASD moverte · Shift correr · Espacio saltar\n" +
                "E sentarte / levantarte en tu pupitre (empieza el examen)\n" +
                "Mantén Q o R para mirar al compañero + C para COPIAR\n" +
                "Levántate a recoger los chivos que aparecen en el aula\n" +
                "Si el profesor te ve copiando o fuera del asiento, sube la SOSPECHA\n" +
                "Indicador: verde = de espaldas · amarillo = cuidado · rojo = te mira\n" +
                "Completa el 100% del examen antes de que acabe el tiempo · Esc pausa", out Text howToBody);
            howToBody.fontSize = 18;
            GameObject credits = CreatePanel(c, "PanelCreditos", "CRÉDITOS", new Color(0.04f, 0.05f, 0.1f, 0.97f),
                "Videojuegos · Grupo 4\n" +
                "Victor Elian Hidalgo Escalante\nSamuel Francisco Cobo Paredes\n[Completar integrantes]\n\n" +
                "Hecho en Unity 6 con Visual Scripting\n" +
                "Personaje y animaciones: Mixamo · Sonidos: generados por el equipo", out Text creditsBody);
            creditsBody.fontSize = 18;

            AddButton(howTo.transform, "BtnCerrar", "Cerrar", new Vector2(0f, -125f), graphs, ui, b => SetupToggle(b, graphs, howTo));
            AddButton(credits.transform, "BtnCerrar", "Cerrar", new Vector2(0f, -125f), graphs, ui, b => SetupToggle(b, graphs, credits));

            AddButton(c, "BtnJugar", "Jugar", new Vector2(0f, -10f), graphs, ui, b => SetupLoadScene(b, graphs, "BajoSospecha"));
            AddButton(c, "BtnComoJugar", "Cómo jugar", new Vector2(0f, -75f), graphs, ui, b => SetupToggle(b, graphs, howTo));
            AddButton(c, "BtnCreditos", "Créditos", new Vector2(0f, -140f), graphs, ui, b => SetupToggle(b, graphs, credits));
            AddButton(c, "BtnSalir", "Salir", new Vector2(0f, -205f), graphs, ui, b => VSGraph.Attach(b, graphs.Quit));

            howTo.transform.SetAsLastSibling();
            credits.transform.SetAsLastSibling();
            howTo.SetActive(false);
            credits.SetActive(false);

            EnsureEventSystem();
            EditorSceneManager.SaveScene(scene, MenuScene);
        }

        // =====================================================================
        // Build / itch.io
        // =====================================================================
        private static void ConfigureBuild()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScene, true),
                new EditorBuildSettingsScene(GameScene, true),
            };
            PlayerSettings.productName = "Bajo Sospecha";
            PlayerSettings.companyName = "Grupo 4";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
        }

        // =====================================================================
        // Helpers
        // =====================================================================
        private static void EnsureFolders()
        {
            foreach (string folder in new[] { BajoSospechaGraphs.Folder, PrefabFolder, MaterialFolder, AudioFolder })
            {
                Directory.CreateDirectory(folder);
            }
            AssetDatabase.Refresh();
        }

        private static void ConfigureAudioImports()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder }))
            {
                AudioImporter importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as AudioImporter;
                if (importer == null) continue;
                importer.forceToMono = true;
                importer.SaveAndReimport();
            }
        }

        private static AudioClip LoadClip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/{name}.wav");

        private static VariableDeclarations ObjectVars(GameObject go)
        {
            if (go.GetComponent<Variables>() == null) go.AddComponent<Variables>();
            return Variables.Object(go);
        }

        private static void SetupLoadScene(GameObject button, Graphs graphs, string sceneName)
        {
            VSGraph.Attach(button, graphs.LoadScene);
            ObjectVars(button).Set("Escena", sceneName);
        }

        private static void SetupToggle(GameObject button, Graphs graphs, GameObject panel)
        {
            VSGraph.Attach(button, graphs.TogglePanel);
            ObjectVars(button).Set("Panel", panel);
        }

        private static GameObject AddButton(Transform parent, string name, string label, Vector2 position, Graphs graphs, AudioSource clickSource, System.Action<GameObject> setup)
        {
            Image bg = CreateImage(parent, name, new Color(0.95f, 0.78f, 0.25f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(200f, 50f));
            Button button = bg.gameObject.GetComponent<Button>();
            if (button == null) button = bg.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.92f, 0.6f);
            colors.pressedColor = new Color(0.8f, 0.6f, 0.15f);
            button.colors = colors;
            CreateText(bg.transform, "Texto", label, 22, new Color(0.1f, 0.08f, 0.05f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 50f)).fontStyle = FontStyle.Bold;

            setup(bg.gameObject);

            // Segundo ScriptMachine: sonido de click (juiciness de UI).
            ScriptMachine sound = bg.gameObject.AddComponent<ScriptMachine>();
            sound.nest.source = GraphSource.Macro;
            sound.nest.macro = graphs.ClickSound;
            VariableDeclarations vars = ObjectVars(bg.gameObject);
            vars.Set("Fuente", clickSource);
            vars.Set("Clip", LoadClip("Sfx_Click"));
            return bg.gameObject;
        }

        private static GameObject CreatePanel(Transform parent, string name, string title, Color color, string body, out Text bodyText)
        {
            Image panel = CreateImage(parent, name, color, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 340f));
            CreateText(panel.transform, "Titulo", title, 44, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(600f, 70f)).fontStyle = FontStyle.Bold;
            bodyText = CreateText(panel.transform, "Mensaje", body, 22, new Color(0.9f, 0.9f, 0.9f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 15f), new Vector2(600f, 160f));
            return panel.gameObject;
        }

        private static GameObject CreateCanvas()
        {
            GameObject canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.layer = LayerMask.NameToLayer("UI");
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private static Text CreateText(Transform parent, string name, string text, int size, Color color, TextAnchor alignment, Vector2 anchor, Vector2 position, Vector2 sizeDelta)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = alignment;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform rect = t.rectTransform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = sizeDelta;
            return t;
        }

        private static Image CreateImage(Transform parent, string name, Color color, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            image.color = color;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return image;
        }

        private static Image CreateFill(Transform bar, Color color)
        {
            Image fill = CreateImage(bar, "Fill", color, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 0f;
            fill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            return fill;
        }

        private static Material GetOrCreateMaterial(string name, Color color, string shaderName = null, Color? emission = null)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(shaderName ?? "Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (emission.HasValue && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material GetTintedCopy(Material source, Color tint)
        {
            string path = $"{MaterialFolder}/Profesor_{source.name}.mat";
            Material copy = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (copy == null)
            {
                copy = new Material(source);
                AssetDatabase.CreateAsset(copy, path);
            }
            else
            {
                copy.CopyPropertiesFromMaterial(source);
            }
            if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", tint);
            if (copy.HasProperty("_Color")) copy.SetColor("_Color", tint);
            EditorUtility.SetDirty(copy);
            return copy;
        }
    }
}
#endif
