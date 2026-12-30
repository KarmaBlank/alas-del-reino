# Mapa, cartografía y marcas del jugador

Estado: **Aprobado** (pedido del dueño el 2026-12-09, por el
orquestador). Reemplaza las marcas automáticas de la brújula
(`colosales.md` §11.8, `aldeas_y_liga.md` §14.5, `coop_loop.md` §6,
`tutorial_combate.md` §2.1).

## 1. Qué pidió el dueño

> «En el minimapa de abajo a la derecha, que no se marque nada. […] Tienes
> un minimapa, pero nada está marcado. Vos marcas. No el juego… debería
> de poder seguir cartografiando. Deberías de tener un mapa que pudieras
> ir cartografiando. Y vos podés ir marcando cosas. Estaría bueno que te
> pudieras craftear un catalejo y que con el catalejo pudieras marcar y
> dejar un punto, un haz de luz a lo lejos.»

En su captura, el minimapa traía montones de nombres encimados
(«Bruanlin caserío 22 km», «Isla nadadora», «Manta de nubes»…). Además,
el marcador grande del Armero tapaba el centro de la pantalla.

La idea es que el mundo se descubra **mirando**: el juego no te dice
dónde están las cosas. Tú las ves, las marcas y las dibujas en tu mapa.

## 2. Minimapa limpio (abajo a la derecha)

Es el mismo círculo de papel de siempre (`CoopRadar`), ahora **siempre
visible**.

**Qué muestra:**

- El **terreno cartografiado** alrededor (§3). Lo que no has
  cartografiado queda en papel en blanco.
- **Tu flecha** al centro. Arriba es hacia donde miras.
- Una **N** pequeña en el borde, que gira con la vista.
- **Tus marcas** (§5), solo con su ícono. Las que quedan fuera del
  alcance van más chicas, pegadas al borde.
- En el coop, los **demás jugadores**: un punto de su color, sin nombre
  ni distancia.

**Qué ya no muestra:**

- Ningún nombre ni distancia.
- Ni santuarios, ni el claro de práctica, ni titanes, ni aldeas.

**El alcance** es de 600 u (~5 km) del centro al borde, igual que antes.

**Tutorial**: no marca nada, ni en el minimapa ni en pantalla (dueño,
2026-12-28; antes, un ◇ en la meta de cada paso).

**Los titanes** dejan de salir en la brújula. Los rumores de los
aldeanos (`colosales.md` §11.8.1) se quedan como frase («dicen que…»),
sin marca. La brújula ya no los alcanza de 3 ni de 9 km.

## 3. Cartografía: el mapa se revela donde estuviste

### 3.1. La grilla

- El planeta se divide como un **cubo inflado**: 6 caras de 512 × 512
  celdas.
  - Una celda mide ~38 u (~330 m) en el centro de la cara y ~22 u en
    las esquinas.
  - En total, 1,57 millones de celdas.
- Las celdas se agrupan en **trozos de 32 × 32**. Un trozo se crea al
  tocarlo por primera vez y guarda:
  - un bit por celda (cartografiada o no);
  - su color, cuando ya se calculó.
- Todo es puro (`src/Features/Map/Domain/`) y se prueba.

### 3.2. Qué se revela

Cada 0,25 s se revela un **disco** alrededor del viajero:

- **A pie**: radio de 180 u (~1,5 km).
- **Desde lo alto**: el radio suma 1,2 × la altura sobre el suelo, hasta
  1200 u. Por eso volar alto o subir a un cerro cartografía mucho más.
- **Con el catalejo** (§6), mirando con zoom: cada 0,5 s se revela
  además un disco de 150 u alrededor del punto al que apuntas, si está a
  menos de 4000 u. Así se cartografía desde lejos.

### 3.3. El color de cada celda

Se calcula una vez por celda y se guarda en memoria. Al cargar la
partida se vuelve a calcular a partir de la semilla; no se guarda en
disco.

- Sale de 3 muestras del terreno (`TerrainSampler.sample`):
  - el color del bioma;
  - un sombreado de relieve, con luz del noroeste;
  - el agua, en un azul de mapa según la hondura.
- Para que parezca pintado a mano, el color se mezcla un **20 % con el
  papel**.
- Una muestra cuesta ~37 µs en depuración. Por eso todo lo del mapa
  vive en un **isolate propio** (`MapPainterWorker`), dueño de la grilla
  con sus colores y de su propio `TerrainSampler`. El hilo principal
  solo le pide:
  - revelar un disco;
  - dibujar una imagen (minimapa o mapa grande);
  - los trozos para guardar.
- Pinta del centro hacia afuera, así lo cercano aparece primero. Una
  celda entra al mapa recién pintada. No aparece de golpe porque el
  disco crece de a poco al andar y su borde es suave (§3.4).

### 3.4. Bordes

El borde entre lo cartografiado y lo blanco se dibuja suave (fundido de
~1 celda), como acuarela que se corre.

## 4. Mapa grande (tecla M)

