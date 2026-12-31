// Traducido de features/villages/domain/village.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Aldea, la ciudad de la liga o el campamento de un entrenador solo (en
/// una pista o arena, sin casas) (`aldeas_y_liga.md` §4). Los
/// asentamientos al azar (§14) suman caserío, pueblo, ciudad y ruinas.
/// </summary>
public sealed partial class VillageKind : DartEnum
{
    public static readonly VillageKind Village = new("village", 0);
    public static readonly VillageKind City = new("city", 1);
    public static readonly VillageKind Camp = new("camp", 2);
    public static readonly VillageKind Hamlet = new("hamlet", 3);
    public static readonly VillageKind Town = new("town", 4);
    public static readonly VillageKind Metropolis = new("metropolis", 5);
    public static readonly VillageKind Ruin = new("ruin", 6);

    public static readonly DartList<VillageKind> Values = DartList<VillageKind>.Unmodifiable(new VillageKind[] { Village, City, Camp, Hamlet, Town, Metropolis, Ruin });

    private VillageKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Qué es cada edificio (§5). Torre o campanario, muro roto y estela de
/// las ruinas (§14).
/// </summary>
public sealed partial class BuildingKind : DartEnum
{
    public static readonly BuildingKind House = new("house", 0);
    public static readonly BuildingKind Market = new("market", 1);
    public static readonly BuildingKind Sage = new("sage", 2);
    public static readonly BuildingKind MasterHall = new("masterHall", 3);
    public static readonly BuildingKind Stadium = new("stadium", 4);
    public static readonly BuildingKind Tower = new("tower", 5);
    public static readonly BuildingKind Ruin = new("ruin", 6);
    public static readonly BuildingKind Stele = new("stele", 7);
    /// <summary>Tramo de muralla de una ciudad (§14.10).</summary>
    public static readonly BuildingKind Wall = new("wall", 8);
    /// <summary>Huerta de un caserío: surcos con matas (§14.10).</summary>
    public static readonly BuildingKind Garden = new("garden", 9);

    public static readonly DartList<BuildingKind> Values = DartList<BuildingKind>.Unmodifiable(new BuildingKind[] { House, Market, Sage, MasterHall, Stadium, Tower, Ruin, Stele, Wall, Garden });

    private BuildingKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Un edificio, en el plano tangente de su aldea: centro (u, v) en u,
/// [yaw] (radianes, 0 = mira hacia +u), medidas y alturas sobre el mar.
/// </summary>
public partial class Building
{
    public readonly BuildingKind Kind;
    public readonly double U;
    public readonly double V;
    public readonly double Yaw;
    public readonly double Width;
    public readonly double Depth;
    public readonly double Height;
    /// <summary>Abajo del zócalo (bajo el suelo más bajo de las esquinas) y el piso.</summary>
    public readonly double Base;
    /// <summary>Abajo del zócalo (bajo el suelo más bajo de las esquinas) y el piso.</summary>
    public readonly double Floor;
    public readonly long Windows;
    /// <summary>Color del toldo o del estandarte (0: el de la cultura).</summary>
    public readonly long Color;
    /// <summary>
    /// Altura del suelo delante de la puerta: si queda más abajo que el
    /// piso, la casa lleva escalones de piedra (§14.11).
    /// </summary>
    public readonly double Door;

    public Building(BuildingKind kind, double u, double v, double yaw, double width, double depth, double height, double @base, double floor, long windows, long color = 0, double? door = default)
    {
        this.Kind = kind;
        this.U = u;
        this.V = v;
        this.Yaw = yaw;
        this.Width = width;
        this.Depth = depth;
        this.Height = height;
        this.Base = @base;
        this.Floor = floor;
        this.Windows = windows;
        this.Color = color;
        this.Door = door ?? floor;
    }

    /// <summary>
    /// El mismo edificio en «unidades de modelo» (÷ [k] alrededor del piso):
    /// el armador de mallas lo dibuja así y su marco lo vuelve a agrandar
    /// (§14.10), así los detalles (puertas, ventanas, aleros) escalan solos.
    /// </summary>
    public Building ScaledDown(double k)
    {
        return (k == 1) ? this : new Building(kind: Kind, u: U, v: V, yaw: Yaw, width: Width / k, depth: Depth / k, height: Height / k, @base: Floor - ((Floor - Base) / k), floor: Floor, windows: Windows, color: Color, door: Floor - ((Floor - Door) / k));
    }

