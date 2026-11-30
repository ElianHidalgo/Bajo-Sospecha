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
| Movimiento | Student | Caminar o correr según la cámara, saltar, gravedad y animaciones (Speed, IsGrounded, Jump) |
| Camara | Main Camera | Tercera persona de pie, primera persona sentado, Q/R para mirar a los lados, colisión con paredes (Linecast) y temblor de cámara |
| Asiento | PlayerDesk | E para sentarse o levantarse (teletransporta al jugador al pupitre) |
| Copiar | Student | Si estás sentado, miras a un lado (Q/R, variable *Mirada*) y mantienes C, activa *Copiando* y avanza el examen |
| SpawnerChivos | SpawnerChivos | Instancia chivos cada cierto intervalo en puntos aleatorios (máximo 3 a la vez) |
| Chivo | Prefab Chivo | Gira. Al tocarlo suma progreso, lanza partículas, suena y se destruye |
| Reloj | Prefab Reloj | Gira las agujas del reloj de pared (decoración animada) |
| Pausa | Canvas | Esc pausa y reanuda |
| Boton_* | Botones | Grafos reutilizables: cargar escena, mostrar/ocultar panel, continuar, salir, sonido de click |

## Variables de escena
Sentado, Temblor, Estado (0 esperando, 1 jugando, 2 ganó, 3 perdió), Tiempo, Sospecha, Progreso, Copiando, Mirando, Aviso, ChivosActivos, Pausado, más referencias a UI y audio.

## Reglas de diseño (fáciles de ajustar)
- El examen dura 150 s (variable de escena *Tiempo*).
- Copiar suma 4 %/s (variable *VelocidadCopia* en Student). Cada chivo suma 12 % (*Valor* en el prefab).
- La sospecha sube 20/s si el profesor mira mientras copias o estás fuera del asiento, y baja 1.5/s en otro caso.

## Scripts C#
Los scripts C# del avance (StudentMovement, StudentCameraFollow, SeatInteraction, LookWhileSeated, ExamTimer, SuspicionSystem…) se quitan de la escena final: toda la lógica de juego está en grafos. Solo quedan los scripts de editor que construyen la escena.

## Juiciness
Temblor de cámara (te ven, recoges un chivo, pierdes), pantalla roja y alarma cuando te ven, sonido de lápiz al copiar, rebote de la barra de examen, partículas al recoger chivos, confeti al ganar y sonidos de interfaz.

## Decoración (prefabs)
`Assets/VisualScripting/Prefabs/Decoracion`: Reloj (animado), Estante con libros, Planta, Mochila, Papelera y Carteles.

## Mejoras (v27)

| Grafo | Dónde | Qué hace |
|---|---|---|
| `Fundido` | Image `Fundido` (en cada Canvas) | Aclara la pantalla al entrar; si `Destino` tiene una escena, oscurece y la carga. `Boton_CargarEscena` solo escribe `Destino`. |
| `Ambiente` | `GameManager` (2.º Script Machine) | Tic-tac del reloj con `Cooldown`: cada 1 s, y cada 0.5 s (más fuerte) en los últimos 30 s. Murmullo y pájaros son AudioSources en bucle. |
| `Puerta` | `Room/Puerta` | La puerta (pared izquierda) empieza abierta 85° y se cierra sola. |
| `CamaraMenu` | `Main Camera` del menú | El menú usa el aula como fondo 3D; la cámara se mece lentamente. |
| `Record_Menu` | `TxtRecord` del menú | Muestra el mejor tiempo restante guardado en `PlayerPrefs["Record"]`. |
| `Opcion_Dificultad` | Slider de dificultad | Guarda `PlayerPrefs["Dificultad"]` (0 Fácil, 1 Normal, 2 Difícil). |
| `Opcion_BrilloJuego` | Slider de brillo en la pausa | Guarda y aplica la exposición al momento. |

- **GM_Juego**: al empezar lee la dificultad → `Tiempo` (180/150/120 s), `VelSospecha` (14/20/28 por s) y `UmbralMirar` (0.66/0.6/0.54). Al ganar guarda el récord y muestra "¡NUEVO RÉCORD!". La barra de sospecha es roja.
- **Profesor**: usa `UmbralMirar`. Si te pilla (copiando, de pie o girado con Q/R), `GM_Juego` fija `AtentoHasta = tiempo + 3.5 s` y el profesor sigue mirando hasta que pasen 3.5 s sin nada sospechoso ("¡TE ESTÁ VIGILANDO!"). Girarse sube la sospecha al 60% de la velocidad de copiar.
- **Pausa**: solo botones (Continuar, Cómo jugar, Opciones, Menú principal); Esc también cierra los paneles abiertos.
- Pupitres con cuatro patas y sillas con patas y postes de respaldo (`AddFurnitureLegs` en el constructor).

- Pantallas de aprobado/reprobado: cabecera de color, hoja de examen con nota y sello, y tarjeta con el detalle de la partida.
- Las barras del HUD usan un sprite liso para llenarse por completo.

## Mejoras (v30)
- **Balance**: copiar avanza 2.5 %/s (seguro pero lento); cada chivo vale 15 % (rinde más, pero obliga a levantarse).
- **Ronda del profesor** (grafo `Profesor`): cada 20-32 s baja por un pasillo (x = ±2) mirando a la clase y vuelve de espaldas. Variables: escena `EnRonda`; objeto `RondaT`, `ProximaRonda`, `PasilloX`, `FrenteZ`, `FondoZ`, `DuracionRonda`.
- **Latido y música** (grafo `Ambiente`): el latido aparece desde 60 % de sospecha y se acelera; la música se apura en los últimos 30 s y se calla al terminar.
- **Estrellas al aprobar** (`GM_Juego`): 1 por aprobar, +1 con sospecha < 40 %, +1 con 40 s o más de sobra.

## Limpieza (v31)
- El proyecto ya no tiene scripts C#: se borraron los del prototipo (Assets/Scripts), JuicyDemo y sus utilidades de editor.
- Los generadores de editor se guardaron fuera del proyecto en `Herramientas_Editor/` (ver su LEEME.txt para volver a usarlos).
