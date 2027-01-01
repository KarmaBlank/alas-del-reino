#nullable disable
using System.Collections.Generic;
using Worldloom.Features.Building.Domain;
using Worldloom.Features.Combat.Domain;
using Worldloom.Features.Cooking.Domain;
using Worldloom.Features.Creatures.Domain;
namespace Worldloom.Features.Inventory.Domain;

/// <summary>
/// Qué hace un objeto y para qué sirve, en palabras (`estaciones.md` §4). Lo que
/// se puede sacar de los datos (equipo, armaduras, recetas, piezas) sale de ahí:
/// si cambian, el texto también.
/// </summary>
public static class ItemUse
{
    static readonly Dictionary<string, string> Lines = new()
    {
        [CombatItems.Espada] = "Arma equilibrada, con combos rápidos.",
        [CombatItems.EspadaEscudo] = "Espada y escudo. Bloquea casi todo el daño.",
        [CombatItems.Mandoble] = "Espada a dos manos. Lenta, pero con mucho daño y alcance.",
        [CombatItems.Lanza] = "Arma de largo alcance.",
        [CombatItems.Maza] = "Arma pesada. Rompe la guardia del enemigo.",
        [CombatItems.Arco] = "Arco largo. Con la cuerda a tope, la flecha atraviesa al enemigo.",
        [CombatItems.ArcoCobre] = "Arco largo, más fuerte que el rústico.",
        [CombatItems.ArcoHierro] = "El arco largo más fuerte.",
        [BowForm.Short] = "Dispara rápido y te deja moverte. Menos alcance.",
        [BowForm.ShortCopper] = "Arco corto, más fuerte que el de madera.",
        [BowForm.ShortIron] = "El arco corto más fuerte.",
        [CombatItems.Flecha] = "Munición para arcos. R cambia de flecha.",
        [ArrowKind.HeavyId] = "Rompe la guardia y las corazas. Cae antes.",
        [ArrowKind.FireId] = "Prende fuego a lo que toca. No se recupera.",
        [ArrowKind.WhistleId] = "Suena donde cae: las criaturas van a mirar.",
        [CombatItems.Baston] = "Lanza hechizos. Clic derecho: Barrera.",
        [CombatItems.Varita] = "Lanza hechizos. Clic derecho: Barrera.",
        [CombatItems.Colmillo] = "Accesorio: +15 % de daño cuerpo a cuerpo.",
        [CombatItems.PlumaLigera] = "Accesorio: bloquear gasta menos estamina.",
        [CombatItems.Brote] = "Accesorio: la vida se regenera 2 segundos después del último golpe.",
        [CombatItems.Lazo] = "Accesorio: la habilidad de tu criatura se recarga 30 % más rápido.",
        [CombatItems.OjoHalcon] = "Accesorio: tensas el arco más rápido y las flechas caen menos.",
        [Items.Carbon] = "Combustible. Dura más que la leña.",
        [Items.Antorcha] = "Ilumina y sirve para encender fuego.",
        [Items.Fogata] = "Sirve para cocinar, calentarte y construir cerca.",
        [Items.Lecho] = "Sirve para dormir y saltar la noche.",
        [Items.Cana] = "Sirve para pescar.",
        [Items.Trampa] = "Trampa para animales pequeños. Colócala y vuelve más tarde.",
        [Items.Olla] = "Colócala en una fogata para cocinar sopas y guisos.",
        ["martillo"] = "Herramienta para construir. Presiona Q para ver las piezas.",
        ["catalejo"] = "Sirve para ver a lo lejos.",
        ["balde"] = "Sirve para llevar agua.",
        ["hilo_urdimbre"] = "Conecta máquinas para darles energía.",
        ["cinta_urdimbre"] = "Transporta objetos entre cofres y máquinas.",
        ["jaula"] = "Trampa para animales de granja. Colócala y vuelve más tarde.",
        ["dardo_sueno"] = "Duerme a un animal de granja para que puedas cargarlo.",
        ["lazo_ganado"] = "Sirve para llevar animales de granja al corral.",
        ["cristal_viaje"] = "Se usa para el viaje rápido.",
    };

    /// <summary>Una o dos líneas: qué hace, y para hacer qué sirve.</summary>
    public static string Of(string id)
    {
        var parts = new List<string>();
        if (What(id) is { } what) parts.Add(what);
        if (EatenBy(id) is { } eaten) parts.Add(eaten);
        var uses = UsedIn(id);
        if (uses.Count > 0) parts.Add("Sirve para: " + string.Join(", ", uses.GetRange(0, System.Math.Min(6, uses.Count))) + (uses.Count > 6 ? "…" : "."));
        return parts.Count == 0 ? "Material." : string.Join("\n", parts);
    }

    /// <summary>Qué animales de corral lo comen (para atraerlos y que críen), o null.</summary>
    public static string EatenBy(string id)
    {
        var who = new List<string>();
        foreach (var s in FarmAnimals.All) if (s.Eats(id)) who.Add(s.Role);
        return who.Count == 0 ? null : $"Le gusta a: {string.Join(", ", who)}. Úsalo para atraerlos y criarlos.";
    }

    public static string What(string id)
    {
        if (Lines.TryGetValue(id, out var line)) return line;
        if (GearItems.ById(id) is { } gear) return "Equipo de tu criatura: " + gear.Effect;
        if (CombatItems.Armors.Contains(id))
        {
            var worn = new Equipment { Armor = id };
            return $"Armadura: resta {worn.DamageReduction * 100:0} % del daño" + (worn.FallFactor < 1 ? " y la mitad del de las caídas" : "")
                + (worn.WalkFactor < 1 ? ". Te hace un poco más lento" : "") + ".";
        }
        if (ForgedBlade.Of(id) is { } blade) return blade.Feel;
        if (id == "pergamino_barrera") return "Ya conoces la Barrera. Úsala con clic derecho y un bastón o varita.";
        if (id.StartsWith("pergamino_")) return "Llévalo en la mochila para usar este hechizo con un bastón o varita.";
        if (id.StartsWith("riendas")) return "Permiten montar criaturas más grandes.";
        if (id.StartsWith("hacha")) return "Sirve para talar árboles.";
        if (id.StartsWith("pico")) return "Sirve para picar piedra, minerales y tierra.";
        if (id.StartsWith("azada")) return "Prepara la tierra para sembrar.";
        if (id.StartsWith("regadera")) return "Riega tus cultivos.";
        if (Dishes.OfItem(id) is not null) return "Comida. Quita el hambre y da un bono temporal.";
        return Items.Of(id)?.Kind == ItemKind.Food ? "Comida. También se la puedes dar a una criatura." : null;
    }

    static List<string> UsedIn(string id)
    {
        var names = new List<string>();
        void Add(string name)
        {
            name = name.ToLowerInvariant();
            if (!names.Contains(name)) names.Add(name);
        }
        foreach (var r in Recipes.All) if (r.Ingredients.ContainsKey(id)) Add(Items.Of(r.Result).Name);
        foreach (var d in Dishes.All) if (d.Ingredients.ContainsKey(id)) Add(d.Name);
        foreach (var p in Pieces.All) if (p.Cost.ContainsKey(id)) Add(p.Name);
        return names;
    }
}
