// Traducido de features/digging/data/cave_v3_switch.dart.
#nullable disable
namespace Worldloom.Features.Digging.Data;

public static partial class CaveV3SwitchLib
{
    /// <summary>
    /// El interruptor de las cuevas v3 (`cuevas_v3.md` §6.1, paso 3):
    /// `ALAS_CUEVAS_V3=1` reemplaza las cuevas de ruido de v2 por la red de
    /// galerías en el mallado, la luz, la ocupación y la física. Se lee del
    /// entorno del proceso, así que los isolates ven lo mismo que el juego.
    /// </summary>
    public static readonly bool CavesV3 = DartPlatform.Environment["ALAS_CUEVAS_V3"] == "1";
    /// <summary>
    /// `ALAS_BOCAS_ALTAS=1`: las entradas rajan los acantilados como antes de
    /// `cuevas_v2.md` §13.11, para comparar.
    /// </summary>
    public static readonly bool _banded = DartPlatform.Environment["ALAS_BOCAS_ALTAS"] != "1";
    /// <summary>`ALAS_ROCA=0`: sin la forma de roca ([RockShape]), para comparar.</summary>
    public static readonly bool _noRock = DartPlatform.Environment["ALAS_ROCA"] == "0";
    [System.ThreadStatic] public static CaveSurface _surface;

    /// <summary>
    /// El campo de cuevas de [config] para este isolate ([CaveField.of]), con
    /// las cuevas v3 enganchadas si el interruptor está prendido. [base]: el
    /// suelo natural del picado (el agua cuenta como el mar, como en
    /// `buildDigCaves`: ninguna galería pasa bajo un lago).
    /// </summary>
    public static CaveField CaveFieldOf(PlanetConfig config, DigBase @base)
    {
        var f = CaveField.Of(config.Seed, config.Radius, config.Terrain);
        if (CaveV3SwitchLib._noRock)
        {
            RockShape.On = false;
        }
        if (CaveV3SwitchLib._banded)
        {
            f.GroundAt ??= (double x, double y, double z) =>
            {
                (long Face, double U, double V) uv = VoxelGrid.FaceUv(Vector3.Create(x, y, z).Normalized());
                var g = @base.At(uv.Face, uv.U, uv.V);
                // Bajo el agua no hay bocas ni cavernas (§15).
                return g.Wet ? 0.0 : g.Radius;
            };
        }
        if (CaveV3SwitchLib.CavesV3 && (f.V3 is null))
        {
            double sea = config.Radius;
            f.V3 = new CaveWorldV3(new CaveGeology(config.Seed, sea), (double x, double y, double z) =>
            {
                (long Face, double U, double V) uv = VoxelGrid.FaceUv(Vector3.Create(x, y, z).Normalized());
                (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(uv.Face, uv.U, uv.V);
                return g.Wet ? sea : g.Radius;
            });
        }
        return f;
    }

    /// <summary>
    /// Dónde las cuevas abrieron la superficie para [config] ([CaveSurface]:
    /// el campo y las cuevas de picar), para preguntar desde afuera del
    /// picado (el pasto, la vegetación, el terreno de lejos): uno por isolate
    /// y semilla. `caveSurfaceOf(config).openAt(x, y, z, suelo)`.
    /// </summary>
    public static CaveSurface CaveSurfaceOf(PlanetConfig config)
    {
        var hit = CaveV3SwitchLib._surface;
        if ((hit is not null) && (hit.Seed == config.Seed) && (hit.Field.Sea == config.Radius) && (hit.Field.Terrain == config.Terrain))
        {
            return hit;
        }
        var @base = DigBase.Shared(config);
        double sea = config.Radius;
        return CaveV3SwitchLib._surface = new CaveSurface(config.Seed, CaveV3SwitchLib.CaveFieldOf(config, @base), (Vector3 d) =>
        {
            (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
            (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(f.Face, f.U, f.V);
            return g.Wet ? sea : g.Radius;
        });
    }

    /// <summary>
    /// Arma la red de la región del pedido (para `compute`): la misma que
    /// armaría el hilo del juego, porque todo sale de la semilla y del suelo.
    /// </summary>
    public static CaveNetwork BuildCaveNetwork((PlanetConfig Config, (long, long, long) Region) job)
    {
        var @base = DigBase.Shared(job.Config);
        double sea = job.Config.Radius;
        return new CaveNetwork(new CaveGeology(job.Config.Seed, sea), job.Region, (double x, double y, double z) =>
        {
            (long Face, double U, double V) uv = VoxelGrid.FaceUv(Vector3.Create(x, y, z).Normalized());
            (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(uv.Face, uv.U, uv.V);
            return g.Wet ? sea : g.Radius;
        });
    }
}
