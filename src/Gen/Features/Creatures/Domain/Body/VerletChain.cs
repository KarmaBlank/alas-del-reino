// Traducido de features/creatures/domain/body/verlet_chain.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain.Body;


/// <summary>
/// Suelo local bajo una criatura (`criaturas.md` §4.7): un plano (punto y
/// normal) con curvatura y, si hay agua, la altura de su superficie sobre
/// ese plano. Los eslabones chocan contra él, no contra el terreno exacto.
///
/// La curvatura (§4.7.1) es una cuadrática en los ejes [tu] y [tv] del
/// plano: el suelo queda a ½(cuu·u² + 2·cuv·u·v + cvv·v²) sobre el plano.
/// Sin ella, en una hondonada o al subir una loma el terreno real queda
/// por encima del plano y la criatura lo atraviesa.
/// </summary>
public partial class LocalGround
{
    /// <summary>Tope de la curvatura (× 1/alcance): un barranco no la dispara.</summary>
    public const double MaxCurvature = 1.5;
    /// <summary>Un punto del suelo y su normal (también es «arriba» para la criatura).</summary>
    public readonly Vector3 Point;
    public readonly Vector3 Normal;
    /// <summary>Ejes del plano para la curvatura.</summary>
    public readonly Vector3 Tu = Vector3.Create(1.0, 0.0, 0.0);
    /// <summary>Ejes del plano para la curvatura.</summary>
    public readonly Vector3 Tv = Vector3.Create(0.0, 0.0, 1.0);
    /// <summary>Curvatura (1/u). 0: plano.</summary>
    public double Cuu = 0.0;
    /// <summary>Curvatura (1/u). 0: plano.</summary>
    public double Cuv = 0.0;
    /// <summary>Curvatura (1/u). 0: plano.</summary>
    public double Cvv = 0.0;
    /// <summary>Hasta dónde vale la curvatura (u); más lejos se mantiene la del borde.</summary>
    public double Reach = 1e9;
    /// <summary>Altura del agua sobre [point] en vertical ([waterUp]; 0: seco).</summary>
    public double WaterHeight;
    /// <summary>
    /// «Arriba» de verdad, para el agua (`criaturas.md` §7.3.8): la
    /// superficie es un nivel, no paralela al fondo. Con la normal del
    /// parche (inclinada en la playa, hasta 60°) el agua quedaba inclinada
    /// para la criatura: quieta montada, un extremo flotaba sobre la
    /// superficie como una columna y el cuerpo se enroscaba.
    /// </summary>
    public readonly Vector3 WaterUp;

    public LocalGround(Vector3 point = null, Vector3 normal = null, double waterHeight = 0.0, Vector3 waterUp = null)
    {
        this.WaterHeight = waterHeight;
        this.Point = point ?? new Vector3(default(Vector3.CtorZero));
        this.Normal = normal ?? Vector3.Create(0.0, 1.0, 0.0);
        this.WaterUp = ((waterUp ?? normal) ?? Vector3.Create(0.0, 1.0, 0.0)).Clone();
    }

