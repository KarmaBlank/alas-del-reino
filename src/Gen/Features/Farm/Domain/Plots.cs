// Traducido de features/farm/domain/plots.dart.
#nullable disable
namespace Worldloom.Features.Farm.Domain;


/// <summary>Números de la huerta (`granja.md` §3–§4).</summary>
public static partial class PlotRules
{
    /// <summary>Una celda regada queda mojada esto (s del mundo), como Ecos.</summary>
    public const double WetSec = 240.0;
    /// <summary>Seca crece a este ritmo; mojada, a 1 (`farming.md` §2.3 de Ecos).</summary>
    public const double DryRate = 0.35;
    /// <summary>Celdas aradas por base.</summary>
    public const long MaxPerBase = 96;
    /// <summary>Lado máximo del rectángulo de la azada (celdas).</summary>
    public const long RectMax = 6;
    /// <summary>Cargas de la regadera.</summary>
    public const long CanCharges = 10;
    /// <summary>Para llenar la regadera: agua a menos de esto (u).</summary>
    public const double RefillReach = 3.0;
    /// <summary>Alcance del rayo de la azada, la semilla y la regadera (u).</summary>
    public const double Reach = 6.0;
    /// <summary>Lluvia del clima que moja la huerta, y cada cuánto se mira (s).</summary>
    public const double RainMin = 0.3;
    /// <summary>Lluvia del clima que moja la huerta, y cada cuánto se mira (s).</summary>
    public const double RainEvery = 30.0;
    /// <summary>
    /// Centro (x, z) de la celda en el plano de la base.
    /// Lado aproximado de una tesela de hierba (2×2 cuadros del terreno
    /// más fino, ~1,2 u; `grass_v2.md`).
    /// </summary>
    public const double GrassTile = 1.2;
    /// <summary>
    /// La huerta no se ara en pendiente fuerte (§4.2): más de 15° de caída
    /// o una celda torcida (sus cuatro esquinas a más de 0,03 u de un
    /// plano, en una loma muy curva). Así el bancal y su borde, que siguen
    /// el suelo de esquina a esquina, no flotan.
    /// </summary>
    public const double MaxSlope = 0.2617993877991494;
    /// <summary>
    /// La huerta no se ara en pendiente fuerte (§4.2): más de 15° de caída
    /// o una celda torcida (sus cuatro esquinas a más de 0,03 u de un
    /// plano, en una loma muy curva). Así el bancal y su borde, que siguen
    /// el suelo de esquina a esquina, no flotan.
    /// </summary>
    public const double MaxTwist = 0.03;
    /// <summary>
    /// Alto que se pisa sobre una celda arada (§6.1): el bancal de tierra
    /// (`FarmMeshes.soilTop`, 0,04 u) y algo de los lomos; los pies no se
    /// hunden en la huerta. Las plantas no chocan.
    /// </summary>
    public const double BedTop = 0.05;
    /// <summary>
    /// La capa de tierra que se pone sobre arena o nieve (§4.2): una
    /// esfera del pico ancha y baja (radio, alto máximo en u) en el centro
    /// de la celda. Sube el suelo ≤ 0,12 u y lo de encima es tierra hasta
    /// ~0,4 u del centro.
    /// </summary>
    public const double SoilRadius = 0.6;
    /// <summary>
    /// La capa de tierra que se pone sobre arena o nieve (§4.2): una
    /// esfera del pico ancha y baja (radio, alto máximo en u) en el centro
    /// de la celda. Sube el suelo ≤ 0,12 u y lo de encima es tierra hasta
    /// ~0,4 u del centro.
    /// </summary>
    public const double SoilAmount = 0.12;

    /// <summary>La celda (i, j) de la grilla de la base que contiene (x, z).</summary>
    public static (long, long) CellOf(double x, double z)
    {
        return (D.Floor((x / BaseRules.Cell)), D.Floor((z / BaseRules.Cell)));
    }

