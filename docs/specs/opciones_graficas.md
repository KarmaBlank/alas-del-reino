# Spec: Opciones gráficas avanzadas y medición automática

Estado: **Aprobado** (2026-12-30, pedido del dueño: «opciones gráficas avanzadas
para el usuario» y «que detecte automáticamente cuáles serían las mejores
opciones gráficas para poder jugar a 60 FPS»).

Completa a [render_quality.md](render_quality.md) (perfiles y resolución
automática), que sigue valiendo.

## 1. Metas

- **PC del dueño** (RTX 5070, Ryzen 5600): 144 FPS a 1920 × 1080 en Alta
  (6,9 ms por cuadro). Se mide siempre así.
- **PC objetivo** (GTX 1060, 8 GB): 60 FPS a 1080p en calidad media-alta.
- Cada opción cambia **algo que se mide**. Una opción que no ahorra nada no va.

## 2. Qué ve el jugador (Esc → Gráficos)

1. **Buscar lo mejor para esta PC** (§4), **lo primero de todo** (dueño, 2026-12-31), con la meta de FPS al lado: 60 · 120 ·
   144.
2. **Calidad**: Automática · Alta · Media · Baja · Personalizada.
   Personalizada no se elige: queda marcada sola al tocar una avanzada.
3. Límite de FPS, sincronía vertical, distancia de dibujado (§2.1), campo de visión.
4. **Avanzadas**, plegadas:

| Opción | Valores | Baja | Media | Alta |
|---|---|---|---|---|
| Resolución interna | 50, 60, 70, 85 o 100 % | 50 | 70 | 100 |
| Sombras | Bajas · Medias · Altas | Bajas | Medias | Altas |
| Rayos de sol | No · Sí | No | Sí | Sí |
| Sombra de contacto | No · Sí | No | No | Sí |
| Bordes | Rápido · Fino | Rápido | Rápido | Fino |
| Nubes | Bajas · Medias · Altas | Bajas | Medias | Altas |
| Reflejos en el agua | No · Bajos · Medios · Altos | No | Medios | Altos |
| Pasto (hasta dónde llega) | Cerca · Medio · Lejos | Medio | Lejos | Lejos |
| Densidad de la hierba | 25, 50, 100, 150 o 200 % | 100 | 100 | 100 |
| Luces de noche | Pocas · Medias · Muchas | Pocas | Medias | Muchas |

- Automática es Alta sin sombra de contacto y con bordes rápidos, y solo mueve
  la resolución (`AutoQuality`). Lo que elige la medición queda como
  Personalizada (o como el perfil al que sea igual).
- Cada fila dice debajo qué se pierde al bajarla. Nada de jerga.
- Se aplica al momento, sin reiniciar. Se guarda en `ajustes.json`, clave
  `graficos`; lo que falte sale del perfil.

### 2.1 Distancia de dibujado (2026-12-31, pedido del dueño: «como en Minecraft»)

- Una barra de ocho pasos: ×0,3 · 0,45 · 0,57 · 0,7 · 0,85 · **1** · 1,2 · 1,4.
  Dice hasta cuántos metros se ven los árboles. La de siempre es ×1.
- **Más corta, la neblina se acerca igual**: su densidad de día se divide por el
  paso, así en el borde de lo dibujado hay siempre la misma y no se ve dónde
  termina.
- **La hierba también ralea**: queda `0,45 + 0,55 × paso` de la densidad elegida.
- De ×1 para arriba no cambian ni la neblina ni la hierba.
- Montañas, titanes y el suelo se dibujan siempre.

### 2.2 Reflejos

El lado de la imagen del reflejo: Bajos 40 %, Medios 65 %, Altos 100 % (los de
siempre). Bajos, además, sin los árboles de la orilla.

## 3. Reglas

- `Domain/GraphicsOptions.cs`, sin Godot: los perfiles, qué es «Personalizada»
  y el guardado. Lo demás **pregunta la opción**, no el perfil.
- El color, la luz y las formas no cambian con ninguna opción.

## 4. Buscar lo mejor para esta PC

1. Se mide **donde está el jugador**, girando la cámara una vuelta entera, en
   Alta y sin límite ni sincronía. Pantalla con barra; Esc la corta y no cambia
   nada.
2. Cada paso espera 0,7 s (el primero, 2,5) y mide una vuelta entera, 2,4 s: así
   todos ven lo mismo. Anota el tiempo de cuadro: promedio y el 5 % peor.
3. La meta es que el **promedio** use hasta el 85 % del tiempo del cuadro: el
   resto queda para lo que pese más que ese lugar.
4. Mientras no llega, baja **un** escalón, en este orden (de lo que menos se
   nota a lo que más): sombra de contacto → sombras medias → nubes medias →
   bordes → rayos de sol → resolución 85 → pasto medio → reflejos bajos → sin reflejos → sombras bajas
   → resolución 70 → nubes bajas → resolución 60 → hierba al 50 %
   → pasto cerca → resolución 50 →
   distancia corta → mínima.
5. Si un escalón no ganó al menos 3 %, se **devuelve**: esa PC no está limitada
   por eso, y bajarlo solo la vería peor.
6. Al final dice la verdad: qué eligió, a cuántos FPS quedó y, si no llegó, que
   no llegó. Enter: usar esto · Esc: dejar como estaba. Si la meta pasa de los Hz
   de la pantalla, usarlo apaga la sincronía vertical (y lo dice).
7. La primera vez que se entra a un mundo sin ajustes guardados, el juego la
   **ofrece** en un aviso; no la corre sola.

Prueba sin ventana: `OpcionesGraficasTest` (perfiles, guardado, Personalizada, devolver
lo que no sirve, meta inalcanzable) con una PC de mentira.
