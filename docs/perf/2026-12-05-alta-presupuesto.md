# Medición de rendimiento 2026-12-05T23:45:22.640480

Calidad **high** (escala 1.00), ventana 1264×681, 12 hilos. GPU medida: RTX 5070 (reloj máx. 3090 MHz). Ver `docs/specs/rendimiento.md`.

## Cuadro y CPU por escenario

| Escenario | cuadros | p50 ms | p95 | p99 | máx | 1 % low FPS | tick p95 | laps p95 más caros |
|---|---|---|---|---|---|---|---|---|
| día vuelo bajo | 1500 | 16.8 | 20.3 | 23.9 | 33.6 | 36 | 4.27 | escenario 1.58, criaturas 0.39, recursos 0.35 |
| día giro | 360 | 16.7 | 18.4 | 22.6 | 39.0 | 36 | 3.91 | cielo+mar 2.66, escenario 1.35, criaturas 0.39 |
| día subida a nubes | 1200 | 16.7 | 18.5 | 22.9 | 41.6 | 37 | 4.19 | cielo+mar 2.33, escenario 1.41, criaturas 0.29 |
| día picada | 1140 | 16.7 | 20.7 | 25.5 | 35.1 | 34 | 4.19 | escenario 1.73, criaturas 0.45, recursos 0.32 |
| noche vuelo bajo | 1500 | 16.7 | 19.8 | 24.4 | 36.0 | 35 | 4.57 | escenario 2.13, criaturas 0.43, recursos 0.36 |
| noche giro | 360 | 16.7 | 18.8 | 20.9 | 28.4 | 42 | 3.84 | cielo+mar 2.24, escenario 1.19, criaturas 0.28 |
| noche subida a nubes | 1200 | 16.7 | 18.3 | 21.5 | 33.2 | 41 | 4.21 | cielo+mar 2.40, escenario 2.16, criaturas 0.26 |
| noche picada | 1139 | 16.7 | 19.8 | 23.6 | 29.5 | 40 | 4.32 | escenario 1.42, criaturas 0.51, recursos 0.33 |
| **todo** | 8399 | 16.7 | 19.5 | 23.6 | 41.6 | 37 | 4.29 | |

Flutter (FrameTiming): build p95 17.55 ms, raster p95 2.79 ms.

## Dibujo en la CPU (flutter_scene, p95 por cuadro)

| Escenario | render ms | draws | binds | pipelines nuevos | pases más caros (ms) |
|---|---|---|---|---|---|
| día vuelo bajo | 14.80 | 589.0 | 21.0 | 0.0 | ScenePass 5.60 (130 draws), DepthPrepass 3.14 (119 draws), ShadowPass 2.74 (308 draws), PlanarReflectionCapturePass 2.14 (40 draws) |
| día giro | 12.21 | 506.0 | 20.0 | 0.0 | ScenePass 4.01 (117 draws), DepthPrepass 2.20 (106 draws), ShadowPass 2.08 (235 draws), PlanarReflectionCapturePass 1.56 (37 draws) |
| día subida a nubes | 11.56 | 494.0 | 19.0 | 0.0 | ScenePass 3.60 (114 draws), ShadowPass 1.87 (227 draws), DepthPrepass 1.83 (103 draws), PlanarReflectionCapturePass 1.52 (38 draws) |
| día picada | 15.38 | 561.0 | 21.0 | 0.0 | ScenePass 4.64 (120 draws), DepthPrepass 2.79 (109 draws), ShadowPass 2.54 (278 draws), PlanarReflectionCapturePass 1.91 (38 draws) |
| noche vuelo bajo | 12.89 | 321.0 | 21.0 | 0.0 | ScenePass 4.57 (136 draws), DepthPrepass 3.20 (124 draws), PlanarReflectionCapturePass 1.77 (49 draws), BloomPass 0.44 (12 draws) |
| noche giro | 10.94 | 301.0 | 20.0 | 0.0 | ScenePass 3.70 (123 draws), DepthPrepass 2.04 (112 draws), PlanarReflectionCapturePass 1.75 (49 draws), BloomPass 0.37 (12 draws) |
| noche subida a nubes | 9.43 | 277.0 | 20.0 | 0.0 | ScenePass 2.98 (114 draws), DepthPrepass 1.74 (103 draws), PlanarReflectionCapturePass 1.41 (44 draws), BloomPass 0.39 (12 draws) |
| noche picada | 12.39 | 309.0 | 21.0 | 0.0 | ScenePass 5.23 (133 draws), DepthPrepass 3.12 (122 draws), PlanarReflectionCapturePass 1.43 (38 draws), BloomPass 0.50 (12 draws) |

CPU (lógica, hilo principal) p95 escalada por núcleo: 
Ryzen 5 2600 6.33 ms · i5-8400 6.09 ms · i5-4460 7.36 ms
 (tope 4 ms).

## GPU

ms ocupada por cuadro en la RTX 5070 normalizada al reloj máximo (media / p95), y FPS estimados a 1080p con la escala de cada calidad usando el p95 (±25 %).

### día vuelo bajo — 7.54 / 9.25 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 46.1 ms (22) | 25.5 ms (39) | 15.7 ms (60 ✓) |
| RX 580 | 58.4 ms (17) | 32.2 ms (31) | 19.9 ms (50) |
| GTX 1660 | 68.5 ms (15) | 37.8 ms (26) | 23.4 ms (43) |
| GTX 1060 6 GB | 73.4 ms (14) | 40.5 ms (25) | 25.0 ms (40) |
| GTX 1650 | 108.7 ms (9) | 60.0 ms (17) | 37.1 ms (27) |
| GTX 1050 Ti | 141.0 ms (7) | 77.8 ms (13) | 48.1 ms (21) |
| Iris Xe 96 UE | 194.1 ms (5) | 107.2 ms (9) | 66.2 ms (15) |

