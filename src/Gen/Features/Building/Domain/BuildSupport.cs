// Traducido de features/building/domain/build_support.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>
/// Apoyo entre piezas (`construccion_v3.md` §4). Dart puro: se calcula de
/// las piezas, no se guarda, y da lo mismo en todas las máquinas.
///
/// Cada pieza de grilla toca **puntos** de la grilla: las esquinas de su
/// celda o de su borde (o su vértice), a la altura de su pie y, si es
/// vertical, de su tope. Dos piezas que comparten un punto se apoyan.
/// El apoyo vale 1 en lo que toca el terreno y baja al pasar de una
/// pieza a otra: poco hacia arriba (una pared sobre otra, un piso sobre
/// una pared), 1/voladizo de costado (un piso que sale de otro).
/// </summary>
public partial class BuildSupport
{
    /// <summary>Lo que se pierde al subir (una pared sobre otra).</summary>
    public const double UpLoss = 0.02;
    /// <summary>Por debajo de esto no hay apoyo.</summary>
    public const double Eps = 0.000001;
    /// <summary>Un pie a menos de esto sobre el terreno lo toca.</summary>
    public const double GroundGap = 0.2;
    /// <summary>Los materiales pesados (voladizo 1).</summary>
    public static readonly DartSet<string> Heavy = DartSet<string>.Of(new string[] { "piedra", "sillar", "ladrillo", "adobe" });
    // La tierra con pasto (el domo del Hobbit) no: se traba como un domo y
    // su centro va de costado.
    public static readonly DartSet<string> _heavy = Heavy;
    public readonly System.Func<double, double, double> GroundAt;
    /// <summary>Apoyo de cada pieza de grilla, de 0 (sin apoyo) a 1 (en el suelo).</summary>
    public readonly DartMap<long, double> Stability = new DartMap<long, double>();
    public readonly DartMap<long, BuildSupportNode> _nodes = new DartMap<long, BuildSupportNode>();
    public readonly DartMap<long, DartList<BuildSupportNode>> _at = new DartMap<long, DartList<BuildSupportNode>>();

    public BuildSupport(IEnumerable<PieceRecord> pieces, System.Func<double, double, double> groundAt)
    {
        this.GroundAt = groundAt;
        foreach (var p in pieces)
        {
            var n = BuildSupportNode.Of(p, GroundAt);
            if (n is null)
            {
                continue;
            }
            _index(n);
        }
        // Todo de una (al cargar): desde lo que toca el terreno.
        DartList<BuildSupportNode> queue = new DartList<BuildSupportNode>();
        foreach (var n in _nodes.Values)
        {
            Stability[n.Id] = n.Grounded ? 1.0 : 0.0;
            if (n.Grounded)
            {
                queue.Add(n);
            }
        }
        _relax(queue, Stability);
    }

    /// <summary>Las piezas que conoce (para ponerse al día con un cambio).</summary>
    public IEnumerable<long> Ids
    {
        get => _nodes.Keys;
    }

    /// <summary>
    /// La construcción entera de [id] (`construccion_v3.md` §7): las piezas
    /// unidas a ella por puntos de apoyo compartidos, ella incluida.
    ///
    /// Los bloques de relleno (el cimiento que pone el asiento de un plano,
    /// [isFill]) cuentan como terreno: se eligen con lo que está parado
    /// encima de su columna, pero no unen de costado. Así dos casas cuyos
    /// cimientos se tocan son dos obras, no un pueblo entero.
    /// </summary>
    public DartSet<long> Connected(long id)
    {
        var first = _nodes[id];
        if (first is null)
        {
            return new DartSet<long>();
        }
        var seen = DartSet<long>.Of(new long[] { id });
        var todo = DartList<BuildSupportNode>.Of(new BuildSupportNode[] { first });
        while (todo.IsNotEmpty)
        {
            var n = todo.RemoveLast();
            foreach (long k in n.Points)
            {
                foreach (var m in _at[k] ?? new DartList<BuildSupportNode>())
                {
                    if (seen.Contains(m.Id) || (!_joins(n, m)))
                    {
                        continue;
                    }
                    seen.Add(m.Id);
                    todo.Add(m);
                }
            }
        }
        return seen;
    }

