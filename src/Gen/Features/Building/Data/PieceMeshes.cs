// Traducido de features/building/data/piece_meshes.dart.
#nullable disable
namespace Worldloom.Features.Building.Data;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Las mallas de las piezas (`construccion.md` §4, §11), en el marco de la
/// pieza: x a lo largo (este con giro 0), y arriba, z de frente; el origen
/// es el punto del suelo bajo su centro. Facetadas y pintadas con las
/// marcas de `scenery.fmat`: madera = corteza (veta), piedra = piedra
/// (vetas y musgo), paja = corteza dorada, el resto color liso.
/// </summary>
public static partial class PieceMeshes
{
    // Las mallas se arman en unidades de modelo y se agrandan al final
    // (`construccion.md` §3.1).
    public const double _c = 0.4;
    // Las mallas se arman en unidades de modelo y se agrandan al final
    // (`construccion.md` §3.1).
    public const double _h = 0.42;
    /// <summary>Bajo tierra, para que en pendientes suaves no se vean huecos.</summary>
    public const double Skirt = 0.15;
    public static readonly Vector3 _wood = Vector3.Create(0.66, 0.46, 0.28);
    public static readonly Vector3 _woodLight = Vector3.Create(0.78, 0.58, 0.36);
    public static readonly Vector3 _woodDark = Vector3.Create(0.45, 0.3, 0.18);
    public static readonly Vector3 _stone = Vector3.Create(0.66, 0.64, 0.58);
    public static readonly Vector3 _straw = Vector3.Create(0.86, 0.72, 0.4);
    public static readonly Vector3 _strawDark = Vector3.Create(0.7, 0.55, 0.28);
    public static readonly Vector3 _shutter = Vector3.Create(0.36, 0.55, 0.52);
    public static readonly Vector3 _iron = Vector3.Create(0.28, 0.27, 0.3);
    public static readonly Vector3 _clay = Vector3.Create(0.78, 0.45, 0.3);
    public static readonly Vector3 _soil = Vector3.Create(0.3, 0.2, 0.13);
    public static readonly Vector3 _glow = Vector3.Create(1.0, 0.86, 0.5);
    public static readonly Vector3 _cloth = Vector3.Create(0.82, 0.36, 0.3);
    /// <summary>Cobre nuevo y con verdín (`construccion.md` §5.4).</summary>
    public static readonly Vector3 _copper = Vector3.Create(0.78, 0.42, 0.2);
    public static readonly Vector3 _verdigris = Vector3.Create(0.36, 0.62, 0.52);
    /// <summary>Medio hueco de la puerta de madera (modelo).</summary>
    public const double DoorOpen = 0.11;
    /// <summary>Cuánto gira la hoja abierta (radianes).</summary>
    public const double LeafOpen = 1.45;
    /// <summary>Mitad del hueco de la tranquera del corral (al frente, +z).</summary>
    public const double PenGate = 0.2;
    /// <summary>Alto de la flecha de la veleta (modelo).</summary>
    public const double VaneHeight = 0.405;

    /// <summary>La malla simple de lejos (`construccion.md` §13) de la pieza [id].</summary>
    public static MeshArraysOfMeshArrays Lod(string id)
    {
        return _scaled(PieceMeshesLib._lodOf(Model(id), (Pieces.Of(id) is { } t1_ ? t1_.Walk : default(WalkShape)) ?? WalkShape.None), id);
    }

    /// <summary>La pieza [id] en el mundo: la de modelo agrandada (§3.1).</summary>
    public static MeshArraysOfMeshArrays Build(string id)
    {
        return _scaled(Model(id), id);
    }

    public static MeshArraysOfMeshArrays _scaled(MeshArraysOfMeshArrays m, string id)
    {
        double s = (Pieces.Of(id) is { } t2_ ? ((double?)t2_.Scale) : default(double?)) ?? 1.0;
        if (s == 1)
        {
            return m;
        }
        float[] pos = DartTyped.Float32ListFromList(m.Positions);
        for (long i = 0; i < pos.Length; i++)
        {
            pos[i] = (float)((double)pos[i] * s);
        }
        return new MeshArraysOfMeshArrays(pos, m.Normals, m.Colors, m.Uvs, m.Indices);
    }

    /// <summary>
    /// La pieza [id] en unidades de modelo (celda 0,4, nivel 0,42).
    ///
    /// [joints]: las uniones con paredes apiladas (`WallJoints`, §2.4 de
    /// v3): sin viga arriba o sin solera abajo.
    /// </summary>
    public static MeshArraysOfMeshArrays Model(string id, long joints = 0)
    {
        var b = new MeshBuilder();
        switch (id)
        {
            case var c3_ when c3_ == Pieces.Suelo:
                _floor(b, stone: false);
                break;
            case var c4_ when c4_ == Pieces.SueloPiedra:
                _floor(b, stone: true);
                break;
            case var c5_ when c5_ == Pieces.Pared:
                _wall(b, joints: joints);
                break;
            case var c6_ when c6_ == Pieces.ParedPiedra:
                _stoneWall(b);
                break;
            case var c7_ when c7_ == Pieces.Ventana:
                _window(b, joints: joints);
                break;
            case var c8_ when c8_ == Pieces.Puerta:
                _door(b, joints: joints);
                break;
            case var c9_ when c9_ == Pieces.Techo:
                _roof(b);
                break;
            case var c10_ when c10_ == Pieces.Cerca:
                _fence(b);
                break;
            case var c11_ when c11_ == Pieces.Establo:
                _stable(b);
                break;
            case var c12_ when c12_ == Pieces.Nido:
                _nest(b);
                break;
            case var c13_ when c13_ == Pieces.Mesa:
                // Con herramientas y virutas (`estaciones.md` §3).
                PieceMeshesLib._stWorkbench(b);
                break;
            case var c14_ when c14_ == Pieces.Cofre:
                _chest(b);
                break;
            case var c15_ when c15_ == Pieces.Maceta:
                _pot(b);
                break;
            case var c16_ when c16_ == Pieces.Farol:
                _lantern(b);
                break;
            case var c17_ when c17_ == Pieces.FarolCobre:
                _copperLantern(b);
                break;
            case var c18_ when c18_ == Pieces.VeletaCobre:
                _vaneMast(b);
                break;
            case var c19_ when c19_ == Pieces.Altar:
                _altar(b);
                break;
            case var c20_ when c20_ == Pieces.Hastial:
                _gable(b);
                break;
            case var c21_ when c21_ == Pieces.Corral:
                _pen(b);
                break;
            default:
                PieceMeshesLib._buildV2(b, id, joints: joints);
                break;
        }
        return b.Build();
    }