    /// <summary>
    /// Ajusta el parche al terreno alrededor de [p] con seis consultas a
    /// [groundAt] (el punto del suelo bajo un punto): el centro, dos pares
    /// opuestos a [reach] u y una diagonal. [up] es «arriba» en [p].
    /// </summary>
    public static LocalGround Fit(Vector3 p, System.Func<Vector3, Vector3> groundAt, Vector3 up, double reach = 0.6, double waterHeight = 0.0)
    {
        double s = System.Math.Max(0.3, reach);
        var c = groundAt(p);
        var t = up.Cross(Vector3.Create(0.0, 0.0, 1.0));
        if (t.Length2 < 1e-6)
        {
            t = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        t.Normalize();
        var b = up.Cross(t);
        b.Normalize();
        var p1 = groundAt(c + (t * s));
        var p2 = groundAt(c - (t * s));
        var p3 = groundAt(c + (b * s));
        var p4 = groundAt(c - (b * s));
        var n = (p1 - p2).Cross(p3 - p4);
        if (n.Dot(up) < 0L)
        {
            n = -n;
        }
        if (n.Length2 < 1e-12)
        {
            n = up.Clone();
        }
        n.Normalize();
        n = _steepNormal(n, up, c, p1, p2, p3, p4);
        var g = new LocalGround(point: c, normal: n, waterHeight: waterHeight, waterUp: up);
        var tu = (t - (n * t.Dot(n)));
        tu.Normalize();
        var tv = n.Cross(tu);
        tv.Normalize();
        g.Tu.SetFrom(tu);
        g.Tv.SetFrom(tv);
        (double, double, double) local(Vector3 q)
        {
            var d = q - c;
            return (d.Dot(n), d.Dot(tu), d.Dot(tv));
        }
        var (h1, u1, _) = local(p1);
        var (h2, u2, _) = local(p2);
        var (h3, _, v3) = local(p3);
        var (h4, _, v4) = local(p4);
        double top = MaxCurvature / s;
        double uu = u1 * u1 + u2 * u2;
        double vv = v3 * v3 + v4 * v4;
        g.Cuu = (uu > 1e-9) ? D.Clamp((double)((2L * (h1 + h2)) / uu), -top, top) : 0.0;
        g.Cvv = (vv > 1e-9) ? D.Clamp((double)((2L * (h3 + h4)) / vv), -top, top) : 0.0;
        var (h5, u5, v5) = local(groundAt(c + ((t + b) * (s * D.Sqrt1_2))));
        if (System.Math.Abs((u5 * v5)) > 1e-9)
        {
            g.Cuv = D.Clamp((double)((h5 - 0.5 * (g.Cuu * u5 * u5 + g.Cvv * v5 * v5)) / (u5 * v5)), -top, top);
        }
        g.Reach = s * 1.5;
        return g;
    }

    /// <summary>Lo más parada que se admite una pared (coseno de 78°).</summary>
    const double WallCos = 0.208;

    /// <summary>
    /// Pendiente muy fuerte (más de 60°, §4.7.1). Un escalón (sube de un solo
    /// lado) se mezcla con «arriba»: nadie queda parado de costado junto a un
    /// pozo. Una pared pareja, no: con la normal mezclada el plano no seguía
    /// la pared, y a un cuerpo de ella el suelo «quedaba» en el aire (animales
    /// flotando junto a las montañas, 2027-01-01).
    /// </summary>
    static Vector3 _steepNormal(Vector3 n, Vector3 up, Vector3 c, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 p4)
    {
        double cos = n.Dot(up);
        if (cos >= 0.5) return n;
        double r1 = (p1 - c).Dot(up), r2 = (c - p2).Dot(up), r3 = (p3 - c).Dot(up), r4 = (c - p4).Dot(up);
        bool first = System.Math.Abs(r1 + r2) >= System.Math.Abs(r3 + r4);
        double a = first ? r1 : r3, b = first ? r2 : r4;
        // 1: sube igual de los dos lados; 0: es un escalón.
        double even = a * b <= 0 ? 0.0 : System.Math.Min(a / b, b / a);
        even = System.Math.Clamp((even - 0.15) / 0.35, 0.0, 1.0);
        var step = n + up;
        step.Normalize();
        var wall = n;
        if (cos < WallCos)
        {
            var side = n - up * cos;
            side.Normalize();
            wall = up * WallCos + side * System.Math.Sqrt(1 - WallCos * WallCos);
        }
        var o = step * (1 - even) + wall * even;
        o.Normalize();
        return o;
    }

    /// <summary>
    /// Altura de un punto sobre [point] en vertical: se compara con
    /// [waterHeight].
    /// </summary>
    public double LevelOf(double x, double y, double z)
    {
        return (x - Point.X) * WaterUp.X + (y - Point.Y) * WaterUp.Y + (z - Point.Z) * WaterUp.Z;
    }

    /// <summary>Altura de [p] sobre el suelo.</summary>
    public double HeightOf(double x, double y, double z)
    {
        double dx = x - Point.X;
        double dy = y - Point.Y;
        double dz = z - Point.Z;
        double h = dx * Normal.X + dy * Normal.Y + dz * Normal.Z;
        if ((Cuu == 0) && (Cuv == 0) && (Cvv == 0))
        {
            return h;
        }
        double u = D.Clamp((double)(dx * Tu.X + dy * Tu.Y + dz * Tu.Z), -Reach, Reach);
        double v = D.Clamp((double)(dx * Tv.X + dy * Tv.Y + dz * Tv.Z), -Reach, Reach);
        return h - 0.5 * (Cuu * u * u + 2L * Cuv * u * v + Cvv * v * v);
    }

    /// <summary>
    /// Para lo que va por el aire (`criaturas.md` §4.3.4): el mismo suelo
    /// debajo, pero a nivel en [k] (0 como es, 1 del todo). Volando alto,
    /// «arriba» es la vertical, no la inclinación de la loma de abajo.
    /// </summary>
    public void LevelOut(double k)
    {
        var o2_ = Normal;
        o2_.Scale(1L - k);
        o2_.AddScaled(WaterUp, k);
        o2_.Normalize();
        Cuu *= 1L - k;
        Cuv *= 1L - k;
        Cvv *= 1L - k;
    }

    /// <summary>Copia [o] en este (sin crear objetos).</summary>
    public void SetFrom(LocalGround o)
    {
        Point.SetFrom(o.Point);
        Normal.SetFrom(o.Normal);
        Tu.SetFrom(o.Tu);
        Tv.SetFrom(o.Tv);
        Cuu = o.Cuu;
        Cuv = o.Cuv;
        Cvv = o.Cvv;
        Reach = o.Reach;
        WaterHeight = o.WaterHeight;
        WaterUp.SetFrom(o.WaterUp);
    }
}

/// <summary>
/// Una cadena de eslabones con integración de Verlet (`criaturas.md`
/// §4.2): columna, cola, cuello, tentáculo, bigote o cinta. Arreglos
/// planos: en el bucle no se crea ningún objeto.
///
/// El eslabón 0 es la raíz: si [pinned], lo mueve quien posee la cadena
/// (la locomoción o el eslabón del que cuelga) y la física no lo toca.
/// </summary>
public partial class VerletChain
{
    /// <summary>
    /// Lo más rápido que los resortes de pie (la cabeza, el lomo) llevan el
    /// cuerpo hacia su altura (u/s). Un suelo que cambia metros de golpe (el
    /// borde de un escalón de cueva, el parche que salta de nivel) se sigue
    /// en unos cuadros en vez de lanzarlo metros en un paso (2026-12-16).
    /// El tope duro (nada dentro del suelo) no tiene tope de rapidez.
    /// </summary>
    public const double MaxGroundLift = 12.0;
    public readonly long Count;
    /// <summary>Largo de cada tramo (count − 1) y radio de cada eslabón.</summary>
    public readonly double[] Lengths;
    /// <summary>Largo de cada tramo (count − 1) y radio de cada eslabón.</summary>
    public readonly double[] Radii;
    /// <summary>Posición actual y anterior (x, y, z por eslabón).</summary>
    public readonly double[] Pos;
    /// <summary>Posición actual y anterior (x, y, z por eslabón).</summary>
    public readonly double[] Prev;
    /// <summary>
    /// Cuánto está el suelo real sobre el parche bajo cada eslabón (u,
    /// `criaturas.md` §4.7.1): lejos del centro (colas, serpientes) el
    /// parche curvo ya no alcanza; quien posee la cadena lo mide al
    /// refrescar el suelo. 0: el parche manda.
    /// </summary>
    public readonly double[] GroundFix;
    /// <summary>Dónde se midió [groundFix] por última vez (NaN: nunca).</summary>
    public readonly double[] FixAt;
    /// <summary>Ángulo máximo entre dos tramos seguidos (rad): rigidez del gen.</summary>
    public readonly double MaxBend;
    public double _cosMaxBend;
    public double _sinMaxBend;
    /// <summary>
    /// Ángulo máximo de cualquier tramo con el primero (rad, `criaturas.md`
    /// §4.2.1): la curva entera, sumando eslabones. Sin él, con muchos
    /// eslabones la cadena se enrosca (la cabeza da la vuelta al cuerpo).
    /// π: sin tope (serpientes, colas).
    /// </summary>
    public readonly double MaxTotalBend;
    public double _cosMaxTotal;
    public double _sinMaxTotal;
    public double _fx = 0.0;
    public double _fy = 0.0;
    public double _fz = 0.0;
    public readonly double[] _rootPrev = new double[3L];
    /// <summary>
    /// Dirección del cuerpo del que cuelga la raíz (unitaria). Si
    /// [useRootDir], el primer tramo tampoco puede doblarse más de
    /// [maxBend] respecto de ella: una cola no se mete bajo la panza.
    /// </summary>
    public readonly double[] RootDir = new double[3L];
    public bool UseRootDir = false;
    /// <summary>Arrastre por paso (0–1) en el aire; en el agua se multiplica ×4.</summary>
    public readonly double Drag;
    public readonly double Gravity;
    /// <summary>Cuánto quiere cada tramo seguir recto al anterior (0–1 por paso).</summary>
    public readonly double Straighten;
    /// <summary>Densidad relativa al agua: &lt; 1 flota, &gt; 1 se hunde.</summary>
    public readonly double Buoyancy;
    public readonly bool Pinned;
    /// <summary>
    /// Tope de velocidad de cada eslabón (u/s) relativo a la raíz: las
    /// restricciones meten energía cuando la raíz da un tirón, y sin tope
    /// una cola o una cinta se «dispara».
    /// </summary>
    public readonly double MaxSpeed;
    /// <summary>
    /// Arrastre por paso (0–1) de lo que se mueve distinto de la raíz: la
    /// cola conserva su inercia sin rebotar ni latiguear.
    /// </summary>
    public readonly double RelativeDrag;

