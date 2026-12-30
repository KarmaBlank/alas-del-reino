// Traducido de features/world/presentation/branch_cost.dart.
#nullable disable
namespace Worldloom.Features.World.Presentation;


/// <summary>
/// `ALAS_RAMAS=a,b,c` con `--medir` (`rendimiento.md` §4.9): cuánto cuesta
/// dibujar cada rama de la escena (`rama` o `rama/hijo`). Esconde una por turno, [window] s, entre
/// turnos con todo a la vista, y compara cada uno con sus dos vecinos: el
/// vuelo cambia de lugar, así que comparar promedios de toda la corrida no
/// serviría.
/// </summary>
public partial class BranchCost
{
    public static readonly BranchCost Instance = ((System.Func<BranchCost>)(() =>
    {
        var v = DartPlatform.Environment["ALAS_RAMAS"];
        if ((v is null) || DartString.IsEmpty(v))
        {
            return null;
        }
        return new BranchCost(default(BranchCost.CtorPrivate), DartString.Split(v, ","));
    }))();
    /// <summary>
    /// Lo que dura un turno y lo que se salta al empezarlo (s): el render que
    /// se lee es el del cuadro anterior.
    /// </summary>
    public const double Window = 1.0;
    /// <summary>
    /// Lo que dura un turno y lo que se salta al empezarlo (s): el render que
    /// se lee es el del cuadro anterior.
    /// </summary>
    public const double Settle = 0.2;
    public readonly DartList<string> Names;
    public readonly bool _once = SceneDepthReuse.Enabled;
    public long _turn = -1;
    public readonly DartList<(DartList<double> Draws, string Name, DartList<double> Render)> _turns = new DartList<(DartList<double> Draws, string Name, DartList<double> Render)>();
    public readonly DartList<Node> _hidden = new DartList<Node>();

    public struct CtorPrivate { }
    public BranchCost(CtorPrivate _, DartList<string> names)
    {
        this.Names = names;
    }

    /// <summary>Un cuadro a la hora [clock]: [render] ms y [draws] del anterior.</summary>
    public void Frame(Scene scene, double clock, double render, double draws)
    {
        long turn = D.Floor((clock / Window));
        if (turn != _turn)
        {
            _turn = turn;
            foreach (var n in _hidden)
            {
                n.Visible = true;
            }
            _hidden.Clear();
            TerrainRenderer.GroupFar = true;
            InstanceRange.Enabled = true;
            FolkTowns.JoinFar = true;
            Occlusion.Enabled = true;
            SceneDepthReuse.Enabled = _once;
            string name = D.IsOdd(turn) ? (string)(Names[D.Mod((D.DivInt(turn, 2)), Names.Length)]) : (string)(null);
            _turns.Add((Draws: new DartList<double>(), Name: name, Render: new DartList<double>()));
            if (name == "terreno-junto")
            {
                // No esconde nada: dibuja el terreno lejano suelto (§9.10). Lo que
                // «se ahorra» sale negativo: es lo que el grupo ahorra.
                TerrainRenderer.GroupFar = false;
            }
            else if (name == "aldea-junta")
            {
                FolkTowns.JoinFar = false;
            }
            else if (name == "tapado")
            {
                // Dibuja también lo tapado (§10.11). Negativo: lo que ahorra.
                Occlusion.Enabled = false;
            }
            else if (name == "una")
            {
                // La profundidad sale del color (§10.10). Positivo: lo que ahorra.
                SceneDepthReuse.Enabled = !_once;
            }
            else if (name == "niveles")
            {
                // Tampoco esconde: manda a dibujar los niveles que el shader pinta
                // en cero (§10.8). Negativo: lo que ahorra saltárselos.
                InstanceRange.Enabled = false;
            }
            else if (name is not null)
            {
                var r1_ = DartString.Split(name, "/");
                var top = r1_[0];
                var rest = r1_.Sublist(1);
                foreach (var n in scene.Root.Children)
                {
                    if (n.Name != top)
                    {
                        continue;
                    }
                    foreach (var t in rest.IsEmpty ? (IEnumerable<Node>)(DartList<Node>.Of(new Node[] { n })) : (IEnumerable<Node>)(n.Children.Where((Node c) => c.Name == ((string)(object)rest.First))))
                    {
                        if (!t.Visible)
                        {
                            continue;
                        }
                        t.Visible = false;
                        _hidden.Add(t);
                    }
                }
            }
        }
        if (clock - turn * Window < Settle)
        {
            return;
        }
        (((DartList<double> Draws, string Name, DartList<double> Render))(object)_turns.Last).Render.Add(render);
        (((DartList<double> Draws, string Name, DartList<double> Render))(object)_turns.Last).Draws.Add(draws);
    }

    public static double _median(DartList<double> v)
    {
        var s = D.Build(new DartList<double>(), l2_ =>
        {
            l2_.AddAll(v);
        });
        s.Sort();
        return s[D.DivInt(s.Length, 2)];
    }

    /// <summary>
    /// Por rama: ms de render y draws que se ahorran al esconderla (la
    /// mediana de los turnos) y en cuántos turnos se midió.
    /// </summary>
    public DartMap<string, DartMap<string, double>> ToJson()
    {
        var ms = new DartMap<string, DartList<double>>();
        var draws = new DartMap<string, DartList<double>>();
        for (long i = 1; i + 1 < _turns.Length; i++)
        {
            (DartList<double> Draws, string Name, DartList<double> Render) t = _turns[i];
            (DartList<double> Draws, string Name, DartList<double> Render) a = _turns[i - 1];
            (DartList<double> Draws, string Name, DartList<double> Render) b = _turns[i + 1];
            if (t.Name is null)
            {
                continue;
            }
            if (DartList<(DartList<double> Draws, string Name, DartList<double> Render)>.Of(new (DartList<double> Draws, string Name, DartList<double> Render)[]
            {
                t,
                a,
                b,
            }).Any(((DartList<double> Draws, string Name, DartList<double> Render) x) => x.Render.Length < 5))
            {
                continue;
            }
            double saved(DartList<double> x, DartList<double> y, DartList<double> z)
            {
                return ((_median(y) + _median(z)) / 2L) - _median(x);
            }
            (ms[t.Name] ??= new DartList<double>()).Add(saved(t.Render, a.Render, b.Render));
            (draws[t.Name] ??= new DartList<double>()).Add(saved(t.Draws, a.Draws, b.Draws));
        }
        return D.Build(new DartMap<string, DartMap<string, double>>(), l3_ =>
        {
            foreach (var n in ms.Keys)
            {
                l3_[n] = new DartMap<string, double>
                {
                    { "ms", (double)D.Round((_median(ms[n]) * 100L)) / 100 },
                    { "draws", D.Round(_median(draws[n])) },
                    { "turnos", ms[n].Length },
                };
            }
        });
    }
}
