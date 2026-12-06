# Medición de rendimiento 2026-12-06T06:39:45.465427

Calidad **medium** (escala 0.70), ventana 1264×681, 12 hilos. GPU medida: RTX 5070 (reloj máx. 3090 MHz). Ver `docs/specs/rendimiento.md`.

## Cuadro y CPU por escenario

| Escenario | cuadros | p50 ms | p95 | p99 | máx | 1 % low FPS | tick p95 | laps p95 más caros |
|---|---|---|---|---|---|---|---|---|
| día vuelo bajo | 1500 | 16.7 | 25.9 | 31.9 | 53.8 | 27 | 3.87 | escenario 1.47, recursos 1.14, criaturas 0.65 |
| día giro | 360 | 16.7 | 22.8 | 32.0 | 48.7 | 26 | 3.74 | escenario 1.36, recursos 0.98, cielo+mar 0.57 |
| día subida a nubes | 1200 | 16.7 | 22.3 | 28.4 | 39.5 | 32 | 3.24 | escenario 1.49, recursos 0.70, cielo+mar 0.52 |
| día picada | 1140 | 16.7 | 26.9 | 35.5 | 45.1 | 26 | 4.52 | escenario 1.65, recursos 1.31, criaturas 0.69 |
| noche vuelo bajo | 1500 | 16.7 | 26.9 | 33.5 | 40.6 | 28 | 5.29 | escenario 1.72, recursos 1.57, criaturas 0.85 |
| noche giro | 360 | 16.7 | 21.8 | 31.7 | 36.6 | 29 | 4.22 | escenario 1.58, recursos 1.03, cielo+mar 0.62 |
| noche subida a nubes | 1200 | 16.7 | 20.3 | 25.4 | 42.1 | 32 | 3.45 | escenario 1.55, recursos 0.73, cielo+mar 0.54 |
| noche picada | 1139 | 16.7 | 24.9 | 30.8 | 39.6 | 30 | 4.70 | escenario 1.77, recursos 1.31, criaturas 0.86 |
| **todo** | 8399 | 16.7 | 24.8 | 31.9 | 53.8 | 28 | 4.31 | |

Flutter (FrameTiming): build p95 21.75 ms, raster p95 4.07 ms.

## Dibujo en la CPU (flutter_scene, p95 por cuadro)

| Escenario | render ms | draws | binds | pipelines nuevos | pases más caros (ms) |
|---|---|---|---|---|---|
| día vuelo bajo | 18.21 | 540.0 | 12.0 | 0.0 | ScenePass 7.10 (129 draws), DepthPrepass 4.97 (120 draws), ShadowPass 4.60 (301 draws), BloomPass 0.60 (12 draws) |
| día giro | 15.41 | 463.0 | 11.0 | 0.0 | ScenePass 5.28 (116 draws), ShadowPass 3.88 (234 draws), DepthPrepass 3.75 (107 draws), BloomPass 0.54 (12 draws) |
| día subida a nubes | 14.38 | 446.0 | 11.0 | 0.0 | ScenePass 5.32 (112 draws), DepthPrepass 3.18 (103 draws), ShadowPass 2.99 (221 draws), BloomPass 0.58 (12 draws) |
| día picada | 18.08 | 518.05 | 12.0 | 0.0 | ScenePass 6.24 (120 draws), ShadowPass 4.39 (293 draws), DepthPrepass 4.24 (111 draws), BloomPass 0.63 (12 draws) |
| noche vuelo bajo | 17.61 | 289.0 | 12.0 | 0.0 | ScenePass 7.72 (143 draws), DepthPrepass 5.21 (134 draws), BloomPass 0.57 (12 draws), ResolvePass 0.05 (1 draws) |
| noche giro | 14.36 | 255.05 | 12.0 | 0.0 | ScenePass 6.97 (126 draws), DepthPrepass 4.13 (117 draws), BloomPass 0.55 (12 draws), ResolvePass 0.05 (1 draws) |
| noche subida a nubes | 11.46 | 228.0 | 11.0 | 0.0 | ScenePass 4.71 (112 draws), DepthPrepass 3.18 (103 draws), BloomPass 0.55 (12 draws), ResolvePass 0.07 (1 draws) |
| noche picada | 15.74 | 262.0 | 11.0 | 0.0 | ScenePass 7.11 (129 draws), DepthPrepass 4.81 (121 draws), BloomPass 0.57 (12 draws), ResolvePass 0.06 (1 draws) |

CPU (lógica, hilo principal) p95 escalada por núcleo: 
Ryzen 5 2600 6.35 ms · i5-8400 6.11 ms · i5-4460 7.39 ms
 (tope 4 ms).

## GPU

ms ocupada por cuadro en la RTX 5070 normalizada al reloj máximo (media / p95), y FPS estimados a 1080p con la escala de cada calidad usando el p95 (±25 %).

### día vuelo bajo — 1.39 / 1.86 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 17.7 ms (56) | 9.3 ms (60 ✓) | 5.3 ms (60 ✓) |
| RX 580 | 22.5 ms (45) | 11.7 ms (60 ✓) | 6.7 ms (60 ✓) |
| GTX 1660 | 26.3 ms (38) | 13.8 ms (60 ✓) | 7.8 ms (60 ✓) |
| GTX 1060 6 GB | 28.2 ms (35) | 14.7 ms (60 ✓) | 8.4 ms (60 ✓) |
| GTX 1650 | 41.8 ms (24) | 21.8 ms (46) | 12.4 ms (60 ✓) |
| GTX 1050 Ti | 54.2 ms (18) | 28.3 ms (35) | 16.1 ms (60 ✓) |
| Iris Xe 96 UE | 74.6 ms (13) | 39.0 ms (26) | 22.2 ms (45) |

