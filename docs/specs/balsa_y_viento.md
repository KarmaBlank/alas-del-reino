# Balsa y viento

Estado: **Aprobado** (dueño, 2026-12-28: «barcos, balsas se pueden
crear. La magia, por ejemplo, puede generar viento»; a la propuesta de
empezar por el viento y la balsa: «Sí, empieza»). Los números son míos.

La primera parte de `progresion_y_automatizacion.md` §6.3: pocas reglas que
valen para todo. Aquí, una: **el viento empuja las velas y lo que flota**,
venga del clima o de un hechizo.

## 1. Qué se siente

Pones unos troncos en el agua, te subes y se mecen con las olas. Les armas
encima lo que quieras con el mismo martillo. Con la espadilla remas y
doblas; con una vela te lleva el viento. Nada de menús: lo que la balsa
hace se ve en la vela, en la estela y en cómo se hunde.

## 2. Armarla

- Tres piezas nuevas en el catálogo del martillo, pestaña **Balsa**:

| Pieza | Encaje | Para qué |
|---|---|---|
| Troncos de balsa | celda | Flotan y se pisan. La primera, puesta sobre el agua, hace nacer la balsa |
| Mástil con vela | libre | La empuja el viento |
| Espadilla | libre | El remo de popa: rema y dobla |

- El resto de las piezas (paredes, cofre, farol, techo) se ponen sobre los
  troncos como en tierra.
- **Solo nace en el agua**, con al menos 0,6 u de hondo. Los troncos nuevos
  se ponen pegados a otros troncos.
- **Peso**: cada tronco aguanta 6. La madera pesa 1; piedra, sillar,
  ladrillo y adobe, 3. Cargada se hunde más y va más lenta. No se puede
  pasar del tope: «La balsa no aguanta más peso». Nunca se hunde.
- Los troncos van siempre a flor de agua y en su celda, aunque el martillo
  esté sin grilla. Nadando no se construye: el primero se pone desde la
  orilla.
- **Subirse**: nadando contra el borde, te trepas solo (0,35 s).
- Quitar un tronco que parte la balsa en dos, o que deja una pieza sin
  apoyo, no se puede. Al quitar la última pieza, la balsa desaparece.
- Lo del campamento (fogata, cama) no va encima, igual que en un titán.

## 3. Cómo flota (`RaftBody`, Dart puro)

- Paso fijo de **60 Hz** con acumulador; se dibuja interpolado. No depende
  de los FPS.
- En cada paso se pregunta la altura del agua en cinco puntos (centro,
  proa, popa y costados): sale la altura y la inclinación. Las siguen dos
  resortes críticos, así no tiembla.
- El agua que mira es la de verdad, sin contar el piso de la propia balsa.
- **Encallar**: con menos de 0,16 u de agua en un borde y el fondo
  subiendo hacia donde va, frena y queda en la orilla o en el banco de
  arena; remando hacia atrás sale. Si el fondo es parejo solo roza: una
  ola que baja no la traba.
- La quilla: casi no resbala de costado. Suelta, se frena sola y se mece.

## 4. Moverla

- **E en la espadilla**: la tomas. W y S reman, A y D doblan, Espacio iza o
  recoge las velas, E la suelta. Vas de pie, a la derecha del remo, con la
  izquierda en el puño (el puño va justo ahí, en primera y en tercera
  persona). Al tomarla la vista gira hacia la proa (0,45 s); después miras
  libre y la vista gira con la balsa.
- Con la espadilla, la derecha solo puede llevar varita o bastón: lo demás
  se guarda y el martillo no apunta.
- **Remo**: hasta 2,6 u/s (nadar con impulso da 2,2: la balsa vacía es más
  rápida).
- **Vela**: la fuerza es la del viento del clima (`clima.md` §11) según el
  ángulo entre la proa y el viento: de atrás y de costado, toda; de
  frente a menos de 40°, nada. Con brisa ~3 u/s; con tormenta, hasta 7. En
  el agua siempre hay algo de brisa (0,2). La vela se orienta sola.
- Cada vela suma, con rendimiento decreciente: dos empujan 1,6 veces.
- Con la espadilla suelta la balsa sigue con la vela puesta y no dobla.

## 5. El hechizo Soplo

- **Soplo**: un cono de viento de 14 u hacia donde miras, 1,2 s, 15 de
  maná. Se aprende con pergamino, como los demás.
- Llena las velas que toca (también desde la misma balsa) y empuja a la
  balsa hacia donde sopla; empuja lo suelto que flota.
- Se ve: 26 vetas de aire en espiral que recorren el cono y se afinan
  hasta nada en las puntas, al nacer y al morir. Una llamada de dibujo.
- No daña ni abre pelea.

## 6. Quien va encima

- La cubierta lleva al viajero, a la criatura y al ave igual que el lomo de
  un titán (`colosales.md` §12.6.3): se mueve **antes** de la física del
  cuadro, así nadie tiembla. Meta: < 2 mm por cuadro.
- Primera y tercera persona, iguales; solo cambia la cámara.

## 7. Coop y guardado

- La balsa es una base con `lomo: 'balsa:<id>'`: guarda su marco y sus
  piezas en el formato de siempre.
- La mueve quien lleva la espadilla; si nadie, el anfitrión. Manda su pose
  8 veces por segundo; los demás la siguen suave.

## 8. Presupuesto

≤ 0,3 ms de CPU por cuadro con una balsa cerca. Las de más de 400 u
quedan quietas donde están. La vela, una llamada de dibujo.

## 9. Pruebas

- Puras: flota a la altura del agua, igual a 30 y a 60 FPS; no pasa el tope
  de peso; la vela no empuja contra el viento; encalla; la balsa no se
  parte.
- En el juego: `--foto-balsa <carpeta>`: armarla, remar, izar, soplar,
  tormenta, en primera y tercera persona, con el temblor y los FPS.
- Medido (2026-12-28, calidad media, 60 FPS): remo 2,56 u/s; vela con
  brisa 2,25; con Soplo 6,0; en tormenta 4,85 con rachas de 0,6 (el tope
  de 7 es con viento 1). Tiembla 0,7 mm por cuadro navegando (peor 2,4).
  Cuesta ~0,1 ms, con picos sueltos de hasta 1,9.

## 10. Fuera de este trabajo

Barcos grandes, rutas automáticas, criaturas que tiran, anclas y daño. El
fuego que hace subir el aire y el hielo que congela el agua siguen como
borrador.
