#if UNITY_EDITOR
using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static BajoSospecha.EditorTools.VSGraph;

namespace BajoSospecha.EditorTools
{
    /// <summary>
    /// Define los grafos de Visual Scripting del juego. Cada método genera un ScriptGraphAsset
    /// en Assets/VisualScripting/Graphs que luego se puede abrir y editar en el Graph Editor.
    ///
    /// Variables de ESCENA compartidas (las declara el constructor de la escena):
    ///   Estado (int)        0 = esperando, 1 = jugando, 2 = victoria, 3 = derrota
    ///   Tiempo (float)      segundos restantes del examen
    ///   Sospecha (float)    0..100
    ///   Progreso (float)    0..100 (examen completado)
    ///   Copiando (bool)     el jugador está copiando este frame
    ///   Mirando (bool)      el profesor está mirando a la clase
    ///   Aviso (bool)        el profesor está a punto de girarse
    ///   ChivosActivos (int) chivos instanciados en el aula
    ///   Pausado (bool)
    ///   Asiento (SeatInteraction) y referencias de UI / audio.
    /// </summary>
    public static class BajoSospechaGraphs
    {
        public const string Folder = "Assets/VisualScripting/Graphs";

        private static readonly Type F = typeof(float);
        private static readonly Type Obj = typeof(object);
        private static readonly Type Str = typeof(string);
        private static readonly Type V3 = typeof(Vector3);
        private static readonly Type Q = typeof(Quaternion);
        private static readonly Type UObj = typeof(UnityEngine.Object);