    // ── Piezas ─────────────────────────────────────────────────────────
    public static void _floor(MeshBuilder b, bool stone)
    {
        const double half = 0.2;
        const double top = 0.03;
        if (stone)
        {
            // Mortero hundido y losas irregulares encima (§15).
            Box(b, Vector3.Create(-half, -Skirt, -half), Vector3.Create(half, top - 0.012, half), _stone * 0.62, SurfaceMark.Stone);
            var cuts = DartList<DartList<double>>.Unmodifiable(new DartList<double>[]
            {
                DartList<double>.Unmodifiable(new double[] { -0.2, -0.2, -0.04, 0.02 }),
                DartList<double>.Unmodifiable(new double[] { -0.04, -0.2, 0.2, -0.06 }),
                DartList<double>.Unmodifiable(new double[] { -0.2, 0.02, -0.06, 0.2 }),
                DartList<double>.Unmodifiable(new double[] { -0.06, -0.06, 0.08, 0.2 }),
                DartList<double>.Unmodifiable(new double[] { 0.08, -0.06, 0.2, 0.2 }),
            });
            for (long k = 0; k < cuts.Length; k++)
            {
                var q = cuts[k];
                _rough(b, Vector3.Create(q[0] + 0.006, 0.0, q[1] + 0.006), Vector3.Create(q[2] - 0.006, top - 0.004 * (D.Mod(k, 3)), q[3] - 0.006), _stone * (0.9 + 0.06 * (D.Mod(k, 3))), SurfaceMark.Stone, 31 + k, jitter: 0.22, keepBottom: true);
            }
            return;
        }
        // Vigas debajo y tablas a lo largo de x con las juntas salteadas.
        Box(b, Vector3.Create(-half, -Skirt, (-half) + 0.02), Vector3.Create(half, 0.0, (-half) + 0.06), _woodDark, SurfaceMark.Bark);
        Box(b, Vector3.Create(-half, -Skirt, half - 0.06), Vector3.Create(half, 0.0, half - 0.02), _woodDark, SurfaceMark.Bark);
        // El forro: entre tabla y tabla no se ve para el otro lado.
        Box(b, Vector3.Create(-half, 0.006, -half), Vector3.Create(half, 0.014, half), _woodDark * 0.8, SurfaceMark.Bark);
        const long n = 5;
        for (long k = 0; k < n; k++)
        {
            double z0 = (-half) + ((k * _c) / n) + 0.003;
            double z1 = z0 + (_c / n) - 0.006;
            double cut = (-0.12) + 0.24 * _hash(k, 7L);
            double t = top - 0.004 * (D.Mod(k, 2));
            foreach (var it22_ in DartList<(double, double, long)>.Of(new (double, double, long)[]
            {
                (-half, cut - 0.003, 0L),
                (cut + 0.003, half, 1L),
            }))
            {
                double x0 = it22_.Item1;
                double x1 = it22_.Item2;
                long seg = it22_.Item3;
                _rough(b, Vector3.Create(x0, 0.0, z0), Vector3.Create(x1, t, z1), _plankTint(k * 2 + seg), SurfaceMark.Bark, k * 2 + seg, jitter: 0.08, keepBottom: true);
            }
        }
    }

    /// <summary>Un poste de tronco: prisma de 6 caras, más fino arriba (§15).</summary>
    public static void _post(MeshBuilder b, double x, double z, double top, double w = 0.028, Vector3 color = null, bool pointed = false, double bottom = -0.15)
    {
        var col = color ?? _woodDark;
        var b2 = new MeshBuilder();
        _cylinder(b2, w * 1.1, w * 0.92, bottom, top, 6L, col, SurfaceMark.Bark);
        if (pointed)
        {
            for (long k = 0; k < 6; k++)
            {
                double a0 = (k * System.Math.PI) / 3L;
                double a1 = ((k + 1) * System.Math.PI) / 3L;
                var p0 = Vector3.Create(System.Math.Cos(a0) * w * 0.92, top, System.Math.Sin(a0) * w * 0.92);
                var p1 = Vector3.Create(System.Math.Cos(a1) * w * 0.92, top, System.Math.Sin(a1) * w * 0.92);
                _triOut(b2, p0, p1, Vector3.Create(0.0, top + w * 1.6, 0.0), Vector3.Create(0.0, top, 0.0), col * 1.08, SurfaceMark.Bark);
            }
        }
        _appendTransformed(b, b2.Build(), Matrix4.TranslationValues(x, 0.0, z));
    }

    /// <summary>
    /// Tablas horizontales de [y0] a [y1]: cada una apenas torcida, de
    /// tono distinto (§15).
    /// </summary>
    public static void _planks(MeshBuilder b, double x0, double x1, double y0, double y1, double t = 0.022, long seed = 0)
    {
        const long rows = 5;
        double dy = (y1 - y0) / rows;
        // El forro: por las juntas no se ve para el otro lado.
        Box(b, Vector3.Create(x0, y0, -0.004), Vector3.Create(x1, y1, 0.004), _woodDark * 0.8, SurfaceMark.Bark);
        for (long k = 0; k < rows; k++)
        {
            double ya = y0 + k * dy;
            double yb = ya + dy - 0.005;
            double off = (D.IsEven(k) ? 0.003 : -0.003);
            _rough(b, Vector3.Create(x0, ya, (-t) + off), Vector3.Create(x1, yb, t + off), _plankTint(k + seed * 5), SurfaceMark.Bark, k + seed * 5, jitter: 0.1);
        }
    }

    /// <summary>Tono de la tabla [k]: entre madera clara y oscura, sin repetirse.</summary>
    public static Vector3 _plankTint(long k)
    {
        double h = _hash(k, 3L);
        return (_wood * (1L - h) * 0.9) + (_woodLight * h * 0.9) + (_woodDark * 0.1);
    }

    /// <summary>
    /// La pared de tablas. Sin faldón bajo el pie (§2.4 de v3); la solera
    /// y la viga solo donde no hay otra pared apilada ([joints]).
    /// </summary>
    public static void _wall(MeshBuilder b, long joints = 0)
    {
        const double half = 0.2;
        bool below = (joints & WallJoints.Below) != 0;
        bool above = (joints & WallJoints.Above) != 0;
        if (!below)
        {
            _sill(b, -half, half);
        }
        _planks(b, (-half) + 0.02, half - 0.02, below ? 0.0 : 0.02, above ? _h : _h - 0.03);
        _post(b, -half, 0.0, _h, bottom: 0.0);
        _post(b, half, 0.0, _h, bottom: 0.0);
        if (!above)
        {
            _beam(b);
        }
    }

    /// <summary>La solera de una pared de madera, de [x0] a [x1], sobre su pie.</summary>
    public static void _sill(MeshBuilder b, double x0, double x1)
    {
        Box(b, Vector3.Create(x0, 0.0, -0.03), Vector3.Create(x1, 0.02, 0.03), _woodDark, SurfaceMark.Bark);
    }

    /// <summary>La viga de arriba de una pared de madera de un nivel.</summary>
    public static void _beam(MeshBuilder b)
    {
        const double half = 0.2;
        Box(b, Vector3.Create((-half) - 0.01, _h - 0.035, -0.032), Vector3.Create(half + 0.01, _h, 0.032), _woodDark, SurfaceMark.Bark);
    }

    public static void _stoneWall(MeshBuilder b)
    {
        const double half = 0.2;
        const long rows = 5;
        const double t = 0.034;
        // Mortero hundido y piedras irregulares por hileras (§15).
        Box(b, Vector3.Create(-half, 0.0, (-t) + 0.006), Vector3.Create(half, _h - 0.01, t - 0.006), _stone * 0.58, SurfaceMark.Stone);
        double dy = _h / rows;
        for (long k = 0; k < rows; k++)
        {
            double ya = k * dy;
            double yb = ya + dy - 0.006;
            // 3 o 4 piedras por hilera, de largos distintos y juntas salteadas.
            long n = 3 + (D.Mod(k, 2));
            var cuts = DartList<double>.Of(new double[] { -half });
            for (long i = 1; i < n; i++)
            {
                cuts.Add((-half) + ((_c * (i + (_hash(k * 7 + i, 5L) - 0.5) * 0.5)) / n));
            }
            cuts.Add(half);
            for (long i = 0; i < n; i++)
            {
                double sh = 0.86 + 0.16 * _hash(k * 11 + i, 9L);
                _rough(b, Vector3.Create(cuts[i] + 0.004, ya, -t), Vector3.Create(cuts[i + 1] - 0.004, yb, t), _stone * sh, SurfaceMark.Stone, k * 13 + i, jitter: 0.2);
            }
        }
    }

