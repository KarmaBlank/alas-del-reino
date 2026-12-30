# Medición de rendimiento 2026-12-06T18:48:27.582548

Calidad **medium** (escala 0.70), ventana 1264×681, 12 hilos. GPU medida: RTX 5070 (reloj máx. 3090 MHz). Ver `docs/specs/rendimiento.md`.

## Cuadro y CPU por escenario

| Escenario | cuadros | p50 ms | p95 | p99 | máx | 1 % low FPS | tick p95 | laps p95 más caros |
|---|---|---|---|---|---|---|---|---|
| día vuelo bajo | 1500 | 16.7 | 19.9 | 24.2 | 34.3 | 37 | 2.74 | escenario 0.84, recursos 0.72, criaturas 0.66 |
| día giro | 360 | 16.7 | 18.0 | 21.2 | 22.5 | 46 | 2.10 | escenario 0.99, recursos 0.52, criaturas 0.37 |
| día subida a nubes | 1200 | 16.7 | 18.0 | 23.1 | 29.3 | 40 | 1.97 | escenario 0.85, recursos 0.41, cielo+mar 0.28 |
| día picada | 1140 | 16.7 | 19.5 | 24.0 | 34.9 | 37 | 2.63 | escenario 0.98, recursos 0.66, criaturas 0.56 |
| noche vuelo bajo | 1500 | 16.7 | 18.7 | 22.9 | 29.6 | 40 | 2.47 | escenario 1.00, recursos 0.67, criaturas 0.53 |
| noche giro | 360 | 16.7 | 21.1 | 26.8 | 30.8 | 35 | 3.42 | escenario 1.38, recursos 0.70, cielo+mar 0.35 |
| noche subida a nubes | 1200 | 16.7 | 17.9 | 20.0 | 38.0 | 41 | 2.22 | escenario 1.08, recursos 0.45, cielo+mar 0.33 |
| noche picada | 1139 | 16.7 | 20.0 | 25.0 | 36.0 | 37 | 2.82 | escenario 1.04, recursos 0.73, criaturas 0.47 |
| **todo** | 8399 | 16.7 | 19.0 | 23.6 | 38.0 | 38 | 2.47 | |

Flutter (FrameTiming): build p95 16.72 ms, raster p95 3.14 ms.

## Dibujo en la CPU (flutter_scene, p95 por cuadro)

| Escenario | render ms | draws | binds | pipelines nuevos | pases más caros (ms) |
|---|---|---|---|---|---|
| día vuelo bajo | 12.57 | 601.0999999999999 | 21.0 | 0.0 | ScenePass 3.57 (133 draws), DepthPrepass 2.55 (121 draws), ShadowPass 2.24 (306 draws), PlanarReflectionCapturePass 1.93 (40 draws) |
| día giro | 9.76 | 515.0 | 19.0 | 0.0 | ScenePass 2.80 (119 draws), ShadowPass 1.92 (239 draws), DepthPrepass 1.54 (109 draws), PlanarReflectionCapturePass 1.35 (37 draws) |
| día subida a nubes | 10.02 | 498.0 | 19.0 | 0.0 | ScenePass 2.59 (119 draws), ShadowPass 1.79 (222 draws), DepthPrepass 1.56 (109 draws), PlanarReflectionCapturePass 1.46 (38 draws) |
| día picada | 12.29 | 558.0 | 20.0 | 0.0 | ScenePass 3.53 (118 draws), DepthPrepass 1.98 (108 draws), ShadowPass 1.94 (284 draws), PlanarReflectionCapturePass 1.55 (36 draws) |
| noche vuelo bajo | 11.02 | 312.0 | 21.0 | 0.0 | ScenePass 3.81 (128 draws), DepthPrepass 2.38 (118 draws), PlanarReflectionCapturePass 1.80 (49 draws), BloomPass 0.34 (12 draws) |
| noche giro | 12.55 | 297.0 | 21.0 | 0.0 | ScenePass 3.83 (124 draws), DepthPrepass 2.63 (113 draws), PlanarReflectionCapturePass 1.82 (45 draws), BloomPass 0.38 (12 draws) |
| noche subida a nubes | 7.90 | 270.0 | 20.0 | 0.0 | ScenePass 2.55 (111 draws), DepthPrepass 1.71 (100 draws), PlanarReflectionCapturePass 1.22 (43 draws), BloomPass 0.30 (12 draws) |
| noche picada | 11.67 | 307.0 | 21.0 | 0.0 | ScenePass 4.18 (129 draws), DepthPrepass 2.60 (118 draws), PlanarReflectionCapturePass 1.88 (45 draws), BloomPass 0.32 (12 draws) |

