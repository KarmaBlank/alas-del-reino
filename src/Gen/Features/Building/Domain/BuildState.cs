// Traducido de features/building/domain/build_state.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>Una base (`construccion.md` §3).</summary>
public partial class BuildBase
{
    public readonly long Id;
    public readonly string Name;
    public readonly BaseFrame Frame;
    /// <summary>La fogata que la fundó (puede ya no estar).</summary>
    public readonly long? Campfire;
    /// <summary>
    /// El titán que la lleva (la especie, `colosales.md` §11.3), o null si
    /// está quieta en el mundo. Su marco lo mueve quien conoce la pose.
    /// </summary>
    public readonly string Carrier;

    public BuildBase(long id, Vector3 center, Vector3 up, string name, long? campfire = default, string carrier = null, Vector3 east = null)
    {
        this.Id = id;
        this.Name = name;
        this.Campfire = campfire;
        this.Carrier = carrier;
        this.Frame = (east is null) ? new BaseFrame(center, up) : new BaseFrame(default(BaseFrame.CtorAxes), center, up, east);
        Frame.Afloat = RaftRules.IsRaft(Carrier);
    }

    public Vector3 Center
    {
        get => Frame.Center;
    }

    public Vector3 Up
    {
        get => Frame.Up;
    }
}

/// <summary>Una pieza construida, en la grilla de su base.</summary>
public partial class PieceRecord
{
    public readonly long Id;
    public readonly long Base;
    /// <summary>
    /// Huecos y vidrios de una pared editable (`construccion_v3.md` §5,
    /// `WallHoles`); 0: sin huecos.
    /// </summary>
    public readonly long Mask;
    public readonly string Type;
    /// <summary>Punto en el plano de la base, alto sobre su centro y giro.</summary>
    public readonly double X;
    /// <summary>Punto en el plano de la base, alto sobre su centro y giro.</summary>
    public readonly double Z;
    /// <summary>Punto en el plano de la base, alto sobre su centro y giro.</summary>
    public readonly double H;
    /// <summary>Punto en el plano de la base, alto sobre su centro y giro.</summary>
    public readonly double Yaw;
    public readonly string Author;
    /// <summary>Hora del mundo en que se colocó.</summary>
    public readonly double Born;
    /// <summary>Puesta sin grilla (`construccion.md` §3): no ocupa lugar.</summary>
    public readonly bool Free;
    /// <summary>
    /// Inclinación de un camino: (nx, nz) de la normal del terreno en el
    /// marco de la base (§6). null: derecha con la base.
    /// </summary>
    public readonly (double, double)? Tilt;
    /// <summary>El lugar de la grilla que ocupa (null: libres, establo, corral).</summary>
    private string SlotLate;
    private bool SlotLateSet;
    public string Slot
    {
        get
        {
            if (!SlotLateSet) { SlotLate = BuildGrid.SlotOfPlaced(Def, X, Z, Yaw, H, free: Free); SlotLateSet = true; }
            return SlotLate;
        }
        set { SlotLate = value; SlotLateSet = true; }
    }

    public PieceRecord(long id, long @base, string type, double x, double z, double h, double yaw, string author, double born, bool free = false, (double, double)? tilt = default, long mask = 0)
    {
        this.Id = id;
        this.Base = @base;
        this.Type = type;
        this.X = x;
        this.Z = z;
        this.H = h;
        this.Yaw = yaw;
        this.Author = author;
        this.Born = born;
        this.Free = free;
        this.Tilt = tilt;
        this.Mask = mask;
    }

    /// <summary>La misma pieza con otra máscara de huecos.</summary>
    public PieceRecord WithMask(long m)
    {
        return new PieceRecord(id: Id, @base: Base, type: Type, x: X, z: Z, h: H, yaw: Yaw, author: Author, born: Born, free: Free, tilt: Tilt, mask: m);
    }

    public PieceDef Def
    {
        get => Pieces.Of(Type);
    }

    /// <summary>El nivel de la grilla 3D en que está (§3).</summary>
    public long Level
    {
        get => BuildGrid.GroundLevel(H + 0.06);
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_["i"] = Id;
            l1_["b"] = Base;
            l1_["o"] = Type;
            l1_["x"] = X;
            l1_["z"] = Z;
            l1_["h"] = H;
            l1_["g"] = Yaw;
            l1_["j"] = Author;
            l1_["t"] = Born;
            if (Free)
            {
                l1_["l"] = true;
            }
            if (Tilt is var s2_ && s2_ is { } t3_ && t3_ is var t)
            {
                l1_["n"] = DartList<double>.Of(new double[] { t.Item1, t.Item2 });
            }
            if (Mask != 0)
            {
                l1_["m"] = Mask;
            }
        });
    }

    public static PieceRecord FromJson(object m)
    {
        if (!(D.IsMap(m)))
        {
            return null;
        }
        var type = D.AsMap<object, object>(m)["o"];
        if ((!(type is string)) || (Pieces.Of(((string)type)) is null))
        {
            return null;
        }
        return new PieceRecord(id: BuildStateLib._int(D.AsMap<object, object>(m)["i"]), @base: BuildStateLib._int(D.AsMap<object, object>(m)["b"]), type: ((string)type), x: BuildStateLib._d(D.AsMap<object, object>(m)["x"]), z: BuildStateLib._d(D.AsMap<object, object>(m)["z"]), h: BuildStateLib._d(D.AsMap<object, object>(m)["h"]), yaw: BuildStateLib._d(D.AsMap<object, object>(m)["g"]), author: ((string)D.AsMap<object, object>(m)["j"]) ?? "", born: BuildStateLib._d(D.AsMap<object, object>(m)["t"]), free: D.Eq(D.AsMap<object, object>(m)["l"], true), tilt: BuildStateLib._tilt(D.AsMap<object, object>(m)["n"]), mask: BuildStateLib._int(D.AsMap<object, object>(m)["m"] ?? 0L));
    }
}

/// <summary>Una acción que se puede deshacer (§6): colocar o desarmar.</summary>
public partial class UndoEntry
{
    public readonly long Id;
    /// <summary>
    /// true: se colocó [piece] (deshacer la desarma); false: se desarmó
    /// (deshacer la vuelve a poner).
    /// </summary>
    public readonly bool Placed;
    public readonly PieceRecord Piece;

    public UndoEntry(long id, bool placed, PieceRecord piece)
    {
        this.Id = id;
        this.Placed = placed;
        this.Piece = piece;
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object> { { "e", Id }, { "c", Placed }, { "p", Piece.ToJson() } };
    }

    public static UndoEntry FromJson(object m)
    {
        if (!(D.IsMap(m)))
        {
            return null;
        }
        var p = PieceRecord.FromJson(D.AsMap<object, object>(m)["p"]);
        if (p is null)
        {
            return null;
        }
        return new UndoEntry(BuildStateLib._int(D.AsMap<object, object>(m)["e"]), D.Eq(D.AsMap<object, object>(m)["c"], true), p);
    }
}

/// <summary>Lo que un cambio hace en mi inventario.</summary>
public partial class BuildEffect
{
    public readonly DartMap<string, long> Gained = new DartMap<string, long>();
    public readonly DartMap<string, long> Spent = new DartMap<string, long>();

    public bool IsEmpty
    {
        get => Gained.IsEmpty && Spent.IsEmpty;
    }
}