        // ================================================================
        // GM_Juego: reglas del examen, tiempo, sospecha, victoria/derrota, HUD.
        // ================================================================
        public static ScriptGraphAsset GameManager()
        {
            VSGraph g = new VSGraph();

            var update = g.OnUpdate();
            var seq = g.Seq(5);
            Link(update.trigger, seq.enter);

            // --- 0. Empezar el examen al sentarse por primera vez ---
            g.Row();
            ValueOutput sentado = g.GetM(typeof(SeatInteraction), nameof(SeatInteraction.IsSitting), g.Get("Asiento"));
            var siEmpezar = g.If(g.And(g.Eq(g.Get("Estado"), 0f), sentado));
            Link(seq.multiOutputs[0], siEmpezar.enter);
            var setJugando = g.Set("Estado", 1);
            Link(siEmpezar.ifTrue, setJugando.assign);

            // --- 1. Mientras se juega ---
            g.Row();
            var siJugando = g.If(g.Eq(g.Get("Estado"), 1f));
            Link(seq.multiOutputs[1], siJugando.enter);
            var seqJuego = g.Seq(4);
            Link(siJugando.ifTrue, seqJuego.enter);

            // 1a. Tiempo = max(0, Tiempo - dt)
            g.Row();
            var setTiempo = g.Set("Tiempo", g.Max(0f, g.Sub(g.Get("Tiempo"), g.DeltaTime())));
            Link(seqJuego.multiOutputs[0], setTiempo.assign);

            // 1b. Sospecha sube si el profe mira y copias o estás fuera del asiento; baja lentamente si no.
            g.Row();
            ValueOutput sentado2 = g.GetM(typeof(SeatInteraction), nameof(SeatInteraction.IsSitting), g.Get("Asiento"));
            ValueOutput sospechoso = g.And(g.Get("Mirando"), g.Or(g.Get("Copiando"), g.Not(sentado2)));
            ValueOutput ritmo = g.Select(sospechoso, 35f, -3f);
            var setSospecha = g.Set("Sospecha", g.Clamp(g.Sum(g.Get("Sospecha"), g.Mul(ritmo, g.DeltaTime())), 0f, 100f));
            Link(seqJuego.multiOutputs[1], setSospecha.assign);

            // 1c. Victoria: Progreso >= 100
            g.Row();
            var siGana = g.If(g.Ge(g.Get("Progreso"), 100f));
            Link(seqJuego.multiOutputs[2], siGana.enter);
            var setGana = g.Set("Estado", 2);
            Link(siGana.ifTrue, setGana.assign);
            var panelV = g.Invoke(typeof(GameObject), nameof(GameObject.SetActive), new[] { typeof(bool) }, g.Get("PanelVictoria"), true);
            Link(setGana.assigned, panelV.enter);
            var sonidoV = g.Invoke(typeof(AudioSource), nameof(AudioSource.PlayOneShot), new[] { typeof(AudioClip) }, g.Get("AudioFx"), g.Get("SndVictoria"));
            Link(panelV.exit, sonidoV.enter);
            var pausaV = g.SetM(typeof(Time), nameof(Time.timeScale), 0f);
            Link(sonidoV.exit, pausaV.assign);

            // 1d. Derrota: Sospecha >= 100 o Tiempo <= 0
            g.Row();
            ValueOutput descubierto = g.Ge(g.Get("Sospecha"), 100f);
            var siPierde = g.If(g.Or(descubierto, g.Le(g.Get("Tiempo"), 0f)));
            Link(seqJuego.multiOutputs[3], siPierde.enter);
            var setPierde = g.Set("Estado", 3);
            Link(siPierde.ifTrue, setPierde.assign);
            ValueOutput motivo = g.Select(g.Ge(g.Get("Sospecha"), 100f), "¡El profesor te descubrió copiando!", "Se acabó el tiempo del examen.");
            var txtMotivo = g.SetM(typeof(Text), nameof(Text.text), motivo, g.Get("TxtDerrota"));
            Link(setPierde.assigned, txtMotivo.assign);
            var panelD = g.Invoke(typeof(GameObject), nameof(GameObject.SetActive), new[] { typeof(bool) }, g.Get("PanelDerrota"), true);
            Link(txtMotivo.assigned, panelD.enter);
            var sonidoD = g.Invoke(typeof(AudioSource), nameof(AudioSource.PlayOneShot), new[] { typeof(AudioClip) }, g.Get("AudioFx"), g.Get("SndDerrota"));
            Link(panelD.exit, sonidoD.enter);
            var pausaD = g.SetM(typeof(Time), nameof(Time.timeScale), 0f);
            Link(sonidoD.exit, pausaD.assign);

            // --- 2. HUD: textos y barras ---
            g.Row();
            ValueOutput t = g.Get("Tiempo");
            ValueOutput minutos = g.Call(typeof(Mathf), nameof(Mathf.Floor), new[] { F }, null, g.Div(t, 60f));
            ValueOutput segundos = g.Call(typeof(Mathf), nameof(Mathf.Floor), new[] { F }, null, g.Mod(t, 60f));
            ValueOutput txtT = g.Call(Str, nameof(string.Format), new[] { Str, Obj, Obj }, null, "Tiempo: {0:00}:{1:00}", minutos, segundos);
            var hudTiempo = g.SetM(typeof(Text), nameof(Text.text), txtT, g.Get("TxtTiempo"));
            Link(seq.multiOutputs[2], hudTiempo.assign);

            g.Row();
            var hudSosT = g.SetM(typeof(Text), nameof(Text.text),
                g.Call(Str, nameof(string.Format), new[] { Str, Obj }, null, "Sospecha: {0:0}%", g.Get("Sospecha")), g.Get("TxtSospecha"));
            Link(hudTiempo.assigned, hudSosT.assign);
            var hudSosB = g.SetM(typeof(Image), nameof(Image.fillAmount), g.Div(g.Get("Sospecha"), 100f), g.Get("BarraSospecha"));
            Link(hudSosT.assigned, hudSosB.assign);

            g.Row();
            var hudProT = g.SetM(typeof(Text), nameof(Text.text),
                g.Call(Str, nameof(string.Format), new[] { Str, Obj }, null, "Examen: {0:0}%", g.Get("Progreso")), g.Get("TxtProgreso"));
            Link(hudSosB.assigned, hudProT.assign);
            var hudProB = g.SetM(typeof(Image), nameof(Image.fillAmount), g.Div(g.Get("Progreso"), 100f), g.Get("BarraProgreso"));
            Link(hudProT.assigned, hudProB.assign);

            // --- 3. Texto de ayuda contextual ---
            g.Row();
            ValueOutput sentado3 = g.GetM(typeof(SeatInteraction), nameof(SeatInteraction.IsSitting), g.Get("Asiento"));
            ValueOutput ayudaJuego = g.Select(sentado3,
                "Mantén Q o R (mirar al compañero) + C para COPIAR   |   E: levantarte",
                "¡Recoge los chivos (papelitos) y vuelve a tu pupitre!   |   E: sentarte");
            ValueOutput ayuda = g.Select(g.Eq(g.Get("Estado"), 0f), "Ve a tu pupitre (el del examen) y presiona E para sentarte", ayudaJuego);
            var hudAyuda = g.SetM(typeof(Text), nameof(Text.text), ayuda, g.Get("TxtAyuda"));
            Link(seq.multiOutputs[3], hudAyuda.assign);

            // --- 4. Feedback (juiciness): pantalla roja palpitante + alarma cuando te están viendo ---
            g.Row();
            ValueOutput sentado4 = g.GetM(typeof(SeatInteraction), nameof(SeatInteraction.IsSitting), g.Get("Asiento"));
            ValueOutput enPeligro = g.And(g.Eq(g.Get("Estado"), 1f),
                g.And(g.Get("Mirando"), g.Or(g.Get("Copiando"), g.Not(sentado4))));
            ValueOutput pulso = g.Call(typeof(Mathf), nameof(Mathf.Abs), new[] { F }, null,
                g.Call(typeof(Mathf), nameof(Mathf.Sin), new[] { F }, null, g.Mul(g.TimeNow(), 10f)));
            ValueOutput intensidad = g.Select(enPeligro, pulso, 0f);
            ValueOutput color = g.Call(typeof(Color), nameof(Color.Lerp), new[] { typeof(Color), typeof(Color), F }, null,
                new Color(1f, 0f, 0f, 0f), new Color(1f, 0f, 0f, 0.35f), intensidad);
            var overlay = g.SetM(typeof(Graphic), nameof(Graphic.color), color, g.Get("Overlay"));
            Link(seq.multiOutputs[4], overlay.assign);
            var volumen = g.SetM(typeof(AudioSource), nameof(AudioSource.volume), g.Select(enPeligro, 0.5f, 0f), g.Get("AudioAlarma"));
            Link(overlay.assigned, volumen.assign);

            return g.Save($"{Folder}/GM_Juego.asset", "GM_Juego");
        }

