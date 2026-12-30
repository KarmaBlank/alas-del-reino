// Traducido de features/works/domain/tower_plan.dart.
#nullable disable
namespace Worldloom.Features.Works.Domain;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// La torre del hilo (`obras_grandes.md` §4): cuatro tramos de piezas de
/// siempre, en una huella de [size] × [size] celdas con el corazón en el
/// medio. Los niveles son absolutos: el tramo 2 arranca donde termina el 1.
/// </summary>
public static partial class TowerPlan
{
    public const long Size = 8;
    public const long Stages = 4;
    /// <summary>Niveles del pie y del fuste, y dónde queda la cámara.</summary>
    public const long FootLevels = 3;
    /// <summary>Niveles del pie y del fuste, y dónde queda la cámara.</summary>
    public const long ShaftLevels = 9;
    public const long Chamber = 12;
    /// <summary>La punta de la aguja (u sobre el piso): de ahí sale el hilo.</summary>
    public const double Tip = 12.495;
    public const double _n = 0.0;
    public const double _s = 3.141592653589793;
    public const double _e = -1.5707963267948966;
    public const double _w = 1.5707963267948966;
    public static readonly DartList<Blueprint> All = DartList<Blueprint>.Of(new Blueprint[] { _foot(), _shaft(), _chamber(), _crown() });

    public static Blueprint _foot()
    {
        var p = new Draft();
        p.Floor(Pieces.SueloPiedra, 0L, Size, 0L);
        for (long lvLoop = 0; lvLoop < FootLevels; lvLoop++)
        {
            long lv = lvLoop;
            // La vuelta de afuera: un arco ancho al medio de cada lado.
            p.Ring(0L, Size, lv, (long k) =>
            {
                if ((k == 3) || (k == 4))
                {
                    return (lv == 0) ? Pieces.Arco : Pieces.MarcoVentanaPiedra;
                }
                return ((lv == 1) && ((k == 1) || (k == 6))) ? Pieces.MarcoVentanaPiedra : Pieces.ParedPiedra;
            });
            p.Ring(2L, 6L, lv, (long k) =>
            {
                if (lv == 0)
                {
                    return ((k == 1) || (k == 2)) ? Pieces.Arco : Pieces.ParedPiedra;
                }
                return Pieces.ParedPiedra;
            });
            p.Ladder(lv);
        }
        // La terraza del pie.
        for (long i = 0; i < Size; i++)
        {
            for (long j = 0; j < Size; j++)
            {
                if (i >= 2 && i < 6 && j >= 2 && j < 6)
                {
                    continue;
                }
                p.Cell(Pieces.SueloPiedra, i, j, FootLevels);
            }
        }
        p.Ring(0L, Size, FootLevels, (long _1) => Pieces.MuroBajo);
        return p.Done("torre_pie", "Pie de la torre");
    }

    public static Blueprint _shaft()
    {
        var p = new Draft();
        for (long kLoop = 0; kLoop < ShaftLevels; kLoop++)
        {
            long k = kLoop;
            long lv = FootLevels + k;
            // Una ventana que sube girando con el fuste; abajo, la puerta a la
            // terraza.
            p.RingSides(2L, 6L, lv, (long side, long i) =>
            {
                if ((k == 0) && (side == 0) && (i == 1))
                {
                    return Pieces.MarcoPuertaSillar;
                }
                return (((D.Mod((side * 4 + i), 16)) == (D.Mod((k * 3 + 6), 16))) || ((D.Mod((side * 4 + i), 16)) == (D.Mod((k * 3 + 14), 16)))) ? Pieces.MarcoVentanaSillar : Pieces.ParedSillar;
            });
            if ((D.Mod(k, 3)) == 0)
            {
                p.Landing(lv);
            }
            p.Ladder(lv);
        }
        return p.Done("torre_fuste", "Fuste de la torre");
    }

    public static Blueprint _chamber()
    {
        var p = new Draft();
        const long lv = 12;
        p.Landing(lv);
        // La galería, una celda afuera del fuste, con sus tornapuntas.
        for (long i = 1; i < 7; i++)
        {
            for (long j = 1; j < 7; j++)
            {
                if ((i == 1) || (i == 6) || (j == 1) || (j == 6))
                {
                    p.Cell(Pieces.SueloSillar, i, j, lv);
                }
            }
        }
        for (long k = 2; k <= 6; k++)
        {
            p.Ez(Pieces.VigaDiagonal45, k, 1L, lv - 1, _e);
            p.Ez(Pieces.VigaDiagonal45, k, 6L, lv - 1, _w);
            p.Ex(Pieces.VigaDiagonal45, 1L, k, lv - 1, _s);
            p.Ex(Pieces.VigaDiagonal45, 6L, k, lv - 1, _n);
        }
        p.Ring(1L, 7L, lv, (long _1) => Pieces.Baranda);
        for (long hLoop = 0; hLoop < 2; hLoop++)
        {
            long h = hLoop;
            p.RingSides(2L, 6L, lv + h, (long side, long i) =>
            {
                if ((h == 0) && (i == 1))
                {
                    return Pieces.MarcoPuertaSillar;
                }
                return ((i == 0) || (i == 3)) ? Pieces.ParedSillar : Pieces.MarcoVentanaSillar;
            });
            foreach (long i in DartList<long>.Unmodifiable(new long[] { 1L, 3L, 5L, 7L }))
            {
                foreach (long j in DartList<long>.Unmodifiable(new long[] { 1L, 3L, 5L, 7L }))
                {
                    if ((i == 1) || (i == 7) || (j == 1) || (j == 7))
                    {
                        p.Vert(Pieces.Columna, i, j, lv + h);
                    }
                }
            }
        }
        return p.Done("torre_camara", "Cámara de la torre");
    }

