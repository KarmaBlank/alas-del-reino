# Medición de rendimiento 2026-12-06T00:23:32.092832

Calidad **high** (escala 1.00), ventana 1264×681, 12 hilos. GPU medida: RTX 5070 (reloj máx. 3090 MHz). Ver `docs/specs/rendimiento.md`.

## Cuadro y CPU por escenario

| Escenario | cuadros | p50 ms | p95 | p99 | máx | 1 % low FPS | tick p95 | laps p95 más caros |
|---|---|---|---|---|---|---|---|---|
| día vuelo bajo | 1500 | 16.7 | 17.8 | 19.1 | 25.0 | 48 | 2.08 | escenario 0.80, criaturas 0.38, recursos 0.34 |
| día giro | 360 | 16.7 | 17.5 | 18.9 | 21.6 | 50 | 1.78 | escenario 0.81, cielo+mar 0.31, criaturas 0.28 |
| día subida a nubes | 1200 | 16.7 | 17.5 | 18.4 | 20.5 | 53 | 1.76 | escenario 0.88, cielo+mar 0.30, recursos 0.21 |
| día picada | 1140 | 16.7 | 17.6 | 18.9 | 23.4 | 49 | 2.03 | escenario 0.91, criaturas 0.38, recursos 0.34 |
| noche vuelo bajo | 1500 | 16.7 | 18.2 | 19.9 | 26.0 | 46 | 2.32 | escenario 1.03, recursos 0.39, criaturas 0.36 |
| noche giro | 360 | 16.7 | 17.8 | 18.1 | 19.9 | 53 | 2.54 | escenario 1.01, criaturas 0.41, recursos 0.27 |
| noche subida a nubes | 1200 | 16.7 | 17.8 | 19.3 | 21.6 | 49 | 2.00 | escenario 1.05, cielo+mar 0.33, criaturas 0.30 |
| noche picada | 1139 | 16.7 | 18.0 | 20.1 | 24.0 | 46 | 2.35 | escenario 0.94, criaturas 0.43, recursos 0.41 |
| **todo** | 8399 | 16.7 | 17.9 | 19.3 | 26.0 | 48 | 2.12 | |

Flutter (FrameTiming): build p95 12.77 ms, raster p95 2.73 ms.

## Dibujo en la CPU (flutter_scene, p95 por cuadro)

| Escenario | render ms | draws | binds | pipelines nuevos | pases más caros (ms) |
|---|---|---|---|---|---|
| día vuelo bajo | 10.00 | 530.0 | 17.0 | 0.0 | ScenePass 3.46 (116 draws), ShadowPass 2.05 (282 draws), DepthPrepass 1.66 (105 draws), PlanarReflectionCapturePass 1.66 (37 draws) |
| día giro | 8.34 | 445.05 | 16.0 | 0.0 | ScenePass 2.63 (104 draws), PlanarReflectionCapturePass 1.43 (32 draws), ShadowPass 1.30 (207 draws), DepthPrepass 1.02 (93 draws) |
| día subida a nubes | 6.67 | 431.0 | 16.0 | 0.0 | ScenePass 2.21 (100 draws), ShadowPass 1.58 (204 draws), DepthPrepass 0.91 (89 draws), PlanarReflectionCapturePass 0.87 (33 draws) |
| día picada | 9.67 | 523.0 | 17.0 | 0.0 | ScenePass 3.08 (111 draws), ShadowPass 1.90 (265 draws), DepthPrepass 1.40 (100 draws), PlanarReflectionCapturePass 1.22 (35 draws) |
| noche vuelo bajo | 9.70 | 285.0 | 17.0 | 0.0 | ScenePass 3.72 (117 draws), DepthPrepass 2.06 (106 draws), PlanarReflectionCapturePass 1.54 (43 draws), BloomPass 0.37 (12 draws) |
| noche giro | 8.46 | 274.0 | 16.0 | 0.0 | ScenePass 2.57 (115 draws), DepthPrepass 1.45 (104 draws), PlanarReflectionCapturePass 1.20 (38 draws), BloomPass 0.33 (12 draws) |
| noche subida a nubes | 6.00 | 247.0 | 16.0 | 0.0 | ScenePass 2.09 (102 draws), PlanarReflectionCapturePass 0.95 (38 draws), DepthPrepass 0.93 (91 draws), BloomPass 0.36 (12 draws) |
| noche picada | 10.06 | 292.0 | 17.0 | 0.0 | ScenePass 3.80 (124 draws), DepthPrepass 1.85 (112 draws), PlanarReflectionCapturePass 1.66 (40 draws), BloomPass 0.38 (12 draws) |

