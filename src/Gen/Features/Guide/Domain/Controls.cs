// Traducido de features/guide/domain/controls.dart.
#nullable disable
namespace Worldloom.Features.Guide.Domain;

public static partial class ControlsLib
{
    /// <summary>
    /// Todas las teclas por secciones, para el panel F1 (`guia.md` §4). Son
    /// las que atiende el código (`world_page.dart`, el martillo de
    /// `building_controller.dart`, el combate y los controladores de cada
    /// sistema): si una tecla cambia allí y en su spec, se cambia aquí también.
    /// </summary>
    public static readonly DartList<(string, DartList<(string, string)>)> ControlSections = DartList<(string, DartList<(string, string)>)>.Unmodifiable(new (string, DartList<(string, string)>)[]
    {
        ("A pie", DartList<(string, string)>.Unmodifiable(new (string, string)[]
        {
            ("WASD", "caminar hacia donde mira la cámara"),
            ("Shift", "correr"),
            ("Espacio", "saltar"),
            ("Ctrl", "esquivar"),
            ("Mantener C", "agacharte (más lento; en pasto alto o arbustos no te ven)"),
            ("Cayendo: W / S", "picada / abrirse y frenar"),
            ("En el aire: mantener Espacio", "planear (hilo de Viento)"),
            ("Mantener Q o el botón lateral", "gancho a donde miras; a tu criatura: montarla (hilo de Amarre)"),
            ("E", "montar el ave (de frente, junto a ella)"),
            ("X", "silbar: viene tu criatura (sin ella afuera, el ave)"),
        })),
        ("Volando", DartList<(string, string)>.Unmodifiable(new (string, string)[]
        {
            ("W / S", "subir / bajar"),
            ("A / D", "girar"),
            ("Mirar abajo", "bajar en picada, hasta en vertical"),
            ("Espacio", "aletear"),
            ("Shift", "impulso"),
            ("E", "bajarte (también en el aire)"),
        })),
        ("Cámara", DartList<(string, string)>.Unmodifiable(new (string, string)[]
        {
            ("Clic", "capturar el mouse para mirar"),
            ("F3", "cambiar la vista (también montado): 1.ª persona → 3.ª detrás → 3.ª de frente"),
            ("Esc", "soltar el mouse · ajustes"),
            ("M", "ver el planeta"),
        })),
        ("Recursos e inventario", DartList<(string, string)>.Unmodifiable(new (string, string)[]
        {
            ("Tab", "abrir / cerrar el inventario (armar cosas)"),
            ("1–8 o rueda", "elegir en la barra (también corriendo o saltando)"),
            ("Clic", "usar lo que tienes en la mano (golpear, poner)"),
            ("E", "recoger · interactuar"),
            ("Mantener E", "arrancar, desarmar, descansar"),
            ("T o clic", "prender / guardar la antorcha"),
            ("R mirando una fogata", "fijar ahí tu reaparición"),
            ("En el inventario: Q / R", "tirar / ordenar"),
            ("En el inventario: /", "buscar"),
            ("En el inventario: Shift + clic", "pasar entre barra y mochila"),
            ("En el inventario: clic derecho", "partir la pila"),
        })),
        ("Herramientas", DartList<(string, string)>.Unmodifiable(new (string, string)[]
        {
            ("Pico: clic", "picar donde miras (la piedra aguanta 3)"),
            ("Pico: mantener clic", "seguir picando: zanjas, pozos y túneles"),
            ("Tierra, piedra…: clic", "poner un montón donde se ve el fantasma"),
            ("Balde: clic", "tomar agua · con agua, echarla en un hoyo"),
            ("Armadura: clic", "ponértela (la anterior vuelve a la mochila)"),
            ("Shift + clic", "con la mano vacía, quitarte armadura y complemento"),
        })),
        ("Granja", DartList<(string, string)>.Unmodifiable(new (string, string)[]
        {
            ("Azada: clic y arrastrar", "arar (en tu base; un clic, una celda)"),
            ("Azada: clic derecho", "aplanar a tus pies (mantener) · en lo arado, volver a pasto"),
            ("Azada: Shift + clic derecho", "estaca para las ayudantes"),
            ("Semilla: clic o arrastrar", "sembrar una fila"),
            ("Regadera: clic", "llenarla en el agua · regar 3 × 3"),
            ("Clic o E", "cosechar una planta madura"),
            ("Dardo: clic", "lanzarlo (duerme a la presa)"),
            ("Jaula: clic", "armarla · E: sacar lo atrapado o levantarla"),
            ("Con un animal: clic", "soltarlo dentro del corral"),
            ("E", "dar de comer, recoger, cargar un animal"),
        })),
        ("Criaturas", DartList<(string, string)>.Unmodifiable(new (string, string)[]
        {
            ("Mantener H", "apoyar la mano (domar a la que confía o se rindió)"),
            ("V", "llamar o despedir a la equipada"),
            ("Tab", "tus criaturas: arrastra o Ctrl+clic para cambiar cuál va contigo"),
            ("X", "silbar: viene tu criatura"),
            ("E", "montarla (mirándola y a su lado) · tomar o incubar un huevo"),
            ("J", "libro: el Códice y el diario"),
            ("Montura de agua", ("en pantanos, orillas y bahías de la costa; se doma con peces " + "(pesca con caña) · el Códice dice dónde vive cada una")),
            ("En el libro: Q / E", "página anterior / siguiente"),
            ("En el libro: ← / →", "otra criatura"),
            ("En el libro: ↑ / ↓ · Intro", "elegir mejora · subirla"),
        })),
        ("Pelea (tiempo real)", DartList<(string, string)>.Unmodifiable(new (string, string)[]
        {
            ("Clic", "atacar (combo) · se abre la pelea al pegar"),
            ("Mantener clic", "golpe fuerte · con el arco, tensar"),
            ("Mantener clic derecho", "bloquear (justo a tiempo: parry)"),
            ("Ctrl", "esquivar"),
            ("Z", "orden a tu criatura (o clic de la rueda): mirando a una, «¡a esa!»; si no, «¡conmigo!»"),
            ("V", "llamar o despedir · montado: cambiar de criatura"),
            ("Montado: clic / clic derecho", "técnica básica / segunda"),
            ("Montado: Z · Ctrl", "técnica cargada · tu criatura esquiva"),
        })),
        ("Construir (martillo)", DartList<(string, string)>.Unmodifiable(new (string, string)[]
        {
            ("Clic", "colocar · mantenido, pinta"),
            ("Clic derecho", "desarmar lo apuntado"),
            ("Q", "elegir qué construir: estaciones, paredes, techos…"),
            ("R / Shift + R", "girar"),
            ("G", "grilla sí / no"),
            ("F", "copiar la pieza que miras"),
            ("Ctrl+Z", "deshacer"),
            ("B", "vista de obra (cámara libre, cerca de una fogata) · Esc o B sale"),
            ("V", "seleccionar (doble clic: toda la obra · Ctrl+clic: sumar · arrastrar: recuadro)"),
            ("M · Ctrl+C / Ctrl+V", "mover · copiar / pegar lo elegido"),
            ("Ctrl+S", "guardar lo elegido como plano"),
            ("Vista de obra: WASD · Espacio / Ctrl o C · Shift", "mover la cámara · subir / bajar · más rápido"),
            ("Vista de obra: Q · 1–9 · F", "catálogo · pieza · otra página"),
        })),
        ("Estaciones y ayudantes", DartList<(string, string)>.Unmodifiable(new (string, string)[]
        {
            ("Martillo · Q", "la mesa de trabajo, el horno y las demás están en «Estaciones»"),
            ("E en una estación", "encargar cosas y ver quién puede atenderla"),
            ("E en el establo", "elegir qué criaturas viven y trabajan ahí"),
            ("E mirando a quien trabaja", "cambiarle la tarea"),
            ("Un cofre al lado", "la estación toma de ahí lo que necesita y ahí deja lo que hace"),
            ("Animales de corral", "lazo o su comida en la mano para llevarlos · E con su comida: dos comidos tienen una cría"),
            ("Hablar con un aldeano", "algunos se mudan a tu base si hay un lecho libre"),
        })),
        ("Cofres y viaje", DartList<(string, string)>.Unmodifiable(new (string, string)[]
        {
            ("E", "abrir un cofre, la olla, el establo o una puerta"),
            ("K", "depositar en los cofres cercanos"),
            ("Cofre: flechas · Intro", "moverte · pasar la pila"),
            ("Cofre: Tab · 1–4", "cambiar de lado · pila"),
            ("Cofre: T · R · U", "tomar lo filtrado · ordenar · mejorar"),
            ("Cofre: / · Esc o E", "buscar · cerrar"),
            ("Y", "viaje rápido (en una fogata o santuario)"),
        })),
        ("Pesca", DartList<(string, string)>.Unmodifiable(new (string, string)[]
        {
            ("Mantener clic", "cargar el lance (con la caña)"),
            ("Soltar · clic", "lanzar · enganchar"),
            ("A / D o ratón", "jalar al lado contrario del pez"),
            ("Mantener clic", "recoger el sedal (con el pez cansado)"),
            ("Clic derecho", "soltar la línea"),
            ("E", "vaciar una trampa llena"),
        })),
        ("Otras", DartList<(string, string)>.Unmodifiable(new (string, string)[]
        {
            ("F1", "este panel"),
            ("F10", "ocultar / mostrar el HUD"),
            ("P", "volver a la fogata (3 s quieto)"),
        })),
        ("Control", DartList<(string, string)>.Unmodifiable(new (string, string)[]
        {
            ("Stick izq. / der.", "moverte o volar / cámara"),
            ("A · B", "aletear o saltar · impulso o cancelar"),
            ("Gatillo der.", "usar lo de la mano · volando, impulso"),
            ("Gatillo izq.", "esquivar"),
            ("X", "interactuar · montar (mantener: arrancar)"),
            ("Y · LB", "inventario · aletazo"),
            ("Cruceta", "← → barra · ↑ antorcha"),
            ("Start", "pausa"),
        })),
    });
}
