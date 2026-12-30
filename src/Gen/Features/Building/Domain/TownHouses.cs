// Traducido de features/building/domain/town_houses.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>
/// Casas con carácter para las aldeas (`aldeas_y_liga.md` §17), hechas solo
/// con piezas que el jugador también tiene: se pueden copiar como plano.
/// Dart puro.
/// </summary>
public static partial class TownHouses
{
    // Giros (como `Blueprints`): un techo con yaw 0 sube hacia +z; una pieza
    // de borde con yaw 0 corre en x y con π/2 en z.
    public const double _s = 3.141592653589793;
    // Giros (como `Blueprints`): un techo con yaw 0 sube hacia +z; una pieza
    // de borde con yaw 0 corre en x y con π/2 en z.
    public const double _e = -1.5707963267948966;
    // Giros (como `Blueprints`): un techo con yaw 0 sube hacia +z; una pieza
    // de borde con yaw 0 corre en x y con π/2 en z.
    public const double _w = 1.5707963267948966;
    // Giros (como `Blueprints`): un techo con yaw 0 sube hacia +z; una pieza
    // de borde con yaw 0 corre en x y con π/2 en z.
    public const double _n = 0.0;
    public static readonly DartList<Blueprint> All = DartList<Blueprint>.Of(new Blueprint[] { Farm(), Inn(), Sage(), Forge(), TitanCamp() });

    /// <summary>
    /// Casa de granja en L: planta baja de piedra, cuerpo de 5 × 4 con techo
    /// de paja a 45° y un ala al frente con su propio hastial.
    /// </summary>
    public static Blueprint Farm()
    {
        var p = new Town();
        // El ala (2 × 2) al frente y el cuerpo detrás.
        p.Floor(Pieces.SueloPiedra, 0L, 0L, 2L, 2L);
        p.Floor(Pieces.SueloPiedra, 0L, 2L, 5L, 4L);
        p.Ex(Pieces.MarcoVentanaPiedra, 0L, 0L);
        p.Ex(Pieces.MarcoVentanaPiedra, 1L, 0L);
        p.Ez(Pieces.ParedPiedra, 0L, 0L);
        p.Ez(Pieces.ParedPiedra, 0L, 1L);
        p.Ez(Pieces.MarcoVentanaPiedra, 2L, 0L);
        p.Ez(Pieces.ParedPiedra, 2L, 1L);
        p.Ex(Pieces.MarcoPuertaPiedra, 2L, 2L, yaw: _s);
        p.Ex(Pieces.MarcoVentanaPiedra, 3L, 2L);
        p.Ex(Pieces.ParedPiedra, 4L, 2L);
        for (long i = 0; i < 5; i++)
        {
            p.Ex(D.IsOdd(i) ? Pieces.MarcoVentanaPiedra : Pieces.ParedPiedra, i, 6L);
        }
        p.SteepEnd(0L, 2L, 4L, 0L, Pieces.ParedPiedra, Pieces.MarcoVentanaPiedra, skipFirst: true);
        p.Ez(Pieces.ParedPiedra, 0L, 2L);
        p.SteepEnd(5L, 2L, 4L, 0L, Pieces.ParedPiedra, Pieces.MarcoVentanaPiedra);
        // El ala tiene un piso más, de tablas: su techo llega al caballete.
        p.SteepFront(0L, 0L, 1L);
        p.Floor(Pieces.Suelo, 0L, 0L, 2L, 2L, level: 1L);
        p.SteepRoof(Pieces.Faldon45Tablas, 0L, 2L, 5L, 4L, 0L, skip: DartSet<(long, long)>.Of(new (long, long)[] { (0L, 2L), (1L, 2L), (0L, 3L), (1L, 3L) }));
        for (long j = 0; j < 2; j++)
        {
            p.Cell(Pieces.Faldon45Tablas, 0L, j, level: 1L, yaw: _e);
            p.Cell(Pieces.Faldon45Tablas, 1L, j, level: 1L, yaw: _w);
        }
        p.CrossRoof(0L, 2L, 1L, Pieces.Faldon45Tablas, Pieces.EsquinaInt45Tablas);
        for (long j = 0; j < 3; j++)
        {
            p.Ez((j == 1) ? Pieces.Ventana : Pieces.Pared, 0L, j, level: 1L);
            p.Ez((j == 1) ? Pieces.Ventana : Pieces.Pared, 2L, j, level: 1L);
        }
        p.Band(0L, 0L, 2L, 2L, 1L);
        p.Corners(DartList<(long, long)>.Unmodifiable(new (long, long)[] { (0L, 0L), (2L, 0L), (5L, 2L), (5L, 6L), (0L, 6L) }), 0L);
        p.Chimney(5L, 4L, 3L);
        // La entrada: farol, banco y la leña bajo el alero del costado.
        p.Free(Pieces.Banco, 3.5, 1.7);
        p.Free(Pieces.Farol, 4.6, 1.6);
        p.Free(Pieces.Maceta, 4.1, 0.6);
        p.Free(Pieces.Lenera, 5.5, 3.2, yaw: _w);
        // El huerto cercado, junto a la chimenea.
        for (long i = 5; i < 8; i++)
        {
            p.Ex(Pieces.VallaTablas, i, 6L);
            if (i > 5)
            {
                p.Ex(Pieces.VallaTablas, i, 3L);
            }
        }
        for (long j = 3; j < 6; j++)
        {
            p.Ez(Pieces.VallaTablas, 8L, j);
            p.Free(Pieces.Maceta, 6.5, j + 0.6);
            p.Free(Pieces.Maceta, 7.4, j + 0.6);
        }
        p.Free(Pieces.MesaComer, 2.5, 4.4);
        p.Free(Pieces.Cofre, 0.5, 5.5);
        for (long i = 2; i < 5; i++)
        {
            p.Cell(Pieces.Adoquines, i, 1L);
        }
        p.Cell(Pieces.Adoquines, 2L, 0L);
        return p.Done("casa_granja", "Casa de granja", 8L, 6L);
    }

