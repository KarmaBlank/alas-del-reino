#nullable disable
namespace Worldloom.Features.Graphics.Domain;

/// <summary>
/// «Buscar lo mejor para esta PC» (`opciones_graficas.md` §4): parte de Alta y
/// baja de a un escalón, de lo que menos se nota a lo que más, hasta llegar a
/// la meta. Lo que no gana nada se devuelve. Solo decide: quien mide le pasa
/// los tiempos con [Report].
/// </summary>
public sealed class GraphicsSearch(double targetFps, int distance = 1)
{
    /// <summary>Qué parte del cuadro puede usar: el resto es para lugares más pesados.</summary>
    public const double Room = 0.85;
    /// <summary>Si no gana al menos esto, no valía la pena.</summary>
    public const double Worth = 0.97;

    static readonly (string Name, System.Func<GraphicsOptions, GraphicsOptions> Down)[] Steps =
    [
        ("Sombra de contacto", o => o with { Contact = false }),
        ("Sombras", o => o with { Shadows = 1 }),
        ("Nubes", o => o with { Clouds = 1 }),
        ("Bordes", o => o with { FineEdges = false }),
        ("Rayos de sol", o => o with { SunRays = false }),
        ("Resolución 85 %", o => o with { Scale = 85 }),
        ("Pasto", o => o with { Grass = 1 }),
        ("Reflejos bajos", o => o with { Mirrors = System.Math.Min(o.Mirrors, 1) }),
        ("Sin reflejos", o => o with { Mirrors = 0 }),
        ("Sombras bajas", o => o with { Shadows = 0 }),
        ("Resolución 70 %", o => o with { Scale = 70 }),
        ("Nubes bajas", o => o with { Clouds = 0 }),
        ("Resolución 60 %", o => o with { Scale = 60 }),
        ("Pasto menos tupido", o => o with { GrassDensity = 50 }),
        ("Pasto cerca", o => o with { Grass = 0 }),
        ("Resolución 50 %", o => o with { Scale = 50 }),
        ("Distancia corta", o => o with { Distance = o.Distance == 3 ? 3 : 0 }),
        ("Distancia mínima", o => o with { Distance = 3 }),
    ];

    public double TargetFps { get; } = targetFps;
    /// <summary>Lo que hay que medir ahora (o lo elegido, al terminar).</summary>
    public GraphicsOptions Now { get; private set; } = GraphicsOptions.High with { Distance = distance };
    public bool Done { get; private set; }
    /// <summary>Llegó a la meta con ese margen.</summary>
    public bool Met { get; private set; }
    /// <summary>Lo que tardó un cuadro con lo elegido (ms, promedio y 5 % peor).</summary>
    public (double Mean, double Bad) Best { get; private set; }
    /// <summary>Qué se bajó, en orden.</summary>
    public List<string> Lowered { get; } = [];
    public double Progress => Done ? 1 : (_step + 1.0) / (Steps.Length + 1);

    GraphicsOptions _kept;
    int _step = -1;
    double Limit => 1000 / TargetFps * Room;

    /// <summary>Lo medido con [Now].</summary>
    public void Report(double mean, double bad)
    {
        if (Done) return;
        if (_step < 0 || mean < Best.Mean * Worth)
        {
            if (_step >= 0) Lowered.Add(Steps[_step].Name);
            (_kept, Best) = (Now, (mean, bad));
        }
        if (Best.Mean <= Limit) { Finish(true); return; }
        while (++_step < Steps.Length)
        {
            var next = Steps[_step].Down(_kept);
            if (next == _kept) continue;
            Now = next;
            return;
        }
        Finish(1000 / Best.Mean >= TargetFps);
    }

    void Finish(bool met) => (Now, Done, Met) = (_kept, true, met);
}
