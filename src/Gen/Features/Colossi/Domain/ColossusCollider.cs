// Traducido de features/colossi/domain/colossus_collider.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Domain;


/// <summary>
/// Un marco rígido del cuerpo de un colosal: [origin] en el suelo bajo las
/// caderas, ejes unitarios [right], [up] y [forward] (`colosales.md`
/// §9.1).
/// </summary>
public partial class ColossusPose
{
    public readonly Vector3 Origin;
    public readonly Vector3 Right;
    public readonly Vector3 Up;
    public readonly Vector3 Forward;

    public ColossusPose(Vector3 origin, Vector3 right, Vector3 up, Vector3 forward)
    {
        this.Origin = origin;
        this.Right = right;
        this.Up = up;
        this.Forward = forward;
    }

    /// <summary>La pose de [w] ahora (copia: no cambia cuando [w] camina).</summary>
    public static ColossusPose Of(ColossusWalker w)
    {
        return new ColossusPose(w.Center - (w.Up * (w.Scale * w.Dims.HipHeight)), w.Right.Clone(), w.Up.Clone(), w.Forward.Clone());
    }

    /// <summary>(x, y, z) de [p] en este marco.</summary>
    public Vector3 ToLocal(Vector3 p)
    {
        var d = p - Origin;
        return Vector3.Create(d.Dot(Right), d.Dot(Up), d.Dot(Forward));
    }

    public Vector3 ToWorld(Vector3 l)
    {
        return Origin + (Right * l.X) + (Up * l.Y) + (Forward * l.Z);
    }
}

/// <summary>
/// Lo sólido y lo caminable de un colosal en su pose (§9.1): cápsulas y
/// elipsoides para chocar (las de `SceneryObstacles`) y el lomo como
/// suelo, con la plaza plana arriba. Dart puro.
/// </summary>
public partial class ColossusCollider
{
    /// <summary>Sobre el lomo, el suelo va apenas encima del caparazón dibujado.</summary>
    public const double Skin = 0.3;
    /// <summary>El lomo es suelo hasta esta fracción del radio: más afuera es pared.</summary>
    public const double Walkable = 0.92;
    /// <summary>
    /// Caminando no se pasa de esta fracción (el borde de piedras del lomo,
    /// §12.6.1): de un titán solo te baja el salto.
    /// </summary>
    public const double Edge = 0.85;
    public const long PropStride = 9;
    public readonly ColossusKind Kind;
    public ColossusPose _pose;
    public double[] _frames;
    /// <summary>
    /// Lo sólido de encima del lomo (§12.6.2): cápsulas de [propStride]
    /// números (articulación, centro, eje, radio, medio largo) en el marco
    /// de reposo de su articulación, sin escalar. Las pone la malla.
    /// </summary>
    public float[] Props = new float[0L];

    public ColossusCollider(ColossusKind kind)
    {
        this.Kind = kind;
    }

    public ColossusPose Pose
    {
        get => _pose;
    }

    /// <summary>Toma la pose de [w] (cada paso fijo, o cada cuadro).</summary>
    public void Update(ColossusWalker w)
    {
        _pose = ColossusPose.Of(w);
        _frames = w.Frames;
    }

    public double[] _rest
    {
        get => ColossusWalker.RestFrames(Kind.Dims);
    }

    public double _s
    {
        get => Kind.Scale;
    }

    /// <summary>
    /// Altura del lomo (marco del cuerpo, ya escalada) bajo (x, z), o null
    /// fuera de lo caminable.
    /// Si [p] (en el mundo) queda dentro del caparazón: bajo el lomo
    /// dibujado (más [skin]) y sobre el fondo del vientre (los elipsoides de
    /// [obstacles] bajan hasta 0,2 × el borde). Para la cámara: al bajarse
    /// del lomo no había nada sólido arriba del borde y la cámara se metía
    /// en el cuerpo (pedido del dueño, 2026-12-13).
    /// </summary>
    public bool InsideShell(Vector3 p)
    {
        var pose = _pose;
        if (pose is null)
        {
            return false;
        }
        double s = _s;
        var l = pose.ToLocal(p);
        double? top = Kind.ShellTop(l.X / s, l.Z / s);
        if (top is null)
        {
            return false;
        }
        return l.Y < top.Value * s + Skin && l.Y > 0.2 * Kind.RimY * s;
    }