    public static void _window(MeshBuilder b, long joints = 0)
    {
        const double half = 0.2;
        const double lo = 0.16;
        const double hi = 0.33;
        const double side = 0.09;
        bool below = (joints & WallJoints.Below) != 0;
        bool above = (joints & WallJoints.Above) != 0;
        if (!below)
        {
            _sill(b, -half, half);
        }
        _planks(b, (-half) + 0.02, half - 0.02, below ? 0.0 : 0.02, lo, seed: 1L);
        _planks(b, (-half) + 0.02, half - 0.02, hi, above ? _h : _h - 0.03, seed: 2L);
        _planks(b, (-half) + 0.02, -side, lo, hi, seed: 3L);
        _planks(b, side, half - 0.02, lo, hi, seed: 4L);
        // Marco y cruz del vidrio (abierto: se ve adentro).
        Box(b, Vector3.Create(-side, lo - 0.012, -0.034), Vector3.Create(side, lo, 0.034), _woodLight, SurfaceMark.Bark);
        Box(b, Vector3.Create(-0.006, lo, -0.008), Vector3.Create(0.006, hi, 0.008), _woodDark, SurfaceMark.Bark);
        Box(b, Vector3.Create(-side, ((lo + hi) / 2L) - 0.006, -0.008), Vector3.Create(side, ((lo + hi) / 2L) + 0.006, 0.008), _woodDark, SurfaceMark.Bark);
        // Postigos abiertos a los lados.
        foreach (double s in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            double x0 = s * (side + 0.002);
            double x1 = s * (side + 0.07);
            Box(b, Vector3.Create(System.Math.Min(x0, x1), lo, 0.03), Vector3.Create(System.Math.Max(x0, x1), hi, 0.042), _shutter, SurfaceMark.Plain);
        }
        _post(b, -half, 0.0, _h, bottom: 0.0);
        _post(b, half, 0.0, _h, bottom: 0.0);
        if (!above)
        {
            _beam(b);
        }
    }

    public static void _door(MeshBuilder b, long joints = 0)
    {
        const double half = 0.2;
        const double open = 0.11;
        const double top = 0.32;
        bool below = (joints & WallJoints.Below) != 0;
        bool above = (joints & WallJoints.Above) != 0;
        if (!below)
        {
            _sill(b, -half, -open);
            _sill(b, open, half);
        }
        double y0 = below ? 0.0 : 0.02;
        double y1 = above ? _h : _h - 0.03;
        _planks(b, (-half) + 0.02, -open, y0, y1);
        _planks(b, open, half - 0.02, y0, y1);
        _planks(b, -open, open, top, y1);
        _post(b, -open, 0.0, top, w: 0.016, color: _woodLight, bottom: 0.0);
        _post(b, open, 0.0, top, w: 0.016, color: _woodLight, bottom: 0.0);
        _post(b, -half, 0.0, _h, bottom: 0.0);
        _post(b, half, 0.0, _h, bottom: 0.0);
        if (!above)
        {
            _beam(b);
        }
        // La hoja va aparte ([doorLeaf]): se abre y se cierra (§7.3).
    }

    /// <summary>
    /// La hoja de la puerta (de [Pieces.puerta]): bisagra en el origen, a
    /// lo largo de +x, en unidades de modelo.
    /// </summary>
    public static MeshBuilder _doorPanel()
    {
        const double open = 0.11;
        const double top = 0.32;
        var panel = new MeshBuilder();
        Box(panel, Vector3.Create(0.0, 0.005, -0.009), Vector3.Create(2L * open - 0.01, top - 0.006, 0.009), (_cloth * 0.55) + (_wood * 0.5), SurfaceMark.Plain);
        Box(panel, Vector3.Create(2L * open - 0.04, 0.15, 0.009), Vector3.Create(2L * open - 0.028, 0.17, 0.018), _iron, SurfaceMark.Plain);
        return panel;
    }

    /// <summary>
    /// La hoja de una puerta (`construccion.md` §7.3), en unidades de
    /// modelo: se dibuja con [leafPose] sobre la matriz de la pieza.
    /// </summary>
    public static MeshArraysOfMeshArrays DoorLeaf(string id)
    {
        return ((MeshArraysOfMeshArrays)(id switch
        {
            var c23_ when c23_ == Pieces.PuertaRedonda => PieceMeshesLib.V2RoundDoorLeaf().Build(),
            var c24_ when c24_ == Pieces.VeletaCobre => _vaneArrow().Build(),
            _ => _doorPanel().Build(),
        }));
    }

    /// <summary>
    /// Dónde va la hoja en el marco de la pieza (modelo): cerrada, en el
    /// hueco; abierta, girada hacia adentro (−z).
    /// </summary>
    public static Matrix4 LeafPose(string id, bool open)
    {
        return LeafPoseAt(id, open ? LeafOpen : 0.0);
    }

    /// <summary>
    /// La hoja girada [a] radianes (0 cerrada, [leafOpen] abierta): para
    /// la que se abre de a poco (las casas de aldea, `aldeas_y_liga.md`
    /// §16.3).
    /// </summary>
    public static Matrix4 LeafPoseAt(string id, double a)
    {
        if (id == Pieces.PuertaRedonda)
        {
            const double r = 0.16;
            const double cy = 0.19;
            var o26_ = Matrix4.TranslationValues(-r, cy, 0.0);
            o26_.RotateY(a);
            o26_.TranslateByDouble(r, 0.0, 0.0, 1.0);
            return o26_;
        }
        var o27_ = Matrix4.TranslationValues(-DoorOpen, 0.0, 0.0);
        o27_.RotateY(a);
        return o27_;
    }

    public static void _roof(MeshBuilder b)
    {
        // Un faldón: bajo en −z (con alero), alto en +z (el caballete, que
        // encaja con el faldón de la celda vecina girado 180°).
        const double half = 0.2;
        const double over = 0.07;
        const double rise = 0.24;
        const double t = 0.05;
        double lowY = _h - 0.02;
        double highY = _h + rise;
        double z0 = (-half) - over;
        double z1 = half;
        Vector3 p(double x, double z, double dy)
        {
            double k = (z - z0) / (z1 - z0);
            return Vector3.Create(x, lowY + (highY - lowY) * k + dy, z);
        }
        // Tres capas de paja escalonadas (se ve el borde de cada una).
        const long layers = 3;
        for (long l = 0; l < layers; l++)
        {
            double za = z0 + (((z1 - z0) * l) / layers) - 0.02;
            double zb = z0 + (((z1 - z0) * (l + 1)) / layers);
            Vector3 col = D.IsEven(l) ? _straw : (_straw * 0.93) + (_strawDark * 0.07);
            _slab(b, DartList<Vector3>.Of(new Vector3[]
            {
                p((-half) - 0.02, za, 0.012 * (layers - l)),
                p(half + 0.02, za, 0.012 * (layers - l)),
                p(half + 0.02, zb, 0.0),
                p((-half) - 0.02, zb, 0.0),
            }), t, col);
        }
        // Viga del caballete.
        Box(b, Vector3.Create((-half) - 0.02, highY - 0.01, half - 0.025), Vector3.Create(half + 0.02, highY + 0.035, half + 0.005), _woodDark, SurfaceMark.Bark);
        // Fleco de mechones colgando del alero, de largos distintos (§15).
        const long tufts = 9;
        var eave = p(0.0, z0, 0.012 * layers);
        for (long k = 0; k < tufts; k++)
        {
            double xa = (-half) - 0.02 + (((_c + 0.04) * k) / tufts);
            double xb = xa + ((_c + 0.04) / tufts);
            double drop = 0.035 + 0.03 * _hash(k, 21L);
            var a = Vector3.Create(xa, eave.Y, z0);
            var c = Vector3.Create(xb, eave.Y, z0);
            var tip = Vector3.Create(((xa + xb) / 2L) + 0.006 * (_hash(k, 4L) - 0.5), eave.Y - drop, z0 - 0.012);
            var back = Vector3.Create((xa + xb) / 2L, eave.Y - 0.01, z0 + 0.03);
            var col = _straw * (0.9 + 0.12 * _hash(k, 8L));
            _triOut(b, a, c, tip, back, col, SurfaceMark.Bark);
            _triOut(b, a, tip, back, c, col * 0.85, SurfaceMark.Bark);
            _triOut(b, c, back, tip, a, col * 0.85, SurfaceMark.Bark);
        }
    }

