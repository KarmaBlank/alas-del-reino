# Spec: la doma se gana (la salvaje se monta y se aguanta)

**Estado:** Aprobado (dueño, 2026-12-28). Fase 1: monturas y ave del
inicio. Fase 2 (tímidas y curiosas que no se montan): sin empezar.

El dueño: «ahora domar no tiene que ser regalado, ¿no? Tendrías que poder
ganarte el domar a una criatura».

## 1. La idea

La comida te gana su **atención**; para que sea tuya pasas una prueba
según lo que es. Sin menús y sin repetir por repetir.

| Criatura | Cómo te la ganas | Fase |
|---|---|---|
| Montura de tierra, agua o anfibia | 3 corazones y **aguantar encima** | 1 |
| Voladora que se monta | Lo mismo, y a mitad de la prueba **despega** | 1 |
| Ave grande del inicio | Subir a su nido en lo alto, 3 bayas y **aguantar el primer vuelo** | 1 |
| Agresiva | Vencerla y apoyarle la mano, como siempre (`criaturas.md` §17.3) | ya está |
| Que no se monta (y las crías) | 3 corazones y H, como siempre | 2 la cambia |

Orden del juego: a pie y nadando → **balsa** (`balsa_y_viento.md`) →
montura de tierra o de agua → **volar**, el premio grande.

- La **vencida** no pide prueba: ya te la ganaste peleando.
- Fallar **no quita nada**, tampoco corazones: queda cerca de ti y
  alterada 12 s (con una comida, lista ya) y lo intentas otra vez.
- Las que ya son tuyas en una partida guardada lo siguen siendo.

## 2. Aguantar encima (`HoldOn`, dominio, a 60 Hz fijos)

- Empieza con 3 corazones a tu alcance: **E** («Súbete») o H. La que
  tenías afuera se guarda (una sola afuera, `combate.md` §7.1).
- La salvaje corre **sola**; tú no la llevas. Cada tanto da un **tirón**,
  en tres formas por tandas barajadas (de su semilla; nunca dos iguales
  seguidas): dobla de golpe a la
  **izquierda**, a la **derecha** o **frena y corcovea** (la de agua se
  hunde, la que vuela pica).
- Antes del tirón **avisa**: gira la cabeza hacia donde va a doblar, o
  la baja si va a frenar. Los **dos primeros** enseñan: avisan más y
  casi no resbalan. (2026-12-28, el dueño: «va muy rápido, no se
  entiende qué hay que hacer»; antes avisaba 0,55 s.)
- **Te inclinas** con ella: A o D hacia donde dobla, S si frena. Lo que
  cuenta es la dirección (coseno > 0,8 con la del tirón): apretar todo a
  la vez no sirve.

| Número | Valor |
|---|---|
| Aviso | 1,25 s la fácil, 0,85 s la más difícil; los dos primeros, 1,8 s |
| Entre tirones | 0,9–1,6 s, menos con la dificultad (hasta ×0,7) |
| Tirón | 0,9 s |
| Agarre que se va en un tirón mal aguantado | 0,75/s (hacia el otro lado, 1,1/s) × (1 + 0,3 × dificultad); en los dos primeros, ×0,4 |
| Agarre que vuelve | 0,07/s fuera del tirón |
| Se calma | 1 / (14 + 6 × dificultad) por segundo, y +3 % por cada tirón aguantado entero; mal aguantada se alborota: −0,18/s |

- Dificultad 0–1: `0,5 × (tamaño − 0,8) / 1,7`, +0,3 si es rara de comida
  (`criaturas.md` §17.12), +0,2 si vuela.
- Sin tocar nada, te caes a los 10–16 s, nunca en los dos primeros
  tirones. Con un error de vez en cuando, llegas; aguantando bien, en
  13 s la fácil y 17 s la más difícil.
- **Llegar a la calma**: es tuya, sigues montado y puedes irte con ella.
  Vínculo inicial 3 corazones.
- **Sin agarre**: te tira. Ruedas (0,9 s, sin daño); ella se aparta un
  poco y **se queda**: conserva sus corazones, te sigue 45 s y está
  alterada 12 s (`TrustRules.upsetTime`; su etiqueta cuenta lo que
  falta). **E** es soltarte a propósito: igual, sin rodar.
- **En el aire no te suelta**: baja y te tira al llegar al suelo (o al
  agua); en pleno corcovo, igual. Nadie se cae desde el cielo por fallar.

## 3. Por dónde corre

- Rumbo suave al azar; pasado **30 u** de donde empezó, vuelve.
- La de tierra mira 5 u adelante: si hay agua o una caída o subida de más
  de 45°, dobla hacia el lado libre. La de agua, al revés: no sale a
  tierra. Volando sube hasta 25 u y vuelve igual.
- La cámara y el viajero **giran con ella**, en 1.ª y 3.ª persona: la
  izquierda es siempre la izquierda.

## 4. Lo que se ve

