/// Todas las teclas por secciones, para el panel F1 (`guia.md` §4). Si una
/// tecla cambia en su spec, se cambia aquí también.
const List<(String, List<(String, String)>)> controlSections = [
  (
    'A pie',
    [
      ('WASD', 'caminar hacia donde mira la cámara'),
      ('Shift', 'correr'),
      ('Espacio', 'saltar'),
      ('Ctrl', 'esquivar'),
      (
        'Mantener C',
        'agacharte (más lento; en pasto alto o arbustos no te ven)',
      ),
      ('Cayendo: W / S', 'picada / abrirse y frenar'),
      ('E', 'montar el ave (de frente, junto a ella)'),
      ('X', 'llamar al ave'),
    ],
  ),
  (
    'Volando',
    [
      ('W / S', 'subir / bajar'),
      ('A / D', 'girar'),
      ('Espacio', 'aletear'),
      ('Shift', 'impulso'),
      ('E', 'bajarte (también en el aire)'),
    ],
  ),
  (
    'Cámara',
    [
      ('Clic', 'capturar el mouse para mirar'),
      ('Rueda', 'volando: zoom / primera persona'),
      ('Mayús + rueda', 'zoom siempre (a pie la rueda es la barra)'),
      ('Esc', 'soltar el mouse · menú'),
      ('M', 'ver el planeta'),
    ],
  ),
  (
    'Recursos e inventario',
    [
      ('Tab', 'abrir / cerrar el inventario (armar cosas)'),
      ('1–8 o rueda', 'elegir en la barra'),
      ('Clic', 'usar lo que tienes en la mano (golpear, poner)'),
      ('E', 'recoger · interactuar'),
      ('Mantener E', 'arrancar, desarmar, descansar'),
      ('T', 'antorcha'),
      ('En el inventario: Q / R', 'tirar / ordenar'),
    ],
  ),
  (
    'Criaturas',
    [
      ('Mantener H', 'extender la mano (vincularte)'),
      ('V', 'sacar / guardar la compañera'),
      ('Mantener V', 'rueda: elegir ave o compañera (ratón o 1–5)'),
      ('X', 'llamarla (y al ave)'),
      ('E', 'montarla'),
      ('J', 'Códice'),
    ],
  ),
  (
    'Pelea',
    [
      ('Clic derecho', 'retar a una criatura'),
      ('1–4', 'técnicas'),
      ('5', 'defender'),
      ('6', 'cambiar de compañera'),
      ('Intro', 'terminar el turno'),
      ('Clic', 'arco o espada'),
    ],
  ),
  (
    'Construir y viajar',
    [
      ('B', 'entrar / salir de construir (junto a una fogata)'),
      ('WASD · E / Q', 'mover la cámara · subir / bajar'),
      ('1–9 · F', 'elegir pieza · cambiar de página'),
      ('R', 'girar'),
      ('Clic / clic derecho', 'poner / desarmar'),
      ('Ctrl+Z', 'deshacer'),
      ('Y', 'viaje rápido (en una fogata o santuario)'),
      ('G', 'equipo del ave'),
      ('E', 'cofre, olla o establo'),
    ],
  ),
  (
    'Pesca',
    [
      ('Mantener clic', 'cargar el lance (con la caña)'),
      ('Soltar · clic', 'lanzar · enganchar'),
      ('A / D o ratón', 'jalar al lado contrario del pez'),
      ('Mantener clic', 'recoger el sedal (con el pez cansado)'),
      ('Clic derecho', 'soltar la línea'),
      ('E', 'vaciar una trampa llena'),
    ],
  ),
  (
    'Carreras',
    [
      (
        'Cruzar el rayo',
        'de un santuario despierto, volando: carrera · revancha',
      ),
      ('N', 'abandonar · otro circuito'),
      ('Q', 'usar poder'),
      ('F', 'aletazo'),
    ],
  ),
  (
    'Otras',
    [
      ('F1', 'este panel'),
      ('F2', 'ocultar / mostrar «Primeros pasos»'),
      ('F9', 'nubes: media resolución / completas (comparar)'),
      ('F10', 'ocultar la barra'),
      ('Shift+T', 'adelantar una hora'),
      ('Shift+R', 'reaparecer'),
      ('Shift+B', 'otra ave'),
    ],
  ),
  (
    'Control',
    [
      ('Stick izq. / der.', 'volar / cámara'),
      ('A', 'aletear'),
      ('B o RT', 'impulso'),
      ('X', 'montar'),
      ('Y · LB', 'poder · aletazo'),
      ('View · RB', 'carrera · nueva'),
      ('Start', 'menú'),
    ],
  ),
];
