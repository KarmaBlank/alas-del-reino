# Medición de rendimiento 2026-12-06T06:35:42.900607

Calidad **medium** (escala 0.70), ventana 1264×681, 12 hilos. GPU medida: RTX 5070 (reloj máx. 3090 MHz). Ver `docs/specs/rendimiento.md`.

## Cuadro y CPU por escenario

| Escenario | cuadros | p50 ms | p95 | p99 | máx | 1 % low FPS | tick p95 | laps p95 más caros |
|---|---|---|---|---|---|---|---|---|
| día vuelo bajo | 1500 | 16.7 | 18.8 | 26.4 | 35.5 | 33 | 2.44 | escenario 0.82, recursos 0.79, criaturas 0.46 |
| día giro | 360 | 16.7 | 17.3 | 19.2 | 22.3 | 49 | 1.75 | escenario 0.91, recursos 0.55, cielo+mar 0.30 |
| día subida a nubes | 1200 | 16.7 | 17.7 | 19.8 | 29.9 | 45 | 1.87 | escenario 0.82, recursos 0.44, cielo+mar 0.29 |
| día picada | 1140 | 16.7 | 18.2 | 21.5 | 24.9 | 43 | 2.37 | escenario 0.90, recursos 0.71, criaturas 0.38 |
| noche vuelo bajo | 1500 | 16.7 | 26.4 | 32.0 | 50.7 | 28 | 5.21 | escenario 1.82, recursos 1.27, criaturas 0.70 |
| noche giro | 360 | 16.7 | 26.9 | 34.7 | 42.6 | 26 | 4.24 | escenario 1.69, recursos 0.99, criaturas 0.60 |
| noche subida a nubes | 1200 | 16.7 | 23.9 | 32.0 | 37.1 | 29 | 3.68 | escenario 1.74, recursos 0.85, cielo+mar 0.51 |
| noche picada | 1139 | 16.7 | 26.4 | 31.5 | 51.2 | 27 | 5.14 | escenario 1.78, recursos 1.37, criaturas 0.66 |
| **todo** | 8399 | 16.7 | 22.8 | 29.9 | 51.2 | 30 | 3.59 | |

Flutter (FrameTiming): build p95 19.82 ms, raster p95 4.18 ms.

## Dibujo en la CPU (flutter_scene, p95 por cuadro)

| Escenario | render ms | draws | binds | pipelines nuevos | pases más caros (ms) |
|---|---|---|---|---|---|
| día vuelo bajo | 13.73 | 584.0 | 20.0 | 0.0 | ScenePass 3.94 (131 draws), DepthPrepass 2.84 (121 draws), ShadowPass 2.41 (300 draws), PlanarReflectionCapturePass 2.17 (43 draws) |
| día giro | 10.58 | 496.0 | 19.0 | 0.0 | ScenePass 2.96 (117 draws), ShadowPass 2.08 (227 draws), DepthPrepass 2.03 (107 draws), PlanarReflectionCapturePass 1.57 (37 draws) |
| día subida a nubes | 9.89 | 482.04999999999995 | 19.0 | 0.0 | ScenePass 2.79 (115 draws), ShadowPass 1.83 (218 draws), DepthPrepass 1.63 (105 draws), PlanarReflectionCapturePass 1.36 (38 draws) |
| día picada | 12.38 | 531.0 | 19.0 | 0.0 | ScenePass 3.65 (122 draws), DepthPrepass 2.46 (112 draws), ShadowPass 2.16 (270 draws), PlanarReflectionCapturePass 1.93 (38 draws) |
| noche vuelo bajo | 18.48 | 312.0 | 20.0 | 0.0 | ScenePass 6.84 (133 draws), DepthPrepass 5.19 (121 draws), PlanarReflectionCapturePass 3.77 (49 draws), BloomPass 0.52 (12 draws) |
| noche giro | 18.48 | 291.0 | 20.0 | 0.0 | ScenePass 7.04 (124 draws), DepthPrepass 4.04 (114 draws), PlanarReflectionCapturePass 2.40 (41 draws), BloomPass 0.54 (12 draws) |
| noche subida a nubes | 15.19 | 269.0 | 18.0 | 0.0 | ScenePass 6.13 (114 draws), DepthPrepass 3.02 (104 draws), PlanarReflectionCapturePass 2.19 (40 draws), BloomPass 0.59 (12 draws) |
| noche picada | 17.73 | 320.0 | 21.0 | 0.0 | ScenePass 6.78 (139 draws), DepthPrepass 4.99 (128 draws), PlanarReflectionCapturePass 3.13 (49 draws), BloomPass 0.61 (12 draws) |