        // ================================================================
        // Profesor: patrulla frente a la pizarra y, de forma impredecible, se gira a mirar a la clase.
        // Variables de OBJETO: PuntoA, PuntoB (Vector3), Avance (float), Semilla (float),
        //                      MirandoAntes (bool), Indicador (Renderer), Foco (Light), Voz (AudioSource)
        // ================================================================
        public static ScriptGraphAsset Teacher()
        {
            VSGraph g = new VSGraph();
            const VariableKind O = VariableKind.Object;

            var update = g.OnUpdate();
            var seq = g.Seq(5);
            Link(update.trigger, seq.enter);

            // 0. Ruido Perlin decide cuándo mira (impredecible pero suave).
            g.Row();
            ValueOutput ruido = g.Call(typeof(Mathf), nameof(Mathf.PerlinNoise), new[] { F, F }, null,
                g.Mul(g.TimeNow(), 0.25f), g.Get("Semilla", O));
            ValueOutput jugando = g.Eq(g.Get("Estado"), 1f);
            var setMirando = g.Set("Mirando", g.And(jugando, g.Gt(ruido, 0.58f)));
            Link(seq.multiOutputs[0], setMirando.assign);
            var setAviso = g.Set("Aviso", g.And(jugando, g.Gt(ruido, 0.47f)));
            Link(setMirando.assigned, setAviso.assign);

            // 1. Avanza solo cuando NO está mirando; posición = Lerp(A, B, PingPong(Avance)).
            g.Row();
            ValueOutput paso = g.Select(g.Get("Mirando"), 0f, g.Mul(g.DeltaTime(), 0.12f));
            var setAvance = g.Set("Avance", g.Sum(g.Get("Avance", O), paso), O);
            Link(seq.multiOutputs[1], setAvance.assign);
            ValueOutput pingPong = g.Call(typeof(Mathf), nameof(Mathf.PingPong), new[] { F, F }, null, g.Get("Avance", O), 1f);
            ValueOutput pos = g.Call(typeof(Vector3), nameof(Vector3.Lerp), new[] { V3, V3, F }, null, g.Get("PuntoA", O), g.Get("PuntoB", O), pingPong);
            var setPos = g.SetM(typeof(Transform), nameof(Transform.position), pos);
            Link(setAvance.assigned, setPos.assign);

            // 2. Rotación suave: de espaldas (pizarra, 0°) o mirando a la clase (180°).
            g.Row();
            ValueOutput objetivo = g.Call(Q, nameof(Quaternion.Euler), new[] { F, F, F }, null, 0f, g.Select(g.Get("Mirando"), 180f, 0f), 0f);
            ValueOutput rot = g.Call(Q, nameof(Quaternion.Slerp), new[] { Q, Q, F }, null,
                g.GetM(typeof(Transform), nameof(Transform.rotation)), objetivo, g.Mul(g.DeltaTime(), 8f));
            var setRot = g.SetM(typeof(Transform), nameof(Transform.rotation), rot);
            Link(seq.multiOutputs[2], setRot.assign);

            // 3. Animación (Idle/Walk) e indicador de color sobre la cabeza + foco rojo.
            g.Row();
            var anim = g.Invoke(typeof(Animator), nameof(Animator.SetFloat), new[] { Str, F }, null, "Speed", g.Select(g.Get("Mirando"), 0f, 0.5f));
            Link(seq.multiOutputs[3], anim.enter);
            var suelo = g.Invoke(typeof(Animator), nameof(Animator.SetBool), new[] { Str, typeof(bool) }, null, "IsGrounded", true);
            Link(anim.exit, suelo.enter);
            ValueOutput colorInd = g.Select(g.Get("Mirando"), new Color(1f, 0.15f, 0.1f),
                g.Select(g.Get("Aviso"), new Color(1f, 0.85f, 0.1f), new Color(0.2f, 0.9f, 0.3f)));
            ValueOutput material = g.GetM(typeof(Renderer), nameof(Renderer.material), g.Get("Indicador", O));
            var setColor = g.SetM(typeof(Material), nameof(Material.color), colorInd, material);
            Link(suelo.exit, setColor.assign);
            var foco = g.SetM(typeof(Behaviour), nameof(Behaviour.enabled), g.Get("Mirando"), g.Get("Foco", O));
            Link(setColor.assigned, foco.assign);

            // 4. Sonido al girarse (solo en el frame en que cambia de estado).
            g.Row();
            var siCambia = g.If(g.Neq(g.Get("Mirando"), g.Get("MirandoAntes", O), false));
            Link(seq.multiOutputs[4], siCambia.enter);
            var guardar = g.Set("MirandoAntes", g.Get("Mirando"), O);
            Link(siCambia.ifTrue, guardar.assign);
            var siGira = g.If(g.Get("Mirando"));
            Link(guardar.assigned, siGira.enter);
            var voz = g.Invoke(typeof(AudioSource), nameof(AudioSource.Play), Type.EmptyTypes, g.Get("Voz", O));
            Link(siGira.ifTrue, voz.enter);

            return g.Save($"{Folder}/Profesor.asset", "Profesor");
        }