CPU (lógica, hilo principal) p95 escalada por núcleo: 
Ryzen 5 2600 3.63 ms · i5-8400 3.49 ms · i5-4460 4.23 ms
 (tope 4 ms).

## GPU

ms ocupada por cuadro en la RTX 5070 normalizada al reloj máximo (media / p95), y FPS estimados a 1080p con la escala de cada calidad usando el p95 (±25 %).

### día vuelo bajo — 2.37 / 3.14 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 30.0 ms (33) | 15.7 ms (60 ✓) | 8.9 ms (60 ✓) |
| RX 580 | 38.0 ms (26) | 19.9 ms (50) | 11.3 ms (60 ✓) |
| GTX 1660 | 44.6 ms (22) | 23.3 ms (43) | 13.3 ms (60 ✓) |
| GTX 1060 6 GB | 47.7 ms (21) | 24.9 ms (40) | 14.2 ms (60 ✓) |
| GTX 1650 | 70.7 ms (14) | 36.9 ms (27) | 21.0 ms (48) |
| GTX 1050 Ti | 91.7 ms (11) | 47.9 ms (21) | 27.3 ms (37) |
| Iris Xe 96 UE | 126.3 ms (8) | 66.0 ms (15) | 37.6 ms (27) |

### día giro — 3.18 / 3.95 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 37.7 ms (27) | 19.7 ms (51) | 11.2 ms (60 ✓) |
| RX 580 | 47.8 ms (21) | 24.9 ms (40) | 14.2 ms (60 ✓) |
| GTX 1660 | 56.0 ms (18) | 29.3 ms (34) | 16.7 ms (60) |
| GTX 1060 6 GB | 60.0 ms (17) | 31.3 ms (32) | 17.8 ms (56) |
| GTX 1650 | 88.8 ms (11) | 46.4 ms (22) | 26.4 ms (38) |
| GTX 1050 Ti | 115.3 ms (9) | 60.2 ms (17) | 34.3 ms (29) |
| Iris Xe 96 UE | 158.7 ms (6) | 82.9 ms (12) | 47.2 ms (21) |

### día subida a nubes — 3.08 / 3.62 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 34.6 ms (29) | 18.1 ms (55) | 10.3 ms (60 ✓) |
| RX 580 | 43.8 ms (23) | 22.9 ms (44) | 13.0 ms (60 ✓) |
| GTX 1660 | 51.4 ms (19) | 26.8 ms (37) | 15.3 ms (60 ✓) |
| GTX 1060 6 GB | 55.0 ms (18) | 28.7 ms (35) | 16.4 ms (60 ✓) |
| GTX 1650 | 81.5 ms (12) | 42.5 ms (24) | 24.2 ms (41) |
| GTX 1050 Ti | 105.7 ms (9) | 55.2 ms (18) | 31.5 ms (32) |
| Iris Xe 96 UE | 145.5 ms (7) | 76.0 ms (13) | 43.3 ms (23) |

