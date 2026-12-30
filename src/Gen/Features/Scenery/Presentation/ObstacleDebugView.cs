// Traducido de features/scenery/presentation/obstacle_debug_view.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Presentation;


/// <summary>
/// `--choques` (`granja.md` §6.1): dibuja las formas sólidas cercanas
/// (cercas, piezas, comederos, gente, rocas y árboles) como cápsulas
/// translúcidas magenta, y la esfera del viajero en cian. Solo para
/// probar: no cambia nada del juego.
/// </summary>
public partial class ObstacleDebugView
{
    /// <summary>Lo enciende `main.dart` con `--choques`.</summary>
    public static bool On = false;
    /// <summary>Hasta dónde se dibuja (u) y cada cuánto se rearma (s).</summary>
    public const double Range = 10.0;
    /// <summary>Hasta dónde se dibuja (u) y cada cuánto se rearma (s).</summary>
    public const double Every = 0.25;
    public static readonly UnlitMaterial _mat = D.Also(new UnlitMaterial(), o1_ =>
    {
        o1_.AlphaMode = AlphaMode.Blend;
        o1_.VertexColorWeight = 1.0;
    });
    public static readonly Vector3 _solid = Vector3.Create(1.0, 0.15, 0.85);
    public static readonly Vector3 _me = Vector3.Create(0.1, 0.9, 1.0);
    public readonly global::Worldloom.Motor.Scene Scene;
    /// <summary>
    /// Se pide cada vez: el mundo de vuelo se crea después que la página
    /// (`WorldGame.flightWorld` es `late`).
    /// </summary>
    public readonly System.Func<SceneryObstacles> Obstacles;
    /// <summary>Centro y radio de la esfera del viajero (o de su montura).</summary>
    public readonly System.Func<(Vector3 At, double Radius)> Player;
    public Node _node;
    public double _t = 0.0;

    public ObstacleDebugView(global::Worldloom.Motor.Scene scene, System.Func<SceneryObstacles> obstacles, System.Func<(Vector3 At, double Radius)> player)
    {
        this.Scene = scene;
        this.Obstacles = obstacles;
        this.Player = player;
    }

    public void Update(double dt)
    {
        _t -= dt;
        if (_t > 0L)
        {
            return;
        }
        _t = Every;
        (Vector3 At, double Radius) me = Player();
        var origin = me.At.Clone();
        var b = new MeshBuilder();
        var solids = Obstacles();
        solids.ForEachNear(me.At, Range, (Obstacle o) =>
        {
            if (o.IsRock)
            {
                _rock(b, solids, o, origin);
                return;
            }
            _capsule(b, o.Center - origin, o.Up, o.Radius, o.HalfLength, o.Radius * o.Squash, _solid, 0.3);
        });
        _capsule(b, new Vector3(default(Vector3.CtorZero)), origin.Normalized(), me.Radius, 0.0, me.Radius, _me, 0.25);
        if (_node is not null)
        {
            Scene.Remove(_node);
        }
        var m = b.Build();
        var geo = MeshGeometry.FromMeshData(MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices)));
        var o2_ = new Node(name: "choques", mesh: new Mesh(geo, _mat));
        o2_.ShadowCastingMode = ShadowCastingMode.Off;
        o2_.Layers = RenderLayers.Clouds;
        o2_.LocalTransform = Matrix4.Translation(origin);
        _node = o2_;
        Scene.Add(_node);
    }

    /// <summary>
    /// Cápsula de 8 lados: un tubo de largo 2·[half] y tapas de alto [cap]
    /// (el radio por el aplastado, en las rocas). Caras de los dos lados.
    /// </summary>
    public static void _capsule(MeshBuilder b, Vector3 c, Vector3 up, double r, double half, double cap, Vector3 color, double alpha)
    {
        const long n = 8;
        var x = up.Cross(Vector3.Create(0.0, 0.0, 1.0));
        if (x.Length2 < 1e-6)
        {
            x = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        x.Normalize();
        var z = up.Cross(x);
        z.Normalize();
        // Anillos: punta, media tapa, borde del tubo (×2), media tapa, punta.
        var rings = DartList<(double, double)>.Of(new (double, double)[]
        {
            ((-half) - cap, 0.0),
            ((-half) - cap * 0.7, r * 0.7),
            (-half, r),
            (half, r),
            (half + cap * 0.7, r * 0.7),
            (half + cap, 0.0),
        });
        DartList<DartList<long>> ids = new DartList<DartList<long>>();
        foreach (var it3_ in rings)
        {
            double a = it3_.Item1;
            double rr = it3_.Item2;
            ids.Add(D.Build(new DartList<long>(), l4_ =>
            {
                for (long k = 0; k < n; k++)
                {
                    l4_.Add(b.Vertex(c + (up * a) + (((x * System.Math.Cos((k * 2 * System.Math.PI) / n)) + (z * System.Math.Sin((k * 2 * System.Math.PI) / n))) * rr), up, color, alpha));
                }
            }));
        }
        for (long q = 0; q + 1 < ids.Length; q++)
        {
            for (long k = 0; k < n; k++)
            {
                long a0 = ids[q][k];
                long a1 = ids[q][D.Mod((k + 1), n)];
                long b0 = ids[q + 1][k];
                long b1 = ids[q + 1][D.Mod((k + 1), n)];
                var o5_ = b;
                o5_.Triangle(a0, a1, b1);
                o5_.Triangle(a0, b1, b0);
                o5_.Triangle(a0, b1, a1);
                o5_.Triangle(a0, b0, b1);
            }
        }
    }

    /// <summary>
    /// Una piedra: su poliedro exacto (`scenery_v2.md` §20.6), un pelín
    /// inflado para que se vea por encima de la malla.
    /// </summary>
    public static void _rock(MeshBuilder b, SceneryObstacles solids, Obstacle o, Vector3 origin)
    {
        long v = RockHull.VariantOf(o.Squash);
        if (v < 0 || v >= solids.RockFaces.Length)
        {
            return;
        }
        var up = o.Up;
        var x = RockHull.SideAxis(up, RockHull.YawOf(o.Squash));
        var z = x.Cross(up);
        double w = o.Radius * 1.01;
        var c = o.Center - origin;
        foreach (var f in solids.RockFaces[v])
        {
            var ids = D.Build(new DartList<long>(), l6_ =>
            {
                foreach (var p in f)
                {
                    l6_.Add(b.Vertex(c + (x * (p.X * w)) + (up * (p.Y * w)) + (z * (p.Z * w)), up, _solid, 0.3));
                }
            });
            for (long i = 1; i + 1 < ids.Length; i++)
            {
                var o7_ = b;
                o7_.Triangle(ids[0], ids[i], ids[i + 1]);
                o7_.Triangle(ids[0], ids[i + 1], ids[i]);
            }
        }
    }

    public void Dispose()
    {
        if (_node is not null)
        {
            Scene.Remove(_node);
        }
        _node = null;
    }
}