CPU (lógica, hilo principal) p95 escalada por núcleo: 
Ryzen 5 2600 5.30 ms · i5-8400 5.10 ms · i5-4460 6.16 ms
 (tope 4 ms).

## GPU

ms ocupada por cuadro en la RTX 5070 normalizada al reloj máximo (media / p95), y FPS estimados a 1080p con la escala de cada calidad usando el p95 (±25 %).

### día vuelo bajo — 2.14 / 2.77 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 26.5 ms (38) | 13.8 ms (60 ✓) | 7.9 ms (60 ✓) |
| RX 580 | 33.6 ms (30) | 17.5 ms (57) | 10.0 ms (60 ✓) |
| GTX 1660 | 39.4 ms (25) | 20.6 ms (49) | 11.7 ms (60 ✓) |
| GTX 1060 6 GB | 42.1 ms (24) | 22.0 ms (45) | 12.5 ms (60 ✓) |
| GTX 1650 | 62.4 ms (16) | 32.6 ms (31) | 18.6 ms (54) |
| GTX 1050 Ti | 81.0 ms (12) | 42.3 ms (24) | 24.1 ms (41) |
| Iris Xe 96 UE | 111.5 ms (9) | 58.3 ms (17) | 33.2 ms (30) |

### día giro — 1.98 / 2.27 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 21.7 ms (46) | 11.3 ms (60 ✓) | 6.5 ms (60 ✓) |
| RX 580 | 27.5 ms (36) | 14.3 ms (60 ✓) | 8.2 ms (60 ✓) |
| GTX 1660 | 32.2 ms (31) | 16.8 ms (59) | 9.6 ms (60 ✓) |
| GTX 1060 6 GB | 34.5 ms (29) | 18.0 ms (56) | 10.3 ms (60 ✓) |
| GTX 1650 | 51.1 ms (20) | 26.7 ms (37) | 15.2 ms (60 ✓) |
| GTX 1050 Ti | 66.3 ms (15) | 34.6 ms (29) | 19.7 ms (51) |
| Iris Xe 96 UE | 91.3 ms (11) | 47.7 ms (21) | 27.2 ms (37) |

### día subida a nubes — 1.60 / 1.92 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 18.4 ms (54) | 9.6 ms (60 ✓) | 5.5 ms (60 ✓) |
| RX 580 | 23.2 ms (43) | 12.1 ms (60 ✓) | 6.9 ms (60 ✓) |
| GTX 1660 | 27.3 ms (37) | 14.3 ms (60 ✓) | 8.1 ms (60 ✓) |
| GTX 1060 6 GB | 29.2 ms (34) | 15.2 ms (60 ✓) | 8.7 ms (60 ✓) |
| GTX 1650 | 43.3 ms (23) | 22.6 ms (44) | 12.9 ms (60 ✓) |
| GTX 1050 Ti | 56.1 ms (18) | 29.3 ms (34) | 16.7 ms (60) |
| Iris Xe 96 UE | 77.3 ms (13) | 40.4 ms (25) | 23.0 ms (43) |

### día picada — 1.85 / 2.19 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 20.9 ms (48) | 10.9 ms (60 ✓) | 6.2 ms (60 ✓) |
| RX 580 | 26.5 ms (38) | 13.9 ms (60 ✓) | 7.9 ms (60 ✓) |
| GTX 1660 | 31.1 ms (32) | 16.3 ms (60 ✓) | 9.3 ms (60 ✓) |
| GTX 1060 6 GB | 33.3 ms (30) | 17.4 ms (57) | 9.9 ms (60 ✓) |
| GTX 1650 | 49.3 ms (20) | 25.8 ms (39) | 14.7 ms (60 ✓) |
| GTX 1050 Ti | 64.0 ms (16) | 33.4 ms (30) | 19.1 ms (52) |
| Iris Xe 96 UE | 88.1 ms (11) | 46.0 ms (22) | 26.2 ms (38) |

