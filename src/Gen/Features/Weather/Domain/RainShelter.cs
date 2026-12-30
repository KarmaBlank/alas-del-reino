// Traducido de features/weather/domain/rain_shelter.dart.
#nullable disable
namespace Worldloom.Features.Weather.Domain;


/// <summary>
/// El techo de cada columna alrededor de la cámara (`clima.md` §10.11):
/// un mapa de alturas chico ([cells] × [cells] columnas de [cell] u) con
/// el alto de lo sólido más alto que hay encima de cada columna (el suelo
/// natural sobre un túnel o una cueva, el techo de una casa, un saliente).
/// La lluvia y la nieve no se dibujan bajo ese alto, y las salpicaduras del
/// suelo tampoco. Es la «sombra de lluvia» de los juegos: barata (unas
/// cientos de preguntas cada ~0,1 s, repartidas en cuadros) y la GPU solo
/// lee una textura de [cells]² bytes.
///
/// Las alturas van relativas a [origin] (la cámara cuando se armó el
/// mapa), a lo largo de [up], en ±[range] u: un byte por columna.
/// </summary>
public partial class RainShelter
{
    /// <summary>Alturas que caben en un byte: −[range]..+[range] u.</summary>
    public const double Range = 4.0;
    /// <summary>El byte desde el que un techo queda sobre el origen (alto &gt; 0).</summary>
    public static readonly long _overhead = Encode(0.0);
    /// <summary>
    /// Medio ancho del fundido en el borde de un techo (u): la lluvia se
    /// mira en cuatro puntos a esta distancia de la gota (como el shader).
    /// </summary>
    public const double Soft = 0.3;
    /// <summary>Columnas por lado y su ancho (u).</summary>
    public readonly long Cells;
    public readonly double Cell;
    /// <summary>El mapa listo (el que ve la GPU): byte 0 = sin techo.</summary>
    public readonly byte[] Map;
    public readonly byte[] _next;
    /// <summary>El marco del mapa listo.</summary>
    public readonly Vector3 Origin = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Up = Vector3.Create(0.0, 1.0, 0.0);
    public readonly Vector3 E1 = Vector3.Create(1.0, 0.0, 0.0);
    public readonly Vector3 E2 = Vector3.Create(0.0, 0.0, 1.0);
    // El que se está armando.
    public readonly Vector3 _nOrigin = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _nUp = Vector3.Create(0.0, 1.0, 0.0);
    public readonly Vector3 _nE1 = Vector3.Create(1.0, 0.0, 0.0);
    public readonly Vector3 _nE2 = Vector3.Create(0.0, 0.0, 1.0);
    public long _row = -1;
    /// <summary>
    /// Cuántos mapas se terminaron (sube con cada uno; para subirlo a la GPU
    /// solo cuando cambia).
    /// </summary>
    public long Version = 0;

    public RainShelter(long cells = 16, double cell = 0.5)
    {
        this.Cells = cells;
        this.Cell = cell;
        this.Map = new byte[cells * cells];
        this._next = new byte[cells * cells];
    }

    /// <summary>Lado del mapa (u). Cubre la caja de gotas (±3,5 u) y el fundido.</summary>
    public double Span
    {
        get => Cells * Cell;
    }

    /// <summary>
    /// Avanza [rows] filas del mapa que se arma con la cámara en [camera].
    /// [roofAt] da, para una dirección desde el centro del planeta, el radio
    /// de lo sólido más alto de esa columna (null: nada). Devuelve true al
    /// terminar un mapa (queda en [map]).
    /// </summary>
    public bool Step(Vector3 camera, System.Func<Vector3, double?> roofAt, long rows = 3)
    {
        if (_row < 0)
        {
            _start(camera);
        }
        double half = Span / 2L;
        double r0 = _nOrigin.Length;
        var q = new Vector3(default(Vector3.CtorZero));
        for (long n = 0; n < rows && _row < Cells; n++, _row++)
        {
            double b = (_row + 0.5) * Cell - half;
            for (long i = 0; i < Cells; i++)
            {
                double a = (i + 0.5) * Cell - half;
                q.SetFrom(_nOrigin);
                q.AddScaled(_nE1, a);
                q.AddScaled(_nE2, b);
                double? roof = roofAt(q.Normalized());
                long v = (roof is null) ? 0L : Encode(roof.Value - r0);
                _next[_row * Cells + i] = (byte)(v);
            }
        }
        if (_row < Cells)
        {
            return false;
        }
        _widen();
        Origin.SetFrom(_nOrigin);
        Up.SetFrom(_nUp);
        E1.SetFrom(_nE1);
        E2.SetFrom(_nE2);
        _row = -1L;
        Version++;
        return true;
    }