        // ================================================================
        // Copiar (en el Estudiante): sentado + Q/R + C mantiene "Copiando" y avanza el examen.
        // ================================================================
        public static ScriptGraphAsset Copy()
        {
            VSGraph g = new VSGraph();
            Type[] key = { typeof(KeyCode) };

            var update = g.OnUpdate();

            g.Row();
            ValueOutput sentado = g.GetM(typeof(SeatInteraction), nameof(SeatInteraction.IsSitting), g.Get("Asiento"));
            ValueOutput mirarLado = g.Or(
                g.Call(typeof(Input), nameof(Input.GetKey), key, null, KeyCode.Q),
                g.Call(typeof(Input), nameof(Input.GetKey), key, null, KeyCode.R));
            ValueOutput teclaC = g.Call(typeof(Input), nameof(Input.GetKey), key, null, KeyCode.C);
            ValueOutput copiando = g.And(g.And(g.Eq(g.Get("Estado"), 1f), sentado), g.And(mirarLado, teclaC));
            var setCopiando = g.Set("Copiando", copiando);
            Link(update.trigger, setCopiando.assign);

            g.Row();
            var siCopia = g.If(g.Get("Copiando"));
            Link(setCopiando.assigned, siCopia.enter);
            var setProgreso = g.Set("Progreso", g.Min(100f, g.Sum(g.Get("Progreso"), g.Mul(g.Get("VelocidadCopia", VariableKind.Object), g.DeltaTime()))));
            Link(siCopia.ifTrue, setProgreso.assign);

            return g.Save($"{Folder}/Copiar.asset", "Copiar");
        }

