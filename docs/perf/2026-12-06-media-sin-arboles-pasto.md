# Medición de rendimiento 2026-12-06T06:43:42.654490

Calidad **medium** (escala 0.70), ventana 1264×681, 12 hilos. GPU medida: RTX 5070 (reloj máx. 3090 MHz). Ver `docs/specs/rendimiento.md`.

## Cuadro y CPU por escenario

| Escenario | cuadros | p50 ms | p95 | p99 | máx | 1 % low FPS | tick p95 | laps p95 más caros |
|---|---|---|---|---|---|---|---|---|
| día vuelo bajo | 1500 | 16.7 | 19.3 | 24.4 | 39.1 | 36 | 2.59 | recursos 0.97, escenario 0.88, criaturas 0.55 |
| día giro | 360 | 16.7 | 17.3 | 17.8 | 20.8 | 52 | 1.55 | escenario 0.79, recursos 0.51, cielo+mar 0.31 |
| día subida a nubes | 1200 | 16.7 | 17.3 | 18.2 | 23.3 | 52 | 1.55 | escenario 0.82, recursos 0.42, cielo+mar 0.30 |
| día picada | 1140 | 16.7 | 17.3 | 18.2 | 23.8 | 52 | 1.82 | escenario 0.85, recursos 0.59, criaturas 0.29 |
| noche vuelo bajo | 1500 | 16.7 | 17.2 | 18.2 | 24.3 | 52 | 2.05 | escenario 0.98, recursos 0.68, criaturas 0.31 |
| noche giro | 360 | 16.7 | 17.2 | 17.7 | 18.2 | 56 | 1.61 | escenario 0.88, recursos 0.45, cielo+mar 0.35 |
| noche subida a nubes | 1200 | 16.7 | 17.2 | 17.8 | 23.8 | 52 | 1.64 | escenario 0.91, recursos 0.40, cielo+mar 0.34 |
| noche picada | 1139 | 16.7 | 17.2 | 17.7 | 20.8 | 54 | 1.87 | escenario 0.98, recursos 0.56, criaturas 0.32 |
| **todo** | 8399 | 16.7 | 17.3 | 19.3 | 39.1 | 45 | 2.00 | |

Flutter (FrameTiming): build p95 13.58 ms, raster p95 3.34 ms.

## Dibujo en la CPU (flutter_scene, p95 por cuadro)

| Escenario | render ms | draws | binds | pipelines nuevos | pases más caros (ms) |
|---|---|---|---|---|---|
| día vuelo bajo | 12.62 | 530.0 | 17.0 | 0.0 | ScenePass 3.68 (116 draws), ShadowPass 2.66 (285 draws), DepthPrepass 1.90 (105 draws), PlanarReflectionCapturePass 1.79 (36 draws) |
| día giro | 6.87 | 453.0 | 16.0 | 0.0 | ScenePass 2.01 (105 draws), ShadowPass 1.26 (211 draws), PlanarReflectionCapturePass 0.94 (32 draws), DepthPrepass 0.93 (94 draws) |
| día subida a nubes | 5.36 | 434.0 | 16.0 | 0.0 | ScenePass 1.48 (100 draws), ShadowPass 1.05 (208 draws), PlanarReflectionCapturePass 0.72 (33 draws), DepthPrepass 0.66 (89 draws) |
| día picada | 7.50 | 515.0 | 17.0 | 0.0 | ScenePass 2.13 (111 draws), ShadowPass 1.40 (265 draws), DepthPrepass 1.11 (99 draws), PlanarReflectionCapturePass 0.87 (36 draws) |
| noche vuelo bajo | 7.24 | 280.0 | 17.0 | 0.0 | ScenePass 2.59 (119 draws), DepthPrepass 1.48 (108 draws), PlanarReflectionCapturePass 1.28 (40 draws), BloomPass 0.26 (12 draws) |
| noche giro | 6.39 | 280.0 | 17.0 | 0.0 | ScenePass 1.77 (118 draws), PlanarReflectionCapturePass 0.95 (42 draws), DepthPrepass 0.90 (107 draws), BloomPass 0.25 (12 draws) |
| noche subida a nubes | 4.95 | 254.04999999999995 | 16.0 | 0.0 | ScenePass 1.79 (106 draws), PlanarReflectionCapturePass 0.75 (39 draws), DepthPrepass 0.66 (95 draws), BloomPass 0.25 (12 draws) |
| noche picada | 7.44 | 272.0 | 18.0 | 0.0 | ScenePass 2.64 (116 draws), DepthPrepass 1.45 (104 draws), PlanarReflectionCapturePass 1.29 (40 draws), BloomPass 0.25 (12 draws) |

