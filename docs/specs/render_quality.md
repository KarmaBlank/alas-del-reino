# Spec: Calidad gráfica (resolución automática)

Estado: **Implementado** (2026-12-04), arreglo urgente: un amigo con
GTX 1060 + Ryzen 2600X (el hardware objetivo) jugaba a **10 FPS**.

Código: `lib/features/world/domain/render_quality.dart`,
`WorldGame.renderScale` / `setQualityMode`, `SceneView(pixelRatio:)` en
`world_page.dart`, `scales.z` de `clouds.fmat`.

## 1. Por qué

La PC del dueño tiene una RTX 5070 (unas 4 veces una 1060). A 60 FPS en
1080p la GPU ya trabaja al 45–58 % con el reloj al máximo: en una 1060 eso
son 25 FPS en el mejor caso, y menos al volar entre nubes (el rayo de las
nubes da hasta 150 pasos por píxel en toda la pantalla). Casi todo el
costo depende de **cuántos píxeles** se dibujan.

## 2. Qué hace

- El 3D se dibuja a una **resolución interna** (escala 1 = nativa) y se
  estira a la ventana; los textos y paneles siguen nítidos.
- Las **nubes** dan pasos más largos cuando la escala baja (menos muestras
  por píxel; la niebla total es la misma porque la opacidad usa el largo
  del paso): escala 1 → ×1, 0,5 → ×2.
- Modos (Esc → panel de ajustes, arriba): **Automática** (por defecto),
  **Alta** (1), **Media** (0,7), **Baja** (0,5). Se guarda en
  `%APPDATA%\alas_del_reino\ajustes.json` (`calidad`).
- **Automática**: escalones 1 · 0,85 · 0,7 · 0,6 · 0,5.
  - Los primeros 6 s y mientras se genera un planeta no cuentan.
  - Si pasa 1,5 s seguido por debajo de 50 FPS, baja un escalón (y espera
    2,5 s antes de volver a decidir).
  - Si pasa 12 s seguido por encima de 58,5, sube uno; si esa subida lo
    hace caer en menos de 8 s, no vuelve a probar en 90 s (sin sube y
    baja).
  - **Si bajar no sirvió, se deshace** (2026-12-28, dueño: en su PC el
    bosque iba a 45 FPS en Automática). Con la escala nueva asentada (2,5 s)
    compara 1,5 s con los FPS de antes: si no subieron un 6 %, el límite es
    el procesador, y dibujar menos píxeles solo desenfoca. Vuelve al
    escalón anterior y no baja en 20 s (40, 80… hasta 120 si se repite).
- El panel muestra el modo y la resolución actual («Automática
  (resolución 70 %)»).

## 3. Pendiente

- Medir en una 1060 de verdad (el amigo) con qué escalón queda a 60.
- Si a 0,5 no alcanza: bajar también la densidad del pasto y la distancia
  de dibujo (otros escalones).
- El cambio de escala es de golpe (un cuadro); se nota poco porque solo
  cambia la nitidez, pero la regla de fundidos pide revisarlo.

## 4. Tope de FPS (2026-12-18)

- En Esc → Gráficos, **Límite de FPS**: Sin límite (por defecto), 60 o 30.
  Se guarda en `ajustes.json` (`limite_fps`). Usa el `maxFrameRate` de la
  vista: los cuadros de más no se dibujan.
- A 30 FPS el juego tiene que responder igual: teclas, clic y lo
  mantenido se leen del estado real cada cuadro (`ui.md` §13.8.1).
- Solo pruebas: `--cuadro-lento <ms>` hace que cada cuadro tarde eso de
  más en el hilo de la interfaz, como una PC lenta.