CPU (lógica, hilo principal) p95 escalada por núcleo: 
Ryzen 5 2600 3.12 ms · i5-8400 3.01 ms · i5-4460 3.63 ms
 (tope 4 ms).

## GPU

ms ocupada por cuadro en la RTX 5070 normalizada al reloj máximo (media / p95), y FPS estimados a 1080p con la escala de cada calidad usando el p95 (±25 %).

### día vuelo bajo — 7.10 / 8.36 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 41.7 ms (24) | 23.0 ms (43) | 14.2 ms (60 ✓) |
| RX 580 | 52.8 ms (19) | 29.1 ms (34) | 18.0 ms (56) |
| GTX 1660 | 62.0 ms (16) | 34.2 ms (29) | 21.1 ms (47) |
| GTX 1060 6 GB | 66.3 ms (15) | 36.6 ms (27) | 22.6 ms (44) |
| GTX 1650 | 98.2 ms (10) | 54.2 ms (18) | 33.5 ms (30) |
| GTX 1050 Ti | 127.5 ms (8) | 70.4 ms (14) | 43.5 ms (23) |
| Iris Xe 96 UE | 175.5 ms (6) | 96.9 ms (10) | 59.9 ms (17) |

### día giro — 8.49 / 12.73 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 63.5 ms (16) | 35.1 ms (29) | 21.7 ms (46) |
| RX 580 | 80.4 ms (12) | 44.4 ms (23) | 27.4 ms (36) |
| GTX 1660 | 94.4 ms (11) | 52.1 ms (19) | 32.2 ms (31) |
| GTX 1060 6 GB | 101.0 ms (10) | 55.8 ms (18) | 34.5 ms (29) |
| GTX 1650 | 149.7 ms (7) | 82.6 ms (12) | 51.1 ms (20) |
| GTX 1050 Ti | 194.2 ms (5) | 107.2 ms (9) | 66.2 ms (15) |
| Iris Xe 96 UE | 267.4 ms (4) | 147.6 ms (7) | 91.2 ms (11) |

### día subida a nubes — 12.39 / 14.81 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 73.9 ms (14) | 40.8 ms (25) | 25.2 ms (40) |
| RX 580 | 93.6 ms (11) | 51.7 ms (19) | 31.9 ms (31) |
| GTX 1660 | 109.8 ms (9) | 60.6 ms (16) | 37.5 ms (27) |
| GTX 1060 6 GB | 117.5 ms (9) | 64.9 ms (15) | 40.1 ms (25) |
| GTX 1650 | 174.1 ms (6) | 96.1 ms (10) | 59.4 ms (17) |
| GTX 1050 Ti | 225.9 ms (4) | 124.7 ms (8) | 77.1 ms (13) |
| Iris Xe 96 UE | 311.0 ms (3) | 171.7 ms (6) | 106.1 ms (9) |