    /// <summary>
    /// Posada de dos pisos y altillo: abajo piedra, arriba entramado que
    /// vuela sobre una galería de postes, y dos hastiales cruzados al frente.
    /// </summary>
    public static Blueprint Inn()
    {
        var p = new Town();
        const long w = 7;
        p.Floor(Pieces.SueloPiedra, 0L, 1L, w, 4L);
        for (long i = 0; i < w; i++)
        {
            p.Cell(Pieces.Losas, i, 0L);
            p.Ex(((string)(i switch
            {
                3 => Pieces.MarcoPuertaPiedra,
                var c1_ when (c1_ == 1L || c1_ == 5L) => Pieces.MarcoVentanaPiedra,
                _ => Pieces.ParedPiedra,
            })), i, 1L, yaw: (i == 3) ? _s : 0.0);
            p.Ex(D.IsOdd(i) ? Pieces.MarcoVentanaPiedra : Pieces.ParedPiedra, i, 5L);
        }
        for (long j = 1; j < 5; j++)
        {
            p.Ez((j == 2) ? Pieces.MarcoVentanaPiedra : Pieces.ParedPiedra, 0L, j);
            p.Ez((j == 3) ? Pieces.MarcoVentanaPiedra : Pieces.ParedPiedra, w, j);
        }
        // La galería: postes que cargan el piso de arriba, con sus tornapuntas.
        foreach (long i in DartList<long>.Of(new long[] { 0L, 2L, 3L, 4L, 5L, 7L }))
        {
            if ((i == 3) || (i == 4))
            {
                continue;
            }
            p.Vert(Pieces.PosteTroncos, i, 0L);
        }
        // El piso de arriba tapa la galería: una celda más hondo que abajo.
        p.Floor(Pieces.Suelo, 0L, 0L, w, 5L, level: 1L, except: DartSet<(long, long)>.Of(new (long, long)[] { (6L, 4L) }));
        p.Cell(Pieces.Escalera, 6L, 4L, yaw: _w);
        p.Band(0L, 0L, w, 5L, 1L);
        const long l = 1;
        for (long i = 0; i < w; i++)
        {
            p.Ex(((i == 2) || (i == 4)) ? Pieces.ParedSillar : Pieces.MarcoVentanaSillar, i, 0L, level: l);
            p.Ex(D.IsOdd(i) ? Pieces.MarcoVentanaSillar : Pieces.ParedSillar, i, 5L, level: l);
        }
        // Dos frentes altos: su techo sale un nivel arriba y muere en el
        // caballete grande; a los lados, la pared que queda entre los dos.
        var fronts = new DartSet<(long, long)>();
        foreach (long a in DartList<long>.Of(new long[] { 0L, 5L }))
        {
            p.SteepFront(a, 0L, l + 1);
            fronts.AddAll(DartList<(long, long)>.Of(new (long, long)[] { (a, 0L), (a + 1, 0L), (a, 1L), (a + 1, 1L) }));
            p.CrossRoof(a, 0L, l + 1, Pieces.Faldon45Tejas, Pieces.EsquinaInt45Tejas);
            foreach (long x in DartList<long>.Of(new long[] { a, a + 2 }))
            {
                if ((x == 0) || (x == w))
                {
                    p.Ez(Pieces.ParedSillar, x, 0L, level: l);
                }
                p.Ez(Pieces.ParedSillar, x, 0L, level: l + 1);
            }
        }
        p.SteepEndRidge(0L, 0L, 5L, l, skipFirst: true);
        p.SteepEndRidge(w, 0L, 5L, l, skipFirst: true);
        p.SteepRoof(Pieces.Faldon45Tejas, 0L, 0L, w, 5L, l, skip: fronts, ridge: Pieces.Cumbrera45Tejas);
        for (long i = 0; i <= w; i++)
        {
            p.Vert(Pieces.PosteTroncos, i, 0L, level: l);
            p.Vert(Pieces.PosteTroncos, i, 5L, level: l);
        }
        p.Chimney(7L, 3L, 5L);
        // Dos pies derechos adentro, hasta el altillo: cargan el techo.
        foreach (long i in DartList<long>.Of(new long[] { 3L, 4L }))
        {
            p.Vert(Pieces.PosteTroncos, i, 3L, level: l);
            p.Vert(Pieces.PosteTroncos, i, 3L, level: l + 1);
        }
        p.Free(Pieces.Banco, 1.5, 0.6);
        p.Free(Pieces.Banco, 5.5, 0.6);
        p.Free(Pieces.MesaComer, 1.4, 3.4);
        p.Free(Pieces.MesaComer, 4.4, 3.4);
        p.Free(Pieces.FarolCobre, 2.4, 0.35);
        p.Free(Pieces.FarolCobre, 4.6, 0.35);
        p.Free(Pieces.Maceta, 2.25, 0.8);
        p.Free(Pieces.Maceta, 4.75, 0.8);
        return p.Done("posada", "Posada", w + 1, 5L);
    }

