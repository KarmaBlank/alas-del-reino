# Medición de rendimiento 2026-12-06T18:38:13.961464

Calidad **medium** (escala 0.70), ventana 1264×681, 12 hilos. GPU medida: RTX 5070 (reloj máx. 3090 MHz). Ver `docs/specs/rendimiento.md`.

## Cuadro y CPU por escenario

| Escenario | cuadros | p50 ms | p95 | p99 | máx | 1 % low FPS | tick p95 | laps p95 más caros |
|---|---|---|---|---|---|---|---|---|
| día vuelo bajo | 1500 | 16.7 | 18.5 | 25.5 | 60.0 | 32 | 2.42 | escenario 0.87, recursos 0.72, criaturas 0.63 |
| día giro | 360 | 16.7 | 18.0 | 19.5 | 23.0 | 48 | 2.06 | escenario 0.96, recursos 0.49, criaturas 0.38 |
| día subida a nubes | 1200 | 16.7 | 17.9 | 19.0 | 36.3 | 44 | 1.84 | escenario 0.89, recursos 0.40, cielo+mar 0.31 |
| día picada | 1140 | 16.7 | 18.5 | 21.9 | 32.4 | 39 | 2.30 | escenario 0.86, recursos 0.59, criaturas 0.49 |
| noche vuelo bajo | 1500 | 16.7 | 18.4 | 22.4 | 28.1 | 41 | 2.50 | escenario 1.07, recursos 0.64, criaturas 0.46 |
| noche giro | 360 | 16.7 | 17.8 | 21.7 | 34.4 | 34 | 2.03 | escenario 1.01, recursos 0.46, cielo+mar 0.37 |
| noche subida a nubes | 1200 | 16.7 | 17.5 | 18.3 | 27.3 | 51 | 1.98 | escenario 0.96, recursos 0.41, cielo+mar 0.36 |
| noche picada | 1139 | 16.7 | 18.0 | 22.5 | 32.9 | 40 | 2.54 | escenario 0.97, recursos 0.74, criaturas 0.42 |
| **todo** | 8399 | 16.7 | 18.0 | 21.9 | 60.0 | 38 | 2.30 | |

Flutter (FrameTiming): build p95 14.92 ms, raster p95 2.86 ms.

## Dibujo en la CPU (flutter_scene, p95 por cuadro)

| Escenario | render ms | draws | binds | pipelines nuevos | pases más caros (ms) |
|---|---|---|---|---|---|
| día vuelo bajo | 11.65 | 582.05 | 21.0 | 0.0 | ScenePass 3.39 (131 draws), DepthPrepass 2.10 (121 draws), ShadowPass 2.02 (288 draws), PlanarReflectionCapturePass 1.53 (41 draws) |
| día giro | 9.42 | 523.05 | 19.0 | 0.0 | ScenePass 2.47 (129 draws), ShadowPass 1.85 (224 draws), DepthPrepass 1.70 (119 draws), PlanarReflectionCapturePass 1.39 (45 draws) |
| día subida a nubes | 9.36 | 498.0 | 18.0 | 0.0 | ScenePass 2.24 (121 draws), ShadowPass 1.60 (215 draws), DepthPrepass 1.25 (111 draws), PlanarReflectionCapturePass 1.19 (41 draws) |
| día picada | 11.41 | 536.0 | 18.0 | 0.0 | ScenePass 3.13 (118 draws), ShadowPass 2.01 (282 draws), DepthPrepass 1.89 (109 draws), PlanarReflectionCapturePass 1.34 (38 draws) |
| noche vuelo bajo | 9.83 | 276.0 | 21.0 | 0.0 | ScenePass 3.48 (116 draws), DepthPrepass 2.25 (107 draws), PlanarReflectionCapturePass 1.65 (47 draws), BloomPass 0.29 (12 draws) |
| noche giro | 7.67 | 273.0 | 20.0 | 0.0 | ScenePass 2.40 (113 draws), DepthPrepass 1.59 (102 draws), PlanarReflectionCapturePass 1.32 (45 draws), BloomPass 0.32 (12 draws) |
| noche subida a nubes | 6.39 | 243.04999999999995 | 17.0 | 0.0 | ScenePass 2.23 (102 draws), DepthPrepass 1.02 (91 draws), PlanarReflectionCapturePass 0.86 (37 draws), BloomPass 0.32 (12 draws) |
| noche picada | 9.95 | 279.0 | 20.0 | 0.0 | ScenePass 3.49 (121 draws), DepthPrepass 2.46 (111 draws), PlanarReflectionCapturePass 1.16 (42 draws), BloomPass 0.29 (12 draws) |

