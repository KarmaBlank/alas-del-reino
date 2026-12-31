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
        [CombatItems.Espada] = "Arma pareja: combos rápidos.",
        [CombatItems.EspadaEscudo] = "La espada, con escudo para bloquear.",
        [CombatItems.Mandoble] = "Espada de dos manos: lenta, con golpes amplios y fuertes.",
        [CombatItems.Lanza] = "Pincha desde lejos: mantiene al enemigo a distancia.",
        [CombatItems.Maza] = "Pesada: golpea fuerte y cansa la guardia del enemigo.",
        [CombatItems.Arco] = "Dispara flechas. Mantén clic para tensar.",
        [CombatItems.ArcoCobre] = "Más fuerte que el arco rústico.",
        [CombatItems.ArcoHierro] = "El arco más fuerte.",
        [CombatItems.Flecha] = "Munición del arco.",
        [CombatItems.Baston] = "Para lanzar los hechizos de tus pergaminos.",
        [CombatItems.Varita] = "Para lanzar los hechizos de tus pergaminos.",
        [CombatItems.Colmillo] = "Complemento: 15 % más de daño cuerpo a cuerpo.",
        [CombatItems.PlumaLigera] = "Complemento: bloquear te cansa menos.",
        [CombatItems.Brote] = "Complemento: tu vida empieza a volver a los 2 segundos.",
        [CombatItems.Lazo] = "Complemento: la habilidad de tu criatura carga 30 % más rápido.",
        [CombatItems.OjoHalcon] = "Complemento: tensas el arco más rápido y la flecha cae la mitad.",
        [Items.Carbon] = "Combustible: dura más que la leña.",
        [Items.Antorcha] = "Alumbra en la mano. También enciende cosas.",
        [Items.Fogata] = "Para cocinar, calentarte y construir cerca.",
        [Items.Lecho] = "Para dormir y que pase la noche.",
        [Items.Cana] = "Para pescar.",
        [Items.Trampa] = "Déjala en el suelo y vuelve más tarde: atrapa animales chicos.",
        [Items.Olla] = "Ponla en la fogata para cocinar sopas y guisos.",
        ["martillo"] = "Con él en la mano construyes: la mesa de trabajo, el horno, el establo, paredes, techos… Q muestra todo.",
        ["catalejo"] = "Mira de cerca lo que está lejos.",
        ["balde"] = "Carga agua y la echa donde quieras.",
        ["hilo_urdimbre"] = "Une máquinas para pasar energía de una a otra.",
        ["cinta_urdimbre"] = "Lleva objetos sola de un cofre o máquina a otro.",
        ["jaula"] = "Déjala en el suelo y vuelve más tarde: atrapa un animal de granja.",
        ["dardo_sueno"] = "Duerme a un animal de granja para poder cargarlo.",
        ["lazo_ganado"] = "Ata una vaca, una oveja, una gallina… y camina contigo hasta el corral.",
        ["cristal_viaje"] = "Se gasta al viajar rápido.",
    };

    /// <summary>Una o dos líneas: qué hace, y para hacer qué sirve.</summary>
    public static string Of(string id)
    {
        var parts = new List<string>();
        if (What(id) is { } what) parts.Add(what);
        if (EatenBy(id) is { } eaten) parts.Add(eaten);
        var uses = UsedIn(id);
        if (uses.Count > 0) parts.Add("Sirve para: " + string.Join(", ", uses.GetRange(0, System.Math.Min(6, uses.Count))) + (uses.Count > 6 ? "…" : "."));
        return parts.Count == 0 ? "Un material." : string.Join("\n", parts);
    }

    /// <summary>Qué animales de corral lo comen (para atraerlos y que críen), o null.</summary>
    public static string EatenBy(string id)
    {
        var who = new List<string>();
        foreach (var s in FarmAnimals.All) if (s.Eats(id)) who.Add(s.Role);
        return who.Count == 0 ? null : $"Le gusta a: {string.Join(", ", who)}. Con esto te siguen y crían.";
    }

    public static string What(string id)
    {
        if (Lines.TryGetValue(id, out var line)) return line;
        if (GearItems.ById(id) is { } gear) return "Equipo de tu criatura: " + gear.Effect;
        if (CombatItems.Armors.Contains(id))
        {
            var worn = new Equipment { Armor = id };
            return $"Armadura: resta {worn.DamageReduction * 100:0} % del daño" + (worn.FallFactor < 1 ? " y la mitad del de las caídas" : "")
                + (worn.WalkFactor < 1 ? ". Pesa: caminas algo más lento" : "") + ".";
        }
        if (id.StartsWith("pergamino_")) return "Llévalo contigo para conocer este hechizo. Se lanza con bastón o varita.";
        if (id.StartsWith("riendas")) return "Para montar criaturas de más tamaño. Mejores riendas, criaturas más grandes.";
        if (id.StartsWith("hacha")) return "Para talar árboles. Con mejor material, más rápido.";
        if (id.StartsWith("pico")) return "Para picar piedra, vetas y suelo. Con mejor material, más rápido.";
        if (id.StartsWith("azada")) return "Prepara la tierra para sembrar.";
        if (id.StartsWith("regadera")) return "Riega tus cultivos.";
        if (Dishes.OfItem(id) is not null) return "Comida: quita el hambre y te da fuerzas un rato.";
        return Items.Of(id)?.Kind == ItemKind.Food ? "Se come, o se le da a una criatura." : null;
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
