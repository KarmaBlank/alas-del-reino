# Spec: forja y hechizos — armas y magia que inventas tú

Estado: **Aprobado** (dueño, 2026-12-31: «Sí, y dale con todo, pruebas de calidad, pero ir publicando de una»). Lo hecho se marca
en sus fases.
Va junto con `combate_v3.md` (cómo se pelea) y `vida_y_economia.md` (quién te lo hace).

Pedido del dueño (2026-12-31, resumido): combinar hechizos y **crear los tuyos**, como
en Oblivion; varitas y cetros cuyo material da un efecto, y al combinar materiales sale
otro; espadas con forma, peso y rapidez propios, según el material y la raza del
herrero; cambiarle el ataque fuerte; ponerle elementos o imbuirla. Todo intuitivo e
inmersivo.

## 1. Reglas

1. **Se hace con las manos, no en una lista.** Pones cosas en el yunque o en el telar y
   ves cómo cambia lo que estás haciendo.
2. **Cada cosa que pones hace una sola cosa, y se nota.**
3. **Se prueba antes de terminar**, contra un muñeco al lado. Los materiales se gastan al
   sellarla.
4. **Nada sale mal.** No hay fallos al azar ni objetos rotos: hay armas raras.
5. **Quien no quiera, no lo toca**: la espada normal se hace de un clic y sirve.
6. Sin niveles de herrero ni de mago. Limita lo que **encontraste** y lo que **conoces**.
7. **Lo que hiciste se ve** (dueño, 2026-12-31: «armas, armaduras y complementos cambian
   visualmente según lo que se cree»). La malla sale de las mismas elecciones: el largo, la
   curva y el ancho de la hoja; el color y el brillo de cada material; el cristal encajado,
   que deja luz al moverse; la hechura de la raza del herrero. En armaduras, el corte y las
   placas; el complemento cuelga a la vista. Igual en la mano, en el cuerpo, en el suelo, en
   el ícono y para los amigos. Dos piezas distintas nunca se ven iguales.

## 2. La forja

En el yunque, con el metal caliente a la vista:

| Paso | Qué haces | Qué cambia |
|---|---|---|
| **Forma** | Martillas la punta y se alarga; los lados y se ensancha; el lomo y se curva | Alcance, arco, peso |
| **Empuñadura** | Corta, larga o doble | Una mano, dos manos o una en cada mano |
| **Material** | Uno para la hoja y, si quieres, otro para el filo | Peso, daño, elemento que acepta |
| **Golpe fuerte** | Encajas un **gesto** en el pomo | El ataque cargado |
| **Imbuir** | Un cristal con un elemento | Lo que deja al pegar |

### 2.1 El peso sale de la forma

No hay una tabla de espadas: la masa y dónde queda salen de **la forma y el material**.

- Lejos de la mano y pesada: lenta, barre, quiebra guardias.
- Corta y liviana: rápida, encadena, quiebra poco.
- Curva: corta mejor de paso y montado. Recta: mejor estocada.

La cuenta va por dentro. Al jugador se le dice en palabras («pesada en la punta, barre
lejos») y con la hoja moviéndose. La animación sigue al peso: es lo que la hace sentir.

| Estilo | Lo suyo |
|---|---|
| Una mano | La otra queda libre: antorcha, hechizo o gancho |
| Con escudo | La que más cubre |
| Dos manos | Alcance y quiebre |
| Dobles | Una por clic, muchas seguidas; casi no cubren |

### 2.2 Materiales

| Material | Peso | Lo suyo |
|---|---|---|
| Madera dura | Liviana | Acepta magia de sobra |
| Hueso | Liviano | Filo que se engancha y hiere de a poco |
| Cobre | Medio | Lleva el rayo |
| Hierro | Pesado | Quiebra y aguanta golpes |
| Plata | Liviana | Hiere a lo que sale de noche; guarda luz |
| Oro | Muy pesado | Lo imbuido dura y pega más |
| Diamante | Liviano | El filo entra en corazas |

Dos juntos suman lo de cada uno. **Algunas parejas hacen algo propio** (cobre y hierro:
el golpe fuerte descarga; plata y hueso: devuelve un poco de vida de noche). Son unas
ocho, no se anuncian, y el Códice las anota cuando te salen.

### 2.3 El golpe fuerte

Un **gesto** es una pieza que se encaja y se cambia cuando quieras: estocada larga, giro,
golpe al suelo, tajo que lanza una onda, salto y caída, contragolpe. Se consiguen de un
maestro, en una mazmorra o venciendo a quien lo usa.

