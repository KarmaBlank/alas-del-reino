# Medición de rendimiento 2026-12-05T23:17:47.809324

Calidad **high** (escala 1.00), ventana 1264×681, 12 hilos. GPU medida: RTX 5070 (reloj máx. 3090 MHz). Ver `docs/specs/rendimiento.md`.

## Cuadro y CPU por escenario

| Escenario | cuadros | p50 ms | p95 | p99 | máx | 1 % low FPS | tick p95 | laps p95 más caros |
|---|---|---|---|---|---|---|---|---|
| día vuelo bajo | 1500 | 20.0 | 28.4 | 33.0 | 42.2 | 28 | 5.07 | criaturas 2.18, cielo+mar 2.13, plumas 0.37 |
| día giro | 360 | 16.9 | 25.6 | 28.9 | 33.5 | 31 | 4.38 | cielo+mar 2.15, criaturas 1.85, plumas 0.37 |
| día subida a nubes | 1200 | 16.8 | 24.1 | 28.6 | 42.8 | 31 | 4.41 | cielo+mar 2.08, criaturas 1.84, plumas 0.33 |
| día picada | 1140 | 20.3 | 29.1 | 35.6 | 55.3 | 24 | 5.19 | criaturas 2.24, plumas 0.36, recursos 0.35 |
| noche vuelo bajo | 1500 | 16.9 | 26.4 | 30.7 | 44.2 | 29 | 5.05 | criaturas 2.28, recursos 0.37, plumas 0.29 |
| noche giro | 360 | 16.8 | 24.5 | 29.4 | 31.7 | 32 | 4.63 | cielo+mar 3.07, criaturas 2.03, recursos 0.29 |
| noche subida a nubes | 1200 | 16.7 | 21.6 | 25.8 | 32.8 | 36 | 4.49 | criaturas 2.28, cielo+mar 2.26, recursos 0.26 |
| noche picada | 1139 | 16.7 | 23.6 | 27.2 | 37.0 | 34 | 4.53 | criaturas 1.86, plumas 0.32, recursos 0.26 |
| **todo** | 8399 | 17.0 | 26.7 | 31.5 | 55.3 | 29 | 4.73 | |

Flutter (FrameTiming): build p95 25.34 ms, raster p95 2.61 ms.

## Dibujo en la CPU (flutter_scene, p95 por cuadro)

| Escenario | render ms | draws | binds | pipelines nuevos | pases más caros (ms) |
|---|---|---|---|---|---|
| día vuelo bajo | 24.02 | 1624.0 | 26.0 | 0.0 | ShadowPass 9.13 (818 draws), ScenePass 7.60 (310 draws), PlanarReflectionCapturePass 6.26 (204 draws), DepthPrepass 4.27 (293 draws) |
| día giro | 20.14 | 1509.1 | 25.0 | 0.0 | ShadowPass 8.07 (783 draws), ScenePass 5.84 (291 draws), PlanarReflectionCapturePass 5.34 (197 draws), DepthPrepass 3.13 (275 draws) |
| día subida a nubes | 18.92 | 1542.05 | 26.0 | 0.0 | ShadowPass 7.28 (789 draws), ScenePass 6.24 (295 draws), PlanarReflectionCapturePass 4.11 (192 draws), DepthPrepass 2.67 (279 draws) |
| día picada | 24.92 | 1814.1999999999998 | 24.0 | 0.0 | ShadowPass 10.43 (951 draws), ScenePass 7.03 (332 draws), PlanarReflectionCapturePass 6.93 (231 draws), DepthPrepass 3.90 (315 draws) |
| noche vuelo bajo | 21.50 | 881.05 | 23.0 | 0.0 | ScenePass 10.06 (331 draws), PlanarReflectionCapturePass 7.61 (226 draws), DepthPrepass 7.41 (315 draws), BloomPass 0.43 (12 draws) |
| noche giro | 20.63 | 873.05 | 23.0 | 0.0 | ScenePass 7.93 (327 draws), PlanarReflectionCapturePass 7.50 (222 draws), DepthPrepass 7.12 (311 draws), BloomPass 0.38 (12 draws) |
| noche subida a nubes | 16.64 | 849.0 | 22.0 | 0.0 | ScenePass 7.27 (324 draws), PlanarReflectionCapturePass 4.98 (220 draws), DepthPrepass 3.43 (308 draws), BloomPass 0.40 (12 draws) |
| noche picada | 18.57 | 779.0 | 23.0 | 0.0 | ScenePass 8.53 (291 draws), PlanarReflectionCapturePass 6.08 (202 draws), DepthPrepass 4.44 (275 draws), BloomPass 0.43 (12 draws) |

