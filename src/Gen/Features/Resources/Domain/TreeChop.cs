// Traducido de features/resources/domain/tree_chop.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>Números de cortar alrededor (`golpes_reales.md` §2).</summary>
public static partial class ChopAround
{
    /// <summary>Sectores alrededor del tronco con su madera quitada.</summary>
    public const long Sectors = 16;
    public const double Step = 0.39269908169872414;
    /// <summary>
    /// Grietas abiertas a la vez en un árbol. Con [ChopTuning.newNotchGap]
    /// entre ellas, en lo que alcanza el hacha (0,05–0,5 u) caben 4.
    /// </summary>
    public const long MaxCuts = 4;
    /// <summary>
    /// Un golpe a menos de esto de otro de la misma grieta cae en la misma
    /// mordida (solo la ahonda): lo que no se distingue a la vista.
    /// </summary>
    public const double SameAngle = 0.06981317007977318;
    /// <summary>
    /// Un golpe a menos de esto de otro de la misma grieta cae en la misma
    /// mordida (solo la ahonda): lo que no se distingue a la vista.
    /// </summary>
    public const double SameHeight = 0.015;

    /// <summary>
    /// Cuánto quita un golpe a [d] rad de donde entró el filo: todo en su
    /// sector y algo en los vecinos, hasta nada a 56°.
    /// </summary>
    public static double Spread(double d)
    {
        double a = System.Math.Abs(Wrap(d));
        const double flat = 0.19634954084936207;
        const double end = 0.9817477042468103;
        if (a <= flat + 1e-9)
        {
            return 1.0;
        }
        if (a >= end)
        {
            return 0.0;
        }
        return 0.5 * (1L + System.Math.Cos(((a - flat) / (end - flat)) * System.Math.PI));
    }

    /// <summary>
    /// La hondura (0..1) con [share] del trabajo hecho ahí. Cada golpe saca
    /// la misma madera y la V se ensancha al entrar (su volumen crece con
    /// la hondura a la 2,5): los primeros entran más que los últimos.
    /// </summary>
    public static double DepthOf(double share)
    {
        return (share <= 0L) ? 0.0 : System.Math.Min(1.0, D.Pow(share, 0.4));
    }

    public static double Wrap(double a)
    {
        double o = D.Mod(a, (2L * System.Math.PI));
        return (o > System.Math.PI) ? o - 2L * System.Math.PI : o;
    }
}

/// <summary>Una grieta: los golpes a menos de [ChopTuning.newNotchGap] del primero.</summary>
public partial class ChopCut
{
    /// <summary>La del primer golpe: por ahí se parte el árbol.</summary>
    public readonly double? Height;
    public readonly DartList<(double Angle, double Damage, double? Height)> Hits = new DartList<(double Angle, double Damage, double? Height)>();
    /// <summary>Lo que se le quitó a cada sector (en golpes de piedra).</summary>
    public readonly DartList<double> Load = DartList<double>.Filled(ChopAround.Sectors, 0.0);
    /// <summary>
    /// Madera quitada en total: cada golpe quita la suya entre por donde
    /// entre, así que dar la vuelta cuesta lo mismo que pegar de un lado.
    /// </summary>
    public double Damage = 0.0;

    public ChopCut(double? height)
    {
        this.Height = height;
    }

    public void Add((double Angle, double Damage, double? Height) h)
    {
        Hits.Add(h);
        Damage += h.Damage;
        for (long i = 0; i < Load.Length; i++)
        {
            Load[i] += h.Damage * ChopAround.Spread(i * ChopAround.Step - h.Angle);
        }
    }

    /// <summary>
    /// La madera que queda (0..1) de la que sostiene a un árbol que pide
    /// [needed]: en 0 cae.
    /// </summary>
    public double Left(long needed)
    {
        return D.Clamp((double)(1L - (Damage / needed)), 0.0, 1.0);
    }