    public VerletChain(DartList<double> segmentLengths, DartList<double> radii, double maxBend = 0.6, double maxTotalBend = 3.141592653589793, double drag = 0.04, double gravity = 9.8, double straighten = 0.0, double buoyancy = 1.0, bool pinned = true, double maxSpeed = 10.0, double relativeDrag = 0.0)
    {
        this.MaxBend = maxBend;
        this.MaxTotalBend = maxTotalBend;
        this.Drag = drag;
        this.Gravity = gravity;
        this.Straighten = straighten;
        this.Buoyancy = buoyancy;
        this.Pinned = pinned;
        this.MaxSpeed = maxSpeed;
        this.RelativeDrag = relativeDrag;
        this.Count = radii.Length;
        this.Lengths = DartTyped.Float64ListFromList(segmentLengths);
        this.Radii = DartTyped.Float64ListFromList(radii);
        this.Pos = new double[radii.Length * 3];
        this.Prev = new double[radii.Length * 3];
        this.GroundFix = new double[radii.Length];
        this.FixAt = D.Also(new double[radii.Length * 3], o3_ => { o3_.FillRange(0L, radii.Length * 3, DartDouble.Nan); });
        _cosMaxBend = System.Math.Cos(MaxBend);
        _sinMaxBend = System.Math.Sin(MaxBend);
        _cosMaxTotal = System.Math.Cos(MaxTotalBend);
        _sinMaxTotal = System.Math.Sin(MaxTotalBend);
    }