CPU (lógica, hilo principal) p95 escalada por núcleo: 
Ryzen 5 2600 6.97 ms · i5-8400 6.70 ms · i5-4460 8.11 ms
 (tope 4 ms).

## GPU

ms ocupada por cuadro en la RTX 5070 normalizada al reloj máximo (media / p95), y FPS estimados a 1080p con la escala de cada calidad usando el p95 (±25 %).

### día vuelo bajo — 6.40 / 7.61 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 38.0 ms (26) | 21.0 ms (48) | 13.0 ms (60 ✓) |
| RX 580 | 48.1 ms (21) | 26.5 ms (38) | 16.4 ms (60 ✓) |
| GTX 1660 | 56.4 ms (18) | 31.1 ms (32) | 19.2 ms (52) |
| GTX 1060 6 GB | 60.4 ms (17) | 33.3 ms (30) | 20.6 ms (49) |
| GTX 1650 | 89.5 ms (11) | 49.4 ms (20) | 30.5 ms (33) |
| GTX 1050 Ti | 116.1 ms (9) | 64.1 ms (16) | 39.6 ms (25) |
| Iris Xe 96 UE | 159.8 ms (6) | 88.2 ms (11) | 54.5 ms (18) |

### día giro — 6.70 / 8.05 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 40.2 ms (25) | 22.2 ms (45) | 13.7 ms (60 ✓) |
| RX 580 | 50.9 ms (20) | 28.1 ms (36) | 17.4 ms (58) |
| GTX 1660 | 59.7 ms (17) | 32.9 ms (30) | 20.4 ms (49) |
| GTX 1060 6 GB | 63.9 ms (16) | 35.3 ms (28) | 21.8 ms (46) |
| GTX 1650 | 94.6 ms (11) | 52.2 ms (19) | 32.3 ms (31) |
| GTX 1050 Ti | 122.8 ms (8) | 67.8 ms (15) | 41.9 ms (24) |
| Iris Xe 96 UE | 169.1 ms (6) | 93.3 ms (11) | 57.7 ms (17) |

### día subida a nubes — 7.19 / 11.06 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 55.2 ms (18) | 30.5 ms (33) | 18.8 ms (53) |
| RX 580 | 69.9 ms (14) | 38.6 ms (26) | 23.8 ms (42) |
| GTX 1660 | 82.0 ms (12) | 45.2 ms (22) | 28.0 ms (36) |
| GTX 1060 6 GB | 87.7 ms (11) | 48.4 ms (21) | 29.9 ms (33) |
| GTX 1650 | 130.0 ms (8) | 71.7 ms (14) | 44.3 ms (23) |
| GTX 1050 Ti | 168.6 ms (6) | 93.1 ms (11) | 57.5 ms (17) |
| Iris Xe 96 UE | 232.2 ms (4) | 128.1 ms (8) | 79.2 ms (13) |

