// Traducido de features/wildlife/presentation/air_probe.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Presentation;


/// <summary>
/// `ALAS_AIRE=&lt;archivo&gt;` (solo pruebas): cuatro veces por segundo anota a
/// qué altura del suelo van el cuerpo y su animal
/// (`fauna_por_planeta.md` §8.5).
/// </summary>
public partial class AirProbe
{
    public static readonly string Path = DartPlatform.Environment["ALAS_AIRE"];
    public readonly DartStopwatch _clock = D.Also(new DartStopwatch(), o1_ => { o1_.Start(); });
    public readonly DartStringBuffer _out = new DartStringBuffer();
    public double _next = 0.0;
    public bool _due = false;

    /// <summary>Al empezar el cuadro: si toca anotar.</summary>
    public void Begin()
    {
        double t = (double)_clock.ElapsedMilliseconds / 1000;
        if (_out.IsNotEmpty)
        {
            new DartFile(Path).WriteAsStringSync(D.S(_out), mode: DartFileMode.Append);
            _out.Clear();
        }
        _due = t >= _next;
        if (_due)
        {
            _next = t + 0.25;
        }
    }

    public void Note(FaunaInput a, CreatureBody b, System.Func<Vector3, Vector3> ground)
    {
        if (!_due)
        {
            return;
        }
        var c = b.Center;
        double body = c.Length - ground(c).Length - b.RestHeight;
        double animal = a.Position.Length - ground(a.Position).Length;
        _out.Writeln(DartList<object>.Of(new object[]
        {
            _clock.ElapsedMilliseconds,
            a.Id,
            a.Kind.EnumName,
            D.ToStringAsFixed(a.Speed, 2L),
            D.ToStringAsFixed(body, 3L),
            D.ToStringAsFixed(animal, 3L),
            D.ToStringAsFixed(c.DistanceTo(a.Position), 2L),
        }).Join(","));
    }
}