    /// <summary>Altura del eslabón [i] sobre el suelo, con [groundFix].</summary>
    public double HeightAt(LocalGround ground, long i)
    {
        return ground.HeightOf(Pos[i * 3], Pos[i * 3 + 1], Pos[i * 3 + 2]) - GroundFix[i];
    }

    /// <summary>
    /// Si el eslabón [i] está bajo el agua (`criaturas.md` §7.3.8). La
    /// superficie es un nivel: [LocalGround.waterHeight] en vertical, no
    /// sobre el suelo de cada eslabón. Con [groundFix] (lejos
    /// del parche, junto a la orilla) el suelo real sube: medido contra él,
    /// un eslabón ya sobre el agua seguía «en el agua», el empuje lo subía
    /// sin fin y la serpiente quieta se paraba como una columna.
    /// </summary>
    public bool UnderWater(LocalGround ground, long i)
    {
        double w = ground.WaterHeight;
        if (w <= 0L)
        {
            return false;
        }
        double level = LevelAt(ground, i);
        // Bajo la superficie y con agua encima del suelo real.
        return level < w && level - HeightAt(ground, i) < w;
    }

    /// <summary>
    /// Altura del eslabón [i] en vertical ([LocalGround.levelOf]): lo que
    /// se compara con [LocalGround.waterHeight] (la superficie es un nivel).
    /// </summary>
    public double LevelAt(LocalGround ground, long i)
    {
        return ground.LevelOf(Pos[i * 3], Pos[i * 3 + 1], Pos[i * 3 + 2]);
    }