### día picada — 5.81 / 9.25 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 46.1 ms (22) | 25.5 ms (39) | 15.7 ms (60 ✓) |
| RX 580 | 58.4 ms (17) | 32.2 ms (31) | 19.9 ms (50) |
| GTX 1660 | 68.5 ms (15) | 37.8 ms (26) | 23.4 ms (43) |
| GTX 1060 6 GB | 73.4 ms (14) | 40.5 ms (25) | 25.0 ms (40) |
| GTX 1650 | 108.7 ms (9) | 60.0 ms (17) | 37.1 ms (27) |
| GTX 1050 Ti | 141.0 ms (7) | 77.8 ms (13) | 48.1 ms (21) |
| Iris Xe 96 UE | 194.2 ms (5) | 107.2 ms (9) | 66.2 ms (15) |

### noche vuelo bajo — 5.37 / 6.48 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 32.3 ms (31) | 17.9 ms (56) | 11.0 ms (60 ✓) |
| RX 580 | 41.0 ms (24) | 22.6 ms (44) | 14.0 ms (60 ✓) |
| GTX 1660 | 48.1 ms (21) | 26.5 ms (38) | 16.4 ms (60 ✓) |
| GTX 1060 6 GB | 51.4 ms (19) | 28.4 ms (35) | 17.5 ms (57) |
| GTX 1650 | 76.2 ms (13) | 42.1 ms (24) | 26.0 ms (38) |
| GTX 1050 Ti | 98.9 ms (10) | 54.6 ms (18) | 33.7 ms (30) |
| Iris Xe 96 UE | 136.1 ms (7) | 75.1 ms (13) | 46.4 ms (22) |

### noche giro — 5.26 / 7.14 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 35.6 ms (28) | 19.7 ms (51) | 12.2 ms (60 ✓) |
| RX 580 | 45.1 ms (22) | 24.9 ms (40) | 15.4 ms (60 ✓) |
| GTX 1660 | 52.9 ms (19) | 29.2 ms (34) | 18.1 ms (55) |
| GTX 1060 6 GB | 56.7 ms (18) | 31.3 ms (32) | 19.3 ms (52) |
| GTX 1650 | 84.0 ms (12) | 46.3 ms (22) | 28.6 ms (35) |
| GTX 1050 Ti | 108.9 ms (9) | 60.1 ms (17) | 37.2 ms (27) |
| Iris Xe 96 UE | 150.0 ms (7) | 82.8 ms (12) | 51.2 ms (20) |

### noche subida a nubes — 5.51 / 7.29 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 36.4 ms (27) | 20.1 ms (50) | 12.4 ms (60 ✓) |
| RX 580 | 46.1 ms (22) | 25.4 ms (39) | 15.7 ms (60 ✓) |
| GTX 1660 | 54.0 ms (19) | 29.8 ms (34) | 18.4 ms (54) |
| GTX 1060 6 GB | 57.8 ms (17) | 31.9 ms (31) | 19.7 ms (51) |
| GTX 1650 | 85.7 ms (12) | 47.3 ms (21) | 29.2 ms (34) |
| GTX 1050 Ti | 111.2 ms (9) | 61.4 ms (16) | 37.9 ms (26) |
| Iris Xe 96 UE | 153.1 ms (7) | 84.5 ms (12) | 52.2 ms (19) |

### noche picada — 5.86 / 7.37 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 36.8 ms (27) | 20.3 ms (49) | 12.5 ms (60 ✓) |
| RX 580 | 46.6 ms (21) | 25.7 ms (39) | 15.9 ms (60 ✓) |
| GTX 1660 | 54.6 ms (18) | 30.2 ms (33) | 18.6 ms (54) |
| GTX 1060 6 GB | 58.5 ms (17) | 32.3 ms (31) | 19.9 ms (50) |
| GTX 1650 | 86.6 ms (12) | 47.8 ms (21) | 29.6 ms (34) |
| GTX 1050 Ti | 112.4 ms (9) | 62.0 ms (16) | 38.3 ms (26) |
| Iris Xe 96 UE | 154.7 ms (6) | 85.4 ms (12) | 52.8 ms (19) |

