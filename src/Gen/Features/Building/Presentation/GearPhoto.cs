// Traducido de features/building/presentation/gear_photo.dart.
#nullable disable
namespace Worldloom.Features.Building.Presentation;


/// <summary>
/// `--foto-equipo &lt;carpeta&gt;` (`fauna_por_planeta.md` §5): con el mundo
/// cargado, da equipo de todo tipo y abre «Equipo de tu criatura» con el
/// ave y con la compañera de prueba. Anuncia cada vista en `estado.txt`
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
                        { GearItems.ArnesVuelo, 1L },
                        { GearItems.Aletas, 1L },
                        { GearItems.SillaCuero, 1L },
                        { GearItems.Cascabel, 1L },
                        { GearItems.CintaRoja, 1L },
                        { GearItems.YugoBronce, 1L },
                    });
                    b.DebugOpenGear(null);
                    break;
                case 1:
                    _write(d, "1_equipo_ave");
                    break;
                case 2:
                    b.ClosePanel();
                    var pal = cr.Party.Out ?? ((Companion)(object)cr.Party.Party.FirstOrNull);
                    if (pal is null)
                    {
                        step = 4L;
                        return;
                    }
                    pal.Equip(GearItems.Cascabel);
                    pal.Equip(GearItems.TesteraCorteza);
                    b.DebugOpenGear(pal);
                    break;
                case 3:
                    _write(d, "2_equipo_companera");
                    break;
                default:
                    b.ClosePanel();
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