    /// <summary>Si [a] y [b], que se tocan, son de la misma obra al elegir.</summary>
    public static bool _joins(BuildSupportNode a, BuildSupportNode b)
    {
        if ((!a.Fill) && (!b.Fill))
        {
            return true;
        }
        // Un relleno solo une su columna: la pila de bloques y lo que se
        // apoya justo encima (o lo que lo tapa, visto desde arriba).
        if ((a.Column is null) || (a.Column != b.Column))
        {
            return false;
        }
        if (a.Fill && b.Fill)
        {
            return true;
        }
        BuildSupportNode f = a.Fill ? a : b;
        BuildSupportNode o = a.Fill ? b : a;
        return o.Bottom == f.Top;
    }

    /// <summary>Relleno de cimiento: se elige con su columna, no une de costado.</summary>
    public static bool IsFill(string type)
    {
        return (type == Pieces.BloquePiedra) || (type == Pieces.BloqueTierra) || (type == Pieces.CimientoPiedra);
    }

    public void _index(BuildSupportNode n)
    {
        _nodes[n.Id] = n;
        foreach (long k in n.Points)
        {
            (_at[k] ??= new DartList<BuildSupportNode>()).Add(n);
        }
    }

    /// <summary>
    /// Celdas que sale de costado cada material, contando la que toca lo
    /// que la sostiene: madera 3, techos 2, piedra 1.
    /// </summary>
    public static long Cantilever(PieceDef d)
    {
        if ((d.Layer == CellLayer.Roof) && (d.Snap == Snap.Cell))
        {
            return 2;
        }
        foreach (var k in d.Cost.Keys)
        {
            if (_heavy.Contains(k))
            {
                return 1;
            }
        }
        return 3;
    }

    /// <summary>Las vigas: cuelgan bajo su pie y un piso encima sube sin perder.</summary>
    public static bool Beam(string id)
    {
        return (id == Pieces.VigaMadera) || (id == Pieces.VigaTroncos);
    }

    /// <summary>Los cimientos se hunden en el terreno hasta 2 niveles (§2.1).</summary>
    public static bool Sinks(PieceDef d)
    {
        return (d.Id == Pieces.PilarPiedra) || (d.Id == Pieces.PiloteTronco) || (d.Id == Pieces.ZocaloPiedra) || (d.Id == Pieces.CimientoPiedra);
    }

    /// <summary>
    /// El apoyo de [id] (las que no son de grilla, muebles y caminos,
    /// siempre tienen).
    /// </summary>
    public double Of(long id)
    {
        return Stability.Get(id) ?? 1.0;
    }

    public bool Supported(long id)
    {
        return Of(id) > Eps;
    }

    /// <summary>El apoyo que tendría [p] si se pusiera ahora.</summary>
    public double Candidate(PieceRecord p)
    {
        var n = BuildSupportNode.Of(p, GroundAt);
        if (n is null)
        {
            return 1.0;
        }
        if (n.Grounded)
        {
            return 1.0;
        }
        double best = 0.0;
        foreach (long k in n.Points)
        {
            foreach (var a in _at[k] ?? new DartList<BuildSupportNode>())
            {
                double s = (Stability.Get(a.Id) ?? 0.0) - _loss(a, n, k);
                if (s > best)
                {
                    best = s;
                }
            }
        }
        return best;
    }

    /// <summary>
    /// Pone [p] y sube el apoyo solo donde mejora (incremental: lo que se
    /// agrega nunca baja el apoyo de nadie).
    /// </summary>
    public void Add(PieceRecord p)
    {
        if (_nodes.ContainsKey(p.Id))
        {
            return;
        }
        var n = BuildSupportNode.Of(p, GroundAt);
        if (n is null)
        {
            return;
        }
        double s = Candidate(p);
        _index(n);
        Stability[n.Id] = s;
        if (s > Eps)
        {
            _relax(DartList<BuildSupportNode>.Of(new BuildSupportNode[] { n }), Stability);
        }
    }

