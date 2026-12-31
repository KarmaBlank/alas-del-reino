// Traducido de features/villages/domain/folk_house.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Estilo de una casa de aldea (`aldeas_y_liga.md` §16.1): qué piezas de
/// construcción usa.
/// </summary>
public sealed partial class FolkStyle : DartEnum
{
    public static readonly FolkStyle Wood = new("wood", 0);
    public static readonly FolkStyle Brick = new("brick", 1);
    public static readonly FolkStyle Stone = new("stone", 2);
    public static readonly FolkStyle Adobe = new("adobe", 3);

    public static readonly DartList<FolkStyle> Values = DartList<FolkStyle>.Unmodifiable(new FolkStyle[] { Wood, Brick, Stone, Adobe });

    private FolkStyle(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Algo armado con piezas en un asentamiento (`aldeas_y_liga.md` §16): una
/// casa, la plaza del pozo o lo de la calle (faroles y vallas). Las piezas
/// van en el marco del plano: vertical en (u, v), con el frente (+f, la
/// calle) hacia −z y el piso en [h0] sobre el mar.
/// </summary>
public partial class FolkPlan
{
    /// <summary>Centro en el plano de la aldea y hacia dónde mira el frente.</summary>
    public readonly double U;
    /// <summary>Centro en el plano de la aldea y hacia dónde mira el frente.</summary>
    public readonly double V;
    /// <summary>Centro en el plano de la aldea y hacia dónde mira el frente.</summary>
    public readonly double Yaw;
    /// <summary>Alto del piso (el centro del marco) sobre el mar.</summary>
    public readonly double H0;
    public readonly DartList<(double H, string Type, double X, double Yaw, double Z)> Pieces;
    /// <summary>Índice del edificio en `Village.buildings` (−1: no es un edificio).</summary>
    public readonly long Building;
    /// <summary>Lo de adentro, si es una casa.</summary>
    public readonly FolkHouse House;

    public FolkPlan(double u, double v, double yaw, double h0, DartList<(double H, string Type, double X, double Yaw, double Z)> pieces, long building = -1, FolkHouse house = null)
    {
        this.U = u;
        this.V = v;
        this.Yaw = yaw;
        this.H0 = h0;
        this.Pieces = pieces;
        this.Building = building;
        this.House = house;
    }

    /// <summary>El mismo plano como el edificio [index] de su aldea.</summary>
    public FolkPlan Of(long index)
    {
        return new FolkPlan(u: U, v: V, yaw: Yaw, h0: H0, pieces: Pieces, building: index, house: House);
    }

    /// <summary>
    /// El marco del plano en un planeta de radio [planetRadius] (el de
    /// `BuildBase`): x hacia −s, z hacia −f (así el frente, +f, queda en −z).
    /// </summary>
    public BaseFrame Frame(Village village, double planetRadius)
    {
        var up = village.At(U, V, planetRadius);
        var (e1, e2) = village.Basis;
        var f = (e1 * System.Math.Cos(Yaw)) + (e2 * System.Math.Sin(Yaw));
        var o1_ = (f - (up * f.Dot(up)));
        o1_.Normalize();
        f = o1_;
        var s = up.Cross(f);
        s.Normalize();
        return new BaseFrame(default(BaseFrame.CtorAxes), up * (planetRadius + H0), up, -s);
    }

    /// <summary>El punto (x, z) del marco en el plano de la aldea (u, v).</summary>
    public (double, double) UvOf(double x, double z)
    {
        double sn = System.Math.Sin(Yaw);
        double cs = System.Math.Cos(Yaw);
        return (U + x * sn - z * cs, V - x * cs - z * sn);
    }

    /// <summary>El mismo punto en el plano de la aldea, con su alto sobre el mar.</summary>
    public Vector3 VillagePoint((double H, double X, double Z) p)
    {
        var (pu, pv) = UvOf(p.X, p.Z);
        return Vector3.Create(pu, pv, H0 + p.H);
    }
}

/// <summary>
/// Lo de adentro de una casa (§16.1, §16.6): la puerta, el lecho y dónde
/// está el aldeano, en el marco de su [FolkPlan].
/// </summary>
public partial class FolkHouse
{
    /// <summary>
    /// Lo que se sale de la huella por el frente y el fondo, y lo que se pisa
    /// por debajo del piso (u).
    /// </summary>
    public readonly double Apron;
    /// <summary>
    /// Lo que se sale de la huella por el frente y el fondo, y lo que se pisa
    /// por debajo del piso (u).
    /// </summary>
    public readonly double Below;
    public readonly FolkStyle Style;
    /// <summary>Celdas de ancho y de fondo, y pisos.</summary>
    public readonly long Width;
    /// <summary>Celdas de ancho y de fondo, y pisos.</summary>
    public readonly long Floors;
    /// <summary>Celdas de ancho y de fondo, y pisos.</summary>
    public readonly long Depth;
    /// <summary>Las demás puertas de la casa (índices en las piezas del plano).</summary>
    public readonly DartList<long> OtherDoors;
    /// <summary>Por dónde se pasa del umbral a [outside] (cruzar un patio).</summary>
    public readonly DartList<(double H, double X, double Z)> Approach;
    /// <summary>
    /// Una casa con carácter (§17): el plano de `TownHouses`; su techo, su
    /// piso y su lluvia se leen de las piezas. null: una casa común.
    /// </summary>
    public readonly string Grand;
    /// <summary>Índice de la puerta en las piezas del plano.</summary>
    public readonly long Door;
    /// <summary>El lecho de paja: centro, alto y giro (su largo va a lo largo de x).</summary>
    public readonly (double H, double X, double Yaw, double Z) Bed;
    /// <summary>Donde se queda el aldeano adentro (junto al lecho, en la planta baja).</summary>
    public readonly (double H, double X, double Z) Stand;
    /// <summary>
    /// El umbral (en el hueco de la puerta) y afuera, ya en el suelo
    /// (pasada la escalera de entrada, si hay).
    /// </summary>
    public readonly (double H, double X, double Z) Threshold;
    /// <summary>
    /// El umbral (en el hueco de la puerta) y afuera, ya en el suelo
    /// (pasada la escalera de entrada, si hay).
    /// </summary>
    public readonly (double H, double X, double Z) Outside;
    /// <summary>
    /// Alto de la pared más alta sobre el piso: de ahí a la cumbrera es
    /// techo (la cámara no lo atraviesa, §16.4).
    /// </summary>
    public readonly double WallTop;

    public FolkHouse(FolkStyle style, long width, long floors, long door, (double H, double X, double Yaw, double Z) bed, (double H, double X, double Z) stand, (double H, double X, double Z) threshold, (double H, double X, double Z) outside, double wallTop, long depth = 2, DartList<long> otherDoors = null, DartList<(double H, double X, double Z)> approach = null, string grand = null, double apron = 1.0, double below = 2.0)
    {
        otherDoors ??= new DartList<long>();
        approach ??= new DartList<(double H, double X, double Z)>();
        this.Style = style;
        this.Width = width;
        this.Floors = floors;
        this.Door = door;
        this.Bed = bed;
        this.Stand = stand;
        this.Threshold = threshold;
        this.Outside = outside;
        this.WallTop = wallTop;
        this.Depth = depth;
        this.OtherDoors = otherDoors;
        this.Approach = approach;
        this.Grand = grand;
        this.Apron = apron;
        this.Below = below;
    }

    /// <summary>
    /// Una sala de un templo (`mazmorras.md` §1): se pisa, choca y tapa la
    /// lluvia como una casa, sin puerta de hoja, lecho ni dueño. [apron]: lo
    /// que sale su escalinata; [below]: lo que baja del piso.
    /// </summary>
    public struct CtorHall { }
    public FolkHouse(CtorHall _, long width, long depth, double wallTop, double apron = 0.0, double below = 2.0)
    {
        this.Width = width;
        this.Depth = depth;
        this.WallTop = wallTop;
        this.Apron = apron;
        this.Below = below;
        this.Style = FolkStyle.Stone;
        this.Floors = 1L;
        this.Door = -1L;
        this.OtherDoors = new DartList<long>();
        this.Approach = new DartList<(double H, double X, double Z)>();
        this.Grand = "templo";
        this.Bed = (H: 0.0, X: 0.0, Yaw: 0.0, Z: 0.0);
        this.Stand = (H: 0.0, X: 0.0, Z: 0.0);
        this.Threshold = (H: 0.0, X: 0.0, Z: 0.0);
        this.Outside = (H: 0.0, X: 0.0, Z: 0.0);
    }

    /// <summary>Una sala sin puerta de hoja ni lecho ([FolkHouse.hall]).</summary>
    public bool Bare
    {
        get => Door < 0;
    }

    /// <summary>Medio ancho y medio fondo de la huella (u).</summary>
    public double HalfWidth
    {
        get => (Width * FolkHouses.C) / 2L;
    }

    public double HalfDepth
    {
        get => (Depth * FolkHouses.C) / 2L;
    }
}

/// <summary>
/// Las casas de aldea hechas con piezas de construcción (`aldeas_y_liga.md`
/// §16.1). Dart puro.
/// </summary>
public static partial class FolkHouses
{
    public const double C = 0.7;
    public const double L = 0.735;
    /// <summary>Fondo en celdas (un faldón por lado).</summary>
    public const long Depth = 2;
    /// <summary>El lecho del campamento agrandado a la medida del viajero (§16.1).</summary>
    public const double BedScale = 2.45;
    /// <summary>
    /// Medio largo y medio ancho del lecho en el mundo (el de
    /// `ResourceMeshes.bed`, × [bedScale]).
    /// </summary>
    public const double BedHalfLength = 0.31850000000000006;
    /// <summary>
    /// Medio largo y medio ancho del lecho en el mundo (el de
    /// `ResourceMeshes.bed`, × [bedScale]).
    /// </summary>
    public const double BedHalfWidth = 0.15925000000000003;
    /// <summary>La puerta se abre con alguien a menos de esto del umbral (§16.3).</summary>
    public const double DoorReach = 1.1;
    /// <summary>Del techo: lo que sube la cumbrera sobre la pared (0,24 de modelo).</summary>
    public const double RoofRise = 0.47;
    // Giros (como `Blueprints`): un techo con yaw 0 sube hacia +z; un
    // hastial con yaw π/2 sube hacia +z.
    public const double _n = 0.0;
    // Giros (como `Blueprints`): un techo con yaw 0 sube hacia +z; un
    // hastial con yaw π/2 sube hacia +z.
    public const double _s = 3.141592653589793;
    // Giros (como `Blueprints`): un techo con yaw 0 sube hacia +z; un
    // hastial con yaw π/2 sube hacia +z.
    public const double _e = -1.5707963267948966;
    // Giros (como `Blueprints`): un techo con yaw 0 sube hacia +z; un
    // hastial con yaw π/2 sube hacia +z.
    public const double _w = 1.5707963267948966;
    // ── Casas con carácter (§17) ───────────────────────────────────────
    public const string Farm = "casa_granja";
    // ── Casas con carácter (§17) ───────────────────────────────────────
    public const string Inn = "posada";
    // ── Casas con carácter (§17) ───────────────────────────────────────
    public const string Sage = "casa_sabio";
    // ── Casas con carácter (§17) ───────────────────────────────────────
    public const string Forge = "herreria";
    /// <summary>
    /// De cada una: su puerta principal, dónde se queda el dueño y el
    /// centro del lecho, en celdas del plano y pisos.
    /// </summary>
    public static readonly DartMap<string, (long BedLevel, double BedX, double BedZ, string Door, long Floors, FolkStyle Style, double X, double Z)> _grand = new DartMap<string, (long BedLevel, double BedX, double BedZ, string Door, long Floors, FolkStyle Style, double X, double Z)>
    {
        { Farm, (BedLevel: 0L, BedX: 4.3, BedZ: 5.6, Door: Pieces.MarcoPuertaPiedra, Floors: 2L, Style: FolkStyle.Wood, X: 2.5, Z: 3.2) },
        { Inn, (BedLevel: 1L, BedX: 1.0, BedZ: 4.5, Door: Pieces.MarcoPuertaPiedra, Floors: 3L, Style: FolkStyle.Stone, X: 3.5, Z: 2.2) },
        { Sage, (BedLevel: 0L, BedX: 4.0, BedZ: 4.6, Door: Pieces.PuertaRedonda, Floors: 4L, Style: FolkStyle.Adobe, X: 5.5, Z: 2.2) },
        { Forge, (BedLevel: 0L, BedX: 5.2, BedZ: 5.6, Door: Pieces.MarcoPuertaLadrillo, Floors: 1L, Style: FolkStyle.Brick, X: 3.6, Z: 3.2) },
    };
    /// <summary>Lo que en el patio va en el suelo y no a la altura del piso (§17.4).</summary>
    public static readonly DartSet<string> _yard = DartSet<string>.Of(new string[] { Pieces.VallaTablas, Pieces.Maceta, Pieces.Farol, Pieces.Banco, Pieces.Lenera });

    /// <summary>
    /// Los estilos (§16.1), con el kit de `construccion_v3.md` (etapa 5b):
    /// marcos de puerta y de ventana del material de la pared, y la casa
    /// de madera, de troncos. La de adobe conserva su puerta redonda.
    /// </summary>
    public static (string Door, string Floor, string Gable, string Roof, string Wall, string Window) Kit(FolkStyle s)
    {
        return (((string Door, string Floor, string Gable, string Roof, string Wall, string Window))(s switch
        {
            var c2_ when c2_ == FolkStyle.Wood => (Door: Pieces.MarcoPuertaTroncos, Floor: Pieces.Suelo, Gable: Pieces.HastialTroncos, Roof: Pieces.TechoTablas, Wall: Pieces.ParedTroncos, Window: Pieces.MarcoVentanaTroncos),
            var c3_ when c3_ == FolkStyle.Brick => (Door: Pieces.MarcoPuertaLadrillo, Floor: Pieces.SueloLadrillo, Gable: Pieces.HastialLadrillo, Roof: Pieces.TechoTejas, Wall: Pieces.ParedLadrillo, Window: Pieces.MarcoVentanaLadrillo),
            var c4_ when c4_ == FolkStyle.Stone => (Door: Pieces.MarcoPuertaSillar, Floor: Pieces.SueloSillar, Gable: Pieces.HastialSillar, Roof: Pieces.TechoTejas, Wall: Pieces.ParedSillar, Window: Pieces.MarcoVentanaSillar),
            var c5_ when c5_ == FolkStyle.Adobe => (Door: Pieces.PuertaRedonda, Floor: Pieces.Suelo, Gable: Pieces.HastialAdobe, Roof: Pieces.Techo, Wall: Pieces.ParedAdobe, Window: Pieces.MarcoVentanaAdobe),
        }));
    }

    /// <summary>
    /// El estilo de la cultura (por su techo) y, una de cada cinco casas, el
    /// vecino.
    /// </summary>
    public static FolkStyle StyleFor(RoofStyle roof, DartRandom rng, FolkCraft craft = null)
    {
        FolkStyle @base = craft?.Style ?? ((FolkStyle)(roof switch
        {
            var c6_ when c6_ == RoofStyle.Dome => FolkStyle.Brick,
            var c7_ when c7_ == RoofStyle.Flat => FolkStyle.Stone,
            var c8_ when c8_ == RoofStyle.Cone => FolkStyle.Adobe,
            _ => FolkStyle.Wood,
        }));
        if (rng.NextDouble() >= 0.2)
        {
            return @base;
        }
        return ((FolkStyle)(@base switch
        {
            var c10_ when c10_ == FolkStyle.Wood => FolkStyle.Brick,
            var c11_ when c11_ == FolkStyle.Brick => FolkStyle.Wood,
            var c12_ when c12_ == FolkStyle.Stone => FolkStyle.Adobe,
            var c13_ when c13_ == FolkStyle.Adobe => FolkStyle.Stone,
        }));
    }

    /// <summary>
    /// La casa sin asentar: piezas en celdas (esquina en 0, 0; el frente en
    /// z = 0), la puerta y lo de adentro, en las mismas coordenadas.
    /// </summary>
    public static ((double H, double X, double Yaw, double Z) Bed, long Door, Blueprint Plan, (double H, double X, double Z) Stand, double WallTop) Layout(long width, FolkStyle style, bool twoStory = false)
    {
        (string Door, string Floor, string Gable, string Roof, string Wall, string Window) k = Kit(style);
        var p = new Cells();
        if (twoStory)
        {
            return _twoStory(p, k);
        }
        long w = width;
        long doorI = D.IsOdd(w) ? D.DivInt(w, 2) : 1L;
        p.Fill(k.Floor, w, Depth);
        for (long i = 0; i < w; i++)
        {
            // La puerta gira π: así la hoja abre hacia adentro (+z).
            if (i == doorI)
            {
                p.EdgeX(k.Door, i, 0L, yaw: System.Math.PI);
            }
            else
            {
                p.EdgeX(k.Window, i, 0L);
            }
            p.EdgeX(D.IsEven(i) ? k.Window : k.Wall, i, Depth);
        }
        for (long j = 0; j < Depth; j++)
        {
            p.EdgeZ(k.Gable, 0L, j, yaw: _w + j * System.Math.PI);
            p.EdgeZ(k.Gable, w, j, yaw: _w + j * System.Math.PI);
        }
        for (long i = 0; i < w; i++)
        {
            p.Cell(k.Roof, i, 0L, yaw: _n);
            p.Cell(k.Roof, i, 1L, yaw: _s);
        }
        // Adentro, contra el fondo; la entrada y la celda de atrás de la
        // puerta quedan libres (§16.1).
        p.Free(Pieces.Cofre, 0.42, 0.4);
        p.Free(Pieces.MesaComer, 0.5, 1.45);
        p.Free(Pieces.Banco, 0.5, 0.92);
        p.Free(Pieces.Farol, w - 0.3, 0.3);
        if (w == 5)
        {
            p.Free(Pieces.Banco, 1.45, 1.6, yaw: System.Math.PI / 2L);
        }
        (double H, double X, double Yaw, double Z) bed = (H: 0.0, X: w * C - 0.06 - BedHalfLength, Yaw: 0.0, Z: Depth * C - 0.06 - BedHalfWidth);
        (double H, double X, double Z) stand = (H: 0.0, X: (doorI + 0.5) * C, Z: 1.15 * C);
        return (Bed: bed, Door: p.DoorIndex.Value, Plan: p.Done("casa_aldea", "Casa", w, Depth), Stand: stand, WallTop: L);
    }

    /// <summary>
    /// Casa de dos pisos (4 × 2), como la de ladrillo de construcción (§9.1):
    /// escalera adentro que sube al este, piso alto de tablas.
    /// </summary>
    public static ((double H, double X, double Yaw, double Z) Bed, long Door, Blueprint Plan, (double H, double X, double Z) Stand, double WallTop) _twoStory(Cells p, (string Door, string Floor, string Gable, string Roof, string Wall, string Window) k)
    {
        const long w = 4;
        for (long i = 0; i < w; i++)
        {
            for (long j = 0; j < Depth; j++)
            {
                if ((i != 3) || (j != 0))
                {
                    p.Cell(k.Floor, i, j);
                }
            }
        }
        for (long lvl = 0; lvl < 2; lvl++)
        {
            for (long i = 0; i < w; i++)
            {
                if ((lvl == 0) && (i == 1))
                {
                    p.EdgeX(k.Door, i, 0L, yaw: System.Math.PI);
                }
                else
                {
                    p.EdgeX(((i == 2) || (lvl == 1)) ? k.Window : k.Wall, i, 0L, level: lvl);
                }
                p.EdgeX(D.IsOdd(i) ? k.Window : k.Wall, i, Depth, level: lvl);
            }
            for (long j = 0; j < Depth; j++)
            {
                string side = (lvl == 1) ? k.Gable : k.Wall;
                double yaw = (lvl == 1) ? _w + j * System.Math.PI : _w;
                p.EdgeZ(side, 0L, j, level: lvl, yaw: yaw);
                p.EdgeZ(side, w, j, level: lvl, yaw: yaw);
            }
        }
        p.Cell(Pieces.Escalera, 3L, 0L, yaw: _e);
        for (long i = 0; i < w; i++)
        {
            for (long j = 0; j < Depth; j++)
            {
                if ((i == 3) && (j == 0))
                {
                    continue;
                }
                p.Cell(Pieces.Suelo, i, j, level: 1L);
            }
        }
        for (long i = 0; i < w; i++)
        {
            p.Cell(k.Roof, i, 0L, level: 1L, yaw: _n);
            p.Cell(k.Roof, i, 1L, level: 1L, yaw: _s);
        }
        // Abajo, como la de un piso: la entrada (1, 0), la celda de atrás y la
        // de la escalera (2, 0) quedan libres.
        p.Free(Pieces.Cofre, 0.42, 0.4);
        p.Free(Pieces.MesaComer, 0.5, 1.45);
        p.Free(Pieces.Banco, 0.5, 0.92);
        p.Free(Pieces.Farol, 0.3, 0.3, level: 1L);
        p.Free(Pieces.Cofre, 2.5, 1.6, level: 1L);
        (double H, double X, double Yaw, double Z) bed = (H: L, X: 0.06 + BedHalfLength, Yaw: 0.0, Z: Depth * C - 0.06 - BedHalfWidth);
        return (Bed: bed, Door: p.DoorIndex.Value, Plan: p.Done("casa_aldea_alta", "Casa alta", w, Depth), Stand: (H: 0.0, X: 1.5 * C, Z: 1.15 * C), WallTop: 2L * L);
    }

    /// <summary>
    /// Arma la casa de ancho [width] (3–5) en (u, v) mirando a [yaw], sobre
    /// el suelo [heightAt] (alto sobre el mar en el plano de la aldea).
    /// null si el desnivel pide más de 2 bloques de cimiento (§16.1).
    /// </summary>
    public static FolkPlan Seat(double u, double v, double yaw, long width, FolkStyle style, System.Func<double, double, double> heightAt, bool twoStory = false, long building = -1)
    {
        ((double H, double X, double Yaw, double Z) Bed, long Door, Blueprint Plan, (double H, double X, double Z) Stand, double WallTop) lay = Layout(width, style, twoStory: twoStory);
        long w = lay.Plan.Width;
        double ox = ((-w) * C) / 2L;
        double oz = ((-Depth) * C) / 2L;
        // Un plano provisorio para pasar del marco al plano de la aldea.
        var probe = new FolkPlan(u: u, v: v, yaw: yaw, h0: 0.0, pieces: new DartList<(double H, string Type, double X, double Yaw, double Z)>());
        double ground(double x, double z)
        {
            var (pu, pv) = probe.UvOf(x, z);
            return heightAt(pu, pv);
        }
        // El piso, apenas sobre lo más alto de la huella (lo mismo que mira
        // `PlanSeat`): nada del terreno lo atraviesa.
        double top = -DartDouble.Infinity;
        for (long j = 0; j <= 2 * Depth; j++)
        {
            for (long i = 0; i <= 2 * w; i++)
            {
                top = System.Math.Max(top, ground(ox + ((i * C) / 2L), oz + ((j * C) / 2L)));
            }
        }
        double h0 = top + 0.02;
        var seat = PlanSeat.Seat(lay.Plan, 0L, ox, oz, (double x, double z) => ground(x, z) - h0);
        if ((seat.Why is not null) || (seat.Level != 0))
        {
            return null;
        }
        (double H, string Type, double X, double Yaw, double Z) door = seat.Pieces[lay.Door];
        // Afuera: pasada la escalinata de entrada, si la hay (un tramo por
        // celda hacia afuera).
        long stairs = seat.Pieces.Skip(seat.Pieces.Length - seat.Foundations).Where(((double H, string Type, double X, double Yaw, double Z) p) => (p.Type == PlanSeat.StoneStep) || (p.Type == PlanSeat.WoodStep)).Length;
        double outZ = oz - ((stairs > 0) ? (stairs + 0.3) * C : 0.65 * C);
        var house = new FolkHouse(style: style, width: w, floors: twoStory ? 2L : 1L, door: lay.Door, bed: (H: lay.Bed.H, X: ox + lay.Bed.X, Yaw: lay.Bed.Yaw, Z: oz + lay.Bed.Z), stand: (H: lay.Stand.H, X: ox + lay.Stand.X, Z: oz + lay.Stand.Z), threshold: (H: 0.0, X: door.X, Z: door.Z), outside: (H: ground(door.X, outZ) - h0, X: door.X, Z: outZ), wallTop: lay.WallTop);
        return new FolkPlan(u: u, v: v, yaw: yaw, h0: h0, pieces: DartList<(double H, string Type, double X, double Yaw, double Z)>.Unmodifiable(seat.Pieces), building: building, house: house);
    }

    public static Blueprint GrandPlan(string id)
    {
        return TownHouses.All.FirstWhere((Blueprint b) => b.Id == id);
    }

    /// <summary>
    /// Arma la casa [id] de `TownHouses` con el centro de su huella en
    /// (u, v) mirando a [yaw]. null si la ladera pide pilares o más cimiento
    /// del que hay: en una aldea estas casas van donde el suelo acompaña.
    /// </summary>
    public static FolkPlan Grand(string id, double u, double v, double yaw, System.Func<double, double, double> heightAt)
    {
        var bp = GrandPlan(id);
        (long BedLevel, double BedX, double BedZ, string Door, long Floors, FolkStyle Style, double X, double Z) kit = _grand.Get(id).Value;
        long w = bp.Width;
        long d = bp.Depth;
        double ox = ((-w) * C) / 2L;
        double oz = ((-d) * C) / 2L;
        var probe = new FolkPlan(u: u, v: v, yaw: yaw, h0: 0.0, pieces: new DartList<(double H, string Type, double X, double Yaw, double Z)>());
        double ground(double x, double z)
        {
            var (pu, pv) = probe.UvOf(x, z);
            return heightAt(pu, pv);
        }
        double top = -DartDouble.Infinity;
        double low = DartDouble.Infinity;
        for (long j = 0; j <= 2 * d; j++)
        {
            for (long i = 0; i <= 2 * w; i++)
            {
                double g = ground(ox + ((i * C) / 2L), oz + ((j * C) / 2L));
                top = System.Math.Max(top, g);
                low = System.Math.Min(low, g);
            }
        }
        if (top - low > PlanSeat.TallFooting)
        {
            return null;
        }
        double h0 = top + 0.02;
        var seat = PlanSeat.Seat(bp, 0L, ox, oz, (double x, double z) => ground(x, z) - h0);
        if ((seat.Why is not null) || (seat.Level != 0))
        {
            return null;
        }
        // Las celdas con piso: lo demás de la huella es patio.
        long n = seat.Pieces.Length - seat.Foundations;
        (long, long) cellOf(double x, double z)
        {
            return (D.Floor(((x - ox) / C)), D.Floor(((z - oz) / C)));
        }
        var floored = D.Build(new DartSet<(long, long)>(), l14_ =>
        {
            foreach ((double H, string Type, double X, double Yaw, double Z) p in seat.Pieces.Take(n))
            {
                if (Pieces.Of(p.Type) is var s15_ && s15_ is { } t16_ && t16_ is var def && ((def.Snap == Snap.Cell) && (!def.IsPath) && System.Math.Abs(p.H) < 0.06))
                {
                    l14_.Add(cellOf(p.X, p.Z));
                }
            }
        });
        var pieces = D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l17_ =>
        {
            foreach (var it18_ in seat.Pieces.Indexed)
            {
                long i = it18_.Item1;
                (double H, string Type, double X, double Yaw, double Z) p = it18_.Item2;
                if (i < n && System.Math.Abs(p.H) < 0.06 && _yard.Contains(p.Type) && (!floored.Contains(cellOf(p.X, p.Z))))
                {
                    l17_.Add((H: D.Build(new DartList<double>(), l19_ =>
                    {
                        foreach (double k in DartList<double>.Unmodifiable(new double[] { -0.5, 0.0, 0.5 }))
                        {
                            l19_.Add(ground(p.X + System.Math.Cos(p.Yaw) * C * k, p.Z + System.Math.Sin(p.Yaw) * C * k));
                        }
                    }).Reduce(System.Math.Min) - h0 - 0.03, Type: p.Type, X: p.X, Yaw: p.Yaw, Z: p.Z));
                }
                else
                {
                    l17_.Add(p);
                }
            }
        });
        var doors = D.Build(new DartList<long>(), l20_ =>
        {
            foreach (var it21_ in bp.Pieces.Indexed)
            {
                long i = it21_.Item1;
                (double H, string Type, double X, double Yaw, double Z) p = it21_.Item2;
                if (Pieces.Of(p.Type).Use == PieceUse.Door)
                {
                    l20_.Add(i);
                }
            }
        });
        long main = doors.FirstWhere((long i) => (bp.Pieces[i].Type == kit.Door) && System.Math.Abs(bp.Pieces[i].H) < 0.06);
        (double H, string Type, double X, double Yaw, double Z) door = pieces[main];
        long stairs = seat.Pieces.Skip(n).Where(((double H, string Type, double X, double Yaw, double Z) p) => ((p.Type == PlanSeat.StoneStep) || (p.Type == PlanSeat.WoodStep)) && System.Math.Abs((p.X - door.X)) < 0.1 && p.Z < door.Z).Length;
        // Al pie de la entrada y, si queda un patio delante, hasta la calle.
        double footZ = door.Z - ((stairs > 0) ? (stairs + 0.3) * C : 0.65 * C);
        double outZ = System.Math.Min(footZ, oz - 0.4 * C);
        (double H, double X, double Z) at(double z)
        {
            return (H: ground(door.X, z) - h0, X: door.X, Z: z);
        }
        double peak = 0.0;
        foreach ((double H, string Type, double X, double Yaw, double Z) p in bp.Pieces)
        {
            var def = Pieces.Of(p.Type);
            peak = System.Math.Max(peak, p.H + def.Height);
        }
        return new FolkPlan(u: u, v: v, yaw: yaw, h0: h0, pieces: DartList<(double H, string Type, double X, double Yaw, double Z)>.Unmodifiable(pieces), house: new FolkHouse(style: kit.Style, width: w, depth: d, floors: kit.Floors, grand: id, door: main, otherDoors: D.Build(new DartList<long>(), l22_ =>
        {
            foreach (long i in doors)
            {
                if (i != main)
                {
                    l22_.Add(i);
                }
            }
        }), bed: (H: kit.BedLevel * L, X: ox + kit.BedX * C, Yaw: 0.0, Z: oz + kit.BedZ * C), stand: (H: 0.0, X: ox + kit.X * C, Z: oz + kit.Z * C), threshold: (H: 0.0, X: door.X, Z: door.Z), approach: D.Build(new DartList<(double H, double X, double Z)>(), l23_ =>
        {
            if (outZ < footZ - 0.1)
            {
                l23_.Add(at(footZ));
            }
        }), outside: at(outZ), wallTop: peak));
    }

    /// <summary>
    /// La plaza del pozo de construcción (§16.2) en el centro. No lleva
    /// piso: el empedrado sigue el suelo (`FolkStreets.cs`) y cada pieza
    /// se apoya en el suelo de donde cae (el pozo, en lo más bajo de su
    /// lado), así en una ladera nada queda en el aire.
    /// </summary>
    public static FolkPlan Plaza(System.Func<double, double, double> heightAt, double yaw = 0.0)
    {
        var bp = Blueprints.Of("plaza_pozo");
        double ox = ((-bp.Width) * C) / 2L;
        double oz = ((-bp.Depth) * C) / 2L;
        var probe = new FolkPlan(u: 0.0, v: 0.0, yaw: yaw, h0: 0.0, pieces: new DartList<(double H, string Type, double X, double Yaw, double Z)>());
        double h0 = heightAt(0.0, 0.0);
        double ground(double x, double z)
        {
            var (pu, pv) = probe.UvOf(x, z);
            return heightAt(pu, pv) - h0;
        }
        DartList<(double H, string Type, double X, double Yaw, double Z)> @out = new DartList<(double H, string Type, double X, double Yaw, double Z)>();
        foreach ((double H, string Type, double X, double Yaw, double Z) p in bp.Placed(ox, oz, 0.0, 0L))
        {
            var def = Pieces.Of(p.Type);
            // El empedrado sigue el suelo: lo dibuja la aldea (§19.6).
            if (def.IsPath) continue;
            double g = default;
            if (def.Snap == Snap.Edge)
            {
                // Lo más bajo de sus dos puntas y el medio, hundido apenas: el
                // faldón de la pieza tapa el resto.
                double along = System.Math.Cos(p.Yaw);
                double across = System.Math.Sin(p.Yaw);
                g = DartList<double>.Of(new double[]
                {
                    ground(p.X, p.Z),
                    ground(p.X - ((along * C) / 2L), p.Z - ((across * C) / 2L)),
                    ground(p.X + ((along * C) / 2L), p.Z + ((across * C) / 2L)),
                }).Reduce(System.Math.Min) - 0.03;
            }
            else
            {
                g = ground(p.X, p.Z) - 0.03;
            }
            @out.Add((H: g, Type: p.Type, X: p.X, Yaw: p.Yaw, Z: p.Z));
        }
        return new FolkPlan(u: 0.0, v: 0.0, yaw: yaw, h0: h0, pieces: DartList<(double H, string Type, double X, double Yaw, double Z)>.Unmodifiable(@out));
    }

    /// <summary>
    /// La valla de tablas de una huerta (§16.2) de [w] × [d] celdas en
    /// (u, v) mirando a [yaw], con el portón al frente y postes en las
    /// esquinas. Cada tramo va apoyado en el suelo.
    /// </summary>
    public static FolkPlan Fence(double u, double v, double yaw, long w, long d, System.Func<double, double, double> heightAt)
    {
        var probe = new FolkPlan(u: u, v: v, yaw: yaw, h0: 0.0, pieces: new DartList<(double H, string Type, double X, double Yaw, double Z)>());
        double h0 = heightAt(u, v);
        double at(double x, double z)
        {
            var (pu, pv) = probe.UvOf(x, z);
            return heightAt(pu, pv) - h0;
        }
        double ox = ((-w) * C) / 2L;
        double oz = ((-d) * C) / 2L;
        long gate = D.DivInt(w, 2);
        DartList<(double H, string Type, double X, double Yaw, double Z)> @out = new DartList<(double H, string Type, double X, double Yaw, double Z)>();
        void add(string t, double x, double z, double yaw2)
        {
            // Hundido 0,03: en ladera ningún extremo queda en el aire.
            @out.Add((H: at(x, z) - 0.03, Type: t, X: x, Yaw: yaw2, Z: z));
        }
        for (long i = 0; i < w; i++)
        {
            double x = ox + (i + 0.5) * C;
            if (i != gate)
            {
                add(Pieces.VallaTablas, x, oz, 0.0);
            }
            add(Pieces.VallaTablas, x, oz + d * C, 0.0);
        }
        for (long j = 0; j < d; j++)
        {
            double z = oz + (j + 0.5) * C;
            add(Pieces.VallaTablas, ox, z, System.Math.PI / 2L);
            add(Pieces.VallaTablas, ox + w * C, z, System.Math.PI / 2L);
        }
        foreach (var it24_ in DartList<(long, long)>.Of(new (long, long)[]
        {
            (0L, 0L),
            (w, 0L),
            (0L, d),
            (w, d),
            (gate, 0L),
            (gate + 1, 0L),
        }))
        {
            long i = it24_.Item1;
            long j = it24_.Item2;
            add(Pieces.Poste, ox + i * C, oz + j * C, 0.0);
        }
        return new FolkPlan(u: u, v: v, yaw: yaw, h0: h0, pieces: @out);
    }

    /// <summary>
    /// Faroles sueltos en el plano de la aldea (u, v), cada uno en el suelo
    /// (§16.2): un plano en el centro, de frente a +u.
    /// </summary>
    public static FolkPlan Lamps(DartList<(double, double)> at, System.Func<double, double, double> heightAt)
    {
        double h0 = heightAt(0.0, 0.0);
        // Con yaw 0: x = −v, z = −u (ver [FolkPlan.uvOf]).
        return new FolkPlan(u: 0.0, v: 0.0, yaw: 0.0, h0: h0, pieces: D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l25_ =>
        {
            foreach (var it26_ in at)
            {
                double pu = it26_.Item1;
                double pv = it26_.Item2;
                l25_.Add((H: heightAt(pu, pv) - h0 - 0.02, Type: Pieces.Farol, X: -pv, Yaw: 0.0, Z: -pu));
            }
        }));
    }
}