- Los **corazones no se usan aquí**: son lo que ya te ganaste. Antes se
  llenaban de 3 a 5 con la calma y volvían atrás («como que se
  reinicia»). Mientras aguantas no salen.
- Bajo la mira (`WildCueView`), en **cada** tirón y no solo el primero:
  la **tecla** (A, D o S) con flechas hacia donde tira y un **aro que se
  cierra**: al tocar la tecla, tira. Ámbar avisa, rojo tira, verde vas
  bien. Debajo, qué hacer en una línea.
- Dos barras con su nombre: «Tu agarre» y «Se calma». El arco de la
  estamina no sale mientras tanto.
- Con riendas flojas lo dice desde el principio, no al caerte.
- El viajero se inclina de verdad con tus teclas, y ella gira la cabeza.
  Un tirón entero bien aguantado suena.

## 5. El ave del inicio

- Su nido queda en **una cumbre** a 300–700 u del inicio (antes, a un
  paseo de 120–260 u): el más alto de 64 puntos de tierra firme y, de
  ahí, cuesta arriba hasta que no sube más. En 8 planetas medidos queda
  hasta 141 u sobre el inicio (en los llanos, casi a la par). Al acercarte a 100 u (sus rocas ya existen) se corre al claro
  más cercano, sin rocas ni árboles a 6 u.
- El juego no lo marca (`mapa_y_marcas.md` §1). La salvaje **da vueltas
  sobre su cima** 25 s de cada 60, a 30 u de alto: se la ve de
  lejos.
- En el nido, 3 bayas la dejan **montar por primera vez** y despega.
  Mismas reglas de §2, y cada linaje vuela a su manera
  (`progreso_doma.md` §7). Pide **riendas de cobre**. Si fallas, te deja en el suelo
  y vuelve a su nido; hay que darle bayas otra vez.
- Las partidas que ya tenían ave no cambian.

## 6. Coop y guardado

- La prueba es de quien monta, y dura segundos: no se guarda. Solo se
  guarda el resultado, como cualquier domada.
- **Confianza**: es de cada jugador con cada criatura y la lleva su PC,
  también la del invitado (antes la del invitado no avanzaba: la movía
  el anfitrión y nadie contaba). Se guarda por la clave de la criatura
  (`TrustBook`, en memoria): si se va y vuelve a armarse, sigue igual.
- **El invitado avisa** al anfitrión con `f7doma` {`w` clave, `m` qué,
  `p` dónde}, cada 0,5 s y al momento en los cambios (`TameMode`):

| Qué | Lo que hace el anfitrión |
|---|---|
| Se la está ganando (1 ♥ o más) | No se va por la hora ni por el grupo |
| Le dio de comer | Lo sigue a él |
| La asustó | La tímida huye |
| La aguanta encima | La quita de la vista: los demás ven la montura de él |
| Se cayó o se soltó | Vuelve, donde se soltó |
| Es suya | Desaparece para todos y no vuelve a salir |

- Un aviso vale **4 s** (`TameClaims`): si se corta la conexión, la
  criatura vuelve. La monta uno solo: el primero.
- El anfitrión puebla cerca de **todos** los jugadores, mueve de verdad
  las que están a menos de 60 u de un invitado (30 Hz) y, si alguien
  anda a más de 250 u, le manda su propia lista con origen en él.

## 7. Presupuesto

< 0,05 ms por cuadro de CPU (una criatura, dos consultas al suelo). Sin
dibujo nuevo. Igual a 30 y a 60 FPS.

## 8. Pruebas

`HoldOnTest.cs`: sin tocar nada te caes; aguantando bien llegas en el
tiempo de la tabla; siempre la misma tecla o todas juntas no alcanza;
reaccionar 0,35 s tarde sí, y 0,9 s en la fácil; igual a 30 y 144 FPS;
avisa con tiempo; los dos primeros tirones no tiran a nadie.
`DomaEnSalaTest.cs`: un susto cuesta una vez; la confianza sigue tras
irse la criatura; no se va mientras te la ganas; quién la sigue, quién la
monta y cuándo vence; la tecla sale en cada tirón.
`RideTest.cs`: el nido está en una cima a 300–700 u; el ave en prueba
no es tuya hasta el final; al fallar vuelve al nido.

## 9. Medido (2026-12-28, release, 1080p, calidad media)

`--foto-doma-ganada`, jugador automático que se inclina 0,3 s después de
cada aviso: tierra 10,0 s, alada 13,1 s (sube a 27 u), agua 13,6 s, ave
del inicio 12,0 s (sube a 37 u). Sin inclinarse: te tira a los 5,2 s
(tierra) y 5,8 s (ave). 60 FPS en todas y ninguna quita vida. Con los
números de ahora, en 1000 semillas simuladas, dejar una tecla apretada
gana menos del 1 %.

Esos tiempos son de antes del 2026-12-29 (aviso de 0,55 s).

Sin probar: en una sala con dos jugadores.
