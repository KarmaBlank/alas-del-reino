// Traducido de features/stations/presentation/tiers_photo.dart.
#nullable disable
namespace Worldloom.Features.Stations.Presentation;


/// <summary>
/// `--foto-tiers &lt;carpeta&gt;` (`progresion_y_automatizacion.md` §2.2 y
/// §3.1): con el mundo cargado, da las herramientas de tier, lingotes y
/// carbón, y pasa por cuatro vistas: la mochila con los íconos, las
/// recetas de cobre, la barra de saciedad a media y con hambre (el
/// aviso). Anuncia cada vista en `estado.txt` para la captura de afuera.
/// </summary>
public static partial class TiersPhoto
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
                    // Lo pedido va primero: con todo lo demás la mochila se llena.
                    foreach (var id in (System.Environment.GetEnvironmentVariable("WL_MANO") ?? "").Split(',', System.StringSplitOptions.RemoveEmptyEntries))
                        if (camp.Inventory.Count(id) <= 0) camp.Receive(new DartMap<string, long> { { id, 1L } });
                    camp.Receive(D.Build(new DartMap<string, long>(), l1_ =>
                    {
                        foreach ((string Id, ToolKind Kind, long Tier) tool in ToolTiers.All)
                        {
                            l1_[tool.Id] = 1L;
                        }
                        l1_[MetalItems.LingoteCobre] = 6L;
                        l1_[MetalItems.LingoteHierro] = 6L;
                        l1_[MetalItems.MenaHierro] = 4L;
                        l1_[DigItems.CarbonMineral] = 5L;
                        l1_["carbon"] = 8L;
                    }));
                    if (System.Environment.GetEnvironmentVariable("WL_MANO") is { } held)
                    {
                        // Solo la mano: `WL_MANO=pico_cobre,hacha_hierro,…`.
                        _hands(d, camp, held.Split(','));
                        t.Cancel();
                        return;
                    }
                    if (!((bool)(object)camp.Open.Value))
                    {
                        camp.ToggleInventory();
                    }
                    break;
                case 1:
                    _write(d, "estado.txt", "1_mochila_tiers");
                    break;
                case 2:
                    RecipePhoto.Typed.Value = "cobre";
                    break;
                case 3:
                    _write(d, "estado.txt", "2_recetas_cobre");
                    break;
                case 4:
                    RecipePhoto.Typed.Value = null;
                    if (((bool)(object)camp.Open.Value))
                    {
                        camp.ToggleInventory();
                    }
                    camp.Game.Hunger.Value = 45.0;
                    break;
                case 5:
                    _write(d, "estado.txt", "3_saciedad_media");
                    break;
                case 6:
                    camp.Game.Hunger.Value = 0.0;
                    break;
                case 7:
                    _write(d, "estado.txt", "4_con_hambre");
                    break;
                default:
                    _write(d, "estado.txt", "fin");
                    t.Cancel();
                    break;
            }
        });
    }

    static void _hands(string dir, CampController camp, string[] ids)
    {
        var k = 0;
        DartTimer.Periodic(new DartDuration(milliseconds: 650L), (DartTimer t) =>
        {
            var i = k / 3;
            switch (k++ % 3)
            {
                case 0:
                    if (i >= ids.Length) { t.Cancel(); _write(dir, "estado.txt", "fin"); return; }
                    if (camp.Inventory.BringToBar(ids[i], () => 0L) is { } slot) camp.Select(slot);
                    break;
                case 1:
                    // Un plato se lo come: la foto lo agarra en la boca.
                    if (Worldloom.Features.Cooking.Domain.Dishes.OfItem(ids[i]) is not null) camp.StartEating(ids[i], () => { });
                    break;
                default:
                    _write(dir, "estado.txt", $"mano_{i}_{ids[i]}");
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