/// <summary>
/// Todo lo construido de un mundo (`construccion.md` §12). Como
/// `WorldChanges` de la fase 3: todas las PCs tienen una copia, **solo el
/// anfitrión** decide (`BuildAuthority`) y todos aplican los cambios con
/// [apply] en el orden en que llegan. Dart puro.
/// </summary>
public partial class BuildState
{
    public const long UndoKeep = 20;
    public const long ChestSlots = 24;
    public static readonly DartList<string> Names = DartList<string>.Unmodifiable(new string[]
    {
        "Hogar del Viento",
        "Claro Dorado",
        "Nido de Musgo",
        "Loma Azul",
        "Rincón del Farol",
        "Vado de Juncos",
        "Cerro del Alba",
        "Huerto Viejo",
        "Puente de Piedra",
        "Pozo Claro",
        "Colina Tibia",
        "Rama Alta",
        "Prado Hondo",
        "Arco del Río",
        "Piedra Lunar",
        "Brezo Rojo",
        "Fuente Mansa",
        "Sendero Gris",
        "Molino Quieto",
        "Cumbre Suave",
        "Orilla Clara",
        "Roble Viejo",
        "Valle Sereno",
        "Faro del Norte",
    });
    /// <summary>Quien firma las piezas de las obras grandes (`obras_grandes.md`).</summary>
    public const string WorksAuthor = "obra";
    public const string NoSupport = "Sin apoyo: pon un pilar o una pared debajo";
    /// <summary>
    /// Dónde se puede construir en una obra que viaja (`colosales.md`
    /// §11.3): la plaza del titán [carrier], fuera del pueblo y de la
    /// piedra; (x, z) en el marco de la obra. Lo engancha quien conoce los
    /// titanes, una vez (vale para todos los estados).
    /// </summary>
    public static System.Func<string, double, double, string> CarrierGuard;
    /// <summary>
    /// Versión del formato: 2 desde la escala ×1,75 (`construccion.md`
    /// §3.1, §10); 3 sin bloques (`construccion_v3.md` §9: los de antes se
    /// devuelven en un cofre al cargar, [_returnBlocks]).
    /// </summary>
    public const long FormatVersion = 3;
    /// <summary>Desde esta versión las medidas ya están en la escala ×1,75.</summary>
    public const long _scaledVersion = 2;
    public readonly DartMap<long, BuildBase> Bases = new DartMap<long, BuildBase>();
    public readonly PieceMap Pieces = new PieceMap();
    public readonly DartMap<long, Inventory> Chests = new DartMap<long, Inventory>();
    /// <summary>
    /// Nivel y tipo de cada cofre (`inventario.md` §6). Uno sin meta es
    /// nivel 1, Auto.
    /// </summary>
    public readonly DartMap<long, global::Worldloom.Features.Storage.Domain.ChestMeta> ChestMeta = new DartMap<long, global::Worldloom.Features.Storage.Domain.ChestMeta>();
    public readonly DartMap<long, PotState> Pots = new DartMap<long, PotState>();
    /// <summary>Las puertas abiertas (`construccion.md` §7.3); las demás, cerradas.</summary>
    private DartSet<long> OpenDoorsLate;
    private bool OpenDoorsLateSet;
    public DartSet<long> OpenDoors
    {
        get
        {
            if (!OpenDoorsLateSet) { OpenDoorsLate = new DoorSet((long id) =>
            {
                var p = Pieces[id];
                if (p is not null)
                {
                    _doorsRev = _doorRev[p.Base] = ChangeStamp.Next();
                }
            }); OpenDoorsLateSet = true; }
            return OpenDoorsLate;
        }
        set { OpenDoorsLate = value; OpenDoorsLateSet = true; }
    }
    public readonly DartMap<long, long> _doorRev = new DartMap<long, long>();
    public long _doorsRev = 0;
    /// <summary>Andamios de planos proyectados (`construccion.md` §9.2).</summary>
    public readonly DartMap<long, ScaffoldOfBlueprints> Scaffolds = new DartMap<long, ScaffoldOfBlueprints>();
    /// <summary>Las últimas acciones de la sala, de la más vieja a la más nueva.</summary>
    public readonly DartList<UndoEntry> Undo = new DartList<UndoEntry>();
    public long NextId = 1;
    public long Seq = 0;
    /// <summary>
    /// Sube con cada cambio, también lo que entra o sale de un cofre (los
    /// paneles se rearman entonces). Lo construido mira [layoutRev].
    /// </summary>
    public long Revision = 0;
    public long _basesRev = 0;
    /// <summary>
    /// Los cofres al lado de cada estación, con la marca de las piezas de su
    /// obra (los arma `PostRules.chestsFor`).
    /// </summary>
    public readonly DartMap<long, (long, DartList<long>)> NearChests = new DartMap<long, (long, DartList<long>)>();
    public readonly DartMap<long, (long, double)> _extent = new DartMap<long, (long, double)>();
    /// <summary>
    /// Por qué no se puede poner [type] en (x, z, yaw) de [base] (null: se
    /// puede). Lo del terreno (agua, pendiente) lo mira quien construye.
    /// Reglas de otros sistemas sobre la base (la granja: no se pone un
    /// suelo sobre la huerta ni se desarma un corral con animales,
    /// `construccion.md` §16). No se guardan: las engancha quien las tiene.
    /// </summary>
    public System.Func<long, PieceDef, double, double, string> PlaceGuard;
    public System.Func<PieceRecord, string> _keep;
    /// <summary>
    /// El terreno de cada obra, en su marco (`construccion_v3.md` §4). Sin
    /// él (pruebas viejas, obras sin terreno) no se mira el apoyo.
    /// </summary>
    public System.Func<long, System.Func<double, double, double>> SupportGround;
    public readonly DartMap<long, (long, BuildSupport)> _support = new DartMap<long, (long, BuildSupport)>();

    /// <summary>
    /// La marca del último cambio en lo construido: obras, piezas y puertas.
    /// Un cofre que recibe algo no la mueve (`rendimiento.md` §10.12).
    /// </summary>
    public long LayoutRev
    {
        get => System.Math.Max(_basesRev, System.Math.Max(Pieces.Revision, _doorsRev));
    }

    /// <summary>La marca de lo que choca en [base]: sus piezas y sus puertas.</summary>
    public long SolidRevOf(long @base)
    {
        return System.Math.Max(Pieces.RevOf(@base), _doorRev.Get(@base) ?? 0);
    }

    // ── Preguntas ──────────────────────────────────────────────────────
    public IEnumerable<PieceRecord> PiecesOf(long @base)
    {
        return Pieces.Of(@base);
    }

    /// <summary>
    /// Las piezas de [base] que caen en la caja de (x0, z0) a (x1, z1) vista
    /// desde arriba, todos los niveles (la caja arrastrada,
    /// `construccion_v3.md` §7).
    /// </summary>
    public DartSet<long> PiecesInBox(long @base, double x0, double z0, double x1, double z1, double pad = 0.05)
    {
        double ax = System.Math.Min(x0, x1) - pad;
        double bx = System.Math.Max(x0, x1) + pad;
        double az = System.Math.Min(z0, z1) - pad;
        double bz = System.Math.Max(z0, z1) + pad;
        return D.Build(new DartSet<long>(), l4_ =>
        {
            foreach (var p in PiecesOf(@base))
            {
                if (p.X >= ax && p.X <= bx && p.Z >= az && p.Z <= bz)
                {
                    l4_.Add(p.Id);
                }
            }
        });
    }

    public long CountOf(long @base)
    {
        return Pieces.CountOf(@base);
    }

    /// <summary>¿Es una obra grande (la fundó el mundo) y no una base de alguien?</summary>
    public bool IsWork(long @base)
    {
        return PiecesOf(@base).Any((PieceRecord p) => p.Type == global::Worldloom.Features.Building.Domain.Pieces.CorazonTorre);
    }

    /// <summary>
    /// Hasta dónde llega [base] desde su centro (u): su pieza más lejana
    /// (0 sin piezas). Se guarda hasta que cambien sus piezas.
    /// </summary>
    public double ExtentOf(long @base)
    {
        long rev = Pieces.RevOf(@base);
        (long, double)? c = _extent.Get(@base);
        if ((c is not null) && (c.Value.Item1 == rev))
        {
            return c.Value.Item2;
        }
        double e = PiecesOf(@base).Fold(0.0, (double m, PieceRecord p) => System.Math.Max(m, System.Math.Sqrt(p.X * p.X + p.Z * p.Z + p.H * p.H)));
        _extent[@base] = (rev, e);
        return e;
    }

    /// <summary>
    /// Lo que abarca [base] (u desde su centro): sus piezas y
    /// [BaseRules.reach] alrededor (`construccion_v3.md` §6). Para lo que
    /// mira de lejos (veletas, rayos del martillo, zonas protegidas).
    /// </summary>
    public double RadiusOf(long @base)
    {
        return ExtentOf(@base) + BaseRules.Reach;
    }

