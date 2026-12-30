// Traducido de features/liquid/presentation/pour_stream.dart.
#nullable disable
namespace Worldloom.Features.Liquid.Presentation;


/// <summary>Un chorro del balde que se está viendo (`water.md` §12.12).</summary>
public partial class Stream
{
    public readonly Vector3 Land;
    public readonly Vector3 Up;
    public readonly double Fall;
    public readonly double R0;
    /// <summary>Se llama una vez, cuando la punta toca el suelo (ahí se moja).</summary>
    public System.Action OnLand;
    /// <summary>La boca de ahora (la sigue mientras sale agua; después queda).</summary>
    public Vector3 Mouth;
    public double T = 0.0;
    public readonly global::Worldloom.Motor.Node Node = D.Also(new global::Worldloom.Motor.Node(name: "chorro-balde"), o1_ => { o1_.ShadowCastingMode = ShadowCastingMode.Off; });

    public Stream(Vector3 land, Vector3 up, double fall, Vector3 mouth, double r0, System.Action onLand)
    {
        this.Land = land;
        this.Up = up;
        this.Fall = fall;
        this.Mouth = mouth;
        this.R0 = r0;
        this.OnLand = onLand;
    }
}

/// <summary>
/// Los chorros del balde: un tubo de agua de la boca al suelo que sale,
/// cae y se corta por arriba (la cola cae detrás). Usa el material del
/// agua de celdas como cascada (espuma en rayas que bajan). Unos 60
/// vértices por chorro, rehechos solo mientras se ve (&lt; 1 s).
/// </summary>
public partial class PourStreams
{
    public const long _rings = 12;
    public const long _sides = 6;
    public readonly Node Root;
    public readonly DartList<Stream> _live = new DartList<Stream>();

    public PourStreams(Node root)
    {
        this.Root = root;
    }

    /// <summary>Cuántos chorros se ven (pruebas y fotos).</summary>
    public long Count
    {
        get => _live.Length;
    }

    /// <summary>
    /// Echa un chorro de [mouth] (boca de radio [mouthRadius]) a [land]
    /// (arriba [up]); [onLand] se llama cuando el agua toca el suelo (ahí
    /// se moja). Devuelve cuánto tarda en llegar (s).
    /// </summary>
    public double Start(Vector3 mouth, double mouthRadius, Vector3 land, Vector3 up, System.Action onLand = null)
    {
        double drop = (mouth - land).Dot(up.Normalized());
        double fall = PourArc.FallTime(drop);
        var s = new Stream(land.Clone(), up.Normalized(), fall, mouth.Clone(), mouthRadius, onLand);
        s.Node.Position = s.Land.Clone();
        _live.Add(s);
        Root.Add(s.Node);
        return PourArc.LandAt(fall);
    }

    /// <summary>
    /// Avanza los chorros; [mouth] da dónde está la boca ahora (null: queda
    /// la de antes). [splash] se llama mientras el chorro pega en el suelo.
    /// Con [hold] (fotos) el chorro se queda a media caída.
    /// </summary>
    public void Step(double dt, Material material, System.Func<Vector3> mouth = null, System.Action<Vector3> splash = null, bool hold = false)
    {
        foreach (var s in _live.ToList())
        {
            double stop = PourArc.HeldAt(s.Fall);
            s.T = (hold && s.T <= stop) ? System.Math.Min(stop, s.T + dt) : s.T + dt;
            if (s.T >= PourArc.EndAt(s.Fall))
            {
                Root.Remove(s.Node);
                _live.Remove(s);
                continue;
            }
            var (tail, head) = PourArc.Span(s.T, s.Fall);
            if (tail <= 0L)
            {
                var m = (mouth is { } t2_ ? t2_() : default(Vector3));
                if (m is not null)
                {
                    s.Mouth = m;
                }
            }
            if (head >= 1L)
            {
                System.Action land = s.OnLand;
                s.OnLand = null;
                if (land is { } t3_) t3_();
                if (tail < 1L)
                {
                    if (splash is { } t4_) t4_(s.Land);
                }
            }
            if (head - tail < 1e-3)
            {
                s.Node.Mesh = null;
                continue;
            }
            s.Node.Mesh = new Mesh(_tube(s, tail, head), material);
        }
    }

