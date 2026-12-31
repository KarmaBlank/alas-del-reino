// Traducido de features/building/data/piece_records.dart.
#nullable disable
namespace Worldloom.Features.Building.Data;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Del estado de las bases a lo que dibuja la escenografía y a lo que choca
/// el viajero (`construccion.md` §4, §11). Sin motor gráfico.
/// </summary>
public static partial class PieceRecords
{
    /// <summary>Desde dónde se empieza a desvanecer a lo lejos (u), y hasta dónde.</summary>
    public const double FadeOutStart = 220.0;
    /// <summary>Desde dónde se empieza a desvanecer a lo lejos (u), y hasta dónde.</summary>
    public const double FadeOutEnd = 260.0;
    public static readonly DartList<string> LeafIds = DartList<string>.Unmodifiable(new string[]
    {
        Pieces.Puerta,
        Pieces.PuertaRedonda,
        Pieces.VeletaCobre,
        Pieces.MarcoPuertaPiedra,
        Pieces.MarcoPuertaLadrillo,
        Pieces.MarcoPuertaAdobe,
        Pieces.MarcoPuertaSillar,
        Pieces.MarcoPuertaTroncos,
    });
    /// <summary>
    /// Los hastiales de 45°: como las paredes y las vigas, sin nada debajo se
    /// pasa (§2.4 de v3: tapaban la puerta de abajo).
    /// </summary>
    public static readonly DartSet<string> _tallGables = DartSet<string>.Of(new string[] { Pieces.Hastial45, Pieces.Hastial45Ladrillo, Pieces.HastialCumbrera45 });

    /// <summary>Prototipos de las plantas, después de las piezas.</summary>
    public static long LeavesPrototype
    {
        get => Pieces.All.Length;
    }

    public static long FruitPrototype
    {
        get => Pieces.All.Length + 1;
    }

    /// <summary>Prototipos de las hojas de puerta (§7.3), en el orden de [leafIds].</summary>
    public static long LeafPrototype(string id)
    {
        return Pieces.All.Length + 2 + LeafIds.IndexOf(id);
    }

    /// <summary>
    /// El giro de la flecha de la veleta [p] para que la punta mire de
    /// donde viene el viento [wind] (el rumbo hacia donde sopla), más
    /// [sway] (radianes) de vaivén.
    /// </summary>
    public static double VaneAngle(BuildBase b, global::Worldloom.Features.Building.Domain.PieceRecord p, Vector3 wind, double sway = 0.0)
    {
        var up = b.Frame.Up;
        var x = b.Frame.Direction(p.Yaw);
        var z = x.Cross(up);
        z.Normalize();
        var from = -wind;
        // rotateY(a) lleva +x a (cos a, 0, −sin a).
        return System.Math.Atan2(-from.Dot(z), from.Dot(x)) + sway;
    }

    /// <summary>La flecha de la veleta [p], girada [angle] sobre su mástil.</summary>
    public static float[] VaneRecord(BuildBase b, global::Worldloom.Features.Building.Domain.PieceRecord p, double angle, double scale = 1.0)
    {
        var m = Matrix(b, p, scale: scale * p.Def.Scale);
        m.Multiply(PieceMeshes.VanePose(angle));
        return Record(m, LeafPrototype(p.Type), height: p.Def.Height);
    }

    /// <summary>
    /// La hoja de la puerta [p]: cerrada en el hueco o abierta hacia
    /// adentro.
    /// </summary>
    public static float[] LeafRecord(BuildBase b, global::Worldloom.Features.Building.Domain.PieceRecord p, bool open, double scale = 1.0)
    {
        var m = Matrix(b, p, scale: scale * p.Def.Scale);
        m.Multiply(PieceMeshes.LeafPose(p.Type, open: open));
        return Record(m, LeafPrototype(p.Type), height: p.Def.Height);
    }

    /// <summary>
    /// La matriz de la pieza [p] de la base [b] (con [scale] alrededor de su
    /// pie: al entrar y al irse).
    /// </summary>
    public static Matrix4 Matrix(BuildBase b, global::Worldloom.Features.Building.Domain.PieceRecord p, double scale = 1.0)
    {
        var f = b.Frame;
        var at = f.ToWorld(p.X, p.Z, p.H);
        var x = f.Direction(p.Yaw);
        var up = f.Up;
        // Un camino se inclina con el terreno (`construccion.md` §6).
        if (p.Tilt is var s1_ && s1_ is { } t2_ && t2_ is var t)
        {
            double ny = System.Math.Sqrt(System.Math.Max(0.0, 1L - t.Item1 * t.Item1 - t.Item2 * t.Item2));
            var o3_ = ((f.East * t.Item1) + (f.Up * ny) + (f.North * t.Item2));
            o3_.Normalize();
            up = o3_;
            var o4_ = (x - (up * x.Dot(up)));
            o4_.Normalize();
            x = o4_;
        }
        // z = x × y (mano derecha, como `frameAround`).
        var z = x.Cross(up);
        z.Normalize();
        return Matrix4.Columns(Vector4.Create(x.X * scale, x.Y * scale, x.Z * scale, 0.0), Vector4.Create(up.X * scale, up.Y * scale, up.Z * scale, 0.0), Vector4.Create(z.X * scale, z.Y * scale, z.Z * scale, 0.0), Vector4.Create(at.X, at.Y, at.Z, 1.0));
    }

