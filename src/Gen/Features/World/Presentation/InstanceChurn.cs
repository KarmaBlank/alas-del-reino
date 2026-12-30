// Traducido de features/world/presentation/instance_churn.dart.
#nullable disable
namespace Worldloom.Features.World.Presentation;


/// <summary>
/// Con `ALAS_RAMAS` y `--medir` (`rendimiento.md` §4.9): cuántas instancias
/// rehace el motor en cada cuadro, por capa. Cuando cambia una instancia, el
/// motor rehace los datos de toda su malla. Deja una fila por cuadro en
/// `perf_cuadros.csv` para cruzarlo con lo que tardó.
/// </summary>
public partial class InstanceChurn
{
    public readonly DartMap<InstancedMesh, (string Layer, long Revision)> _seen = new DartMap<InstancedMesh, (string Layer, long Revision)>();
    public readonly DartSet<string> _layers = new DartSet<string>();
    public readonly DartList<(double, double, double, double, DartMap<string, long>)> _rows = new DartList<(double, double, double, double, DartMap<string, long>)>();
    public long _frame = 0;

    /// <summary>Las mallas que cambiaron desde el cuadro anterior: instancias por capa.</summary>
    public DartMap<string, long> Scan(Scene scene)
    {
        if ((D.Mod(_frame++, 30)) == 0)
        {
            void walk(Node n, string layer, long depth)
            {
                var m = (n.GetComponent<InstancedMeshComponent>() is { } t1_ ? t1_.InstancedMesh : default(InstancedMesh));
                if ((m is not null) && (!_seen.ContainsKey(m)))
                {
                    _seen[m] = (Layer: layer, Revision: m.Revision);
                    _layers.Add(layer);
                }
                foreach (var c in n.Children)
                {
                    walk(c, (depth == 0) ? $"{layer}/{c.Name}" : layer, depth + 1);
                }
            }
            foreach (var top in scene.Root.Children)
            {
                if (top.Name == "criatura")
                {
                    continue;
                }
                walk(top, top.Name, (top.Name == "scenery") ? 0L : 1L);
            }
        }
        var @out = new DartMap<string, long>();
        foreach (var e in _seen.Entries)
        {
            long r = ((InstancedMesh)(object)e.Key).Revision;
            if (r == (((string Layer, long Revision))(object)e.Value).Revision)
            {
                continue;
            }
            _seen[((InstancedMesh)(object)e.Key)] = (Layer: (((string Layer, long Revision))(object)e.Value).Layer, Revision: r);
            @out[(((string Layer, long Revision))(object)e.Value).Layer] = (@out.Get((((string Layer, long Revision))(object)e.Value).Layer) ?? 0) + ((InstancedMesh)(object)e.Key).InstanceCount;
        }
        return @out;
    }

    public void Row(double frame, double tick, double render, double passes, DartMap<string, long> churn)
    {
        _rows.Add((frame, tick, render, passes, churn));
    }

    public void Write()
    {
        var names = _layers.ToList();
        names.Sort();
        var @out = new DartStringBuffer($"cuadro;tick;render;pases;{names.Join(";")}\n");
        foreach (var it2_ in _rows)
        {
            double f = it2_.Item1;
            double t = it2_.Item2;
            double r = it2_.Item3;
            double p = it2_.Item4;
            var c = it2_.Item5;
            @out.Writeln(D.Build(new DartList<double>(), l3_ =>
            {
                l3_.Add(f);
                l3_.Add(t);
                l3_.Add(r);
                l3_.Add(p);
                foreach (var n in names)
                {
                    l3_.Add(c.Get(n) ?? 0);
                }
            }).Join(";"));
        }
        new DartFile("perf_cuadros.csv").WriteAsStringSync($"{D.S(@out)}");
    }
}
