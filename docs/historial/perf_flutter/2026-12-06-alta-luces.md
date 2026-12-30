# Medición de rendimiento 2026-12-06T05:37:23.741982

Calidad **high** (escala 1.00), ventana 1264×681, 12 hilos. GPU medida: RTX 5070 (reloj máx. 3090 MHz). Ver `docs/specs/rendimiento.md`.

## Cuadro y CPU por escenario

| Escenario | cuadros | p50 ms | p95 | p99 | máx | 1 % low FPS | tick p95 | laps p95 más caros |
|---|---|---|---|---|---|---|---|---|
| día vuelo bajo | 1500 | 16.7 | 17.7 | 19.3 | 22.3 | 50 | 1.86 | escenario 0.76, recursos 0.49, criaturas 0.34 |
| día giro | 360 | 16.7 | 17.7 | 19.4 | 20.8 | 49 | 1.70 | escenario 0.88, recursos 0.40, cielo+mar 0.30 |
| día subida a nubes | 1200 | 16.7 | 17.6 | 19.3 | 22.8 | 49 | 1.65 | escenario 0.86, cielo+mar 0.29, recursos 0.27 |
| día picada | 1140 | 16.7 | 17.7 | 19.6 | 25.4 | 47 | 2.00 | escenario 0.88, recursos 0.47, criaturas 0.36 |
| noche vuelo bajo | 1500 | 16.7 | 17.7 | 19.3 | 25.4 | 48 | 2.09 | escenario 0.94, recursos 0.46, criaturas 0.37 |
| noche giro | 360 | 16.7 | 17.3 | 18.3 | 19.3 | 54 | 1.95 | escenario 0.98, recursos 0.43, cielo+mar 0.33 |
| noche subida a nubes | 1200 | 16.7 | 17.3 | 18.3 | 20.3 | 52 | 1.67 | escenario 0.88, cielo+mar 0.34, recursos 0.32 |
| noche picada | 1139 | 16.7 | 17.3 | 18.6 | 23.3 | 49 | 1.91 | escenario 1.00, criaturas 0.45, recursos 0.45 |
| **todo** | 8399 | 16.7 | 17.7 | 19.3 | 25.4 | 49 | 1.88 | |

Flutter (FrameTiming): build p95 13.15 ms, raster p95 2.46 ms.

## Dibujo en la CPU (flutter_scene, p95 por cuadro)

| Escenario | render ms | draws | binds | pipelines nuevos | pases más caros (ms) |
|---|---|---|---|---|---|
| día vuelo bajo | 11.12 | 585.0 | 21.0 | 0.0 | ScenePass 3.28 (132 draws), DepthPrepass 2.18 (121 draws), ShadowPass 2.08 (300 draws), PlanarReflectionCapturePass 1.66 (40 draws) |
| día giro | 9.15 | 500.05 | 20.0 | 0.0 | ScenePass 2.41 (118 draws), DepthPrepass 1.71 (107 draws), ShadowPass 1.67 (226 draws), PlanarReflectionCapturePass 1.08 (37 draws) |
| día subida a nubes | 8.74 | 486.0 | 20.0 | 0.0 | ScenePass 2.31 (116 draws), DepthPrepass 1.36 (105 draws), ShadowPass 1.32 (218 draws), PlanarReflectionCapturePass 1.15 (38 draws) |
| día picada | 11.61 | 552.0 | 21.0 | 0.0 | ScenePass 3.19 (122 draws), DepthPrepass 2.06 (110 draws), ShadowPass 1.94 (275 draws), PlanarReflectionCapturePass 1.42 (37 draws) |
| noche vuelo bajo | 10.54 | 328.0 | 23.0 | 0.0 | ScenePass 3.56 (139 draws), DepthPrepass 2.40 (126 draws), PlanarReflectionCapturePass 1.92 (48 draws), BloomPass 0.26 (12 draws) |
| noche giro | 8.81 | 307.0 | 20.0 | 0.0 | ScenePass 3.48 (128 draws), DepthPrepass 2.08 (117 draws), PlanarReflectionCapturePass 1.69 (45 draws), BloomPass 0.23 (12 draws) |
| noche subida a nubes | 7.53 | 279.0 | 20.0 | 0.0 | ScenePass 2.50 (115 draws), DepthPrepass 1.41 (104 draws), PlanarReflectionCapturePass 1.09 (42 draws), BloomPass 0.25 (12 draws) |
| noche picada | 9.97 | 310.0 | 21.0 | 0.0 | ScenePass 3.63 (132 draws), DepthPrepass 2.21 (120 draws), PlanarReflectionCapturePass 1.50 (43 draws), BloomPass 0.28 (12 draws) |