    /// <summary>
    /// Dónde el rayo de [eye] hacia [dir] (unitario) toca la caja de apuntar
    /// de [p] (`construccion.md` §7.4): la distancia y la normal de la cara
    /// (en el mundo), o null si no la toca antes de [maxT].
    ///
    /// Trabaja en los ejes de la pieza con la resta `eye − pie de la pieza`
    /// (sin invertir la matriz: a radio 12 500 la inversa en 32 bits pierde
    /// los centímetros).
    /// </summary>
    public static (double, Vector3)? RayHit(BuildBase b, global::Worldloom.Features.Building.Domain.PieceRecord p, Vector3 eye, Vector3 dir, double maxT)
    {
        (Vector3, Vector3) box = AimBox(p.Def);
        var f = b.Frame;
        var at = f.ToWorld(p.X, p.Z, p.H);
        // Prueba barata: la esfera que envuelve la caja (crece con la pieza).
        var mid = (box.Item1 + box.Item2);
        mid.Scale(0.5);
        double r = ((box.Item2 - box.Item1).Length / 2L) + 0.05;
        double ox0 = eye.X - at.X;
        double oy0 = eye.Y - at.Y;
        double oz0 = eye.Z - at.Z;
        double cx = f.Up.X * mid.Y - ox0;
        double cy = f.Up.Y * mid.Y - oy0;
        double cz = f.Up.Z * mid.Y - oz0;
        double along = cx * dir.X + cy * dir.Y + cz * dir.Z;
        if (along < (-r) - 0.6 || along > maxT + r + 0.6)
        {
            return null;
        }
        double px = cx - dir.X * along;
        double py = cy - dir.Y * along;
        double pz = cz - dir.Z * along;
        double rr = r + 0.35 + mid.Length;
        if (px * px + py * py + pz * pz > rr * rr)
        {
            return null;
        }
        // Los ejes de la pieza, como en [matrix].
        var x = f.Direction(p.Yaw);
        var up = f.Up;
        if (p.Tilt is var s5_ && s5_ is { } t6_ && t6_ is var t)
        {
            double ny = System.Math.Sqrt(System.Math.Max(0.0, 1L - t.Item1 * t.Item1 - t.Item2 * t.Item2));
            var o7_ = ((f.East * t.Item1) + (f.Up * ny) + (f.North * t.Item2));
            o7_.Normalize();
            up = o7_;
            var o8_ = (x - (up * x.Dot(up)));
            o8_.Normalize();
            x = o8_;
        }
        var z = x.Cross(up);
        z.Normalize();
        var axes = DartList<Vector3>.Of(new Vector3[] { x, up, z });
        double dot3(Vector3 a, double bx, double by, double bz)
        {
            return a.X * bx + a.Y * by + a.Z * bz;
        }
        var os = D.Build(new DartList<double>(), l9_ =>
        {
            foreach (var a in axes)
            {
                l9_.Add(dot3(a, ox0, oy0, oz0));
            }
        });
        var ds = D.Build(new DartList<double>(), l10_ =>
        {
            foreach (var a in axes)
            {
                l10_.Add(dot3(a, dir.X, dir.Y, dir.Z));
            }
        });
        var lo = DartList<double>.Of(new double[] { box.Item1.X, box.Item1.Y, box.Item1.Z });
        var hi = DartList<double>.Of(new double[] { box.Item2.X, box.Item2.Y, box.Item2.Z });
        double t0 = -1e9;
        double t1 = 1e9;
        long axis = 0;
        double sign = 1.0;
        for (long k = 0; k < 3; k++)
        {
            if (System.Math.Abs(ds[k]) < 1e-9)
            {
                if (os[k] < lo[k] || os[k] > hi[k])
                {
                    return null;
                }
                continue;
            }
            double a = (lo[k] - os[k]) / ds[k];
            double e = (hi[k] - os[k]) / ds[k];
            double s = -1.0;
            if (a > e)
            {
                _ = (a, e) = (e, a);
                s = 1.0;
            }
            if (a > t0)
            {
                t0 = a;
                axis = k;
                sign = s;
            }
            t1 = System.Math.Min(t1, e);
            if (t0 > t1)
            {
                return null;
            }
        }
        if (t0 <= 0L || t0 >= maxT)
        {
            return null;
        }
        if (IsHollow(p.Def))
        {
            return _meshHit(p.Def, os, ds, axes, maxT);
        }
        return (t0, D.Also((axes[axis] * sign), o11_ => { o11_.Normalize(); }));
    }

    /// <summary>El registro (`scenery_records.dart`) de una pieza o una planta.</summary>
    public static float[] Record(Matrix4 m, long prototype, Vector3 tint = null, double moss = 0.0, double height = 0.4)
    {
        float[] r = new float[SceneryRecordsLib.RecordStride];
        r.SetAll(0L, m.Storage);
        r[17] = (float)(FadeOutStart);
        r[18] = (float)(FadeOutEnd);
        var t = tint ?? Vector3.Create(1.0, 1.0, 1.0);
        r[20] = (float)(t.X);
        r[21] = (float)(t.Y);
        r[22] = (float)(t.Z);
        r[23] = (float)(moss);
        // Musgo verde suave en la piedra; sin viento.
        r[24] = (float)(0.42);
        r[25] = (float)(0.55);
        r[26] = (float)(0.3);
        r[27] = (float)(0.0);
        r[28] = (float)((double)prototype);
        r[29] = (float)(height);
        return r;
    }

