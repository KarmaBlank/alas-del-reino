// Traducido de features/mount/data/bird_mesh.dart.
#nullable disable
namespace Worldloom.Features.Mount.Data;


/// <summary>
/// Una parte del ave que se mueve sola (gira en su pivote): su malla
/// normal y, si la paleta brilla, la de las plumas encendidas.
/// </summary>
public partial class BirdPart
{
    /// <summary>Dónde va el pivote, en el cuerpo del ave (escala 1).</summary>
    public readonly Vector3 Pivot;
    /// <summary>Giro en reposo respecto de su padre (tramos de las cintas).</summary>
    public readonly Quaternion Rest;
    public readonly MeshArrays Main = new MeshArrays();
    public readonly MeshArrays Glow = new MeshArrays();

    public BirdPart(Vector3 pivot, Quaternion rest = null)
    {
        this.Pivot = pivot;
        this.Rest = rest ?? Quaternion.Identity();
    }
}

/// <summary>
/// Las mallas del ave, armadas desde su genoma (`mount.md` §13.2), a
/// escala 1 (el modelo escala todo por [BirdGenome.size]).
///
/// Convención: +Z adelante, +Y arriba, +X derecha. Lados: índice 0
/// izquierda, 1 derecha.
/// </summary>
public partial class BirdMesh
{
    public const long RibbonSegments = 4;
    public readonly BirdGenome Genome;
    public BirdPart Body;
    public BirdPart Neck;
    public BirdPart Head;
    public BirdPart Tail;
    public readonly DartList<BirdPart> Arms = new DartList<BirdPart>();
    public readonly DartList<BirdPart> Hands = new DartList<BirdPart>();
    public readonly DartList<BirdPart> Legs = new DartList<BirdPart>();
    /// <summary>
    /// Cintas o llamas de la cola (§14.3): cada una es una cadena de
    /// [ribbonSegments] tramos; el primero cuelga de la cola y cada uno del
    /// anterior.
    /// </summary>
    public readonly DartList<DartList<BirdPart>> Ribbons = new DartList<DartList<BirdPart>>();
    /// <summary>Dónde termina el cuello (pivote de la cabeza, relativo al cuello).</summary>
    public Vector3 HeadPivot;

    public BirdMesh(BirdGenome genome)
    {
        this.Genome = genome;
        _build();
    }

    /// <summary>Todas las partes (para contar triángulos).</summary>
    public DartList<BirdPart> AllParts
    {
        get => D.Build(new DartList<BirdPart>(), l1_ =>
        {
            l1_.Add(Body);
            l1_.Add(Neck);
            l1_.Add(Head);
            l1_.Add(Tail);
            l1_.AddAll(Arms);
            l1_.AddAll(Hands);
            l1_.AddAll(Legs);
            foreach (var r in Ribbons)
            {
                l1_.AddAll(r);
            }
        });
    }

    public BirdLineage _lineage
    {
        get => Genome.Lineage;
    }

    /// <summary>Largo del brazo y de la mano del ala (escala 1).</summary>
    public double ArmLength
    {
        get => 0.7 * Genome.WingLength;
    }

    public double HandLength
    {
        get => 0.45 * Genome.WingLength;
    }

    public Vector3 _t(Vector3 c)
    {
        return Genome.Tint(c);
    }

    public BirdPalette _pal
    {
        get => Genome.Palette;
    }