    public void Dispose()
    {
        foreach (var s in _live)
        {
            Root.Remove(s.Node);
        }
        _live.Clear();
    }

    /// <summary>
    /// El tubo de [tail] a [head] (relativo a donde cae). Color de vértice
    /// como el agua de celdas: corriente hacia abajo y alfa 0 (cascada).
    /// </summary>
    public Geometry _tube(Stream s, double tail, double head)
    {
        const long n = 72;
        float[] pos = new float[n * 3];
        float[] nor = new float[n * 3];
        float[] col = new float[n * 4];
        uint[] idx = new uint[(_rings - 1) * _sides * 6];
        var down = (-s.Up) * 0.5;
        var prev = PourArc.Point(s.Mouth, s.Land, s.Up, tail);
        for (long r = 0; r < _rings; r++)
        {
            double f = tail + (((head - tail) * r) / (_rings - 1));
            var p = PourArc.Point(s.Mouth, s.Land, s.Up, f);
            var nx = PourArc.Point(s.Mouth, s.Land, s.Up, System.Math.Min(1.0, f + 0.02));
            Vector3 dir = (r == 0) ? nx - p : p - prev;
            if (dir.Length2 < 1e-10)
            {
                dir = -s.Up;
            }
            dir.Normalize();
            prev = p;
            var a = dir.Cross(s.Up);
            if (a.Length2 < 1e-8)
            {
                a = dir.Cross(Vector3.Create(1.0, 0.0, 0.0));
            }
            a.Normalize();
            var b = dir.Cross(a);
            b.Normalize();
            // Las puntas se afinan: no termina en un corte plano.
            double ends = System.Math.Min(1.0, ((double)System.Math.Min(r, _rings - 1 - r) / 2) + 0.25);
            double rad = PourArc.Radius(f, s.R0) * ends;
            for (long k = 0; k < _sides; k++)
            {
                double ang = (2L * System.Math.PI * k) / _sides;
                var o = (a * System.Math.Cos(ang)) + (b * System.Math.Sin(ang));
                long i = r * _sides + k;
                // Relativo al nodo (en el suelo): sin el temblor de float32 lejos
                // del centro del planeta.
                var v = p + (o * rad) - s.Land;
                pos[i * 3] = (float)(v.X);
                pos[i * 3 + 1] = (float)(v.Y);
                pos[i * 3 + 2] = (float)(v.Z);
                nor[i * 3] = (float)(o.X);
                nor[i * 3 + 1] = (float)(o.Y);
                nor[i * 3 + 2] = (float)(o.Z);
                col[i * 4] = (float)(down.X + 0.5);
                col[i * 4 + 1] = (float)(down.Y + 0.5);
                col[i * 4 + 2] = (float)(down.Z + 0.5);
                col[i * 4 + 3] = (float)(0.0);
            }
        }
        long w = 0;
        for (long r = 0; r < _rings - 1; r++)
        {
            for (long k = 0; k < _sides; k++)
            {
                long a = r * _sides + k;
                long b = r * _sides + (D.Mod((k + 1), _sides));
                long c = a + _sides;
                long d = b + _sides;
                idx[w++] = (uint)(a);
                idx[w++] = (uint)(c);
                idx[w++] = (uint)(b);
                idx[w++] = (uint)(b);
                idx[w++] = (uint)(c);
                idx[w++] = (uint)(d);
            }
        }
        return MeshGeometry.FromArrays(positions: pos, normals: nor, colors: col, indices: D.Wide(idx), retainCpuData: false);
    }
}