    /// <summary>Registro de la pieza [p].</summary>
    public static float[] PieceRecord(BuildBase b, global::Worldloom.Features.Building.Domain.PieceRecord p, double scale = 1.0)
    {
        return Record(Matrix(b, p, scale: scale), Pieces.IndexOf(p.Type), moss: p.Def.Stone ? 0.35 : 0.0, height: p.Def.Height);
    }

    /// <summary>
    /// Registros de la planta de la maceta [p] con crecida [growth] (0..1):
    /// hojas y fruto (el fruto aparece desde la mitad, ya con su color).
    /// </summary>
    public static DartList<(long, float[])> PlantRecords(BuildBase b, global::Worldloom.Features.Building.Domain.PieceRecord p, PlantDef plant, double growth)
    {
        DartList<(long, float[])> @out = new DartList<(long, float[])>();
        double g = D.Clamp((double)growth, 0.0, 1.0);
        double leaves = 0.25 + 0.75 * g;
        // La planta crece con la maceta (§3.1).
        double k0 = p.Def.Scale;
        var m = Matrix(b, p, scale: leaves * k0);
        // Sube un poco: sale de la tierra de la maceta (0,07 u de modelo).
        var lift = b.Up * (0.07 * k0 * (1L - leaves));
        m.SetTranslation(m.GetTranslation() + lift);
        @out.Add((LeavesPrototype, Record(m, LeavesPrototype)));
        if (g > 0.5)
        {
            double k = D.Clamp((double)((g - 0.5) / 0.5), 0.05, 1.0);
            var fm = Matrix(b, p, scale: leaves * k * k0);
            fm.SetTranslation(m.GetTranslation() + (b.Up * (0.12 * k0 * leaves * (1L - k))));
            long c = plant.Color;
            @out.Add((FruitPrototype, Record(fm, FruitPrototype, tint: Vector3.Create((double)((D.Shr(c, 16)) & 255) / 255, (double)((D.Shr(c, 8)) & 255) / 255, (double)(c & 255) / 255))));
        }
        return @out;
    }

    /// <summary>El establo y el corral son abiertos: se mira a través de ellos (§3.1).</summary>
    public static bool IsHollow(PieceDef d) => d.Id == Pieces.Establo || d.Id == Pieces.Corral;

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, MeshArraysOfMeshArrays> _hollow = new();

    /// <summary>El rayo ([o], [d] en los ejes de la pieza) contra su malla: solo lo que se ve.</summary>
    static (double, Vector3)? _meshHit(PieceDef def, DartList<double> o, DartList<double> d, DartList<Vector3> axes, double maxT)
    {
        var m = _hollow.GetOrAdd(def.Id, PieceMeshes.Build);
        double best = maxT, nx = 0, ny = 0, nz = 0;
        bool any = false;
        double ox = o[0], oy = o[1], oz = o[2], dx = d[0], dy = d[1], dz = d[2];
        for (int i = 0; i + 2 < m.Indices.Length; i += 3)
        {
            int a = (int)m.Indices[i] * 3, b = (int)m.Indices[i + 1] * 3, c = (int)m.Indices[i + 2] * 3;
            var p = m.Positions;
            double ax = p[a], ay = p[a + 1], az = p[a + 2];
            double ux = p[b] - ax, uy = p[b + 1] - ay, uz = p[b + 2] - az;
            double vx = p[c] - ax, vy = p[c + 1] - ay, vz = p[c + 2] - az;
            double kx = uy * vz - uz * vy, ky = uz * vx - ux * vz, kz = ux * vy - uy * vx;
            double den = kx * dx + ky * dy + kz * dz;
            if (System.Math.Abs(den) < 1e-12) continue;
            double t = (kx * (ax - ox) + ky * (ay - oy) + kz * (az - oz)) / den;
            if (t <= 0 || t >= best) continue;
            double qx = ox + dx * t - ax, qy = oy + dy * t - ay, qz = oz + dz * t - az;
            double kk = kx * kx + ky * ky + kz * kz;
            // Coordenadas dentro del triángulo.
            double u = ((qy * vz - qz * vy) * kx + (qz * vx - qx * vz) * ky + (qx * vy - qy * vx) * kz) / kk;
            double w = ((uy * qz - uz * qy) * kx + (uz * qx - ux * qz) * ky + (ux * qy - uy * qx) * kz) / kk;
            if (u < 0 || w < 0 || u + w > 1) continue;
            double s = den > 0 ? -1 : 1;
            (best, nx, ny, nz, any) = (t, kx * s, ky * s, kz * s, true);
        }
        return any ? (best, ((axes[0] * nx) + (axes[1] * ny) + (axes[2] * nz)).Normalized()) : null;
    }