CPU (lógica, hilo principal) p95 escalada por núcleo: 
Ryzen 5 2600 3.39 ms · i5-8400 3.26 ms · i5-4460 3.94 ms
 (tope 4 ms).

## GPU

ms ocupada por cuadro en la RTX 5070 normalizada al reloj máximo (media / p95), y FPS estimados a 1080p con la escala de cada calidad usando el p95 (±25 %).

### día vuelo bajo — 3.15 / 4.08 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 39.0 ms (26) | 20.4 ms (49) | 11.6 ms (60 ✓) |
| RX 580 | 49.3 ms (20) | 25.8 ms (39) | 14.7 ms (60 ✓) |
| GTX 1660 | 57.9 ms (17) | 30.2 ms (33) | 17.2 ms (58) |
| GTX 1060 6 GB | 61.9 ms (16) | 32.4 ms (31) | 18.4 ms (54) |
| GTX 1650 | 91.8 ms (11) | 47.9 ms (21) | 27.3 ms (37) |
| GTX 1050 Ti | 119.1 ms (8) | 62.2 ms (16) | 35.4 ms (28) |
| Iris Xe 96 UE | 163.9 ms (6) | 85.6 ms (12) | 48.8 ms (20) |

### día giro — 3.17 / 3.73 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 35.6 ms (28) | 18.6 ms (54) | 10.6 ms (60 ✓) |
| RX 580 | 45.1 ms (22) | 23.6 ms (42) | 13.4 ms (60 ✓) |
| GTX 1660 | 52.9 ms (19) | 27.6 ms (36) | 15.7 ms (60 ✓) |
| GTX 1060 6 GB | 56.6 ms (18) | 29.6 ms (34) | 16.9 ms (59) |
| GTX 1650 | 83.9 ms (12) | 43.8 ms (23) | 25.0 ms (40) |
| GTX 1050 Ti | 108.9 ms (9) | 56.9 ms (18) | 32.4 ms (31) |
| Iris Xe 96 UE | 149.9 ms (7) | 78.3 ms (13) | 44.6 ms (22) |

### día subida a nubes — 4.36 / 6.17 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 59.0 ms (17) | 30.8 ms (32) | 17.6 ms (57) |
| RX 580 | 74.7 ms (13) | 39.0 ms (26) | 22.2 ms (45) |
| GTX 1660 | 87.6 ms (11) | 45.8 ms (22) | 26.1 ms (38) |
| GTX 1060 6 GB | 93.8 ms (11) | 49.0 ms (20) | 27.9 ms (36) |
| GTX 1650 | 138.9 ms (7) | 72.6 ms (14) | 41.4 ms (24) |
| GTX 1050 Ti | 180.2 ms (6) | 94.2 ms (11) | 53.6 ms (19) |
| Iris Xe 96 UE | 248.2 ms (4) | 129.6 ms (8) | 73.9 ms (14) |