Ninguno está prohibido en ningún arma. Un giro con dagas y uno con mandoble son dos
cosas distintas, porque el peso manda.

### 2.4 Herreros de cada raza

| Raza | Su estilo |
|---|---|
| Llaneros | Recta y pareja, buena montado |
| Roqueños | Ancha, corta y pesada, de capas |
| Silvanos | Curva y liviana, con madera viva |
| Mareños | Dentada, con nácar |
| Celestes | Muy larga y fina, casi sin peso |

Encargarle una da **su forma y su mano**. Si te haces amigo o le pagas, te enseña el
molde y la haces tú. Las razas inventadas de cada mundo sacan su estilo de la semilla.

### 2.5 La espada a tu medida (dueño, 2026-12-31)

«Que diga: la quiero más delgadita, larga o corta, más ligera, con esta forma curvada, con
este mango, y sea como una katana, con los movimientos de un set ligero». No hay un botón
«katana»: sale de elegir hoja larga, delgada y curva con mango largo.

| Se elige | Pasos | Cómo |
|---|---|---|
| **Largo** | 9 | Se arrastra la punta |
| **Ancho** | 5 | Se arrastra el filo |
| **Curva** | 5 | Se arrastra el medio del lomo |
| **Mango** | Corto (una mano) o largo (dos manos) | Dibujo |
| **Guarda** | Cruz, redonda o sin guarda | Dibujo |
| **Forro** | Cuero, madera o tela trenzada | Color |
| **Material** | Madera, hueso, cobre, hierro | Lo que tengas |
| **Escudo** | Ninguno o uno de §2.6 (solo con mango corto) | Dibujo |

**El peso manda** (`ForgedBlade`). La espada de siempre pesa 1.

| | Liviana (0,45) | Media (1) | Pesada (2,2) |
|---|---|---|---|
| Rapidez | ×1,28 | ×1 | ×0,7 |
| Ventana de parry | **0,26 s** | 0,19 s | 0,10 s |
| Daño que pasa al bloquear | **50 %** | 33 % | 20 % |
| Estamina al bloquear | ×1,45 | ×1,1 | ×0,8 |
| Quiebre de cada golpe | poco | medio | mucho |

- **Entre más ligera, mejor el parry y peor el bloqueo.** Es la regla, sin excepciones.
- El daño por segundo es parejo (±15 %): la liviana pega seguido, la pesada pega fuerte.
- **Movimientos**: por debajo de 0,85 de peso cambia el juego de golpes: tajo de abajo
  hacia arriba, revés y corte de arriba, en vez de tajo, revés y estocada.
- **La receta es el identificador del objeto** (`forja_` y ocho cifras). Por eso se guarda
  en los mundos de siempre, viaja a los amigos y se ve igual en la mano, en el cuerpo, en el
  suelo y en el ícono, sin datos aparte.

**En el yunque** (v0.25.0): arriba de las recetas está «Forjar espada». La hoja se
dibuja grande y se arrastra con el mouse de la punta, del filo y del lomo; detrás queda la
silueta de la espada común para comparar. Lo demás son botones. Cinco barras dicen cuánto
gana o pierde contra la común (la raya del medio): velocidad, daño, alcance, parry y bloqueo.
Ningún número. Se encarga como cualquier receta; lo que gasta crece con el peso.

El dibujo de la mesa, el ícono y la malla salen de la misma cuenta (`ForgedMesh.At`), así que
no hay una forma que se vea distinta en la mano. La recta tiene dos filos y acaba al medio;
la curva tiene uno solo y la punta sube hasta el lomo.

### 2.6 Escudos: muchas formas (dueño, 2026-12-31)

El escudo **es para bloquear**. También hace parry, con menos ventana que una hoja liviana.

| Forma | Pasa | Estamina | Parry | Rapidez del arma |
|---|---|---|---|---|
| **Broquel**: chico, de puño | 14 % | ×0,75 | **0,16 s** | ×1 |
| **Redondo**: el de siempre | 5 % | ×0,5 | 0,12 s | ×0,97 |
| **Cometa**: largo, cubre las piernas | 4 % | ×0,45 | 0,10 s | ×0,93 |
| **Torre**: una pared | **2 %** | **×0,35** | 0,07 s | ×0,86 |

### 2.7 Escudos de magia, y escudar a otro (dueño, 2026-12-31)

- **Quien usa magia tiene su escudo**: con bastón o varita, el clic derecho levanta la
  **Barrera** desde el principio, sin pergamino. Gasta maná mientras está arriba.