- **M** abre el mapa a pantalla completa, en el papel del cuaderno
  (`UiColors`, `ui.md`). **M** o **Esc** lo cierra. El juego sigue
  detrás, como con el inventario.
- La **vista del planeta**, que estaba en la M, pasa a **Mayús+M**.
- **Proyección**: azimutal equidistante, centrada en un punto (al abrir,
  tú) y con el **norte arriba**.
  - El norte es el eje +Y del planeta. En el polo mismo, cualquier
    tangente sirve.
  - Las distancias desde el centro son reales.
  - Así funciona igual en cualquier punto de la esfera, sin las costuras
    de un mapa plano.
- **Navegar**:
  - la **rueda** acerca y aleja, con un radio visible de 150 u (~1,3 km)
    a 8000 u (~68 km);
  - **arrastrar** con el botón izquierdo mueve el centro (rota sobre la
    esfera);
  - **C** vuelve a centrar en ti.
- **Qué muestra**:
  - lo cartografiado (lo demás en papel);
  - tu flecha;
  - las marcas;
  - en el coop, los demás jugadores;
  - una escala gráfica abajo a la izquierda («1 km», «5 km»…).
- **Marcar**:
  - abajo hay una **paleta de 6 íconos** (§5) y el elegido queda
    resaltado;
  - **clic** en un lugar vacío pone una marca con ese ícono;
  - **clic** sobre una marca la quita;
  - **clic derecho** sobre una marca le prende o apaga el **haz** (§5.2).
- **Teclas con el mapa abierto**: 1–6 eligen el ícono.
- **Estilo** (`ui.md` R6–R10): velo `UiColors.scrim` detrás, título
  sobre el mundo con `UiShadows.text`, y las teclas al pie de la paleta
  con `UiKeyLegend` (Clic Marcar o quitar · Clic der. Haz de luz ·
  Arrastra Mover · Rueda Acercar · C Centrar · M Cerrar). Mientras está
  abierto se van con fundido la barra de herramientas, la tarjeta de
  primeros pasos y «Jugar con amigos».
- **Mando (pendiente)**: el stick izquierdo moverá el centro, los
  gatillos harán zoom, A marcará o quitará en el centro, X cambiará el
  ícono, Y alternará el haz y B cerrará. Hoy el mapa grande se usa con
  ratón y teclado; el catalejo sí anda con RT y B.
- El menú de pausa (ESC, `ui.md` §13) lo abre con «Mapa», que llama a
  `MapController.open()`. Al cerrar el mapa se vuelve al juego, no al
  menú.

## 5. Marcas del jugador

### 5.1. Datos

`MapMark`: `{id, dir (dirección unitaria), icon, beam}`.

- **Íconos**: estrella (dorada), bandera (roja), casa (tierra), gema
  (celeste), ojo (violeta), hoja (verde). Se dibujan con trazos simples
  en tinta, sin imágenes.
- **Tope**: 60 marcas. Con el tope lleno, la marca no se pone y avisa:
  «Tienes 60 marcas: quita alguna en el mapa (M)».
- **Dónde salen**:
  - en el mapa grande y en el minimapa (§2);
  - en el mundo, solo como haz, si lo tienen prendido.

### 5.2. El haz de luz

Es una columna vertical de luz con el color del ícono. Usa el material
de los santuarios (`beam.gdshader`).

- **Alto**: 300 u.
- **Ancho**: crece con la distancia, `max(1,5 u, 0,004 × distancia)`.
  Así se ve como una línea fina desde lejos, hasta el borde de la vista
  (4000 u).
- **Al llegar**: de 40 a 15 u se afina hasta desaparecer, para no
  encandilar cuando ya estás ahí. Fuera de ese radio se ve completo.
- Las marcas del catalejo nacen **con haz** y las del mapa **sin haz**;
  en el mapa se cambia con clic derecho.
- **Costo**: 1 dibujo por haz visible, con ≤ 60.

### 5.3. Donde ya entraste (dueño, 2026-12-28)

> «El mapa, aquí hay la opción de poner marcadores. […] Lo único que
> quedaría marcado serían los lugares de interés más importantes al
> momento de entrar, no desde antes.»

- El **mapa grande** anota solo los lugares importantes, y recién **al
  entrar**: ciudades, pueblos, aldeas de la liga y ruinas al llegar
  (≤ 60 u), y los santuarios al despertarlos. Sale de lo que la partida ya
  guarda, así que un mundo viejo los muestra también.
- Los caseríos y campamentos no: si te interesan, los marcas tú.
- Van en **tinta, sin color**, para no confundirlos con tus marcas: tres
  torres (ciudad), una casa (pueblo), dos columnas rotas (ruina) y dos
  anillos (santuario). Con su nombre si cabe sin tapar otro.
- **Nunca** en el minimapa ni en el mundo. El aviso de llegada dice
  «quedó en tu mapa (M)».
- `MapPlaces` (`src/Features/Map/Domain/MapPlaces.cs`), Dart puro.

## 6. Catalejo

### 6.1. El objeto y su receta

