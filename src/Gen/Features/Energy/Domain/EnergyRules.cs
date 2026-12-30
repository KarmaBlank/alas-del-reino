// Traducido de features/energy/domain/energy_rules.dart.
#nullable disable
namespace Worldloom.Features.Energy.Domain;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>Qué papel juega una pieza en la red (`energia_y_maquinas.md` §3–§5).</summary>
public sealed partial class EnergyRole : DartEnum
{
    public static readonly EnergyRole Boiler = new("boiler", 0);
    public static readonly EnergyRole Mill = new("mill", 1);
    public static readonly EnergyRole Wheel = new("wheel", 2);
    public static readonly EnergyRole Post = new("post", 3);
    public static readonly EnergyRole Drill = new("drill", 4);
    public static readonly EnergyRole Station = new("station", 5);
    public static readonly EnergyRole Tower = new("tower", 6);

    public static readonly DartList<EnergyRole> Values = DartList<EnergyRole>.Unmodifiable(new EnergyRole[] { Boiler, Mill, Wheel, Post, Drill, Station, Tower });

    private EnergyRole(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Los números de la energía (`energia_y_maquinas.md`). Dart puro.</summary>
public static partial class EnergyRules
{
    /// <summary>Lo más que dan un molino y una rueda (pulsos).</summary>
    public const double MillMax = 6.0;
    /// <summary>Lo más que dan un molino y una rueda (pulsos).</summary>
    public const double WheelMax = 5.0;
    /// <summary>Lo más que dan un molino y una rueda (pulsos).</summary>
    public const double BoilerOutput = 4.0;
    /// <summary>
    /// Segundos de fuego de cada combustible con la caldera a tope, cuánto
    /// le cabe y cuántos se echan de una vez.
    /// </summary>
    public static readonly DartMap<string, double> Fuel = new DartMap<string, double>
    {
        { "carbon_mineral", 30.0 },
        { "carbon", 25.0 },
        { "madera", 20.0 },
        { "resina", 10.0 },
        { "palo", 5.0 },
    };
    public const double FireMax = 300.0;
    public const long Handful = 5;
    /// <summary>Lo que toma sola de los cofres: la madera es de quien construye.</summary>
    public static readonly DartList<string> AutoFuel = DartList<string>.Unmodifiable(new string[] { "carbon_mineral", "carbon" });
    /// <summary>
    /// Un tramo de hilo: lo más largo (u), cuántas u rinde un hilo y a cuánto
    /// se suelta la punta que llevas.
    /// </summary>
    public const double MaxSpan = 18.0;
    /// <summary>
    /// Un tramo de hilo: lo más largo (u), cuántas u rinde un hilo y a cuánto
    /// se suelta la punta que llevas.
    /// </summary>
    public const double PerThread = 6.0;
    /// <summary>
    /// Un tramo de hilo: lo más largo (u), cuántas u rinde un hilo y a cuánto
    /// se suelta la punta que llevas.
    /// </summary>
    public const double DropSpan = 36.0;
    /// <summary>El tramo más largo si una punta va a un poste de hierro (§5.2).</summary>
    public const double IronSpan = 30.0;
    /// <summary>Una máquina forzada (§5.1): cuánto más rápido va y cuánto más pide.</summary>
    public const double ForcedSpeed = 2.0;
    /// <summary>Una máquina forzada (§5.1): cuánto más rápido va y cuánto más pide.</summary>
    public const double ForcedDemand = 3.0;
    public const string ForceItem = "cristal";
    /// <summary>Hasta dónde se ata con la mano (u).</summary>
    public const double TieReach = 3.0;
    /// <summary>Dos molinos más cerca que esto se tapan (u).</summary>
    public const double MillGap = 6.0;
    /// <summary>
    /// Segundos por unidad de mena con toda la fuerza, y taladros por veta y
    /// por obra.
    /// </summary>
    public const double DrillSeconds = 12.0;
    /// <summary>
    /// Segundos por unidad de mena con toda la fuerza, y taladros por veta y
    /// por obra.
    /// </summary>
    public const long DrillsPerVein = 3;
    /// <summary>
    /// Segundos por unidad de mena con toda la fuerza, y taladros por veta y
    /// por obra.
    /// </summary>
    public const long DrillsPerBase = 24;
    /// <summary>Del borde de la veta al taladro (u).</summary>
    public const double DrillReach = 1.6;
    /// <summary>Cada cuánto se revisa la fuerza (s).</summary>
    public const double CheckEvery = 0.25;

    public static bool CanForce(EnergyRole r)
    {
        return (r == EnergyRole.Drill) || (r == EnergyRole.Station);
    }

    public static EnergyRole RoleOf(string type)
    {
        return ((EnergyRole)(type switch
        {
            var c1_ when c1_ == Pieces.Caldera => EnergyRole.Boiler,
            var c2_ when c2_ == Pieces.CorazonTorre => EnergyRole.Tower,
            var c3_ when c3_ == Pieces.Molino => EnergyRole.Mill,
            var c4_ when c4_ == Pieces.RuedaAgua => EnergyRole.Wheel,
            var c5_ when (c5_ == Pieces.PosteHilo || c5_ == Pieces.PosteHierro) => EnergyRole.Post,
            var c6_ when c6_ == Pieces.Taladro => EnergyRole.Drill,
            _ => ((EnergyRole)(StationRules.OfPiece(type) switch
            {
                var c8_ when (c8_ is null || c8_ == StationOfRecipes.Woodpile) => null,
                _ => EnergyRole.Station,
            })),
        }));
    }

    public static bool IsSource(EnergyRole r)
    {
        return (r == EnergyRole.Boiler) || (r == EnergyRole.Mill) || (r == EnergyRole.Wheel);
    }

    /// <summary>Cuántos hilos aguanta una pieza.</summary>
    public static long MaxTies(string type)
    {
        return (type == Pieces.PosteHierro) ? 10L : (RoleOf(type) == EnergyRole.Post) ? 6L : 4L;
    }

    /// <summary>Lo más que mide un tramo entre dos piezas.</summary>
    public static double SpanOf(string a, string b)
    {
        return ((a == Pieces.PosteHierro) || (b == Pieces.PosteHierro)) ? IronSpan : MaxSpan;
    }

    /// <summary>Lo que pide trabajando (pulsos).</summary>
    public static double DemandOf(EnergyRole r)
    {
        return ((double)(r switch
        {
            var c10_ when c10_ == EnergyRole.Drill => 2.0,
            var c11_ when c11_ == EnergyRole.Station => 1.0,
            var c12_ when c12_ == EnergyRole.Tower => 6.0,
            _ => 0.0,
        }));
    }

    /// <summary>Hilos que cuesta un tramo de [length] u.</summary>
    public static long CostOf(double length)
    {
        return System.Math.Max(1L, D.Ceil(((length / PerThread) - 1e-9)));
    }

    public static double _half(double v)
    {
        return (double)D.Round((v * 2L)) / 2;
    }

    /// <summary>
    /// Lo que da un molino en un sitio que está [above] u sobre el promedio
    /// de su alrededor, en la costa o no, con [neighbours] molinos pegados.
    /// No depende del clima.
    /// </summary>
    public static double MillOutput(double above, bool coast = false, long neighbours = 0)
    {
        double v = 3L + ((above > 0L) ? above / 5L : above / 7.5) + (coast ? (double)(1.5) : (double)(0L));
        return _half(D.Clamp((double)v, 1.0, MillMax) * _crowd(neighbours));
    }

    /// <summary>Sobre algo que viaja: el lomo de un titán o una balsa.</summary>
    public static double MovingMill(bool raft, long neighbours = 0)
    {
        return _half((raft ? 4.0 : MillMax) * _crowd(neighbours));
    }

    public static double _crowd(long n)
    {
        return System.Math.Max(0.4, 1L - 0.25 * n);
    }

    /// <summary>Lo que da una rueda en una corriente de [speed] u/s.</summary>
    public static double WheelOutput(double speed)
    {
        return _half(WheelMax * D.Clamp((double)(speed / 0.9), 0.0, 1.0));
    }

    /// <summary>
    /// Cuánto cuelga en el medio un tramo de [length] u; [tight]: de un
    /// poste de hierro.
    /// </summary>
    public static double SagOf(double length, bool tight = false)
    {
        return 0.05 * length + (tight ? (double)(0L) : (double)(0.0035 * length * length));
    }
}