    /// <summary>
    /// Quita [id] y recalcula solo lo que se apoyaba en ella (§4: &lt; 2 ms
    /// por cambio en una obra de 2 000 piezas).
    /// </summary>
    public void Remove(long id)
    {
        var n = _nodes[id];
        if (n is null)
        {
            return;
        }
        var after = _afterRemoving(n);
        foreach (long k in n.Points)
        {
            _at[k].Remove(n);
            if (_at[k].IsEmpty)
            {
                _at.Remove(k);
            }
        }
        _nodes.Remove(id);
        Stability.RemoveOrNull(id);
        Stability.AddAll(after);
    }

    /// <summary>Las piezas que se quedarían sin apoyo si se quita [id].</summary>
    public DartList<long> OrphansWithout(long id)
    {
        var n = _nodes[id];
        if (n is null)
        {
            return new DartList<long>();
        }
        var o1_ = D.Build(new DartList<long>(), l2_ =>
        {
            foreach (var e in _afterRemoving(n).Entries)
            {
                if (D.R(e.Value) <= Eps && (Stability.Get(D.L(e.Key)) ?? 0.0) > Eps)
                {
                    l2_.Add(D.L(e.Key));
                }
            }
        });
        o1_.Sort();
        return o1_;
    }

    /// <summary>
    /// El apoyo nuevo de las piezas que dependían de [gone], sin tocar el
    /// estado. Las «sospechosas» son las que tomaban su apoyo justo de
    /// [gone] (o de otra sospechosa); se vuelven a llenar desde sus vecinas
    /// que no dependían de ella. Lo demás no cambia.
    /// </summary>
    public DartMap<long, double> _afterRemoving(BuildSupportNode gone)
    {
        var suspect = new DartMap<long, BuildSupportNode>();
        var queue = DartList<BuildSupportNode>.Of(new BuildSupportNode[] { gone });
        for (long head = 0; head < queue.Length; head++)
        {
            var a = queue[head];
            double sa = Stability.Get(a.Id) ?? 0.0;
            if (sa <= Eps)
            {
                continue;
            }
            foreach (long k in a.Points)
            {
                foreach (var b in _at[k] ?? new DartList<BuildSupportNode>())
                {
                    if ((b.Id == gone.Id) || b.Grounded || suspect.ContainsKey(b.Id))
                    {
                        continue;
                    }
                    double sb = Stability.Get(b.Id) ?? 0.0;
                    if (sb > Eps && System.Math.Abs((sa - _loss(a, b, k) - sb)) < 1e-9)
                    {
                        suspect[b.Id] = b;
                        queue.Add(b);
                    }
                }
            }
        }
        var @out = D.Build(new DartMap<long, double>(), l3_ =>
        {
            foreach (long id in suspect.Keys)
            {
                l3_[id] = 0.0;
            }
        });
        if (suspect.IsEmpty)
        {
            return @out;
        }
        // Lo que les llega de afuera (de piezas que no dependían de [gone]).
        DartList<BuildSupportNode> seeds = new DartList<BuildSupportNode>();
        foreach (var b in suspect.Values)
        {
            double best = 0.0;
            foreach (long k in b.Points)
            {
                foreach (var a in _at[k] ?? new DartList<BuildSupportNode>())
                {
                    if ((a.Id == gone.Id) || suspect.ContainsKey(a.Id))
                    {
                        continue;
                    }
                    double s = (Stability.Get(a.Id) ?? 0.0) - _loss(a, b, k);
                    if (s > best)
                    {
                        best = s;
                    }
                }
            }
            if (best > Eps)
            {
                @out[b.Id] = best;
                seeds.Add(b);
            }
        }
        _relax(seeds, @out, only: suspect);
        return @out;
    }