CPU (lógica, hilo principal) p95 escalada por núcleo: 
Ryzen 5 2600 2.95 ms · i5-8400 2.83 ms · i5-4460 3.43 ms
 (tope 4 ms).

## GPU

ms ocupada por cuadro en la RTX 5070 normalizada al reloj máximo (media / p95), y FPS estimados a 1080p con la escala de cada calidad usando el p95 (±25 %).

### día vuelo bajo — 1.85 / 2.36 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 22.6 ms (44) | 11.8 ms (60 ✓) | 6.7 ms (60 ✓) |
| RX 580 | 28.6 ms (35) | 14.9 ms (60 ✓) | 8.5 ms (60 ✓) |
| GTX 1660 | 33.5 ms (30) | 17.5 ms (57) | 10.0 ms (60 ✓) |
| GTX 1060 6 GB | 35.9 ms (28) | 18.7 ms (53) | 10.7 ms (60 ✓) |
| GTX 1650 | 53.2 ms (19) | 27.8 ms (36) | 15.8 ms (60 ✓) |
| GTX 1050 Ti | 69.0 ms (14) | 36.0 ms (28) | 20.5 ms (49) |
| Iris Xe 96 UE | 95.0 ms (11) | 49.6 ms (20) | 28.3 ms (35) |

### día giro — 2.49 / 3.76 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 35.9 ms (28) | 18.8 ms (53) | 10.7 ms (60 ✓) |
| RX 580 | 45.4 ms (22) | 23.7 ms (42) | 13.5 ms (60 ✓) |
| GTX 1660 | 53.3 ms (19) | 27.9 ms (36) | 15.9 ms (60 ✓) |
| GTX 1060 6 GB | 57.1 ms (18) | 29.8 ms (34) | 17.0 ms (59) |
| GTX 1650 | 84.6 ms (12) | 44.2 ms (23) | 25.2 ms (40) |
| GTX 1050 Ti | 109.7 ms (9) | 57.3 ms (17) | 32.7 ms (31) |
| Iris Xe 96 UE | 151.1 ms (7) | 78.9 ms (13) | 45.0 ms (22) |

### día subida a nubes — 4.38 / 6.85 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 65.4 ms (15) | 34.2 ms (29) | 19.5 ms (51) |
| RX 580 | 82.8 ms (12) | 43.3 ms (23) | 24.7 ms (41) |
| GTX 1660 | 97.2 ms (10) | 50.8 ms (20) | 28.9 ms (35) |
| GTX 1060 6 GB | 104.0 ms (10) | 54.3 ms (18) | 31.0 ms (32) |
| GTX 1650 | 154.1 ms (6) | 80.5 ms (12) | 45.9 ms (22) |
| GTX 1050 Ti | 200.0 ms (5) | 104.5 ms (10) | 59.5 ms (17) |
| Iris Xe 96 UE | 275.3 ms (4) | 143.8 ms (7) | 81.9 ms (12) |

