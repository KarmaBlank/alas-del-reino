// Traducido de features/guide/presentation/guide_photo.dart.
#nullable disable
namespace Worldloom.Features.Guide.Presentation;


/// <summary>
/// `--foto-guia &lt;carpeta&gt;` (`guia.md` §5): una partida nueva en la guía,
/// como la ve quien empieza. Camina solo, recoge, abre la mochila, mira el
/// santuario y recibe su primera hacha, espada y arco. Anuncia cada vista
/// en `estado.txt` para la captura de afuera. Sin `--prueba` (que regala
/// las herramientas y taparía los avisos): solo corre con el guardado
/// aparte, `APPDATA` en una carpeta vacía y `WORLDLOOM_PRUEBA=1`.
/// </summary>
public static partial class GuidePhoto
{
    /// <summary>Carpeta (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;

    public static void Start()
    {
        var d = Dir;
        if ((d is null) || (!TestSandbox.Isolated))
        {
            return;
        }
        double clock = 0.0;
        double at = 0.0;
        double wait = 5.0;
        long step = 0;
        bool walk = false;
        var last = DartDateTime.Now();
        DartTimer.Periodic(new DartDuration(milliseconds: 50L), (DartTimer t) =>
        {
            var now = DartDateTime.Now();
            double dt = D.Clamp((double)(now.Difference(last).InMicroseconds / 1e6), 0.0, 0.5);
            clock += dt;
            last = now;
            var camp = CampController.Live;
            if ((camp is null) || (!camp.Game.LoadTimes.ContainsKey("shaders")))
            {
                clock = 0.0;
                return;
            }
            if (walk)
            {
                // Unos pasos hacia adelante (la guía cuenta lo que se mueve).
                var r = camp.Game.LocalState.Rider;
                r.Position.Add(r.Forward.Normalized() * (3.0 * dt));
            }
            if (clock - at < wait)
            {
                return;
            }
            at = clock;
            void shot(string name, double next = 2.0)
            {
                _write(d, "estado.txt", name);
                wait = next;
            }
            switch (step++)
            {
                case 0:
                    shot("1_bienvenida");
                    break;
                case 1:
                    walk = true;
                    wait = 1.5;
                    break;
                case 2:
                    shot("2_camina");
                    wait = 6.0;
                    break;
                case 3:
                    walk = false;
                    shot("3_recoge");
                    break;
                case 4:
                    camp.Receive(new DartMap<string, long> { { "palo", 8L }, { "piedra", 8L }, { "fibra", 8L }, { "pedernal", 4L } });
                    if (!((bool)(object)camp.Open.Value))
                    {
                        camp.ToggleInventory();
                    }
                    wait = 3.0;
                    break;
                case 5:
                    shot("4_mochila");
                    break;
                case 6:
                    if (((bool)(object)camp.Open.Value))
                    {
                        camp.ToggleInventory();
                    }
                    wait = 4.0;
                    break;
                case 7:
                    shot("5_santuario");
                    break;
                case 8:
                    camp.Receive(new DartMap<string, long> { { "hacha_piedra", 1L } });
                    wait = 7.0;
                    break;
                case 9:
                    shot("6_primera_hacha", 14.0);
                    break;
                case 10:
                    camp.Receive(new DartMap<string, long> { { "espada", 1L } });
                    wait = 8.0;
                    break;
                case 11:
                    shot("7_primera_espada");
                    break;
                case 12:
                    if (!((bool)(object)camp.Open.Value))
                    {
                        camp.ToggleInventory();
                    }
                    wait = 3.0;
                    break;
                case 13:
                    shot("8_iconos");
                    break;
                default:
                    _write(d, "estado.txt", "fin");
                    t.Cancel();
                    break;
            }
        });
    }

    public static void _write(string dir, string name, string text)
    {
        try
        {
            new DartDirectory(dir).CreateSync(recursive: true);
            new DartFile($"{dir}{DartPlatform.PathSeparator}{name}").WriteAsStringSync(text);
        }
        catch (System.Exception _)
        {
        }
    }
}
