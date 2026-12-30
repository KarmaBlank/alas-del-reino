# Spec: cintas

**Estado:** Aprobado (dueño, 2026-12-28: «Sí, las cintas», a la pregunta
«¿Sigo con las cintas que llevan la carga a la vista?»). Es la cinta de
urdimbre de `progresion_y_automatizacion.md` §6; detalla lo anunciado en
`energia_y_maquinas.md` §11. Donde difieran, manda este.

## 1. Qué es

Una banda tejida que lleva cosas de un cofre a otro, con la carga a la
vista. Une lo que ya hay: veta → taladro → cinta → cofre del horno → cinta
→ torre. No cambia los cofres ni las estaciones: una estación sigue tomando
de los cofres a 8 u.

## 2. Reglas que no se rompen

- **Nada de menús.** Se tiende con la mano, con el mismo gesto del hilo.
- **De cofre a cofre anda sola**, sin configurar nada y sin pulsos.
- **Nada se pierde**: si no cabe, la carga espera encima; al recoger la
  cinta vuelve a tu mochila.
- **Lo que no tiene adónde ir no se sube**, así que no se atasca con cosas
  que nadie quiere.

## 3. Cómo se juega

1. Se teje en el telar: 4 fibra y 2 madera dan 6 cintas.
2. Con la cinta en la mano, **E** en un cofre, taladro o rodillo: de ahí
   sale. Caminas y la banda te sigue. **E** en el otro cofre o rodillo: ahí
   llega. El sentido es el que caminaste.
3. **E** en el primero otra vez, guardar la cinta o alejarse más de 16 u la
   suelta sin gastar.
4. Con la cinta en la mano y mirando una ya puesta, **E** la recoge.

Un tramo mide 12 u como mucho, sube o baja hasta 40° y cuesta 1 cinta cada
2 u. No atraviesa la tierra: si el suelo la tapa, lo dice. Para ir más
lejos, doblar o pasar un cerro se pone un rodillo.

Si la llevas a un horno o a otra máquina, el juego explica que toman de los
cofres de al lado.

## 4. El rodillo

Pieza del martillo (2 madera). Aguanta 4 cintas entre las que llegan y las
que salen:

- una entra y una sale: sigue de largo o dobla;
- varias entran: **junta**, por turnos;
- varias salen: **reparte**, por turnos, y se salta la que está llena o no
  lleva a nadie que quiera eso.

Con eso alcanza para lo simple y para una fábrica: repartir en tres hornos,
juntar cuatro taladros o separar por material.

## 5. Elegir qué lleva

- **El cofre de llegada manda**: si tiene un tipo marcado (`inventario.md`
  §7), solo sube lo que acepta.
- **Con una cosa en la mano**, **E** en la cinta: «Que lleve solo lingotes
  de cobre». Con lo mismo otra vez, vuelve a llevar de todo. Con una
  herramienta en la mano no sale el aviso.
- Si hay varias cosas para llevar, se alternan.

## 6. Números

| | |
|---|---|
| Velocidad | 1 u por segundo |
| Entre cosa y cosa | 1 u |
| Lleva | 60 cosas por minuto |
| Cofre o rodillo | 4 cintas |
| Taladro | 1 cinta, de salida |

Un taladro saca 5 por minuto: una cinta alcanza para doce. Un taladro con
cinta deja todo en ella y ya no necesita un cofre al lado.

La cuenta va a paso fijo de 20 por segundo: lleva lo mismo a 30, 60 o 144
cuadros.

## 7. Cómo se ve

- Banda de tela roja con orillo dorado y listones de madera que avanzan,
  entre dos barandas, con patas hasta el suelo. Parada, no se mueve.
- **La carga es la malla de cada cosa**, la misma que cae al suelo. Sale
  del cofre creciendo y salta al de llegada con un golpecito.
- De cerca se lee una sola cosa: «lleva 24 por minuto», «parada: no le cabe
  más al cofre», «vacía: no hay qué llevar».
- La banda va a 0,36 u del suelo, por encima de la hierba. Choca: hay que
  saltarla o rodearla.
- Los listones se ven a menos de 22 u y la carga a menos de 70, con
  fundido de tamaño.

## 8. Guardado y coop

- `cintas.json` del mundo: de dónde a dónde, su largo, qué lleva y la carga
  con sus distancias. Se guarda la distancia entre cosas, no el lugar de
  cada una.
- Decide el anfitrión: qué sube, qué pasa y qué llega viaja como cambios.
  El avance lo cuenta cada PC.
- Lo que se mueve (balsa, lomo de titán) solo se une dentro de sí mismo.
- Desarmar un cofre o rodillo devuelve la cinta y su carga a quien la puso,
  o al anfitrión.

## 9. Costo

- Menos de 0,4 ms por cuadro con 40 cintas llenas. Avanzar una cinta toca
  una sola distancia, no cada cosa.
- Una cinta que no encuentra qué subir vuelve a mirar cada medio segundo.
- Tope de 120 cintas por mundo y 500 cosas dibujadas.

## 10. Pruebas

- 60 por minuto exactos a 30, 60 y 144 cuadros; nada se pierde ni se
  duplica al repartir, juntar, llenar, recoger, guardar y cargar.
- Lo que nadie acepta no sube; el reparto salta la salida llena.
- Dos PCs con los mismos cambios terminan igual.
- En vivo (`--foto-cintas`): tender con la mano entre cofres, un rodillo que
  reparte, el filtro, saltarla caminando y los FPS con 40 cintas llenas.

## 11. Medido (2026-12-28, PC del dueño, calidad media, release)

- 43 cintas con 406 cosas a la vista: 60 FPS (el tope de la pantalla),
  0,32 ms de media y 1,25 ms el peor de 2723 cuadros, con guardados
  incluidos. En una corrida anterior un solo cuadro llegó a 14,3 ms; no se
  repitió y no se encontró la causa.
- Lo quieto (bandas, barandas, patas) se rearma solo al cambiar algo o al
  caminar 1 u; lo que queda detrás de la vista no se arma.
- Falta: dos personas a la vez, una GTX 1060 y la cinta sobre un titán.