    /// <summary>Pone la cadena recta desde [root] en la dirección [dir], quieta.</summary>
    public void LayOut(Vector3 root, Vector3 dir)
    {
        var d = dir.Normalized();
        double x = root.X;
        double y = root.Y;
        double z = root.Z;
        for (long i = 0; i < Count; i++)
        {
            if (i > 0)
            {
                x += d.X * Lengths[i - 1];
                y += d.Y * Lengths[i - 1];
                z += d.Z * Lengths[i - 1];
            }
            Pos[i * 3] = Prev[i * 3] = x;
            Pos[i * 3 + 1] = Prev[i * 3 + 1] = y;
            Pos[i * 3 + 2] = Prev[i * 3 + 2] = z;
        }
        _rootPrev[0] = Pos[0];
        _rootPrev[1] = Pos[1];
        _rootPrev[2] = Pos[2];
    }

    /// <summary>
    /// Mueve toda la cadena (sin velocidad), al teletransportar el cuerpo.
    /// Como [shift], pero cada eslabón se corre lo que diga [at] en su
    /// punto (un lomo que avanza y gira, `colosales.md` §12.6.4).
    /// </summary>
    public void ShiftEach(System.Func<Vector3, Vector3> at)
    {
        var p = new Vector3(default(Vector3.CtorZero));
        for (long i = 0; i < Count; i++)
        {
            p.SetValues(Pos[i * 3], Pos[i * 3 + 1], Pos[i * 3 + 2]);
            var d = at(p);
            Pos[i * 3] += d.X;
            Prev[i * 3] += d.X;
            Pos[i * 3 + 1] += d.Y;
            Prev[i * 3 + 1] += d.Y;
            Pos[i * 3 + 2] += d.Z;
            Prev[i * 3 + 2] += d.Z;
            if (i == 0)
            {
                _rootPrev[0] += d.X;
                _rootPrev[1] += d.Y;
                _rootPrev[2] += d.Z;
            }
        }
    }

    /// <summary>Gira toda la cadena alrededor de [c], sin darle velocidad.</summary>
    public void RotateAbout(Vector3 c, Quaternion turn)
    {
        var p = new Vector3(default(Vector3.CtorZero));
        foreach (var a in DartList<double[]>.Of(new double[][] { Pos, Prev, _rootPrev }))
        {
            for (long k = 0; k + 2 < a.Length; k += 3L)
            {
                p.SetValues(a[k] - c.X, a[k + 1] - c.Y, a[k + 2] - c.Z);
                turn.Rotate(p);
                a[k] = p.X + c.X;
                a[k + 1] = p.Y + c.Y;
                a[k + 2] = p.Z + c.Z;
            }
        }
    }

    public void Shift(double dx, double dy, double dz)
    {
        for (long i = 0; i < Count; i++)
        {
            Pos[i * 3] += dx;
            Prev[i * 3] += dx;
            Pos[i * 3 + 1] += dy;
            Prev[i * 3 + 1] += dy;
            Pos[i * 3 + 2] += dz;
            Prev[i * 3 + 2] += dz;
        }
        _rootPrev[0] += dx;
        _rootPrev[1] += dy;
        _rootPrev[2] += dz;
    }

    /// <summary>Corre el eslabón [i] en [by] (u); lo que sobra vuelve como velocidad.</summary>
    public void Push(long i, Vector3 by)
    {
        long k = i * 3;
        Pos[k] += by.X;
        Pos[k + 1] += by.Y;
        Pos[k + 2] += by.Z;
        // Que quede corrido, no lanzado: la mitad pasa a velocidad en un paso.
        Prev[k] += by.X * 0.9;
        Prev[k + 1] += by.Y * 0.9;
        Prev[k + 2] += by.Z * 0.9;
    }

    /// <summary>Mueve la raíz (eslabón 0) a [p]; su velocidad sale de la diferencia.</summary>
    public void SetRoot(double x, double y, double z)
    {
        Pos[0] = x;
        Pos[1] = y;
        Pos[2] = z;
    }

    public Vector3 Point(long i)
    {
        return Vector3.Create(Pos[i * 3], Pos[i * 3 + 1], Pos[i * 3 + 2]);
    }

