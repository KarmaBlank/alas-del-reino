# Worldloom

(Antes «Alas del Reino».)

Juego cooperativo de vuelo libre sobre un planeta de fantasía generado por código.
Flutter + [flutter_scene](https://pub.dev/packages/flutter_scene) (Flutter GPU / Impeller).

![Volando](docs/captura_vuelo.png)

![Planeta](docs/captura_planeta.png)

## Correr

Requiere Flutter 3.47.1 o superior (probado con 3.50 en `C:\tools\flutter`).
Flutter GPU ya está activado en `windows/runner/main.cpp` y en el `AndroidManifest.xml`.

```
flutter run -d windows
flutter test
```

## Controles

| Tecla | En tierra | En el aire |
|---|---|---|
| W/S o ↑/↓ | Caminar adelante / atrás | Picar / subir (cambia altura por velocidad) |
| A/D o ←/→ | Girar | Girar (con alabeo) |
| Espacio | Saltar | Aletear (gasta una pluma) |
| Shift | Correr | Impulso (desde el nivel 3) |
| R | Reaparecer en el prado inicial | |
| 1–5 | Probar nivel de alas (temporal) | |
| Tab | Ver el planeta desde órbita / volver | |

### Cómo funciona el vuelo

- **Plumas (aleteos):** cada aleteo gasta una. Se recargan en tierra y dentro de
  las corrientes ascendentes; en niveles altos también lentamente en el aire.
- **Corrientes ascendentes:** columnas de luz con partículas doradas sobre
  colinas y montañas. Te elevan y recargan plumas.
- **Techo suave:** cada nivel tiene una altura cómoda; por encima el aleteo
  rinde menos y caes un poco más rápido. Nunca te bloquea de golpe.
- **Niveles 1–5:** de 2 a 10 plumas, techo de 14 a 55, mejor planeo. Al
  principio se sube a lugares altos y se planea; al final se vuela libre.

## Estructura (Clean Architecture, feature-first)

```
lib/
  app/                      MaterialApp
  features/
    planet/
      domain/               PlanetConfig, Biome + paleta, TerrainSampler (ruido → altura/bioma),
                            TerrainLod: árbol de parches (finos cerca, toscos lejos)
      data/                 buildTerrainPatch (parche con falda), buildOcean + mapa de olas
      presentation/         TerrainRenderer (pide parches a un isolate), OceanRenderer
    flight/
      domain/               FlightState, FlightInput, FlightAbilities (niveles), FlightPhysics,
                            ThermalField (corrientes), spawn
      presentation/         FlyerModel, FollowCamera, FlightKeyboard, ThermalRenderer
    world/
      data/                 PlanetFlightWorld (adapta el terreno a lo que pide el vuelo)
      presentation/         WorldGame (escena, modos), SkyRig (cielo orientado al "arriba" local), WorldPage
```

La misma semilla genera el mismo planeta en todas las máquinas: en multijugador
solo se comparte la semilla, no el mundo.

### Escala y detalle

El planeta tiene radio 2500 y el viajero mide ~0,2 (unas 78 000 veces su
tamaño de vuelta al mundo): volando bajo, el horizonte se ve casi recto. El
ruido del terreno se escala con el radio (`PlanetConfig.scale`), así lomas,
colinas y lagos miden lo mismo en el mundo sea cual sea el tamaño.

Generarlo entero a detalle de suelo serían millones de vértices, así que el
terreno es un árbol por cara del cubo: cerca de la cámara los parches se
parten hasta celdas de ~0,5, lejos quedan toscos y lo que queda detrás del
horizonte no se subdivide. Cada parche lleva una "falda" que tapa las
rendijas entre niveles.

El mar es un casquete de anillos centrado bajo la cámara (denso cerca, abierto
hacia el horizonte) con su propio material (`assets/materials/water.fmat`):
olas que comparten fórmula con la física (`SeaWaves`), color según la
profundidad real del fondo, reflejo plano cerca y reflejo del cielo lejos.

## Siguiente

- Nubes, árboles (instancing) y controles táctiles.
- Multijugador P2P (WebRTC + Firestore, como Ecos del Tiempo).

## Notas del motor (flutter_scene 0.24)

- `scene.environmentSettings = ...` también reemplaza `skybox` y `skyEnvironment`:
  hay que pasarlos o el cielo queda negro.
- El cielo del motor asume +Y arriba; `SkyRig` rota `environmentTransform` cada cuadro.
- Los reflejos en espacio de pantalla (SSR) solo ven lo opaco: con agua
  translúcida reflejan desde el fondo y salen corridos. Por eso el agua usa
  `PlanarReflectorComponent` (un espejo bajo la cámara).
- La luz del motor (`direct_diffuse`) trae las sombras: en el agua sus bordes
  se veían como manchas. El material del agua calcula su propia luz del sol.
- Mide los FPS en `--release`: en debug Windows va a ~40 aunque el juego vaya bien.