    /// <summary>
    /// Pasa [_next] a [map] ensanchando una columna los techos que quedan
    /// sobre la cámara: el fundido de las cuatro muestras (y el de la
    /// textura) cae afuera del alero o de la boca del túnel, no adentro. El
    /// suelo (bajo la cámara) no se ensancha: en una ladera taparía gotas.
    /// </summary>
    public void _widen()
    {
        long n = Cells;
        for (long j = 0; j < n; j++)
        {
            for (long i = 0; i < n; i++)
            {
                long v = (long)_next[j * n + i];
                for (long dj = -1; dj <= 1; dj++)
                {
                    long y = j + dj;
                    if (y < 0 || y >= n)
                    {
                        continue;
                    }
                    for (long di = -1; di <= 1; di++)
                    {
                        long x = i + di;
                        if (x < 0 || x >= n)
                        {
                            continue;
                        }
                        long w = (long)_next[y * n + x];
                        if (w > v && w > _overhead)
                        {
                            v = w;
                        }
                    }
                }
                Map[j * n + i] = (byte)(v);
            }
        }
    }

    /// <summary>Arma el mapa entero de una vez (pruebas y saltos de cámara).</summary>
    public void Build(Vector3 camera, System.Func<Vector3, double?> roofAt)
    {
        _row = -1L;
        Step(camera, roofAt, rows: Cells);
    }

    /// <summary>Olvida el mapa (sin techos en ninguna parte).</summary>
    public void Clear()
    {
        Map.FillRange(0L, Map.Length, 0L);
        _row = -1L;
        Version++;
    }

    public void _start(Vector3 camera)
    {
        _nOrigin.SetFrom(camera);
        var o1_ = _nUp;
        o1_.SetFrom(camera);
        o1_.Normalize();
        // Un marco tangente cualquiera, estable mientras la cámara no cruce
        // los polos del eje de referencia.
        Vector3 @ref = (System.Math.Abs(_nUp.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        _nUp.CrossInto(@ref, _nE1);
        _nE1.Normalize();
        _nUp.CrossInto(_nE1, _nE2);
        _nE2.Normalize();
        _row = 0L;
    }

    /// <summary>El byte de un techo a [h] u sobre el origen (1..255; 0 es «nada»).</summary>
    public static long Encode(double h)
    {
        return System.Math.Max(1L, D.Round((D.Clamp((double)((h + Range) / (2L * Range)), 0.0, 1.0) * 255L)));
    }

    public static double Decode(long v)
    {
        return ((double)v / 255) * 2L * Range - Range;
    }

    /// <summary>
    /// El alto del techo en [p] (relativo a [origin]), interpolado entre
    /// columnas como lo lee la GPU; −[range] fuera del mapa o sin techo.
    /// </summary>
    public double RoofAt(Vector3 p)
    {
        var d = p - Origin;
        double u = ((d.Dot(E1) + (Span / 2L)) / Cell) - 0.5;
        double v = ((d.Dot(E2) + (Span / 2L)) / Cell) - 0.5;
        if (u < (-0.5) || v < (-0.5) || u > Cells - 0.5 || v > Cells - 0.5)
        {
            return -Range;
        }
        long i0 = D.Clamp(D.Floor(u), 0L, Cells - 1);
        long j0 = D.Clamp(D.Floor(v), 0L, Cells - 1);
        long i1 = D.Clamp((i0 + 1), 0L, Cells - 1);
        long j1 = D.Clamp((j0 + 1), 0L, Cells - 1);
        double fu = D.Clamp((double)(u - D.Floor(u)), 0.0, 1.0);
        double fv = D.Clamp((double)(v - D.Floor(v)), 0.0, 1.0);
        double at(long i, long j)
        {
            return Decode((long)Map[j * Cells + i]);
        }
        double top = at(i0, j0) + (at(i1, j0) - at(i0, j0)) * fu;
        double bottom = at(i0, j1) + (at(i1, j1) - at(i0, j1)) * fu;
        return top + (bottom - top) * fv;
    }

    /// <summary>
    /// Cuánto se ve una gota en [p] (0 tapada, 1 al aire), igual que
    /// `rain.fmat`: cuatro muestras alrededor, cada una con un fundido
    /// vertical corto.
    /// </summary>
    public double OpenAt(Vector3 p)
    {
        double h = (p - Origin).Dot(Up);
        double s = 0.0;
        foreach (var it2_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 1L), (-1L, 1L), (1L, -1L), (-1L, -1L) }))
        {
            long a = it2_.Item1;
            long b = it2_.Item2;
            var q = p + (E1 * (Soft * a)) + (E2 * (Soft * b));
            s += _smooth(-0.05, 0.25, h - RoofAt(q));
        }
        return s / 4L;
    }

    public static double _smooth(double a, double b, double x)
    {
        double t = D.Clamp((double)((x - a) / (b - a)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}
