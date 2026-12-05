# Spec: Rendimiento en PCs gama baja-media (medición y modelo)

Estado: **Aprobado** (2026-12-05: el dueño pidió «pruebas de
optimización para la mayoría de gente en Steam»; trabajo autónomo).

Código: `lib/features/world/domain/perf_stats.dart`,
`lib/features/world/domain/gpu_model.dart`, modo `--medir` en
`world_game.dart`, `tool/medir.ps1`, `tool/perf_report.dart`.

## 1. Hardware objetivo

Lo que tiene «la mayoría de Steam» (encuesta de hardware de Steam, 2025–26):
1080p, 4–6 núcleos, 16 GB de RAM, GPU de la gama 1060 / 1650 / RX 580 o
integrada moderna.

| Perfil | GPU | CPU | RAM | Meta |
|---|---|---|---|---|
| Mínimo | GTX 1050 Ti / RX 560 / Iris Xe | 4 núcleos (i5-4460, Ryzen 3 1200) | 8 GB | 60 FPS en **Baja** (escala 0,5) |
| Recomendado | GTX 1060 6 GB / GTX 1650 / RX 580 | Ryzen 5 2600 / i5-8400 | 16 GB | 60 FPS en **Media** (0,7) |
| Alto | RTX 2060 o mejor | 6 núcleos | 16 GB | 60 FPS en **Alta** (1,0) |

Resolución de referencia: **1920×1080**. Dato real: un amigo con GTX 1060 +
Ryzen 2600X jugaba a 10 FPS antes de `render_quality.md`.

## 2. Presupuesto

- Por cuadro: 16,6 ms. GPU según el reparto de `README.md`, **en la GPU
  del perfil**, no en la RTX 5070 del dueño.
- CPU (Dart, hilo principal): ≤ 4 ms en el perfil mínimo. La PC del dueño
  (Ryzen 5 5600) es ~1,7× más rápida por núcleo: allí el tope es
  **≤ 2,3 ms** de p95.
- Tirones: p99 del cuadro ≤ 25 ms y ningún cuadro > 50 ms fuera de la
  carga del planeta.
- RAM ≤ 2 GB del proceso; VRAM ≤ 1,5 GB (cabe en una 1050 Ti de 4 GB con
  Windows encima).

## 3. Cómo se mide (`tool/medir.ps1`)

1. Compila `flutter build windows --release`.
2. Lanza el juego con `--medir` (siempre **preguntando antes** al dueño si
   está usando la PC) y, en paralelo, muestrea `nvidia-smi` cada 100 ms
   (uso de GPU %, reloj gráfico, VRAM, potencia) a un CSV.
3. El juego, con `--medir`:
   - fija la calidad (por defecto **Alta**, `--calidad media|baja` para
     las otras), sin la automática;
   - hace el vuelo fijo del autopiloto: 8 s de calentamiento (no cuentan),
     un ciclo de 70 s de día y otro de 70 s de noche (`setHour(22)`);
   - etiqueta cada cuadro con su **escenario**: `vuelo bajo`, `giro`,
     `subida a nubes`, `picada`, con prefijo `día`/`noche`;
   - guarda por cuadro: hora de reloj (ms), duración, escenario, tiempo de
     la lógica (tick) y los tiempos de *build* y *raster* de Flutter
     (`SchedulerBinding.addTimingsCallback`, la herramienta de perfil de
     Flutter);
   - al terminar escribe `perf_medicion.json` y se cierra solo.
4. `dart run tool/perf_report.dart` junta las dos fuentes y escribe
   `docs/perf/AAAA-MM-DD-calidad.md` con la tabla por escenario.

## 4. Estadística (`perf_stats.dart`)

- Percentiles por interpolación lineal sobre la muestra ordenada (p50,
  p95, p99), media, máximo y «1 % low» (FPS del 1 % de cuadros más
  lentos, como los benchmarks de juegos).
- Los cuadros llegan con vsync a ~16,7 ms aunque sobre tiempo: por eso el
  tiempo de cuadro solo dice si **no** llegamos; el margen se mide con
  el tick de CPU y el uso de GPU.

## 5. Modelo de la GPU (`gpu_model.dart`)

Flutter GPU no da consultas de tiempo de la GPU; se estima:

1. **Trabajo en la GPU del dueño**: en cada muestra de `nvidia-smi`,
   `ms_ocupada = uso × duración_del_cuadro`. Se **normaliza al reloj
   máximo**: `ms_ref = ms_ocupada × reloj / reloj_max` (con poca carga la
   GPU baja el reloj y el uso sube; sin esto se sobreestima).
2. **Escalado a otra GPU**: el trabajo de un cuadro es una mezcla de
   cómputo (sombreado de píxeles, nubes) y memoria (texturas, pasto).
   Modelo *roofline* mezclado:

   `ms_destino = ms_ref × (α·F_ref/F_dst + (1−α)·B_ref/B_dst) × η`

   - F: TFLOPS FP32; B: ancho de banda GB/s; α = 0,5.
   - η = rendimiento relativo de la arquitectura por TFLOP; las
     arquitecturas nuevas con doble emisión FP32 (Ampere en adelante)
     rinden ~0,6 de sus TFLOPS de papel en juegos: su F se corrige con
     `F × η_arq` (Blackwell/Ada/Ampere 0,6; Turing/Pascal/GCN 1,0;
     Xe 0,8).
3. **Resolución**: el 75 % del costo escala con los píxeles dibujados y
   el 25 % es fijo (mapas de sombra, reflejo, vértices):
   `ms × (0,75 · píxeles_destino / píxeles_medidos + 0,25)`. Destino:
   1080p por la escala² de cada calidad.
4. Resultado: tabla de ms y FPS estimados por GPU objetivo y calidad, con
   **±25 %** de incertidumbre; vale para comparar cambios, no reemplaza
   medir en una 1060 de verdad (sigue pendiente con el amigo).

Tabla de GPUs (especificaciones públicas de fábrica):

| GPU | TFLOPS | GB/s | η arq |
|---|---|---|---|
| RTX 5070 | 30,9 | 672 | 0,6 |
| RTX 2060 | 6,5 | 336 | 1,0 |
| GTX 1660 | 5,0 | 192 | 1,0 |
| GTX 1650 | 3,0 | 128 | 1,0 |
| GTX 1060 6 GB | 4,4 | 192 | 1,0 |
| RX 580 | 6,2 | 256 | 0,85 |
| GTX 1050 Ti | 2,1 | 112 | 1,0 |
| Iris Xe 96 UE | 2,2 | 68 | 0,8 |

## 6. CPU

- Laps de la lógica por sistema (física, cámara, terreno, pasto, nubes…)
  ya existen; `--medir` reporta su p95.
- Escalado a CPU objetivo por rendimiento de un núcleo (PassMark
  single-thread): Ryzen 5 5600 3360, Ryzen 5 2600 2280, i5-8400 2370,
  i5-4460 1960.

## 7. Pruebas sin abrir el juego

- `flutter test` cubre percentiles, «1 % low», el agrupado por escenario
  y el modelo de GPU (casos calculados a mano).

## 8. Pendiente

- Medir en la PC del dueño (pregunta antes) y optimizar lo que no cumpla.
- Medir a pie y en el mar (el autopiloto solo vuela).
- Validar el modelo con la 1060 del amigo.