    /// <summary>
    /// Sube el apoyo desde [queue] mientras mejore (las pérdidas son
    /// positivas: termina). Con [only], solo dentro de esas piezas.
    /// </summary>
    public void _relax(DartList<BuildSupportNode> queue, DartMap<long, double> @out, DartMap<long, BuildSupportNode> only = null)
    {
        for (long head = 0; head < queue.Length; head++)
        {
            var a = queue[head];
            double sa = (@out.Get(a.Id) ?? Stability.Get(a.Id)) ?? 0.0;
            foreach (long k in a.Points)
            {
                foreach (var b in _at[k] ?? new DartList<BuildSupportNode>())
                {
                    if (b.Id == a.Id)
                    {
                        continue;
                    }
                    if ((only is not null) && (!only.ContainsKey(b.Id)))
                    {
                        continue;
                    }
                    double s = sa - _loss(a, b, k);
                    if (s > (@out.Get(b.Id) ?? 0.0) + 1e-9)
                    {
                        @out[b.Id] = s;
                        queue.Add(b);
                    }
                }
            }
        }
    }

    /// <summary>Lo que pierde el apoyo al pasar de [a] a [b] por el punto [k].</summary>
    public static double _loss(BuildSupportNode a, BuildSupportNode b, long k)
    {
        long y = BuildSupportNode.YOf(k);
        // a ofrece su tope en y: un piso (plano) o el tope de algo vertical.
        bool aTop = a.Flat ? y == a.Bottom : y == a.Top;
        bool up = (aTop && (!b.Flat) && (y == b.Bottom)) || ((!a.Flat) && (y == a.Top) && b.Flat && (y == b.Bottom)) || (a.Beam && b.Flat && (!b.Beam) && (y == b.Bottom)) || (b.Post && (y == b.Top));
        return up ? UpLoss : (double)1 / b.Reach;
    }
}

/// <summary>Una pieza de grilla vista por el apoyo.</summary>
public partial class BuildSupportNode
{
    public const double _c = 0.7;
    public readonly long Id;
    /// <summary>Pie y tope en medios niveles.</summary>
    public readonly long Bottom;
    /// <summary>Pie y tope en medios niveles.</summary>
    public readonly long Top;
    /// <summary>Piso, techo: sin tope propio (se pasa de costado).</summary>
    public readonly bool Flat;
    /// <summary>Voladizo de su material (§4).</summary>
    public readonly long Reach;
    public readonly DartList<long> Points;
    public readonly bool Grounded;
    /// <summary>Viga: plana, pero lo que se apoya encima sube sin perder (§4).</summary>
    public readonly bool Beam;
    /// <summary>Poste o pilar: se cuelga de su tope sin perder como de costado.</summary>
    public readonly bool Post;
    /// <summary>Bloque de relleno ([BuildSupport.isFill]).</summary>
    public readonly bool Fill;
    /// <summary>La celda de una pieza de celda recta (no diagonal), o null.</summary>
    public readonly long? Column;

    public BuildSupportNode(long id, long bottom, long top, bool flat, long reach, DartList<long> points, bool grounded, bool beam = false, bool fill = false, bool post = false, long? column = default)
    {
        this.Id = id;
        this.Bottom = bottom;
        this.Top = top;
        this.Flat = flat;
        this.Reach = reach;
        this.Points = points;
        this.Grounded = grounded;
        this.Beam = beam;
        this.Fill = fill;
        this.Post = post;
        this.Column = column;
    }

    public static long Key(long i, long j, long y)
    {
        return ((i + 4096) * 8192 + (j + 4096)) * 2048 + (y + 1024);
    }

    public static long YOf(long k)
    {
        return (D.Mod(k, 2048)) - 1024;
    }