    public void _build()
    {
        double p = Genome.Plumpness;
        Body = new BirdPart(new Vector3(default(Vector3.CtorZero)));
        _ellipsoid(Body.Main, new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.36 * p, 0.33 * p, 0.56), (Vector3 n) => _mix(_t(_pal.Back), _t(_pal.Belly), D.Clamp((double)(0.5 - n.Y * 0.8 + System.Math.Max((double)0L, n.Z) * 0.4), 0.0, 1.0)));
        // Plumas del lomo en escamas, hacia atrás (como la referencia).
        for (long row = 0; row < 4; row++)
        {
            double z = 0.34 - row * 0.17;
            long count = 5 - ((row == 3) ? 1L : 0L);
            for (long k = 0; k < count; k++)
            {
                double x = (k - ((double)(count - 1) / 2)) * 0.1 + (D.IsOdd(row) ? (double)(0.05) : (double)(0L));
                double y = 0.33 * p * System.Math.Sqrt(System.Math.Max(0.05, 1L - _sq(x / (0.36 * p)) - _sq(z / 0.56))) + 0.01;
                _feather(Body.Main, @base: Vector3.Create(x, y, z), dir: Vector3.Create(x * 0.6, -0.35, -1.0), up: Vector3.Create(x, 1.0, 0.0), length: 0.26, width: 0.12, root: _mix(_t(_pal.Coverts), _t(_pal.Back), 0.4), tip: _t(_pal.Back) * 0.85);
            }
        }
        // Cuello con collar de plumas.
        Neck = new BirdPart(Vector3.Create(0.0, 0.15, 0.4));
        if (_lineage == BirdLineage.Hamsa)
        {
            _swanNeck();
        }
        else
        {
            _straightNeck();
        }
        Head = new BirdPart(new Vector3(default(Vector3.CtorZero)));
        _buildHead(Head);
        // Alas.
        foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            var arm = new BirdPart(Vector3.Create(side * 0.27, 0.14, 0.12));
            var hand = new BirdPart(Vector3.Create(side * ArmLength, 0.0, 0.0));
            _buildArm(arm.Main, side);
            _buildHand(hand, side);
            Arms.Add(arm);
            Hands.Add(hand);
        }
        Tail = new BirdPart(Vector3.Create(0.0, 0.06, -0.5));
        _buildTail(Tail);
        foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            var leg = new BirdPart(Vector3.Create(side * 0.15, -0.22, 0.04));
            _buildLeg(leg.Main);
            Legs.Add(leg);
        }
    }

    /// <summary>Cuello de cisne en S (hamsa): una curva de tramos que se afinan.</summary>
    public void _swanNeck()
    {
        double k = 0.5 * Genome.NeckLength;
        var p0 = new Vector3(default(Vector3.CtorZero));
        var p1 = Vector3.Create(0.0, 0.32, 0.26) * k;
        var p2 = Vector3.Create(0.0, 0.62, -0.2) * k;
        var p3 = Vector3.Create(0.0, 0.78, 0.14) * k;
        Vector3 at(double t)
        {
            double u = 1L - t;
            return (p0 * (u * u * u)) + (p1 * (3L * u * u * t)) + (p2 * (3L * u * t * t)) + (p3 * (t * t * t));
        }
        // Un tubo continuo (anillos compartidos): con tramos sueltos quedaban
        // escalones en la nuca. La curva va en el plano YZ, así que X siempre
        // es perpendicular.
        const long steps = 10;
        const long sides = 8;
        var x = Vector3.Create(1.0, 0.0, 0.0);
        DartList<Vector3> ring(double t)
        {
            var c = at(t);
            var tangent = (at(System.Math.Min(1.0, t + 0.01)) - at(System.Math.Max(0.0, t - 0.01)));
            tangent.Normalize();
            var v = x.Cross(tangent);
            v.Normalize();
            double r = 0.16 - 0.07 * t;
            return D.Build(new DartList<Vector3>(), l2_ =>
            {
                for (long k2 = 0; k2 < sides; k2++)
                {
                    l2_.Add(c + (x * (System.Math.Cos(((double)k2 / sides) * 2L * System.Math.PI) * r)) + (v * (System.Math.Sin(((double)k2 / sides) * 2L * System.Math.PI) * r)));
                }
            });
        }
        var prev = ring(0.0);
        for (long s = 1; s <= steps; s++)
        {
            double t0 = (double)(s - 1) / steps;
            double t1 = (double)s / steps;
            var next = ring(t1);
            var c0 = _mix(_t(_pal.Back), _t(_pal.Head), t0);
            var c1 = _mix(_t(_pal.Back), _t(_pal.Head), t1);
            var mid = at((t0 + t1) / 2L);
            for (long k2 = 0; k2 < sides; k2++)
            {
                long k22 = D.Mod((k2 + 1), sides);
                var @out = ((prev[k2] + prev[k22] + next[k2] + next[k22]) * 0.25) - mid;
                _triFacing(Neck.Main, prev[k2], prev[k22], next[k22], c0, @out, cb: c0, cc: c1);
                _triFacing(Neck.Main, prev[k2], next[k22], next[k2], c0, @out, cb: c1, cc: c1);
            }
            prev = next;
        }
        HeadPivot = p3;
    }

    public void _straightNeck()
    {
        var neckDir = Vector3.Create(0.0, 0.62, 0.78).Normalized();
        double neckLen = 0.3 * Genome.NeckLength;
        double slim = (_lineage == BirdLineage.Phoenix) ? 0.8 : 1.0;
        _frustum(Neck.Main, new Vector3(default(Vector3.CtorZero)), neckDir * neckLen, 0.17 * slim, 0.12 * slim, _t(_pal.Head) * 0.9, _t(_pal.Head));
        // Collar: en el fénix y la garuda, con las puntas de oro.
        Vector3 collarTip = (_lineage == BirdLineage.Adarna) ? _mix(_t(_pal.Head), _t(_pal.Back), 0.6) : _mix(_t(_pal.Head), _t(_pal.Gold), 0.55);
        for (long k = 0; k < 10; k++)
        {
            double a = ((double)k / 10) * 2L * System.Math.PI;
            var @out = Vector3.Create(System.Math.Sin(a), System.Math.Cos(a) * 0.8 + 0.2, 0.0);
            _feather(Neck.Main, @base: (neckDir * (neckLen * 0.45)) + (@out * (0.13 * slim)), dir: Vector3.Create(@out.X * 0.5, @out.Y * 0.3 - 0.2, -1.0), up: @out, length: 0.24, width: 0.11, root: _t(_pal.Head), tip: collarTip);
        }
        HeadPivot = neckDir * neckLen;
    }

    public void _buildHead(BirdPart part)
    {
        var m = part.Main;
        _ellipsoid(m, Vector3.Create(0.0, 0.03, 0.04), Vector3.Create(0.13, 0.13, 0.18), (Vector3 n) => _mix(_t(_pal.Head), _t(_pal.Belly), D.Clamp((double)((-n.Y) * 0.6), 0.0, 0.5)));
        // Pico ganchudo: anillos que avanzan y se curvan hacia abajo.
        var beak = _t(_pal.Beak);
        const long steps = 6;
        double hook = Genome.BeakHook;
        // Largo y alto del pico según el linaje: ganchudo de rapaz, corto de
        // ave cantora, o largo y chato de cisne.
        var (beakLen, beakH, beakW) = (((double, double, double))(_lineage switch
        {
            var c3_ when c3_ == BirdLineage.Garuda => (0.2, 1.0, 1.0),
            var c4_ when c4_ == BirdLineage.Phoenix => (0.14, 0.9, 0.85),
            var c5_ when c5_ == BirdLineage.Adarna => (0.12, 0.85, 0.8),
            var c6_ when c6_ == BirdLineage.Hamsa => (0.2, 0.55, 1.05),
        }));
        Vector3 center(double t)
        {
            return Vector3.Create(0.0, 0.0 - 0.13 * t * t * hook, 0.17 + beakLen * t);
        }
        DartList<Vector3> ring(double t)
        {
            var c = center(t);
            double w = beakW * 0.065 * D.Pow(1L - t, 0.8) + 0.004;
            double h = beakH * 0.06 * D.Pow(1L - t, 0.8) + 0.004;
            return D.Build(new DartList<Vector3>(), l7_ =>
            {
                for (long k = 0; k < 6; k++)
                {
                    l7_.Add(c + Vector3.Create(System.Math.Cos(((double)k / 6) * 2L * System.Math.PI) * w, System.Math.Sin(((double)k / 6) * 2L * System.Math.PI) * h, 0.0));
                }
            });
        }
        var prev = ring(0.0);
        for (long s = 1; s <= steps; s++)
        {
            var next = ring((double)s / steps);
            var col = _mix(beak, beak * 0.55, (double)s / steps);
            var axis = (center((s - 0.5) / steps));
            for (long k = 0; k < 6; k++)
            {
                long k2 = D.Mod((k + 1), 6);
                var @out = ((prev[k] + prev[k2] + next[k] + next[k2]) * 0.25) - axis;
                _triFacing(m, prev[k], prev[k2], next[k2], col, @out);
                _triFacing(m, prev[k], next[k2], next[k], col, @out);
            }
            prev = next;
        }
        // Punta cerrada.
        var end = center(1.0) + Vector3.Create(0.0, -0.012, 0.01);
        for (long k = 0; k < 6; k++)
        {
            _triFacing(m, prev[k], prev[D.Mod((k + 1), 6)], end, beak * 0.5, prev[k] - center(1.0) + Vector3.Create(0.0, 0.0, 0.01));
        }
        // Cisne: perilla en la base del pico.
        if (_lineage == BirdLineage.Hamsa)
        {
            _octa(m, Vector3.Create(0.0, 0.045, 0.2), 0.035, _t(_pal.Gold));
        }
        // Ojos; la garuda con cejas marcadas (mirada de rapaz), las demás
        // con un anillo de color alrededor (mirada amable).
        foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            var eye = Vector3.Create(side * 0.112, 0.055, 0.1);
            _octa(m, eye, 0.03, _t(_pal.Eye));
            if (_lineage != BirdLineage.Garuda)
            {
                // Más adentro que el ojo: asoma alrededor sin taparlo.
                _octa(m, eye - Vector3.Create(side * 0.012, 0.0, 0.0), 0.037, _t(_pal.Gold));
                continue;
            }
            var brow = _t(_pal.Head) * 0.55;
            var a = eye + Vector3.Create(side * 0.02, 0.045, -0.06);
            var b = eye + Vector3.Create(side * 0.025, 0.035, 0.05);
            var c = eye + Vector3.Create(side * (-0.04), 0.07, 0.0);
            _triFacing(m, a, b, c, brow, Vector3.Create(side * 0.6, 1.0, 0.0));
            _triFacing(m, a, c, b, brow * 0.8, Vector3.Create((-side) * 0.6, -1.0, 0.0));
        }
        // Penacho.
        var crestCol = _t(_pal.Tip);
        switch (Genome.Crest)
        {
            case var c8_ when c8_ == CrestStyle.None:
                break;
            case var c9_ when c9_ == CrestStyle.Plume:
                for (long k = 0; k < 5; k++)
                {
                    double x = (k - 2) * 0.03;
                    _feather(Genome.Palette.Glow ? part.Glow : m, @base: Vector3.Create(x, 0.13, -0.02), dir: Vector3.Create(x * 1.5, 0.55 - System.Math.Abs((k - 2)) * 0.1, -1.0), up: Vector3.Create(0.0, 1.0, 0.3), length: 0.26 + (2 - System.Math.Abs((k - 2))) * 0.07, width: 0.06, root: _t(_pal.Head), tip: crestCol);
                }
                break;
            case var c10_ when c10_ == CrestStyle.Twin:
                foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
                {
                    _feather(Genome.Palette.Glow ? part.Glow : m, @base: Vector3.Create(side * 0.05, 0.1, -0.06), dir: Vector3.Create(side * 0.25, 0.2, -1.0), up: Vector3.Create(0.0, 1.0, 0.0), length: 0.38, width: 0.055, root: _t(_pal.Head), tip: crestCol);
                }
                break;
            case var c11_ when c11_ == CrestStyle.Fan:
                // Varillas finas abiertas, cada una con una plumita de oro.
                const long n = 7;
                for (long k = 0; k < n; k++)
                {
                    double f = ((double)k / (n - 1)) - 0.5;
                    var from = Vector3.Create(f * 0.06, 0.12, -0.01);
                    var d = Vector3.Create(System.Math.Sin(f * 1.6) * 0.75, 0.85, -0.45);
                    double len = 0.2 + (0.5 - System.Math.Abs(f)) * 0.12;
                    var to = from + (d.Normalized() * len);
                    _frustum(m, from, to, 0.008, 0.005, _t(_pal.Head), _t(_pal.Gold));
                    _feather(Genome.Palette.Glow ? part.Glow : m, @base: to - (d.Normalized() * 0.01), dir: d, up: Vector3.Create(0.0, 0.0, -1.0), length: 0.08, width: 0.06, root: _t(_pal.Gold), tip: crestCol);
                }
                break;
            case var c12_ when c12_ == CrestStyle.Crown:
                // Corona: un aro y cinco puntas de oro, la del centro más alta, y
                // una gema en la frente.
                var gold = _t(_pal.Gold);
                _frustum(m, Vector3.Create(0.0, 0.085, 0.03), Vector3.Create(0.0, 0.125, 0.0), 0.128, 0.112, gold * 0.8, gold);
                for (long k = -2; k <= 2; k++)
                {
                    var from = Vector3.Create(k * 0.045, 0.115 - System.Math.Abs(k) * 0.008, 0.04 - System.Math.Abs(k) * 0.035);
                    var to = from + Vector3.Create(k * 0.035, 0.17 - System.Math.Abs(k) * 0.045, (-0.03) - System.Math.Abs(k) * 0.01);
                    _frustum(m, from, to, 0.026, 0.003, gold, _mix(gold, crestCol, 0.3));
                }
                _octa(m, Vector3.Create(0.0, 0.11, 0.135), 0.022, _t(_pal.Coverts));
                break;
            case var c13_ when c13_ == CrestStyle.Curl:
                // Penacho que sube, se va hacia atrás y se enrosca (voluta).
                foreach (var it14_ in DartList<(double, double, double)>.Of(new (double, double, double)[]
                {
                    (0.0, 0.55, 0.12),
                    (-0.05, 0.36, 0.09),
                    (0.05, 0.36, 0.09),
                }))
                {
                    double x = it14_.Item1;
                    double len = it14_.Item2;
                    double w = it14_.Item3;
                    _curl(Genome.Palette.Glow ? part.Glow : m, @base: Vector3.Create(x, 0.11, 0.0), dir: Vector3.Create(x * 2L, 0.8, -0.6), length: len * (0.8 + 0.2 * Genome.NeckLength), width: w, curl: -4.2, root: _t(_pal.Head), tip: _t(_pal.Gold));
                }
                break;
            default: throw new DartStateError("switch");
        }
    }

    public void _buildArm(MeshArrays m, double side)
    {
        double la = ArmLength;
        // Borde de ataque (hueso cubierto de plumas cortas).
        _bar(m, side, 0.0, la, 0.12, 0.07, _t(_pal.Coverts));
        void row(long n, double z, double y, double len, double width, Vector3 root, Vector3 tip, double grow = 0.0)
        {
            for (long k = 0; k < n; k++)
            {
                double f = (k + 0.5) / n;
                double x = side * (0.04 + f * (la - 0.04));
                _feather(m, @base: Vector3.Create(x, y, z), dir: Vector3.Create(side * (0.08 + 0.15 * f), -0.03, -1.0), up: Vector3.Create(0.0, 1.0, 0.0), length: len * (1L + grow * f), width: width, root: root, tip: tip);
            }
        }
        // De abajo hacia arriba: secundarias, coberteras grandes, chicas.
        // Con franjas (§14.2), cada fila de su color y la punta más clara.
        var rows = _pal.WingRows;
        if (rows is not null)
        {
            var r0 = _t(rows[0]);
            var r1 = _t(rows[1]);
            var r2 = _t(rows[2]);
            row(9L, -0.05, -0.012, 0.58, 0.13, r2, _mix(r2, _tipCol(), 0.6), grow: 0.1);
            row(8L, -0.01, 0.008, 0.34, 0.12, r1, _mix(r1, _t(_pal.Gold), 0.35));
            row(7L, 0.04, 0.026, 0.2, 0.1, r0, _mix(r0, _t(_pal.Gold), 0.3));
            return;
        }
        row(9L, -0.05, -0.012, 0.58, 0.13, _t(_pal.Flight), _tipCol(), grow: 0.1);
        row(8L, -0.01, 0.008, 0.34, 0.12, _mix(_t(_pal.Coverts), _t(_pal.Flight), 0.5), _t(_pal.Flight));
        row(7L, 0.04, 0.026, 0.2, 0.1, _t(_pal.Coverts), _t(_pal.Coverts) * 1.1);
    }

    /// <summary>Color de la primaria [f] (0 adentro, 1 en la punta del ala).</summary>
    public Vector3 _primaryRoot(double f)
    {
        if (_pal.Rainbow)
        {
            // Arcoíris: el cálido de rojo a verde, el frío de turquesa a rosa.
            double start = (_pal.Back.X > _pal.Back.Z) ? 0.0 : 0.45;
            return BirdGenomeLib.RainbowColor(start + Genome.HueShift + f * 0.5, sat: 0.75);
        }
        var rows = _pal.WingRows;
        return (rows is not null) ? _t(rows[2]) : _t(_pal.Flight);
    }

    public void _buildHand(BirdPart part, double side)
    {
        var m = part.Main;
        double lh = HandLength;
        double wl = Genome.WingLength;
        _bar(m, side, 0.0, lh, 0.1, 0.055, _t(_pal.Coverts));
        // Primarias: dedos que se abren hacia la punta.
        const long n = 8;
        for (long k = 0; k < n; k++)
        {
            double f = (double)k / (n - 1);
            double a = 0.2 + 1.05 * D.Pow(f, 1.3);
            MeshArrays target = (Genome.Palette.Glow && f > 0.4) ? part.Glow : m;
            var @base = Vector3.Create(side * (0.03 + f * (lh - 0.02)), (-0.01) + f * 0.004, -0.03);
            var dir = Vector3.Create(side * System.Math.Sin(a), -0.04, -System.Math.Cos(a));
            var root = _primaryRoot(f);
            if (_lineage == BirdLineage.Hamsa)
            {
                // Puntas que se curvan hacia arriba (como las volutas del mito).
                _curl(target, @base: @base, dir: dir, length: (0.6 + 0.28 * f) * wl, width: 0.11 - 0.02 * f, curl: 0.5 + 0.9 * f, root: root, tip: _tipCol());
                continue;
            }
            _feather(target, @base: @base, dir: dir, up: Vector3.Create(0.0, 1.0, 0.0), length: (0.6 + 0.28 * f) * wl, width: 0.11 - 0.02 * f, root: root, tip: _tipCol());
        }
        for (long k = 0; k < 5; k++)
        {
            double f = (k + 0.5) / 5L;
            _feather(m, @base: Vector3.Create(side * f * lh, 0.02, 0.03), dir: Vector3.Create(side * (0.25 + 0.4 * f), -0.03, -1.0), up: Vector3.Create(0.0, 1.0, 0.0), length: 0.24, width: 0.1, root: _t(_pal.Coverts), tip: _mix(_t(_pal.Coverts), _t(_pal.Flight), 0.5));
        }
    }

    public void _buildTail(BirdPart part)
    {
        double tl = Genome.TailLength;
        const long n = 9;
        for (long k = 0; k < n; k++)
        {
            double f = ((double)k / (n - 1)) - 0.5;
            _feather(part.Main, @base: Vector3.Create(f * 0.2, 0.01 - System.Math.Abs(f) * 0.02, 0.05), dir: Vector3.Create(System.Math.Sin(f * 1.0), 0.0, -System.Math.Cos(f * 1.0)), up: Vector3.Create(0.0, 1.0, 0.0), length: 0.6 * tl * (1L - System.Math.Abs(f) * 0.3), width: 0.14, root: _t(_pal.Back), tip: _tipCol());
        }
        // Coberteras de la cola.
        for (long k = 0; k < 5; k++)
        {
            double f = ((double)k / 4) - 0.5;
            _feather(part.Main, @base: Vector3.Create(f * 0.18, 0.04, 0.14), dir: Vector3.Create(f * 0.4, -0.05, -1.0), up: Vector3.Create(0.0, 1.0, 0.0), length: 0.3, width: 0.12, root: _t(_pal.Back), tip: _t(_pal.Coverts));
        }
        switch (Genome.Tail)
        {
            case var c15_ when c15_ == TailStyle.Fan:
                break;
            case var c16_ when c16_ == TailStyle.Ribbons:
                _tailChains(eyes: true);
                break;
            case var c17_ when c17_ == TailStyle.Flames:
                _tailChains(eyes: false);
                break;
            case var c18_ when c18_ == TailStyle.Curls:
                // Volutas que suben y se enroscan sobre la cola (hamsa).
                const long n2 = 5;
                for (long k = 0; k < n2; k++)
                {
                    double f = ((double)k / (n2 - 1)) - 0.5;
                    double a = f * 0.9;
                    _curl(Genome.Palette.Glow ? part.Glow : part.Main, @base: Vector3.Create(f * 0.16, 0.06, 0.02), dir: Vector3.Create(System.Math.Sin(a), 0.35, -System.Math.Cos(a)), length: 0.8 * tl * (1L - System.Math.Abs(f) * 0.4), width: 0.13, curl: 3.4 + System.Math.Abs(f) * 1.2, root: _t(_pal.Back), tip: _t(_pal.Gold));
                }
                break;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// Cintas (fénix, con un ojo en la punta) o llamas (adarna): cadenas de
    /// [ribbonSegments] tramos que el modelo hace ondear (§14.3). Cada
    /// tramo se arma en su espacio: de su pivote hacia −Z.
    /// </summary>
    public void _tailChains(bool eyes)
    {
        long count = Genome.RibbonCount;
        double total = (eyes ? 2.3 : 1.5) * Genome.TailLength;
        double seg = total / RibbonSegments;
        var colors = _pal.Ribbons ?? DartList<Vector3>.Of(new Vector3[] { _pal.Coverts, _pal.Tip });
        // Ancho a lo largo: la cinta se ensancha en una paleta al final; la
        // llama se ensancha y termina en punta.
        DartList<double> widths = eyes ? DartList<double>.Of(new double[] { 0.13, 0.11, 0.1, 0.12, 0.22 }) : DartList<double>.Of(new double[] { 0.1, 0.15, 0.14, 0.09, 0.0 });
        var x = Vector3.Create(1.0, 0.0, 0.0);
        var y = Vector3.Create(0.0, 1.0, 0.0);
        var z = Vector3.Create(0.0, 0.0, 1.0);
        for (long j = 0; j < count; j++)
        {
            double f = (count == 1) ? 0.0 : ((double)j / (count - 1)) - 0.5;
            var color = _t(colors[D.Mod(j, colors.Length)]);
            DartList<BirdPart> chain = new DartList<BirdPart>();
            for (long kLoop = 0; kLoop < RibbonSegments; kLoop++)
            {
                long k = kLoop;
                Quaternion rest = (k == 0) ? Quaternion.AxisAngle(y, f * (eyes ? 0.5 : 1.1)) * Quaternion.AxisAngle(x, eyes ? -0.12 : 0.05) : Quaternion.AxisAngle(x, eyes ? ((k == 1) ? -0.08 : 0.1) : 0.2) * Quaternion.AxisAngle(z, eyes ? (D.IsEven(j) ? 0.5 : -0.5) : 0.0);
                var part = new BirdPart((k == 0) ? Vector3.Create(f * 0.12, eyes ? 0.02 : 0.05, 0.02) : Vector3.Create(0.0, 0.0, -seg), rest);
                bool last = k == (RibbonSegments - 1);
                Vector3 colorAt(double t)
                {
                    double along = (k + t) / RibbonSegments;
                    var @base = _mix(_t(_pal.Back), color, D.Clamp((double)(along * 3L), 0.0, 1.0));
                    // Llamas: la punta se aclara hacia el color de las puntas.
                    return eyes ? @base * (D.IsEven(k) ? 1.0 : 0.88) : _mix(@base, _t(_pal.Tip), D.Pow(along, 2L));
                }
                MeshArrays target = (_pal.Glow && last) ? part.Glow : part.Main;
                var pts = D.Build(new DartList<Vector3>(), l19_ =>
                {
                    for (long s = 0; s <= 2; s++)
                    {
                        l19_.Add(Vector3.Create(0.0, 0.0, ((-seg) * s) / 2L));
                    }
                });
                double w0 = widths[k];
                double w1 = widths[k + 1];
                _ribbon(target, pts, DartList<double>.Of(new double[] { w0, (w0 + w1) / 2L, w1 }), DartList<Vector3>.Of(new Vector3[] { colorAt(0.0), colorAt(0.5), colorAt(1.0) }), x, ridge: (eyes && last) ? 0.02 : 0.15,
                    // El tramo nace con el canto del anterior: sin huecos en el quiebre (`montura` §14.3).
                    first: (k == 0) ? null : rest.Conjugated().Rotated(x));
                if (eyes && last)
                {
                    // Remate redondo y el ojo: oro, color y centro oscuro.
                    var end = Vector3.Create(0.0, 0.0, -seg);
                    var tipEnd = Vector3.Create(0.0, 0.0, (-seg) - 0.07);
                    _triFacing(part.Main, end + (x * (w1 / 2L)), end - (x * (w1 / 2L)), tipEnd, colorAt(1.0), y);
                    _triFacing(part.Main, end + (x * (w1 / 2L)), end - (x * (w1 / 2L)), tipEnd, colorAt(1.0) * 0.7, -y);
                    var c = Vector3.Create(0.0, 0.0, (-seg) * 0.88);
                    _disc(target, c, w1 * 0.44, 0.085, _t(_pal.Gold), 0.006);
                    _disc(target, c, w1 * 0.3, 0.06, _t(colors[D.Mod((j + 1), colors.Length)]), 0.009);
                    _disc(target, c, w1 * 0.15, 0.03, _t(_pal.Eye) * 0.35, 0.012);
                }
                chain.Add(part);
            }
            Ribbons.Add(chain);
        }
    }

    public void _buildLeg(MeshArrays m)
    {
        var yellow = _t(_pal.Beak);
        // "Pantalón" de plumas.
        _frustum(m, new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, -0.17, 0.01), 0.085, 0.055, _t(_pal.Belly), _t(_pal.Belly) * 0.9);
        // Tarso escamoso.
        _frustum(m, Vector3.Create(0.0, -0.16, 0.01), Vector3.Create(0.0, -0.31, 0.02), 0.032, 0.028, yellow, yellow * 0.85);
        // Dedos con garras.
        var talon = Vector3.Create(0.12, 0.1, 0.1);
        foreach (double a in DartList<double>.Of(new double[] { -0.45, 0.0, 0.45, System.Math.PI }))
        {
            var d = Vector3.Create(System.Math.Sin(a), 0.0, System.Math.Cos(a));
            var from = Vector3.Create(0.0, -0.32, 0.02);
            var to = from + (d * 0.11) + Vector3.Create(0.0, -0.01, 0.0);
            _frustum(m, from, to, 0.02, 0.012, yellow, yellow * 0.8);
            _frustum(m, to, to + (d * 0.03) + Vector3.Create(0.0, -0.02, 0.0), 0.012, 0.002, talon, talon);
        }
    }

    public Vector3 _tipCol()
    {
        var tip = _t(_pal.Tip);
        return (Genome.Bands == 0) ? tip : tip * (1L - 0.2 * Genome.Bands);
    }

    /// <summary>Una pluma facetada: contorno de lanza con un nervio central alzado.</summary>
    public void _feather(MeshArrays m, Vector3 @base, Vector3 dir, Vector3 up, double length, double width, Vector3 root, Vector3 tip)
    {
        var d = dir.Normalized();
        var side = d.Cross(up);
        if (side.Length2 < 1e-8)
        {
            side = d.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        side.Normalize();
        var n = side.Cross(d);
        n.Normalize();
        // "arriba" de la pluma
        double w = width / 2L;
        Vector3 at(double along, double across, double lift = 0.0)
        {
            return @base + (d * (length * along)) + (side * (w * across)) + (n * lift);
        }
        Vector3 col(double f)
        {
            return _mix(root, tip, D.Pow(f, 1.2));
        }
        var pts = DartList<(Vector3, double)>.Of(new (Vector3, double)[]
        {
            (at(0.0, 0.0), 0.0),
            (at(0.3, 1.0), 0.3),
            (at(0.75, 0.85), 0.75),
            (at(1.0, 0.0), 1.0),
            (at(0.75, -0.85), 0.75),
            (at(0.3, -1.0), 0.3),
        });
        var ridge = at(0.45, 0.0, width * 0.16);
        var under = at(0.45, 0.0, (-width) * 0.04);
        for (long k = 0; k < pts.Length; k++)
        {
            var (a, fa) = pts[k];
            var (b, fb) = pts[D.Mod((k + 1), pts.Length)];
            _triFacing(m, a, b, ridge, col(fa), n, cb: col(fb), cc: col(0.45) * 1.08);
            _triFacing(m, a, b, under, col(fa) * 0.7, -n, cb: col(fb) * 0.7, cc: col(0.45) * 0.7);
        }
    }

    /// <summary>
    /// Una tira facetada por los puntos [pts] (anchos [ws], colores [cs]),
    /// con un nervio alzado [ridge] × ancho. [side] marca hacia dónde va lo
    /// ancho; "arriba" de la tira es side × avance.
    /// </summary>
    public void _ribbon(MeshArrays m, DartList<Vector3> pts, DartList<double> ws, DartList<Vector3> cs, Vector3 side, double ridge = 0.15, Vector3 first = null)
    {
        for (long i = 0; i + 1 < pts.Length; i++)
        {
            var t = pts[i + 1] - pts[i];
            if (t.Length2 < 1e-12)
            {
                continue;
            }
            t.Normalize();
            var s = (side - (t * side.Dot(t)));
            s.Normalize();
            var n = s.Cross(t);
            n.Normalize();
            // El primer punto puede venir girado: es el canto del tramo de antes.
            Vector3 s0 = s, n0 = n;
            if (i == 0 && first is not null)
            {
                s0 = first;
                n0 = first.Cross(t);
                n0.Normalize();
            }
            Vector3 edge(long k, double sign) => pts[k] + ((k == 0 ? s0 : s) * ((sign * ws[k]) / 2L));
            Vector3 top(long k) => pts[k] + ((k == 0 ? n0 : n) * (ws[k] * ridge));
            Vector3 under(long k) => pts[k] - ((k == 0 ? n0 : n) * (ws[k] * 0.03));
            long j = i + 1;
            var ci = cs[i];
            var cj = cs[j];
            foreach (double sign in DartList<double>.Of(new double[] { 1.0, -1.0 }))
            {
                _triFacing(m, edge(i, sign), edge(j, sign), top(j), ci, n, cb: cj, cc: cj * 1.06);
                _triFacing(m, edge(i, sign), top(j), top(i), ci, n, cb: cj * 1.06, cc: ci * 1.06);
                _triFacing(m, edge(i, sign), edge(j, sign), under(j), ci * 0.7, -n, cb: cj * 0.7, cc: cj * 0.7);
                _triFacing(m, edge(i, sign), under(j), under(i), ci * 0.7, -n, cb: cj * 0.7, cc: ci * 0.7);
            }
        }
    }

    /// <summary>
    /// Una pluma que se curva [curl] radianes en total hacia su lado de
    /// arriba (negativo: hacia abajo), en forma de lanza: volutas, penachos
    /// y puntas que se enroscan.
    /// </summary>
    public void _curl(MeshArrays m, Vector3 @base, Vector3 dir, double length, double width, double curl, Vector3 root, Vector3 tip, long segments = 8)
    {
        var d = dir.Normalized();
        var side = d.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (side.Length2 < 1e-6)
        {
            side = Vector3.Create(1.0, 0.0, 0.0);
        }
        side.Normalize();
        var turn = Quaternion.AxisAngle(side, curl / segments);
        double step = length / segments;
        DartList<Vector3> pts = new DartList<Vector3>();
        DartList<double> ws = new DartList<double>();
        DartList<Vector3> cs = new DartList<Vector3>();
        var p = @base.Clone();
        for (long i = 0; i <= segments; i++)
        {
            double f = (double)i / segments;
            pts.Add(p.Clone());
            ws.Add(width * System.Math.Abs(System.Math.Sin(System.Math.PI * (0.15 + 0.85 * f))) + 0.002);
            cs.Add(_mix(root, tip, D.Pow(f, 1.2)));
            p = p + (d * step);
            d = turn.Rotated(d);
        }
        _ribbon(m, pts, ws, cs, side);
    }

    /// <summary>
    /// Un óvalo plano (ojo de las cintas) sobre la tira de arriba hacia −Z,
    /// a [lift] de altura, por las dos caras.
    /// </summary>
    public void _disc(MeshArrays m, Vector3 c, double rx, double rz, Vector3 col, double lift)
    {
        const long n = 10;
        foreach (double face in DartList<double>.Of(new double[] { 1.0, -1.0 }))
        {
            var up = Vector3.Create(0.0, face, 0.0);
            var center = c + (up * lift);
            for (long k = 0; k < n; k++)
            {
                double a0 = ((double)k / n) * 2L * System.Math.PI;
                double a1 = ((double)(k + 1) / n) * 2L * System.Math.PI;
                var p0 = center + Vector3.Create(System.Math.Cos(a0) * rx, 0.0, System.Math.Sin(a0) * rz);
                var p1 = center + Vector3.Create(System.Math.Cos(a1) * rx, 0.0, System.Math.Sin(a1) * rz);
                _triFacing(m, center, p0, p1, col, up, cb: col * 0.92, cc: col * 0.92);
            }
        }
    }

    public void _triFacing(MeshArrays m, Vector3 a, Vector3 b, Vector3 c, Vector3 ca, Vector3 want, Vector3 cb = null, Vector3 cc = null)
    {
        var n = (b - a).Cross(c - a);
        if (n.Dot(want) >= 0L)
        {
            m.Tri(a, b, c, ca, cb ?? ca, cc ?? ca);
        }
        else
        {
            m.Tri(a, c, b, ca, cc ?? ca, cb ?? ca);
        }
    }

    public void _frustum(MeshArrays m, Vector3 from, Vector3 to, double r0, double r1, Vector3 c0, Vector3 c1)
    {
        const long sides = 7;
        var axis = (to - from).Normalized();
        var u = axis.Cross(Vector3.Create(1.0, 0.0, 0.0));
        if (u.Length2 < 1e-6)
        {
            u = axis.Cross(Vector3.Create(0.0, 0.0, 1.0));
        }
        u.Normalize();
        var v = axis.Cross(u);
        v.Normalize();
        Vector3 ring(Vector3 c, double r, long k)
        {
            double a = ((double)k / sides) * 2L * System.Math.PI;
            return c + (u * (System.Math.Cos(a) * r)) + (v * (System.Math.Sin(a) * r));
        }
        for (long k = 0; k < sides; k++)
        {
            var a0 = ring(from, r0, k);
            var a1 = ring(from, r0, k + 1);
            var b0 = ring(to, r1, k);
            var b1 = ring(to, r1, k + 1);
            var mid = (a0 + a1 + b0 + b1) * 0.25;
            double t = (mid - from).Dot(axis);
            var @out = mid - (from + (axis * t));
            _triFacing(m, a0, a1, b1, c0, @out, cb: c0, cc: c1);
            _triFacing(m, a0, b1, b0, c0, @out, cb: c1, cc: c1);
        }
        // Tapa del extremo.
        for (long k = 0; k < sides; k++)
        {
            _triFacing(m, ring(to, r1, k), ring(to, r1, k + 1), to, c1, axis);
        }
    }

    public void _ellipsoid(MeshArrays m, Vector3 center, Vector3 radii, System.Func<Vector3, Vector3> color)
    {
        const long segs = 10;
        const long rings = 7;
        Vector3 at(long s, long r)
        {
            double th = ((double)r / rings) * System.Math.PI;
            double ph = ((double)s / segs) * 2L * System.Math.PI;
            return Vector3.Create(System.Math.Sin(th) * System.Math.Cos(ph), System.Math.Cos(th), System.Math.Sin(th) * System.Math.Sin(ph));
        }
        Vector3 pos(Vector3 n)
        {
            return center + Vector3.Create(n.X * radii.X, n.Y * radii.Y, n.Z * radii.Z);
        }
        for (long r = 0; r < rings; r++)
        {
            for (long s = 0; s < segs; s++)
            {
                var n00 = at(s, r);
                var n10 = at(s + 1, r);
                var n01 = at(s, r + 1);
                var n11 = at(s + 1, r + 1);
                var @out = (n00 + n10 + n01 + n11).Normalized();
                var col = color(@out);
                _triFacing(m, pos(n00), pos(n10), pos(n11), col, @out);
                _triFacing(m, pos(n00), pos(n11), pos(n01), col * 0.97, @out);
            }
        }
    }

    public void _octa(MeshArrays m, Vector3 c, double r, Vector3 col)
    {
        var pts = DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(r, 0.0, 0.0),
            Vector3.Create(0.0, r, 0.0),
            Vector3.Create(-r, 0.0, 0.0),
            Vector3.Create(0.0, -r, 0.0),
        });
        foreach (double z in DartList<double>.Of(new double[] { r, -r }))
        {
            for (long k = 0; k < 4; k++)
            {
                var a = c + pts[k];
                var b = c + pts[D.Mod((k + 1), 4)];
                var t = c + Vector3.Create(0.0, 0.0, z);
                _triFacing(m, a, b, t, col, ((a + b + t) / 3.0) - c);
            }
        }
    }

    /// <summary>El hueso del ala: un prisma que se afina hacia la punta.</summary>
    public void _bar(MeshArrays m, double side, double x0, double x1, double depth, double thick, Vector3 col)
    {
        Vector3 p(double x, double z, double y)
        {
            return Vector3.Create(side * x, y, z);
        }
        var a = DartList<Vector3>.Of(new Vector3[]
        {
            p(x0, depth * 0.5, 0.0),
            p(x0, (-depth) * 0.3, thick * 0.5),
            p(x0, (-depth) * 0.5, 0.0),
            p(x0, (-depth) * 0.2, (-thick) * 0.5),
        });
        var b = DartList<Vector3>.Of(new Vector3[]
        {
            p(x1, depth * 0.3, 0.0),
            p(x1, (-depth) * 0.2, thick * 0.3),
            p(x1, (-depth) * 0.35, 0.0),
            p(x1, (-depth) * 0.15, (-thick) * 0.3),
        });
        var mid = (a[0] + a[2] + b[0] + b[2]) * 0.25;
        for (long k = 0; k < 4; k++)
        {
            long k2 = D.Mod((k + 1), 4);
            var face = (a[k] + a[k2] + b[k] + b[k2]) * 0.25;
            var @out = face - Vector3.Create(face.X, mid.Y, mid.Z);
            _triFacing(m, a[k], a[k2], b[k2], col, @out);
            _triFacing(m, a[k], b[k2], b[k], col * 0.95, @out);
        }
    }

    public static Vector3 _mix(Vector3 a, Vector3 b, double t)
    {
        return a + ((b - a) * t);
    }

    public static double _sq(double x)
    {
        return x * x;
    }
}
