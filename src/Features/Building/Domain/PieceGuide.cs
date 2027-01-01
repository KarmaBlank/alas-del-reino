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
        (Pieces.Mesa, "Crea armas, armaduras, monturas y más."),
        (Pieces.Cofre, "Guarda objetos. Las estaciones cercanas usan lo que hay dentro."),
        (Pieces.Horno, "Funde metal y hace ladrillo, teja y vidrio."),
        (Pieces.Yunque, "Herramientas de cobre y de hierro."),
        (Pieces.Telar, "Tela, cuerda y alforjas."),
        (Pieces.MesaCantero, "Piedra labrada para construir."),
        (Pieces.Lenera, "Produce madera si alguien trabaja en ella."),
        (Pieces.Establo, "Aquí viven tus criaturas y trabajan para ti."),
        (Pieces.Corral, "Para criar animales. Tráelos con un lazo y alimenta a dos."),
        (Pieces.Nido, "Para que nazcan los huevos."),
    ];

    static readonly Dictionary<string, string> Machines = new()
    {
        [Pieces.Caldera] = "Genera energía con combustible.",
        [Pieces.Molino] = "Genera energía con el viento.",
        [Pieces.RuedaAgua] = "Genera energía con agua en movimiento.",
        [Pieces.PosteHilo] = "Lleva energía a distancia, de poste en poste.",
        [Pieces.PosteHierro] = "Poste de energía con más alcance.",
        [Pieces.Taladro] = "Extrae mineral. Necesita energía.",
        [Pieces.Rodillo] = "Mueve una cinta transportadora. Necesita energía.",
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