    public static BuildSupportNode Of(PieceRecord p, System.Func<double, double, double> groundAt)
    {
        if (p.Free)
        {
            return null;
        }
        var d = Pieces.Of(p.Type);
        if ((d is null) || d.IsPath)
        {
            return null;
        }
        var slot = p.Slot;
        if (slot is null)
        {
            return null;
        }
        var parts = DartString.Split(slot, ":");
        var kind = parts[0];
        long i = DartInt.Parse(parts[1]);
        long j = DartInt.Parse(parts[2]);
        long lvl = p.Level;
        // La loma de pasto sube un nivel entero (su malla llega al tope de la
        // pared) y sostiene la tierra del domo encima. Los demás techos son
        // planos (se pasa de costado) y se dibujan sobre el tope de su nivel
        // (el faldón arranca en el tope de la pared de su celda): su pie va
        // un nivel arriba.
        bool loma = (d.Id == Pieces.Loma) || (d.Id == Pieces.LomaEsquina);
        bool roof = (!loma) && (d.Snap == Snap.Cell) && (d.Layer == CellLayer.Roof);
        long bottom = 2 * lvl + (roof ? 2L : 0L);
        // El hastial es una pared con un triángulo encima: su tope (el de la
        // pared) es el de un nivel.
        long rise = loma ? 2L : D.Clamp(D.Round(((d.ModelHeight / BaseRules.ModelLevel) * 2L)), 0L, 2L);
        bool flat = (rise == 0) || roof;
        long top = flat ? bottom : bottom + rise;
        DartList<(long, long)> corners = new DartList<(long, long)>();
        switch (kind)
        {
            case var c4_ when c4_ == "c" && (d.Layer == CellLayer.Diagonal):
                // De esquina a esquina: la que sube en x y z, o la otra.
                bool rising = System.Math.Cos(p.Yaw) * System.Math.Sin(p.Yaw) > 0L;
                corners.AddAll(rising ? DartList<(long, long)>.Of(new (long, long)[] { (i, j), (i + 1, j + 1) }) : DartList<(long, long)>.Of(new (long, long)[] { (i + 1, j), (i, j + 1) }));
                break;
            case "c":
                corners.AddAll(DartList<(long, long)>.Of(new (long, long)[] { (i, j), (i + 1, j), (i, j + 1), (i + 1, j + 1) }));
                break;
            case "e":
                long o = DartInt.Parse(parts[3]);
                corners.AddAll((o == 0) ? DartList<(long, long)>.Of(new (long, long)[] { (i, j), (i + 1, j) }) : DartList<(long, long)>.Of(new (long, long)[] { (i, j), (i, j + 1) }));
                break;
            case "v":
                corners.Add((i, j));
                break;
            default:
                return null;
        }
        var points = D.Build(new DartList<long>(), l5_ =>
        {
            foreach (var it6_ in corners)
            {
                long a = it6_.Item1;
                long b = it6_.Item2;
                l5_.Add(Key(a, b, bottom));
            }
            if (!flat)
            {
                foreach (var it7_ in corners)
                {
                    long a = it7_.Item1;
                    long b = it7_.Item2;
                    l5_.Add(Key(a, b, top));
                }
            }
        });
        // Toca el terreno en alguna esquina o en el centro.
        // Un poste o un cimiento, hasta donde baja de verdad.
        double reach = (!BuildSupport.Sinks(d)) ? BuildSupport.GroundGap : BuildSupport.GroundGap + ((p.Mask > 0 && PillarDepth.Applies(d.Id)) ? System.Math.Min(PillarDepth.DepthOf(p.Mask), 2L * BaseRules.WallHeight) : 2L * BaseRules.WallHeight);
        // El pie que se dibuja: el de un techo, un nivel arriba.
        double foot = p.H + (roof ? (double)(BaseRules.WallHeight) : (double)(0L));
        bool grounded = foot - groundAt(p.X, p.Z) < reach;
        foreach (var it8_ in corners)
        {
            long a = it8_.Item1;
            long b = it8_.Item2;
            if (grounded)
            {
                break;
            }
            grounded = foot - groundAt(a * _c, b * _c) < reach;
        }
        bool square = (kind == "c") && (d.Layer != CellLayer.Diagonal);
        return new BuildSupportNode(p.Id, bottom, top, flat, BuildSupport.Cantilever(d), points, grounded, beam: BuildSupport.Beam(d.Id), fill: BuildSupport.IsFill(d.Id), post: (kind == "v") && (!flat), column: square ? (long?)(Key(i, j, 0L)) : (long?)(null));
    }
}