    /// <summary>
    /// La casa del sabio: una torre que se abre arriba en un balcón bajo una
    /// aguja grande, y a su pie una casa de tierra con el techo de pasto.
    /// </summary>
    public static Blueprint Sage()
    {
        var p = new Town();
        // La torre ocupa (1..2, 1..2); el balcón la rodea.
        p.Floor(Pieces.SueloSillar, 1L, 1L, 2L, 2L);
        for (long lv = 0; lv < 4; lv++)
        {
            bool top = lv == 3;
            for (long k = 1; k < 3; k++)
            {
                bool door = (lv == 0) && (k == 1) || top && (k == 2);
                p.Ex(door ? Pieces.MarcoPuertaSillar : (top || (lv == (k - 1)) || (lv == 2) && (k == 1)) ? Pieces.MarcoVentanaSillar : Pieces.ParedSillar, k, 1L, level: lv, yaw: door ? _s : 0.0);
                p.Ex(top ? Pieces.MarcoVentanaSillar : Pieces.ParedSillar, k, 3L, level: lv);
                p.Ez((top || (lv == 2) && (k == 1) || (lv == 1) && (k == 2)) ? Pieces.MarcoVentanaSillar : Pieces.ParedSillar, 1L, k, level: lv);
                p.Ez(((lv == 0) && (k == 2)) ? Pieces.Arco : top ? Pieces.MarcoVentanaSillar : Pieces.ParedSillar, 3L, k, level: lv);
            }
            if (lv > 0)
            {
                p.Floor(Pieces.Suelo, 1L, 1L, 2L, 2L, level: lv, except: DartSet<(long, long)>.Of(new (long, long)[] { (2L, 2L) }));
                if (!top)
                {
                    p.Band(1L, 1L, 2L, 2L, lv);
                }
            }
            if (!top)
            {
                p.Ex(Pieces.EscaleraMano, 2L, 2L, level: lv);
            }
        }
        // El balcón: un anillo de una celda con baranda, postes y tornapuntas.
        for (long i = 0; i < 4; i++)
        {
            for (long j = 0; j < 4; j++)
            {
                if ((i == 0) || (i == 3) || (j == 0) || (j == 3))
                {
                    p.Cell(Pieces.Suelo, i, j, level: 3L);
                }
            }
        }
        p.Rails(0L, 0L, 4L, 4L, 3L);
        p.Band(0L, 0L, 4L, 4L, 3L);
        foreach (long k in DartList<long>.Of(new long[] { 1L, 3L }))
        {
            p.Ez(Pieces.VigaDiagonal45, k, 0L, level: 2L, yaw: _e);
            p.Ez(Pieces.VigaDiagonal45, k, 3L, level: 2L, yaw: _w);
            p.Ex(Pieces.VigaDiagonal45, 0L, k, level: 2L, yaw: _s);
            p.Ex(Pieces.VigaDiagonal45, 3L, k, level: 2L, yaw: _n);
        }
        foreach (long i in DartList<long>.Of(new long[] { 0L, 2L, 4L }))
        {
            foreach (long j in DartList<long>.Of(new long[] { 0L, 2L, 4L }))
            {
                if ((i != 2) || (j != 2))
                {
                    p.Vert(Pieces.PosteTroncos, i, j, level: 3L);
                }
            }
        }
        // La aguja: 4 × 4 celdas en dos vueltas.
        p.HipRoof(Pieces.Faldon45Tejas, Pieces.EsquinaExt45Tejas, 0L, 0L, 4L, 3L);
        // El pie derecho del medio la sostiene.
        p.Vert(Pieces.PosteTroncos, 2L, 2L, level: 3L);
        p.Vert(Pieces.PosteTroncos, 2L, 2L, level: 4L);
        p.Free(Pieces.VeletaCobre, 2.0, 2.0, h: 4.43);
        // La casa de tierra (4 × 4) al pie.
        p.Floor(Pieces.Suelo, 3L, 0L, 4L, 4L);
        for (long k = 0; k < 4; k++)
        {
            p.Ex((k == 2) ? Pieces.PuertaRedonda : Pieces.VentanaRedonda, k + 3, 0L, yaw: (k == 2) ? _s : 0.0);
            p.Ex(D.IsOdd(k) ? Pieces.VentanaRedonda : Pieces.ParedAdobe, k + 3, 4L);
            p.Ez(((k == 1) || (k == 2)) ? Pieces.VentanaRedonda : Pieces.ParedAdobe, 7L, k);
            if ((k == 0) || (k == 3))
            {
                p.Ez(Pieces.ParedAdobe, 3L, k);
            }
        }
        for (long k = 1; k < 3; k++)
        {
            p.Cell(Pieces.Loma, k + 3, 0L, yaw: _n);
            p.Cell(Pieces.Loma, k + 3, 3L, yaw: _s);
            p.Cell(Pieces.Loma, 3L, k, yaw: _e);
            p.Cell(Pieces.Loma, 6L, k, yaw: _w);
            p.Cell(Pieces.TechoPasto, 4L, k, level: 1L);
            p.Cell(Pieces.TechoPasto, 5L, k, level: 1L);
        }
        p.Cell(Pieces.LomaEsquina, 3L, 0L, yaw: _n);
        p.Cell(Pieces.LomaEsquina, 6L, 0L, yaw: _w);
        p.Cell(Pieces.LomaEsquina, 6L, 3L, yaw: _s);
        p.Cell(Pieces.LomaEsquina, 3L, 3L, yaw: _e);
        p.Free(Pieces.FarolCobre, 0.4, 0.4, level: 3L);
        p.Free(Pieces.FarolCobre, 3.6, 3.6, level: 3L);
        p.Free(Pieces.MesaComer, 3.5, 1.4, level: 3L);
        p.Free(Pieces.Telar, 6.3, 3.2);
        p.Free(Pieces.MesaComer, 4.6, 2.5);
        p.Free(Pieces.Cofre, 1.5, 2.5);
        // El sendero y las macetas de la entrada.
        p.Cell(Pieces.Losas, 1L, 0L);
        p.Cell(Pieces.Losas, 2L, 0L);
        for (long i = 1; i < 6; i++)
        {
            p.Cell(Pieces.Losas, i, -1L);
        }
        p.Free(Pieces.Farol, 0.6, -0.4);
        p.Free(Pieces.Maceta, 4.3, -0.2);
        p.Free(Pieces.Maceta, 6.4, -0.3);
        p.Free(Pieces.Banco, 3.2, -0.75);
        return p.Done("casa_sabio", "Casa del sabio", 7L, 4L);
    }

