# Spec: Vuelo

Estado: **Aprobado (implementado)**.

Código: `lib/features/flight/domain/*` (física pura),
`lib/features/flight/presentation/{follow_camera,flyer_model,thermal_renderer,flight_keyboard}.dart`,
adaptador del mundo en `lib/features/world/data/planet_flight_world.dart`.

## 1. Principio

Volar se siente bien desde el minuto uno y **nunca es un suplicio llegar a
un lugar**. Al inicio se depende del planeo, de subir a lugares altos y
saltar; con la progresión sube el techo y crecen las cargas de aleteo,
hasta volar libremente. Los límites son suaves (nada de muros invisibles).

## 2. Modos (`MotionMode`)

- **grounded**: caminar (2,2), correr con Shift (4,2), nadar en la
  superficie (×0,55). Si el suelo baja más de 0,35 de un paso a otro, te
  caes del risco y pasas a planear. Espacio salta (empuje 3,2).
- **airborne**: planear y aletear (§3).
- **diving**: bajo el agua (ver `water.md` §6).

## 3. Aire

- Rapidez de crucero 4,5; mínima 1,5; **máxima 22**. Gravedad 7: picar da
  rapidez y subir la cuesta. Por debajo del crucero el aire te devuelve a
  él (arrastre 0,6); **por encima frena muy poco (0,08: la mitad del exceso se pierde en ~9 s)**: la rapidez de una
  picada dura y se cambia por altura al subir (jugar con el planeo).
- La nariz baja hasta **1,1 rad (~63°)** al picar; sube hasta 0,6. Con la
  picada a fondo se pasa de 4,5 a más de 16 en 3 s (test).
- La cámara va **pegada al viajero** (1,5 u detrás en el aire, 1,3 en el
  suelo), como en la referencia del dueño: más inmersiva. Con la rapidez
  se acerca hasta 0,35 u más, abre el campo de visión hasta 16° y vibra
  un poco con el viento; te sigue firme (no se queda atrás).
- **Líneas de viento** (`wind_lines.fmat`): 48 rayitas finas en un anillo
  alrededor de la mirada (el centro libre para ver al viajero) que pasan
  de adelante hacia atrás. Aparecen desde el 30 % de la rapidez extra y a
  toda velocidad son más largas, rápidas y visibles. La malla es fija; el
  shader las mueve.
- HUD: velocímetro (número y barra hasta el tope, dorada sobre 3/4).
- W/S inclina, A/D gira (1,4 rad/s) con alabeo.
- **Aleteo** (Espacio, gasta 1 carga): el empuje llega suave (ataque 8) y
  se apaga solo (decaimiento 1,5). Inercia vertical 4: nada es brusco.
- **Techo suave**, medido desde lo que hay **debajo** (suelo o agua), no
  desde el mar: con montañas de 120 se puede aletear en cualquier ladera.
  En la banda de 6 unidades bajo el techo, aleteos y
  corrientes rinden menos; sobre el techo, se hunde 1,5/s. En el techo el
  aleteo no gasta carga.
- Cargas: se recargan en el suelo (2,5/s), en corrientes ascendentes
  (1,2/s) y, en niveles altos, en el aire.
- Shift (desde nivel 3): impulso de aceleración 5.

## 4. Progresión de alas (`FlightAbilities`, teclas 1–5 temporales)

| Nivel | Cargas | Techo | Hundimiento al planear | Aleteo | Recarga en aire | Impulso |
|---|---|---|---|---|---|---|
| 1 | 2 | 16 | 0,60 | 2,6 | 0 | no |
| 2 | 3 | 24 | 0,50 | 2,8 | 0 | no |
| 3 | 4 | 36 | 0,42 | 3,0 | 0,05 | sí |
| 4 | 6 | 52 | 0,34 | 3,2 | 0,15 | sí |
| 5 | 10 | 80 | 0,25 | 3,5 | 0,6 | sí |

## 5. Corrientes ascendentes (`ThermalField`)

420 columnas por planeta, deterministas por semilla, en tierra firme y
preferentemente en colinas; radio 3–6, altura 30–65, empuje 3–4,5. Se ven
como una columna tenue con motas doradas que suben.

Pendiente conocido: con el planeta de radio 2500 quedaron muy dispersas.
Hay que repartir más y dibujar solo las cercanas.

## 6. Interfaz con el mundo (`FlightWorld`)

La física solo pregunta: nivel del mar, superficie (suelo o agua con olas)
en una dirección, fondo bajo el agua, si es agua, y empuje del aire.
Cambiar a voxels amplía esta interfaz (ver `terrain_voxels.md` §5).

## 7. Criterios de aceptación

Tests en `test/features/flight/flight_physics_test.dart`: aleteo suave,
techo suave, aterrizaje, caída de riscos, zambullida y salida disparada.