/// <summary>Ayuda para armar en celdas (como `_Plan` de `Blueprints`).</summary>
public partial class Cells
{
    public const double C = 0.7;
    public const double L = 0.735;
    public readonly DartList<(double H, string Type, double X, double Yaw, double Z)> Pieces = new DartList<(double H, string Type, double X, double Yaw, double Z)>();
    public long? DoorIndex;

    public void _add(string t, double x, double z, long level, double yaw)
    {
        if (((global::Worldloom.Features.Building.Domain.Pieces.Of(t) is { } t27_ ? t27_.Use : default(PieceUse)) == PieceUse.Door) && (level == 0))
        {
            DoorIndex = Pieces.Length;
        }
        Pieces.Add((H: level * L, Type: t, X: x, Yaw: FolkHouseLib._wrap(yaw), Z: z));
    }

    public void Cell(string t, long i, long j, long level = 0, double yaw = 0.0)
    {
        _add(t, (i + 0.5) * C, (j + 0.5) * C, level, yaw);
    }

    public void Fill(string t, long w, long d)
    {
        for (long i = 0; i < w; i++)
        {
            for (long j = 0; j < d; j++)
            {
                Cell(t, i, j);
            }
        }
    }

    public void EdgeX(string t, long i, long j, long level = 0, double yaw = 0.0)
    {
        _add(t, (i + 0.5) * C, j * C, level, yaw);
    }

    public void EdgeZ(string t, long i, long j, long level = 0, double yaw = 1.5707963267948966)
    {
        _add(t, i * C, (j + 0.5) * C, level, yaw);
    }

    public void Free(string t, double x, double z, long level = 0, double yaw = 0.0)
    {
        _add(t, x * C, z * C, level, yaw);
    }

    public Blueprint Done(string id, string name, long w, long d)
    {
        return new Blueprint(id, name, w, d, DartList<(double H, string Type, double X, double Yaw, double Z)>.Unmodifiable(Pieces));
    }
}
public static partial class FolkHouseLib
{

    public static double _wrap(double a)
    {
        const double tau = 6.283185307179586;
        double r = D.Mod(a, tau);
        if (r < 0L)
        {
            r += tau;
        }
        if (System.Math.Abs((r - tau)) < 1e-9)
        {
            r = 0.0;
        }
        return r;
    }
}