    /// <summary>
    /// Herrería: taller abierto bajo un techo grande, con la fragua contra la
    /// pared de piedra y la vivienda al fondo.
    /// </summary>
    public static Blueprint Forge()
    {
        var p = new Town();
        const long w = 6;
        // El taller (0..2) queda abierto; la vivienda (3..5), cerrada.
        for (long i = 0; i < 3; i++)
        {
            for (long j = 0; j < 4; j++)
            {
                p.Cell(Pieces.SueloPiedra, i, j);
            }
        }
        p.Floor(Pieces.SueloPiedra, 3L, 0L, 3L, 4L);
        for (long i = 0; i < 3; i++)
        {
            p.Ex(Pieces.ParedPiedra, i, 4L);
            p.Ex((i == 0) ? Pieces.MarcoPuertaLadrillo : Pieces.MarcoVentanaLadrillo, i + 3, 0L, yaw: (i == 0) ? _s : 0.0);
            p.Ex((i == 1) ? Pieces.MarcoVentanaLadrillo : Pieces.ParedLadrillo, i + 3, 4L);
        }
        for (long j = 0; j < 4; j++)
        {
            p.Ez((j == 1) ? Pieces.Arco : Pieces.ParedPiedra, 3L, j);
        }
        p.SteepEnd(w, 0L, 4L, 0L, Pieces.ParedLadrillo, Pieces.MarcoVentanaLadrillo, gable: Pieces.Hastial45Ladrillo);
        // El lado abierto: postes, una viga y el triángulo de tablas arriba.
        foreach (var it3_ in DartList<(long, long)>.Of(new (long, long)[] { (0L, 0L), (3L, 0L), (0L, 2L), (0L, 4L) }))
        {
            long i = it3_.Item1;
            long j = it3_.Item2;
            p.Vert(Pieces.PosteTroncos, i, j);
        }
        for (long i = 0; i < 3; i++)
        {
            p.Ex(Pieces.VigaTroncos, i, 0L, level: 1L);
        }
        p.Ez(Pieces.VigaTroncos, 0L, 1L, level: 1L);
        p.Ez(Pieces.VigaTroncos, 0L, 2L, level: 1L);
        p.Ez(Pieces.Hastial45, 0L, 1L, level: 1L, yaw: _w);
        p.Ez(Pieces.Hastial45, 0L, 2L, level: 1L, yaw: _e);
        p.Ez(Pieces.VigaDiagonal45, 0L, 0L, level: 1L, yaw: _w);
        p.Ez(Pieces.VigaDiagonal45, 0L, 3L, level: 1L, yaw: _e);
        // Un hastial cruzado sobre la puerta de la vivienda.
        p.SteepRoof(Pieces.Faldon45Tejas, 0L, 0L, w, 4L, 0L, skip: DartSet<(long, long)>.Of(new (long, long)[] { (3L, 0L), (4L, 0L), (3L, 1L), (4L, 1L) }));
        p.SteepFront(3L, 0L, 1L, gable: Pieces.Hastial45Ladrillo);
        p.CrossRoof(3L, 0L, 1L, Pieces.Faldon45Tejas, Pieces.EsquinaInt45Tejas);
        p.Ez(Pieces.ParedLadrillo, 3L, 0L, level: 1L);
        p.Ez(Pieces.ParedLadrillo, 5L, 0L, level: 1L);
        // La fragua: la chimenea grande contra la pared del fondo.
        p.Chimney(1L, 4L, 4L);
        foreach (var it4_ in DartList<(long, long)>.Of(new (long, long)[] { (3L, -1L), (3L, -2L), (2L, -1L), (1L, -1L), (0L, -1L) }))
        {
            long i = it4_.Item1;
            long j = it4_.Item2;
            p.Cell(Pieces.Adoquines, i, j);
        }
        p.Free(Pieces.Horno, 1.5, 3.5);
        p.Free(Pieces.Yunque, 1.2, 2.1);
        p.Free(Pieces.Mesa, 0.6, 3.4);
        p.Free(Pieces.Lenera, 2.4, 0.9, yaw: _w);
        p.Free(Pieces.Cofre, 0.5, 1.1);
        p.Free(Pieces.Farol, 4.75, -0.35);
        p.Free(Pieces.Banco, 5.55, -0.35);
        return p.Done("herreria", "Herrería", w, 5L);
    }

