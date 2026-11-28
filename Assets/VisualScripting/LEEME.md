# Bajo Sospecha: lógica en Visual Scripting

## Cómo construir
1. Abre el proyecto en Unity 6 (6000.0.71f1).
2. Menú **Bajo Sospecha > 1. Construir juego completo**.
3. Se abre `MenuPrincipal`. Presiona Play.

El constructor (`Assets/Editor/BajoSospecha`) solo genera assets y escenas. Toda la lógica de juego nueva vive en los grafos de `Assets/VisualScripting/Graphs`. Ábrelos con doble clic o desde el componente *Script Machine*.

## Grafos
| Grafo | Dónde está | Qué hace |
|---|---|---|
| GM_Juego | GameManager | Empieza el examen al sentarse, descuenta el tiempo, sube y baja la sospecha, decide victoria y derrota, actualiza el HUD, el texto de ayuda, la pantalla roja y la alarma |
| Profesor | Profesor | Patrulla frente a la pizarra. Con ruido Perlin decide cuándo girarse a mirar la clase. Muestra un indicador verde/amarillo/rojo, enciende un foco y hace sonar un aviso |
| Copiar | Student | Si estás sentado y mantienes Q o R + C, activa *Copiando* y avanza el examen |
| SpawnerChivos | SpawnerChivos | Instancia chivos cada cierto intervalo en puntos aleatorios (máximo 3 a la vez) |
| Chivo | Prefab Chivo | Gira. Al tocarlo suma progreso, lanza partículas, suena y se destruye |
| Pausa | Canvas | Esc pausa y reanuda |
| Boton_* | Botones | Grafos reutilizables: cargar escena, mostrar/ocultar panel, continuar, salir, sonido de click |

## Variables de escena
Estado (0 esperando, 1 jugando, 2 ganó, 3 perdió), Tiempo, Sospecha, Progreso, Copiando, Mirando, Aviso, ChivosActivos, Pausado, más referencias a UI y audio.

## Reglas de diseño (fáciles de ajustar)
- El examen dura 150 s (variable de escena *Tiempo*).
- Copiar suma 4 %/s (variable *VelocidadCopia* en Student). Cada chivo suma 12 % (*Valor* en el prefab).
- La sospecha sube 35/s si el profesor mira mientras copias o estás fuera del asiento, y baja 3/s en otro caso.

## Pendiente de pasar a grafos
Movimiento, cámara y asiento (StudentMovement, StudentCameraFollow, SeatInteraction, LookWhileSeated) siguen en C#.
