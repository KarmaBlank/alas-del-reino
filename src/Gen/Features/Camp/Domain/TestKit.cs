// Traducido de features/camp/domain/test_kit.dart.
#nullable disable
namespace Worldloom.Features.Camp.Domain;


/// <summary>
/// Lo que trae la mochila en `--prueba` (`guia.md` §6), en orden: las 8
/// primeras van a la barra. Todas las herramientas, materiales de obra,
/// semillas, cebo (la comida de los animales de granja) y algo de cada
/// cosa para armar; material de obra para cualquier plano.
/// </summary>
public static partial class TestKit
{
    /// <summary>La barra; `WL_BARRA="arco_corto,espada"` pone otra para una prueba.</summary>
    public static readonly DartList<(string, long)> Hotbar = DartList<(string, long)>.Unmodifiable(Asked() ?? new (string, long)[]
    {
        (Items.Hacha, 1L),
        (DigItems.Pico, 1L),
        (BuildMaterials.Martillo, 1L),
        (FarmItems.Azada, 1L),
        (FarmItems.Regadera, 1L),
        (CombatItems.Espada, 1L),
        (Items.Antorcha, 1L),
        (LiquidItems.Balde, 1L),
    });

    static (string, long)[] Asked()
    {
        var asked = System.Environment.GetEnvironmentVariable("WL_BARRA");
        return string.IsNullOrEmpty(asked) ? null : System.Array.ConvertAll(asked.Split(','), id => (id, 1L));
    }

    /// <summary>Las semillas comunes (las que se ven crecer rápido).</summary>
    public static readonly DartList<string> Seeds = D.Build(new DartList<string>(), l1_ =>
    {
        foreach (var p in Plants.All.Take(5L))
        {
            l1_.Add(p.Seed);
        }
    });
    public static readonly DartList<(string, long)> Bag = D.Build(new DartList<(string, long)>(), l2_ =>
    {
        l2_.Add((Items.Cana, 1L));
        l2_.Add((CombatItems.Arco, 1L));
        l2_.Add((CombatItems.Flecha, 30L));
        l2_.Add((CombatItems.ArcoHierro, 1L));
        l2_.Add((BowForm.ShortIron, 1L));
        l2_.Add((ArrowKind.HeavyId, 20L));
        l2_.Add((ArrowKind.FireId, 20L));
        l2_.Add((ArrowKind.WhistleId, 20L));
        l2_.Add((CombatItems.EspadaEscudo, 1L));
        l2_.Add((CombatItems.Mandoble, 1L));
        l2_.Add((CombatItems.Baston, 1L));
        l2_.Add((CombatItems.Varita, 1L));
        l2_.Add((FarmItems.Jaula, 3L));
        l2_.Add((FarmItems.Dardo, 20L));
        l2_.Add((Items.Fogata, 3L));
        l2_.Add((Items.Madera, 150L));
        l2_.Add((Items.Piedra, 150L));
        l2_.Add((Items.Palo, 50L));
        l2_.Add((Items.Cuerda, 20L));
        l2_.Add((Items.Fibra, 30L));
        l2_.Add((Items.Resina, 10L));
        l2_.Add((Items.Hoja, 10L));
        l2_.Add((BuildMaterials.Arcilla, 30L));
        l2_.Add((BuildMaterials.Sillar, 100L));
        l2_.Add((BuildMaterials.Ladrillo, 150L));
        l2_.Add((BuildMaterials.Teja, 30L));
        l2_.Add((BuildMaterials.Adobe, 100L));
        l2_.Add((BuildMaterials.Vidrio, 20L));
        l2_.Add((BuildMaterials.Grava, 30L));
        l2_.Add((BuildMaterials.Cemento, 20L));
        l2_.Add((DigItems.Tierra, 350L));
        foreach (var s in Seeds)
        {
            l2_.Add((s, 10L));
        }
        foreach (var p in Plants.All.Take(5L))
        {
            l2_.Add((p.Crop, 10L));
        }
        l2_.Add((Items.Baya, 20L));
    });
    /// <summary>
    /// La mochila de `--prueba`: tres filas más que la de siempre (40),
    /// para que entre el kit con material de obra de sobra y quede lugar
    /// para lo que se junte.
    /// </summary>
    public const long BagSize = 72;
    /// <summary>Semilla fija del genoma (siempre la misma criatura).</summary>
    public const long CompanionSeed = 7;

    /// <summary>Toda la mochila: barra y luego el resto.</summary>
    public static DartList<(string, long)> All
    {
        get => D.Build(new DartList<(string, long)>(), l3_ =>
        {
            l3_.AddAll(Hotbar);
            l3_.AddAll(Bag);
        });
    }

    /// <summary>
    /// La criatura domada de prueba: la primera especie hecha que se
    /// monta **en tierra** (`guia.md` §6: los combos en el suelo de
    /// `combate.md` §17.10; el aire lo prueba el ave, que empieza domada).
    /// Si no hay, la primera montable; si tampoco, la primera hecha.
    /// </summary>
    public static SpeciesDef CompanionSpecies()
    {
        return CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Implemented && (s.Mount == MountKind.Land), orElse: () => CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Implemented && s.Rideable, orElse: () => CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Implemented)));
    }
}
