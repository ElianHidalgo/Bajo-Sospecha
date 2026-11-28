# Contexto del proyecto Unity

- Proyecto: My project.
- Unity: 6000.0.71f1.
- Render: Universal Render Pipeline 17.0.4.
- Entrada: Input System 1.19.0; StudentMovement lee WASD, Shift y Espacio.
- UI: UGUI 2.0.0.
- Estructura: MonoBehaviours de primera parte en Assets/Scripts; personajes y animación en Assets/Characters/Student.
- Escena original: Assets/Scenes/SampleScene.unity. Es la escena actual del juego escolar y debe conservarse sin cambios.
- Personaje: Assets/Characters/Student/Student.prefab incluye CharacterController y StudentMovement; el Animator usa StudentAnimatorController.
- Build: SampleScene es la primera escena habilitada. Las escenas nuevas deben añadirse después para preservar el inicio del juego original.
- Pruebas: Unity Test Framework 1.6.0 está instalado; no se detectaron pruebas de primera parte durante esta tarea.
- Herramientas: Unity Editor abierto. El puente Unity Pipeline no está instalado, así que la generación de escena se hace con un menú de Editor sin añadir paquetes.