    /// <summary>
    /// Campamento del lomo de un titán: plataformas sobre pilotes a tres
    /// alturas, unidas por escaleras y un puente, con un refugio, una casa de
    /// troncos y una vigía con techo de paja.
    /// </summary>
    public static Blueprint TitanCamp()
    {
        var p = new Town();
        // La plataforma baja, con el refugio atrás.
        p.Deck(0L, 1L, 4L, 3L, 1L);
        p.Hut(0L, 2L, 1L, Pieces.MarcoPuertaTroncos);
        p.Rails(0L, 1L, 4L, 3L, 1L, open: DartSet<(long, long, bool)>.Of(new (long, long, bool)[] { (1L, 1L, true), (4L, 2L, false) }));
        p.Cell(Pieces.Escalera, 1L, 0L, yaw: _n);
        // El puente: dos tramos y la escalera que llega a la alta.
        for (long i = 4; i < 7; i++)
        {
            p.Cell((i < 6) ? Pieces.Suelo : Pieces.Escalera, i, 2L, level: 1L, yaw: (i < 6) ? 0.0 : _e);
            if (i == 6)
            {
                continue;
            }
            foreach (long j in DartList<long>.Of(new long[] { 2L, 3L }))
            {
                p.Ex(Pieces.Baranda, i, j, level: 1L);
                p.Ex(Pieces.VigaTroncos, i, j, level: 1L);
            }
        }
        p.Vert(Pieces.PiloteTronco, 6L, 2L);
        p.Vert(Pieces.PiloteTronco, 6L, 3L);
        // La plataforma alta y su casa de troncos.
        p.Deck(7L, 1L, 4L, 4L, 2L);
        p.Ex(Pieces.MarcoPuertaTroncos, 8L, 3L, level: 2L, yaw: _s);
        p.Ex(Pieces.MarcoVentanaTroncos, 9L, 3L, level: 2L);
        p.Ex(Pieces.MarcoVentanaTroncos, 10L, 3L, level: 2L);
        for (long i = 8; i < 11; i++)
        {
            p.Ex((i == 9) ? Pieces.MarcoVentanaTroncos : Pieces.ParedTroncos, i, 5L, level: 2L);
        }
        for (long j = 3; j < 5; j++)
        {
            p.Ez(Pieces.ParedTroncos, 8L, j, level: 2L);
            p.Ez((j == 3) ? Pieces.MarcoVentanaTroncos : Pieces.ParedTroncos, 11L, j, level: 2L);
        }
        p.Rails(7L, 1L, 4L, 4L, 2L, open: DartSet<(long, long, bool)>.Of(new (long, long, bool)[] { (7L, 2L, false) }));
        // La vigía, encima de la casa.
        p.Cell(Pieces.Escalera, 7L, 4L, level: 2L, yaw: _e);
        p.Floor(Pieces.Suelo, 8L, 3L, 3L, 2L, level: 3L);
        p.Band(8L, 3L, 3L, 2L, 3L);
        p.Rails(8L, 3L, 3L, 2L, 3L, open: DartSet<(long, long, bool)>.Of(new (long, long, bool)[] { (8L, 4L, false) }));
        p.Tent(9L, 3L, 3L);
        p.Free(Pieces.Farol, 3.6, 1.4, level: 1L);
        p.Free(Pieces.Lenera, 3.4, 3.4, level: 1L);
        p.Free(Pieces.FarolCobre, 7.4, 1.4, level: 2L);
        p.Free(Pieces.Banco, 8.3, 1.4, level: 2L);
        p.Free(Pieces.MesaComer, 9.4, 2.1, level: 2L);
        p.Free(Pieces.Maceta, 10.6, 1.4, level: 2L);
        p.Free(Pieces.Maceta, 10.6, 2.6, level: 2L);
        p.Free(Pieces.FarolCobre, 8.4, 3.35, level: 3L);
        return p.Done("campamento_lomo", "Campamento del lomo", 11L, 5L);
    }
}