    /// <summary>Hondura (0..1) hacia [angle], entre los dos sectores más cercanos.</summary>
    public double DepthAt(double angle, long needed)
    {
        double s = (D.Mod(angle, (2L * System.Math.PI))) / ChopAround.Step;
        long i = D.Floor(s);
        double f = s - i;
        double a = Load[D.Mod(i, Load.Length)];
        double b = Load[D.Mod((i + 1), Load.Length)];
        return ChopAround.DepthOf((a + (b - a) * f) / needed);
    }

    /// <summary>
    /// El lado más cortado: la suma de los golpes con su daño; si se
    /// anulan (cortado parejo alrededor), el del último.
    /// </summary>
    public double Side
    {
        get
        {
            if (Hits.IsEmpty)
            {
                return 0.0;
            }
            double x = 0.0;
            double y = 0.0;
            foreach ((double Angle, double Damage, double? Height) h in Hits)
            {
                x += System.Math.Cos(h.Angle) * h.Damage;
                y += System.Math.Sin(h.Angle) * h.Damage;
            }
            if (x * x + y * y < 0.0025 * Damage * Damage)
            {
                return (((double Angle, double Damage, double? Height))(object)Hits.Last).Angle;
            }
            return System.Math.Atan2(y, x);
        }
    }
}

/// <summary>
/// Los golpes de un árbol en pie: varias grietas, cada una con su madera
/// quitada alrededor. Todo sale de la lista de golpes, en orden: la misma
/// en todas las PCs y en lo guardado.
///
/// [damage], [sides] y [height] son los de la grieta del último golpe (lo
/// que cuentan el aviso y los sonidos).
/// </summary>
public partial class TreeHits : HitState
{
    public readonly DartList<ChopCut> Cuts = new DartList<ChopCut>();
    /// <summary>Todos los golpes, en el orden en que llegaron.</summary>
    public readonly DartList<(double Angle, double Damage, double? Height)> Hits = new DartList<(double Angle, double Damage, double? Height)>();
    public ChopCut _active;

    public TreeHits()
    {
    }

    /// <summary>La grieta del último golpe.</summary>
    public ChopCut Active
    {
        get => _active;
    }

    public override double Side
    {
        get => (_active is { } t1_ ? ((double?)t1_.Side) : default(double?)) ?? 0.0;
    }

    /// <summary>
    /// La grieta donde cae un golpe a [height]: la más cercana a menos de
    /// [ChopTuning.newNotchGap], o null si abre otra. Sin altura (pedido
    /// viejo), la del último golpe. Con todas las grietas abiertas, la más
    /// cercana.
    /// </summary>
    public ChopCut CutFor(double? height)
    {
        if (height is null)
        {
            return _active;
        }
        ChopCut best = default;
        double bestD = DartDouble.Infinity;
        foreach (var c in Cuts)
        {
            double d = (c.Height is null) ? 0.0 : System.Math.Abs((c.Height.Value - height.Value));
            if (d < bestD)
            {
                bestD = d;
                best = c;
            }
        }
        return (bestD <= ChopTuning.NewNotchGap || Cuts.Length >= ChopAround.MaxCuts) ? (ChopCut)(best) : (ChopCut)(null);
    }

    /// <summary>
    /// Un golpe. Nada de lo cortado se borra por pegar a otra altura; solo
    /// se cierra todo si nadie golpeó en [ChopTuning.notchHeal].
    /// </summary>
    public override void Hit(double angle, double amount, double now, bool heals = true, double? height = default)
    {
        if (heals && Healed(now))
        {
            Cuts.Clear();
            Hits.Clear();
            _active = null;
        }
        _add((Angle: angle, Damage: amount, Height: height));
        LastHit = now;
    }

    public void _add((double Angle, double Damage, double? Height) h)
    {
        var c = CutFor(h.Height);
        if (c is null)
        {
            Cuts.Add(c = new ChopCut(h.Height));
        }
        c.Add(h);
        Hits.Add(h);
        _active = c;
        Damage = c.Damage;
        Height = c.Height;
        var o2_ = Sides;
        o2_.Clear();
        o2_.AddAll(D.Build(new DartList<double>(), l3_ =>
        {
            foreach ((double Angle, double Damage, double? Height) x in c.Hits)
            {
                l3_.Add(x.Angle);
            }
        }));
    }