    /// <summary>
    /// La obra que tiene una pieza a menos de [BaseRules.reach] + [extra] de
    /// [p] (la de la pieza más cercana si hay dos), o null (§6: sin zonas).
    /// Una obra sin piezas (la de un lomo recién fundada) cuenta su centro.
    /// [where] deja afuera las que no cumplan.
    /// </summary>
    public BuildBase BaseAt(Vector3 p, double extra = 0.0, System.Func<BuildBase, bool> where = null)
    {
        double r = BaseRules.Reach + extra;
        BuildBase best = default;
        double bestD = r * r;
        foreach (var b in Bases.Values)
        {
            if (b.Center.DistanceTo(p) > ExtentOf(b.Id) + r)
            {
                continue;
            }
            if ((where is not null) && (!where(b)))
            {
                continue;
            }
            var l = p - b.Center;
            double x = l.Dot(b.Frame.East);
            double z = l.Dot(b.Frame.North);
            double h = l.Dot(b.Frame.Up);
            bool any = false;
            foreach (var q in PiecesOf(b.Id))
            {
                any = true;
                double dx = q.X - x;
                double dz = q.Z - z;
                double dh = q.H - h;
                double d = dx * dx + dz * dz + dh * dh;
                if (d <= bestD)
                {
                    bestD = d;
                    best = b;
                }
            }
            if (!any)
            {
                double d = x * x + z * z + h * h;
                if (d <= bestD)
                {
                    bestD = d;
                    best = b;
                }
            }
        }
        return best;
    }

    /// <summary>
    /// Dentro de una base (para la fase 6: de noche no entran criaturas que
    /// atacan).
    /// </summary>
    public bool Inside(Vector3 p)
    {
        return BaseAt(p) is not null;
    }

    public bool HasUse(long @base, PieceUse use)
    {
        return Pieces.WithUse(@base, use).IsNotEmpty;
    }

    /// <summary>Los cofres de [base], del más viejo al más nuevo.</summary>
    public DartList<(long, Inventory)> ChestsOf(long @base)
    {
        return D.Build(new DartList<(long, Inventory)>(), l5_ =>
        {
            foreach (var p in Pieces.WithUse(@base, PieceUse.Chest))
            {
                if (Chests[p.Id] is var s6_ && s6_ is { } t7_ && t7_ is var c)
                {
                    l5_.Add((p.Id, c));
                }
            }
        });
    }

    /// <summary>El nivel y el tipo del cofre [id].</summary>
    public global::Worldloom.Features.Storage.Domain.ChestMeta MetaOf(long id)
    {
        return (ChestMeta[id] ??= new global::Worldloom.Features.Storage.Domain.ChestMeta());
    }

    /// <summary>Los cofres de [base] para apilar (`inventario.md` §7).</summary>
    public DartList<(double H, long Id, double X, double Yaw, double Z)> PlacedChestsOf(long @base)
    {
        return D.Build(new DartList<(double H, long Id, double X, double Yaw, double Z)>(), l8_ =>
        {
            foreach (var p in Pieces.WithUse(@base, PieceUse.Chest))
            {
                l8_.Add((H: p.H, Id: p.Id, X: p.X, Yaw: p.Yaw, Z: p.Z));
            }
        });
    }

    /// <summary>
    /// Dónde queda un cofre puesto en (x, z) de [base]: sobre la columna
    /// que tiene a mano, o null si va en el suelo (`inventario.md` §7).
    /// </summary>
    public (long Below, double H, double X, double Yaw, double Z)? ChestStackAt(long @base, double x, double z)
    {
        var def = global::Worldloom.Features.Building.Domain.Pieces.Of(global::Worldloom.Features.Building.Domain.Pieces.Cofre);
        return ChestStacks.Snap(PlacedChestsOf(@base), x, z, radius: def.Radius, height: def.Height);
    }

    /// <summary>Si el cofre [id] tiene otro encima (no se desarma).</summary>
    public bool ChestHasAbove(long id)
    {
        var p = Pieces[id];
        if ((p is null) || (p.Def.Use != PieceUse.Chest))
        {
            return false;
        }
        return ChestStacks.HasAbove(id, PlacedChestsOf(p.Base), radius: p.Def.Radius);
    }

    public System.Func<PieceRecord, string> DismantleGuard
    {
        get => _whyKeep;
        set
        {
            _keep = @value;
        }
    }

    public string _whyKeep(PieceRecord p)
    {
        return (p.Type == global::Worldloom.Features.Building.Domain.Pieces.CorazonTorre) ? "El corazón de la torre no se mueve" : (_keep is { } t9_ ? t9_(p) : default(string));
    }

    /// <summary>El apoyo de las piezas de [base], recalculado solo si algo cambió.</summary>
    public BuildSupport SupportOf(long @base)
    {
        System.Func<double, double, double> g = (SupportGround is { } t10_ ? t10_(@base) : default(System.Func<double, double, double>));
        if (g is null)
        {
            return null;
        }
        (long, BuildSupport)? c = _support.Get(@base);
        long rev = Pieces.RevOf(@base);
        if ((c is not null) && (c.Value.Item1 == rev))
        {
            return c.Value.Item2;
        }
        if (c is null)
        {
            var s2 = new BuildSupport(PiecesOf(@base), g);
            _support[@base] = (rev, s2);
            return s2;
        }
        // Al día con lo que cambió, sin recalcular todo (§4).
        var s = c.Value.Item2;
        var now = D.Build(new DartMap<long, PieceRecord>(), l11_ =>
        {
            foreach (var p in PiecesOf(@base))
            {
                l11_[p.Id] = p;
            }
        });
        foreach (long id in s.Ids.ToList())
        {
            if (!now.ContainsKey(id))
            {
                s.Remove(id);
            }
        }
        foreach (var p in now.Values)
        {
            s.Add(p);
        }
        _support[@base] = (rev, s);
        return s;
    }

    /// <summary>
    /// Por qué [type] no tiene apoyo en (x, z, h) de [base], o null
    /// (`construccion_v3.md` §4). Sin [base] (funda una obra nueva), basta
    /// con el terreno de [ground].
    /// </summary>
    public string SupportProblem(long? @base, string type, double x, double z, double yaw, double h, bool free = false, System.Func<double, double, double> ground = null, long mask = 0)
    {
        var rec = new PieceRecord(id: -1L, @base: @base ?? (-1), type: type, x: x, z: z, h: h, yaw: yaw, author: "", born: 0.0, free: free, mask: mask);
        double? v = SupportValue(@base, rec, ground: ground);
        return ((v is null) || v.Value > BuildSupport.Eps) ? (string)(null) : (string)(NoSupport);
    }

    /// <summary>El apoyo que tendría [rec] en [base] (null: no se mira el apoyo).</summary>
    public double? SupportValue(long? @base, PieceRecord rec, System.Func<double, double, double> ground = null)
    {
        BuildSupport s = (@base is not null) ? SupportOf(@base.Value) : ((ground is null) ? (BuildSupport)(null) : (BuildSupport)(new BuildSupport(new DartList<PieceRecord>(), ground)));
        return (s is { } t12_ ? t12_.Candidate(rec) : default(double?));
    }

    /// <summary>
    /// Al borde del voladizo (§3: el fantasma va ámbar): tiene apoyo, no
    /// está sobre nada firme y una celda más de costado ya no lo tendría.
    /// </summary>
    public static bool WeakSupport(string type, double support)
    {
        var d = global::Worldloom.Features.Building.Domain.Pieces.Of(type);
        if ((d is null) || support <= BuildSupport.Eps || support >= 0.9)
        {
            return false;
        }
        return support - ((double)1 / BuildSupport.Cantilever(d)) <= BuildSupport.Eps;
    }

    /// <summary>Por qué no se puede quitar [id]: sostiene piezas que se caerían.</summary>
    public string RemovalProblem(long id)
    {
        var p = Pieces[id];
        if (p is null)
        {
            return null;
        }
        if (RaftRules.IsRaft((Bases[p.Base] is { } t13_ ? t13_.Carrier : default(string))))
        {
            var why = RaftRules.RemoveProblem(PiecesOf(p.Base), p);
            if (why is not null)
            {
                return why;
            }
        }
        long n = (SupportOf(p.Base) is { } t14_ ? ((long?)t14_.OrphansWithout(id).Length) : default(long?)) ?? 0;
        if (n == 0)
        {
            return null;
        }
        return (n == 1) ? "Sostiene 1 pieza" : $"Sostiene {n} piezas";
    }