### día picada — 6.41 / 9.62 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 48.0 ms (21) | 26.5 ms (38) | 16.4 ms (60 ✓) |
| RX 580 | 60.8 ms (16) | 33.6 ms (30) | 20.7 ms (48) |
| GTX 1660 | 71.3 ms (14) | 39.4 ms (25) | 24.3 ms (41) |
| GTX 1060 6 GB | 76.3 ms (13) | 42.1 ms (24) | 26.0 ms (38) |
| GTX 1650 | 113.1 ms (9) | 62.4 ms (16) | 38.6 ms (26) |
| GTX 1050 Ti | 146.7 ms (7) | 81.0 ms (12) | 50.1 ms (20) |
| Iris Xe 96 UE | 202.0 ms (5) | 111.5 ms (9) | 68.9 ms (15) |

### noche vuelo bajo — 6.85 / 7.83 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 39.1 ms (26) | 21.6 ms (46) | 13.3 ms (60 ✓) |
| RX 580 | 49.5 ms (20) | 27.3 ms (37) | 16.9 ms (59) |
| GTX 1660 | 58.1 ms (17) | 32.1 ms (31) | 19.8 ms (50) |
| GTX 1060 6 GB | 62.1 ms (16) | 34.3 ms (29) | 21.2 ms (47) |
| GTX 1650 | 92.1 ms (11) | 50.8 ms (20) | 31.4 ms (32) |
| GTX 1050 Ti | 119.5 ms (8) | 65.9 ms (15) | 40.8 ms (25) |
| Iris Xe 96 UE | 164.5 ms (6) | 90.8 ms (11) | 56.1 ms (18) |

### noche giro — 9.17 / 12.48 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 62.3 ms (16) | 34.4 ms (29) | 21.2 ms (47) |
| RX 580 | 78.8 ms (13) | 43.5 ms (23) | 26.9 ms (37) |
| GTX 1660 | 92.5 ms (11) | 51.1 ms (20) | 31.6 ms (32) |
| GTX 1060 6 GB | 99.0 ms (10) | 54.6 ms (18) | 33.8 ms (30) |
| GTX 1650 | 146.7 ms (7) | 81.0 ms (12) | 50.0 ms (20) |
| GTX 1050 Ti | 190.3 ms (5) | 105.1 ms (10) | 64.9 ms (15) |
| Iris Xe 96 UE | 262.0 ms (4) | 144.6 ms (7) | 89.4 ms (11) |

### noche subida a nubes — 11.24 / 14.39 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 71.8 ms (14) | 39.6 ms (25) | 24.5 ms (41) |
| RX 580 | 90.9 ms (11) | 50.2 ms (20) | 31.0 ms (32) |
| GTX 1660 | 106.7 ms (9) | 58.9 ms (17) | 36.4 ms (27) |
| GTX 1060 6 GB | 114.2 ms (9) | 63.0 ms (16) | 38.9 ms (26) |
| GTX 1650 | 169.2 ms (6) | 93.4 ms (11) | 57.7 ms (17) |
| GTX 1050 Ti | 219.4 ms (5) | 121.1 ms (8) | 74.9 ms (13) |
| Iris Xe 96 UE | 302.1 ms (3) | 166.8 ms (6) | 103.1 ms (10) |

### noche picada — 7.56 / 12.58 ms

| GPU | Alta | Media | Baja |
|---|---|---|---|
| RTX 2060 | 62.8 ms (16) | 34.7 ms (29) | 21.4 ms (47) |
| RX 580 | 79.5 ms (13) | 43.9 ms (23) | 27.1 ms (37) |
| GTX 1660 | 93.3 ms (11) | 51.5 ms (19) | 31.8 ms (31) |
| GTX 1060 6 GB | 99.8 ms (10) | 55.1 ms (18) | 34.1 ms (29) |
| GTX 1650 | 147.9 ms (7) | 81.6 ms (12) | 50.5 ms (20) |
| GTX 1050 Ti | 191.9 ms (5) | 105.9 ms (9) | 65.5 ms (15) |
| Iris Xe 96 UE | 264.2 ms (4) | 145.8 ms (7) | 90.1 ms (11) |

