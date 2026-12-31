// Traducido de features/building/presentation/gear_photo.dart.
#nullable disable
namespace Worldloom.Features.Building.Presentation;


/// <summary>
/// `--foto-equipo &lt;carpeta&gt;` (`fauna_por_planeta.md` §5): con el mundo
/// cargado, da equipo de todo tipo y 18 criaturas, y abre Equipo (`ui.md` §13.7).
/// Anuncia cada vista en `estado.txt`
/// para la captura de afuera.
/// </summary>
public static partial class GearPhoto
{
    /// <summary>Carpeta (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;

    public static void Start()
    {
        var d = Dir;
        if (d is null)
        {
            return;
        }
        double clock = 0.0;
        double at = 0.0;
        long step = 0;
        var last = DartDateTime.Now();
        DartTimer.Periodic(new DartDuration(milliseconds: 100L), (DartTimer t) =>
        {
            var now = DartDateTime.Now();
            clock += D.Clamp((double)(now.Difference(last).InMicroseconds / 1e6), 0.0, 0.5);
            last = now;
            var camp = CampController.Live;
            var b = BuildingController.Live;
            var cr = CreatureController.Live;
            if ((camp is null) || (b is null) || (cr is null) || (!camp.Game.LoadTimes.ContainsKey("shaders")))
            {
                clock = 0.0;
                return;
            }
            if (clock - at < 3L)
            {
                return;
            }
            at = clock;
            switch (step++)
            {
                case 0:
                    if (clock < 14L)
                    {
                        step = 0L;
                        // que el mundo se asiente
                        return;
                    }
                    var o1_ = b.Gear;
                    o1_.Equip(GearItems.Silla, GearBody.Bird);
                    o1_.Equip(GearItems.Alforjas, GearBody.Bird);
                    o1_.Equip(GearItems.AmuletoPlaneo, GearBody.Bird);
                    o1_.Equip(GearItems.AmuletoAliento, GearBody.Bird);
                    camp.Receive(new DartMap<string, long>
                    {
                        { "peto_corteza", 1L },
                        { GearItems.ArnesVuelo, 1L },
                        { GearItems.Aletas, 1L },
                        { GearItems.SillaCuero, 1L },
                        { GearItems.Cascabel, 1L },
                        { GearItems.CintaRoja, 1L },
                        { GearItems.YugoBronce, 1L },
                    });
                    // Muchas, para ver la lista y el establo.
                    foreach (var sp in CreatureFamilyLib.ClassicSpecies.Where((SpeciesDef x) => x.Rideable || x.Wings).Take(18L))
                    {
                        cr.Party.Add(new Companion(genome: CreatureGenome.Create(sp, 7L), name: sp.Name));
                    }
                    if (!camp.Open.Value) camp.ToggleInventory();
                    break;
                case 1:
                    _write(d, "1_equipo_tuyo");
                    break;
                case 2:
                    var pal = ((Companion)(object)cr.Party.Party.FirstOrNull);
                    pal.Equip(GearItems.Cascabel);
                    pal.Equip(GearItems.Alforjas);
                    cr.EquipCreature(pal);
                    pal.GainXp(150);
                    InventoryPanelState.Creatures = true;
                    camp.Revision.Value++;
                    break;
                case 3:
                    _write(d, "2_otra_contigo");
                    break;
                case 4:
                    InventoryPanelState.Creatures = false;
                    camp.ToggleInventory();
                    cr.LeveledUp(cr.Party.Party.First, "+24 de vida · +8 de fuerza · aprendió Ráfaga");
                    break;
                case 5:
                    _write(d, "3_nivel");
                    break;
                case 6:
                    camp.Give("El tesoro de la mazmorra", null, new DartMap<string, long> { { "cristal", 5L }, { "lingote_hierro", 4L } });
                    break;
                case 7:
                    _write(d, "4_tesoro");
                    break;
                default:
                    _write(d, "fin");
                    t.Cancel();
                    break;
            }
        });
    }

    public static void _write(string dir, string text)
    {
        try
        {
            new DartDirectory(dir).CreateSync(recursive: true);
            new DartFile($"{dir}{DartPlatform.PathSeparator}estado.txt").WriteAsStringSync(text);
        }
        catch (System.Exception _)
        {
        }
    }
}
