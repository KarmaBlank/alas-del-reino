// Traducido de features/inventory/presentation/recipe_photo.dart.
#nullable disable
namespace Worldloom.Features.Inventory.Presentation;


/// <summary>
/// `--foto-recetas &lt;carpeta&gt;` (`inventario.md` §2.1): con el mundo
/// cargado, da materiales (que enseñan recetas), abre la mochila y pasa
/// por dos vistas: la lista sin buscar (barra y fundido) y con «palo»
/// escrito. Anuncia cada vista en `estado.txt` para la captura de afuera.
/// </summary>
public static partial class RecipePhoto
{
    /// <summary>Carpeta (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    /// <summary>Lo que la mochila escribe en su buscador de recetas.</summary>
    public static readonly ValueNotifier<string> Typed = new ValueNotifier<string>(null);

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
            if ((camp is null) || (!camp.Game.LoadTimes.ContainsKey("shaders")))
            {
                clock = 0.0;
                return;
            }
            if (clock - at < 4L)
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
                    camp.Receive(D.Build(new DartMap<string, long>(), l1_ =>
                    {
                        foreach (var id in DartList<string>.Unmodifiable(new string[]
                        {
                            "madera",
                            "palo",
                            "hoja",
                            "fibra",
                            "piedra",
                            "pedernal",
                            "resina",
                            "carbon",
                            "cuerda",
                            "baya",
                            "carne",
                            "cuero",
                            "hueso",
                            "pluma",
                        }))
                        {
                            l1_[id] = 12L;
                        }
                    }));
                    if (!((bool)(object)camp.Open.Value))
                    {
                        camp.ToggleInventory();
                    }
                    break;
                case 1:
                    _write(d, "estado.txt", "1_lista");
                    break;
                case 2:
                    Typed.Value = "palo";
                    break;
                case 3:
                    _write(d, "estado.txt", "2_buscar_palo");
                    break;
                case 4:
                    Typed.Value = "PEDERNAL";
                    break;
                case 5:
                    _write(d, "estado.txt", "3_buscar_pedernal");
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