    /// <summary>
    /// Hastial: la pared del costado bajo el techo (§15). Tablas hasta el
    /// alto de pared y un triángulo que sube de −x a +x siguiendo el faldón
    /// de paja (que sube de −z a +z en su celda).
    /// </summary>
    public static void _gable(MeshBuilder b)
    {
        const double half = 0.2;
        const double rise = 0.22;
        const double t = 0.02;
        _wall(b);
        // Tablas del triángulo: cada una un trapecio, más corta cuanto más
        // arriba.
        const long rows = 4;
        double topAt(double x)
        {
            return _h + ((rise * (x + half)) / _c);
        }
        for (long k = 0; k < rows; k++)
        {
            double ya = _h + ((rise * k) / rows);
            double yb = _h + ((rise * (k + 1)) / rows) - 0.004;
            double xa = (-half) + ((_c * k) / rows) + 0.01;
            // donde la tabla toca el faldón
            double xb = (-half) + ((_c * (k + 1)) / rows);
            var col = _plankTint(40 + k);
            var f = DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(xa, ya, -t),
                Vector3.Create(half - 0.02, ya, -t),
                Vector3.Create(half - 0.02, yb, -t),
                Vector3.Create(System.Math.Min(xb, half - 0.03), System.Math.Min(yb, topAt(xb)), -t),
            });
            var bk = D.Build(new DartList<Vector3>(), l28_ =>
            {
                foreach (var v in f)
                {
                    l28_.Add(Vector3.Create(v.X, v.Y, t));
                }
            });
            var center = Vector3.Create((xa + half) / 2L, (ya + yb) / 2L, 0.0);
            _quadOut(b, f, center, col, SurfaceMark.Bark);
            _quadOut(b, bk, center, col, SurfaceMark.Bark);
            for (long i = 0; i < 4; i++)
            {
                long j = D.Mod((i + 1), 4);
                _quadOut(b, DartList<Vector3>.Of(new Vector3[] { f[i], f[j], bk[j], bk[i] }), center, col * 0.85, SurfaceMark.Bark);
            }
        }
        // Viga inclinada bajo el faldón y poste del lado alto.
        var lo = Vector3.Create((-half) - 0.01, _h, 0.0);
        var hi = Vector3.Create(half + 0.01, _h + rise, 0.0);
        var up = Vector3.Create(-rise, _c, 0.0);
        up.Normalize();
        const double w = 0.022;
        var side = Vector3.Create(0.0, 0.0, 0.026);
        var beam = DartList<Vector3>.Of(new Vector3[] { lo - side, hi - side, hi + side, lo + side });
        var top = D.Build(new DartList<Vector3>(), l29_ =>
        {
            foreach (var v in beam)
            {
                l29_.Add(v + (up * w));
            }
        });
        var mid = ((lo + hi) * 0.5) + (up * (w / 2L));
        _quadOut(b, top, mid, _woodDark * 1.05, SurfaceMark.Bark);
        _quadOut(b, beam, mid, _woodDark * 0.8, SurfaceMark.Bark);
        for (long i = 0; i < 4; i++)
        {
            long j = D.Mod((i + 1), 4);
            _quadOut(b, DartList<Vector3>.Of(new Vector3[] { beam[i], beam[j], top[j], top[i] }), mid, _woodDark, SurfaceMark.Bark);
        }
        _post(b, half, 0.0, _h + rise, bottom: 0.0);
    }

    public static void _fence(MeshBuilder b)
    {
        const double half = 0.2;
        _post(b, (-half) + 0.02, 0.0, 0.2, w: 0.018, pointed: true);
        _post(b, half - 0.02, 0.0, 0.2, w: 0.018, pointed: true);
        foreach (var it30_ in DartList<(long, double)>.Of(new (long, double)[] { (0L, 0.08), (1L, 0.16) }))
        {
            long k = it30_.Item1;
            double y = it30_.Item2;
            _rough(b, Vector3.Create(-half, y - 0.012, -0.01), Vector3.Create(half, y + 0.012, 0.01), _plankTint(60 + k), SurfaceMark.Bark, 60 + k, jitter: 0.25);
        }
    }

    public static void _stable(MeshBuilder b)
    {
        const double s = 0.8;
        // de −2c a 2c: 4×4 celdas (caben las criaturas)
        const double h = 0.62;
        foreach (double x in DartList<double>.Of(new double[] { (-s) + 0.03, s - 0.03 }))
        {
            foreach (double z in DartList<double>.Of(new double[] { (-s) + 0.03, s - 0.03 }))
            {
                _post(b, x, z, h);
            }
        }
        // Paredes bajas atrás y a los lados; el frente (+z) abierto.
        var back = new MeshBuilder();
        _planks(back, (-s) + 0.03, s - 0.03, 0.0, 0.3, t: 0.018);
        _appendTransformed(b, back.Build(), Matrix4.TranslationValues(0.0, 0.0, (-s) + 0.03));
        foreach (double x in DartList<double>.Of(new double[] { (-s) + 0.03, s - 0.03 }))
        {
            _appendTransformed(b, back.Build(), D.Also(Matrix4.TranslationValues(x, 0.0, 0.0), o31_ => { o31_.RotateY(System.Math.PI / 2L); }));
        }
        // Techo a dos aguas de paja, con el caballete a lo largo de x.
        const double over = 0.1;
        const double rise = 0.32;
        foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            double zEdge = side * (s + over);
            double zTop = 0.0;
            _slab(b, DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create((-s) - 0.05, h - 0.03, zEdge),
                Vector3.Create(s + 0.05, h - 0.03, zEdge),
                Vector3.Create(s + 0.05, h + rise, zTop),
                Vector3.Create((-s) - 0.05, h + rise, zTop),
            }), 0.05, (side < 0L) ? _straw : _straw * 0.95);
        }
        Box(b, Vector3.Create((-s) - 0.05, h + rise - 0.02, -0.02), Vector3.Create(s + 0.05, h + rise + 0.03, 0.02), _woodDark, SurfaceMark.Bark);
        // Heno y un comedero.
        Box(b, Vector3.Create((-s) + 0.06, 0.0, (-s) + 0.06), Vector3.Create(s - 0.06, 0.035, s - 0.2), _straw * 1.05, SurfaceMark.Bark);
        Box(b, Vector3.Create(-0.3, 0.0, s - 0.24), Vector3.Create(0.3, 0.1, s - 0.1), _woodLight, SurfaceMark.Bark);
    }

    /// <summary>
    /// Corral (`granja.md` §6): cerca de troncos de 4×4 celdas con la
    /// tranquera abierta al frente (+z), comedero y bebedero al fondo.
    /// </summary>
    public static void _pen(MeshBuilder b)
    {
        const double s = 0.77;
        // Postes cada media celda por lado; en la tranquera, dos más altos.
        for (long k = 0; k <= 8; k++)
        {
            double t = (-s) + k * ((2L * s) / 8L);
            _post(b, t, -s, 0.2, w: 0.02, pointed: true);
            _post(b, -s, t, 0.2, w: 0.02, pointed: true);
            _post(b, s, t, 0.2, w: 0.02, pointed: true);
            if (System.Math.Abs(t) > PenGate)
            {
                _post(b, t, s, 0.2, w: 0.02, pointed: true);
            }
        }
        foreach (double x in DartList<double>.Of(new double[] { -PenGate, PenGate }))
        {
            _post(b, x, s, 0.26, w: 0.026);
        }
        // Dos travesaños por lado (el frente, partido por la tranquera).
        void rail(double x0, double x1, double z, bool alongZ, long seed)
        {
            foreach (var it32_ in DartList<(long, double)>.Of(new (long, double)[] { (0L, 0.07), (1L, 0.15) }))
            {
                long k = it32_.Item1;
                double y = it32_.Item2;
                Vector3 lo = alongZ ? Vector3.Create(z - 0.011, y - 0.012, x0) : Vector3.Create(x0, y - 0.012, z - 0.011);
                Vector3 hi = alongZ ? Vector3.Create(z + 0.011, y + 0.012, x1) : Vector3.Create(x1, y + 0.012, z + 0.011);
                _rough(b, lo, hi, _plankTint(70 + seed * 2 + k), SurfaceMark.Bark, 70 + seed * 2 + k, jitter: 0.25);
            }
        }
        rail(-s, s, -s, false, 0L);
        rail(-s, s, -s, true, 1L);
        rail(-s, s, s, true, 2L);
        rail(-s, -PenGate, s, false, 3L);
        rail(PenGate, s, s, false, 4L);
        // Hoja de la tranquera, abierta hacia afuera.
        var leaf = new MeshBuilder();
        foreach (double y in DartList<double>.Of(new double[] { 0.08, 0.17 }))
        {
            Box(leaf, Vector3.Create(0.0, y - 0.01, -0.008), Vector3.Create(0.36, y + 0.01, 0.008), _woodLight, SurfaceMark.Bark);
        }
        _appendTransformed(b, leaf.Build(), D.Also(Matrix4.TranslationValues(PenGate, 0.0, s), o33_ => { o33_.RotateY(-1.1); }));
        // Comedero (heno) y bebedero (agua) al fondo.
        Box(b, Vector3.Create((-s) + 0.06, 0.0, (-s) + 0.05), Vector3.Create((-s) + 0.4, 0.07, (-s) + 0.18), _wood, SurfaceMark.Bark);
        Box(b, Vector3.Create((-s) + 0.08, 0.07, (-s) + 0.07), Vector3.Create((-s) + 0.38, 0.09, (-s) + 0.16), _straw, SurfaceMark.Bark);
        Box(b, Vector3.Create(s - 0.36, 0.0, (-s) + 0.05), Vector3.Create(s - 0.06, 0.06, (-s) + 0.16), _stone, SurfaceMark.Bark);
        Box(b, Vector3.Create(s - 0.34, 0.06, (-s) + 0.07), Vector3.Create(s - 0.08, 0.065, (-s) + 0.14), Vector3.Create(0.55, 0.72, 0.82), SurfaceMark.Bark);
    }

    public static void _nest(MeshBuilder b)
    {
        const long n = 10;
        for (long k = 0; k < n; k++)
        {
            double a = (k * 2 * System.Math.PI) / n;
            var m = Matrix4.TranslationValues(System.Math.Cos(a) * 0.075, 0.025, System.Math.Sin(a) * 0.075);
            m.RotateY(-a);
            m.RotateX(0.35);
            var stick = new MeshBuilder();
            Box(stick, Vector3.Create(-0.012, -0.02, -0.035), Vector3.Create(0.012, 0.02, 0.035), D.IsEven(k) ? _strawDark : _wood, SurfaceMark.Bark);
            _appendTransformed(b, stick.Build(), m);
        }
        Box(b, Vector3.Create(-0.06, 0.0, -0.06), Vector3.Create(0.06, 0.03, 0.06), _straw, SurfaceMark.Bark);
    }

    public static void _chest(MeshBuilder b)
    {
        const double hx = 0.09;
        const double hz = 0.06;
        const double h = 0.08;
        Box(b, Vector3.Create(-hx, -0.02, -hz), Vector3.Create(hx, h, hz), _wood, SurfaceMark.Bark);
        Box(b, Vector3.Create((-hx) - 0.004, h, (-hz) - 0.004), Vector3.Create(hx + 0.004, h + 0.035, hz + 0.004), _woodLight, SurfaceMark.Bark);
        foreach (double x in DartList<double>.Of(new double[] { (-hx) + 0.03, hx - 0.03 }))
        {
            Box(b, Vector3.Create(x - 0.008, -0.02, (-hz) - 0.006), Vector3.Create(x + 0.008, h + 0.04, hz + 0.006), _iron, SurfaceMark.Plain);
        }
        Box(b, Vector3.Create(-0.012, h - 0.02, hz + 0.004), Vector3.Create(0.012, h + 0.01, hz + 0.01), _glow * 0.8, SurfaceMark.Plain);
    }

    public static void _pot(MeshBuilder b)
    {
        _cylinder(b, 0.045, 0.06, -0.01, 0.07, 8L, _clay, SurfaceMark.Plain);
        _cylinder(b, 0.064, 0.066, 0.06, 0.075, 8L, _clay * 0.9, SurfaceMark.Plain);
        _cylinder(b, 0.055, 0.055, 0.07, 0.072, 8L, _soil, SurfaceMark.Plain);
    }

    /// <summary>
    /// El farol de cobre (§5.4): un poste con brazo de cobre y una caja de
    /// vidrio con techito a cuatro aguas y verdín en los bordes.
    /// </summary>
    public static void _copperLantern(MeshBuilder b)
    {
        _post(b, 0.0, 0.0, 0.31, w: 0.014, color: _woodDark);
        Box(b, Vector3.Create(-0.004, 0.285, -0.008), Vector3.Create(0.075, 0.297, 0.008), _copper, SurfaceMark.Plain);
        // Vidrio con luz.
        Box(b, Vector3.Create(0.042, 0.19, -0.022), Vector3.Create(0.09, 0.255, 0.022), _glow, SurfaceMark.Plain);
        // Marco: base, tapa y cuatro varillas.
        Box(b, Vector3.Create(0.036, 0.18, -0.028), Vector3.Create(0.096, 0.19, 0.028), _copper, SurfaceMark.Plain);
        Box(b, Vector3.Create(0.034, 0.255, -0.03), Vector3.Create(0.098, 0.265, 0.03), _verdigris, SurfaceMark.Plain);
        foreach (var it34_ in DartList<(double, double)>.Unmodifiable(new (double, double)[]
        {
            (0.038, -0.026),
            (0.088, -0.026),
            (0.038, 0.018),
            (0.088, 0.018),
        }))
        {
            double x = it34_.Item1;
            double z = it34_.Item2;
            Box(b, Vector3.Create(x, 0.19, z), Vector3.Create(x + 0.008, 0.255, z + 0.008), _copper, SurfaceMark.Plain);
        }
        // Techito (pirámide) y argolla.
        var apex = Vector3.Create(0.066, 0.29, 0.0);
        var c = DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(0.032, 0.265, -0.032),
            Vector3.Create(0.1, 0.265, -0.032),
            Vector3.Create(0.1, 0.265, 0.032),
            Vector3.Create(0.032, 0.265, 0.032),
        });
        for (long k = 0; k < 4; k++)
        {
            _tri(b, c[D.Mod((k + 1), 4)], c[k], apex, _copper);
        }
    }

    /// <summary>
    /// El mástil de la veleta (§5.4): poste, cruz con los rumbos y un pomo.
    /// La flecha va aparte ([doorLeaf]) y gira con el viento.
    /// </summary>
    public static void _vaneMast(MeshBuilder b)
    {
        _post(b, 0.0, 0.0, 0.34, w: 0.016);
        _cylinder(b, 0.006, 0.006, 0.34, 0.44, 6L, _copper, SurfaceMark.Plain);
        // La cruz de los rumbos (fija: el norte de la base).
        Box(b, Vector3.Create(-0.07, 0.355, -0.004), Vector3.Create(0.07, 0.363, 0.004), _verdigris, SurfaceMark.Plain);
        Box(b, Vector3.Create(-0.004, 0.355, -0.07), Vector3.Create(0.004, 0.363, 0.07), _verdigris, SurfaceMark.Plain);
        _cylinder(b, 0.012, 0.0, 0.44, 0.465, 6L, _copper, SurfaceMark.Plain);
    }

    /// <summary>
    /// La flecha de la veleta, en el marco de la pieza: gira en el eje del
    /// mástil a la altura [vaneHeight]; la punta en +x, la cola en −x.
    /// </summary>
    public static MeshBuilder _vaneArrow()
    {
        var b = new MeshBuilder();
        const double y = 0.405;
        const double t = 0.003;
        Box(b, Vector3.Create(-0.09, y - t, -t), Vector3.Create(0.08, y + t, t), _copper, SurfaceMark.Plain);
        // Punta (dos caras) y cola ancha (dos caras).
        var tip = DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(0.11, y, 0.0),
            Vector3.Create(0.075, y + 0.022, 0.0),
            Vector3.Create(0.075, y - 0.022, 0.0),
        });
        _tri(b, tip[0], tip[1], tip[2], _copper);
        _tri(b, tip[0], tip[2], tip[1], _copper);
        var tail = DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(-0.06, y, 0.0),
            Vector3.Create(-0.11, y + 0.045, 0.0),
            Vector3.Create(-0.12, y - 0.03, 0.0),
        });
        _tri(b, tail[0], tail[1], tail[2], _verdigris);
        _tri(b, tail[0], tail[2], tail[1], _verdigris);
        return b;
    }

    /// <summary>Un triángulo plano (a, b, c antihorario visto de frente).</summary>
    public static void _tri(MeshBuilder m, Vector3 a, Vector3 b, Vector3 c, Vector3 color)
    {
        var n = (b - a).Cross(c - a);
        if (n.Length2 < 1e-16)
        {
            return;
        }
        n.Normalize();
        m.Triangle(m.Vertex(a, n, color, SurfaceMark.Plain), m.Vertex(b, n, color, SurfaceMark.Plain), m.Vertex(c, n, color, SurfaceMark.Plain));
    }

    /// <summary>
    /// Dónde va la flecha de la veleta: girada [angle] (radianes, desde +x
    /// de la pieza hacia −z) sobre el mástil.
    /// </summary>
    public static Matrix4 VanePose(double angle)
    {
        return Matrix4.RotationY(angle);
    }

    public static void _lantern(MeshBuilder b)
    {
        _post(b, 0.0, 0.0, 0.3, w: 0.014);
        Box(b, Vector3.Create(-0.004, 0.27, -0.01), Vector3.Create(0.07, 0.285, 0.01), _woodDark, SurfaceMark.Bark);
        Box(b, Vector3.Create(0.04, 0.19, -0.024), Vector3.Create(0.088, 0.25, 0.024), _glow, SurfaceMark.Plain);
        Box(b, Vector3.Create(0.036, 0.25, -0.028), Vector3.Create(0.092, 0.262, 0.028), _iron, SurfaceMark.Plain);
        Box(b, Vector3.Create(0.036, 0.18, -0.028), Vector3.Create(0.092, 0.19, 0.028), _iron, SurfaceMark.Plain);
    }

    public static void _altar(MeshBuilder b)
    {
        Box(b, Vector3.Create(-0.14, -0.05, -0.1), Vector3.Create(0.14, 0.04, 0.1), _stone * 0.85, SurfaceMark.Stone);
        Box(b, Vector3.Create(-0.1, 0.04, -0.07), Vector3.Create(0.1, 0.09, 0.07), _stone, SurfaceMark.Stone);
        foreach (double x in DartList<double>.Of(new double[] { -0.08, 0.08 }))
        {
            Box(b, Vector3.Create(x - 0.02, 0.09, -0.02), Vector3.Create(x + 0.02, 0.33, 0.02), _stone * 0.95, SurfaceMark.Stone);
        }
        Box(b, Vector3.Create(-0.11, 0.33, -0.025), Vector3.Create(0.11, 0.37, 0.025), _stone, SurfaceMark.Stone);
        // Banderines de carrera.
        Box(b, Vector3.Create(-0.06, 0.24, -0.004), Vector3.Create(0.06, 0.32, 0.004), _cloth, SurfaceMark.Plain);
    }

    /// <summary>
    /// Hojas de la planta madura (escala 1, ~0,13 u de alto): tarjetas de
    /// hojas con el recorte de la escenografía (`LeafShape.frond`).
    /// </summary>
    public static MeshArraysOfMeshArrays PlantLeaves()
    {
        var b = new MeshBuilder();
        var green = Vector3.Create(0.38, 0.62, 0.3);
        const long n = 6;
        for (long k = 0; k < n; k++)
        {
            double a = ((k * 2 * System.Math.PI) / n) + 0.3;
            double len = 0.07 + 0.015 * (D.Mod(k, 3));
            double tilt = 0.75 + 0.15 * (D.Mod(k, 2));
            var dir = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a));
            var side = Vector3.Create(-dir.Z, 0.0, dir.X);
            var @base = Vector3.Create(0.0, 0.07, 0.0);
            var tip = @base + (dir * (len * System.Math.Cos(tilt))) + Vector3.Create(0.0, len * System.Math.Sin(tilt), 0.0);
            var w = side * 0.025;
            var up = (tip - @base).Cross(side);
            up.Normalize();
            long seed = D.Mod(k, MeshArraysLib2.LeafSeeds);
            var corners = DartList<(Vector3, double, double)>.Of(new (Vector3, double, double)[]
            {
                (@base - w, -1.0, -1.0),
                (@base + w, -1.0, 1.0),
                (tip + w, 1.0, 1.0),
                (tip - w, 1.0, -1.0),
            });
            var ids = D.Build(new DartList<long>(), l35_ =>
            {
                foreach (var it36_ in corners)
                {
                    var p = it36_.Item1;
                    double x = it36_.Item2;
                    double y = it36_.Item3;
                    l35_.Add(b.Vertex(p, up, green * (0.9 + 0.1 * (D.Mod(k, 2))), SurfaceMark.Leaves, u: MeshArraysLib2.LeafUv(x, y, LeafShape.Frond, seed).Item1, v: MeshArraysLib2.LeafUv(x, y, LeafShape.Frond, seed).Item2));
                }
            });
            b.Triangle(ids[0], ids[1], ids[2]);
            b.Triangle(ids[0], ids[2], ids[3]);
            b.Triangle(ids[0], ids[2], ids[1]);
            b.Triangle(ids[0], ids[3], ids[2]);
        }
        // Tallo.
        _cylinder(b, 0.006, 0.006, 0.07, 0.12, 5L, green * 0.8, SurfaceMark.Plain);
        return b.Build();
    }

    /// <summary>
    /// El fruto o la flor, blanco: el color de cada planta va en el tono de
    /// la instancia.
    /// </summary>
    public static MeshArraysOfMeshArrays PlantFruit()
    {
        var b = new MeshBuilder();
        var white = Vector3.Create(1.0, 1.0, 1.0);
        for (long k = 0; k < 3; k++)
        {
            double a = k * 2.1;
            var c = Vector3.Create(System.Math.Cos(a) * 0.022, 0.12 + 0.012 * k, System.Math.Sin(a) * 0.022);
            _gem(b, c, 0.016, white);
        }
        return b.Build();
    }

    /// <summary>Una caja con sus seis caras planas.</summary>
    public static void Box(MeshBuilder b, Vector3 lo, Vector3 hi, Vector3 color, double mark)
    {
        var p = D.Build(new DartList<Vector3>(), l37_ =>
        {
            for (long i = 0; i < 8; i++)
            {
                l37_.Add(Vector3.Create(((i & 1) == 0) ? lo.X : hi.X, ((i & 2) == 0) ? lo.Y : hi.Y, ((i & 4) == 0) ? lo.Z : hi.Z));
            }
        });
        // Caras (antihorario visto desde afuera) y su normal.
        var faces = DartList<(DartList<long>, long, long, long)>.Unmodifiable(new (DartList<long>, long, long, long)[]
        {
            (DartList<long>.Unmodifiable(new long[] { 0L, 4L, 6L, 2L }), -1L, 0L, 0L),
            (DartList<long>.Unmodifiable(new long[] { 1L, 3L, 7L, 5L }), 1L, 0L, 0L),
            (DartList<long>.Unmodifiable(new long[] { 0L, 1L, 5L, 4L }), 0L, -1L, 0L),
            (DartList<long>.Unmodifiable(new long[] { 2L, 6L, 7L, 3L }), 0L, 1L, 0L),
            (DartList<long>.Unmodifiable(new long[] { 0L, 2L, 3L, 1L }), 0L, 0L, -1L),
            (DartList<long>.Unmodifiable(new long[] { 4L, 5L, 7L, 6L }), 0L, 0L, 1L),
        });
        foreach (var it38_ in faces)
        {
            var q = it38_.Item1;
            long nx = it38_.Item2;
            long ny = it38_.Item3;
            long nz = it38_.Item4;
            var n = Vector3.Create((double)nx, (double)ny, (double)nz);
            // Arriba un poco más claro (luz pintada), abajo más oscuro.
            double shade = (ny > 0) ? 1.06 : ((ny < 0) ? 0.8 : 1.0);
            var ids = D.Build(new DartList<long>(), l39_ =>
            {
                foreach (long i in q)
                {
                    l39_.Add(b.Vertex(p[i], n, color * shade, mark));
                }
            });
            var o40_ = b;
            o40_.Triangle(ids[0], ids[1], ids[2]);
            o40_.Triangle(ids[0], ids[2], ids[3]);
        }
    }

    /// <summary>
    /// Un número fijo en [0, 1) para (k, salt): la misma pieza sale igual
    /// siempre.
    /// </summary>
    public static double _hash(long k, long salt)
    {
        long h = (k * 374761393 + salt * 668265263) & 0x7fffffff;
        h = ((h ^ (D.Shr(h, 13))) * 1274126177) & 0x7fffffff;
        return (double)(h & 0xffff) / 0x10000;
    }

    /// <summary>
    /// Una caja irregular (§15): cada esquina se mete hacia adentro hasta
    /// [jitter] × su lado (nunca sale de la caja), y cada triángulo lleva su
    /// propia normal: se ve facetada, como las piedras y los troncos del
    /// mundo. Con [keepBottom] la base queda plana (apoya en el suelo).
    /// </summary>
    public static void _rough(MeshBuilder b, Vector3 lo, Vector3 hi, Vector3 color, double mark, long seed, double jitter = 0.15, bool keepBottom = false)
    {
        var size = hi - lo;
        DartList<Vector3> p = new DartList<Vector3>();
        for (long i = 0; i < 8; i++)
        {
            double sx = ((i & 1) == 0) ? 1.0 : -1.0;
            double sy = ((i & 2) == 0) ? 1.0 : -1.0;
            double sz = ((i & 4) == 0) ? 1.0 : -1.0;
            var @base = Vector3.Create(((i & 1) == 0) ? lo.X : hi.X, ((i & 2) == 0) ? lo.Y : hi.Y, ((i & 4) == 0) ? lo.Z : hi.Z);
            double m = System.Math.Min(size.X, System.Math.Min(size.Y, size.Z));
            // Hacia adentro en los tres ejes, en proporción al lado más corto.
            double a = jitter * m;
            @base.X += sx * a * _hash(seed * 8 + i, 1L);
            if (!(keepBottom && ((i & 2) == 0)))
            {
                @base.Y += sy * a * _hash(seed * 8 + i, 2L);
            }
            @base.Z += sz * a * _hash(seed * 8 + i, 3L);
            p.Add(@base);
        }
        var center = (lo + hi) * 0.5;
        var faces = DartList<DartList<long>>.Unmodifiable(new DartList<long>[]
        {
            DartList<long>.Unmodifiable(new long[] { 0L, 4L, 6L, 2L }),
            DartList<long>.Unmodifiable(new long[] { 1L, 3L, 7L, 5L }),
            DartList<long>.Unmodifiable(new long[] { 0L, 1L, 5L, 4L }),
            DartList<long>.Unmodifiable(new long[] { 2L, 6L, 7L, 3L }),
            DartList<long>.Unmodifiable(new long[] { 0L, 2L, 3L, 1L }),
            DartList<long>.Unmodifiable(new long[] { 4L, 5L, 7L, 6L }),
        });
        for (long f = 0; f < 6; f++)
        {
            var q = faces[f];
            double shade = (f == 3) ? 1.06 : ((f == 2) ? 0.8 : 1.0);
            _triOut(b, p[q[0]], p[q[1]], p[q[2]], center, color * shade, mark);
            _triOut(b, p[q[0]], p[q[2]], p[q[3]], center, color * shade, mark);
        }
    }

    /// <summary>Un triángulo con la cara hacia afuera de [center] y su normal propia.</summary>
    public static void _triOut(MeshBuilder b, Vector3 a, Vector3 c, Vector3 d, Vector3 center, Vector3 color, double mark)
    {
        var n = (c - a).Cross(d - a);
        if (n.Length2 < 1e-16)
        {
            return;
        }
        var mid = (a + c + d) / 3.0;
        bool flip = n.Dot(mid - center) < 0L;
        if (flip)
        {
            n = -n;
        }
        n.Normalize();
        var ids = DartList<long>.Of(new long[]
        {
            b.Vertex(a, n, color, mark),
            b.Vertex(flip ? d : c, n, color, mark),
            b.Vertex(flip ? c : d, n, color, mark),
        });
        b.Triangle(ids[0], ids[1], ids[2]);
    }

    /// <summary>Una losa de grosor [t] bajo el cuadrilátero [top].</summary>
    public static void _slab(MeshBuilder b, DartList<Vector3> top, double t, Vector3 color)
    {
        var n = (top[1] - top[0]).Cross(top[3] - top[0]);
        n.Normalize();
        Vector3 up = (n.Y < 0L) ? -n : n;
        var bot = D.Build(new DartList<Vector3>(), l41_ =>
        {
            foreach (var p in top)
            {
                l41_.Add(p - (up * t));
            }
        });
        var center = new Vector3(default(Vector3.CtorZero));
        foreach (var p in D.Build(new DartList<Vector3>(), l42_ =>
        {
            l42_.AddAll(top);
            l42_.AddAll(bot);
        }))
        {
            center.Add(p / 8.0);
        }
        _quadOut(b, top, center, color, SurfaceMark.Bark);
        _quadOut(b, bot, center, color * 0.7, SurfaceMark.Bark);
        for (long i = 0; i < 4; i++)
        {
            long j = D.Mod((i + 1), 4);
            _quadOut(b, DartList<Vector3>.Of(new Vector3[] { top[i], top[j], bot[j], bot[i] }), center, color * 0.85, SurfaceMark.Bark);
        }
    }

    /// <summary>Un cuadrilátero con la cara hacia afuera de [center].</summary>
    public static void _quadOut(MeshBuilder b, DartList<Vector3> q, Vector3 center, Vector3 color, double mark)
    {
        var n = (q[1] - q[0]).Cross(q[2] - q[0]);
        if (n.Length2 < 1e-14)
        {
            n = (q[2] - q[0]).Cross(q[3] - q[0]);
        }
        if (n.Length2 < 1e-14)
        {
            return;
        }
        var mid = (q[0] + q[1] + q[2] + q[3]) * 0.25;
        DartList<Vector3> order = (n.Dot(mid - center) >= 0L) ? q : q.Reversed.ToList();
        Vector3 nn = (n.Dot(mid - center) >= 0L) ? n : -n;
        nn.Normalize();
        var ids = D.Build(new DartList<long>(), l43_ =>
        {
            foreach (var p in order)
            {
                l43_.Add(b.Vertex(p, nn, color, mark));
            }
        });
        var o44_ = b;
        o44_.Triangle(ids[0], ids[1], ids[2]);
        o44_.Triangle(ids[0], ids[2], ids[3]);
    }

    public static void _cylinder(MeshBuilder b, double r0, double r1, double y0, double y1, long sides, Vector3 color, double mark)
    {
        for (long k = 0; k < sides; k++)
        {
            double a0 = (k * 2 * System.Math.PI) / sides;
            double a1 = ((k + 1) * 2 * System.Math.PI) / sides;
            var p00 = Vector3.Create(System.Math.Cos(a0) * r0, y0, System.Math.Sin(a0) * r0);
            var p01 = Vector3.Create(System.Math.Cos(a1) * r0, y0, System.Math.Sin(a1) * r0);
            var p10 = Vector3.Create(System.Math.Cos(a0) * r1, y1, System.Math.Sin(a0) * r1);
            var p11 = Vector3.Create(System.Math.Cos(a1) * r1, y1, System.Math.Sin(a1) * r1);
            var n = (p11 - p00).Cross(p01 - p00);
            n.Normalize();
            Vector3 @out = (n.Dot(Vector3.Create(System.Math.Cos(a0 + 0.5 * (a1 - a0)), 0.0, System.Math.Sin(a0 + 0.5 * (a1 - a0)))) < 0L) ? -n : n;
            var ids = DartList<long>.Of(new long[]
            {
                b.Vertex(p00, @out, color, mark),
                b.Vertex(p10, @out, color, mark),
                b.Vertex(p11, @out, color, mark),
                b.Vertex(p01, @out, color, mark),
            });
            var o45_ = b;
            o45_.Triangle(ids[0], ids[1], ids[2]);
            o45_.Triangle(ids[0], ids[2], ids[3]);
            // Tapa de arriba.
            var up = Vector3.Create(0.0, 1.0, 0.0);
            long c = b.Vertex(Vector3.Create(0.0, y1, 0.0), up, color, mark);
            long t0 = b.Vertex(p10, up, color, mark);
            long t1 = b.Vertex(p11, up, color, mark);
            b.Triangle(c, t1, t0);
        }
    }

    /// <summary>Un octaedro (fruto o botón facetado).</summary>
    public static void _gem(MeshBuilder b, Vector3 c, double r, Vector3 color)
    {
        var xs = DartList<Vector3>.Of(new Vector3[] { Vector3.Create(r, 0.0, 0.0), Vector3.Create(-r, 0.0, 0.0) });
        var ys = DartList<Vector3>.Of(new Vector3[] { Vector3.Create(0.0, r * 1.2, 0.0), Vector3.Create(0.0, -r, 0.0) });
        var zs = DartList<Vector3>.Of(new Vector3[] { Vector3.Create(0.0, 0.0, r), Vector3.Create(0.0, 0.0, -r) });
        foreach (var x in xs)
        {
            foreach (var y in ys)
            {
                foreach (var z in zs)
                {
                    var p = DartList<Vector3>.Of(new Vector3[] { c + x, c + y, c + z });
                    var n = (p[1] - p[0]).Cross(p[2] - p[0]);
                    var @out = ((p[0] + p[1] + p[2]) / 3.0) - c;
                    DartList<Vector3> tri = (n.Dot(@out) >= 0L) ? p : DartList<Vector3>.Of(new Vector3[] { p[0], p[2], p[1] });
                    if (n.Dot(@out) < 0L)
                    {
                        n = -n;
                    }
                    n.Normalize();
                    var ids = D.Build(new DartList<long>(), l46_ =>
                    {
                        foreach (var v in tri)
                        {
                            l46_.Add(b.Vertex(v, n, color, SurfaceMark.Plain));
                        }
                    });
                    b.Triangle(ids[0], ids[1], ids[2]);
                }
            }
        }
    }

    /// <summary>Copia [m] tal cual en [b] (los marcos de 2b, en `WallHoleMeshes`).</summary>
    public static void AppendMesh(MeshBuilder b, MeshArraysOfMeshArrays m)
    {
        _appendTransformed(b, m, Matrix4.Identity());
    }

    public static void _appendTransformed(MeshBuilder b, MeshArraysOfMeshArrays m, Matrix4 t)
    {
        var rot = t.GetRotation();
        for (long k = 0; k < m.Indices.Length; k += 3L)
        {
            DartList<long> ids = new DartList<long>();
            for (long j = 0; j < 3; j++)
            {
                long i = (long)m.Indices[k + j];
                var p = t.Transformed3(m.Position(i));
                var n = rot.Transformed(m.Normal(i));
                n.Normalize();
                ids.Add(b.Vertex(p, n, Vector3.Create((double)m.Colors[i * 4], (double)m.Colors[i * 4 + 1], (double)m.Colors[i * 4 + 2]), (double)m.Colors[i * 4 + 3], u: (double)m.Uvs[i * 2], v: (double)m.Uvs[i * 2 + 1]));
            }
            b.Triangle(ids[0], ids[1], ids[2]);
        }
    }
}
