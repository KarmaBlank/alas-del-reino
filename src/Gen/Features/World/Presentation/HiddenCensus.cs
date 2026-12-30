// Traducido de features/world/presentation/hidden_census.dart.
#nullable disable
namespace Worldloom.Features.World.Presentation;


/// <summary>
/// `ALAS_TAPADO=&lt;archivo&gt;` (`rendimiento.md` §10.11): cada 5 s, cuántos
/// dibujos de los que están en la vista quedan enteros detrás del terreno
/// (una loma). Solo cuenta: no cambia lo que se dibuja.
/// </summary>
public static partial class HiddenCensus
{
    public static readonly string _file = DartPlatform.Environment["ALAS_TAPADO"];
    public static double _next = 20.0;
    public static double _clock = 0.0;

    public static void Frame(Scene scene, PlanetFlightWorld world, double dt, string phase, string state)
    {
        var file = _file;
        if (file is null)
        {
            return;
        }
        _clock += dt;
        if (_clock < _next)
        {
            return;
        }
        _next = _clock + 5L;
        var cam = scene.Camera;
        if (cam is null)
        {
            return;
        }
        var eye = cam.Position;
        var watch = new DartStopwatch();
        watch.Start();
        // La altura de una celda de ~1 u se pregunta una sola vez.
        var heights = new DartMap<(long, long, long), double>();
        double ground(Vector3 p)
        {
            var d = p.Normalized();
            double k = 0.5 * world.Sampler.Config.Radius;
            return heights.PutIfAbsent((D.Round((d.X * k)), D.Round((d.Y * k)), D.Round((d.Z * k))), () => world.Sampler.SurfaceRadius(d.X, d.Y, d.Z));
        }
        // Si el terreno tapa el punto [p]: el rayo pasa medio metro por debajo
        // del suelo en algún lugar antes de llegar.
        bool blocked(Vector3 p)
        {
            double len = p.DistanceTo(eye);
            if (len < 12L)
            {
                return false;
            }
            long n = System.Math.Min(96L, 8 + (D.ToInt((double)len / 6L)));
            for (long i = 1; i < n; i++)
            {
                double t = (double)i / n;
                var at = eye + ((p - eye) * (t * t));
                if (at.DistanceTo(p) < 3L)
                {
                    break;
                }
                if (ground(at) > at.Length + 0.5)
                {
                    return true;
                }
            }
            return false;
        }
        bool boxHidden(Aabb3 b, Matrix4 m)
        {
            for (long i = 0; i < 9; i++)
            {
                Vector3 p = (i == 8) ? b.Center : Vector3.Create(((i & 1) == 0) ? b.Min.X : b.Max.X, ((i & 2) == 0) ? b.Min.Y : b.Max.Y, ((i & 4) == 0) ? b.Min.Z : b.Max.Z);
                if (!blocked(m.Transformed3(p)))
                {
                    return false;
                }
            }
            return true;
        }
        // Lo que atrapa el horizonte (§10.11) con el margen de estar quieto y de correr.
        var cfg = world.Sampler.Config;
        TerrainHorizon horizon(double slack)
        {
            return TerrainHorizon.Build(eye: eye, slack: slack, radius: cfg.Radius, ground: (double x, double y, double z) => cfg.Radius + world.Sampler.Elevation(x, y, z) * cfg.MaxElevation);
        }
        var tries = DartList<TerrainHorizon>.Of(new TerrainHorizon[] { horizon(0.6), horizon(1.2), horizon(4.0) });
        var caught = new DartMap<string, DartList<long>>();
        var branch = "";
        void tally(Aabb3 b, Matrix4 m)
        {
            var w = b.Transformed(m, new Aabb3());
            var c = (caught[branch] ??= DartList<long>.Of(new long[] { 0L, 0L, 0L, 0L }));
            c[0]++;
            for (long i = 0; i < tries.Length; i++)
            {
                if (tries[i].Hides(w.Min.X, w.Min.Y, w.Min.Z, w.Max.X, w.Max.Y, w.Max.Z))
                {
                    c[i + 1]++;
                }
            }
        }
        // Por rama: dibujos en la vista, tapados, instancias y tapadas.
        var @out = new DartMap<string, DartList<long>>();
        var size = new Size(1920.0, 1080.0);
        void walk(Node n, DartList<long> into)
        {
            if (!n.Visible)
            {
                return;
            }
            var mesh = n.Mesh;
            var inst = (n.GetComponent<InstancedMeshComponent>() is { } t1_ ? t1_.InstancedMesh : default(InstancedMesh));
            if (((mesh is not null) || (inst is not null)) && n.IsVisibleTo(cam, size))
            {
                var world2 = n.GlobalTransform;
                if (mesh is not null)
                {
                    long draws = mesh.Primitives.Length;
                    into[0] += draws;
                    // Con esqueleto, el nodo no dice dónde está: lo dicen los huesos.
                    var bones = (n.Skin is { } t2_ ? t2_.Joints.NonNulls : default(IEnumerable<Node>)) ?? new DartList<Node>();
                    var b = mesh.LocalBounds;
                    bool hidden = bones.IsNotEmpty ? bones.Every((Node j) =>
                    {
                        var at = j.GlobalTransform.GetTranslation();
                        return blocked(at + at.Normalized());
                    }) : (b is not null) && boxHidden(b, world2);
                    if (hidden)
                    {
                        into[1] += draws;
                        if (bones.IsEmpty)
                        {
                            tally(b, world2);
                        }
                    }
                }
                if (inst is not null)
                {
                    into[0]++;
                    var b = inst.Geometry.LocalBounds;
                    var f = cam.GetFrustum(size);
                    long seen = 0;
                    long hidden = 0;
                    var all = inst.Instances;
                    long step = System.Math.Max(1L, D.DivInt(all.Length, 250));
                    for (long i = 0; (b is not null) && i < all.Length; i += step)
                    {
                        var m = (Matrix4)(world2 * all[i]);
                        if (!f.IntersectsWithAabb3(b.Transformed(m, new Aabb3())))
                        {
                            continue;
                        }
                        seen++;
                        if (boxHidden(b, m))
                        {
                            hidden++;
                        }
                    }
                    if ((b is not null) && (seen == hidden) && seen > 0)
                    {
                        into[1]++;
                        if (inst.AggregateBounds is var s3_ && s3_ is { } t4_ && t4_ is var a)
                        {
                            tally(a, world2);
                        }
                    }
                    into[2] += seen * step;
                    into[3] += hidden * step;
                }
            }
            foreach (var c in n.Children)
            {
                walk(c, into);
            }
        }
        foreach (var top in scene.Root.Children)
        {
            branch = top.Name;
            walk(top, (@out[DartString.IsEmpty(top.Name) ? "(sin nombre)" : top.Name] ??= DartList<long>.Of(new long[] { 0L, 0L, 0L, 0L })));
        }
        var sum = DartList<long>.Of(new long[] { 0L, 0L, 0L, 0L });
        foreach (var v in @out.Values)
        {
            for (long i = 0; i < 4; i++)
            {
                sum[i] += v[i];
            }
        }
        double above = eye.Length - ground(eye);
        new DartFile(file).WriteAsStringSync(($"{phase} alto={D.ToStringAsFixed(above, 0L)} total:{sum.Join("/")} " + $"{(@out.Entries.Where((DartMapEntry<string, DartList<long>> e) => ((DartList<long>)(object)e.Value)[0] > 0).Map((System.Func<DartMapEntry<string, DartList<long>>, string>)((DartMapEntry<string, DartList<long>> e) => $"{((string)(object)e.Key)}:{((DartList<long>)(object)e.Value).Join("/")}")).Join(" "))} " + $"({watch.ElapsedMilliseconds} ms) horizonte={state} " + $"{caught.Entries.Map((System.Func<DartMapEntry<string, DartList<long>>, string>)((DartMapEntry<string, DartList<long>> e) => $"{((string)(object)e.Key)}={((DartList<long>)(object)e.Value).Join("/")}")).Join(" ")}\n"), mode: DartFileMode.Append);
    }
}