### día picada — 2.67 / 3.96 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 37.8 ms (26) | 19.7 ms (51) | 11.3 ms (60 ✓) |
| RX 580 | 47.9 ms (21) | 25.0 ms (40) | 14.2 ms (60 ✓) |
| GTX 1660 | 56.2 ms (18) | 29.3 ms (34) | 16.7 ms (60) |
| GTX 1060 6 GB | 60.1 ms (17) | 31.4 ms (32) | 17.9 ms (56) |
| GTX 1650 | 89.0 ms (11) | 46.5 ms (21) | 26.5 ms (38) |
| GTX 1050 Ti | 115.5 ms (9) | 60.3 ms (17) | 34.4 ms (29) |
| Iris Xe 96 UE | 159.0 ms (6) | 83.1 ms (12) | 47.3 ms (21) |

### noche vuelo bajo — 1.60 / 1.94 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 18.6 ms (54) | 9.7 ms (60 ✓) | 5.5 ms (60 ✓) |
| RX 580 | 23.5 ms (43) | 12.3 ms (60 ✓) | 7.0 ms (60 ✓) |
| GTX 1660 | 27.6 ms (36) | 14.4 ms (60 ✓) | 8.2 ms (60 ✓) |
| GTX 1060 6 GB | 29.5 ms (34) | 15.4 ms (60 ✓) | 8.8 ms (60 ✓) |
| GTX 1650 | 43.7 ms (23) | 22.8 ms (44) | 13.0 ms (60 ✓) |
| GTX 1050 Ti | 56.7 ms (18) | 29.6 ms (34) | 16.9 ms (59) |
| Iris Xe 96 UE | 78.1 ms (13) | 40.8 ms (25) | 23.2 ms (43) |

### noche giro — 1.84 / 2.22 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 21.2 ms (47) | 11.1 ms (60 ✓) | 6.3 ms (60 ✓) |
| RX 580 | 26.8 ms (37) | 14.0 ms (60 ✓) | 8.0 ms (60 ✓) |
| GTX 1660 | 31.5 ms (32) | 16.5 ms (60 ✓) | 9.4 ms (60 ✓) |
| GTX 1060 6 GB | 33.7 ms (30) | 17.6 ms (57) | 10.0 ms (60 ✓) |
| GTX 1650 | 50.0 ms (20) | 26.1 ms (38) | 14.9 ms (60 ✓) |
| GTX 1050 Ti | 64.8 ms (15) | 33.9 ms (30) | 19.3 ms (52) |
| Iris Xe 96 UE | 89.2 ms (11) | 46.6 ms (21) | 26.6 ms (38) |

### noche subida a nubes — 1.55 / 2.14 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 20.4 ms (49) | 10.7 ms (60 ✓) | 6.1 ms (60 ✓) |
| RX 580 | 25.8 ms (39) | 13.5 ms (60 ✓) | 7.7 ms (60 ✓) |
| GTX 1660 | 30.3 ms (33) | 15.8 ms (60 ✓) | 9.0 ms (60 ✓) |
| GTX 1060 6 GB | 32.4 ms (31) | 17.0 ms (59) | 9.7 ms (60 ✓) |
| GTX 1650 | 48.1 ms (21) | 25.1 ms (40) | 14.3 ms (60 ✓) |
| GTX 1050 Ti | 62.4 ms (16) | 32.6 ms (31) | 18.6 ms (54) |
| Iris Xe 96 UE | 85.9 ms (12) | 44.9 ms (22) | 25.6 ms (39) |

### noche picada — 1.73 / 2.20 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 21.0 ms (48) | 11.0 ms (60 ✓) | 6.3 ms (60 ✓) |
| RX 580 | 26.6 ms (38) | 13.9 ms (60 ✓) | 7.9 ms (60 ✓) |
| GTX 1660 | 31.3 ms (32) | 16.3 ms (60 ✓) | 9.3 ms (60 ✓) |
| GTX 1060 6 GB | 33.4 ms (30) | 17.5 ms (57) | 10.0 ms (60 ✓) |
| GTX 1650 | 49.6 ms (20) | 25.9 ms (39) | 14.8 ms (60 ✓) |
| GTX 1050 Ti | 64.3 ms (16) | 33.6 ms (30) | 19.1 ms (52) |
| Iris Xe 96 UE | 88.5 ms (11) | 46.2 ms (22) | 26.3 ms (38) |