    /// <summary>El mismo edificio con otro uso.</summary>
    public Building As(BuildingKind k)
    {
        return new Building(kind: k, u: U, v: V, yaw: Yaw, width: Width, depth: Depth, height: Height, @base: Base, floor: Floor, windows: Windows, color: Color, door: Door);
    }
}

/// <summary>Oficio de un aldeano (§6).</summary>
public sealed partial class VillagerRole : DartEnum
{
    public static readonly VillagerRole Trader = new("trader", 0);
    public static readonly VillagerRole Sage = new("sage", 1);
    public static readonly VillagerRole Master = new("master", 2);
    public static readonly VillagerRole Trainer = new("trainer", 3);
    public static readonly VillagerRole Neighbor = new("neighbor", 4);

    public static readonly DartList<VillagerRole> Values = DartList<VillagerRole>.Unmodifiable(new VillagerRole[] { Trader, Sage, Master, Trainer, Neighbor });

    private VillagerRole(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Carácter (cambia lo que dice).</summary>
public sealed partial class Temper : DartEnum
{
    public static readonly Temper Kind = new("kind", 0);
    public static readonly Temper Grumpy = new("grumpy", 1);
    public static readonly Temper Curious = new("curious", 2);
    public static readonly Temper Shy = new("shy", 3);

    public static readonly DartList<Temper> Values = DartList<Temper>.Unmodifiable(new Temper[] { Kind, Grumpy, Curious, Shy });

    private Temper(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Un encargo opcional (§7): traer [count] de [item], o mostrar una
/// criatura de la especie [species] (o de la familia, si [family] no es
/// null).
/// </summary>
public partial class QuestDef
{
    public readonly string Id;
    public readonly string Item;
    public readonly long Count;
    public readonly long? Species;
    public readonly string Family;
    public readonly string RewardItem;
    public readonly long RewardCount;
    /// <summary>Pista del Códice que da al cumplirlo (o null).</summary>
    public readonly string Hint;

    public QuestDef(string id, string rewardItem, long rewardCount, string item = null, long count = 0, long? species = default, string family = null, string hint = null)
    {
        this.Id = id;
        this.Item = item;
        this.Count = count;
        this.Species = species;
        this.Family = family;
        this.RewardItem = rewardItem;
        this.RewardCount = rewardCount;
        this.Hint = hint;
    }

    public bool IsShow
    {
        get => Item is null;
    }
}

/// <summary>
/// Un aldeano: quién es y su rutina (§6). Los puntos están en el plano de
/// su aldea (u, v, altura sobre el mar).
/// </summary>
public partial class Villager
{
    /// <summary>
    /// Su casa es de piezas (§16.6): [home] queda adentro, junto al lecho,
    /// y ahí se lo sigue viendo de noche.
    /// </summary>
    public readonly bool Indoors;
    /// <summary>Sereno: trabaja de noche (su horario va corrido 12 h, §14.4).</summary>
    public readonly bool Night;
    /// <summary>Vuelta que da en su trabajo (u, v, h por punto, cerrada), o null.</summary>
    public readonly float[] Patrol;
    /// <summary>Raza (índice en `FolkRoster.all`), o −1: la de su aldea (§14.1).</summary>
    public readonly long Folk;
    /// <summary>«aldea:3:5».</summary>
    public readonly string Id;
    public readonly string Name;
    public readonly VillagerRole Role;
    public readonly global::Worldloom.Features.Villages.Domain.Temper Temper;
    /// <summary>
    /// Puntos (u, v, h): la puerta de su casa, su trabajo y su lugar en la
    /// plaza.
    /// </summary>
    public readonly Vector3 Home;
    /// <summary>
    /// Puntos (u, v, h): la puerta de su casa, su trabajo y su lugar en la
    /// plaza.
    /// </summary>
    public readonly Vector3 Work;
    /// <summary>
    /// Puntos (u, v, h): la puerta de su casa, su trabajo y su lugar en la
    /// plaza.
    /// </summary>
    public readonly Vector3 Plaza;
    /// <summary>
    /// Caminos casa→trabajo, trabajo→plaza y plaza→casa: (u, v, h) cada
    /// ~0,5 u, siguiendo el suelo.
    /// </summary>
    public readonly DartList<float[]> Legs;
    public readonly DartList<DuelCreature> Team;
    public readonly long Level;
    /// <summary>Corre su horario (horas, ±0,4) para que no se muevan todos juntos.</summary>
    public readonly double Shift;
    /// <summary>Color de su ropa (0xRRGGBB).</summary>
    public readonly long Tint;
    public readonly QuestDef Quest;
    /// <summary>Elemento del maestro (nombre del enum), o null.</summary>
    public readonly string Element;

    public Villager(string id, string name, VillagerRole role, global::Worldloom.Features.Villages.Domain.Temper temper, Vector3 home, Vector3 work, Vector3 plaza, DartList<float[]> legs, DartList<DuelCreature> team, long level, double shift, long tint, QuestDef quest = null, string element = null, long folk = -1, bool night = false, float[] patrol = null, bool indoors = false)
    {
        this.Id = id;
        this.Name = name;
        this.Role = role;
        this.Temper = temper;
        this.Home = home;
        this.Work = work;
        this.Plaza = plaza;
        this.Legs = legs;
        this.Team = team;
        this.Level = level;
        this.Shift = shift;
        this.Tint = tint;
        this.Quest = quest;
        this.Element = element;
        this.Folk = folk;
        this.Night = night;
        this.Patrol = patrol;
        this.Indoors = indoors;
    }
}

/// <summary>Una aldea ya armada. Es función de la semilla: no se guarda.</summary>
public partial class Village
{
    /// <summary>Margen sin árboles alrededor de cada casa (u, §14.10).</summary>
    public const double ClearMargin = 10.0;
    /// <summary>
    /// Lo armado con piezas de construcción (§16): las casas (con
    /// [FolkPlan.house]), la plaza del pozo, las vallas de las huertas y
    /// los faroles de la calle.
    /// </summary>
    public readonly DartList<FolkPlan> Plans;
    /// <summary>
    /// Escala del lugar respecto de las medidas de modelo (§14.10): las
    /// aldeas del mundo usan [VillageScale.k]; el pueblo del lomo, 1.
    /// </summary>
    public readonly double Scale;
    /// <summary>Calles: (u, v, h) por punto, siguiendo el suelo, y su ancho (u).</summary>
    public readonly DartList<float[]> Streets;
    public readonly double StreetWidth;
    /// <summary>Cuántas alturas del suelo se guardan a lo ancho de una calle.</summary>
    public const int StreetAcross = 5;
    /// <summary>Por calle y punto, el suelo de la orilla derecha a la izquierda ([StreetAcross]).</summary>
    public DartList<float[]> StreetGround { get; init; } = new DartList<float[]>();
    /// <summary>Puntos por lado del empedrado de la plaza: uno cada media celda.</summary>
    public const int PlazaSide = 11;
    /// <summary>El suelo bajo la plaza, por filas de u; null sin plaza de pozo (§19.6).</summary>
    public float[] PlazaGround { get; init; }
    /// <summary>
    /// Lo que se cuenta de otros lugares cercanos (§14.4). Lo llena el
    /// planificador al final.
    /// </summary>
    public readonly DartList<string> Rumors;
    public readonly long Id;
    public readonly string Name;
    public readonly VillageKind Kind;
    /// <summary>Raza del lugar (índice en `FolkRoster.all`, §14.1).</summary>
    public readonly long Folk;
    public readonly CultureId Culture;
    public readonly long ContinentId;
    /// <summary>Centro (dirección unitaria) y altura del suelo ahí.</summary>
    public readonly double X;
    /// <summary>Centro (dirección unitaria) y altura del suelo ahí.</summary>
    public readonly double Y;
    /// <summary>Centro (dirección unitaria) y altura del suelo ahí.</summary>
    public readonly double Z;
    /// <summary>Centro (dirección unitaria) y altura del suelo ahí.</summary>
    public readonly double Ground;
    /// <summary>Hasta dónde llegan sus casas (u).</summary>
    public readonly double Radius;
    public readonly DartList<Building> Buildings;
    public readonly DartList<Villager> People;
    /// <summary>Nivel de la zona (de 5 cerca del inicio a 40 en lo más lejano).</summary>
    public readonly long Level;
    /// <summary>Índice del maestro de la liga en [League.masters], o null.</summary>
    public long? MasterSlot;

    public Village(long id, string name, VillageKind kind, CultureId culture, long continentId, double x, double y, double z, double ground, double radius, DartList<Building> buildings, DartList<Villager> people, long level, long folk = 0, DartList<string> rumors = null, double scale = 1.0, DartList<float[]> streets = null, double streetWidth = 0.0, DartList<FolkPlan> plans = null)
    {
        streets ??= new DartList<float[]>();
        plans ??= new DartList<FolkPlan>();
        this.Id = id;
        this.Name = name;
        this.Kind = kind;
        this.Culture = culture;
        this.ContinentId = continentId;
        this.X = x;
        this.Y = y;
        this.Z = z;
        this.Ground = ground;
        this.Radius = radius;
        this.Buildings = buildings;
        this.People = people;
        this.Level = level;
        this.Folk = folk;
        this.Scale = scale;
        this.Streets = streets;
        this.StreetWidth = streetWidth;
        this.Plans = plans;
        this.Rumors = rumors ?? new DartList<string>();
    }

    /// <summary>La plaza del centro es la del pozo, de piezas (§16.2).</summary>
    public bool WellPlaza
    {
        get => Plans.Any((FolkPlan p) => p.Building < 0 && p.Pieces.Any(((double H, string Type, double X, double Yaw, double Z) x) => x.Type == Pieces.MuroBajo));
    }

    /// <summary>Tiene gente que vive ahí (no campamento ni ruina).</summary>
    public bool Inhabited
    {
        get => (Kind != VillageKind.Camp) && (Kind != VillageKind.Ruin);
    }

    /// <summary>Aldea o ciudad de la liga (con arena, maestro y estadio, §4).</summary>
    public bool LeagueSite
    {
        get => (Kind == VillageKind.Village) || (Kind == VillageKind.City);
    }

    /// <summary>«caserío», «pueblo», «ruinas»… (§14.2).</summary>
    public string KindLabel
    {
        get => ((string)(Kind switch
        {
            var c1_ when c1_ == VillageKind.Village => "aldea",
            var c2_ when c2_ == VillageKind.City => "ciudad de la liga",
            var c3_ when c3_ == VillageKind.Camp => "campamento",
            var c4_ when c4_ == VillageKind.Hamlet => "caserío",
            var c5_ when c5_ == VillageKind.Town => "pueblo",
            var c6_ when c6_ == VillageKind.Metropolis => "ciudad",
            var c7_ when c7_ == VillageKind.Ruin => "ruinas",
        }));
    }

    /// <summary>«un caserío», «una ciudad», «unas ruinas».</summary>
    public string KindWithArticle
    {
        get => ((string)(Kind switch
        {
            var c8_ when ((c8_ == VillageKind.Village || c8_ == VillageKind.City) || c8_ == VillageKind.Metropolis) => $"una {KindLabel}",
            var c9_ when c9_ == VillageKind.Ruin => "unas ruinas",
            _ => $"un {KindLabel}",
        }));
    }

    /// <summary>
    /// Radio del claro que la escenografía deja vacío: hasta el borde del
    /// edificio más lejano más [clearMargin] (las ruinas, más justo: el
    /// bosque que las tapa es parte de su encanto).
    /// </summary>
    public double ClearRadius
    {
        get
        {
            double far = 0.0;
            foreach (var b in Buildings)
            {
                double reach = System.Math.Sqrt(b.U * b.U + b.V * b.V) + 0.5 * System.Math.Sqrt(b.Width * b.Width + b.Depth * b.Depth);
                if (reach > far)
                {
                    far = reach;
                }
            }
            return far + ((Kind == VillageKind.Ruin) ? (double)(3L) : (double)(ClearMargin));
        }
    }

    /// <summary>
    /// Si el punto (u, v) del plano local queda a más de [margin] u de todo
    /// edificio (muralla incluida) y de toda calle: donde F12 te puede
    /// dejar sin un muro pegado a la cara (§14.9).
    /// </summary>
    public bool ClearOf(double u, double v, double margin)
    {
        foreach (var b in Buildings)
        {
            double du = u - b.U;
            double dv = v - b.V;
            double r = 0.5 * System.Math.Sqrt(b.Width * b.Width + b.Depth * b.Depth) + margin;
            if (du * du + dv * dv < r * r)
            {
                return false;
            }
        }
        double rs = (StreetWidth / 2L) + margin;
        foreach (var line in Streets)
        {
            for (long i = 0; i + 1 < line.Length; i += 3L)
            {
                double du = u - (double)line[i];
                double dv = v - (double)line[i + 1];
                if (du * du + dv * dv < rs * rs)
                {
                    return false;
                }
            }
        }
        return true;
    }

    public Vector3 Direction
    {
        get => Vector3.Create(X, Y, Z);
    }

    /// <summary>Base del plano tangente (la misma para armar, dibujar y caminar).</summary>
    public (Vector3, Vector3) Basis
    {
        get => VillageLib.TangentBasis(Direction);
    }

    /// <summary>
    /// Dirección unitaria del punto (u, v) del plano, en un planeta de
    /// radio [planetRadius].
    /// </summary>
    public Vector3 At(double u, double v, double planetRadius)
    {
        var (e1, e2) = Basis;
        var o11_ = (Direction + (((e1 * u) + (e2 * v)) / planetRadius));
        o11_.Normalize();
        return o11_;
    }
}

/// <summary>
/// Cuánto más grande es todo en las aldeas del mundo que en las medidas de
/// modelo con que se diseñaron (viajero de 0,2 u): el viajero ahora mide
/// 0,49 u (`primera_persona.md` §2), así que × 2,45 (§14.10).
/// </summary>
public static partial class VillageScale
{
    public const double K = 2.45;
}
public static partial class VillageLib
{

    /// <summary>Base del plano tangente en [n] (unitaria): dos ejes perpendiculares.</summary>
    public static (Vector3, Vector3) TangentBasis(Vector3 n)
    {
        Vector3 helper = (System.Math.Abs(n.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e1 = n.Cross(helper);
        e1.Normalize();
        var e2 = n.Cross(e1);
        e2.Normalize();
        return (e1, e2);
    }
}