### día giro — 3.94 / 6.14 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 58.7 ms (17) | 30.6 ms (33) | 17.5 ms (57) |
| RX 580 | 74.3 ms (13) | 38.8 ms (26) | 22.1 ms (45) |
| GTX 1660 | 87.2 ms (11) | 45.5 ms (22) | 25.9 ms (39) |
| GTX 1060 6 GB | 93.3 ms (11) | 48.7 ms (21) | 27.8 ms (36) |
| GTX 1650 | 138.2 ms (7) | 72.2 ms (14) | 41.1 ms (24) |
| GTX 1050 Ti | 179.3 ms (6) | 93.7 ms (11) | 53.4 ms (19) |
| Iris Xe 96 UE | 246.9 ms (4) | 129.0 ms (8) | 73.5 ms (14) |

### día subida a nubes — 4.47 / 6.76 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 64.6 ms (15) | 33.7 ms (30) | 19.2 ms (52) |
| RX 580 | 81.8 ms (12) | 42.7 ms (23) | 24.3 ms (41) |
| GTX 1660 | 96.0 ms (10) | 50.1 ms (20) | 28.6 ms (35) |
| GTX 1060 6 GB | 102.7 ms (10) | 53.6 ms (19) | 30.6 ms (33) |
| GTX 1650 | 152.2 ms (7) | 79.5 ms (13) | 45.3 ms (22) |
| GTX 1050 Ti | 197.4 ms (5) | 103.1 ms (10) | 58.8 ms (17) |
| Iris Xe 96 UE | 271.8 ms (4) | 142.0 ms (7) | 80.9 ms (12) |

### día picada — 1.93 / 5.10 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 48.7 ms (21) | 25.4 ms (39) | 14.5 ms (60 ✓) |
| RX 580 | 61.7 ms (16) | 32.2 ms (31) | 18.3 ms (54) |
| GTX 1660 | 72.3 ms (14) | 37.8 ms (26) | 21.5 ms (46) |
| GTX 1060 6 GB | 77.4 ms (13) | 40.4 ms (25) | 23.0 ms (43) |
| GTX 1650 | 114.7 ms (9) | 59.9 ms (17) | 34.1 ms (29) |
| GTX 1050 Ti | 148.8 ms (7) | 77.7 ms (13) | 44.3 ms (23) |
| Iris Xe 96 UE | 204.9 ms (5) | 107.0 ms (9) | 61.0 ms (16) |

### noche vuelo bajo — 1.04 / 1.42 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 13.6 ms (60 ✓) | 7.1 ms (60 ✓) | 4.0 ms (60 ✓) |
| RX 580 | 17.2 ms (58) | 9.0 ms (60 ✓) | 5.1 ms (60 ✓) |
| GTX 1660 | 20.1 ms (50) | 10.5 ms (60 ✓) | 6.0 ms (60 ✓) |
| GTX 1060 6 GB | 21.5 ms (46) | 11.3 ms (60 ✓) | 6.4 ms (60 ✓) |
| GTX 1650 | 31.9 ms (31) | 16.7 ms (60) | 9.5 ms (60 ✓) |
| GTX 1050 Ti | 41.4 ms (24) | 21.6 ms (46) | 12.3 ms (60 ✓) |
| Iris Xe 96 UE | 57.0 ms (18) | 29.8 ms (34) | 17.0 ms (59) |

### noche giro — 2.07 / 4.04 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 38.6 ms (26) | 20.2 ms (50) | 11.5 ms (60 ✓) |
| RX 580 | 48.9 ms (20) | 25.5 ms (39) | 14.5 ms (60 ✓) |
| GTX 1660 | 57.3 ms (17) | 30.0 ms (33) | 17.1 ms (59) |
| GTX 1060 6 GB | 61.4 ms (16) | 32.1 ms (31) | 18.3 ms (55) |
| GTX 1650 | 90.9 ms (11) | 47.5 ms (21) | 27.1 ms (37) |
| GTX 1050 Ti | 118.0 ms (8) | 61.6 ms (16) | 35.1 ms (28) |
| Iris Xe 96 UE | 162.4 ms (6) | 84.9 ms (12) | 48.3 ms (21) |

### noche subida a nubes — 2.18 / 4.70 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 44.9 ms (22) | 23.5 ms (43) | 13.4 ms (60 ✓) |
| RX 580 | 56.9 ms (18) | 29.7 ms (34) | 16.9 ms (59) |
| GTX 1660 | 66.7 ms (15) | 34.8 ms (29) | 19.9 ms (50) |
| GTX 1060 6 GB | 71.4 ms (14) | 37.3 ms (27) | 21.2 ms (47) |
| GTX 1650 | 105.8 ms (9) | 55.3 ms (18) | 31.5 ms (32) |
| GTX 1050 Ti | 137.2 ms (7) | 71.7 ms (14) | 40.8 ms (24) |
| Iris Xe 96 UE | 189.0 ms (5) | 98.7 ms (10) | 56.2 ms (18) |

### noche picada — 1.52 / 4.16 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 39.8 ms (25) | 20.8 ms (48) | 11.8 ms (60 ✓) |
| RX 580 | 50.3 ms (20) | 26.3 ms (38) | 15.0 ms (60 ✓) |
| GTX 1660 | 59.1 ms (17) | 30.9 ms (32) | 17.6 ms (57) |
| GTX 1060 6 GB | 63.2 ms (16) | 33.0 ms (30) | 18.8 ms (53) |
| GTX 1650 | 93.7 ms (11) | 48.9 ms (20) | 27.9 ms (36) |
| GTX 1050 Ti | 121.5 ms (8) | 63.5 ms (16) | 36.2 ms (28) |
| Iris Xe 96 UE | 167.3 ms (6) | 87.4 ms (11) | 49.8 ms (20) |

