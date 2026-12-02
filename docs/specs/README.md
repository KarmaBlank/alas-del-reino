# Specs de Alas del Reino

Cada sistema se describe aquí **antes** de programarse (ver `CLAUDE.md`).

| Spec | Sistema | Estado |
|---|---|---|
| [planet.md](planet.md) | Planeta procedural, escala, LOD del terreno | Aprobado (implementado) |
| [flight.md](flight.md) | Caminar, planear, aletear, progresión de alas, corrientes | Aprobado (implementado) |
| [water.md](water.md) | Mar, lagos, olas, reflejos, bucear | Aprobado (implementado) |
| [terrain_voxels.md](terrain_voxels.md) | Terreno de voxels facetado, cuevas | Aprobado |
| [camera.md](camera.md) | Cámara de vuelo con mouse | Aprobado |
| [clouds.md](clouds.md) | Nubes volumétricas atravesables | Aprobado |
| [lighting.md](lighting.md) | Luz dinámica, sombras de nubes y hojas | Aprobado |
| [grass.md](grass.md) | Hierba que reacciona al viento y al jugador | Aprobado |
| [worldgen.md](worldgen.md) | Generador de mundo multi-ruido (cordilleras, valles, ríos, cuevas) | Aprobado (superficie implementada) |
| [audio.md](audio.md) | Sonido ambiental (olas, viento, agua, vegetación) | Aprobado |

## Presupuesto de rendimiento (60 FPS = 16,6 ms por cuadro)

Medido en build **release** en la PC del dueño. Es el reparto objetivo de
tiempo de **GPU**; cada spec visual dice cómo se mantiene dentro del suyo.

| Parte | ms |
|---|---|
| Terreno (LOD + voxels cercanos) | 3,0 |
| Agua (incluye la captura del reflejo plano) | 3,0 |
| Nubes | 3,0 |
| Hierba y árboles | 2,5 |
| Sombras y luz | 2,0 |
| Post-proceso (tono, bloom, niebla, AO) | 1,5 |
| Margen | 1,6 |

CPU (Dart, hilo principal) por cuadro: ≤ 4 ms. Todo lo pesado (mallas,
voxels) se construye en isolates.

Un cambio que baje de 60 FPS no se da por terminado.
