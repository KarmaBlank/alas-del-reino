# Spec: progreso de la doma (de las chicas a las gigantes)

**Estado:** Aprobado (dueño, 2026-12-28: «Sí, prográmalo») y programado.

El dueño: «¿Qué me impide a mí domar a criaturas gigantes al minuto 1?
¿Cuál es el progreso de ir capturando criaturas?»

Sigue a `doma_ganada.md`: esa dice **cómo** se gana una montura; esta,
**cuándo** se puede.

## 1. La idea

Tres frenos que se ven y se entienden jugando: **riendas**, **comida** y
**distancia**. Sin nivel mínimo, sin candados y sin que el juego marque
adónde ir. Siempre puedes subirte a cualquiera: si te falta algo, lo notas
en las manos.

| Clase | Riendas | Comida (3 corazones) | Dónde |
|---|---|---|---|
| **Chica** | ninguna | su favorita, cruda (como hoy) | en todas partes |
| **Mediana** | de fibra | su favorita, cruda | en todas partes |
| **Grande** | de cobre | un plato cocinado | casi siempre a más de 700 u del inicio |
| **Gigante** | de hierro | un plato en su punto | casi siempre a más de 1500 u |

- La que **vuela** pide las riendas de la clase siguiente (tope hierro).
- El **ave del inicio**: 3 bayas y riendas de cobre.
- Las **legendarias**: su condición de siempre, más riendas de hierro.

## 2. La clase sale del mundo

Las que se montan (32 en cada uno de los 30 mundos medidos, de media) se
ordenan por tamaño medio (empate: por número): **9 chicas, 11 medianas, 8
grandes y 4 gigantes**.

Las que se montan solo por su cuerpo (`criaturas.md` §19.4, unas 12 más por
mundo) no ocupan puesto: toman la clase de las de su tamaño. Así las demás
siguen pidiendo lo mismo.

Por puesto y no por medida fija: con cortes fijos (1,3 / 1,6 / 1,9) había
mundos con 7 gigantes y mundos con una. Así todos tienen la misma escalera.
Los cortes reales, en 6 mundos: chica hasta 1,32–1,43; mediana hasta
1,56–1,76; gigante desde 1,78–2,11.

La clase es de la **especie**, no del ejemplar: lo que aprendes con una
vale para todas. Las que no se montan no tienen clase (fase 2 de
`doma_ganada.md`).

## 3. Riendas

- Un objeto de la mochila. No se gasta ni se equipa: al subirte se usa la
  mejor que tengas, y **se ve en tus manos**, en primera y tercera persona.
- La de cobre sirve también para las chicas y medianas, y así todas.

| Riendas | Se hacen con | Dónde |
|---|---|---|
| De fibra | 6 fibra, 2 cuerda | a mano |
| De cobre | 2 lingotes de cobre, 2 cuero, 2 cuerda | yunque |
| De hierro | 3 lingotes de hierro, 3 cuero, 1 riendas de cobre | yunque |

**Si te faltan**: te subes igual y se te resbalan las manos. El agarre no
vuelve entre tirones y además se va solo:

| Clases que faltan | Agarre que se va | Aguantas como mucho |
|---|---|---|
| 1 | 0,12/s | 8,3 s |
| 2 | 0,25/s | 4 s |
| 3 | 0,5/s | 2 s |

Calmarla toma 9 s o más, así que sin sus riendas no se llega nunca, por
bien que juegues. Al caer, una línea: «Se te resbalan las manos: con
mejores riendas la aguantas». Fallar por esto no le quita el corazón: no
fue culpa tuya. Con el ave, te devuelve las 3 bayas.

En el código: `Reins` y `MountClass` (`creatures/domain/MountClass.cs`),
`HoldOn.missing` y `ReinsView` (dos cuerdas de las manos a los lados de la
cabeza, colgando; en el tirón se tensan).

## 4. Comida

- **Chica y mediana**: como hoy. La favorita da un corazón, otra da ¼.
- **Grande**: la favorita cruda da medio corazón; cualquier **plato**, uno.
- **Gigante**: la cruda «le queda chica»: no suma ni se gasta. Un plato da
  medio corazón; un plato **en su punto** (`DishGrade.fine`), uno.
- El plato quemado cuenta como comida cruda que no es su favorita.
- Las **exigentes** (`criaturas.md` §17.12) siguen pidiendo lo suyo y no
  un plato.

Un plato va solo a la salvaje **que miras** (`FoodClick.isDish`): si no
miras a ninguna, te lo comes tú o tu montura, como siempre. La cría come
como una chica.

El Códice dice, de cada especie que ya conoces, su clase y qué pide.

Sin objetos nuevos: usa la cocina que ya existe y le da un motivo a
clavar el punto.

## 5. Distancia y nivel

Desde el inicio del mundo (de la semilla: igual para todos en coop), en
línea recta. Cerca, el peso con que sale cada clase baja:

| Clase | Cerca es a menos de | Peso cerca |
|---|---|---|
| Mediana | 150 u | ×0,3 |
| Grande | 700 u | ×0,15 |
| Gigante | 1500 u | ×0,05 |

No es cero a propósito: de vez en cuando pasa una gigante cerca, te subes,
no la aguantas y ya sabes qué quieres.

- La **ranura de la orilla** (`criaturas.md` §5.1.1) respeta lo mismo.
  Cerca del inicio puede no haber montura de agua grande: ahí sirve la
  balsa.
- La **montura del inicio** pasa a ser siempre una **chica de tierra**: la
  que más sale ahí y, si no vive ninguna, la chica de tierra más chica del
  mundo.

**Nivel de las salvajes** (hoy 2–6 al azar, sin mirar dónde ni cuál):

`2 + azar(0–2) + distancia/400 (tope 12) + 2 por clase sobre chica`

Junto al inicio, 2–4. Una gigante a 1500 u, 11–13. El tope es 20.

## 6. Vencer es la otra puerta

La que vences acepta tu mano sin riendas ni plato, como siempre: ya te la
ganaste. La frena su nivel (§5).

La gigante recién tuya empieza en **nivel 1**, como todas: ser grande la
hace más aguantadora (unos 20 % más de vida), no la mejor de entrada. Hay
que criarla.

## 7. Las aves del inicio

Cada linaje, su manera de volar en la prueba (mismo control):

| Linaje | Tirones | Dificultad |
|---|---|---|
| Hamsa | suaves, a ras del agua; casi no frena | 0,2 |
| Fénix | giros largos (×1,4 de duración, ×1,3 de descanso) | 0,35 |
| Adarna | cortos y seguidos (×0,65 y ×0,6) | 0,45 |
| Garuda | sube y pica: la mitad son «frena» | 0,6 |

Vuela **bajo las nubes** siempre que el suelo lo deja (las cumbres altas
quedan dentro). Mientras estés en una, cada tirón sale también escrito: ahí
no se ve hacia dónde gira la cabeza. Las nubes no se abren (`clouds.md`
§4.1).

Caer porque te tiró no quita vida, ni desde el lomo de una gigante (2 u).

## 8. Cómo se recorre

1. **A pie**: una chica con comida en la mano. Ya tienes montura.
2. **Fibra y cuerda**: riendas de fibra y las medianas. Con la balsa, las
   costas.
3. **Cobre**: pico, horno y yunque; cuero de la caza; tu primera olla. Las
   grandes y **el ave**: a volar.
4. **Hierro**: hondo en las cuevas; cocinar en su punto; volar lejos. Las
   gigantes y las mejores voladoras.
5. **Legendarias**.

## 9. Lo que no cambia

- Lo que ya domaste es tuyo y lo montas sin riendas.
- Se aplica igual a los mundos de antes (Códice clásico incluido): cambia
  qué sale de ahí en adelante, no lo guardado.

## 10. Medido antes de programar

Simulación con el terreno, los hábitats y el inicio reales de 6 mundos
(semillas 7, 42, 99, 777, 2024, 31337), 400 puntos por anillo:

| | Hoy | Con §5 |
|---|---|---|
| Gigantes entre lo que sale a menos de 1500 u | 131 | 8 |
| Gigante más cercana (sin contar esas raras) | 26–337 u | 1636–2689 u |

Más allá de 1500 u hay gigantes en los 6. A 1640 u, corriendo (4,2 u/s),
son unos 6 min y medio. Chicas de tierra: 8 o 9 en cada mundo.

## 11. Rendimiento y pruebas

- La clase se calcula una vez por Códice. La distancia, una resta por
  ranura. Presupuesto: < 0,01 ms por repoblado.
- Pruebas: 9/11/8/4 en 30 semillas; con una clase de menos no se gana en
  1000 semillas inclinándose perfecto; con las justas, reaccionando 0,35 s
  después del aviso, sí; montura del inicio chica y de tierra en 30
  semillas; una gigante a menos de 4000 u en 30 semillas; platos y
  quemados; nivel por distancia.
- En vivo: gigante sin riendas y con ellas, los cuatro linajes, 60 FPS.
- Coop: cada quien usa sus riendas; el reparto y el nivel salen de la
  semilla y la distancia.

## 11. Medido en el juego (release, 2026-12-28)

- Gigante sin riendas: te tira a los 2,0 s; con las de hierro, tuya en
  11,0 s. De tierra 9,9 s, alada 11,3, de agua 10,5; aves 10,8–13,2 s.
- 59–62 FPS. Salir despedido del lomo de una gigante no quita vida.
- Dentro de una nube manda el aviso escrito.
- Sin comprobar: dos jugadores, alguien al teclado, GTX 1060, 30 FPS en
  vivo y el costo del repoblado (§10). En primera persona el cuello tapa
  casi todas las riendas.
