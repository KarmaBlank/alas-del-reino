// Traducido de features/building/data/obra_probe.dart.
#nullable disable
namespace Worldloom.Features.Building.Data;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Un mundo para la prueba de obra (`construccion.md` §7.2): el suelo y
/// lo que choca los da quien la corre (el planeta en el juego, un suelo
/// liso en `flutter test`); los pisos de la base salen de sus piezas, como
/// `BuildingController._updateFloors`.
/// </summary>
public partial class ProbeYard : FlightWorld
{
    public readonly BuildBase Base;
    public readonly WalkSurfaces Walk;
    /// <summary>Radio del terreno (sin la obra) en una dirección.</summary>
    public readonly System.Func<Vector3, double> Ground;
    /// <summary>El empuje de lo sólido (rocas, árboles y las piezas).</summary>
    public readonly System.Func<Vector3, double, Vector3> Push;
    /// <summary>Montado: pisa la obra igual (§7.3), pero sin el golpe de cabeza.</summary>
    public readonly bool Mounted;
    /// <summary>Pies del que camina (los pone [probeWalk] cada paso).</summary>
    public double Feet = 0.0;
    public double Radius = 0.0;

    public ProbeYard(BuildBase @base, DartList<PieceRecord> pieces, System.Func<Vector3, double> ground, System.Func<Vector3, double, Vector3> push, bool mounted = false)
    {
        this.Base = @base;
        this.Ground = ground;
        this.Push = push;
        this.Mounted = mounted;
        this.Walk = new WalkSurfaces(D.Build(new DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>(), l1_ =>
        {
            foreach (var p in pieces)
            {
                if ((p.Def.Walk != WalkShape.None) && (!p.Def.IsPath))
                {
                    l1_.Add((H: p.H, Id: p.Id, Shape: p.Def.Walk, X: p.X, Yaw: p.Yaw, Z: p.Z));
                }
            }
        }));
    }

    public BaseFrame F
    {
        get => Base.Frame;
    }

    public double? _floor(Vector3 d)
    {
        (double H, double X, double Z) l = F.ToLocal(d * Radius);
        double? top = Walk.FloorAt(l.X, l.Z, Feet);
        if (top is null)
        {
            return null;
        }
        return F.ToWorld(l.X, l.Z, top.Value).Length;
    }

    public double SeaRadius
    {
        get => 0.0;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return System.Math.Max(_floor(d) ?? 0.0, Ground(d));
    }

    public double FloorRadius(Vector3 d)
    {
        return Ground(d);
    }

    public bool IsWater(Vector3 d)
    {
        return false;
    }

    public double Updraft(Vector3 p)
    {
        return 0.0;
    }

    public Vector3 ObstaclePush(Vector3 p, double r)
    {
        return Push(p, r);
    }
}

