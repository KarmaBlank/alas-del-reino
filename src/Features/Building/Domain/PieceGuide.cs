#nullable disable
using System.Collections.Generic;
namespace Worldloom.Features.Building.Domain;

/// <summary>
/// Para qué sirve cada estación y máquina, en una línea, y cuáles van en la
/// pestaña «Estaciones» del martillo, en el orden en que hacen falta
/// (`construccion.md` §5.2.1).
/// </summary>
public static class PieceGuide
{
    static readonly (string Id, string Says)[] Stations =
    [
        (Pieces.Mesa, "Armas, armaduras, monturas y más. La primera que conviene."),
        (Pieces.Cofre, "Guarda cosas. Las estaciones de al lado lo usan solas."),
        (Pieces.Horno, "Funde metal y hace ladrillo, teja y vidrio."),
        (Pieces.Yunque, "Herramientas de cobre y de hierro."),
        (Pieces.Telar, "Tela, cuerda y alforjas."),
        (Pieces.MesaCantero, "Piedra labrada para construir."),
        (Pieces.Lenera, "Da madera sola si alguien la atiende."),
        (Pieces.Establo, "Aquí viven tus criaturas y trabajan para ti."),
        (Pieces.Corral, "Trae animales con un lazo. Dales de comer a dos y crían."),
        (Pieces.Nido, "Para que nazcan los huevos."),
    ];

    static readonly Dictionary<string, string> Machines = new()
    {
        [Pieces.Caldera] = "Da energía quemando combustible.",
        [Pieces.Molino] = "Da energía con el viento.",
        [Pieces.RuedaAgua] = "Da energía con agua que corre.",
        [Pieces.PosteHilo] = "Lleva la energía lejos, de poste en poste.",
        [Pieces.PosteHierro] = "Como el de hilo, pero llega más lejos.",
        [Pieces.Taladro] = "Con energía, saca mineral solo.",
        [Pieces.Rodillo] = "Con energía, mueve una cinta con cosas.",
    };

    public static bool IsStation(string id) => System.Array.Exists(Stations, s => s.Id == id);

    /// <summary>El lugar en la pestaña (las que no están, al final).</summary>
    public static int Rank(string id)
    {
        int i = System.Array.FindIndex(Stations, s => s.Id == id);
        return i < 0 ? int.MaxValue : i;
    }

    /// <summary>Para qué sirve, o null si con el nombre alcanza.</summary>
    public static string Says(string id)
    {
        int i = Rank(id);
        return i < int.MaxValue ? Stations[i].Says : Machines.GetValueOrDefault(id);
    }
}