    /// <summary>
    /// Las mordidas de todas las grietas de un árbol que pide [needed]
    /// golpes; las que no tienen altura van a [defaultHeight]. La última es
    /// la del último golpe.
    /// </summary>
    public DartList<(double Angle, double Depth, double Height)> Bites(long needed, double defaultHeight)
    {
        DartList<(double Angle, double Depth, double Height)> @out = new DartList<(double Angle, double Depth, double Height)>();
        foreach (var c in D.Build(new DartList<ChopCut>(), l4_ =>
        {
            l4_.AddAll(Cuts.Where((ChopCut c2) => c2 != _active));
            if (_active is { } t5_) l4_.Add(t5_);
        }))
        {
            DartList<(double Angle, double Damage, double? Height)> at = new DartList<(double Angle, double Damage, double? Height)>();
            foreach ((double Angle, double Damage, double? Height) h in c.Hits)
            {
                long same = at.IndexWhere(((double Angle, double Damage, double? Height) o) => System.Math.Abs(ChopAround.Wrap(o.Angle - h.Angle)) <= ChopAround.SameAngle && System.Math.Abs(((o.Height ?? defaultHeight) - (h.Height ?? defaultHeight))) <= ChopAround.SameHeight);
                // El último golpe queda al final.
                at.Add((same < 0) ? h : at.RemoveAt(same));
            }
            foreach ((double Angle, double Damage, double? Height) h in at)
            {
                @out.Add((Angle: h.Angle, Depth: c.DepthAt(h.Angle, needed), Height: (h.Height ?? c.Height) ?? defaultHeight));
            }
        }
        return @out;
    }

    public TreeHits Copy()
    {
        var o = new TreeHits();
        o.LastHit = LastHit;
        Hits.ForEach(o._add);
        return o;
    }

    /// <summary>
    /// `d`, `l` e `y` son los de siempre (la grieta del último golpe), para
    /// que una versión vieja la siga leyendo; `g`, la lista entera.
    /// </summary>
    public override DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l6_ =>
        {
            l6_.AddAll(base.ToJson());
            l6_["g"] = D.Build(new DartList<DartList<double>>(), l7_ =>
            {
                foreach ((double Angle, double Damage, double? Height) h in Hits)
                {
                    l7_.Add(D.Build(new DartList<double>(), l8_ =>
                    {
                        l8_.Add(h.Angle);
                        l8_.Add(h.Damage);
                        if (h.Height is { } t9_) l8_.Add(t9_);
                    }));
                }
            });
        });
    }

    public static TreeHits FromJson(DartMap<string, object> m)
    {
        var o = new TreeHits();
        var list = m["g"];
        if (D.IsList(list))
        {
            foreach (var v in D.AsList<object>(list))
            {
                if ((!(D.IsList(v))) || D.AsList<object>(v).Length < 2)
                {
                    continue;
                }
                var n = D.Build(new DartList<double>(), l10_ =>
                {
                    foreach (var x in D.AsList<object>(v))
                    {
                        if (D.IsNum(x))
                        {
                            l10_.Add(D.Num(x));
                        }
                    }
                });
                if (n.Length < 2)
                {
                    continue;
                }
                o._add((Angle: n[0], Damage: n[1], Height: (n.Length > 2) ? (double?)(n[2]) : (double?)(null)));
            }
        }
        else
        {
            // Guardado antes de cortar alrededor: una grieta con su daño total,
            // repartido entre los lados que quedaron anotados.
            var old = HitState.FromJson(m);
            DartList<double> sides = old.Sides.IsEmpty ? DartList<double>.Of(new double[] { 0.0 }) : old.Sides;
            if (old.Damage > 0L)
            {
                foreach (double a in sides)
                {
                    o._add((Angle: a, Damage: old.Damage / sides.Length, Height: old.Height));
                }
                // La suma repartida puede quedar un pelo corta.
                o.Damage = o._active.Damage = old.Damage;
            }
        }
        o.LastHit = ((D.NumOrNull(m["t"])) is { } t11_ ? t11_ : default(double?)) ?? 0.0;
        return o;
    }
}