/// <summary>
/// Ayuda para armar casas en celdas y niveles: además de poner piezas,
/// sabe de techos empinados, hastiales, plataformas y chimeneas.
/// </summary>
public partial class Town
{
    public const double C = 0.7;
    public const double L = 0.735;
    public const double _n = 0.0;
    public const double _s = 3.141592653589793;
    public const double _e = -1.5707963267948966;
    public const double _w = 1.5707963267948966;
    public readonly DartList<(double H, string Type, double X, double Yaw, double Z)> Pieces = new DartList<(double H, string Type, double X, double Yaw, double Z)>();

    public void _add(string t, double x, double z, double h, double yaw)
    {
        Pieces.Add((H: h, Type: t, X: x, Yaw: D.Mod(yaw, (2L * System.Math.PI)), Z: z));
    }

    public void Cell(string t, long i, long j, long level = 0, double yaw = 0.0)
    {
        _add(t, (i + 0.5) * C, (j + 0.5) * C, level * L, yaw);
    }

    public void Ex(string t, long i, long j, long level = 0, double yaw = 0.0, double dh = 0.0, double dz = 0.0)
    {
        _add(t, (i + 0.5) * C, j * C + dz, level * L + dh, yaw);
    }

    public void Ez(string t, long i, long j, long level = 0, double yaw = 1.5707963267948966, double dh = 0.0)
    {
        _add(t, i * C, (j + 0.5) * C, level * L + dh, yaw);
    }

    public void Vert(string t, long i, long j, long level = 0)
    {
        _add(t, i * C, j * C, level * L, 0.0);
    }

    /// <summary>Mueble en (x, z) en celdas, a [h] sobre el nivel.</summary>
    public void Free(string t, double x, double z, long level = 0, double yaw = 0.0, double h = 0.0)
    {
        _add(t, x * C, z * C, level * L + h, yaw);
    }

    public void Floor(string t, long i0, long j0, long w, long d, long level = 0, DartSet<(long, long)> except = null)
    {
        except ??= new DartSet<(long, long)>();
        for (long i = i0; i < i0 + w; i++)
        {
            for (long j = j0; j < j0 + d; j++)
            {
                if (!except.Contains((i, j)))
                {
                    Cell(t, i, j, level: level);
                }
            }
        }
    }

    /// <summary>Postes de tronco en las esquinas.</summary>
    public void Corners(DartList<(long, long)> at, long level)
    {
        foreach (var it5_ in at)
        {
            long i = it5_.Item1;
            long j = it5_.Item2;
            Vert(global::Worldloom.Features.Building.Domain.Pieces.PosteTroncos, i, j, level: level);
        }
    }

    /// <summary>La faja de vigas que separa un piso del otro.</summary>
    public void Band(long i0, long j0, long w, long d, long level)
    {
        for (long i = i0; i < i0 + w; i++)
        {
            Ex(global::Worldloom.Features.Building.Domain.Pieces.VigaTroncos, i, j0, level: level);
            Ex(global::Worldloom.Features.Building.Domain.Pieces.VigaTroncos, i, j0 + d, level: level);
        }
        for (long j = j0; j < j0 + d; j++)
        {
            Ez(global::Worldloom.Features.Building.Domain.Pieces.VigaTroncos, i0, j, level: level);
            Ez(global::Worldloom.Features.Building.Domain.Pieces.VigaTroncos, i0 + w, j, level: level);
        }
    }

    /// <summary>
    /// Techo a 45° con el caballete en x sobre las paredes de [level]: cada
    /// fila sube un nivel. Con fondo impar, la del medio es [ridge].
    /// </summary>
    public void SteepRoof(string t, long i0, long j0, long w, long d, long level, DartSet<(long, long)> skip = null, string ridge = null)
    {
        skip ??= new DartSet<(long, long)>();
        for (long i = i0; i < i0 + w; i++)
        {
            for (long r = 0; r < (D.DivInt(d, 2)); r++)
            {
                if (!skip.Contains((i, j0 + r)))
                {
                    Cell(t, i, j0 + r, level: level + r, yaw: _n);
                }
                Cell(t, i, j0 + d - 1 - r, level: level + r, yaw: _s);
            }
            if (D.IsOdd(d))
            {
                Cell(ridge, i, j0 + (D.DivInt(d, 2)), level: level + (D.DivInt(d, 2)) - 1);
            }
        }
    }

    /// <summary>Un costado con techo a 45° de cuatro celdas de fondo.</summary>
    public void SteepEnd(long i, long j0, long d, long level, string wall, string window, string gable = null, bool skipFirst = false)
    {
        gable ??= global::Worldloom.Features.Building.Domain.Pieces.Hastial45;
        for (long r = 0; r < (D.DivInt(d, 2)); r++)
        {
            foreach (var it6_ in DartList<(long, double)>.Of(new (long, double)[] { (j0 + r, _w), (j0 + d - 1 - r, _e) }))
            {
                long j = it6_.Item1;
                double yaw = it6_.Item2;
                if (skipFirst && (j == j0))
                {
                    continue;
                }
                for (long k = 0; k < r; k++)
                {
                    Ez((k == 0) ? window : wall, i, j, level: level + k);
                }
                Ez(gable, i, j, level: level + r, yaw: yaw);
            }
        }
    }

