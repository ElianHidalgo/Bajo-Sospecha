# Aula de Cristales — guía de entrega

## Descripción para Itch.io

Explora una pequeña aula fantástica y reúne seis cristales de energía. El estudiante conserva sus animaciones de reposo, caminata, carrera y salto; cada recolección activa partículas, una vibración breve de cámara y un pulso en el contador. Al caer de un salto, el personaje se comprime y rebota con squash & stretch. Junta todos los cristales para completar el recorrido.

## Controles

- WASD: caminar.
- Shift: correr.
- Espacio: saltar.
- R: volver a jugar después de completar el objetivo.

## Animaciones y efectos

- Idle, caminar y correr: estados del controlador StudentAnimatorController, activados con el parámetro Speed del StudentMovement existente.
- Salto y aterrizaje: el controlador usa Jump e IsGrounded; PlayerLandingSquash añade squash & stretch al aterrizar.
- Recolección: el cristal gira y flota; al tocarlo, desaparece con una ráfaga de partículas, un pequeño temblor de cámara y un pulso del contador.
- Final: mensaje de objetivo completado y una ráfaga de partículas más intensa.

## Guion de video (2:30)

1. 0:00–0:15 — Presentar el objetivo: reunir seis cristales en el aula.
2. 0:15–0:50 — Dejar quieto al personaje para mostrar idle; caminar y correr para enseñar los cambios de estado.
3. 0:50–1:10 — Saltar y mostrar la animación de salto y el squash & stretch al aterrizar.
4. 1:10–1:55 — Recoger cristales de cerca para que se vean la rotación, las partículas, el temblor de cámara y el pulso del HUD.
5. 1:55–2:15 — Recoger el último cristal y mostrar la pantalla de finalización.
6. 2:15–2:30 — Resumir cómo el movimiento, el impacto y la respuesta visual hacen más clara y expresiva cada acción.

## Capturas sugeridas

1. Vista general del aula con el personaje y varios cristales.
2. Un salto o aterrizaje donde se aprecie la silueta del personaje.
3. Una recolección con partículas y el contador visible.

## Antes de publicar

- Abre Assets/Scenes/JuicyPrototype.unity y pulsa Play para grabar el video.
- Para un build de Itch.io, selecciona el perfil de Windows o WebGL que tengas instalado y mueve JuicyPrototype al primer lugar de la lista de escenas del build. La escena original permanece en la lista y puede volver al primer lugar cuando se quiera publicar el juego original.
- Incluye las tres capturas sugeridas y pega la descripción de Itch.io de arriba.