    public static Blueprint _crown()
    {
        var p = new Draft();
        // El remate del fuste, que carga las vueltas de adentro.
        p.Ring(2L, 6L, Chamber + 2, (long k) => Pieces.ParedSillar);
        p.Vert(Pieces.Columna, 4L, 4L, Chamber);
        for (long h = 1; h < 4; h++)
        {
            p.Vert(Pieces.Columna, 4L, 4L, Chamber + h);
        }
        // La aguja: seis celdas en tres vueltas. Un techo del nivel n va encima
        // de las paredes del nivel n.
        const long lv = 13;
        for (long r = 0; r < 3; r++)
        {
            long a = 1 + r;
            long b = 6 - r;
            long y = lv + r;
            p.Cell(Pieces.EsquinaExt45Tejas, a, a, y, _n);
            p.Cell(Pieces.EsquinaExt45Tejas, b, a, y, _w);
            p.Cell(Pieces.EsquinaExt45Tejas, b, b, y, _s);
            p.Cell(Pieces.EsquinaExt45Tejas, a, b, y, _e);
            for (long k = a + 1; k < b; k++)
            {
                p.Cell(Pieces.Faldon45Tejas, k, a, y, _n);
                p.Cell(Pieces.Faldon45Tejas, k, b, y, _s);
                p.Cell(Pieces.Faldon45Tejas, a, k, y, _e);
                p.Cell(Pieces.Faldon45Tejas, b, k, y, _w);
            }
        }
        foreach (var it1_ in DartList<(double, double)>.Unmodifiable(new (double, double)[]
        {
            (1.4, 1.4),
            (6.6, 1.4),
            (6.6, 6.6),
            (1.4, 6.6),
        }))
        {
            double x = it1_.Item1;
            double z = it1_.Item2;
            p.Free(Pieces.FarolCobre, x, z, Chamber);
        }
        return p.Done("torre_corona", "Corona de la torre");
    }
}

public partial class Draft
{
    public const double C = 0.7;
    public const double L = 0.735;
    public readonly DartList<(double H, string Type, double X, double Yaw, double Z)> Pieces = new DartList<(double H, string Type, double X, double Yaw, double Z)>();

    public void _add(string t, double x, double z, double h, double yaw)
    {
        Pieces.Add((H: h, Type: t, X: x, Yaw: D.Mod(yaw, (2L * System.Math.PI)), Z: z));
    }

    public void Cell(string t, long i, long j, long lv, double yaw = 0.0)
    {
        _add(t, (i + 0.5) * C, (j + 0.5) * C, lv * L, yaw);
    }

    public void Ex(string t, long i, long j, long lv, double yaw = 0.0)
    {
        _add(t, (i + 0.5) * C, j * C, lv * L, yaw);
    }

    public void Ez(string t, long i, long j, long lv, double yaw = 1.5707963267948966)
    {
        _add(t, i * C, (j + 0.5) * C, lv * L, yaw);
    }

    public void Vert(string t, long i, long j, long lv)
    {
        _add(t, i * C, j * C, lv * L, 0.0);
    }

    public void Free(string t, double x, double z, long lv)
    {
        _add(t, x * C, z * C, lv * L, 0.0);
    }

    public void Floor(string t, long a, long b, long lv)
    {
        for (long i = a; i < b; i++)
        {
            for (long j = a; j < b; j++)
            {
                Cell(t, i, j, lv);
            }
        }
    }

    /// <summary>Los cuatro lados del cuadrado de [a] a [b]; [pick] elige por celda.</summary>
    public void Ring(long a, long b, long lv, System.Func<long, string> pick)
    {
        RingSides(a, b, lv, (long _1, long k) => pick(k));
    }

    public void RingSides(long a, long b, long lv, System.Func<long, long, string> pick)
    {
        for (long k = 0; k < b - a; k++)
        {
            Ex(pick(0L, k), a + k, a, lv, System.Math.PI);
            Ez(pick(1L, k), b, a + k, lv);
            Ex(pick(2L, k), a + k, b, lv);
            Ez(pick(3L, k), a, a + k, lv);
        }
    }

    /// <summary>La escala de mano y el rellano con su hueco, dentro del fuste.</summary>
    public void Ladder(long lv)
    {
        Ex(global::Worldloom.Features.Building.Domain.Pieces.EscaleraMano, 5L, 3L, lv);
    }

    public void Landing(long lv)
    {
        for (long i = 2; i < 6; i++)
        {
            for (long j = 2; j < 6; j++)
            {
                if ((i == 5) && (j == 3))
                {
                    continue;
                }
                Cell(global::Worldloom.Features.Building.Domain.Pieces.Suelo, i, j, lv);
            }
        }
    }

    public Blueprint Done(string id, string name)
    {
        return new Blueprint(id, name, TowerPlan.Size, TowerPlan.Size, Pieces);
    }
}