    /// <summary>
    /// Un paso fijo de física: integra, aplica [iterations] veces las
    /// restricciones (distancia, ángulo, suelo y agua) en ese orden.
    /// </summary>
    public void Step(double dt, LocalGround ground, long iterations = 3, double windX = 0.0, double windY = 0.0, double windZ = 0.0)
    {
        var up = ground.Normal;
        double g = Gravity * dt * dt;
        long start = Pinned ? 1L : 0L;
        // Velocidad de la raíz en este paso (la fija quien posee la cadena).
        double rootVx = Pinned ? Pos[0] - _rootPrev[0] : 0.0;
        double rootVy = Pinned ? Pos[1] - _rootPrev[1] : 0.0;
        double rootVz = Pinned ? Pos[2] - _rootPrev[2] : 0.0;
        _rootPrev[0] = Pos[0];
        _rootPrev[1] = Pos[1];
        _rootPrev[2] = Pos[2];
        for (long i = start; i < Count; i++)
        {
            long k = i * 3;
            bool inWater = UnderWater(ground, i);
            double damp = 1L - (inWater ? System.Math.Min(0.6, Drag * 4L) : Drag);
            // En el agua la gravedad se compensa con el empuje.
            double gEff = inWater ? g * (Buoyancy - 1L) : g;
            double vx = (Pos[k] - Prev[k]) * damp;
            double vy = (Pos[k + 1] - Prev[k + 1]) * damp;
            double vz = (Pos[k + 2] - Prev[k + 2]) * damp;
            // La velocidad se mide contra la de la raíz (la cola viaja con el
            // cuerpo); solo se acota lo que va de más.
            double keep = 1L - RelativeDrag;
            double rx = (vx - rootVx) * keep;
            double ry = (vy - rootVy) * keep;
            double rz = (vz - rootVz) * keep;
            vx = rootVx + rx;
            vy = rootVy + ry;
            vz = rootVz + rz;
            double rl = System.Math.Sqrt(rx * rx + ry * ry + rz * rz);
            double cap = MaxSpeed * dt;
            if (rl > cap)
            {
                double f = cap / rl;
                vx = rootVx + rx * f;
                vy = rootVy + ry * f;
                vz = rootVz + rz * f;
            }
            Prev[k] = Pos[k];
            Prev[k + 1] = Pos[k + 1];
            Prev[k + 2] = Pos[k + 2];
            double dt2 = dt * dt;
            Pos[k] += vx - up.X * gEff + windX * dt2;
            Pos[k + 1] += vy - up.Y * gEff + windY * dt2;
            Pos[k + 2] += vz - up.Z * gEff + windZ * dt2;
        }
        for (long it = 0; it < iterations; it++)
        {
            _distanceAndBend();
            _ground(ground);
        }
    }