    /// <summary>
    /// La caja de apuntar de [d] en el marco de la pieza (§2): de
    /// (lo) a (hi).
    /// </summary>
    public static (Vector3, Vector3) AimBox(PieceDef d)
    {
        var (lo, hi) = _modelAimBox(d);
        return (D.Also(lo, o12_ => { o12_.Scale(d.Scale); }), D.Also(hi, o13_ => { o13_.Scale(d.Scale); }));
    }

    /// <summary>La caja de apuntar en unidades de modelo (§3.1).</summary>
    public static (Vector3, Vector3) _modelAimBox(PieceDef d)
    {
        const double c = 0.4;
        const double l = 0.42;
        if (d.Layer == CellLayer.Roof)
        {
            // Los de 45° y las cumbreras son más altos (`construccion_v3.md`).
            // La cumbrera es solo el lomo: su caja empieza donde empieza ella.
            double low = d.Id switch
            {
                Pieces.CumbreraTablas or Pieces.CumbreraTejas => 0.2,
                Pieces.Cumbrera45Tablas or Pieces.Cumbrera45Tejas => 0.43,
                _ => -0.04,
            };
            return (Vector3.Create((-c) / 2L, l + low, ((-c) / 2L) - 0.07), Vector3.Create(c / 2L, l + System.Math.Max(0.3, d.ModelHeight), c / 2L));
        }
        if (d.IsPath)
        {
            return (Vector3.Create((-c) / 2L, -0.02, (-c) / 2L), Vector3.Create(c / 2L, 0.035, c / 2L));
        }
        return (((Vector3, Vector3))(d.Snap switch
        {
            var c14_ when c14_ == Snap.Cell => (Vector3.Create((-c) / 2L, 0.0, (-c) / 2L), Vector3.Create(c / 2L, ((double)(d.Walk switch
            {
                var c15_ when (c15_ == WalkShape.Block || c15_ == WalkShape.Stair) => l,
                var c16_ when c16_ == WalkShape.HalfBlock => l / 2L,
                _ => System.Math.Max(d.ModelHeight, 0.04),
            })), c / 2L)),
            var c18_ when c18_ == Snap.Edge => (d.Walk == WalkShape.Ladder) ? (Vector3.Create(-0.11, 0.0, 0.02), Vector3.Create(0.11, l, 0.08)) : (Vector3.Create((-c) / 2L, 0.0, -0.045), Vector3.Create(c / 2L, d.ModelHeight, 0.045)),
            _ => (Vector3.Create(-System.Math.Max(d.ModelRadius, 0.06), 0.0, -System.Math.Max(d.ModelRadius, 0.06)), Vector3.Create(System.Math.Max(d.ModelRadius, 0.06), System.Math.Max(d.ModelHeight, 0.05), System.Math.Max(d.ModelRadius, 0.06))),
        }));
    }

    /// <summary>
    /// Las formas [local] (`Obstacle.stride` números cada una, en el marco
    /// local) en el mundo con el marco [f].
    /// </summary>
    public static float[] CarrySolids(float[] local, BaseFrame f)
    {
        float[] @out = new float[local.Length];
        const long n = 9;
        for (long i = 0; i + n <= local.Length; i += n)
        {
            double x = (double)local[i];
            double y = (double)local[i + 1];
            double z = (double)local[i + 2];
            double ax = (double)local[i + 3];
            double ay = (double)local[i + 4];
            double az = (double)local[i + 5];
            @out[i] = (float)(f.Center.X + f.East.X * x + f.Up.X * y + f.North.X * z);
            @out[i + 1] = (float)(f.Center.Y + f.East.Y * x + f.Up.Y * y + f.North.Y * z);
            @out[i + 2] = (float)(f.Center.Z + f.East.Z * x + f.Up.Z * y + f.North.Z * z);
            @out[i + 3] = (float)(f.East.X * ax + f.Up.X * ay + f.North.X * az);
            @out[i + 4] = (float)(f.East.Y * ax + f.Up.Y * ay + f.North.Y * az);
            @out[i + 5] = (float)(f.East.Z * ax + f.Up.Z * ay + f.North.Z * az);
            @out[i + 6] = (float)((double)local[i + 6]);
            @out[i + 7] = (float)((double)local[i + 7]);
            @out[i + 8] = (float)((double)local[i + 8]);
        }
        return @out;
    }