    /// <summary>Lo mismo con fondo impar: la celda del medio termina en pico.</summary>
    public void SteepEndRidge(long i, long j0, long d, long level, bool skipFirst = false)
    {
        long m = D.DivInt(d, 2);
        for (long r = 0; r < m; r++)
        {
            foreach (var it7_ in DartList<(long, double)>.Of(new (long, double)[] { (j0 + r, _w), (j0 + d - 1 - r, _e) }))
            {
                long j = it7_.Item1;
                double yaw = it7_.Item2;
                if (skipFirst && (j == j0))
                {
                    continue;
                }
                for (long k = 0; k < r; k++)
                {
                    Ez(global::Worldloom.Features.Building.Domain.Pieces.MarcoVentanaSillar, i, j, level: level + k);
                }
                Ez(global::Worldloom.Features.Building.Domain.Pieces.Hastial45, i, j, level: level + r, yaw: yaw);
            }
        }
        for (long k = 0; k < m - 1; k++)
        {
            Ez((k == 0) ? global::Worldloom.Features.Building.Domain.Pieces.MarcoVentanaSillar : global::Worldloom.Features.Building.Domain.Pieces.ParedSillar, i, j0 + m, level: level + k);
        }
        Ez(global::Worldloom.Features.Building.Domain.Pieces.HastialCumbrera45, i, j0 + m, level: level + m - 1);
    }

    /// <summary>El hastial de un techo cruzado de dos celdas en el frente.</summary>
    public void SteepFront(long i, long j, long level, string gable = null)
    {
        gable ??= global::Worldloom.Features.Building.Domain.Pieces.Hastial45;
        Ex(gable, i, j, level: level, yaw: 0.0);
        Ex(gable, i + 1, j, level: level, yaw: _s);
    }

    /// <summary>
    /// El techo cruzado de dos celdas que nace en el frente (fila [j]) y se
    /// encuentra con el grande en la fila siguiente.
    /// </summary>
    public void CrossRoof(long i, long j, long level, string roof, string valley)
    {
        Cell(roof, i, j, level: level, yaw: _e);
        Cell(roof, i + 1, j, level: level, yaw: _w);
        Cell(valley, i, j + 1, level: level, yaw: _n);
        Cell(valley, i + 1, j + 1, level: level, yaw: _w);
    }

    /// <summary>
    /// Techo a cuatro aguas de [n] × [n] celdas (n par): cada vuelta sube un
    /// nivel.
    /// </summary>
    public void HipRoof(string roof, string corner, long i0, long j0, long n, long level)
    {
        for (long r = 0; r < (D.DivInt(n, 2)); r++)
        {
            long a = r;
            long b = n - 1 - r;
            Cell(corner, i0 + a, j0 + a, level: level + r, yaw: _n);
            Cell(corner, i0 + b, j0 + a, level: level + r, yaw: _w);
            Cell(corner, i0 + b, j0 + b, level: level + r, yaw: _s);
            Cell(corner, i0 + a, j0 + b, level: level + r, yaw: _e);
            for (long k = a + 1; k < b; k++)
            {
                Cell(roof, i0 + k, j0 + a, level: level + r, yaw: _n);
                Cell(roof, i0 + k, j0 + b, level: level + r, yaw: _s);
                Cell(roof, i0 + a, j0 + k, level: level + r, yaw: _e);
                Cell(roof, i0 + b, j0 + k, level: level + r, yaw: _w);
            }
        }
    }

    /// <summary>
    /// Una chimenea en la celda (i, j), por fuera de la pared: [levels] pisos
    /// de ladrillo y encima el tiro.
    /// </summary>
    public void Chimney(long i, long j, long levels)
    {
        for (long k = 0; k < levels; k++)
        {
            Cell(global::Worldloom.Features.Building.Domain.Pieces.BloqueLadrillo, i, j, level: k);
        }
        Free(global::Worldloom.Features.Building.Domain.Pieces.Maceta, i + 0.5, j + 0.5, level: levels);
    }

    /// <summary>Una plataforma sobre pilotes, con tornapuntas.</summary>
    public void Deck(long i0, long j0, long w, long d, long level)
    {
        Floor(global::Worldloom.Features.Building.Domain.Pieces.Suelo, i0, j0, w, d, level: level);
        Band(i0, j0, w, d, level);
        foreach (long i in DartSet<long>.Of(new long[] { i0, i0 + w }))
        {
            foreach (long j in DartSet<long>.Of(new long[] { j0, j0 + d }))
            {
                for (long k = 0; k < level; k++)
                {
                    Vert(global::Worldloom.Features.Building.Domain.Pieces.PiloteTronco, i, j, level: k);
                }
            }
        }
        foreach (long j in DartList<long>.Of(new long[] { j0, j0 + d }))
        {
            Ex(global::Worldloom.Features.Building.Domain.Pieces.VigaDiagonal45, i0, j, level: level - 1, yaw: _n);
            Ex(global::Worldloom.Features.Building.Domain.Pieces.VigaDiagonal45, i0 + w - 1, j, level: level - 1, yaw: _s);
        }
        foreach (long i in DartList<long>.Of(new long[] { i0, i0 + w }))
        {
            Ez(global::Worldloom.Features.Building.Domain.Pieces.VigaDiagonal45, i, j0, level: level - 1, yaw: _w);
            Ez(global::Worldloom.Features.Building.Domain.Pieces.VigaDiagonal45, i, j0 + d - 1, level: level - 1, yaw: _e);
        }
    }