    public double? DeckHeight(double x, double z)
    {
        double s = _s;
        if (Kind.Radial(x / s, z / s) > Kind.Form.Walkable)
        {
            return null;
        }
        double? top = Kind.ShellTop(x / s, z / s);
        return (top is null) ? (double?)(null) : (double?)(top.Value * s + Skin);
    }

    /// <summary>
    /// Dónde dejar a quien camina en [p] para que no pase del borde
    /// (`TitanForm.WalkLimit`), o null si no hace falta moverlo.
    ///
    /// Tampoco se entra caminando al cuello ni a la cabeza donde asoman
    /// sobre el lomo (§12.6.2: en la duna el cuello sale por encima del
    /// borde de adelante; el choque solo empuja de costado y, parado
    /// encima, se caminaba adentro): se vuelve hacia el centro hasta
    /// quedar afuera.
    /// </summary>
    public Vector3 KeepIn(Vector3 p)
    {
        var pose = _pose;
        if (pose is null)
        {
            return null;
        }
        var l = pose.ToLocal(p);
        double s = _s;
        double u = Kind.Radial(l.X / s, l.Z / s);
        double edge = Kind.Form.WalkLimit;
        double f = (u <= edge) ? 1.0 : edge / u;
        if ((f == 1) && (!InHead(p)))
        {
            return null;
        }
        for (long k = 0; k < 60; k++)
        {
            double? h = DeckHeight(l.X * f, l.Z * f);
            if (h is null)
            {
                return null;
            }
            var q = pose.ToWorld(Vector3.Create(l.X * f, System.Math.Max(h.Value, l.Y), l.Z * f));
            if ((!InHead(q)) || f <= 0.05)
            {
                return (f == 1) ? (Vector3)(null) : (Vector3)(q);
            }
            f -= 0.01;
        }
        return null;
    }