    /// <summary>
    /// Formas sólidas de todas las piezas de [b] (`Obstacle`, §4). Las
    /// medidas de abajo van en unidades de modelo y se agrandan con la pieza
    /// (§3.1).
    ///
    /// [open]: las puertas abiertas (las demás, cerradas, tapan el hueco,
    /// §7.3). [groundAt]: el alto del terreno en el marco de la base; una
    /// cerca o puerta suelta que quede por encima del terreno choca hasta
    /// el suelo (en una loma la obra queda al nivel de su punto alto); una
    /// pared o ventana no (§2.4 de v3).
    /// </summary>
    public static float[] Solids(BuildBase b, IEnumerable<global::Worldloom.Features.Building.Domain.PieceRecord> pieces, DartSet<long> open = null, System.Func<double, double, double> groundAt = null)
    {
        open ??= new DartSet<long>();
        DartList<double> @out = new DartList<double>();
        WalkSurfaces walk = (groundAt is null) ? (WalkSurfaces)(null) : (WalkSurfaces)(new WalkSurfaces(D.Build(new DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>(), l20_ =>
        {
            foreach (var p in pieces)
            {
                if ((p.Def.Walk != WalkShape.None) && (!p.Def.IsPath))
                {
                    l20_.Add((H: p.H, Id: p.Id, Shape: p.Def.Walk, X: p.X, Yaw: p.Yaw, Z: p.Z));
                }
            }
        })));
        var f = b.Frame;
        double k = 1.0;
        // Una cápsula de modelo (centro, eje, radio, medio largo) al mundo.
        void obstacle(Vector3 center, Vector3 dir, double radius, double half)
        {
            new Obstacle(center, dir, radius * k, halfLength: half * k).WriteTo(@out);
        }
        void capsule(global::Worldloom.Features.Building.Domain.PieceRecord p, double along, double side, double y, double radius, double half, bool vertical = false)
        {
            var x = f.Direction(p.Yaw);
            var z = x.Cross(f.Up);
            z.Normalize();
            var @base = f.ToWorld(p.X, p.Z, p.H);
            var c = @base + (((x * along) + (z * side) + (f.Up * y)) * k);
            obstacle(c, vertical ? f.Up : x, radius, half);
        }
        // Las escaleras, por lugar: entre dos pegadas no hay baranda (una
        // escalinata ancha atrapaba al que subía por la junta).
        string spot(double x, double z, double h)
        {
            return $"{D.Round((x * 20L))} {D.Round((z * 20L))} {D.Round((h * 20L))}";
        }
        var stairs = D.Build(new DartSet<string>(), l21_ =>
        {
            foreach (var p in pieces)
            {
                if (p.Def.Walk == WalkShape.Stair)
                {
                    l21_.Add(spot(p.X, p.Z, p.H));
                }
            }
        });
        foreach (var p in pieces)
        {
            var d = p.Def;
            // Las escaleras chocan por el costado y por detrás, bajo la rampa
            // (§7.1). Los pisos altos y techos, por abajo, los cuida
            // `WalkSurfaces.headroom` (unas varas aquí empujaban de costado a
            // las monturas que pasaban por debajo).
            if (d.Walk == WalkShape.Stair)
            {
                const double c = 0.7;
                double x = System.Math.Cos(p.Yaw);
                double z = System.Math.Sin(p.Yaw);
                bool open2(double s)
                {
                    return !stairs.Contains(spot(p.X + x * s * c, p.Z + z * s * c, p.H));
                }
                _stairSides(@out, f, p, left: open2(-1.0), right: open2(1.0));
            }
            if (!d.Solid)
            {
                continue;
            }
            k = d.Scale;
            long from = @out.Length;
            // Pared con huecos (`construccion_v3.md` §5): una cápsula por cada
            // tramo con material de cada fila; por los huecos se pasa.
            long holes = WallHoles.Holes(p.Mask);
            if ((holes != 0) && WallHoles.CanHole(d.Id))
            {
                long rows = WallHoles.RowsOf(d.Id);
                const double cw = 0.1;
                const double ch = 0.105;
                const double half = 0.2;
                for (long r = 0; r < rows; r++)
                {
                    long c = 0;
                    while (c < WallHoles.Cols)
                    {
                        if ((holes & WallHoles.Bit(r, c)) != 0)
                        {
                            c++;
                            continue;
                        }
                        long c0 = c;
                        while (c < WallHoles.Cols && ((holes & WallHoles.Bit(r, c)) == 0))
                        {
                            c++;
                        }
                        double x0 = (-half) + c0 * cw;
                        double x1 = (-half) + c * cw;
                        capsule(p, (x0 + x1) / 2L, 0.0, (r + 0.5) * ch, 0.05, System.Math.Max(0.0, ((x1 - x0) / 2L) - 0.04));
                    }
                }
                // Sin faldón hasta el suelo (§2.4 de v3): la pared suelta choca
                // solo donde se ve.
                continue;
            }
            switch (d.Id)
            {
                case var c22_ when (((c22_ == Pieces.Pared || c22_ == Pieces.ParedPiedra) || c22_ == Pieces.Ventana) || c22_ == Pieces.Hastial):
                    // Hasta arriba (0,40 de modelo): una montura no la salta.
                    foreach (double y in DartList<double>.Of(new double[] { 0.09, 0.27, 0.40 }))
                    {
                        capsule(p, 0.0, 0.0, y, 0.05, 0.16);
                    }
                    break;
                case var c23_ when c23_ == Pieces.PuertaRedonda:
                    // El hueco redondo llega a ±0,15 de modelo: los costados, afuera.
                    foreach (double s3 in DartList<double>.Of(new double[] { -1.0, 1.0 }))
                    {
                        foreach (double y in DartList<double>.Of(new double[] { 0.09, 0.27 }))
                        {
                            capsule(p, s3 * 0.185, 0.0, y, 0.02, 0.01);
                        }
                    }
                    if (!open.Contains(p.Id))
                    {
                        foreach (double y in DartList<double>.Of(new double[] { 0.09, 0.27 }))
                        {
                            capsule(p, 0.0, 0.0, y, 0.04, 0.15);
                        }
                    }
                    break;
                case var c24_ when c24_ == Pieces.Arco:
                    foreach (double s3 in DartList<double>.Of(new double[] { -1.0, 1.0 }))
                    {
                        foreach (double y in DartList<double>.Of(new double[] { 0.09, 0.27 }))
                        {
                            capsule(p, s3 * 0.16, 0.0, y, 0.04, 0.02);
                        }
                    }
                    break;
                case var c25_ when c25_ == Pieces.EscaleraMano:
                    capsule(p, 0.0, 0.03, 0.2, 0.025, 0.18, vertical: true);
                    break;
                case var c26_ when (((((c26_ == Pieces.Puerta || c26_ == Pieces.MarcoPuertaPiedra) || c26_ == Pieces.MarcoPuertaLadrillo) || c26_ == Pieces.MarcoPuertaAdobe) || c26_ == Pieces.MarcoPuertaSillar) || c26_ == Pieces.MarcoPuertaTroncos):
                    foreach (double s3 in DartList<double>.Of(new double[] { -1.0, 1.0 }))
                    {
                        foreach (double y in DartList<double>.Of(new double[] { 0.09, 0.27 }))
                        {
                            capsule(p, s3 * 0.155, 0.0, y, 0.045, 0.012);
                        }
                    }
                    // El dintel, a lo ancho (el que pasa no llega).
                    capsule(p, 0.0, 0.0, 0.40, 0.05, 0.16);
                    // Cerrada, la hoja tapa el hueco (§7.3).
                    if (!open.Contains(p.Id))
                    {
                        foreach (double y in DartList<double>.Of(new double[] { 0.09, 0.27 }))
                        {
                            capsule(p, 0.0, 0.0, y, 0.045, PieceMeshes.DoorOpen);
                        }
                    }
                    break;
                case var c27_ when c27_ == Pieces.Cerca:
                    capsule(p, 0.0, 0.0, 0.1, 0.035, 0.17);
                    break;
                case var c28_ when c28_ == Pieces.Establo:
                    const double s = 0.8;
                    foreach (double y in DartList<double>.Of(new double[] { 0.08, 0.24 }))
                    {
                        capsule(p, 0.0, (-s) + 0.03, y, 0.04, s - 0.04);
                    }
                    foreach (double x in DartList<double>.Of(new double[] { (-s) + 0.03, s - 0.03 }))
                    {
                        // Lados: a lo largo de z.
                        var dir = f.Direction(p.Yaw + 1.5707963267948966);
                        var @base = f.ToWorld(p.X, p.Z, p.H) + (((f.Direction(p.Yaw) * x) + (f.Up * 0.12)) * k);
                        obstacle(@base, dir, 0.05, s - 0.04);
                    }
                    // El comedero de adelante (`granja.md` §6.1); el heno se pisa.
                    capsule(p, 0.0, s - 0.17, 0.05, 0.07, 0.23);
                    break;
                case var c29_ when c29_ == Pieces.Corral:
                    // Cuatro lados de cerca; al frente (+z), el hueco de la
                    // tranquera (`granja.md` §6).
                    const double s2 = 0.77;
                    const double g = 0.2;
                    capsule(p, 0.0, -s2, 0.1, 0.035, s2);
                    foreach (double x in DartList<double>.Of(new double[] { -s2, s2 }))
                    {
                        var dir = f.Direction(p.Yaw + 1.5707963267948966);
                        var c = f.ToWorld(p.X, p.Z, p.H) + (((f.Direction(p.Yaw) * x) + (f.Up * 0.1)) * k);
                        obstacle(c, dir, 0.035, s2);
                    }
                    foreach (double sx in DartList<double>.Of(new double[] { -1.0, 1.0 }))
                    {
                        capsule(p, (sx * (s2 + g)) / 2L, s2, 0.1, 0.035, (s2 - g) / 2L);
                    }
                    // Comedero y bebedero al fondo (`granja.md` §6.1).
                    capsule(p, (-s2) + 0.23, (-s2) + 0.115, 0.045, 0.065, 0.105);
                    capsule(p, s2 - 0.21, (-s2) + 0.105, 0.04, 0.055, 0.095);
                    break;
                case var c30_ when c30_ == Pieces.CimientoPiedra:
                    // Cuatro costados del pie del piso hasta el terreno (§2.1 v3).
                    double down2 = PillarDepth.DepthOf(p.Mask) / k;
                    for (double y = 0.3; y > (-down2); y -= 0.2)
                    {
                        foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
                        {
                            capsule(p, 0.0, side * 0.15, y, 0.05, 0.15);
                            var dir = f.Direction(p.Yaw + 1.5707963267948966);
                            var c = f.ToWorld(p.X, p.Z, p.H) + (((f.Direction(p.Yaw) * (side * 0.15)) + (f.Up * y)) * k);
                            obstacle(c, dir, 0.05, 0.15);
                        }
                    }
                    break;
                case var c31_ when ((d.Walk == WalkShape.Block) || (d.Walk == WalkShape.HalfBlock)):
                    // Cuatro costados bajos: no se atraviesa; se sube por arriba (o
                    // por escalera: desde §3.1 un medio bloque ya no es un escalón).
                    DartList<double> ys = (d.Walk == WalkShape.Block) ? DartList<double>.Of(new double[] { 0.1, 0.3 }) : DartList<double>.Of(new double[] { 0.1 });
                    foreach (double y in ys)
                    {
                        foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
                        {
                            capsule(p, 0.0, side * 0.15, y, 0.05, 0.15);
                            var dir = f.Direction(p.Yaw + 1.5707963267948966);
                            var c = f.ToWorld(p.X, p.Z, p.H) + (((f.Direction(p.Yaw) * (side * 0.15)) + (f.Up * y)) * k);
                            obstacle(c, dir, 0.05, 0.15);
                        }
                    }
                    break;
                case var c32_ when (d.Walk == WalkShape.Stair):
                    break;
                case var c33_ when (c33_ == Pieces.PilarPiedra || c33_ == Pieces.PiloteTronco):
                    // De la basa (en el terreno) al capitel (§2.1 v3).
                    double down = PillarDepth.DepthOf(p.Mask) / k;
                    double top = d.ModelHeight;
                    capsule(p, 0.0, 0.0, (top - down) / 2L, d.ModelRadius, D.Clamp((double)(((top + down) / 2L) - d.ModelRadius), 0.0, 2.0), vertical: true);
                    break;
                case var c34_ when (d.Layer == CellLayer.Diagonal):
                    // Pared diagonal (v3): a lo largo de su x, de esquina a esquina.
                    for (double y = 0.09; y < d.ModelHeight; y += 0.18)
                    {
                        capsule(p, 0.0, 0.0, y, 0.05, 0.27);
                    }
                    break;
                case var c35_ when (d.Snap == Snap.Edge):
                    // Paredes, ventanas y vallas de v2: según su alto.
                    for (double y = 0.09; y < d.ModelHeight; y += 0.18)
                    {
                        capsule(p, 0.0, 0.0, y, 0.05, 0.16);
                    }
                    break;
                default:
                    capsule(p, 0.0, 0.0, d.ModelHeight / 2L, d.ModelRadius, D.Clamp((double)((d.ModelHeight / 2L) - d.ModelRadius), 0.0, 1.0), vertical: true);
                    break;
            }
            // Las cercas y puertas sueltas bajan su choque hasta el suelo (la
            // puerta, a los lados y con la hoja cerrada: abierta se pasa); las
            // paredes y ventanas, no (§2.4 de v3: la pared alta tapaba la
            // puerta de abajo).
            if ((walk is not null) && (groundAt is not null) && (d.Snap == Snap.Edge) && (!BuildGrid.IsBeam(d)) && (!_tallGables.Contains(d.Id)) && ((!WallJoints.Stacks(d.Id)) || (d.Use == PieceUse.Door)))
            {
                _skirt(@out, from, f, p, walk, groundAt);
            }
        }
        return DartTyped.Float32ListFromList(@out);
    }

