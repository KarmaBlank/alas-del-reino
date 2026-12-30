// Traducido de features/raft/presentation/raft_view.dart.
#nullable disable
namespace Worldloom.Features.Raft.Presentation;


/// <summary>
/// Lo que se mueve de las balsas: velas, verga y espadilla
/// (`balsa_y_viento.md` §4). Todas en una llamada de dibujo.
/// </summary>
public partial class RaftView
{
    public const long _wood = 9068600;
    public const long _rope = 13217914;
    public static readonly DartList<long> _cloth = DartList<long>.Unmodifiable(new long[] { 0xEFE3C8L, 0xE8D9BAL });
    /// <summary>
    /// La espadilla: del puño a la pala, girando en su horquilla.
    /// El alto de la horquilla y cuánto baja el remo hacia la pala.
    /// </summary>
    public const double OarPivot = 0.22;
    /// <summary>
    /// La espadilla: del puño a la pala, girando en su horquilla.
    /// El alto de la horquilla y cuánto baja el remo hacia la pala.
    /// </summary>
    public const double OarDip = 0.27;
    /// <summary>
    /// La espadilla: del puño a la pala, girando en su horquilla.
    /// El alto de la horquilla y cuánto baja el remo hacia la pala.
    /// </summary>
    public const double OarGrip = 0.62;
    public const long WindStreaks = 26;
    public const double WindReach = 14.0;
    public readonly global::Worldloom.Motor.Scene Scene;
    public PartBatch _batch;

    public RaftView(global::Worldloom.Motor.Scene scene)
    {
        this.Scene = scene;
        var m = PartMesh.Tube();
        _batch = new PartBatch(MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false), D.Also(new PhysicallyBasedMaterial(), o1_ =>
        {
            o1_.VertexColorWeight = 1.0;
            o1_.MetallicFactor = 0.0;
            o1_.RoughnessFactor = 0.9;
        }), shadow: true);
        Scene.Add(_batch.Node);
    }

    public void Begin()
    {
        _batch.Begin();
    }

    public void End()
    {
        _batch.End();
    }

    /// <summary>
    /// Una vela: [foot] el pie del mástil, [across] la verga, [up] arriba y
    /// [to] hacia donde se infla.
    /// </summary>
    public void Sail(Vector3 foot, Vector3 across, Vector3 up, Vector3 to, double open, double fill, double time)
    {
        Vector3 at(double a, double b)
        {
            var p = SailShape.Point(a, b, open, fill, time);
            return foot + (across * p.X) + (up * p.Y) + (to * p.Z);
        }
        var yard = foot + (up * SailShape.Top);
        _batch.Stretch(yard - (across * 0.72), yard + (across * 0.72), 0.028, _wood);
        const long nx = 6;
        const long ny = 7;
        var grid = D.Build(new DartList<DartList<Vector3>>(), l2_ =>
        {
            for (long j = 0; j <= ny; j++)
            {
                l2_.Add(D.Build(new DartList<Vector3>(), l3_ =>
                {
                    for (long i = 0; i <= nx; i++)
                    {
                        l3_.Add(at(((double)i / nx) * 2L - 1L, (double)j / ny));
                    }
                }));
            }
        });
        for (long j = 0; j < ny; j++)
        {
            for (long i = 0; i < nx; i++)
            {
                _batch.Panel(grid[j][i], grid[j][i + 1], grid[j + 1][i], grid[j + 1][i + 1], 0.006, _cloth[D.IsEven(i) ? 0L : 1L]);
            }
        }
        // Las escotas: de las puntas de abajo al pie.
        if (open > 0.3)
        {
            foreach (long i in DartList<long>.Unmodifiable(new long[] { 0L, nx }))
            {
                _batch.Stretch(grid[ny][i], foot + (up * 0.12), 0.007, _rope);
            }
        }
    }

    public void Oar(Vector3 pivot, Vector3 aft, Vector3 right, Vector3 up, double swing)
    {
        var @out = (aft * System.Math.Cos(swing)) + (right * System.Math.Sin(swing));
        var dir = (@out - (up * OarDip));
        dir.Normalize();
        var grip = pivot - (dir * OarGrip);
        var tip = pivot + (dir * 1.45);
        _batch.Stretch(grip, tip, 0.024, _wood);
        var flat = dir.Cross(up);
        flat.Normalize();
        var blade = tip + (dir * 0.55);
        _batch.Panel(tip - (flat * 0.06), tip + (flat * 0.06), blade - (flat * 0.1), blade + (flat * 0.1), 0.018, _wood);
    }

    /// <summary>
    /// El Soplo a los [k] (0–1) de su vida: vetas de aire que corren por el
    /// cono girando en espiral. Se afinan hasta nada en las puntas y al
    /// nacer y morir: aparecen y se van sin golpe.
    /// </summary>
    public void Wind(Vector3 from, Vector3 dir, Vector3 up, double k)
    {
        var side = up.Cross(dir);
        side.Normalize();
        var rise = dir.Cross(side);
        rise.Normalize();
        Vector3 at(long i, double s)
        {
            double a = i * 2.39996 + s * 0.35;
            double r = (0.12 + 0.2 * s) * System.Math.Sqrt((double)(i + 1) / WindStreaks) + 0.06;
            return from + (dir * s) + (side * (System.Math.Cos(a) * r)) + (rise * (System.Math.Sin(a) * r - 0.05));
        }
        for (long i = 0; i < WindStreaks; i++)
        {
            // Cada veta sale un poco después que la anterior.
            double late = (0.6 * (D.Mod((i * 7), WindStreaks))) / WindStreaks;
            double t = (k - late) / 0.4;
            if (t <= 0L || t >= 1L)
            {
                continue;
            }
            double head = 0.9 + t * (WindReach - 0.9);
            double len = 1L + 2.5 * t;
            double w = 0.02 * System.Math.Sin(System.Math.PI * t);
            const long parts = 6;
            var a = at(i, head);
            for (long p = 1; p <= parts; p++)
            {
                var b = at(i, System.Math.Max(0.6, head - ((len * p) / parts)));
                _batch.Stretch(a, b, w * System.Math.Sin((System.Math.PI * (p - 0.5)) / parts), 0xeef6fbL);
                a = b;
            }
        }
    }

    public void Dispose()
    {
        Scene.Remove(_batch.Node);
    }
}