### día giro — 11.38 / 15.07 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 75.2 ms (13) | 41.5 ms (24) | 25.7 ms (39) |
| RX 580 | 95.2 ms (11) | 52.6 ms (19) | 32.5 ms (31) |
| GTX 1660 | 111.7 ms (9) | 61.7 ms (16) | 38.1 ms (26) |
| GTX 1060 6 GB | 119.6 ms (8) | 66.0 ms (15) | 40.8 ms (25) |
| GTX 1650 | 177.2 ms (6) | 97.8 ms (10) | 60.4 ms (17) |
| GTX 1050 Ti | 229.8 ms (4) | 126.9 ms (8) | 78.4 ms (13) |
| Iris Xe 96 UE | 316.4 ms (3) | 174.7 ms (6) | 108.0 ms (9) |

### día subida a nubes — 13.16 / 15.32 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 76.5 ms (13) | 42.2 ms (24) | 26.1 ms (38) |
| RX 580 | 96.8 ms (10) | 53.4 ms (19) | 33.0 ms (30) |
| GTX 1660 | 113.6 ms (9) | 62.7 ms (16) | 38.8 ms (26) |
| GTX 1060 6 GB | 121.6 ms (8) | 67.1 ms (15) | 41.5 ms (24) |
| GTX 1650 | 180.1 ms (6) | 99.4 ms (10) | 61.4 ms (16) |
| GTX 1050 Ti | 233.7 ms (4) | 129.0 ms (8) | 79.7 ms (13) |
| Iris Xe 96 UE | 321.7 ms (3) | 177.6 ms (6) | 109.8 ms (9) |

### día picada — 7.38 / 14.16 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 70.7 ms (14) | 39.0 ms (26) | 24.1 ms (41) |
| RX 580 | 89.4 ms (11) | 49.4 ms (20) | 30.5 ms (33) |
| GTX 1660 | 105.0 ms (10) | 57.9 ms (17) | 35.8 ms (28) |
| GTX 1060 6 GB | 112.3 ms (9) | 62.0 ms (16) | 38.3 ms (26) |
| GTX 1650 | 166.4 ms (6) | 91.9 ms (11) | 56.8 ms (18) |
| GTX 1050 Ti | 215.9 ms (5) | 119.2 ms (8) | 73.7 ms (14) |
| Iris Xe 96 UE | 297.3 ms (3) | 164.1 ms (6) | 101.4 ms (10) |

### noche vuelo bajo — 7.41 / 8.80 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 43.9 ms (23) | 24.2 ms (41) | 15.0 ms (60 ✓) |
| RX 580 | 55.6 ms (18) | 30.7 ms (33) | 19.0 ms (53) |
| GTX 1660 | 65.2 ms (15) | 36.0 ms (28) | 22.3 ms (45) |
| GTX 1060 6 GB | 69.8 ms (14) | 38.5 ms (26) | 23.8 ms (42) |
| GTX 1650 | 103.4 ms (10) | 57.1 ms (18) | 35.3 ms (28) |
| GTX 1050 Ti | 134.2 ms (7) | 74.1 ms (13) | 45.8 ms (22) |
| Iris Xe 96 UE | 184.8 ms (5) | 102.0 ms (10) | 63.0 ms (16) |

### noche giro — 11.19 / 14.56 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 72.6 ms (14) | 40.1 ms (25) | 24.8 ms (40) |
| RX 580 | 92.0 ms (11) | 50.8 ms (20) | 31.4 ms (32) |
| GTX 1660 | 107.9 ms (9) | 59.6 ms (17) | 36.8 ms (27) |
| GTX 1060 6 GB | 115.5 ms (9) | 63.7 ms (16) | 39.4 ms (25) |
| GTX 1650 | 171.1 ms (6) | 94.5 ms (11) | 58.4 ms (17) |
| GTX 1050 Ti | 222.0 ms (5) | 122.5 ms (8) | 75.7 ms (13) |
| Iris Xe 96 UE | 305.7 ms (3) | 168.7 ms (6) | 104.3 ms (10) |

### noche subida a nubes — 10.58 / 13.48 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 67.2 ms (15) | 37.1 ms (27) | 22.9 ms (44) |
| RX 580 | 85.1 ms (12) | 47.0 ms (21) | 29.0 ms (34) |
| GTX 1660 | 99.9 ms (10) | 55.1 ms (18) | 34.1 ms (29) |
| GTX 1060 6 GB | 106.9 ms (9) | 59.0 ms (17) | 36.5 ms (27) |
| GTX 1650 | 158.4 ms (6) | 87.4 ms (11) | 54.0 ms (19) |
| GTX 1050 Ti | 205.5 ms (5) | 113.4 ms (9) | 70.1 ms (14) |
| Iris Xe 96 UE | 282.9 ms (4) | 156.2 ms (6) | 96.5 ms (10) |

### noche picada — 7.92 / 14.82 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 74.0 ms (14) | 40.8 ms (24) | 25.2 ms (40) |
| RX 580 | 93.6 ms (11) | 51.7 ms (19) | 31.9 ms (31) |
| GTX 1660 | 109.9 ms (9) | 60.6 ms (16) | 37.5 ms (27) |
| GTX 1060 6 GB | 117.6 ms (9) | 64.9 ms (15) | 40.1 ms (25) |
| GTX 1650 | 174.2 ms (6) | 96.2 ms (10) | 59.4 ms (17) |
| GTX 1050 Ti | 226.0 ms (4) | 124.8 ms (8) | 77.1 ms (13) |
| Iris Xe 96 UE | 311.2 ms (3) | 171.8 ms (6) | 106.2 ms (9) |