    public string PlacementProblem(long @base, string type, double x, double z, double yaw, double h = 0.0, bool free = false, long? replacing = default)
    {
        var b = Bases[@base];
        var def = global::Worldloom.Features.Building.Domain.Pieces.Of(type);
        if ((b is null) || (def is null))
        {
            return "No hay base aquí";
        }
        if (CountOf(@base) >= BaseRules.MaxPieces)
        {
            return "La base está llena";
        }
        if (System.Math.Sqrt(x * x + z * z) > BaseRules.MaxSpan)
        {
            return $"{b.Name} no llega tan lejos";
        }
        if (RaftRules.IsRaft(b.Carrier))
        {
            var why = RaftRules.PlaceProblem(PiecesOf(@base), def, x, z);
            if (why is not null)
            {
                return why;
            }
        }
        else if (def.Category == PieceCategory.Raft)
        {
            return RaftRules.NeedsWater;
        }
        else if (b.Carrier is var s15_ && s15_ is { } t16_ && t16_ is var c)
        {
            var why = (CarrierGuard is { } t17_ ? t17_(c, x, z) : default(string));
            if (why is not null)
            {
                return why;
            }
        }
        // Sin grilla (§3): solo no dos iguales en el mismo punto.
        if (free)
        {
            foreach (var p in PiecesOf(@base))
            {
                if (p.Type != type)
                {
                    continue;
                }
                double dx = p.X - x;
                double dz = p.Z - z;
                double dh = p.H - h;
                if (dx * dx + dz * dz + dh * dh < 0.03 * 0.03)
                {
                    return "Ya hay una igual aquí";
                }
            }
            return (PlaceGuard is { } t18_ ? t18_(@base, def, x, z) : default(string));
        }
        var slot = BuildGrid.SlotOf(def, x, z, yaw, BuildGrid.GroundLevel(h + 0.06));
        // La escalera y el bloque van sobre un suelo (otras capas de la celda),
        // pero no juntos (§7.1, §7.4): la clave del bloque de su celda, y al
        // revés.
        string cross = (slot is null) ? (string)(null) : (string)(_crossSlot(def, slot));
        double r = _footprint(def);
        foreach (var p in PiecesOf(@base))
        {
            if (p.Id == replacing)
            {
                continue;
            }
            if (slot is not null)
            {
                if (p.Slot == slot)
                {
                    return "Ya hay algo aquí";
                }
                if ((cross is not null) && (p.Slot == cross) && (_solidCell(p.Def) is not null))
                {
                    return "Ya hay algo aquí";
                }
                continue;
            }
            // Muebles, establo y corral: chocan entre ellos en su nivel.
            if (p.Free || System.Math.Abs((p.H - h)) > 0.3)
            {
                continue;
            }
            if ((p.Def.Snap != Snap.Free) && (p.Slot is not null))
            {
                continue;
            }
            if ((p.Def.Snap != Snap.Free) && (p.Def.Snap != Snap.Vertex))
            {
                continue;
            }
            // Un cofre sobre otro se apila (`inventario.md` §7).
            if ((def.Use == PieceUse.Chest) && (p.Def.Use == PieceUse.Chest) && (ChestStackAt(@base, x, z) is not null))
            {
                continue;
            }
            double dx = p.X - x;
            double dz = p.Z - z;
            if (System.Math.Sqrt(dx * dx + dz * dz) < r + _footprint(p.Def) + BaseRules.FreeGap)
            {
                return $"Muy cerca: {DartString.ToLowerCase(p.Def.Name)}";
            }
        }
        return (PlaceGuard is { } t19_ ? t19_(@base, def, x, z) : default(string));
    }

