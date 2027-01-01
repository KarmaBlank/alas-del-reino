#nullable disable
namespace Worldloom.Features.Sky.Presentation;

/// <summary>
/// Dibuja los cúmulos gigantes de [CloudTowers] (`clouds.md` §18): un cartel por
/// cúmulo, detrás de todo. En cada cuadro se ponen al día los números de uno solo:
/// cambian tan despacio que no se nota.
/// </summary>
public sealed class TowerRenderer
{
    /// <summary>Cuántos se dibujan a la vez: nunca hay más (`CumulosTest`).</summary>
    public const int Most = 26;
    public readonly Node Root = new(name: "cumulos");
    readonly List<(Node Node, PreprocessedMaterial Material, PreprocessedMaterial Back)> _slots = [];
    List<Domain.CloudTowers.One> _now = [];
    double _listed = double.NegativeInfinity, _ready, _last;
    int _turn;
    bool _baked;
    static readonly bool Trace = System.Environment.GetEnvironmentVariable("WL_CUMULOS") == "1";

    public static async Task<TowerRenderer> Create()
    {
        var t = new TowerRenderer();
        for (var i = 0; i < Most; i++)
        {
            var m = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/cumulo.fmat");
            var back = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/cumulo_fondo.fmat");
            var data = MeshData.Build(positions: [-1, 0, 0, 1, 0, 0, 1, 1, 0, -1, 1, 0], normals: [0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1],
                texCoords: [0, 0, 1, 0, 1, 1, 0, 1], indices: D.Wide(DartTyped.Uint32ListFromList(DartList<long>.Of(new long[] { 0, 1, 2, 0, 2, 3 }))));
            var n = new Node(name: $"cumulo-{i}", mesh: new Mesh(MeshGeometry.FromMeshData(data), m)) { ShadowCastingMode = ShadowCastingMode.Off, FrustumCulled = false, Visible = false };
            n.Add(new Node(name: $"cumulo-{i}-fondo", mesh: new Mesh(MeshGeometry.FromMeshData(data), back)) { ShadowCastingMode = ShadowCastingMode.Off, FrustumCulled = false });
            t._slots.Add((n, m, back));
            t.Root.Add(n);
        }
        // El dibujo se calcula aparte mientras se entra al mundo: los primeros aparecen de a poco.
        _ = t.Bake();
        return t;
    }

    async Task Bake()
    {
        var pixels = await WorkerPool.Heavy.Run(static (int _) => Domain.CloudTowers.Bake(), 0);
        var map = Texture2D.FromPixels(pixels, Domain.CloudTowers.Columns * Domain.CloudTowers.Width, Domain.CloudTowers.Shapes / Domain.CloudTowers.Columns * Domain.CloudTowers.Height,
            content: TextureContent.Data, sampling: new TextureSampling(maxMipmapLevels: 5L, addressMode: SamplerAddressMode.ClampToEdge));
        foreach (var (_, m, back) in _slots)
            foreach (var one in (PreprocessedMaterial[])[m, back]) one.Parameters.SetTexture("tower_map", map.GpuTexture, sampler: map.SampledSampler);
        _baked = true;
    }

    /// <summary>[show]: 0 bajo tierra o con el cielo tapado.</summary>
    public void Update(Vector3 eye, double sea, long seed, double time, double show, SkyRig sky)
    {
        _ready = System.Math.Clamp(_ready + (_baked ? System.Math.Clamp(time - _last, 0, 0.1) / 2 : 0), 0, 1);
        _last = time;
        show *= _ready;
        if (show < 0.004)
        {
            foreach (var (n, _, _) in _slots) n.Visible = false;
            _listed = double.NegativeInfinity;
            return;
        }
        var all = false;
        if (_turn == 0 && System.Math.Abs(time - _listed) > 0.5 || double.IsNegativeInfinity(_listed))
        {
            all = double.IsNegativeInfinity(_listed);
            _listed = time;
            var found = Domain.CloudTowers.Around(new((float)eye.X, (float)eye.Y, (float)eye.Z), sea, seed, time);
            if (found.Count > Most) found.RemoveRange(0, found.Count - Most);
            _now = found;
            if (Trace) System.Console.WriteLine($"CUMULOS {found.Count} listo={_baked} ve={show:0.00} " + string.Join(" ", System.Linq.Enumerable.Select(found, c => $"{Vector3.Create(c.At.X, c.At.Y, c.At.Z).DistanceTo(eye):0}u x{c.Size:0} {c.Show:0.00}")));
        }
        for (var i = 0; i < Most; i++)
        {
            if (!all && i != _turn) continue;
            Put(i, show, sea, sky);
        }
        _turn = (_turn + 1) % Most;
    }

    void Put(int i, double show, double sea, SkyRig sky)
    {
        var (n, m, back) = _slots[i];
        n.Visible = i < _now.Count;
        if (!n.Visible) return;
        var c = _now[i];
        var at = Vector3.Create(c.At.X, c.At.Y, c.At.Z);
        n.LocalTransform = Matrix4.Translation(at);
        var p = m.Parameters;
        foreach (var q in (MaterialParameters[])[p, back.Parameters])
        {
            q.SetVec4("foot", Vector4.Create(at.X, at.Y, at.Z, c.Size));
            q.SetVec4("look", Vector4.Create(c.Shape, c.Flip ? -1 : 1, c.Show * show, c.Dim));
            q.SetFloat("rise", at.Length - sea);
        }
        p.SetVec3("sun", sky.LightDirection);
        p.SetVec4("light", Vector4.Create(sky.SunColor.X, sky.SunColor.Y, sky.SunColor.Z, sky.Daylight > 0.02 ? 0 : sky.MoonGlow));
        p.SetVec2("hour", Vector2.Create(sky.CloudDusk, sky.Daylight));
        p.SetVec3("air", sky.SkyHorizon);
        p.SetVec3("zenith", sky.SkyZenith);
    }
}