    /// <summary>
    /// Si [p] (mundo) está dentro del cuello o la cabeza, con 0,6 u de
    /// margen (los radios del tubo de `colossus_mesh.dart`: 32 → 23 en el
    /// cuello, 22 → 6 la cabeza).
    /// </summary>
    public bool InHead(Vector3 p)
    {
        double[] f = _frames;
        if (f is null)
        {
            return false;
        }
        double s = _s;
        Vector3 on(long j, double x, double y, double z)
        {
            long o2 = j * 12;
            return Vector3.Create(f[o2] + f[o2 + 3] * x + f[o2 + 6] * y + f[o2 + 9] * z, f[o2 + 1] + f[o2 + 4] * x + f[o2 + 7] * y + f[o2 + 10] * z, f[o2 + 2] + f[o2 + 5] * x + f[o2 + 8] * y + f[o2 + 11] * z);
        }
        bool inside(Vector3 a, Vector3 b, double ra, double rb)
        {
            var d = b - a;
            double t = D.Clamp((double)((p - a).Dot(d) / d.Length2), 0.0, 1.0);
            // × 1,08: los anillos «arrugados» del tubo salen 6 % más anchos.
            double r2 = (ra + (rb - ra) * t) * s * 1.08 + 0.8;
            return (a + (d * t)).DistanceToSquared(p) < r2 * r2;
        }
        const long nj = 1;
        const long hj = 2;
        // El primer anillo del tubo va pegado al cuerpo (no al cuello): al
        // levantar el cuello, ese tramo se estira desde ahí.
        double[] r = _rest;
        long o = nj * 12;
        var root = _skin(f, ColossusShape.Body, r[o] + r[o + 6] * (-4L) + r[o + 9] * (-30L), r[o + 1] + r[o + 7] * (-4L) + r[o + 10] * (-30L), r[o + 2] + r[o + 8] * (-4L) + r[o + 11] * (-30L), 1.0);
        var @base = on(nj, 0.0, 0.0, 0.0);
        if (inside(root, @base, 32.0, 31.0) || inside(@base, on(nj, 0.0, 0.0, Kind.Dims.Neck), 31.0, 23.0))
        {
            return true;
        }
        // La cabeza por tramos (anchos de `colossus_mesh.dart`).
        var at = DartList<double>.Unmodifiable(new double[] { 0.0, 0.25, 0.55, 0.8, 1.0 });
        var wide = DartList<double>.Unmodifiable(new double[] { 22.0, 22.0, 18.0, 13.0, 6.0 });
        for (long q = 0; q + 1 < at.Length; q++)
        {
            if (inside(on(hj, 0.0, 2.0, at[q] * Kind.Dims.Head), on(hj, 0.0, 2.0, at[q + 1] * Kind.Dims.Head), wide[q], wide[q + 1]))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Si [p] (en el mundo) está sobre el lomo: dentro de lo caminable y no
    /// más de [below] u por debajo de él, o dentro del caparazón por encima
    /// del borde (así quien quede adentro sube al lomo y no cae: pedido
    /// 2026-12-08).
    /// </summary>
    public bool Above(Vector3 p, double below = 4.0)
    {
        var pose = _pose;
        if (pose is null)
        {
            return false;
        }
        var l = pose.ToLocal(p);
        double? h = DeckHeight(l.X, l.Z);
        return (h is not null) && (l.Y >= h.Value - below || l.Y >= Kind.RimY * _s);
    }

    /// <summary>
    /// Radio (desde el centro del planeta) del lomo en la dirección
    /// unitaria [dir], o null si esa dirección no pasa por él.
    /// </summary>
    public double? DeckRadius(Vector3 dir)
    {
        var pose = _pose;
        if (pose is null)
        {
            return null;
        }
        // Dónde corta la recta del centro al lomo: se busca por el punto de la
        // dirección a la altura del cuerpo y se corrige una vez.
        double @base = pose.Origin.Length;
        var p = dir * @base;
        for (long k = 0; k < 2; k++)
        {
            var l = pose.ToLocal(p);
            double? h = DeckHeight(l.X, l.Z);
            if (h is null)
            {
                return null;
            }
            double r = pose.ToWorld(Vector3.Create(l.X, h.Value, l.Z)).Length;
            p = dir * r;
        }
        return p.Length;
    }

    /// <summary>
    /// Dónde queda [p] si va parado en el lomo y el colosal pasó de [from] a
    /// la pose de ahora (se mueve con él, sin resbalar).
    /// Cuánto se movió en el último paso el punto del lomo bajo [p], si [p]
    /// estaba parado en él (en la pose [from]: hasta 0,5 u bajo el lomo y
    /// [above] u sobre él); null si no. Es el movimiento rígido del cuerpo
    /// (avance, giro y vaivén) en ESE punto: a una criatura lejos del
    /// viajero no le sirve el paso de él (al girar el titán resbalaba de a
    /// r·Δθ por paso; `colosales.md` §12.6.4).
    /// </summary>
    public Vector3 DeckMotion(Vector3 p, ColossusPose from, double above = 3.0)
    {
        var now = _pose;
        if (now is null)
        {
            return null;
        }
        var l = from.ToLocal(p);
        double s = _s;
        double? top = Kind.ShellTop(l.X / s, l.Z / s);
        if (top is null)
        {
            return null;
        }
        double over = l.Y - (top.Value * s + Skin);
        if (over < (-0.5) || over > above)
        {
            return null;
        }
        return now.ToWorld(l) - p;
    }

    public Vector3 Carry(Vector3 p, ColossusPose from)
    {
        var now = _pose;
        if (now is null)
        {
            return p.Clone();
        }
        return now.ToWorld(from.ToLocal(p));
    }

    /// <summary>
    /// Las formas sólidas en el mundo (`Obstacle.stride` números cada una):
    /// el vientre del caparazón (tres elipsoides bajo el borde, así nunca
    /// empujan a quien va en el lomo), cuello, cabeza, cola y patas.
    /// </summary>
    public float[] Obstacles(ColossusWalker w)
    {
        var pose = _pose ?? ColossusPose.Of(w);
        double s = _s;
        DartList<double> @out = new DartList<double>();
        // Caparazón: solo lo que queda bajo el borde (el vientre). Por encima
        // del borde manda el lomo ([above]): antes los elipsoides llegaban
        // más arriba y a quien quedaba adentro lo sacaban de costado, fuera
        // del lomo, y caía (pedido 2026-12-08).
        double h = 0.4 * Kind.RimY * s;
        double rad = Kind.ShellW * 0.97 * s;
        double shift = (Kind.ShellL - Kind.ShellW) * s;
        // Tres: el del medio da el ancho, los de las puntas el largo.
        foreach (double z in DartList<double>.Of(new double[] { -shift, 0.0, shift }))
        {
            new Obstacle(pose.ToWorld(Vector3.Create(0.0, Kind.RimY * s - h, z)), pose.Up, rad, squash: h / rad).WriteTo(@out);
        }
        double[] f = w.Frames;
        Vector3 at(long j)
        {
            return Vector3.Create(f[j * 12], f[j * 12 + 1], f[j * 12 + 2]);
        }
        Vector3 axis(long j, long a)
        {
            var o1_ = Vector3.Create(f[j * 12 + 3 + a * 3], f[j * 12 + 4 + a * 3], f[j * 12 + 5 + a * 3]);
            o1_.Normalize();
            return o1_;
        }
        void bone(Vector3 a, Vector3 b, double r)
        {
            var d = b - a;
            double len = d.Length;
            if (len < 1e-6)
            {
                return;
            }
            new Obstacle((a + b) * 0.5, d / len, r, halfLength: System.Math.Max(0.0, (len / 2L) - r * 0.5)).WriteTo(@out);
        }
        // Patas: muslo y pierna (el hueso va por su Y).
        // (Los sin patas usan esas articulaciones de vértebras: el cuerpo ya
        // es sólido por el lomo.)
        for (long k = 0; k < (Kind.Dims.Legless ? 0L : 4L); k++)
        {
            long th = ColossusShape.Thigh(k);
            long sh = th + 1;
            bone(at(th), at(sh), 26L * s);
            bone(at(sh), at(sh) + (axis(sh, 1L) * (Kind.Dims.Lower * s)), 28L * s);
        }
        // Cuello y cabeza (por su Z), cola.
        long nj = ColossusShape.NeckJ;
        long hj = ColossusShape.HeadJ;
        bone(at(nj), at(nj) + (axis(nj, 2L) * (Kind.Dims.Neck * s)), 26L * s);
        bone(at(hj), at(hj) + (axis(hj, 2L) * (Kind.Dims.Head * s)), 24L * s);
        long tj = ColossusShape.TailJ;
        bone(at(tj), at(tj) + (axis(tj, 2L) * (Kind.Dims.Tail * s)), 15L * s);
        // La piedra del lomo (`titan_stone_mesh.dart`: 3,5 u, radio 0,75).
        new Obstacle(pose.ToWorld(Kind.Stone) + (pose.Up * 1.75), pose.Up, 0.85, halfLength: 1.0).WriteTo(@out);
        // Lo de encima (§12.6.2), con su articulación: de reposo al mundo.
        float[] p = Props;
        for (long i = 0; i + PropStride <= p.Length; i += PropStride)
        {
            long j = D.ToInt((double)p[i]);
            var c = _skin(f, j, (double)p[i + 1], (double)p[i + 2], (double)p[i + 3], 1.0);
            var a = _skin(f, j, (double)p[i + 4], (double)p[i + 5], (double)p[i + 6], 0.0);
            double len = a.Length;
            if (len < 1e-9)
            {
                continue;
            }
            // Los marcos ya llevan la escala: el largo del eje la dice.
            new Obstacle(c, a / len, (double)p[i + 7] * len, halfLength: (double)p[i + 8] * len).WriteTo(@out);
        }
        return DartTyped.Float32ListFromList(@out);
    }

    /// <summary>
    /// Un punto ([w] = 1) o una dirección ([w] = 0) del marco de reposo de
    /// la articulación [j] llevado al de ahora ([f], los marcos del cuerpo).
    /// </summary>
    public Vector3 _skin(double[] f, long j, double x, double y, double z, double w)
    {
        long o = j * 12;
        double[] r = _rest;
        // A lo local de la articulación (los ejes de reposo son ortonormales).
        double dx = x - r[o] * w;
        double dy = y - r[o + 1] * w;
        double dz = z - r[o + 2] * w;
        double lx = dx * r[o + 3] + dy * r[o + 4] + dz * r[o + 5];
        double ly = dx * r[o + 6] + dy * r[o + 7] + dz * r[o + 8];
        double lz = dx * r[o + 9] + dy * r[o + 10] + dz * r[o + 11];
        return Vector3.Create(f[o] * w + f[o + 3] * lx + f[o + 6] * ly + f[o + 9] * lz, f[o + 1] * w + f[o + 4] * lx + f[o + 7] * ly + f[o + 10] * lz, f[o + 2] * w + f[o + 5] * lx + f[o + 8] * ly + f[o + 11] * lz);
    }
}