    /// <summary>
    /// Lo que solo chocan las criaturas (`criaturas.md` §4.7.5): los pisos
    /// altos (más de medio nivel sobre la base) y los faldones de techo,
    /// como una losa de 3 cápsulas acostadas de lado a lado de su celda,
    /// con la cara de arriba en su tapa. El jinete no las ve: se pisan
    /// (`WalkSurfaces`) y por debajo las cuida `headroom`.
    /// </summary>
    public static float[] CreatureSolids(BuildBase b, IEnumerable<global::Worldloom.Features.Building.Domain.PieceRecord> pieces)
    {
        DartList<double> @out = new DartList<double>();
        var f = b.Frame;
        const double r = 0.1;
        const double c = 0.7;
        const double half = 0.35;
        foreach (var p in pieces)
        {
            var shape = p.Def.Walk;
            bool roof = shape.IsRoof;
            if ((shape != WalkShape.Slab) && (!roof))
            {
                continue;
            }
            if ((!roof) && p.H < BaseRules.WallHeight * 0.5)
            {
                continue;
            }
            (double H, long Id, WalkShape Shape, double X, double Yaw, double Z) w = (H: p.H, Id: p.Id, Shape: shape, X: p.X, Yaw: p.Yaw, Z: p.Z);
            foreach (double lz in DartList<double>.Unmodifiable(new double[] { (-c) / 3L, 0.0, c / 3L }))
            {
                // La tapa de la fila (en el plano de la base) en su centro.
                double cs = System.Math.Cos(p.Yaw);
                double sn = System.Math.Sin(p.Yaw);
                double? top = WalkSurfaces.TopOf(w, p.X - lz * sn, p.Z + lz * cs);
                if (top is null)
                {
                    continue;
                }
                _segment(@out, f, p, (-half) + r, lz, half - r, lz, top.Value - p.H - r, r);
            }
        }
        return DartTyped.Float32ListFromList(@out);
    }