        // ================================================================
        // SpawnerChivos: instancia chivos en puntos aleatorios (hijos del spawner).
        // Variables de OBJETO: Prefab (GameObject), Maximo (int), Intervalo (float)
        // ================================================================
        public static ScriptGraphAsset Spawner()
        {
            VSGraph g = new VSGraph();
            const VariableKind O = VariableKind.Object;

            var update = g.OnUpdate();
            ValueOutput puede = g.And(g.Eq(g.Get("Estado"), 1f), g.Lt(g.Get("ChivosActivos"), g.Get("Maximo", O)));
            var si = g.If(puede);
            Link(update.trigger, si.enter);
            Cooldown espera = g.Add(new Cooldown());
            In(espera.duration, g.Get("Intervalo", O));
            Link(si.ifTrue, espera.enter);

            g.Row();
            ValueOutput hijos = g.GetM(typeof(Transform), nameof(Transform.childCount));
            ValueOutput indice = g.Call(typeof(UnityEngine.Random), nameof(UnityEngine.Random.Range), new[] { typeof(int), typeof(int) }, null, 0, hijos);
            ValueOutput punto = g.Call(typeof(Transform), nameof(Transform.GetChild), new[] { typeof(int) }, null, indice);
            ValueOutput posicion = g.GetM(typeof(Transform), nameof(Transform.position), punto);
            ValueOutput identidad = g.GetM(Q, nameof(Quaternion.identity));
            var crear = g.Invoke(UObj, nameof(UnityEngine.Object.Instantiate), new[] { UObj, V3, Q }, null, g.Get("Prefab", O), posicion, identidad);
            Link(espera.exitReady, crear.enter);

            g.Row();
            var contar = g.Set("ChivosActivos", g.Sum(g.Get("ChivosActivos"), 1f));
            Link(crear.exit, contar.assign);

            return g.Save($"{Folder}/SpawnerChivos.asset", "SpawnerChivos");
        }

        // ================================================================
        // Chivo (prefab): gira y al tocarlo el jugador suma progreso, partículas, sonido y se destruye.
        // Variables de OBJETO: Valor (float), Fx (GameObject), Sonido (AudioClip)
        // ================================================================
        public static ScriptGraphAsset Note()
        {
            VSGraph g = new VSGraph();
            const VariableKind O = VariableKind.Object;

            var update = g.OnUpdate();
            var girar = g.Invoke(typeof(Transform), nameof(Transform.Rotate), new[] { F, F, F }, null, 0f, g.Mul(g.DeltaTime(), 140f), 0f);
            Link(update.trigger, girar.enter);

            g.Row();
            OnTriggerEnter toque = g.Add(new OnTriggerEnter());
            ValueOutput esJugador = g.Call(typeof(Component), nameof(Component.CompareTag), new[] { Str }, toque.collider, "Player");
            var si = g.If(esJugador);
            Link(toque.trigger, si.enter);
            var sumar = g.Set("Progreso", g.Min(100f, g.Sum(g.Get("Progreso"), g.Get("Valor", O))));
            Link(si.ifTrue, sumar.assign);
            var restar = g.Set("ChivosActivos", g.Sub(g.Get("ChivosActivos"), 1f));
            Link(sumar.assigned, restar.assign);

            g.Row();
            ValueOutput aqui = g.GetM(typeof(Transform), nameof(Transform.position));
            var fx = g.Invoke(UObj, nameof(UnityEngine.Object.Instantiate), new[] { UObj, V3, Q }, null,
                g.Get("Fx", O), aqui, g.GetM(Q, nameof(Quaternion.identity)));
            Link(restar.assigned, fx.enter);
            var sonido = g.Invoke(typeof(AudioSource), nameof(AudioSource.PlayClipAtPoint), new[] { typeof(AudioClip), V3 }, null, g.Get("Sonido", O), aqui);
            Link(fx.exit, sonido.enter);
            var destruir = g.Invoke(UObj, nameof(UnityEngine.Object.Destroy), new[] { UObj }, null, g.Self());
            Link(sonido.exit, destruir.enter);

            return g.Save($"{Folder}/Chivo.asset", "Chivo");
        }

