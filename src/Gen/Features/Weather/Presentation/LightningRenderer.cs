// Traducido de features/weather/presentation/lightning_renderer.dart.
#nullable disable
namespace Worldloom.Features.Weather.Presentation;


/// <summary>
/// Dibuja el último rayo (`clima.md` §10.4): una cinta en zigzag con dos
/// ramas, de la base de las nubes al suelo, que mira a la cámara. Se arma
/// una malla por rayo (cada varios segundos) y se dibuja mientras
/// destella. Una llamada de dibujo; sin rayo, nada.
/// </summary>
public partial class LightningRenderer
{
    public const long _segments = 24;
    public readonly PreprocessedMaterial _material;
    public readonly Node Root;
    public LightningStrike _strike;

    public struct CtorPrivate { }
    public LightningRenderer(CtorPrivate _, PreprocessedMaterial _material, Node root)
    {
        this._material = _material;
        this.Root = root;
    }

    public static async Task<LightningRenderer> Create()
    {
        var material = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/lightning.fmat");
        var node = new Node(name: "lightning");
        node.ShadowCastingMode = ShadowCastingMode.Off;
        node.Layers = RenderLayers.Clouds;
        node.Visible = false;
        var r = new LightningRenderer(default(LightningRenderer.CtorPrivate), material, node);
        // Una malla de muestra para precompilar el material en la carga.
        node.Mesh = r._mesh(Vector3.Create(0.0, -1.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), Vector3.Create(0.0, 0.0, 5.0), 1L, 0.1);
        return r;
    }

    /// <summary>
    /// Empieza a dibujar [s]: baja desde [top] (u sobre el mar en la base
    /// de las nubes) hasta el suelo, visto desde [camera].
    /// </summary>
    public void Show(LightningStrike s, double seaRadius, double top, Vector3 camera)
    {
        _strike = s;
        var up = s.Ground.Normalized();
        var from = up * (seaRadius + top);
        // Un poco bajo el mar: el terreno lo tapa donde toca tierra.
        var to = up * (seaRadius - 4L);
        double dist = (s.Ground - camera).Length;
        Root.Mesh = _mesh(from, to, camera, s.Seed, System.Math.Max(0.6, dist * 0.0028));
        Root.Visible = true;
    }

    /// <summary>Destello del rayo al tiempo [t] (lo apaga al terminar).</summary>
    public void Update(double t)
    {
        var s = _strike;
        if (s is null)
        {
            return;
        }
        double age = t - s.Time;
        if (age < 0L || age > LightningField.FlashTime)
        {
            Root.Visible = false;
            _strike = null;
            return;
        }
        double k = age / LightningField.FlashTime;
        double glow = System.Math.Exp((-k) * 4L) * (0.5 + 0.5 * System.Math.Abs(System.Math.Cos(k * System.Math.PI * (5 + (D.Mod(s.Seed, 3))))));
        _material.Parameters.SetVec4("glow", Vector4.Create(0.78, 0.86, 1.0, D.Clamp((double)glow, 0.0, 1.0)));
    }

    /// <summary>
    /// La cinta: un tronco de [_segments] tramos con desvíos al azar (cada
    /// vez más chicos, como un rayo de verdad) y dos ramas.
    /// </summary>
    public Mesh _mesh(Vector3 from, Vector3 to, Vector3 camera, long seed, double width)
    {
        var rnd = new DartRandom(seed);
        var trunk = _jagged(from, to, rnd, 0.06);
        var lines = DartList<(DartList<Vector3>, double, double)>.Of(new (DartList<Vector3>, double, double)[]
        {
            (trunk, width, 1.0),
        });
        for (long b = 0; b < 2; b++)
        {
            long i = 4 + rnd.NextInt(D.DivInt(trunk.Length, 2));
            var start = trunk[i];
            var down = (to - from);
            down.Normalize();
            var side = _perp(down, rnd);
            double len = (to - from).Length * (0.18 + 0.15 * rnd.NextDouble());
            var end = start + (((down * 0.7) + (side * 0.7)).Normalized() * len);
            lines.Add((_jagged(start, end, rnd, 0.1), width * 0.55, 0.55));
        }
        long count = 0;
        foreach ((DartList<Vector3>, double, double) l in lines)
        {
            count += l.Item1.Length * 2;
        }
        float[] positions = new float[count * 3];
        float[] normals = new float[count * 3];
        float[] colors = new float[count * 4];
        DartList<long> indices = new DartList<long>();
        long v = 0;
        foreach (var it1_ in lines)
        {
            var pts = it1_.Item1;
            double w = it1_.Item2;
            double power = it1_.Item3;
            long first = v;
            for (long i = 0; i < pts.Length; i++)
            {
                var p = pts[i];
                var dir = ((i + 1 < pts.Length) ? pts[i + 1] - p : p - pts[i - 1]);
                dir.Normalize();
                var across = dir.Cross(camera - p);
                if (across.Length2 < 1e-9)
                {
                    across.SetValues(1.0, 0.0, 0.0);
                }
                across.Normalize();
                // Se afina hacia la punta.
                double taper = 1L - ((0.6 * i) / (pts.Length - 1));
                for (long side = -1; side <= 1; side += 2L)
                {
                    var q = p + (across * (side * w * taper));
                    positions[v * 3] = (float)(q.X);
                    positions[v * 3 + 1] = (float)(q.Y);
                    positions[v * 3 + 2] = (float)(q.Z);
                    normals[v * 3 + 1] = (float)(1.0);
                    colors[v * 4] = (float)((double)side);
                    colors[v * 4 + 1] = (float)(power);
                    colors[v * 4 + 3] = (float)(1.0);
                    v++;
                }
                if (i + 1 < pts.Length)
                {
                    long b = first + i * 2;
                    indices.AddAll(DartList<long>.Of(new long[] { b, b + 1, b + 2, b + 1, b + 3, b + 2 }));
                }
            }
        }
        var data = MeshData.Build(positions: positions, normals: normals, colors: colors, indices: D.Wide(DartTyped.Uint32ListFromList(indices)));
        return new Mesh(MeshGeometry.FromMeshData(data), _material);
    }

    /// <summary>Puntos de [a] a [b] con desvíos laterales de hasta [rough] × largo.</summary>
    public static DartList<Vector3> _jagged(Vector3 a, Vector3 b, DartRandom rnd, double rough)
    {
        var dir = b - a;
        double len = dir.Length;
        var down = dir / len;
        DartList<Vector3> pts = new DartList<Vector3>();
        var offset = new Vector3(default(Vector3.CtorZero));
        for (long i = 0; i <= _segments; i++)
        {
            double k = (double)i / _segments;
            if (i > 0 && i < _segments)
            {
                offset.Add(_perp(down, rnd) * (len * rough * 0.35 * rnd.NextDouble()));
                // Vuelve al eje hacia las puntas (nace en la nube, toca el suelo).
                offset.Scale(1L - 0.25 * k * k);
            }
            else
            {
                offset.SetZero();
            }
            pts.Add(a + (down * (len * k)) + offset);
        }
        return pts;
    }

    public static Vector3 _perp(Vector3 axis, DartRandom rnd)
    {
        var r = Vector3.Create(rnd.NextDouble() - 0.5, rnd.NextDouble() - 0.5, rnd.NextDouble() - 0.5);
        var o2_ = (r - (axis * r.Dot(axis)));
        o2_.Normalize();
        return o2_;
    }
}