CPU (lógica, hilo principal) p95 escalada por núcleo: 
Ryzen 5 2600 2.77 ms · i5-8400 2.66 ms · i5-4460 3.22 ms
 (tope 4 ms).

## GPU

ms ocupada por cuadro en la RTX 5070 normalizada al reloj máximo (media / p95), y FPS estimados a 1080p con la escala de cada calidad usando el p95 (±25 %).

### día vuelo bajo — 5.01 / 6.21 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 31.0 ms (32) | 17.1 ms (58) | 10.6 ms (60 ✓) |
| RX 580 | 39.3 ms (25) | 21.7 ms (46) | 13.4 ms (60 ✓) |
| GTX 1660 | 46.1 ms (22) | 25.4 ms (39) | 15.7 ms (60 ✓) |
| GTX 1060 6 GB | 49.3 ms (20) | 27.2 ms (37) | 16.8 ms (59) |
| GTX 1650 | 73.0 ms (14) | 40.3 ms (25) | 24.9 ms (40) |
| GTX 1050 Ti | 94.8 ms (11) | 52.3 ms (19) | 32.3 ms (31) |
| Iris Xe 96 UE | 130.5 ms (8) | 72.0 ms (14) | 44.5 ms (22) |

### día giro — 7.87 / 11.93 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 59.5 ms (17) | 32.9 ms (30) | 20.3 ms (49) |
| RX 580 | 75.4 ms (13) | 41.6 ms (24) | 25.7 ms (39) |
| GTX 1660 | 88.4 ms (11) | 48.8 ms (20) | 30.2 ms (33) |
| GTX 1060 6 GB | 94.6 ms (11) | 52.2 ms (19) | 32.3 ms (31) |
| GTX 1650 | 140.2 ms (7) | 77.4 ms (13) | 47.8 ms (21) |
| GTX 1050 Ti | 181.9 ms (5) | 100.4 ms (10) | 62.1 ms (16) |
| Iris Xe 96 UE | 250.5 ms (4) | 138.3 ms (7) | 85.5 ms (12) |

### día subida a nubes — 11.42 / 14.32 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 71.4 ms (14) | 39.4 ms (25) | 24.4 ms (41) |
| RX 580 | 90.4 ms (11) | 49.9 ms (20) | 30.9 ms (32) |
| GTX 1660 | 106.1 ms (9) | 58.6 ms (17) | 36.2 ms (28) |
| GTX 1060 6 GB | 113.6 ms (9) | 62.7 ms (16) | 38.7 ms (26) |
| GTX 1650 | 168.3 ms (6) | 92.9 ms (11) | 57.4 ms (17) |
| GTX 1050 Ti | 218.3 ms (5) | 120.5 ms (8) | 74.5 ms (13) |
| Iris Xe 96 UE | 300.6 ms (3) | 165.9 ms (6) | 102.5 ms (10) |