    /// <summary>
    /// Una cápsula entre dos puntos del marco de [p] (x a lo ancho, z a lo
    /// largo, como `WalkSurfaces.local`) a la altura [y] sobre su pie, en
    /// unidades del mundo.
    /// </summary>
    public static void _segment(DartList<double> @out, BaseFrame f, global::Worldloom.Features.Building.Domain.PieceRecord p, double x0, double z0, double x1, double z1, double y, double r)
    {
        double c = System.Math.Cos(p.Yaw);
        double s = System.Math.Sin(p.Yaw);
        Vector3 at(double lx, double lz)
        {
            return f.ToWorld(p.X + lx * c - lz * s, p.Z + lx * s + lz * c, p.H + y);
        }
        var a = at(x0, z0);
        var b = at(x1, z1);
        var dir = b - a;
        double len = dir.Length;
        new Obstacle((a + b) * 0.5, dir / len, r, halfLength: len / 2L).WriteTo(@out);
    }

    /// <summary>
    /// Una cerca o puerta suelta (sin piso a ningún lado) más alta que el
    /// terreno (las paredes y ventanas ya no, §2.4 de v3): sus cápsulas más bajas se repiten hacia abajo hasta
    /// el suelo, para no pasar por debajo (§7.2). Con piso a un lado (casa,
    /// balcón) no: debajo ya hay cimiento o se puede pasar.
    /// </summary>
    public static void _skirt(DartList<double> @out, long from, BaseFrame f, global::Worldloom.Features.Building.Domain.PieceRecord p, WalkSurfaces walk, System.Func<double, double, double> groundAt)
    {
        if (@out.Length <= from)
        {
            return;
        }
        double ax = System.Math.Cos(p.Yaw);
        double az = System.Math.Sin(p.Yaw);
        double nx = -az;
        double nz = ax;
        const double side = 0.15;
        foreach (double s in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            double? top = walk.FloorAt(p.X + nx * side * s, p.Z + nz * side * s, p.H);
            if ((top is not null) && top.Value > p.H - 0.1)
            {
                return;
            }
        }
        // El terreno más bajo a lo largo de todo el tramo (hasta las uniones)
        // y hasta donde llegan las patas de una montura (0,4 u a cada lado).
        double ground = DartDouble.Infinity;
        double half = BaseRules.Cell / 2L;
        foreach (double d in DartList<double>.Of(new double[] { -0.4, -0.15, 0.0, 0.15, 0.4 }))
        {
            for (long k = -2; k <= 2; k++)
            {
                double a = (half * k) / 2L;
                ground = System.Math.Min(ground, groundAt(p.X + nx * d + ax * a, p.Z + nz * d + az * a));
            }
        }
        double gap = p.H - ground;
        if ((!(gap > 0.05)) || gap > 3L * BuildGrid.Level)
        {
            return;
        }
        // Las cápsulas de la fila más baja (por su alto sobre la pieza).
        var @base = f.ToWorld(p.X, p.Z, p.H);
        double yOf(long i)
        {
            return (Vector3.Create(@out[i], @out[i + 1], @out[i + 2]) - @base).Dot(f.Up);
        }
        double low = DartDouble.Infinity;
        for (long i = from; i < @out.Length; i += Obstacle.Stride)
        {
            low = System.Math.Min(low, yOf(i));
        }
        var row = D.Build(new DartList<DartList<double>>(), l36_ =>
        {
            for (long i = from; i < @out.Length; i += Obstacle.Stride)
            {
                if (yOf(i) < low + 0.02)
                {
                    l36_.Add(@out.Sublist(i, i + Obstacle.Stride));
                }
            }
        });
        const double step = 0.25;
        for (double y = low - step; y > (-gap) - step + 0.12; y -= step)
        {
            double dy = System.Math.Max(y, (-gap) + 0.12) - low;
            foreach (var o in row)
            {
                var o37_ = @out;
                o37_.AddAll(DartList<double>.Of(new double[] { o[0] + f.Up.X * dy, o[1] + f.Up.Y * dy, o[2] + f.Up.Z * dy }));
                o37_.AddAll(o.Sublist(3L));
            }
        }
    }