    /// <summary>
    /// Si una tesela de hierba con centro (x, z) en la grilla de la base se
    /// esconde por las celdas aradas [keys] (`granja.md` §4.2): si el
    /// centro de alguna cae dentro de la tesela. Así una sola celda arada
    /// siempre aplasta la tesela donde está.
    /// </summary>
    public static bool CoversTile(IEnumerable<long> keys, double x, double z)
    {
        // Toda tesela que pise la celda más de 0,1 u: la celda (0,7 u desde
        // la escala de la obra) es más de media tesela y por el centro solo
        // asomaba pasto en los bordes.
        const double reach = 0.85;
        foreach (long k in keys)
        {
            var (i, j) = Unkey(k);
            var (cx, cz) = Center(i, j);
            if (System.Math.Abs((cx - x)) < reach && System.Math.Abs((cz - z)) < reach)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Si el punto (x, z) del marco de la base está a ≤ [reach] del
    /// cuadrado de alguna celda arada (§4.2: picar no deja el cantero
    /// colgando).
    /// </summary>
    public static bool Near(IEnumerable<long> keys, double x, double z, double reach)
    {
        const double h = 0.35;
        foreach (long k in keys)
        {
            var (i, j) = Unkey(k);
            var (cx, cz) = Center(i, j);
            double dx = System.Math.Max(System.Math.Abs((cx - x)) - h, 0.0);
            double dz = System.Math.Max(System.Math.Abs((cz - z)) - h, 0.0);
            if (dx * dx + dz * dz <= reach * reach)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Si la celda con sus esquinas a esas alturas (sur-oeste, sur-este,
    /// norte-oeste, norte-este; en u) es muy empinada.
    /// </summary>
    public static bool TooSteep(double sw, double se, double nw, double ne)
    {
        const double c = 0.7;
        double gx = ((se + ne) - (sw + nw)) / (2L * c);
        double gz = ((nw + ne) - (sw + se)) / (2L * c);
        double slope = System.Math.Atan(System.Math.Sqrt(gx * gx + gz * gz));
        double twist = System.Math.Abs(((sw + ne) - (se + nw))) / 4L;
        return slope > MaxSlope || twist > MaxTwist;
    }

    /// <summary>
    /// Por qué no se ara un suelo cuya capa de arriba es [top] (§4.2):
    /// arena, nieve y piedra piden tierra encima (sumada con el pico). null: se ara.
    /// </summary>
    public static string GroundProblem(DigMaterial top)
    {
        return ((string)(top switch
        {
            var c1_ when c1_ == DigMaterial.Sand => "Arena: pon tierra para arar",
            var c2_ when c2_ == DigMaterial.Snow => "Nieve: pon tierra para arar",
            var c3_ when (((c3_ == DigMaterial.Stone || c3_ == DigMaterial.Copper) || c3_ == DigMaterial.Iron) || c3_ == DigMaterial.Crystal) => "Piedra: pon tierra para arar",
            _ => null,
        }));
    }

    public static (double, double) Center(long i, long j)
    {
        return ((i + 0.5) * BaseRules.Cell, (j + 0.5) * BaseRules.Cell);
    }

    /// <summary>
    /// El rectángulo de la azada de [a] a [b], recortado a [rectMax] de
    /// lado desde [a] (la esquina donde empezó el arrastre).
    /// [max]: el lado máximo (la azada lo pide según su tier,
    /// `progresion_y_automatizacion.md` §2.1).
    /// </summary>
    public static DartList<(long, long)> Rect((long, long) a, (long, long) b, long max = 6)
    {
        long clampTo(long from, long to)
        {
            long d = to - from;
            if (System.Math.Abs(d) < max)
            {
                return to;
            }
            return from + D.Sign(d) * (max - 1);
        }
        long bi = clampTo(a.Item1, b.Item1);
        long bj = clampTo(a.Item2, b.Item2);
        long i0 = System.Math.Min(a.Item1, bi);
        long i1 = System.Math.Max(a.Item1, bi);
        long j0 = System.Math.Min(a.Item2, bj);
        long j1 = System.Math.Max(a.Item2, bj);
        return D.Build(new DartList<(long, long)>(), l5_ =>
        {
            for (long j = j0; j <= j1; j++)
            {
                for (long i = i0; i <= i1; i++)
                {
                    l5_.Add((i, j));
                }
            }
        });
    }

    /// <summary>El cuadro de 3 × 3 que moja una carga de la regadera.</summary>
    public static DartList<(long, long)> WaterSquare((long, long) c)
    {
        return D.Build(new DartList<(long, long)>(), l6_ =>
        {
            for (long dj = -1; dj <= 1; dj++)
            {
                for (long di = -1; di <= 1; di++)
                {
                    l6_.Add((c.Item1 + di, c.Item2 + dj));
                }
            }
        });
    }

    /// <summary>
    /// El cuadro de 5 × 5 que moja un balde lleno volcado (§4.4): un balde
    /// rinde casi tres cargas de regadera, pero se vacía de una vez.
    /// </summary>
    public static DartList<(long, long)> BucketSquare((long, long) c)
    {
        return D.Build(new DartList<(long, long)>(), l7_ =>
        {
            for (long dj = -2; dj <= 2; dj++)
            {
                for (long di = -2; di <= 2; di++)
                {
                    l7_.Add((c.Item1 + di, c.Item2 + dj));
                }
            }
        });
    }

    /// <summary>Clave entera estable de una celda (cabe en ±512 celdas: ±200 u).</summary>
    public static long Key(long i, long j)
    {
        return (i + 512) * 1024 + (j + 512);
    }

    public static (long, long) Unkey(long k)
    {
        return ((D.DivInt(k, 1024)) - 512, (D.Mod(k, 1024)) - 512);
    }

    /// <summary>
    /// Por qué la celda (i, j) de [base] no se puede arar por lo que hay
    /// construido (null: se puede). Lo del terreno (agua, pendiente) lo
    /// mira quien ara, como en la construcción.
    /// </summary>
    public static string Blocked(BuildState build, long @base, long i, long j)
    {
        var b = build.Bases[@base];
        if (b is null)
        {
            return "No hay base aquí";
        }
        var (x, z) = Center(i, j);
        // Sin zonas (`construccion_v3.md` §6): hasta donde llega su grilla.
        if (System.Math.Sqrt(x * x + z * z) > BaseRules.MaxSpan)
        {
            return $"Demasiado lejos de {b.Name}";
        }
        // Clave v2 (`construccion.md` §3): lleva el nivel; se ara bajo el
        // cielo, así que cuenta el suelo del nivel 0.
        // Un bloque del nivel 0 tapa la tierra igual (`construccion.md` §7.4).
        var floor = $"c:{i}:{j}:{CellLayer.Floor.Index}:0";
        var block = $"c:{i}:{j}:{CellLayer.Block.Index}:0";
        foreach (var p in build.PiecesOf(@base))
        {
            var d = p.Def;
            if (d.Snap == Snap.Cell)
            {
                if ((d.Layer == CellLayer.Floor) && (p.Slot == floor))
                {
                    return "Ahí hay un suelo";
                }
                if ((d.Layer == CellLayer.Block) && (p.Slot == block))
                {
                    return "Ahí hay un bloque";
                }
                continue;
            }
            if (d.Snap == Snap.Edge)
            {
                continue;
            }
            // El círculo de la pieza toca el cuadrado de la celda.
            const double h = 0.35;
            double dx = System.Math.Max(0.0, System.Math.Abs((p.X - x)) - h);
            double dz = System.Math.Max(0.0, System.Math.Abs((p.Z - z)) - h);
            if (System.Math.Sqrt(dx * dx + dz * dz) < d.Radius)
            {
                return $"Ahí hay {DartString.ToLowerCase(d.Name)}";
            }
        }
        return null;
    }
}

/// <summary>
/// Una celda arada (`granja.md` §4). El crecimiento sale de la hora de
/// sembrar y de los ratos mojados: nada avanza cuadro a cuadro.
/// </summary>
public partial class PlotState
{
    /// <summary>Id de la planta (null: arada y vacía).</summary>
    public string Plant;
    public double PlantedAt;
    /// <summary>Cuándo se aró (para que la tierra entre con fundido).</summary>
    public double TilledAt;
    /// <summary>
    /// Lo último que se sembró aquí (`granja.md` §9.2): queda al cosechar y
    /// Sembrar lo repone.
    /// </summary>
    public string Plan;
    /// <summary>Ratos mojados [desde, hasta), en orden y sin solaparse.</summary>
    public readonly DartList<(double, double)> Wet;

    public PlotState(string plant = null, double plantedAt = 0.0, double tilledAt = 0.0, DartList<(double, double)> wet = null, string plan = null)
    {
        this.Plant = plant;
        this.PlantedAt = plantedAt;
        this.TilledAt = tilledAt;
        this.Wet = wet ?? new DartList<(double, double)>();
        this.Plan = plan ?? plant;
    }

    public PlantDef Def
    {
        get => (Plant is null) ? (PlantDef)(null) : (PlantDef)(Plants.Of(Plant));
    }

    /// <summary>Segundos efectivos de crecimiento a la hora [now].</summary>
    public double _grown(double now)
    {
        double t = (now - PlantedAt) * PlotRules.DryRate;
        foreach (var it8_ in Wet)
        {
            double a = it8_.Item1;
            double b = it8_.Item2;
            double lo = System.Math.Max(a, PlantedAt);
            double hi = System.Math.Min(b, now);
            if (hi > lo)
            {
                t += (hi - lo) * (1L - PlotRules.DryRate);
            }
        }
        return System.Math.Max(0.0, t);
    }

    /// <summary>0..1 de crecida.</summary>
    public double Growth(double now)
    {
        var d = Def;
        if (d is null)
        {
            return 0.0;
        }
        return D.Clamp((double)(_grown(now) / d.GrowSec), 0.0, 1.0);
    }

    /// <summary>0 brote, 1 hojas, 2 botón, 3 madura (-1 vacía).</summary>
    public long Stage(double now)
    {
        if (Plant is null)
        {
            return -1;
        }
        double g = Growth(now);
        if (g >= 1L)
        {
            return 3;
        }
        return D.Clamp(D.Floor((g * 3L)), 0L, 2L);
    }

    public bool Ripe(double now)
    {
        return Stage(now) == 3;
    }

    public bool WetAt(double now)
    {
        return Wet.Any(((double, double) w) => now >= w.Item1 && now < w.Item2);
    }

    /// <summary>Moja desde [now] por [PlotRules.wetSec] (junta con el rato que corre).</summary>
    public void Water(double now)
    {
        double end = now + PlotRules.WetSec;
        if (Wet.IsNotEmpty && (((double, double))(object)Wet.Last).Item2 >= now)
        {
            (double, double) last = Wet.RemoveLast();
            Wet.Add((last.Item1, System.Math.Max(last.Item2, end)));
        }
        else
        {
            Wet.Add((now, end));
        }
        // Lo de antes de sembrar ya no sirve (pero se guarda el rato vivo).
        double from = (Plant is null) ? now : PlantedAt;
        Wet.RemoveWhere(((double, double) w) => w.Item2 < from);
    }

    public void Sow(string id, double now)
    {
        Plant = id;
        Plan = id;
        PlantedAt = now;
        // Lo mojado antes de sembrar sigue mojando lo que queda del rato.
        Wet.RemoveWhere(((double, double) w) => w.Item2 <= now);
    }

    public void Clear()
    {
        Plant = null;
    }

    /// <summary>Lo que da al cosechar (lo mismo que una maceta).</summary>
    public static DartMap<string, long> Harvest(PlantDef p, long roll)
    {
        return PotState.Harvest(p, roll);
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l9_ =>
        {
            if (Plant is not null)
            {
                l9_["p"] = Plant;
            }
            if (Plant is not null)
            {
                l9_["t"] = PlantedAt;
            }
            l9_["a"] = TilledAt;
            if ((Plan is not null) && (Plan != Plant))
            {
                l9_["pl"] = Plan;
            }
            if (Wet.IsNotEmpty)
            {
                l9_["r"] = D.Build(new DartList<DartList<double>>(), l10_ =>
                {
                    foreach ((double, double) w in Wet)
                    {
                        l10_.Add(DartList<double>.Of(new double[] { w.Item1, w.Item2 }));
                    }
                });
            }
        });
    }

    public static PlotState FromJson(object m)
    {
        if (!(D.IsMap(m)))
        {
            return new PlotState();
        }
        var p = (string)D.AsMap<object, object>(m)["p"];
        var plan = (string)D.AsMap<object, object>(m)["pl"];
        return new PlotState(plan: ((plan is not null) && (Plants.Of(plan) is not null)) ? (string)(plan) : (string)(null), plant: ((p is not null) && (Plants.Of(p) is not null)) ? (string)(p) : (string)(null), plantedAt: ((D.NumOrNull(D.AsMap<object, object>(m)["t"])) is { } t11_ ? t11_ : default(double?)) ?? 0.0, tilledAt: ((D.NumOrNull(D.AsMap<object, object>(m)["a"])) is { } t12_ ? t12_ : default(double?)) ?? 0.0, wet: D.Build(new DartList<(double, double)>(), l13_ =>
        {
            foreach (var w in (D.AsList<object>(D.AsMap<object, object>(m)["r"])) ?? new DartList<object>())
            {
                if ((D.IsList(w)) && (D.AsList<object>(w).Length == 2))
                {
                    l13_.Add(((D.Num(D.AsList<object>(w)[0])), (D.Num(D.AsList<object>(w)[1]))));
                }
            }
        }));
    }
}

/// <summary>
/// El borde bajo de tablas alrededor de la huerta (§4.7): rodea cada
/// grupo de celdas aradas que se tocan por un lado, con **una entrada**
/// de dos lados de celda (1,4 u; uno si no hay dos seguidos) en el lado
/// más cercano a la casa (el centro de la base). Sale de las celdas: no
/// se guarda y es igual en todas las PC.
/// </summary>
public static partial class BedBorder
{
    /// <summary>Alto de las tablas, y la cápsula que choca (radio y alto de su eje).</summary>
    public const double Height = 0.16;
    /// <summary>Alto de las tablas, y la cápsula que choca (radio y alto de su eje).</summary>
    public const double Radius = 0.045;
    /// <summary>Alto de las tablas, y la cápsula que choca (radio y alto de su eje).</summary>
    public const double AxisY = 0.07;
    public static readonly DartList<(long, long)> _dirs = DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 0L), (-1L, 0L), (0L, 1L), (0L, -1L) });

    /// <summary>
    /// Las cápsulas que chocan (`Obstacle`) de los lados con tabla de
    /// [cells]: cada una a lo largo de su lado, a [axisY] sobre el suelo.
    /// [frame] da el punto del suelo en el medio del lado, la dirección del
    /// lado (por unidad de la base: con la caída de la loma) y el arriba.
    /// </summary>
    public static float[] Solids(IEnumerable<long> cells, System.Func<(long Dx, long Dz, long I, long J), (Vector3 Along, Vector3 At, Vector3 Up)> frame)
    {
        DartList<double> @out = new DartList<double>();
        foreach ((long Dx, long Dz, long I, long J) e in Of(cells).Fence)
        {
            (Vector3 Along, Vector3 At, Vector3 Up) f = frame(e);
            // [along] puede venir con la caída de la loma (no unitario).
            new Obstacle(f.At + (f.Up * AxisY), f.Along.Normalized(), Radius, halfLength: (BaseRules.Cell / 2L) * f.Along.Length).WriteTo(@out);
        }
        return DartTyped.Float32ListFromList(@out);
    }

    /// <summary>El punto medio (x, z) del lado [e] en la base.</summary>
    public static (double, double) Mid((long Dx, long Dz, long I, long J) e)
    {
        var (cx, cz) = PlotRules.Center(e.I, e.J);
        return (cx + ((e.Dx * BaseRules.Cell) / 2L), cz + ((e.Dz * BaseRules.Cell) / 2L));
    }

    /// <summary>
    /// Los lados con tabla y los de la entrada de las celdas [cells]
    /// (claves `PlotRules.key`), con la casa en ([homeX], [homeZ]).
    /// </summary>
    public static (DartList<(long Dx, long Dz, long I, long J)> Door, DartList<(long Dx, long Dz, long I, long J)> Fence) Of(IEnumerable<long> cells, double homeX = 0.0, double homeZ = 0.0)
    {
        var set = D.Build(new DartSet<(long, long)>(), l14_ =>
        {
            foreach (long k in cells)
            {
                l14_.Add(PlotRules.Unkey(k));
            }
        });
        var seen = new DartSet<(long, long)>();
        DartList<(long Dx, long Dz, long I, long J)> fence = new DartList<(long Dx, long Dz, long I, long J)>();
        DartList<(long Dx, long Dz, long I, long J)> door = new DartList<(long Dx, long Dz, long I, long J)>();
        var sorted = set.ToList();
        sorted.Sort(((long, long) a, (long, long) b) => (a.Item1 != b.Item1) ? a.Item1 - b.Item1 : a.Item2 - b.Item2);
        foreach ((long, long) start in sorted)
        {
            if (!seen.Add(start))
            {
                continue;
            }
            // Un grupo: las celdas que se tocan por un lado.
            var group = DartList<(long, long)>.Of(new (long, long)[] { start });
            for (long q = 0; q < group.Length; q++)
            {
                var (i, j) = group[q];
                foreach (var it15_ in _dirs)
                {
                    long dx = it15_.Item1;
                    long dz = it15_.Item2;
                    (long, long) n = (i + dx, j + dz);
                    if (set.Contains(n) && seen.Add(n))
                    {
                        group.Add(n);
                    }
                }
            }
            var outer = D.Build(new DartList<(long Dx, long Dz, long I, long J)>(), l16_ =>
            {
                foreach (var it17_ in group)
                {
                    long i = it17_.Item1;
                    long j = it17_.Item2;
                    foreach (var it18_ in _dirs)
                    {
                        long dx = it18_.Item1;
                        long dz = it18_.Item2;
                        if (!set.Contains((i + dx, j + dz)))
                        {
                            l16_.Add((Dx: dx, Dz: dz, I: i, J: j));
                        }
                    }
                }
            });
            double far(double x, double z)
            {
                return (x - homeX) * (x - homeX) + (z - homeZ) * (z - homeZ);
            }
            long rank((long Dx, long Dz, long I, long J) e)
            {
                return PlotRules.Key(e.I, e.J) * 4 + _dirs.IndexOf((e.Dx, e.Dz));
            }
            // La entrada: dos lados seguidos del mismo costado (1,4 u: pasa una
            // montura grande), el par más cercano a la casa; si no hay pares, el
            // lado más cercano.
            var outerSet = outer.ToSet();
            var pairs = D.Build(new DartList<((long Dx, long Dz, long I, long J), (long Dx, long Dz, long I, long J))>(), l19_ =>
            {
                foreach ((long Dx, long Dz, long I, long J) e in outer)
                {
                    if ((e.Dx != 0) && outerSet.Contains((Dx: e.Dx, Dz: e.Dz, I: e.I, J: e.J + 1)))
                    {
                        l19_.Add((e, (Dx: e.Dx, Dz: e.Dz, I: e.I, J: e.J + 1)));
                    }
                    else
                    {
                        if ((e.Dz != 0) && outerSet.Contains((Dx: e.Dx, Dz: e.Dz, I: e.I + 1, J: e.J)))
                        {
                            l19_.Add((e, (Dx: e.Dx, Dz: e.Dz, I: e.I + 1, J: e.J)));
                        }
                    }
                }
            });
            double pairFar(((long Dx, long Dz, long I, long J), (long Dx, long Dz, long I, long J)) p)
            {
                var (x0, z0) = Mid(p.Item1);
                var (x1, z1) = Mid(p.Item2);
                return far((x0 + x1) / 2L, (z0 + z1) / 2L);
            }
            DartSet<(long Dx, long Dz, long I, long J)> open = default;
            if (pairs.IsNotEmpty)
            {
                pairs.Sort((((long Dx, long Dz, long I, long J), (long Dx, long Dz, long I, long J)) a, ((long Dx, long Dz, long I, long J), (long Dx, long Dz, long I, long J)) b) =>
                {
                    long d = D.Compare(pairFar(a), pairFar(b));
                    return (d != 0) ? d : rank(a.Item1) - rank(b.Item1);
                });
                open = DartSet<(long Dx, long Dz, long I, long J)>.Of(new (long Dx, long Dz, long I, long J)[] { ((((long Dx, long Dz, long I, long J), (long Dx, long Dz, long I, long J)))(object)pairs.First).Item1, ((((long Dx, long Dz, long I, long J), (long Dx, long Dz, long I, long J)))(object)pairs.First).Item2 });
            }
            else
            {
                double one((long Dx, long Dz, long I, long J) e)
                {
                    var (x, z) = Mid(e);
                    return far(x, z);
                }
                outer.Sort(((long Dx, long Dz, long I, long J) a, (long Dx, long Dz, long I, long J) b) =>
                {
                    long d = D.Compare(one(a), one(b));
                    return (d != 0) ? d : rank(a) - rank(b);
                });
                open = DartSet<(long Dx, long Dz, long I, long J)>.Of(new (long Dx, long Dz, long I, long J)[] { (((long Dx, long Dz, long I, long J))(object)outer.First) });
            }
            foreach ((long Dx, long Dz, long I, long J) e in outer)
            {
                (open.Contains(e) ? door : fence).Add(e);
            }
        }
        return (Door: door, Fence: fence);
    }
}