### día picada — 1.85 / 2.77 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 26.4 ms (38) | 13.8 ms (60 ✓) | 7.9 ms (60 ✓) |
| RX 580 | 33.4 ms (30) | 17.5 ms (57) | 10.0 ms (60 ✓) |
| GTX 1660 | 39.2 ms (25) | 20.5 ms (49) | 11.7 ms (60 ✓) |
| GTX 1060 6 GB | 42.0 ms (24) | 21.9 ms (46) | 12.5 ms (60 ✓) |
| GTX 1650 | 62.2 ms (16) | 32.5 ms (31) | 18.5 ms (54) |
| GTX 1050 Ti | 80.7 ms (12) | 42.2 ms (24) | 24.0 ms (42) |
| Iris Xe 96 UE | 111.2 ms (9) | 58.1 ms (17) | 33.1 ms (30) |

### noche vuelo bajo — 1.32 / 1.68 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 16.0 ms (60 ✓) | 8.4 ms (60 ✓) | 4.8 ms (60 ✓) |
| RX 580 | 20.3 ms (49) | 10.6 ms (60 ✓) | 6.0 ms (60 ✓) |
| GTX 1660 | 23.8 ms (42) | 12.4 ms (60 ✓) | 7.1 ms (60 ✓) |
| GTX 1060 6 GB | 25.5 ms (39) | 13.3 ms (60 ✓) | 7.6 ms (60 ✓) |
| GTX 1650 | 37.7 ms (26) | 19.7 ms (51) | 11.2 ms (60 ✓) |
| GTX 1050 Ti | 49.0 ms (20) | 25.6 ms (39) | 14.6 ms (60 ✓) |
| Iris Xe 96 UE | 67.4 ms (15) | 35.2 ms (28) | 20.1 ms (50) |

### noche giro — 1.81 / 1.99 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 19.0 ms (53) | 9.9 ms (60 ✓) | 5.6 ms (60 ✓) |
| RX 580 | 24.0 ms (42) | 12.5 ms (60 ✓) | 7.1 ms (60 ✓) |
| GTX 1660 | 28.2 ms (35) | 14.7 ms (60 ✓) | 8.4 ms (60 ✓) |
| GTX 1060 6 GB | 30.2 ms (33) | 15.8 ms (60 ✓) | 9.0 ms (60 ✓) |
| GTX 1650 | 44.7 ms (22) | 23.3 ms (43) | 13.3 ms (60 ✓) |
| GTX 1050 Ti | 58.0 ms (17) | 30.3 ms (33) | 17.3 ms (58) |
| Iris Xe 96 UE | 79.8 ms (13) | 41.7 ms (24) | 23.8 ms (42) |

### noche subida a nubes — 2.94 / 4.47 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 42.7 ms (23) | 22.3 ms (45) | 12.7 ms (60 ✓) |
| RX 580 | 54.1 ms (18) | 28.2 ms (35) | 16.1 ms (60 ✓) |
| GTX 1660 | 63.4 ms (16) | 33.1 ms (30) | 18.9 ms (53) |
| GTX 1060 6 GB | 67.9 ms (15) | 35.5 ms (28) | 20.2 ms (49) |
| GTX 1650 | 100.6 ms (10) | 52.6 ms (19) | 29.9 ms (33) |
| GTX 1050 Ti | 130.5 ms (8) | 68.2 ms (15) | 38.8 ms (26) |
| Iris Xe 96 UE | 179.7 ms (6) | 93.9 ms (11) | 53.5 ms (19) |

### noche picada — 1.46 / 2.25 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 21.5 ms (47) | 11.2 ms (60 ✓) | 6.4 ms (60 ✓) |
| RX 580 | 27.2 ms (37) | 14.2 ms (60 ✓) | 8.1 ms (60 ✓) |
| GTX 1660 | 31.9 ms (31) | 16.7 ms (60 ✓) | 9.5 ms (60 ✓) |
| GTX 1060 6 GB | 34.1 ms (29) | 17.8 ms (56) | 10.2 ms (60 ✓) |
| GTX 1650 | 50.5 ms (20) | 26.4 ms (38) | 15.0 ms (60 ✓) |
| GTX 1050 Ti | 65.6 ms (15) | 34.3 ms (29) | 19.5 ms (51) |
| Iris Xe 96 UE | 90.3 ms (11) | 47.2 ms (21) | 26.9 ms (37) |