- **Cubre también a los tuyos**: tu criatura y los amigos que estén a menos de 2,5 u detrás o
  al lado tuyo reciben lo mismo que tú. Se ve el domo llegar hasta ellos.
- **El arquero no lleva escudo**: esquiva, o cambia de arma. Cambiar baja de golpe la que
  tenías, así que la defensa está lista en 0,15 s.
- **Cómo se ve** (`barrera.gdshader`): una cúpula de 2,5 u, lo que de verdad cubre, con un
  aro en el suelo, más luz del lado hacia donde miras y una onda que la recorre cuando para
  un golpe. Por dentro es casi transparente. La compañera que está debajo no recibe el golpe
  (`ActionFight.WardOver`); a un amigo lo resuelve su PC con la misma cuenta. Lo que llega por
  la espalda del mago no lo para.
- El pergamino de la Barrera ya no se hace; los que había se quedan en la mochila.
- Después, con el telar (§4): la forma del escudo mágico la eliges tú (disco, muro, domo).

## 3. Cetros y varitas

| Parte | Qué decide |
|---|---|
| **Largo** | Varita: rápida. Cetro: normal. Bastón: lo grande, más grande |
| **Cuerpo** | Un material o dos, con la misma tabla de §2.2 llevada a la magia |
| **Cabeza** | El cristal: qué elemento sale más fuerte |

En la magia: la madera cura más, el cobre hace que salte a otro, el hierro empuja, la
plata alcanza más lejos, el oro dura más y el diamante lo parte en tres.

## 4. Crear un hechizo

En el **telar**: el mundo está tejido, y un hechizo es un tejido chico. Se arma con
**tres hilos**, y mientras los pones el hechizo se ve funcionando en el aire:

| Hilo | Contesta | Opciones |
|---|---|---|
| **Elemento** | ¿De qué es? | Fuego, agua, hielo, rayo, planta, tierra, luz |
| **Forma** | ¿Cómo sale? | Bola, haz, chorro, en el suelo, alrededor tuyo, desde el cielo |
| **Remate** | ¿Qué hace al final? | Estalla, rebota, se parte, atrae, persigue, se queda |

- 7 × 6 × 6 = **252 hechizos**, y con 19 hilos ya los tienes todos. Fuego + suelo + se
  queda es una hoguera; luz + alrededor + se queda, un refugio que cura; rayo + bola +
  rebota, una bola loca en una cueva.
- **Le pones nombre** y eliges su color dentro de los de su elemento. Se puede regalar.
- **Dos elementos** en uno: con dos cristales. Cumplen las reglas de `combate_v3.md`
  §6.1: agua y rayo ya van juntos.
- **Lo que cuesta** sale de lo que hace: más grande o más largo gasta más maná. No hay
  hechizo gratis ni invencible, y el telar te lo muestra creciendo o adelgazando.
- Llevas **cuatro** a mano y cambias con la **R**. Clic lanza, cargar lo agranda y clic
  derecho defiende con su elemento: los tres gestos de siempre.
- Quien no quiera crear usa el que trae cada elemento.
- Los elementos vienen de santuarios mayores; las formas y los remates, de criptas,
  sabios y criaturas que los usan.
- Un hechizo tuyo se puede **imbuir en un arma**: sale con el golpe fuerte.

## 5. Que no se rompa

- **Tope**: entre lo primero y lo mejor, ×1,5 de daño (`combate_v3.md` §2). Lo especial
  compra otra manera de jugar, no más número.
- `StyleBalance` prueba solo **todas** las combinaciones: 252 hechizos y las armas de
  cada forma y material. Si una se pasa de ±15 % de su grupo, se corrige su costo o su
  tiempo, no se prohíbe.
- **Guardado y coop**: un arma es su receta (unos pocos números) y se arma igual en todas
  las PCs. Hoy el inventario guarda «tipo y cantidad»: hace falta que un objeto pueda
  llevar datos propios. Es lo primero a construir y lo más delicado; las armas de antes
  se conservan.
- **Dibujo**: la hoja y el cetro salen de una fórmula con esos mismos números. Lo que se
  ve es lo que pega (`combate.md` §19).

## 6. Fases

1. (v0.25.0) **Objetos con datos propios**, y la forja con forma, empuñadura, material y escudos
   (§2.5, §2.6), más la Barrera que cubre a los tuyos (§2.7).
2. **Golpes fuertes** intercambiables e imbuir con un elemento.
3. **El telar de hechizos** con los siete elementos.
4. **Cetros de dos materiales**, parejas secretas y herreros de cada raza.