    /// <summary>
    /// La escalera (rampa de −z a +z): en cada costado, dos varas bajas (a
    /// 0,02 u y a 0,2 u) desde donde la rampa ya no se sube de un paso hasta
    /// la punta, y una atrás, bajo la punta. Las de los costados van 0,075
    /// u por fuera del borde: las patas de una montura más ancha que la
    /// escalera (radio 0,36) no las tocan al subir (§7.3); el que viene de
    /// costado por el suelo, sí, y no se resbala hasta el pie de la rampa.
    /// </summary>
    public static void _stairSides(DartList<double> @out, BaseFrame f, global::Worldloom.Features.Building.Domain.PieceRecord p, bool left = true, bool right = true)
    {
        const double half = 0.35;
        const double r = 0.06;
        const double c = 0.7;
        const double level = 0.735;
        // Donde la rampa (`WalkSurfaces`) pasa de un escalón (0,22) menos 0,05.
        const double from = -0.19761904761904758;
        const double end = 0.29;
        const double rim = 0.425;
        foreach (double side in D.Build(new DartList<double>(), l38_ =>
        {
            if (left)
            {
                l38_.Add(-1.0);
            }
            if (right)
            {
                l38_.Add(1.0);
            }
        }))
        {
            double x = side * rim;
            foreach (double y in DartList<double>.Of(new double[] { 0.02, 0.2 }))
            {
                _segment(@out, f, p, x, from, x, end, y, r);
            }
        }
        // Atrás, una sola y baja: una a 0,3 u la alcanzaban las patas de la
        // montura que sube.
        _segment(@out, f, p, -rim, end, rim, end, 0.1, r);
    }
}