### noche vuelo bajo — 0.71 / 0.90 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 8.6 ms (60 ✓) | 4.5 ms (60 ✓) | 2.6 ms (60 ✓) |
| RX 580 | 10.9 ms (60 ✓) | 5.7 ms (60 ✓) | 3.3 ms (60 ✓) |
| GTX 1660 | 12.8 ms (60 ✓) | 6.7 ms (60 ✓) | 3.8 ms (60 ✓) |
| GTX 1060 6 GB | 13.7 ms (60 ✓) | 7.2 ms (60 ✓) | 4.1 ms (60 ✓) |
| GTX 1650 | 20.3 ms (49) | 10.6 ms (60 ✓) | 6.0 ms (60 ✓) |
| GTX 1050 Ti | 26.4 ms (38) | 13.8 ms (60 ✓) | 7.8 ms (60 ✓) |
| Iris Xe 96 UE | 36.3 ms (28) | 19.0 ms (53) | 10.8 ms (60 ✓) |

### noche giro — 0.73 / 0.92 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 8.8 ms (60 ✓) | 4.6 ms (60 ✓) | 2.6 ms (60 ✓) |
| RX 580 | 11.1 ms (60 ✓) | 5.8 ms (60 ✓) | 3.3 ms (60 ✓) |
| GTX 1660 | 13.1 ms (60 ✓) | 6.8 ms (60 ✓) | 3.9 ms (60 ✓) |
| GTX 1060 6 GB | 14.0 ms (60 ✓) | 7.3 ms (60 ✓) | 4.2 ms (60 ✓) |
| GTX 1650 | 20.7 ms (48) | 10.8 ms (60 ✓) | 6.2 ms (60 ✓) |
| GTX 1050 Ti | 26.9 ms (37) | 14.0 ms (60 ✓) | 8.0 ms (60 ✓) |
| Iris Xe 96 UE | 37.0 ms (27) | 19.3 ms (52) | 11.0 ms (60 ✓) |

### noche subida a nubes — 0.74 / 1.06 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 10.2 ms (60 ✓) | 5.3 ms (60 ✓) | 3.0 ms (60 ✓) |
| RX 580 | 12.9 ms (60 ✓) | 6.7 ms (60 ✓) | 3.8 ms (60 ✓) |
| GTX 1660 | 15.1 ms (60 ✓) | 7.9 ms (60 ✓) | 4.5 ms (60 ✓) |
| GTX 1060 6 GB | 16.1 ms (60 ✓) | 8.4 ms (60 ✓) | 4.8 ms (60 ✓) |
| GTX 1650 | 23.9 ms (42) | 12.5 ms (60 ✓) | 7.1 ms (60 ✓) |
| GTX 1050 Ti | 31.0 ms (32) | 16.2 ms (60 ✓) | 9.2 ms (60 ✓) |
| Iris Xe 96 UE | 42.7 ms (23) | 22.3 ms (45) | 12.7 ms (60 ✓) |

### noche picada — 0.70 / 0.95 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 9.0 ms (60 ✓) | 4.7 ms (60 ✓) | 2.7 ms (60 ✓) |
| RX 580 | 11.5 ms (60 ✓) | 6.0 ms (60 ✓) | 3.4 ms (60 ✓) |
| GTX 1660 | 13.4 ms (60 ✓) | 7.0 ms (60 ✓) | 4.0 ms (60 ✓) |
| GTX 1060 6 GB | 14.4 ms (60 ✓) | 7.5 ms (60 ✓) | 4.3 ms (60 ✓) |
| GTX 1650 | 21.3 ms (47) | 11.1 ms (60 ✓) | 6.3 ms (60 ✓) |
| GTX 1050 Ti | 27.7 ms (36) | 14.4 ms (60 ✓) | 8.2 ms (60 ✓) |
| Iris Xe 96 UE | 38.1 ms (26) | 19.9 ms (50) | 11.3 ms (60 ✓) |