        // ================================================================
        // Pausa (en el Canvas): Esc alterna el panel de pausa y el timeScale.
        // ================================================================
        public static ScriptGraphAsset Pause()
        {
            VSGraph g = new VSGraph();

            OnKeyboardInput esc = g.Add(new OnKeyboardInput());
            SetDefault(esc.key, KeyCode.Escape);
            SetDefault(esc.action, PressState.Down);
            var si = g.If(g.Eq(g.Get("Estado"), 1f));
            Link(esc.trigger, si.enter);

            g.Row();
            var alternar = g.Set("Pausado", g.Not(g.Get("Pausado")));
            Link(si.ifTrue, alternar.assign);
            var panel = g.Invoke(typeof(GameObject), nameof(GameObject.SetActive), new[] { typeof(bool) }, g.Get("PanelPausa"), g.Get("Pausado"));
            Link(alternar.assigned, panel.enter);
            var escala = g.SetM(typeof(Time), nameof(Time.timeScale), g.Select(g.Get("Pausado"), 0f, 1f));
            Link(panel.exit, escala.assign);

            return g.Save($"{Folder}/Pausa.asset", "Pausa");
        }

        // ================================================================
        // Botones reutilizables (un mismo grafo en varios botones, configurado con variables de objeto).
        // ================================================================

        /// <summary>Variable de objeto: Escena (string).</summary>
        public static ScriptGraphAsset ButtonLoadScene()
        {
            VSGraph g = new VSGraph();
            OnButtonClick click = g.Add(new OnButtonClick());
            var escala = g.SetM(typeof(Time), nameof(Time.timeScale), 1f);
            Link(click.trigger, escala.assign);
            var cargar = g.Invoke(typeof(SceneManager), nameof(SceneManager.LoadScene), new[] { Str }, null, g.Get("Escena", VariableKind.Object));
            Link(escala.assigned, cargar.enter);
            return g.Save($"{Folder}/Boton_CargarEscena.asset", "Boton_CargarEscena");
        }

        /// <summary>Variable de objeto: Panel (GameObject). Muestra/oculta el panel.</summary>
        public static ScriptGraphAsset ButtonTogglePanel()
        {
            VSGraph g = new VSGraph();
            OnButtonClick click = g.Add(new OnButtonClick());
            ValueOutput panel = g.Get("Panel", VariableKind.Object);
            ValueOutput activo = g.GetM(typeof(GameObject), nameof(GameObject.activeSelf), panel);
            var alternar = g.Invoke(typeof(GameObject), nameof(GameObject.SetActive), new[] { typeof(bool) }, panel, g.Not(activo));
            Link(click.trigger, alternar.enter);
            return g.Save($"{Folder}/Boton_AlternarPanel.asset", "Boton_AlternarPanel");
        }

        /// <summary>Reanuda desde el menú de pausa.</summary>
        public static ScriptGraphAsset ButtonResume()
        {
            VSGraph g = new VSGraph();
            OnButtonClick click = g.Add(new OnButtonClick());
            var pausado = g.Set("Pausado", false);
            Link(click.trigger, pausado.assign);
            var panel = g.Invoke(typeof(GameObject), nameof(GameObject.SetActive), new[] { typeof(bool) }, g.Get("PanelPausa"), false);
            Link(pausado.assigned, panel.enter);
            var escala = g.SetM(typeof(Time), nameof(Time.timeScale), 1f);
            Link(panel.exit, escala.assign);
            return g.Save($"{Folder}/Boton_Continuar.asset", "Boton_Continuar");
        }

        public static ScriptGraphAsset ButtonQuit()
        {
            VSGraph g = new VSGraph();
            OnButtonClick click = g.Add(new OnButtonClick());
            var salir = g.Invoke(typeof(Application), nameof(Application.Quit), Type.EmptyTypes);
            Link(click.trigger, salir.enter);
            return g.Save($"{Folder}/Boton_Salir.asset", "Boton_Salir");
        }

        /// <summary>Juiciness de UI: sonido de click en cualquier botón. Variables de objeto: Fuente, Clip.</summary>
        public static ScriptGraphAsset ButtonClickSound()
        {
            VSGraph g = new VSGraph();
            OnButtonClick click = g.Add(new OnButtonClick());
            var sonar = g.Invoke(typeof(AudioSource), nameof(AudioSource.PlayOneShot), new[] { typeof(AudioClip) },
                g.Get("Fuente", VariableKind.Object), g.Get("Clip", VariableKind.Object));
            Link(click.trigger, sonar.enter);
            return g.Save($"{Folder}/Boton_SonidoClick.asset", "Boton_SonidoClick");
        }
    }
}
#endif