### día picada — 3.03 / 3.72 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 35.6 ms (28) | 18.6 ms (54) | 10.6 ms (60 ✓) |
| RX 580 | 45.0 ms (22) | 23.5 ms (43) | 13.4 ms (60 ✓) |
| GTX 1660 | 52.8 ms (19) | 27.6 ms (36) | 15.7 ms (60 ✓) |
| GTX 1060 6 GB | 56.5 ms (18) | 29.5 ms (34) | 16.8 ms (59) |
| GTX 1650 | 83.7 ms (12) | 43.7 ms (23) | 24.9 ms (40) |
| GTX 1050 Ti | 108.6 ms (9) | 56.8 ms (18) | 32.3 ms (31) |
| Iris Xe 96 UE | 149.6 ms (7) | 78.1 ms (13) | 44.5 ms (22) |

### noche vuelo bajo — 2.38 / 3.37 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 32.2 ms (31) | 16.8 ms (59) | 9.6 ms (60 ✓) |
| RX 580 | 40.8 ms (25) | 21.3 ms (47) | 12.1 ms (60 ✓) |
| GTX 1660 | 47.8 ms (21) | 25.0 ms (40) | 14.2 ms (60 ✓) |
| GTX 1060 6 GB | 51.2 ms (20) | 26.7 ms (37) | 15.2 ms (60 ✓) |
| GTX 1650 | 75.9 ms (13) | 39.6 ms (25) | 22.6 ms (44) |
| GTX 1050 Ti | 98.4 ms (10) | 51.4 ms (19) | 29.3 ms (34) |
| Iris Xe 96 UE | 135.5 ms (7) | 70.8 ms (14) | 40.3 ms (25) |

### noche giro — 2.09 / 2.99 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 28.5 ms (35) | 14.9 ms (60 ✓) | 8.5 ms (60 ✓) |
| RX 580 | 36.1 ms (28) | 18.9 ms (53) | 10.8 ms (60 ✓) |
| GTX 1660 | 42.4 ms (24) | 22.1 ms (45) | 12.6 ms (60 ✓) |
| GTX 1060 6 GB | 45.4 ms (22) | 23.7 ms (42) | 13.5 ms (60 ✓) |
| GTX 1650 | 67.2 ms (15) | 35.1 ms (28) | 20.0 ms (50) |
| GTX 1050 Ti | 87.2 ms (11) | 45.6 ms (22) | 26.0 ms (39) |
| Iris Xe 96 UE | 120.1 ms (8) | 62.7 ms (16) | 35.7 ms (28) |

### noche subida a nubes — 2.84 / 3.93 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 37.5 ms (27) | 19.6 ms (51) | 11.2 ms (60 ✓) |
| RX 580 | 47.5 ms (21) | 24.8 ms (40) | 14.1 ms (60 ✓) |
| GTX 1660 | 55.7 ms (18) | 29.1 ms (34) | 16.6 ms (60 ✓) |
| GTX 1060 6 GB | 59.6 ms (17) | 31.1 ms (32) | 17.7 ms (56) |
| GTX 1650 | 88.3 ms (11) | 46.1 ms (22) | 26.3 ms (38) |
| GTX 1050 Ti | 114.6 ms (9) | 59.9 ms (17) | 34.1 ms (29) |
| Iris Xe 96 UE | 157.8 ms (6) | 82.4 ms (12) | 47.0 ms (21) |

### noche picada — 2.64 / 4.16 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 39.7 ms (25) | 20.8 ms (48) | 11.8 ms (60 ✓) |
| RX 580 | 50.3 ms (20) | 26.3 ms (38) | 15.0 ms (60 ✓) |
| GTX 1660 | 59.0 ms (17) | 30.8 ms (32) | 17.6 ms (57) |
| GTX 1060 6 GB | 63.2 ms (16) | 33.0 ms (30) | 18.8 ms (53) |
| GTX 1650 | 93.6 ms (11) | 48.9 ms (20) | 27.9 ms (36) |
| GTX 1050 Ti | 121.4 ms (8) | 63.4 ms (16) | 36.1 ms (28) |
| Iris Xe 96 UE | 167.2 ms (6) | 87.3 ms (11) | 49.8 ms (20) |

