# CALCO

**Un robot cartógrafo. Una cueva que cambia.**

CALCO es un juego de exploración y sigilo en cuevas generadas proceduralmente, hecho en Unity. TIKA, un robot topógrafo abandonado, obedece a una «Señal en Blanco» y baja al SECTOR NULO, un abismo donde un Motor Geológico averiado reordena las cuevas. El sonar solo devuelve ecos con huecos: el jugador une los puntos y dibuja el mapa a mano. Cuanto mejor lo dibuja, más le pagan por él en el campamento.

🎮 **Descarga gratuita (Windows):** https://peposinho.itch.io/calco

## Ciclo de juego

**Explorar → Sondear → Dibujar → Entregar → Mejorar**

1. Recorres la cueva con la linterna.
2. Lanzas pulsos de sonar.
3. Unes los ecos para dibujar el mapa.
4. Lo entregas en la salida: se compara celda a celda con la cueva real (puntuación F1).
5. Con lo que cobras, compras mejoras en el campamento.

## Características

- Tres niveles, con una cueva distinta en cada partida (ruido de Perlin y autómata celular).
- Guardianes que patrullan rutas de waypoints y planifican caminos con A*.
- Sigilo sin combate: los guardianes se distraen con bobinas señuelo lanzadas con física predictiva.
- Bandadas de murciélagos con flocking y comportamientos de steering.
- Un Motor Geológico que cierra y abre zonas de la cueva mientras la recorres.
- Modo demostración (F1) que muestra en pantalla las técnicas de IA en funcionamiento.

## Controles

| Acción | Tecla |
|---|---|
| Moverse | WASD |
| Sigilo | Shift |
| Sonar | F |
| Abrir el mapa (clic para dibujar) | M |
| Lanzar una bobina señuelo | Clic derecho |
| Girar la cámara | Q / E |
| Zoom | Rueda del ratón |
| Pausa | Esc |
| Modo demostración de IA | F1 |

## Abrir el proyecto

1. Instala **Unity 6000.3.17f1** desde Unity Hub.
2. Clona el repositorio:
   ```bash
   git clone https://github.com/Juerges28/CALCO.git
   ```
3. En Unity Hub, elige **Add → Add project from disk** y selecciona la carpeta clonada. La primera vez, Unity regenera la carpeta `Library`, así que tarda unos minutos.
4. Abre la escena `Assets/Scenes/MainMenu.unity` y pulsa Play.

## Tecnología

- Unity 6 con Universal Render Pipeline
- C#
- Input System y Cinemachine

## Estructura

```
Assets/
├── Scenes/      MainMenu, City (campamento), SampleScene (cueva), VectorLab (pruebas)
├── Scripts/
│   ├── World/      Generación procedural y renderizado de la cueva
│   ├── Mapping/    Mapa dibujado por el jugador y su evaluación
│   ├── Enemies/    Guardianes, bestias y su inteligencia artificial
│   ├── Player/     Movimiento y lanzamiento de señuelos
│   ├── City/       Campamento, tienda y mejoras
│   ├── Lore/       Narrativa del SECTOR NULO
│   ├── Gameplay/   Extracción, objetos y reglas de partida
│   ├── Visuals/    Arte e iluminación generados por código
│   ├── UI/         Menús e interfaz
│   ├── Core/       Gestión de la partida y audio
│   ├── Shared/     Componentes comunes (sprites de 8 direcciones)
│   ├── Input/      Acciones del Input System
│   └── Labs/       Pruebas y prototipos
└── ...
```

## Equipo — Estudio Sillar

- Jorge Luis Escobedo Ocaña: programación y generación procedural de cuevas
- Jose Alonzo Gordillo Mendoza: arte pixel y diseño de niveles
- Max Junior Soncco Mamani: economía de progreso y sonido

Proyecto del curso **Desarrollo de Software para Juegos**, Escuela Profesional de Ingeniería de Sistemas, Universidad Nacional de San Agustín de Arequipa (2026-B).

## Créditos

La música, los efectos de sonido y la tipografía de terceros se listan, con sus autores y licencias, en [CREDITOS.md](CREDITOS.md).