- **Objeto**: `catalejo` (herramienta, va en la barra).
- **Receta**: resina 2 + madera 2 + cuerda 1, **a mano**. Es la lente
  de resina pulida, para que llegue temprano.
  - Se aprende al recoger resina, que sale de los tocones y troncos de
    pino (`recursos.md` §2).
  - La eligió la sesión de recursos el 2026-12-09.
  - La de vidrio (horno), con cuero, queda para un catalejo mejor más
    adelante.

### 6.2. Uso

Con el catalejo en la mano, a pie, montado o volando:

1. **Clic izquierdo** (RT) **mira** por el catalejo:
   - zoom ×4: el campo de visión pasa a ¼, con un fundido de 0,25 s;
   - un aro de latón oscuro alrededor (viñeta) y una cruz fina al
     centro;
   - abajo, la distancia al punto al que apuntas («1,2 km») sobre el
     mundo, y debajo las teclas en papel (`UiKeyLegend`); el aro mide
     0,40 del lado corto y sube un poco para dejarles sitio. La barra de
     herramientas y la tarjeta de primeros pasos se van mientras miras,
     y al dejar de mirar todo se funde (`UiMotion.exit`) con la última
     vista;
   - la sensibilidad de la cámara baja a ×0,3;
   - la rueda ajusta el zoom de ×2 a ×8.
2. **Mirando**, **clic izquierdo** pone una marca con haz en el punto
   del suelo o del agua al que apuntas, con el último ícono elegido en
   el mapa.
   - El punto se busca con un rayo desde la cámara que avanza contra
     `floorRadius` y `surfaceRadius`, hasta 4000 u.
   - Si apuntas a una marca tuya (a menos de 2 % del ancho de la vista
     desde la cruz), la **quita**.
   - Sin suelo a menos de 4000 u: «Muy lejos».
3. **Clic derecho** (B) o **Esc** deja de mirar.
4. Mirando también se **cartografía a lo lejos** (§3.2).

**Haces mirando**: los haces se ven a través del catalejo. Las marcas
sin haz no se ven en el mundo.

## 7. Guardado y coop

- **Archivo**:
  `%APPDATA%\alas_del_reino\mundos\<semilla>\mapa.json`. Escritura
  atómica cada 30 s y al salir, como los titanes.
- **Qué guarda**:
  - `{"v":1,"trozos":{"<cara>:<tx>:<ty>":"<base64 de 128 bytes>"},
    "marcas":[{"id","x","y","z","i","haz"}]}`;
  - un trozo sin ninguna celda no se guarda;
  - lo típico son unos pocos KB; lo peor, ~260 KB.
- **Coop (propuesta)**: **cada jugador lleva su propio mapa**, y cada
  uno descubre el mundo. Se guarda en la máquina de cada uno, con la
  semilla del mundo.
  - **Fase 2**: las marcas de cada uno se ven en el mapa de los demás,
    con el color del jugador y en solo lectura, por el mensaje del
    coop. Queda fuera de este cambio.
  - Todo es serializable para eso: las marcas son datos puros con su
    dirección.

## 8. Rendimiento

- **Minimapa**: una imagen de 128 × 128, norte arriba, que se rehace
  cuando te mueves más de 12 u o llega color nuevo, a lo sumo 5 veces
  por segundo.
  - La dibuja el isolate: 0 ms del hilo principal, salvo pasarla a
    textura.
  - La rotación con la vista y el corrimiento hasta la próxima imagen
    van en el lienzo, cada cuadro.
- **Revelar**: se pide cada 0,25 s si te moviste más de 15 u o el
  radio cambió más de 20 u, y lo hace el isolate.
- **El isolate del color** no cuesta cuadros.
- **Mapa grande**: una imagen de 512 × 512, también en el isolate
  (~120 ms en depuración), que se rehace al acercar, alejar o arrastrar,
  con ≤ 1 rehecha cada 80 ms. Mientras llega la nueva, la anterior se
  corre y escala en el lienzo.
- **Haces**: ≤ 60 dibujos sin luz (normalmente pocos).

## 9. Pruebas

En `pruebas/Features/Map/`:

- **La grilla**:
  - ida y vuelta dirección → celda → centro (error < ½ celda);
  - vecinos en las aristas del cubo.
- **Revelar**:
  - el radio a pie y en lo alto;
  - celdas de un disco que cruza una arista;
  - nada fuera del disco.
- **Guardado**: ida y vuelta con trozos y marcas; los trozos vacíos no
  se guardan.
- **Marcas**:
  - poner, quitar y alternar el haz;
  - el tope de 60;
  - quitar la más cercana a un punto dentro de un ángulo.
- **Proyección del mapa grande**:
  - ida y vuelta pantalla ↔ dirección;
  - el norte arriba;
  - las distancias reales desde el centro.
- **El rayo del catalejo** contra un mundo de prueba (`FlightWorld`
  falso).
- **La receta** del catalejo, en el catálogo.

**Fotos**: `--foto-mapa <carpeta>` saca:

- el minimapa recién empezado y tras un vuelo alto;
- el mapa grande;
- la vista por el catalejo con un haz puesto;
- el haz visto de lejos y desde cerca.