/// <summary>
/// La prueba de obra (`construccion.md` §7.2): una obra chica (un suelo,
/// una escalera hasta un piso alto, una pared con puerta y una cerca) y
/// las caminatas que la recorren a pie y montado. Anota si sube, si
/// atraviesa algo o si se traba. Dart puro: la corre `--prueba-obra` en
/// el juego (sobre el terreno de verdad) y `flutter test` (en un suelo
/// liso).
/// </summary>
public static partial class ObraProbe
{
    public const double C = 0.7;
    public const double L = 0.735;
    /// <summary>
    /// La obra, como plano de 7 × 4 celdas: suelo de 3 × 2 con la escalera
    /// encima (sube hacia +z), piso alto de 3 × 2 donde llega, una pared de
    /// 4 tramos con la puerta en el segundo y una cerca de 4 tramos.
    /// </summary>
    public static readonly global::Worldloom.Features.Building.Domain.Blueprint Blueprint = new global::Worldloom.Features.Building.Domain.Blueprint("obra_prueba", "Obra de prueba", 7L, 4L, D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l2_ =>
    {
        for (long i = 0; i < 3; i++)
        {
            for (long j = 0; j < 2; j++)
            {
                l2_.Add((H: 0.0, Type: Pieces.Suelo, X: (i + 0.5) * C, Yaw: 0.0, Z: (j + 0.5) * C));
            }
        }
        l2_.Add((H: 0.0, Type: Pieces.Escalera, X: 1.5 * C, Yaw: 0.0, Z: 1.5 * C));
        for (long i = 0; i < 3; i++)
        {
            for (long j = 2; j < 4; j++)
            {
                l2_.Add((H: L, Type: Pieces.Suelo, X: (i + 0.5) * C, Yaw: 0.0, Z: (j + 0.5) * C));
            }
        }
        for (long j = 0; j < 4; j++)
        {
            l2_.Add((H: 0.0, Type: (j == 1) ? Pieces.Puerta : Pieces.Pared, X: 4L * C, Yaw: System.Math.PI / 2L, Z: (j + 0.5) * C));
        }
        for (long j = 0; j < 4; j++)
        {
            if (j != 1)
            {
                l2_.Add((H: -L, Type: Pieces.ZocaloPiedra, X: 4L * C, Yaw: System.Math.PI / 2L, Z: (j + 0.5) * C));
            }
        }
        for (long j = 0; j < 4; j++)
        {
            l2_.Add((H: 0.0, Type: Pieces.Cerca, X: 6L * C, Yaw: System.Math.PI / 2L, Z: (j + 0.5) * C));
        }
    }));
    /// <summary>
    /// Paredes apiladas y sin faldón (`construccion_v3.md` §2.4): un piso
    /// de madera sobre 9 pilares, a un nivel, y encima paredes de madera de
    /// dos pisos sin entrepiso. Atrás (+z), una puerta con una pared encima.
    /// Para la foto: sin franja entre las paredes y nada colgando bajo el
    /// piso.
    /// </summary>
    public static readonly global::Worldloom.Features.Building.Domain.Blueprint StackedWalls = new global::Worldloom.Features.Building.Domain.Blueprint("v3_apiladas", "Paredes apiladas", 2L, 2L, D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l3_ =>
    {
        for (long i = 0; i <= 2; i++)
        {
            for (long j = 0; j <= 2; j++)
            {
                l3_.Add((H: 0.0, Type: Pieces.PilarPiedra, X: i * C, Yaw: 0.0, Z: j * C));
            }
        }
        for (long i = 0; i < 2; i++)
        {
            for (long j = 0; j < 2; j++)
            {
                l3_.Add((H: L, Type: Pieces.Suelo, X: (i + 0.5) * C, Yaw: 0.0, Z: (j + 0.5) * C));
            }
        }
        for (long k = 1; k <= 2; k++)
        {
            l3_.AddAll(D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l4_ =>
            {
                for (long i = 0; i < 2; i++)
                {
                    l4_.AddAll(DartList<(double H, string Type, double X, double Yaw, double Z)>.Of(new (double H, string Type, double X, double Yaw, double Z)[]
                    {
                        (H: k * L, Type: Pieces.Pared, X: (i + 0.5) * C, Yaw: 0.0, Z: 0.0),
                        (H: k * L, Type: ((i == 0) && (k == 1)) ? Pieces.Puerta : Pieces.Pared, X: (i + 0.5) * C, Yaw: 0.0, Z: 2L * C),
                    }));
                }
                for (long j = 0; j < 2; j++)
                {
                    l4_.AddAll(DartList<(double H, string Type, double X, double Yaw, double Z)>.Of(new (double H, string Type, double X, double Yaw, double Z)[]
                    {
                        (H: k * L, Type: Pieces.Pared, X: 0.0, Yaw: System.Math.PI / 2L, Z: (j + 0.5) * C),
                        (H: k * L, Type: Pieces.Pared, X: 2L * C, Yaw: System.Math.PI / 2L, Z: (j + 0.5) * C),
                    }));
                }
            }));
        }
    }));
    /// <summary>
    /// v3 (`construccion_v3.md` §11, etapa 1): una casa de 3 × 3 celdas
    /// sobre 16 pilares de piedra (cada uno baja entero hasta el terreno) y
    /// vigas de capitel a capitel, con el piso a un nivel y paredes en tres
    /// lados (el frente, −z, abierto para ver adentro). En una ladera, los
    /// pilares bajan hasta el terreno.
    /// </summary>
    public static readonly global::Worldloom.Features.Building.Domain.Blueprint PillarHouse = new global::Worldloom.Features.Building.Domain.Blueprint("v3_pilares", "Casa sobre pilares", 3L, 3L, D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l5_ =>
    {
        for (long i = 0; i <= 3; i++)
        {
            for (long j = 0; j <= 3; j++)
            {
                l5_.Add((H: 0.0, Type: Pieces.PilarPiedra, X: i * C, Yaw: 0.0, Z: j * C));
            }
        }
        for (long i = 0; i < 3; i++)
        {
            for (long j = 0; j < 3; j++)
            {
                l5_.Add((H: L, Type: Pieces.Suelo, X: (i + 0.5) * C, Yaw: 0.0, Z: (j + 0.5) * C));
            }
        }
        for (long i = 0; i < 3; i++)
        {
            for (long j = 0; j < 3; j++)
            {
                l5_.Add((H: L, Type: Pieces.VigaMadera, X: (i + 0.5) * C, Yaw: 0.0, Z: j * C));
            }
        }
        for (long i = 1; i < 3; i++)
        {
            for (long j = 0; j < 3; j++)
            {
                l5_.Add((H: L, Type: Pieces.VigaMadera, X: i * C, Yaw: System.Math.PI / 2L, Z: (j + 0.5) * C));
            }
        }
        for (long i = 0; i < 3; i++)
        {
            l5_.Add((H: L, Type: Pieces.Pared, X: (i + 0.5) * C, Yaw: 0.0, Z: 3L * C));
        }
        foreach (double x in DartList<double>.Of(new double[] { 0.0, 3L * C }))
        {
            for (long j = 0; j < 3; j++)
            {
                l5_.Add((H: L, Type: Pieces.Pared, X: x, Yaw: System.Math.PI / 2L, Z: (j + 0.5) * C));
            }
        }
    }));
    /// <summary>
    /// v3: un zócalo de piedra de 4 tramos (en z = c; se hunde en el
    /// terreno, así va en una ladera) y encima un piso de madera que sale 3
    /// celdas hacia +z (y 1 hacia atrás): el balcón más largo de la madera
    /// (§4). La 4.ª celda (j = 4) ya no tiene apoyo.
    /// </summary>
    public static readonly global::Worldloom.Features.Building.Domain.Blueprint Balcony = new global::Worldloom.Features.Building.Domain.Blueprint("v3_balcon", "Balcón de madera", 4L, 4L, D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l6_ =>
    {
        for (long i = 0; i < 4; i++)
        {
            l6_.Add((H: 0.0, Type: Pieces.ZocaloPiedra, X: (i + 0.5) * C, Yaw: 0.0, Z: C));
        }
        for (long i = 0; i < 4; i++)
        {
            for (long j = 0; j < 4; j++)
            {
                l6_.Add((H: L, Type: Pieces.Suelo, X: (i + 0.5) * C, Yaw: 0.0, Z: (j + 0.5) * C));
            }
        }
    }));
    /// <summary>
    /// v3, etapa 2: casa de madera de 3 × 3 con techo de tejas a 45°
    /// (faldones enfrentados y la cumbrera al medio) y hastiales de 45° en
    /// los costados (el hastial es la pared con su triángulo: va en el
    /// nivel de la pared). Al lado, dos paredes diagonales (madera y
    /// piedra) que cortan en zigzag las celdas (3, 0) y (4, 1).
    /// </summary>
    public static readonly global::Worldloom.Features.Building.Domain.Blueprint SteepHouse = ((System.Func<global::Worldloom.Features.Building.Domain.Blueprint>)(() =>
    {
        const double n = 0.0;
        const double s = 3.141592653589793;
        const double w = 1.5707963267948966;
        var ps = D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l7_ =>
        {
            for (long i = 0; i < 3; i++)
            {
                for (long j = 0; j < 3; j++)
                {
                    l7_.Add((H: 0.0, Type: Pieces.Suelo, X: (i + 0.5) * C, Yaw: 0.0, Z: (j + 0.5) * C));
                }
            }
            for (long i = 0; i < 3; i++)
            {
                l7_.AddAll(DartList<(double H, string Type, double X, double Yaw, double Z)>.Of(new (double H, string Type, double X, double Yaw, double Z)[]
                {
                    (H: 0.0, Type: (i == 1) ? Pieces.Puerta : Pieces.Pared, X: (i + 0.5) * C, Yaw: 0.0, Z: 0.0),
                    (H: 0.0, Type: Pieces.Pared, X: (i + 0.5) * C, Yaw: 0.0, Z: 3L * C),
                }));
            }
            foreach (double x in DartList<double>.Of(new double[] { 0.0, 3L * C }))
            {
                l7_.AddAll(DartList<(double H, string Type, double X, double Yaw, double Z)>.Of(new (double H, string Type, double X, double Yaw, double Z)[]
                {
                    (H: 0.0, Type: Pieces.Hastial45, X: x, Yaw: w, Z: 0.5 * C),
                    (H: 0.0, Type: Pieces.HastialCumbrera45, X: x, Yaw: w, Z: 1.5 * C),
                    (H: 0.0, Type: Pieces.Hastial45, X: x, Yaw: w + s, Z: 2.5 * C),
                }));
            }
            for (long i = 0; i < 3; i++)
            {
                l7_.AddAll(DartList<(double H, string Type, double X, double Yaw, double Z)>.Of(new (double H, string Type, double X, double Yaw, double Z)[]
                {
                    (H: 0.0, Type: Pieces.Faldon45Tejas, X: (i + 0.5) * C, Yaw: n, Z: 0.5 * C),
                    (H: 0.0, Type: Pieces.Cumbrera45Tejas, X: (i + 0.5) * C, Yaw: n, Z: 1.5 * C),
                    (H: 0.0, Type: Pieces.Faldon45Tejas, X: (i + 0.5) * C, Yaw: s, Z: 2.5 * C),
                }));
            }
            foreach (var it8_ in DartList<(long, long)>.Of(new (long, long)[] { (3L, 0L), (4L, 1L) }))
            {
                long i = it8_.Item1;
                long j = it8_.Item2;
                l7_.Add((H: 0.0, Type: Pieces.Suelo, X: (i + 0.5) * C, Yaw: 0.0, Z: (j + 0.5) * C));
            }
            l7_.Add((H: 0.0, Type: Pieces.ParedDiagonal, X: 3.5 * C, Yaw: System.Math.PI / 4L, Z: 0.5 * C));
            l7_.Add((H: 0.0, Type: Pieces.ParedDiagonalPiedra, X: 4.5 * C, Yaw: System.Math.PI / 4L, Z: 1.5 * C));
        });
        return new global::Worldloom.Features.Building.Domain.Blueprint("v3_techo45", "Casa con techo a 45°", 5L, 3L, ps);
    }))();
    /// <summary>
    /// v3 etapa 2b (`construccion_v3.md` §2.1, §2.2): adelante, una pared de
    /// cada material en fila sobre pisos (madera, troncos, piedra, sillar,
    /// ladrillo, adobe); atrás, una cabaña de troncos de 4 × 2 con marco de
    /// puerta y dos de ventana (atrás y al costado −x) y techo de tejas a
    /// cuatro aguas (faldones y las cuatro esquinas exteriores).
    /// </summary>
    public static readonly global::Worldloom.Features.Building.Domain.Blueprint KitCabin = ((System.Func<global::Worldloom.Features.Building.Domain.Blueprint>)(() =>
    {
        const double e = 0.0;
        const double s = 3.141592653589793;
        const double w = 1.5707963267948966;
        var ps = D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l9_ =>
        {
            foreach (var it10_ in DartList<string>.Unmodifiable(new string[]
            {
                Pieces.Pared,
                Pieces.ParedTroncos,
                Pieces.ParedPiedra,
                Pieces.ParedSillar,
                Pieces.ParedLadrillo,
                Pieces.ParedAdobe,
            }).Indexed)
            {
                long i = it10_.Item1;
                var t = it10_.Item2;
                l9_.AddAll(DartList<(double H, string Type, double X, double Yaw, double Z)>.Of(new (double H, string Type, double X, double Yaw, double Z)[]
                {
                    (H: 0.0, Type: Pieces.Suelo, X: (i + 0.5) * C, Yaw: 0.0, Z: 0.5 * C),
                    (H: 0.0, Type: t, X: (i + 0.5) * C, Yaw: 0.0, Z: C),
                }));
            }
            for (long i = 1; i <= 4; i++)
            {
                for (long j = 3; j <= 4; j++)
                {
                    l9_.Add((H: 0.0, Type: Pieces.Suelo, X: (i + 0.5) * C, Yaw: 0.0, Z: (j + 0.5) * C));
                }
            }
            for (long i = 1; i <= 4; i++)
            {
                l9_.AddAll(DartList<(double H, string Type, double X, double Yaw, double Z)>.Of(new (double H, string Type, double X, double Yaw, double Z)[]
                {
                    (H: 0.0, Type: Pieces.ParedTroncos, X: (i + 0.5) * C, Yaw: 0.0, Z: 3L * C),
                    (H: 0.0, Type: ((string)(i switch
                    {
                        2 => Pieces.MarcoPuertaTroncos,
                        3 => Pieces.MarcoVentanaTroncos,
                        _ => Pieces.ParedTroncos,
                    })), X: (i + 0.5) * C, Yaw: 0.0, Z: 5L * C),
                }));
            }
            foreach (double x in DartList<double>.Of(new double[] { 1L * C, 5L * C }))
            {
                for (long j = 3; j <= 4; j++)
                {
                    l9_.Add((H: 0.0, Type: (x < C * 1.5 && (j == 4)) ? Pieces.MarcoVentanaTroncos : Pieces.ParedTroncos, X: x, Yaw: w, Z: (j + 0.5) * C));
                }
            }
            for (long i = 2; i <= 3; i++)
            {
                l9_.AddAll(DartList<(double H, string Type, double X, double Yaw, double Z)>.Of(new (double H, string Type, double X, double Yaw, double Z)[]
                {
                    (H: 0.0, Type: Pieces.TechoTejas, X: (i + 0.5) * C, Yaw: e, Z: 3.5 * C),
                    (H: 0.0, Type: Pieces.TechoTejas, X: (i + 0.5) * C, Yaw: s, Z: 4.5 * C),
                }));
            }
            l9_.Add((H: 0.0, Type: Pieces.EsquinaExtTejas, X: 1.5 * C, Yaw: e, Z: 3.5 * C));
            l9_.Add((H: 0.0, Type: Pieces.EsquinaExtTejas, X: 4.5 * C, Yaw: w, Z: 3.5 * C));
            l9_.Add((H: 0.0, Type: Pieces.EsquinaExtTejas, X: 4.5 * C, Yaw: s, Z: 4.5 * C));
            l9_.Add((H: 0.0, Type: Pieces.EsquinaExtTejas, X: 1.5 * C, Yaw: -w, Z: 4.5 * C));
        });
        return new global::Worldloom.Features.Building.Domain.Blueprint("v3_kit", "Cabaña de troncos y materiales", 6L, 5L, ps);
    }))();
    public static readonly DartList<string> _holedTypes = DartList<string>.Unmodifiable(new string[]
    {
        Pieces.ParedPiedra,
        Pieces.ParedLadrillo,
        Pieces.Pared,
        Pieces.ParedAdobe,
        Pieces.ParedSillar,
    });
    /// <summary>
    /// v3 etapa 3 (`construccion_v3.md` §5): una pared de cada material en
    /// fila (en z = c), con pisos delante; [holeMasks] dice qué huecos le
    /// abre la prueba a cada una.
    /// </summary>
    public static readonly global::Worldloom.Features.Building.Domain.Blueprint HoledWalls = new global::Worldloom.Features.Building.Domain.Blueprint("v3_ventanas", "Paredes con ventanas", 5L, 2L, D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l12_ =>
    {
        foreach (var it13_ in _holedTypes.Indexed)
        {
            long i = it13_.Item1;
            var t = it13_.Item2;
            l12_.Add((H: 0.0, Type: t, X: (i + 0.5) * C, Yaw: 0.0, Z: C));
        }
        for (long i = 0; i < 5; i++)
        {
            l12_.Add((H: 0.0, Type: Pieces.Suelo, X: (i + 0.5) * C, Yaw: 0.0, Z: 0.5 * C));
        }
    }));
    /// <summary>
    /// Los huecos de cada pared de [holedWalls]: puerta en la piedra,
    /// ventana con vidrio en el ladrillo, dos ventanitas en la madera,
    /// puerta y ventana en el adobe, ventana grande con vidrio en el sillar.
    /// </summary>
    public static readonly DartMap<string, long> HoleMasks = new DartMap<string, long>
    {
        { Pieces.ParedPiedra, _cells(DartList<(long, long)>.Of(new (long, long)[] { (0L, 1L), (0L, 2L), (1L, 1L), (1L, 2L), (2L, 1L), (2L, 2L) })) },
        { Pieces.ParedLadrillo, _cells(DartList<(long, long)>.Of(new (long, long)[] { (2L, 1L), (2L, 2L) }), glass: true) },
        { Pieces.Pared, _cells(DartList<(long, long)>.Of(new (long, long)[] { (2L, 0L), (2L, 3L) })) },
        { Pieces.ParedAdobe, _cells(DartList<(long, long)>.Of(new (long, long)[] { (0L, 1L), (1L, 1L), (2L, 1L), (2L, 3L) })) },
        { Pieces.ParedSillar, _cells(DartList<(long, long)>.Of(new (long, long)[] { (1L, 1L), (1L, 2L), (2L, 1L), (2L, 2L) }), glass: true) },
    };
    /// <summary>
    /// Una montura de tierra de tamaño 1,2 (asiento a 0,7 u, como las de
    /// `mount_tuning.dart`).
    /// </summary>
    public static readonly FlightTuning Mount = new FlightTuning(walkSpeed: 3.5, runSpeed: 8.0, groundOffset: 0.7, bodyRadius: 0.36, jumpLift: 4.5, stepDownToFall: 0.6, faceTurnRate: 3.0);

    public static long _cells(DartList<(long, long)> rc, bool glass = false)
    {
        long m = 0;
        foreach (var it14_ in rc)
        {
            long r = it14_.Item1;
            long col = it14_.Item2;
            m |= D.Shl(1L, (r * 4 + col));
        }
        return glass ? m | (D.Shl(m, 16)) : m;
    }

    /// <summary>
    /// Las piezas de la prueba en [pieces] (la obra ya construida): la
    /// escalera, un piso alto que no esté sobre ella, una pared, la puerta y
    /// una cerca. null si falta alguna.
    /// </summary>
    public static (PieceRecord Door, PieceRecord Fence, PieceRecord Stair, PieceRecord Upper, PieceRecord Wall)? Find(DartList<PieceRecord> pieces)
    {
        PieceRecord of(string type, System.Func<PieceRecord, bool> ok = null)
        {
            foreach (var p in pieces)
            {
                if ((p.Type == type) && ((ok is null) || ok(p)))
                {
                    return p;
                }
            }
            return null;
        }
        var stair = of(Pieces.Escalera);
        var door = of(Pieces.Puerta);
        if ((stair is null) || (door is null))
        {
            return null;
        }
        // Una pared que no sea la puerta y esté lejos de las puntas (la del
        // medio de la hilera), un piso alto a una celda de la punta de la
        // escalera y una cerca del medio.
        var (dax, daz) = (System.Math.Cos(door.Yaw), System.Math.Sin(door.Yaw));
        var wall = of(Pieces.Pared, (PieceRecord p) =>
        {
            double along = (p.X - door.X) * dax + (p.Z - door.Z) * daz;
            return System.Math.Abs((along - C)) < 0.05 && System.Math.Abs((p.H - door.H)) < 0.05;
        });
        var (ux, uz) = _rise(stair);
        var upper = of(Pieces.Suelo, (PieceRecord p) =>
        {
            double tx = stair.X + ux * C;
            double tz = stair.Z + uz * C;
            return p.H > stair.H + (L / 2L) && System.Math.Abs((p.X - tx)) < 0.05 && System.Math.Abs((p.Z - tz)) < 0.05;
        });
        var fences = D.Build(new DartList<PieceRecord>(), l15_ =>
        {
            foreach (var p in pieces)
            {
                if (p.Type == Pieces.Cerca)
                {
                    l15_.Add(p);
                }
            }
        });
        if ((wall is null) || (upper is null) || fences.Length < 3)
        {
            return null;
        }
        return (Door: door, Fence: fences[1], Stair: stair, Upper: upper, Wall: wall);
    }

    /// <summary>Hacia dónde sube la escalera, en el plano de la base (unitario).</summary>
    public static (double, double) _rise(PieceRecord s)
    {
        return (-System.Math.Sin(s.Yaw), System.Math.Cos(s.Yaw));
    }

    /// <summary>La normal y el largo de una pieza de borde, en el plano de la base.</summary>
    public static ((double, double), (double, double)) _edge(PieceRecord p)
    {
        return ((System.Math.Cos(p.Yaw), System.Math.Sin(p.Yaw)), (-System.Math.Sin(p.Yaw), System.Math.Cos(p.Yaw)));
    }

    /// <summary>
    /// Corre todo y arma el texto de `prueba_obra.txt`: la primera línea
    /// resume; cada otra es «BIEN», «FALLA» o «NOTA» con lo que pasó.
    /// </summary>
    public static string Report(BuildBase @base, DartList<PieceRecord> pieces, System.Func<Vector3, double> ground, System.Func<Vector3, double, Vector3> push, System.Action<bool> setDoor)
    {
        (PieceRecord Door, PieceRecord Fence, PieceRecord Stair, PieceRecord Upper, PieceRecord Wall)? found = Find(pieces);
        if (found is null)
        {
            return ("Prueba de obra: no encontré la escalera, el piso alto, la " + "pared, la puerta y la cerca en la obra");
        }
        DartList<string> lines = new DartList<string>();
        long ok = 0;
        long bad = 0;
        void check(bool good, string what, string detail)
        {
            if (good)
            {
                ok++;
            }
            else
            {
                bad++;
            }
            lines.Add($"{(good ? "BIEN " : "FALLA")}  {what}  ·  {detail}");
        }
        void note(string what, string detail)
        {
            lines.Add($"NOTA   {what}  ·  {detail}");
        }
        string u(double v)
        {
            return $"{DartString.ReplaceAll(D.ToStringAsFixed(v, 2L), ".", ",")} u";
        }
        var foot = new ProbeYard(@base, pieces, ground: ground, push: push);
        var ride = new ProbeYard(@base, pieces, ground: ground, push: push, mounted: true);
        var r16_ = found.Value;
        var stair = r16_.Stair;
        var upper = r16_.Upper;
        var wall = r16_.Wall;
        var door = r16_.Door;
        var fence = r16_.Fence;
        var (ux, uz) = _rise(stair);
        var (px, pz) = (uz, -ux);
        double top = upper.H + WalkSurfaces.SlabTop;
        // ── La escalera, a pie ──
        foreach (bool run in DartList<bool>.Of(new bool[] { false, true }))
        {
            string how = run ? "corriendo" : "caminando";
            (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) up = ObraProbeLib.ProbeWalk(foot, stair.X - ux * 1.4 * C, stair.Z - uz * 1.4 * C, ux, uz, seconds: 4.0, reach: 3.2 * C, boost: run, h: stair.H + 0.1);
            check(System.Math.Abs((up.Feet - top)) < 0.05 && (!up.Fell), $"a pie, sube la escalera {how}", ($"pies a {u(up.Feet)}; el piso alto, a {u(top)}" + $"{(up.Fell ? "; se cayó" : "")}"));
            (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) down = ObraProbeLib.ProbeWalk(foot, stair.X + ux * 2.2 * C, stair.Z + uz * 2.2 * C, -ux, -uz, seconds: 4.0, reach: 3.4 * C, boost: run, h: top);
            check(down.Feet < stair.H + 0.1 && (!down.Fell) && down.Path > 2.2 * C, $"a pie, baja la escalera {how}", ($"pies a {u(down.Feet)}; anduvo {u(down.Path)}" + $"{(down.Fell ? "; se cayó" : "")}"));
        }
        // De costado, contra la parte alta: no se atraviesa.
        foreach (double s in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            double ax = stair.X + ux * 0.3 * C;
            double az = stair.Z + uz * 0.3 * C;
            (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = ObraProbeLib.ProbeWalk(foot, ax + px * s * 1.2, az + pz * s * 1.2, (-px) * s, (-pz) * s, seconds: 1.5, h: stair.H + 0.1);
            double side = (w.X - ax) * px * s + (w.Z - az) * pz * s;
            check(side > 0L, "a pie, contra la escalera de costado", $"quedó a {u(side)} de su eje");
        }
        // Saltando bajo el piso alto: da la cabeza, no se sube.
        {
            (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = ObraProbeLib.ProbeWalk(foot, upper.X, upper.Z, px, pz, seconds: 1.2, boost: false, h: stair.H, jumpAt: 0.05, pace: 0.1);
            check(w.MaxFeet < upper.H - 0.05, "a pie, salta bajo el piso alto", $"pies hasta {u(w.MaxFeet)}; el piso, a {u(upper.H)}");
        }
        // ── Pared, puerta y cerca ──
        void against(ProbeYard yard, FlightTuning t, string who, PieceRecord p, string what)
        {
            var r17_ = _edge(p);
            double ax = r17_.Item1.Item1;
            double az = r17_.Item1.Item2;
            double nx = r17_.Item2.Item1;
            double nz = r17_.Item2.Item2;
            foreach (double s in DartList<double>.Of(new double[] { -1.0, 1.0 }))
            {
                foreach (var it18_ in DartList<(double, string)>.Of(new (double, string)[] { (0.0, "de frente"), (0.6, "en diagonal") }))
                {
                    double k = it18_.Item1;
                    var name = it18_.Item2;
                    double dx = (-nx) * s * 0.8 + ax * k;
                    double dz = (-nz) * s * 0.8 + az * k;
                    // Caminando y poco rato: de lado se resbala, pero no llega a
                    // dar la vuelta a la punta de la hilera.
                    (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = ObraProbeLib.ProbeWalk(yard, p.X + nx * s * 1.0 - ax * k * 0.8, p.Z + nz * s * 1.0 - az * k * 0.8, (k == 0) ? (-nx) * s : dx, (k == 0) ? (-nz) * s : dz, seconds: (t.GroundOffset > 0.3) ? 0.6 : 0.9, boost: false, tuning: t, h: p.H);
                    double side = (w.X - p.X) * nx * s + (w.Z - p.Z) * nz * s;
                    check(side > 0L, $"{who}, contra {what} {name}", $"quedó a {u(side)} de su línea");
                }
            }
        }
        against(foot, new FlightTuning(), "a pie", wall, "la pared");
        against(foot, new FlightTuning(), "a pie", fence, "la cerca");
        against(ride, Mount, "montado", wall, "la pared");
        against(ride, Mount, "montado", fence, "la cerca");
        // La puerta (§7.3): cerrada no deja pasar; abierta, el hueco sí y el
        // marco no.
        {
            var r19_ = _edge(door);
            double ax = r19_.Item1.Item1;
            double az = r19_.Item1.Item2;
            double nx = r19_.Item2.Item1;
            double nz = r19_.Item2.Item2;
            setDoor(false);
            foreach (double s in DartList<double>.Of(new double[] { -1.0, 1.0 }))
            {
                (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w2 = ObraProbeLib.ProbeWalk(foot, door.X + nx * s * 1.0, door.Z + nz * s * 1.0, (-nx) * s, (-nz) * s, seconds: 1.2, boost: false, h: door.H);
                double side2 = (w2.X - door.X) * nx * s + (w2.Z - door.Z) * nz * s;
                check(side2 > 0L, "a pie, contra la puerta cerrada", $"quedó a {u(side2)} de su línea");
                (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) m = ObraProbeLib.ProbeWalk(ride, door.X + nx * s * 1.5, door.Z + nz * s * 1.5, (-nx) * s, (-nz) * s, seconds: 1.2, boost: false, tuning: Mount, h: door.H);
                double mSide = (m.X - door.X) * nx * s + (m.Z - door.Z) * nz * s;
                check(mSide > 0L, "montado, contra la puerta cerrada", $"quedó a {u(mSide)} de su línea");
            }
            setDoor(true);
            foreach (double s in DartList<double>.Of(new double[] { -1.0, 1.0 }))
            {
                (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w2 = ObraProbeLib.ProbeWalk(foot, door.X + nx * s * 1.0, door.Z + nz * s * 1.0, (-nx) * s, (-nz) * s, seconds: 1.2, boost: false, h: door.H);
                double side2 = (w2.X - door.X) * nx * s + (w2.Z - door.Z) * nz * s;
                check(side2 < (-0.5), "a pie, pasa por la puerta abierta", $"quedó a {u(-side2)} del otro lado");
                (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) m = ObraProbeLib.ProbeWalk(foot, door.X + nx * s * 1.0 + ax * 0.37, door.Z + nz * s * 1.0 + az * 0.37, (-nx) * s, (-nz) * s, seconds: 1.2, boost: false, h: door.H);
                double mSide = (m.X - door.X) * nx * s + (m.Z - door.Z) * nz * s;
                double off = System.Math.Abs(((m.X - door.X) * ax + (m.Z - door.Z) * az));
                // Puede resbalar al hueco y pasar por él; por el marco, no.
                check(mSide > 0L || off < 0.2, "a pie, contra el marco de la puerta", $"quedó a {u(mSide)} de su línea y a {u(off)} del medio");
            }
            (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = ObraProbeLib.ProbeWalk(ride, door.X + nx * 1.5, door.Z + nz * 1.5, -nx, -nz, seconds: 1.5, boost: false, tuning: Mount, h: door.H);
            double side = (w.X - door.X) * nx + (w.Z - door.Z) * nz;
            note("montado, por la puerta abierta", (side < 0L) ? "cabe y pasa" : $"no cabe (quedó a {u(side)})");
            setDoor(false);
        }
        // Resbalar a lo largo de la pared sin trabarse.
        {
            var r20_ = _edge(wall);
            double ax = r20_.Item1.Item1;
            double az = r20_.Item1.Item2;
            double nx = r20_.Item2.Item1;
            double nz = r20_.Item2.Item2;
            (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = ObraProbeLib.ProbeWalk(foot, wall.X + nx * 0.5 - ax * 0.3, wall.Z + nz * 0.5 - az * 0.3, (-nx) * 0.5 + ax, (-nz) * 0.5 + az, seconds: 0.5, boost: false, h: wall.H);
            check(w.Path > 0.5 * 0.5 * 2.2, "a pie, se resbala por la pared", $"anduvo {u(w.Path)} en 0,5 s");
        }
        // Montado, contra la escalera de costado y de frente.
        {
            double ax = stair.X + ux * 0.3 * C;
            double az = stair.Z + uz * 0.3 * C;
            (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) w = ObraProbeLib.ProbeWalk(ride, ax + px * 1.5, az + pz * 1.5, -px, -pz, seconds: 1.5, tuning: Mount, h: stair.H);
            double side = (w.X - ax) * px + (w.Z - az) * pz;
            check(side > 0L, "montado, contra la escalera de costado", $"quedó a {u(side)} de su eje");
        }
        // Montado, la escalera (§7.3): la montura de tierra sube y baja.
        foreach (bool run in DartList<bool>.Of(new bool[] { false, true }))
        {
            string how = run ? "corriendo" : "caminando";
            (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) up = ObraProbeLib.ProbeWalk(ride, stair.X - ux * 1.4 * C, stair.Z - uz * 1.4 * C, ux, uz, seconds: 3.0, reach: 3.4 * C, boost: run, tuning: Mount, h: stair.H);
            check(System.Math.Abs((up.Feet - top)) < 0.05 && (!up.Fell), $"montado, sube la escalera {how}", ($"pies a {u(up.Feet)}; el piso alto, a {u(top)}" + $"{(up.Fell ? "; se cayó" : "")}"));
            (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) down = ObraProbeLib.ProbeWalk(ride, stair.X + ux * 2.2 * C, stair.Z + uz * 2.2 * C, -ux, -uz, seconds: 3.0, reach: 3.4 * C, boost: run, tuning: Mount, h: top);
            check(down.Feet < stair.H + 0.1 && down.Path > 2.2 * C, $"montado, baja la escalera {how}", $"pies a {u(down.Feet)}; anduvo {u(down.Path)}");
        }
        return D.Build(new DartList<string>(), l21_ =>
        {
            l21_.Add($"Prueba de obra: {ok} bien, {bad} fallas");
            l21_.AddAll(lines);
        }).Join("\n");
    }
}
public static partial class ObraProbeLib
{

    /// <summary>
    /// Camina (o corre) desde (x, z) de la base hacia (dirX, dirZ) durante
    /// [seconds] a 120 Hz, como `FixedStep`, con la física de verdad. Arranca
    /// apoyado en lo que haya en (x, z) a la altura [h] (o debajo). [jumpAt]:
    /// salta en ese segundo; [reach]: para al avanzar eso; [pace]: cuánto
    /// del stick (1 entero, 0,1 casi quieto).
    /// </summary>
    public static (double Feet, bool Fell, double MaxFeet, double MinFeet, double Path, DartList<(double, double, double)> Track, double X, double Z) ProbeWalk(ProbeYard yard, double x, double z, double dirX, double dirZ, double seconds = 3.0, bool boost = true, double h = 0.0, FlightTuning tuning = null, double? jumpAt = default, double? reach = default, double pace = 1.0)
    {
        tuning ??= new FlightTuning();
        var f = yard.F;
        // Apoyado: el piso más alto que no pase de h (o el terreno).
        var guess = f.ToWorld(x, z, h + tuning.GroundOffset);
        var d0 = guess.Normalized();
        var o22_ = yard;
        o22_.Feet = h;
        o22_.Radius = guess.Length;
        var start = d0 * (yard.SurfaceRadius(d0) + tuning.GroundOffset);
        var dir = ((f.East * dirX) + (f.North * dirZ));
        dir.Normalize();
        var s = new FlightState(position: start, forward: dir.Clone());
        var phys = new FlightPhysics(world: yard, abilities: BirdLib.WalkerAbilities, canFly: false, tuning: tuning);
        double n = System.Math.Sqrt(dirX * dirX + dirZ * dirZ);
        double ux = dirX / n;
        double uz = dirZ / n;
        double minFeet = DartDouble.Infinity;
        double maxFeet = -DartDouble.Infinity;
        double path = 0.0;
        bool fell = false;
        (double H, double X, double Z) first = f.ToLocal(s.Position);
        (double H, double X, double Z) last = first;
        var track = DartList<(double, double, double)>.Of(new (double, double, double)[]
        {
            (first.X, first.Z, first.H - tuning.GroundOffset),
        });
        const double dt = 0.008333333333333333;
        long steps = D.Round((seconds / dt));
        for (long k = 0; k < steps; k++)
        {
            (double H, double X, double Z) me = f.ToLocal(s.Position);
            var o23_ = yard;
            o23_.Feet = me.H - tuning.GroundOffset;
            o23_.Radius = s.Position.Length;
            bool jump = (jumpAt is not null) && (k == D.Round((jumpAt.Value / dt)));
            phys.Step(s, new FlightInput(walk: dir * pace, boost: boost, action: jump), dt);
            (double H, double X, double Z) now = f.ToLocal(s.Position);
            // Saltando, la cabeza da contra lo de arriba (como el juego,
            // `BuildingController._updateFloors`).
            if ((!yard.Mounted) && (s.Mode != MotionMode.Grounded))
            {
                double? most = yard.Walk.Headroom(now.X, now.Z, yard.Feet);
                double feetNow = now.H - tuning.GroundOffset;
                if ((most is not null) && feetNow > most.Value)
                {
                    s.Position = s.Position - (s.Position.Normalized() * (feetNow - most.Value));
                    s.Climb = System.Math.Min(s.Climb, 0.0);
                    now = f.ToLocal(s.Position);
                }
            }
            if ((s.Mode == MotionMode.Falling) && (jumpAt is null))
            {
                fell = true;
            }
            path += System.Math.Sqrt((now.X - last.X) * (now.X - last.X) + (now.Z - last.Z) * (now.Z - last.Z));
            last = now;
            double feet = now.H - tuning.GroundOffset;
            minFeet = System.Math.Min(minFeet, feet);
            maxFeet = System.Math.Max(maxFeet, feet);
            track.Add((now.X, now.Z, feet));
            if ((reach is not null) && (now.X - first.X) * ux + (now.Z - first.Z) * uz >= reach.Value)
            {
                break;
            }
        }
        (double H, double X, double Z) end = f.ToLocal(s.Position);
        return (Feet: end.H - tuning.GroundOffset, Fell: fell, MaxFeet: maxFeet, MinFeet: minFeet, Path: path, Track: track, X: end.X, Z: end.Z);
    }
}
