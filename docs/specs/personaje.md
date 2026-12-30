# Spec: el cuerpo del viajero

Estado: Aprobado (2026-12-30, pedido del dueño: «y bueno, el personaje también»
estaba muy por debajo del terreno, el cielo y la luz).

## Una sola piel

El viajero era cápsulas y bolas. Ahora es un cuerpo con ropa hecho con la
técnica de `criaturas.md` §4.6.1 (`src/Features/Player/Data/TravelerSkin.cs`):

- **Cara**: ojos serenos de tamaño humano, cejas y boca chica; pelo con flequillo
  y coleta que se mueve.
- **Ropa**: túnica con falda de pliegues y galón, mangas con puño, cinturón con
  hebilla, bolsita, pantalón, botas y bufanda. El ruedo sigue a las caderas.
- **Manos** con dedos, de la misma piel que las que se ven en primera persona.
- **Colores** por tono (piel, pelo, túnica, pantalón, botas, bufanda): los del
  personaje de cada jugador valen igual que antes.

Las articulaciones no cambiaron (tronco, cabeza, tres de la coleta y hombro,
codo, cadera y rodilla por lado): toda la animación y la armadura siguen igual.
Una malla por color y parte, compartida entre jugadores: 1 dibujo por pase.

La primera persona usa el mismo cuerpo sin cabeza ni bufanda, con cada brazo
aparte (`primera_persona_v2.md`).
