# Spec: Bajo el árbol — sentarse, acostarse y ver el sol entre las hojas

Estado: **Borrador** (2026-12-26). La etapa 1 (luz) está aprobada y
hecha; el resto espera el sí del dueño.

## 1. Qué pidió el dueño

«Hoy estoy sentado en un árbol y estaba pensando en si podíamos recrear
algo así. […] construir una banca o algo donde uno se pueda sentar o
acostar. Y que hayan árboles grandes para que pueda uno ver así debajo de
la copa de un árbol y poder ver cómo el sol interactúa con las hojas. Yo sé
que nuestras hojas no son todas separadas, pero algo así.»

Su foto, mirando hacia arriba en la copa de un plátano de sombra:

- las hojas a contraluz se encienden de amarillo verdoso;
- las capas de adelante quedan oscuras contra ellas;
- entre unas y otras se ven pedacitos de cielo;
- las ramas dibujan el camino hacia la luz.

## 2. Qué hay hoy

- Árboles de 9–14 u (el viajero mide ~0,2 u): de tamaño alcanza.
- Copas facetadas con huecos (`vegetacion_matematica.md` §3.16), pero
  opacas: desde abajo solo se ve su lado en sombra.
- Sentarse, solo en la fogata; acostarse, solo en el lecho. La pieza
  `banco` existe y no se usa para nada.
- Hojas sueltas que caen (`leaf_drift.dart`).

## 3. Etapas (cada una con foto y costo medido)

1. **El sol a través de las hojas** (`vegetacion_matematica.md` §3.17).
   Sin mallas ni dibujos nuevos.
2. **Sentarse y acostarse.**
   - **Banco:** E, te sientas. E otra vez, te levantas. Dos banquetas: se
     puede sentar otro jugador al lado.
   - **Al pie de un árbol:** E mirando el tronco, con las manos vacías, te
     sienta con la espalda apoyada. Con el hacha en la mano sigue siendo
     talar.
   - **Acostarse:** sentado, mantener E te recuesta mirando la copa. En el
     lecho se puede también de día (hoy avisa que no); dormir sigue siendo
     solo de noche.
   - **Cámara:** en primera persona el ojo baja con el cuerpo en ~0,6 s,
     sin corte, y se mira libremente. Cualquier tecla de moverse te
     levanta. En tercera persona se ve la pose.
   - **Al quedarse quieto:** la barra y los avisos se desvanecen. No da
     bonos nuevos: la fogata sigue siendo la que cura rápido.
3. **Manchas de sol en el suelo.** Se mueven con el viento bajo la copa.
   Primero se mira la foto: la sombra ya tiene los huecos de las piezas.
4. **Un árbol para sentarse.** Un ejemplar viejo, ancho y raro (copa de
   ~12 u de radio, ramas gruesas y bajas), uno cada tanto en la pradera,
   como lugar al que se llega. Usa el esqueleto de siempre con otras
   medidas. Presupuesto: ≤ 6 000 triángulos y un dibujo.

## 4. Lo que no se hace

- Hojas separadas una por una: rompen el estilo facetado aprobado.
- Un menú de gestos.
- Subir a las ramas: sería otro spec.

## 5. Coop

Sentado o acostado ya viaja como estado de la fogata y el lecho; se suma
dónde (id de la pieza, o punto y rumbo si es un tronco).
