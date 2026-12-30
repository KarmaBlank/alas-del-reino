// Traducido de features/vegetation/domain/grass_trail.dart.
#nullable disable
namespace Worldloom.Features.Vegetation.Domain;


/// <summary>
/// Por dónde pasó el viajero sobre la hierba (`grass.md` §3): detrás de él
/// queda doblada y se levanta sola en [recover] segundos.
/// </summary>
public partial class GrassTrail
{
    public readonly long Capacity;
    /// <summary>Distancia mínima entre dos puntos guardados.</summary>
    public readonly double Spacing;
    /// <summary>Cuánto tarda en levantarse.</summary>
    public readonly double Recover;
    public readonly DartList<(Vector3 Position, double Time)> _points = new DartList<(Vector3 Position, double Time)>();

    public GrassTrail(long capacity = 8, double spacing = 0.12, double recover = 1.2)
    {
        this.Capacity = capacity;
        this.Spacing = spacing;
        this.Recover = recover;
    }

    /// <summary>
    /// Anota la posición si el viajero está sobre la hierba ([touching]) y se
    /// movió lo bastante.
    /// </summary>
    public void Record(Vector3 position, double time, bool touching)
    {
        if (!touching)
        {
            return;
        }
        if (_points.IsNotEmpty && (((Vector3 Position, double Time))(object)_points.Last).Position.DistanceTo(position) < Spacing)
        {
            return;
        }
        _points.Add((Position: position.Clone(), Time: time));
        if (_points.Length > Capacity)
        {
            _points.RemoveAt(0L);
        }
    }

    /// <summary>
    /// Los puntos con su fuerza (1 recién pisado, 0 ya levantada), siempre
    /// [capacity] elementos (los vacíos con fuerza 0). La hierba se levanta
    /// como un resorte: rápido al principio, suave al final.
    /// </summary>
    public DartList<Vector4> Active(double time)
    {
        DartList<Vector4> @out = new DartList<Vector4>();
        foreach ((Vector3 Position, double Time) p in _points)
        {
            double age = D.Clamp((double)((time - p.Time) / Recover), 0.0, 1.0);
            double strength = (1L - age) * (1L - age);
            @out.Add(Vector4.Create(p.Position.X, p.Position.Y, p.Position.Z, strength));
        }
        while (@out.Length < Capacity)
        {
            @out.Insert(0L, new Vector4(default(Vector4.CtorZero)));
        }
        return @out;
    }
}