### día picada — 4.87 / 8.45 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 42.2 ms (24) | 23.3 ms (43) | 14.4 ms (60 ✓) |
| RX 580 | 53.4 ms (19) | 29.5 ms (34) | 18.2 ms (55) |
| GTX 1660 | 62.6 ms (16) | 34.6 ms (29) | 21.4 ms (47) |
| GTX 1060 6 GB | 67.0 ms (15) | 37.0 ms (27) | 22.9 ms (44) |
| GTX 1650 | 99.3 ms (10) | 54.8 ms (18) | 33.9 ms (30) |
| GTX 1050 Ti | 128.9 ms (8) | 71.1 ms (14) | 44.0 ms (23) |
| Iris Xe 96 UE | 177.4 ms (6) | 97.9 ms (10) | 60.5 ms (17) |

### noche vuelo bajo — 4.46 / 5.58 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 27.8 ms (36) | 15.4 ms (60 ✓) | 9.5 ms (60 ✓) |
| RX 580 | 35.2 ms (28) | 19.5 ms (51) | 12.0 ms (60 ✓) |
| GTX 1660 | 41.4 ms (24) | 22.8 ms (44) | 14.1 ms (60 ✓) |
| GTX 1060 6 GB | 44.3 ms (23) | 24.4 ms (41) | 15.1 ms (60 ✓) |
| GTX 1650 | 65.6 ms (15) | 36.2 ms (28) | 22.4 ms (45) |
| GTX 1050 Ti | 85.1 ms (12) | 47.0 ms (21) | 29.0 ms (34) |
| Iris Xe 96 UE | 117.1 ms (9) | 64.7 ms (15) | 40.0 ms (25) |

### noche giro — 8.80 / 13.25 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 66.1 ms (15) | 36.5 ms (27) | 22.6 ms (44) |
| RX 580 | 83.7 ms (12) | 46.2 ms (22) | 28.6 ms (35) |
| GTX 1660 | 98.2 ms (10) | 54.2 ms (18) | 33.5 ms (30) |
| GTX 1060 6 GB | 105.1 ms (10) | 58.0 ms (17) | 35.9 ms (28) |
| GTX 1650 | 155.8 ms (6) | 86.0 ms (12) | 53.1 ms (19) |
| GTX 1050 Ti | 202.1 ms (5) | 111.6 ms (9) | 68.9 ms (15) |
| Iris Xe 96 UE | 278.3 ms (4) | 153.6 ms (7) | 94.9 ms (11) |

### noche subida a nubes — 8.88 / 12.79 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 63.8 ms (16) | 35.2 ms (28) | 21.8 ms (46) |
| RX 580 | 80.8 ms (12) | 44.6 ms (22) | 27.6 ms (36) |
| GTX 1660 | 94.8 ms (11) | 52.3 ms (19) | 32.3 ms (31) |
| GTX 1060 6 GB | 101.5 ms (10) | 56.0 ms (18) | 34.6 ms (29) |
| GTX 1650 | 150.3 ms (7) | 83.0 ms (12) | 51.3 ms (19) |
| GTX 1050 Ti | 195.0 ms (5) | 107.7 ms (9) | 66.5 ms (15) |
| Iris Xe 96 UE | 268.5 ms (4) | 148.2 ms (7) | 91.6 ms (11) |

### noche picada — 5.58 / 14.41 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 71.9 ms (14) | 39.7 ms (25) | 24.5 ms (41) |
| RX 580 | 91.0 ms (11) | 50.2 ms (20) | 31.1 ms (32) |
| GTX 1660 | 106.8 ms (9) | 59.0 ms (17) | 36.4 ms (27) |
| GTX 1060 6 GB | 114.3 ms (9) | 63.1 ms (16) | 39.0 ms (26) |
| GTX 1650 | 169.4 ms (6) | 93.5 ms (11) | 57.8 ms (17) |
| GTX 1050 Ti | 219.7 ms (5) | 121.3 ms (8) | 75.0 ms (13) |
| Iris Xe 96 UE | 302.5 ms (3) | 167.0 ms (6) | 103.2 ms (10) |