    /// <summary>
    /// Ocupado → arriba (`construccion.md` §3): si el lugar de [place] ya
    /// tiene una pieza, una de borde o un bloque prueba hasta dos niveles más
    /// arriba (mirar una pared con otra la apila). Un bloque sobre un suelo
    /// no sube: va en su capa (§7.4).
    /// </summary>
    public (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) FreeAbove(long @base, PieceDef def, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) place)
    {
        (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p = place;
        for (long k = 0; k < 2; k++)
        {
            var slot = p.Slot;
            if (slot is null)
            {
                break;
            }
            // A mano, la viga que mira una pared sigue yendo encima de ella,
            // aunque su lugar sea otro.
            string wall = BuildGrid.IsBeam(def) ? (string)(DartString.Substring(slot, 0L, DartString.Length(slot) - 2)) : (string)(null);
            if (!PiecesOf(@base).Any((PieceRecord q) => (q.Slot == slot) || (q.Slot == wall)))
            {
                break;
            }
            if ((def.Snap == Snap.Edge) || (def.Walk == WalkShape.Block) || (def.Walk == WalkShape.HalfBlock))
            {
                p = BuildGrid.Up(def, p);
            }
            else
            {
                break;
            }
        }
        return p;
    }

    /// <summary>Si [d] llena su celda: bloque o medio bloque (false) o escalera (true).</summary>
    public static bool? _solidCell(PieceDef d)
    {
        return ((bool?)(d.Walk switch
        {
            var c20_ when (c20_ == WalkShape.Block || c20_ == WalkShape.HalfBlock) => false,
            var c21_ when c21_ == WalkShape.Stair => true,
            _ => null,
        }));
    }

    /// <summary>
    /// La clave de la otra capa que choca con [def] en su celda: la de la
    /// escalera para un bloque y la de los bloques para una escalera.
    /// </summary>
    public static string _crossSlot(PieceDef def, string slot)
    {
        bool? kind = _solidCell(def);
        if (kind is null)
        {
            return null;
        }
        var parts = DartString.Split(slot, ":");
        if ((parts.Length != 5) || (parts[0] != "c"))
        {
            return null;
        }
        parts[3] = $"{((kind.Value ? CellLayer.Block : CellLayer.Stair).Index)}";
        return parts.Join(":");
    }

    /// <summary>
    /// Las piezas de un plano que chocan al proyectarlo en [base] (§9.2):
    /// con lo construido, con las pendientes de otros andamios o con las
    /// reglas de poner una pieza. Índice en [ps] y por qué.
    /// </summary>
    public DartList<(long Index, string Why)> PlanClashes(long @base, DartList<(double H, string Type, double X, double Yaw, double Z)> ps)
    {
        var b = Bases[@base];
        if (b is null)
        {
            return DartList<(long Index, string Why)>.Of(new (long Index, string Why)[]
            {
                (Index: 0L, Why: "No hay base aquí"),
            });
        }
        if (CountOf(@base) + ps.Length > BaseRules.MaxPieces)
        {
            return DartList<(long Index, string Why)>.Of(new (long Index, string Why)[]
            {
                (Index: 0L, Why: "La base está llena"),
            });
        }
        var built = D.Build(new DartMap<string, PieceRecord>(), l23_ =>
        {
            foreach (var p in PiecesOf(@base))
            {
                if (p.Slot is not null)
                {
                    l23_[p.Slot] = p;
                }
            }
        });
        var others = D.Build(new DartSet<string>(), l24_ =>
        {
            foreach (var sc in Scaffolds.Values)
            {
                if (sc.Base == @base)
                {
                    foreach ((double H, string Type, double X, double Yaw, double Z) q in sc.Pending.Values)
                    {
                        if (BuildGrid.SlotOfPlaced(global::Worldloom.Features.Building.Domain.Pieces.Of(q.Type), q.X, q.Z, q.Yaw, q.H) is { } t25_) l24_.Add(t25_);
                    }
                }
            }
        });
        const double radius = 64.0;
        DartList<(long Index, string Why)> @out = new DartList<(long Index, string Why)>();
        for (long i = 0; i < ps.Length; i++)
        {
            (double H, string Type, double X, double Yaw, double Z) p = ps[i];
            var def = global::Worldloom.Features.Building.Domain.Pieces.Of(p.Type);
            if (def is null)
            {
                @out.Add((Index: i, Why: "Pieza desconocida"));
                continue;
            }
            var slot = BuildGrid.SlotOfPlaced(def, p.X, p.Z, p.Yaw, p.H);
            string why = default;
            if (slot is null)
            {
                why = PlacementProblem(@base, p.Type, p.X, p.Z, p.Yaw, h: p.H);
            }
            else if (built[slot] is var s26_ && s26_ is { } t27_ && t27_ is var hit)
            {
                why = $"Choca con {DartString.ToLowerCase(hit.Def.Name)}";
            }
            else if (built[_crossSlot(def, slot)] is var s28_ && s28_ is { } t29_ && t29_ is var hit2 && (_solidCell(hit2.Def) is not null))
            {
                why = $"Choca con {DartString.ToLowerCase(hit2.Def.Name)}";
            }
            else if (others.Contains(slot))
            {
                why = "Choca con otro andamio";
            }
            else if (System.Math.Sqrt(p.X * p.X + p.Z * p.Z) > radius)
            {
                why = $"No entra en {b.Name}";
            }
            else
            {
                why = (PlaceGuard is { } t30_ ? t30_(@base, def, p.X, p.Z) : default(string));
            }
            if (why is not null)
            {
                @out.Add((Index: i, Why: why));
            }
        }
        return @out;
    }

    /// <summary>
    /// Por qué no se puede fundar una base nueva en [at] (§4), o null.
    /// Sin zonas (`construccion_v3.md` §6): solo el tope de memoria.
    /// </summary>
    public string FoundProblem(Vector3 at)
    {
        if (Bases.Length >= BaseRules.MaxBases)
        {
            return $"Ya hay {BaseRules.MaxBases} obras en este mundo";
        }
        return null;
    }

    public static double _footprint(PieceDef d)
    {
        return ((d.Snap == Snap.Free) || (d.Snap == Snap.Vertex)) ? d.Radius : 0.0;
    }

    /// <summary>
    /// El tope de la lista de deshacer que todavía vale y cuántas entradas
    /// (las que ya no valen, más esa) salen al deshacerla.
    /// </summary>
    public (UndoEntry Entry, long Pop)? UndoTarget()
    {
        for (long i = Undo.Length - 1; i >= 0; i--)
        {
            var e = Undo[i];
            if (_undoValid(e))
            {
                return (Entry: e, Pop: Undo.Length - i);
            }
        }
        return null;
    }

    public bool _undoValid(UndoEntry e)
    {
        var p = e.Piece;
        if (e.Placed)
        {
            var live = Pieces[p.Id];
            if (live is null)
            {
                return false;
            }
            if ((DismantleGuard is { } t31_ ? t31_(live) : default(string)) is not null)
            {
                return false;
            }
            return (Chests[p.Id] is { } t32_ ? ((bool?)t32_.IsEmpty) : default(bool?)) ?? true;
        }
        if (!Bases.ContainsKey(p.Base))
        {
            return false;
        }
        return PlacementProblem(p.Base, p.Type, p.X, p.Z, p.Yaw, h: p.H, free: p.Free) is null;
    }

    /// <summary>
    /// Cómo pagar [cost]: primero del inventario, lo que falte de los
    /// [chests] (en orden). null si no alcanza.
    /// </summary>
    public static (DartMap<long, DartMap<string, long>> Chests, DartMap<string, long> Inv)? PlanPayment(DartMap<string, long> cost, Inventory inv, IEnumerable<(long, Inventory)> chests)
    {
        var fromInv = new DartMap<string, long>();
        var fromChests = new DartMap<long, DartMap<string, long>>();
        foreach (var e in cost.Entries)
        {
            long left = D.L(e.Value);
            long mine = System.Math.Min(left, inv.Count(((string)(object)e.Key)));
            if (mine > 0)
            {
                fromInv[((string)(object)e.Key)] = mine;
            }
            left -= mine;
            foreach (var it33_ in chests)
            {
                long id = it33_.Item1;
                var c = it33_.Item2;
                if (left <= 0)
                {
                    break;
                }
                long take = System.Math.Min(left, c.Count(((string)(object)e.Key)));
                if (take <= 0)
                {
                    continue;
                }
                (fromChests[id] ??= new DartMap<string, long>())[((string)(object)e.Key)] = take;
                left -= take;
            }
            if (left > 0)
            {
                return null;
            }
        }
        return (Chests: fromChests, Inv: fromInv);
    }

    /// <summary>Cuánto hay de [item] en el inventario y los cofres de [base].</summary>
    public long Available(string item, Inventory inv, long? @base)
    {
        long n = inv.Count(item);
        if (@base is not null)
        {
            foreach (var it34_ in ChestsOf(@base.Value))
            {
                var c = it34_.Item2;
                n += c.Count(item);
            }
        }
        return n;
    }

    /// <summary>
    /// Lo que falta de [cost] con el inventario y los cofres de [base]
    /// (§9.2): ítem → cuántos. Vacío si alcanza.
    /// </summary>
    public DartMap<string, long> Missing(DartMap<string, long> cost, Inventory inv, long? @base)
    {
        var @out = new DartMap<string, long>();
        foreach (var e in cost.Entries)
        {
            long have = Available(((string)(object)e.Key), inv, @base);
            if (have < D.L(e.Value))
            {
                @out[((string)(object)e.Key)] = D.L(e.Value) - have;
            }
        }
        return @out;
    }

    /// <summary>Aplica un cambio del anfitrión. Devuelve lo que gana o gasta [me].</summary>
    public BuildEffect Apply(DartMap<string, object> c, string me = null)
    {
        long? s = ((D.NumOrNull(c["s"])) is { } t35_ ? D.ToInt(t35_) : default(long?));
        if (s is not null)
        {
            Seq = System.Math.Max(Seq, s.Value);
        }
        var fx = new BuildEffect();
        bool mine = (D.Eq(c["j"], me)) && (me is not null);
        void gain(object m)
        {
            if ((!mine) || (!(D.IsMap(m))))
            {
                return;
            }
            foreach (var e in D.AsMap<object, object>(m).Entries)
            {
                long n = BuildStateLib._int(e.Value);
                if (n > 0)
                {
                    fx.Gained[(string)e.Key] = (fx.Gained.Get(D.As<string>(e.Key)) ?? 0) + n;
                }
            }
        }
        void spend(object m)
        {
            if ((!mine) || (!(D.IsMap(m))))
            {
                return;
            }
            foreach (var e in D.AsMap<object, object>(m).Entries)
            {
                long n = BuildStateLib._int(e.Value);
                if (n > 0)
                {
                    fx.Spent[(string)e.Key] = (fx.Spent.Get(D.As<string>(e.Key)) ?? 0) + n;
                }
            }
        }
        double now = BuildStateLib._d(c["t"]);
        switch (c["k"])
        {
            case "fundada":
                long id = BuildStateLib._int(c["b"]);
                Bases[id] = new BuildBase(id, BuildStateLib._v(c["c"]), BuildStateLib._v(c["u"]), ((string)c["nombre"]) ?? Names[D.Mod(id, Names.Length)], campfire: ((D.NumOrNull(c["f"])) is { } t36_ ? D.ToInt(t36_) : default(long?)), carrier: (string)c["lomo"], east: (c["e"] is null) ? (Vector3)(null) : (Vector3)(BuildStateLib._v(c["e"])));
                _basesRev = ChangeStamp.Next();
                _bump(id);
                gain(c["o"]);
                break;
            case "construida":
                var p = new PieceRecord(id: BuildStateLib._int(c["i"]), @base: BuildStateLib._int(c["b"]), type: (string)c["o"], x: BuildStateLib._d(c["x"]), z: BuildStateLib._d(c["z"]), h: BuildStateLib._d(c["h"]), yaw: BuildStateLib._d(c["g"]), author: ((string)c["j"]) ?? "", born: now, free: D.Eq(c["l"], true), tilt: BuildStateLib._tilt(c["n"]), mask: PieceMasks.Valid((string)c["o"], BuildStateLib._int(c["m"] ?? 0L)) ? BuildStateLib._int(c["m"] ?? 0L) : 0L);
                Pieces[p.Id] = p;
                _bump(p.Id);
                if (p.Def.Use == PieceUse.Chest)
                {
                    Chests[p.Id] = new Inventory(size: ChestSlots);
                }
                if (p.Def.Use == PieceUse.Pot)
                {
                    Pots[p.Id] = new PotState();
                }
                _takeFromChests(c["cofres"]);
                spend(c["inv"]);
                // Lo que sube solo en una obra grande no lo deshace nadie.
                if (!D.Eq(c["j"], WorksAuthor))
                {
                    _log(c, () => new UndoEntry(BuildStateLib._int(c["e"]), true, p));
                }
                // Una pendiente de un andamio que se construyó sale de él.
                var a = c["a"];
                if ((D.IsList(a)) && (D.AsList<object>(a).Length == 2))
                {
                    var sc2 = Scaffolds[BuildStateLib._int(D.AsList<object>(a)[0])];
                    if (sc2 is { } t37_) t37_.Pending.RemoveOrNull(BuildStateLib._int(D.AsList<object>(a)[1]));
                    if ((sc2 is not null) && sc2.Pending.IsEmpty)
                    {
                        Scaffolds.Remove(sc2.Id);
                    }
                }
                break;
            case "proyectado":
                long id2 = BuildStateLib._int(c["i"]);
                var pending = ScaffoldOfBlueprints.Parse(c["p"]);
                if (Bases.ContainsKey(BuildStateLib._int(c["b"])) && pending.IsNotEmpty)
                {
                    Scaffolds[id2] = new ScaffoldOfBlueprints(id2, BuildStateLib._int(c["b"]), ((string)c["nombre"]) ?? "Plano", pending, masks: ScaffoldOfBlueprints.ParseMasks(c["p"]));
                }
                _bump(id2);
                break;
            case "andamio":
                Scaffolds.Remove(BuildStateLib._int(c["i"]));
                break;
            case "pendiente_quitada":
                // Una sola pendiente fuera (clic derecho, §9.2).
                var sc = Scaffolds[BuildStateLib._int(c["i"])];
                if (sc is { } t38_) t38_.Pending.RemoveOrNull(BuildStateLib._int(c["x"]));
                if ((sc is not null) && sc.Pending.IsEmpty)
                {
                    Scaffolds.Remove(sc.Id);
                }
                break;
            case "desarmada":
                var p2 = Pieces.Remove(BuildStateLib._int(c["i"]));
                Chests.Remove(BuildStateLib._int(c["i"]));
                ChestMeta.Remove(BuildStateLib._int(c["i"]));
                Pots.Remove(BuildStateLib._int(c["i"]));
                OpenDoors.Remove(BuildStateLib._int(c["i"]));
                gain(c["o"]);
                if (p2 is not null)
                {
                    _log(c, () => new UndoEntry(BuildStateLib._int(c["e"]), false, p2));
                }
                break;
            case "borrada":
                long id3 = BuildStateLib._int(c["b"]);
                Bases.Remove(id3);
                _basesRev = ChangeStamp.Next();
                Scaffolds.RemoveWhere((long _1, ScaffoldOfBlueprints sc2) => sc2.Base == id3);
                var gone = D.Build(new DartList<long>(), l39_ =>
                {
                    foreach (var p4 in PiecesOf(id3))
                    {
                        l39_.Add(p4.Id);
                    }
                });
                foreach (long g in gone)
                {
                    Pieces.Remove(g);
                    Chests.Remove(g);
                    ChestMeta.Remove(g);
                    Pots.Remove(g);
                    OpenDoors.Remove(g);
                }
                break;
            case "cofre":
                var chest2 = Chests[BuildStateLib._int(c["c"])];
                var item = ((string)c["o"]) ?? "";
                long n2 = BuildStateLib._int(c["n"]);
                if ((chest2 is not null) && n2 > 0)
                {
                    chest2.Add(item, n2);
                    spend(new DartMap<string, long> { { item, n2 } });
                }
                else if ((chest2 is not null) && n2 < 0)
                {
                    chest2.Remove(item, -n2);
                    gain(new DartMap<string, long> { { item, -n2 } });
                }
                break;
            case "cofre_nivel":
                long id5 = BuildStateLib._int(c["c"]);
                var chest3 = Chests[id5];
                long n = BuildStateLib._int(c["n"]);
                if ((chest3 is not null) && n > MetaOf(id5).Level)
                {
                    Chests[id5] = ChestRules.Resize(chest3, ChestRules.SlotsAt(n));
                    MetaOf(id5).Level = n;
                    _takeFromChests(c["cofres"]);
                    spend(c["inv"]);
                }
                break;
            case "cofre_tipo":
                if (Chests.ContainsKey(BuildStateLib._int(c["c"])))
                {
                    MetaOf(BuildStateLib._int(c["c"])).Tag = StorageCategory.ByName((string)c["tipo"]);
                }
                break;
            case "cofre_orden":
                var chest4 = Chests[BuildStateLib._int(c["c"])];
                if (chest4 is not null)
                {
                    StorageQuery.Sort(chest4, StorageSort.ByName((string)c["o"]));
                }
                break;
            case "deposito":
                var moves = c["d"];
                if (D.IsMap(moves))
                {
                    foreach (var e in D.AsMap<object, object>(moves).Entries)
                    {
                        long id7 = DartInt.TryParse($"{D.S(e.Key)}") ?? (-1);
                        var chest5 = Chests[id7];
                        var items2 = e.Value;
                        if ((chest5 is null) || (!(D.IsMap(items2))))
                        {
                            continue;
                        }
                        foreach (var i in D.AsMap<object, object>(items2).Entries)
                        {
                            chest5.Add((string)i.Key, BuildStateLib._int(i.Value));
                            spend(new DartMap<object, long> { { i.Key, BuildStateLib._int(i.Value) } });
                        }
                        // Cada cofre tocado se ordena solo (§5).
                        StorageQuery.Sort(chest5, StorageSort.Type);
                    }
                }
                break;
            case "plantada":
                var pot = Pots[BuildStateLib._int(c["m"])];
                var plant = Plants.Of(((string)c["p"]) ?? "");
                if ((pot is not null) && (plant is not null))
                {
                    pot.PlantNow(plant.Id, now);
                    spend(new DartMap<string, long> { { plant.Seed, 1L } });
                }
                break;
            case "regada":
                foreach (var m in (D.AsList<object>(c["m"])) ?? new DartList<object>())
                {
                    if (Pots[BuildStateLib._int(m)] is { } t40_) t40_.Water(now);
                }
                break;
            case "cosechada":
                if (Pots[BuildStateLib._int(c["m"])] is { } t41_) t41_.Clear();
                gain(c["o"]);
                break;
            case "huecos":
                // Paredes editables (`construccion_v3.md` §5).
                long id6 = BuildStateLib._int(c["p"]);
                var p3 = Pieces[id6];
                if ((p3 is not null) && WallHoles.CanHole(p3.Type))
                {
                    Pieces[id6] = p3.WithMask(BuildStateLib._int(c["m"]));
                    spend(c["inv"]);
                    _takeFromChests(c["cofres"]);
                }
                break;
            case "puerta":
                long id4 = BuildStateLib._int(c["p"]);
                if ((Pieces[id4] is { } t42_ ? t42_.Def.Use : default(PieceUse)) == PieceUse.Door)
                {
                    if (D.Eq(c["a"], true))
                    {
                        OpenDoors.Add(id4);
                    }
                    else
                    {
                        OpenDoors.Remove(id4);
                    }
                }
                break;
            case "ayuda":
                var chest = Chests[BuildStateLib._int(c["c"])];
                var items = c["o"];
                if ((chest is not null) && (D.IsMap(items)))
                {
                    foreach (var e in D.AsMap<object, object>(items).Entries)
                    {
                        chest.Add((string)e.Key, BuildStateLib._int(e.Value));
                    }
                }
                foreach (var m in (D.AsList<object>(c["m"])) ?? new DartList<object>())
                {
                    if (Pots[BuildStateLib._int(m)] is { } t43_) t43_.Water(now);
                }
                break;
        }
        Revision++;
        return fx;
    }

    public void _takeFromChests(object m)
    {
        if (!(D.IsMap(m)))
        {
            return;
        }
        foreach (var e in D.AsMap<object, object>(m).Entries)
        {
            var chest = Chests[DartInt.TryParse($"{D.S(e.Key)}") ?? (-1)];
            var items = e.Value;
            if ((chest is null) || (!(D.IsMap(items))))
            {
                continue;
            }
            foreach (var i in D.AsMap<object, object>(items).Entries)
            {
                chest.Remove((string)i.Key, BuildStateLib._int(i.Value));
            }
        }
    }

    /// <summary>
    /// Anota en la lista de deshacer; si el cambio es un deshacer (`u`),
    /// saca las entradas que dice `pop`.
    /// </summary>
    public void _log(DartMap<string, object> c, System.Func<UndoEntry> entry)
    {
        if (D.Eq(c["u"], true))
        {
            long n = System.Math.Min(BuildStateLib._int(c["pop"]), Undo.Length);
            Undo.RemoveRange(Undo.Length - n, Undo.Length);
            return;
        }
        Undo.Add(entry());
        _bump(BuildStateLib._int(c["e"]));
        while (Undo.Length > UndoKeep)
        {
            Undo.RemoveAt(0L);
        }
    }

    public void _bump(long id)
    {
        if (id >= NextId)
        {
            NextId = id + 1;
        }
    }

    /// <summary>
    /// Un guardado viejo (sin `v` o con `v` &lt; 2) con x, z y h de piezas,
    /// pendientes de andamio y deshacer × [BaseRules.scale] (en el marco de
    /// su base: crece alrededor del centro). Uno nuevo vuelve igual: no se
    /// aplica dos veces.
    /// </summary>
    public static DartMap<string, object> Migrate(DartMap<string, object> m)
    {
        if (BuildStateLib._int(m["v"]) >= _scaledVersion)
        {
            return m;
        }
        const double k = 1.75;
        object piece(object p)
        {
            if (!(D.IsMap(p)))
            {
                return p;
            }
            return D.Build(new DartMap<object, object>(), l44_ =>
            {
                l44_.AddAll(D.AsMap<object, object>(p));
                l44_["x"] = BuildStateLib._d(D.AsMap<object, object>(p)["x"]) * k;
                l44_["z"] = BuildStateLib._d(D.AsMap<object, object>(p)["z"]) * k;
                l44_["h"] = BuildStateLib._d(D.AsMap<object, object>(p)["h"]) * k;
            });
        }
        object row(object r)
        {
            if ((!(D.IsList(r))) || D.AsList<object>(r).Length < 5)
            {
                return r;
            }
            return D.Build(new DartList<object>(), l45_ =>
            {
                l45_.Add(D.AsList<object>(r)[0]);
                l45_.Add(BuildStateLib._d(D.AsList<object>(r)[1]) * k);
                l45_.Add(BuildStateLib._d(D.AsList<object>(r)[2]) * k);
                l45_.Add(BuildStateLib._d(D.AsList<object>(r)[3]) * k);
                l45_.AddAll(D.AsList<object>(r).Skip(4L));
            });
        }
        return D.Build(new DartMap<string, object>(), l46_ =>
        {
            l46_.AddAll(m);
            l46_["v"] = FormatVersion;
            l46_["piezas"] = D.Build(new DartList<object>(), l47_ =>
            {
                foreach (var p in (D.AsList<object>(m["piezas"])) ?? new DartList<object>())
                {
                    l47_.Add(piece(p));
                }
            });
            l46_["deshacer"] = D.Build(new DartList<object>(), l48_ =>
            {
                foreach (var u in (D.AsList<object>(m["deshacer"])) ?? new DartList<object>())
                {
                    l48_.Add((D.IsMap(u)) ? (object)(D.Build(new DartMap<object, object>(), l49_ =>
                    {
                        l49_.AddAll(D.AsMap<object, object>(u));
                        l49_["p"] = piece(D.AsMap<object, object>(u)["p"]);
                    })) : (object)(u));
                }
            });
            l46_["andamios"] = D.Build(new DartList<object>(), l50_ =>
            {
                foreach (var a in (D.AsList<object>(m["andamios"])) ?? new DartList<object>())
                {
                    if ((D.IsMap(a)) && (D.IsMap(D.AsMap<object, object>(a)["p"])))
                    {
                        l50_.Add(D.Build(new DartMap<object, object>(), l51_ =>
                        {
                            l51_.AddAll(D.AsMap<object, object>(a));
                            l51_["p"] = D.Build(new DartMap<object, object>(), l52_ =>
                            {
                                foreach (var e in (D.AsMap<object, object>(D.AsMap<object, object>(a)["p"])).Entries)
                                {
                                    l52_[e.Key] = row(e.Value);
                                }
                            });
                        }));
                    }
                    else
                    {
                        l50_.Add(a);
                    }
                }
            });
        });
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "v", FormatVersion },
            { "seq", Seq },
            { "next", NextId },
            { "bases", D.Build(new DartList<DartMap<string, object>>(), l53_ =>
            {
                foreach (var b in Bases.Values)
                {
                    l53_.Add(D.Build(new DartMap<string, object>(), l54_ =>
                    {
                        l54_["b"] = b.Id;
                        l54_["c"] = BuildStateLib._j(b.Center);
                        l54_["u"] = BuildStateLib._j(b.Up);
                        l54_["f"] = b.Campfire;
                        l54_["nombre"] = b.Name;
                        if (b.Carrier is not null)
                        {
                            l54_["lomo"] = b.Carrier;
                        }
                        if (b.Carrier is not null)
                        {
                            l54_["e"] = BuildStateLib._j(b.Frame.East);
                        }
                    }));
                }
            }) },
            { "piezas", D.Build(new DartList<DartMap<string, object>>(), l55_ =>
            {
                foreach (var p in Pieces.Values)
                {
                    l55_.Add(p.ToJson());
                }
            }) },
            { "cofres", D.Build(new DartMap<string, DartList<object>>(), l56_ =>
            {
                foreach (var e in Chests.Entries)
                {
                    l56_[$"{D.L(e.Key)}"] = ((Inventory)(object)e.Value).ToJson();
                }
            }) },
            { "cofres_meta", D.Build(new DartMap<string, DartMap<string, object>>(), l57_ =>
            {
                foreach (var e in ChestMeta.Entries)
                {
                    if (Chests.ContainsKey(D.L(e.Key)))
                    {
                        l57_[$"{D.L(e.Key)}"] = ((global::Worldloom.Features.Storage.Domain.ChestMeta)(object)e.Value).ToJson();
                    }
                }
            }) },
            { "macetas", D.Build(new DartMap<string, DartMap<string, object>>(), l58_ =>
            {
                foreach (var e in Pots.Entries)
                {
                    l58_[$"{D.L(e.Key)}"] = ((PotState)(object)e.Value).ToJson();
                }
            }) },
            { "puertas", D.Build(new DartList<long>(), l59_ =>
            {
                foreach (long id in OpenDoors)
                {
                    if (Pieces.ContainsKey(id))
                    {
                        l59_.Add(id);
                    }
                }
            }) },
            { "deshacer", D.Build(new DartList<DartMap<string, object>>(), l60_ =>
            {
                foreach (var u in Undo)
                {
                    l60_.Add(u.ToJson());
                }
            }) },
            { "andamios", D.Build(new DartList<DartMap<string, object>>(), l61_ =>
            {
                foreach (var sc in Scaffolds.Values)
                {
                    l61_.Add(sc.ToJson());
                }
            }) },
        };
    }

    public void LoadJson(DartMap<string, object> json)
    {
        bool blocksBack = BuildStateLib._int(json["v"]) < 3;
        var m = Migrate(json);
        Bases.Clear();
        _basesRev = ChangeStamp.Next();
        Pieces.Clear();
        Chests.Clear();
        ChestMeta.Clear();
        Pots.Clear();
        OpenDoors.Clear();
        Undo.Clear();
        Scaffolds.Clear();
        Seq = BuildStateLib._int(m["seq"]);
        NextId = System.Math.Max(1L, BuildStateLib._int(m["next"]));
        foreach (var b in (D.AsList<object>(m["bases"])) ?? new DartList<object>())
        {
            if (!(D.IsMap(b)))
            {
                continue;
            }
            long id = BuildStateLib._int(D.AsMap<object, object>(b)["b"]);
            Bases[id] = new BuildBase(id, BuildStateLib._v(D.AsMap<object, object>(b)["c"]), BuildStateLib._v(D.AsMap<object, object>(b)["u"]), ((string)D.AsMap<object, object>(b)["nombre"]) ?? Names[D.Mod(id, Names.Length)], campfire: ((D.NumOrNull(D.AsMap<object, object>(b)["f"])) is { } t62_ ? D.ToInt(t62_) : default(long?)), carrier: (string)D.AsMap<object, object>(b)["lomo"], east: (D.AsMap<object, object>(b)["e"] is null) ? (Vector3)(null) : (Vector3)(BuildStateLib._v(D.AsMap<object, object>(b)["e"])));
            _bump(id);
        }
        foreach (var p in (D.AsList<object>(m["piezas"])) ?? new DartList<object>())
        {
            var r = PieceRecord.FromJson(p);
            if ((r is null) || (!Bases.ContainsKey(r.Base)))
            {
                continue;
            }
            Pieces[r.Id] = r;
            _bump(r.Id);
            if (r.Def.Use == PieceUse.Chest)
            {
                Chests[r.Id] = new Inventory(size: ChestSlots);
            }
            if (r.Def.Use == PieceUse.Pot)
            {
                Pots[r.Id] = new PotState();
            }
        }
        // El nivel antes que lo de adentro: un cofre de nivel 2 tiene 36
        // casillas (`inventario.md` §8).
        foreach (var e in ((D.AsMap<object, object>(m["cofres_meta"])) ?? new DartMap<object, object>()).Entries)
        {
            long id = DartInt.TryParse($"{D.S(e.Key)}") ?? (-1);
            var chest = Chests[id];
            if (chest is null)
            {
                continue;
            }
            var meta = ChestMeta[id] = global::Worldloom.Features.Storage.Domain.ChestMeta.FromJson(e.Value);
            Chests[id] = new Inventory(size: ChestRules.SlotsAt(meta.Level));
        }
        foreach (var e in ((D.AsMap<object, object>(m["cofres"])) ?? new DartMap<object, object>()).Entries)
        {
            if (Chests[DartInt.TryParse($"{D.S(e.Key)}") ?? (-1)] is { } t63_) t63_.LoadJson(e.Value);
        }
        foreach (var e in ((D.AsMap<object, object>(m["macetas"])) ?? new DartMap<object, object>()).Entries)
        {
            long id = DartInt.TryParse($"{D.S(e.Key)}") ?? (-1);
            if (Pots.ContainsKey(id))
            {
                Pots[id] = PotState.FromJson(e.Value);
            }
        }
        foreach (var d in (D.AsList<object>(m["puertas"])) ?? new DartList<object>())
        {
            long id = BuildStateLib._int(d);
            if ((Pieces[id] is { } t64_ ? t64_.Def.Use : default(PieceUse)) == PieceUse.Door)
            {
                OpenDoors.Add(id);
            }
        }
        foreach (var a in (D.AsList<object>(m["andamios"])) ?? new DartList<object>())
        {
            var sc = ScaffoldOfBlueprints.FromJson(a);
            if ((sc is null) || (!Bases.ContainsKey(sc.Base)))
            {
                continue;
            }
            Scaffolds[sc.Id] = sc;
            _bump(sc.Id);
        }
        foreach (var u in (D.AsList<object>(m["deshacer"])) ?? new DartList<object>())
        {
            var e = UndoEntry.FromJson(u);
            if (e is not null)
            {
                Undo.Add(e);
                _bump(e.Id);
            }
        }
        if (blocksBack)
        {
            _returnBlocks();
        }
        Revision++;
    }

    /// <summary>
    /// Un mundo de antes de v3 (`construccion_v3.md` §9): los bloques
    /// (`bloque_*`, `medio_*`) se quitan y lo que costaron va a un **cofre
    /// de devolución** en el centro de su obra (más cofres al lado si no
    /// entra). Donde una columna de bloques sostenía una pieza que no es
    /// bloque (un piso sobre su cimiento), queda un cimiento de piedra en el
    /// lugar del de más arriba, que baja hasta el terreno. Lo que queda en
    /// deshacer se olvida (podía nombrar bloques) y los andamios pierden sus
    /// bloques pendientes.
    /// </summary>
    public void _returnBlocks()
    {
        bool block(string t)
        {
            return (global::Worldloom.Features.Building.Domain.Pieces.Of(t) is { } t65_ ? t65_.Category : default(PieceCategory)) == PieceCategory.Blocks;
        }
        var byBase = new DartMap<long, DartList<PieceRecord>>();
        foreach (var p in Pieces.Values)
        {
            if (block(p.Type))
            {
                byBase.PutIfAbsent(p.Base, () => new DartList<PieceRecord>()).Add(p);
            }
        }
        foreach (var sc in Scaffolds.Values)
        {
            sc.Pending.RemoveWhere((long _1, (double H, string Type, double X, double Yaw, double Z) p) => block(p.Type));
        }
        if (byBase.IsEmpty)
        {
            return;
        }
        Undo.Clear();
        foreach (var it66_ in byBase.Entries)
        {
            long @base = it66_.Key;
            var blocks = it66_.Value;
            var all = PiecesOf(@base).ToList();
            var plan = D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l67_ =>
            {
                foreach (var p in all)
                {
                    l67_.Add((H: p.H, Type: p.Type, X: p.X, Yaw: p.Yaw, Z: p.Z));
                }
            });
            var under = Blueprint.FootingsOf(plan);
            // La de más arriba de cada columna que era cimiento.
            var tops = new DartMap<string, PieceRecord>();
            foreach (var it68_ in all.Indexed)
            {
                long i = it68_.Item1;
                var p = it68_.Item2;
                if ((!under.Contains(i)) || (!block(p.Type)))
                {
                    continue;
                }
                var k = $"{D.Round((p.X * 100L))}:{D.Round((p.Z * 100L))}";
                if (((tops[k] is { } t69_ ? ((double?)t69_.H) : default(double?)) ?? (-DartDouble.Infinity)) < p.H)
                {
                    tops[k] = p;
                }
            }
            var back = new DartMap<string, long>();
            foreach (var b in blocks)
            {
                Pieces.Remove(b.Id);
                foreach (var e in b.Def.Cost.Entries)
                {
                    back[((string)(object)e.Key)] = (back.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
                }
            }
            foreach (var t in tops.Values)
            {
                long id = NextId++;
                Pieces[id] = new PieceRecord(id: id, @base: @base, type: global::Worldloom.Features.Building.Domain.Pieces.CimientoPiedra, x: t.X, z: t.Z, h: t.H, yaw: 0.0, author: t.Author, born: t.Born);
            }
            // Los cofres de devolución, en el centro de la obra.
            long n = 0;
            Inventory chest = default;
            foreach (var e in D.Also(back.Entries.ToList(), o70_ =>
            {
                o70_.Sort((DartMapEntry<string, long> a, DartMapEntry<string, long> b) => string.CompareOrdinal(((string)(object)a.Key), ((string)(object)b.Key)));
            }))
            {
                long left = D.L(e.Value);
                while (left > 0)
                {
                    if (chest is null)
                    {
                        long id = NextId++;
                        Pieces[id] = new PieceRecord(id: id, @base: @base, type: global::Worldloom.Features.Building.Domain.Pieces.Cofre, x: 0.3 * n, z: 0.0, h: 0.0, yaw: 0.0, author: "", born: 0.0, free: true);
                        chest = Chests[id] = new Inventory(size: ChestSlots);
                        n++;
                    }
                    long rest = chest.Add(((string)(object)e.Key), left);
                    if (rest == left)
                    {
                        // Lleno: otro al lado (si ni uno vacío lo toma, no es cosa).
                        if (chest.Slots.Every((ItemStack s) => s is null))
                        {
                            break;
                        }
                        chest = null;
                    }
                    left = rest;
                }
            }
        }
    }
}
public static partial class BuildStateLib
{