    /// <summary>
    /// La baranda alrededor de un piso, donde no haya ya una pared. [open]:
    /// los bordes que quedan libres (celda y si corren en x).
    /// </summary>
    public void Rails(long i0, long j0, long w, long d, long level, DartSet<(long, long, bool)> open = null)
    {
        open ??= new DartSet<(long, long, bool)>();
        for (long i = i0; i < i0 + w; i++)
        {
            foreach (long j in DartList<long>.Of(new long[] { j0, j0 + d }))
            {
                if ((!open.Contains((i, j, true))) && (!_walled((i + 0.5) * C, j * C, level * L)))
                {
                    Ex(global::Worldloom.Features.Building.Domain.Pieces.Baranda, i, j, level: level);
                }
            }
        }
        for (long j = j0; j < j0 + d; j++)
        {
            foreach (long i in DartList<long>.Of(new long[] { i0, i0 + w }))
            {
                if ((!open.Contains((i, j, false))) && (!_walled(i * C, (j + 0.5) * C, level * L)))
                {
                    Ez(global::Worldloom.Features.Building.Domain.Pieces.Baranda, i, j, level: level);
                }
            }
        }
    }

    /// <summary>Un refugio de 2 × 2 de troncos con techo de paja empinado.</summary>
    public void Hut(long i, long j, long level, string door)
    {
        Ex(door, i, j, level: level, yaw: _s);
        Ex(global::Worldloom.Features.Building.Domain.Pieces.MarcoVentanaTroncos, i + 1, j, level: level);
        Ex(global::Worldloom.Features.Building.Domain.Pieces.ParedTroncos, i, j + 2, level: level);
        Ex(global::Worldloom.Features.Building.Domain.Pieces.ParedTroncos, i + 1, j + 2, level: level);
        foreach (long x in DartList<long>.Of(new long[] { i, i + 2 }))
        {
            Ez(global::Worldloom.Features.Building.Domain.Pieces.Hastial45, x, j, level: level, yaw: _w);
            Ez(global::Worldloom.Features.Building.Domain.Pieces.Hastial45, x, j + 1, level: level, yaw: _e);
        }
        SteepRoof(global::Worldloom.Features.Building.Domain.Pieces.Faldon45Paja, i, j, 2L, 2L, level);
    }

    /// <summary>Un techo de paja sobre cuatro postes.</summary>
    public void Tent(long i, long j, long level)
    {
        foreach (long a in DartList<long>.Of(new long[] { i, i + 2 }))
        {
            foreach (long b in DartList<long>.Of(new long[] { j, j + 2 }))
            {
                Vert(global::Worldloom.Features.Building.Domain.Pieces.PosteTroncos, a, b, level: level);
            }
            Ez(global::Worldloom.Features.Building.Domain.Pieces.VigaDiagonal45, a, j, level: level + 1, yaw: _w);
            Ez(global::Worldloom.Features.Building.Domain.Pieces.VigaDiagonal45, a, j + 1, level: level + 1, yaw: _e);
        }
        SteepRoof(global::Worldloom.Features.Building.Domain.Pieces.Faldon45Paja, i, j, 2L, 2L, level);
    }

    /// <summary>¿Hay ya una pieza de borde que no es viga en (x, z) a la altura [h]?</summary>
    public bool _walled(double x, double z, double h)
    {
        return Pieces.Any(((double H, string Type, double X, double Yaw, double Z) p) => System.Math.Abs((p.X - x)) < 1e-6 && System.Math.Abs((p.Z - z)) < 1e-6 && System.Math.Abs((p.H - h)) < 1e-6 && (global::Worldloom.Features.Building.Domain.Pieces.Of(p.Type).Snap == Snap.Edge) && (!BuildSupport.Beam(p.Type)));
    }

    /// <summary>
    /// El plano de [w] × [d] celdas. Lo que sale por delante (z negativo: el
    /// sendero, un farol) entra en la huella: se corre todo hacia atrás.
    /// </summary>
    public Blueprint Done(string id, string name, long w, long d)
    {
        long front = Pieces.Map(((double H, string Type, double X, double Yaw, double Z) p) => D.Floor(((p.Z / C) + 1e-6))).Reduce(System.Math.Min);
        long k = System.Math.Max(0L, -front);
        return new Blueprint(id, name, w, d + k, D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l8_ =>
        {
            foreach ((double H, string Type, double X, double Yaw, double Z) p in Pieces)
            {
                l8_.Add((H: p.H, Type: p.Type, X: p.X, Yaw: p.Yaw, Z: p.Z + k * C));
            }
        }));
    }
}