    public void _distanceAndBend()
    {
        for (long i = 1; i < Count; i++)
        {
            long a = (i - 1) * 3;
            long b = i * 3;
            double dx = Pos[b] - Pos[a];
            double dy = Pos[b + 1] - Pos[a + 1];
            double dz = Pos[b + 2] - Pos[a + 2];
            double len = System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (len < 1e-9)
            {
                dx = 0.0;
                dy = -1.0;
                dz = 0.0;
                len = 1.0;
            }
            dx /= len;
            dy /= len;
            dz /= len;
            // Ángulo con el tramo anterior: si pasa del tope, se rota hacia él.
            if (i >= 2 || (UseRootDir && Pinned))
            {
                double px = default;
                double py = default;
                double pz = default;
                if (i >= 2)
                {
                    long p = (i - 2) * 3;
                    px = Pos[a] - Pos[p];
                    py = Pos[a + 1] - Pos[p + 1];
                    pz = Pos[a + 2] - Pos[p + 2];
                }
                else
                {
                    px = RootDir[0];
                    py = RootDir[1];
                    pz = RootDir[2];
                }
                double pl = System.Math.Sqrt(px * px + py * py + pz * pz);
                if (pl > 1e-9)
                {
                    px /= pl;
                    py /= pl;
                    pz /= pl;
                    double dot = dx * px + dy * py + dz * pz;
                    if (Straighten > 0L)
                    {
                        dx += (px - dx) * Straighten;
                        dy += (py - dy) * Straighten;
                        dz += (pz - dz) * Straighten;
                        double l2 = System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
                        dx /= l2;
                        dy /= l2;
                        dz /= l2;
                        dot = dx * px + dy * py + dz * pz;
                    }
                    if (dot < _cosMaxBend)
                    {
                        // Componente perpendicular a la dirección anterior.
                        double qx = dx - px * dot;
                        double qy = dy - py * dot;
                        double qz = dz - pz * dot;
                        double ql = System.Math.Sqrt(qx * qx + qy * qy + qz * qz);
                        if (ql > 1e-9)
                        {
                            qx /= ql;
                            qy /= ql;
                            qz /= ql;
                        }
                        else
                        {
                            qx = 0.0;
                            qy = 1.0;
                            qz = 0.0;
                        }
                        dx = px * _cosMaxBend + qx * _sinMaxBend;
                        dy = py * _cosMaxBend + qy * _sinMaxBend;
                        dz = pz * _cosMaxBend + qz * _sinMaxBend;
                    }
                }
            }
            // La curva entera: ningún tramo a más de [maxTotalBend] del primero.
            if (i == 1)
            {
                _fx = dx;
                _fy = dy;
                _fz = dz;
            }
            else if (MaxTotalBend < System.Math.PI)
            {
                double dot = dx * _fx + dy * _fy + dz * _fz;
                if (dot < _cosMaxTotal)
                {
                    double qx = dx - _fx * dot;
                    double qy = dy - _fy * dot;
                    double qz = dz - _fz * dot;
                    double ql = System.Math.Sqrt(qx * qx + qy * qy + qz * qz);
                    if (ql > 1e-9)
                    {
                        qx /= ql;
                        qy /= ql;
                        qz /= ql;
                        dx = _fx * _cosMaxTotal + qx * _sinMaxTotal;
                        dy = _fy * _cosMaxTotal + qy * _sinMaxTotal;
                        dz = _fz * _cosMaxTotal + qz * _sinMaxTotal;
                    }
                }
            }
            double l = Lengths[i - 1];
            double tx = Pos[a] + dx * l;
            double ty = Pos[a + 1] + dy * l;
            double tz = Pos[a + 2] + dz * l;
            if ((i == 1) && (!Pinned))
            {
                // Sin raíz fija, el primer tramo se reparte entre los dos.
                double mx = (Pos[b] - tx) * 0.5;
                double my = (Pos[b + 1] - ty) * 0.5;
                double mz = (Pos[b + 2] - tz) * 0.5;
                Pos[a] += mx;
                Pos[a + 1] += my;
                Pos[a + 2] += mz;
                Pos[b] = tx + mx;
                Pos[b + 1] = ty + my;
                Pos[b + 2] = tz + mz;
            }
            else
            {
                Pos[b] = tx;
                Pos[b + 1] = ty;
                Pos[b + 2] = tz;
            }
        }
    }

    public void _ground(LocalGround ground)
    {
        var n = ground.Normal;
        long start = Pinned ? 1L : 0L;
        for (long i = start; i < Count; i++)
        {
            long k = i * 3;
            double h = HeightAt(ground, i);
            double r = Radii[i];
            if (h < r)
            {
                double push = r - h;
                Pos[k] += n.X * push;
                Pos[k + 1] += n.Y * push;
                Pos[k + 2] += n.Z * push;
                // El empujón no es velocidad (si no, la cola rebota en el suelo):
                // lo que iba hacia abajo se pierde y el roce frena lo tangencial.
                double vx = Pos[k] - Prev[k];
                double vy = Pos[k + 1] - Prev[k + 1];
                double vz = Pos[k + 2] - Prev[k + 2];
                double vn = vx * n.X + vy * n.Y + vz * n.Z;
                double keepN = System.Math.Max(0.0, vn - push);
                Prev[k] = Pos[k] - ((vx - n.X * vn) * 0.7 + n.X * keepN);
                Prev[k + 1] = Pos[k + 1] - ((vy - n.Y * vn) * 0.7 + n.Y * keepN);
                Prev[k + 2] = Pos[k + 2] - ((vz - n.Z * vn) * 0.7 + n.Z * keepN);
            }
        }
    }

    /// <summary>Largo total actual (para los tests de que no se estira).</summary>
    public double MeasuredLength()
    {
        double s = 0.0;
        for (long i = 1; i < Count; i++)
        {
            long a = (i - 1) * 3;
            long b = i * 3;
            double dx = Pos[b] - Pos[a];
            double dy = Pos[b + 1] - Pos[a + 1];
            double dz = Pos[b + 2] - Pos[a + 2];
            s += System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }
        return s;
    }

    public double RestLength
    {
        get
        {
            double s = 0.0;
            foreach (double l in Lengths)
            {
                s += l;
            }
            return s;
        }
    }
}