    public static (double, double)? _tilt(object v)
    {
        return ((D.IsList(v)) && (D.AsList<object>(v).Length == 2)) ? ((double, double)?)((BuildStateLib._d(D.AsList<object>(v)[0]), BuildStateLib._d(D.AsList<object>(v)[1]))) : ((double, double)?)(null);
    }

    // ── Ayudas de JSON ───────────────────────────────────────────────────
    public static long _int(object v)
    {
        return ((D.NumOrNull(v)) is { } t71_ ? D.ToInt(t71_) : default(long?)) ?? 0;
    }

    public static double _d(object v)
    {
        return ((D.NumOrNull(v)) is { } t72_ ? t72_ : default(double?)) ?? 0.0;
    }

    public static Vector3 _v(object v)
    {
        if ((D.IsList(v)) && (D.AsList<object>(v).Length == 3))
        {
            return Vector3.Create(BuildStateLib._d(D.AsList<object>(v)[0]), BuildStateLib._d(D.AsList<object>(v)[1]), BuildStateLib._d(D.AsList<object>(v)[2]));
        }
        return Vector3.Create(0.0, 1.0, 0.0);
    }

    public static DartList<double> _j(Vector3 v)
    {
        return DartList<double>.Of(new double[] { v.X, v.Y, v.Z });
    }

    /// <summary>Para armar pedidos fuera de este archivo.</summary>
    public static DartList<double> BuildVecJson(Vector3 v)
    {
        return BuildStateLib._j(v);
    }

    public static Vector3 BuildVecFromJson(object v)
    {
        return BuildStateLib._v(v);
    }
}
