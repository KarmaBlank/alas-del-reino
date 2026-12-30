// Traducido de features/resources/domain/world_changes.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>
/// Un árbol derribado: lo que queda (tocón) y lo que hace falta para el
/// rebrote (§5.6).
/// </summary>
public partial class Felled
{
    public readonly double Time;
    public readonly Vector3 Base;
    public readonly Vector3 Up;
    public readonly double Height;
    public readonly double Radius;
    /// <summary>
    /// Altura del corte (y del tocón) sobre la base: donde pegó el hacha
    /// (§5.13).
    /// </summary>
    public readonly double CutHeight;
    public readonly bool Pine;
    public bool StumpBroken;
    /// <summary>
    /// Se quemó (`fuego.md` §7.1): queda el fuste chamuscado y rebrota
    /// igual que uno talado.
    /// </summary>
    public readonly bool Burned;
    public readonly HitState StumpHits;

    public Felled(double time, Vector3 @base, Vector3 up, double height, double radius, bool pine, bool stumpBroken = false, bool burned = false, HitState stumpHits = null, double? cutHeight = default)
    {
        this.Time = time;
        this.Base = @base;
        this.Up = up;
        this.Height = height;
        this.Radius = radius;
        this.Pine = pine;
        this.StumpBroken = stumpBroken;
        this.Burned = burned;
        this.StumpHits = stumpHits ?? new HitState();
        this.CutHeight = cutHeight ?? ResourceNode.CutHeight(height);
    }
}

/// <summary>
/// Un tronco caído (entero o corto). Su pose la mueve la física de cada
/// PC; el anfitrión manda la final al dormirse (§10.2).
/// </summary>
public partial class LogRecord
{
    public readonly long Id;
    public readonly long Tree;
    public Vector3 Center;
    public Vector3 Axis;
    public readonly double Length;
    /// <summary>El radio medio: con él choca, rueda y se golpea.</summary>
    public readonly double Radius;
    /// <summary>El radio en el corte y en la punta (`recursos.md` §5.11.7).</summary>
    public readonly double Foot;
    public readonly double Top;
    /// <summary>La especie, para su corteza; −1 en los troncos de antes.</summary>
    public readonly long Species;
    /// <summary>Corto: se deshace en madera; si no, se parte en troncos cortos.</summary>
    public readonly bool Short;
    public bool Settled;
    /// <summary>Hacia dónde cae (solo el tronco entero recién derribado, de pie).</summary>
    public readonly Vector3 Fall;
    /// <summary>
    /// Las mordidas con que cayó, con la del último golpe (para partir la
    /// malla del árbol). No se guardan: solo sirven mientras cae.
    /// </summary>
    public readonly DartList<(double Angle, double Depth, double Height)> Bites;
    public readonly HitState Hits;
    /// <summary>
    /// La última vez que alguien lo tocó (nació, un hachazo, un empujón):
    /// a [WorldChanges.expireAfter] de esa hora se funde y se borra
    /// (`rendimiento.md` §9.6).
    /// </summary>
    public double Touched;

    public LogRecord(long id, long tree, Vector3 center, Vector3 axis, double length, double radius, bool @short, bool settled = false, Vector3 fall = null, double touched = 0.0, DartList<(double Angle, double Depth, double Height)> bites = null, HitState hits = null, double? top = null, long species = -1)
    {
        bites ??= new DartList<(double Angle, double Depth, double Height)>();
        this.Id = id;
        this.Tree = tree;
        this.Center = center;
        this.Axis = axis;
        this.Length = length;
        this.Foot = radius;
        this.Top = top ?? radius;
        this.Radius = (Foot + Top) / 2L;
        this.Species = species;
        this.Short = @short;
        this.Settled = settled;
        this.Fall = fall;
        this.Touched = touched;
        this.Bites = bites;
        this.Hits = hits ?? new HitState();
    }
}

/// <summary>
/// Un objeto suelto en el suelo (§6). Sin tocarlo, a
/// [WorldChanges.expireAfter] se funde y se borra (`rendimiento.md` §9.6).
/// </summary>
public partial class DropRecord
{
    public readonly long Id;
    public readonly string Item;
    public long Count;
    public readonly Vector3 Position;
    /// <summary>Cuándo cayó (o se le juntó otro igual).</summary>
    public double Touched;

    public DropRecord(long id, string item, long count, Vector3 position, double touched = 0.0)
    {
        this.Id = id;
        this.Item = item;
        this.Count = count;
        this.Position = position;
        this.Touched = touched;
    }
}

/// <summary>Una fogata o un lecho colocado (§7.4).</summary>
public partial class PlacedRecord
{
    public readonly long Id;
    public readonly string Type;
    public readonly Vector3 Position;
    public readonly Vector3 Up;
    public readonly double Yaw;
    public readonly string Author;

    public PlacedRecord(long id, string type, Vector3 position, Vector3 up, double yaw, string author)
    {
        this.Id = id;
        this.Type = type;
        this.Position = position;
        this.Up = up;
        this.Yaw = yaw;
        this.Author = author;
    }
}

/// <summary>
/// Los cambios de los jugadores sobre la semilla (§10.2). Todas las PCs
/// tienen una copia; **solo el anfitrión** decide qué cambios hay
/// ([WorldAuthority]) y los demás los aplican con [apply] en el orden en
/// que llegan.
/// </summary>
public partial class WorldChanges : NodeStateView
{
    /// <summary>Tope de objetos sueltos (§6): al pasarse, los viejos se juntan.</summary>
    public const long MaxDrops = 200;
    /// <summary>
    /// Troncos y sueltos sin tocar se funden y se borran a esta edad (s;
    /// `rendimiento.md` §9.6): el fundido dura [expireFade] y termina justo
    /// a [expireAfter], cuando el anfitrión manda el `vencido`.
    /// </summary>
    public const double ExpireAfter = 120.0;
    /// <summary>
    /// Troncos y sueltos sin tocar se funden y se borran a esta edad (s;
    /// `rendimiento.md` §9.6): el fundido dura [expireFade] y termina justo
    /// a [expireAfter], cuando el anfitrión manda el `vencido`.
    /// </summary>
    public const double ExpireFade = 1.5;
    /// <summary>Topes de fogatas y lechos por mundo (§7.4).</summary>
    public const long MaxCampfires = 40;
    /// <summary>Topes de fogatas y lechos por mundo (§7.4).</summary>
    public const long MaxBeds = 20;
    /// <summary>Trampas por mundo (fase 8, `pesca_y_cocina.md` §3.5).</summary>
    public const long MaxTraps = 30;
    public readonly DartMap<long, TreeHits> Hits = new DartMap<long, TreeHits>();
    public readonly DartMap<long, double> Taken = new DartMap<long, double>();
    /// <summary>
    /// Cuándo se sacudió cada arbusto (§5.7): sus bayas y sus ramas vuelven
    /// a [ChopTuning.smallRegrow] de esa hora. Se guarda con la clave
    /// `bayas` (la de antes) para no romper los mundos guardados.
    /// </summary>
    public readonly DartMap<long, double> Berries = new DartMap<long, double>();
    public readonly DartMap<long, global::Worldloom.Features.Resources.Domain.Felled> Felled = new DartMap<long, global::Worldloom.Features.Resources.Domain.Felled>();
    /// <summary>Golpes de pico de cada piedra a medio picar (§5.12): no se curan.</summary>
    public readonly DartMap<long, HitState> Chipped = new DartMap<long, HitState>();
    /// <summary>Piedras rotas (id → hora): no vuelven (§5.12).</summary>
    public readonly DartMap<long, double> Broken = new DartMap<long, double>();
    public readonly DartMap<long, LogRecord> Logs = new DartMap<long, LogRecord>();
    public readonly DartMap<long, DropRecord> Drops = new DartMap<long, DropRecord>();
    public readonly DartMap<long, PlacedRecord> Placed = new DartMap<long, PlacedRecord>();
    /// <summary>Árboles de semilla (§5.16), por id ([PlantedIds]).</summary>
    public readonly DartMap<long, PlantedTree> Planted = new DartMap<long, PlantedTree>();
    /// <summary>El próximo id para troncos, sueltos y piezas (lo usa el anfitrión).</summary>
    public long NextId = 1;
    /// <summary>Último número de orden aplicado.</summary>
    public long Seq = 0;
    public long Revision { get; set; } = 0;

    /// <summary>
    /// Cuánto se ve (1 entero … 0 borrado) lo tocado a [touched] a la hora
    /// [now]: la escala del fundido de salida.
    /// </summary>
    public static double FadeOf(double touched, double now)
    {
        double left = touched + ExpireAfter - now;
        if (left >= ExpireFade)
        {
            return 1.0;
        }
        double t = D.Clamp((double)(left / ExpireFade), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }

    /// <summary>Los troncos que ya vencieron a la hora [now].</summary>
    public DartList<long> ExpiredLogs(double now)
    {
        return D.Build(new DartList<long>(), l1_ =>
        {
            foreach (var l in Logs.Values)
            {
                if (now - l.Touched >= ExpireAfter)
                {
                    l1_.Add(l.Id);
                }
            }
        });
    }

    /// <summary>Los sueltos que ya vencieron a la hora [now].</summary>
    public DartList<long> ExpiredDrops(double now)
    {
        return D.Build(new DartList<long>(), l2_ =>
        {
            foreach (var d in Drops.Values)
            {
                if (now - d.Touched >= ExpireAfter)
                {
                    l2_.Add(d.Id);
                }
            }
        });
    }

    /// <summary>
    /// Quita de la memoria lo que ya volvió a su estado de semilla a la hora
    /// [now] (lo mismo que [toJson] no guarda): golpes curados, bayas y
    /// tomados que rebrotaron, árboles que volvieron a crecer. No cambia lo
    /// que se ve ni lo que se guarda, así que cada PC lo hace sola, sin
    /// cambio del anfitrión. Devuelve cuántos quitó.
    /// </summary>
    public long Prune(double now)
    {
        long before = Hits.Length + Taken.Length + Berries.Length + Felled.Length;
        Hits.RemoveWhere((long _1, TreeHits h) => h.Healed(now));
        Taken.RemoveWhere((long _1, double t) => now - t >= ChopTuning.SmallRegrow);
        Berries.RemoveWhere((long _1, double t) => now - t >= ChopTuning.SmallRegrow);
        Felled.RemoveWhere((long _1, global::Worldloom.Features.Resources.Domain.Felled f) => (!f.StumpBroken) && now - f.Time >= ChopTuning.GrownAt);
        long gone = before - (Hits.Length + Taken.Length + Berries.Length + Felled.Length);
        if (gone > 0)
        {
            Revision++;
        }
        return gone;
    }

    /// <summary>Tope de [type] por mundo (0: no se coloca por aquí).</summary>
    public static long CapOf(string type)
    {
        return ((long)(type switch
        {
            var c3_ when c3_ == Items.Fogata => MaxCampfires,
            var c4_ when c4_ == Items.Lecho => MaxBeds,
            var c5_ when c5_ == Items.Trampa => MaxTraps,
            _ => 0L,
        }));
    }

    // ── Cómo se ve cada nodo ───────────────────────────────────────────
    public NodePresence PresenceOf(long id, double worldTime)
    {
        if (Broken.ContainsKey(id))
        {
            return NodePresence.Gone;
        }
        var f = Felled[id];
        if (f is not null)
        {
            if (f.StumpBroken)
            {
                return NodePresence.Gone;
            }
            double age = worldTime - f.Time;
            if (age < ChopTuning.SproutAt)
            {
                return NodePresence.Stump;
            }
            if (age < ChopTuning.GrownAt)
            {
                double k = (age - ChopTuning.SproutAt) / (ChopTuning.GrownAt - ChopTuning.SproutAt);
                // Del brote (5 %) al árbol completo, suave al final.
                double s = k * k * (3L - 2L * k);
                return new NodePresence(NodeShow.Growing, 0.05 + 0.95 * s);
            }
            return NodePresence.Present;
        }
        double? t = Taken.Get(id);
        if (t is not null)
        {
            double age = worldTime - t.Value;
            if (age < ChopTuning.SmallRegrow)
            {
                return NodePresence.Gone;
            }
        }
        return NodePresence.Present;
    }

    /// <summary>Las bayas del arbusto [id] están puestas.</summary>
    public bool HasBerries(long id, double worldTime)
    {
        return CanShake(id, worldTime);
    }

    /// <summary>
    /// Cuánto se ve la fruta del arbusto [id] (§5.7.1): 1 puesta, 0 sin
    /// fruta. Al sacudirlo se va en [ChopTuning.berryFadeOut] y vuelve en
    /// [ChopTuning.berryFadeIn] cuando se recarga (al día). Sale solo de la
    /// hora de la sacudida, que viaja en el cambio `bayas` y se guarda: igual
    /// en todas las PCs. Con el reloj algo atrasado (el invitado) se ve
    /// entera hasta que le llega su hora.
    /// </summary>
    public double BerriesShown(long id, double worldTime)
    {
        double? t = Berries.Get(id);
        if (t is null)
        {
            return 1.0;
        }
        double age = worldTime - t.Value;
        if (age < ChopTuning.SmallRegrow)
        {
            return D.Clamp((double)(1L - (age / ChopTuning.BerryFadeOut)), 0.0, 1.0);
        }
        return D.Clamp((double)((age - ChopTuning.SmallRegrow) / ChopTuning.BerryFadeIn), 0.0, 1.0);
    }

    /// <summary>La fruta del arbusto [id] está a medio fundido (se va o vuelve).</summary>
    public bool BerriesFading(long id, double worldTime)
    {
        double k = BerriesShown(id, worldTime);
        return k > 0L && k < 1L;
    }

    /// <summary>
    /// El arbusto [id] ya se puede sacudir otra vez (pasó un día desde la
    /// última vez, o nunca se sacudió).
    /// </summary>
    public bool CanShake(long id, double worldTime)
    {
        double? t = Berries.Get(id);
        return (t is null) || worldTime - t.Value >= ChopTuning.SmallRegrow;
    }

    /// <summary>
    /// Se puede golpear el árbol [id] (está, o creció más de la mitad). Un
    /// plantado, solo de adulto (§5.16).
    /// </summary>
    public bool TreeStanding(long id, double worldTime)
    {
        var t = Planted[id];
        if ((t is not null) && (!t.IsAdult(worldTime)))
        {
            return false;
        }
        var p = PresenceOf(id, worldTime);
        return (p.Show == NodeShow.Present) || ((p.Show == NodeShow.Growing) && p.Growth > 0.5);
    }

    public long Count(string type)
    {
        return Placed.Values.Where((PlacedRecord p) => p.Type == type).Length;
    }

    /// <summary>
    /// Aplica un cambio del anfitrión. Devuelve los objetos que entran al
    /// inventario de [me] (si el cambio es para mí).
    /// </summary>
    public DartMap<string, long> Apply(DartMap<string, object> c, string me = null)
    {
        long? s = ((D.NumOrNull(c["s"])) is { } t7_ ? D.ToInt(t7_) : default(long?));
        if (s is not null)
        {
            Seq = System.Math.Max(Seq, s.Value);
        }
        var gained = new DartMap<string, long>();
        void gain(object items)
        {
            if (!(D.IsMap(items)))
            {
                return;
            }
            foreach (var e in D.AsMap<object, object>(items).Entries)
            {
                long n = D.ToInt((D.Num(e.Value)));
                gained[(string)e.Key] = (gained.Get((string)e.Key) ?? 0) + n;
            }
        }
        double now = ((D.NumOrNull(c["t"])) is { } t8_ ? t8_ : default(double?)) ?? 0.0;
        switch (c["k"])
        {
            case "golpe":
                long n = WorldChangesLib._int(c["n"]);
                (Hits[n] ??= new TreeHits()).Hit(WorldChangesLib._d(c["a"]), WorldChangesLib._d(c["d"]), now, height: ((D.NumOrNull(c["y"])) is { } t9_ ? t9_ : default(double?)));
                break;
            case "caida":
                long n2 = WorldChangesLib._int(c["n"]);
                var chopped = Hits.Remove(n2);
                Felled[n2] = new global::Worldloom.Features.Resources.Domain.Felled(time: now, @base: WorldChangesLib._v(c["b"]), up: WorldChangesLib._v(c["u"]), height: WorldChangesLib._d(c["h"]), radius: WorldChangesLib._d(c["r"]), pine: D.Eq(c["p"], true), cutHeight: ((D.NumOrNull(c["ch"])) is { } t10_ ? t10_ : default(double?)));
                long l = WorldChangesLib._int(c["l"]);
                long species = (c["sp"] is null) ? -1L : WorldChangesLib._int(c["sp"]);
                var shape = LogShape.Of(species);
                Logs[l] = new LogRecord(id: l, tree: n2, center: WorldChangesLib._v(c["lc"]), axis: WorldChangesLib._v(c["la"]), length: WorldChangesLib._d(c["ll"]), radius: WorldChangesLib._d(c["r"]) * shape.Foot, top: WorldChangesLib._d(c["r"]) * shape.Top, species: species, @short: false, fall: WorldChangesLib._v(c["fd"]), touched: now, bites: (chopped is { } t11_ ? t11_.Bites(ChopTuning.HitsToFell(WorldChangesLib._d(c["r"])), Felled[n2].CutHeight) : default(DartList<(double Angle, double Depth, double Height)>)) ?? new DartList<(double Angle, double Depth, double Height)>());
                _bump(l);
                break;
            case "quemado":
                long n3 = WorldChangesLib._int(c["n"]);
                Hits.Remove(n3);
                Felled[n3] = new global::Worldloom.Features.Resources.Domain.Felled(time: now, @base: WorldChangesLib._v(c["b"]), up: WorldChangesLib._v(c["u"]), height: WorldChangesLib._d(c["h"]), radius: WorldChangesLib._d(c["r"]), pine: D.Eq(c["p"], true), cutHeight: ((D.NumOrNull(c["ch"])) is { } t12_ ? t12_ : default(double?)), burned: true);
                break;
            case "tocon":
                var f = Felled[WorldChangesLib._int(c["n"])];
                if (f is { } t13_) t13_.StumpHits.Hit(WorldChangesLib._d(c["a"]), WorldChangesLib._d(c["d"]), now);
                break;
            case "picar":
                (Chipped[WorldChangesLib._int(c["n"])] ??= new HitState()).Hit(WorldChangesLib._d(c["a"]), WorldChangesLib._d(c["d"]), now, heals: false);
                break;
            case "roca":
                long n4 = WorldChangesLib._int(c["n"]);
                Chipped.Remove(n4);
                Broken[n4] = now;
                break;
            case "toconRoto":
                if (Felled[WorldChangesLib._int(c["n"])] is { } t14_) t14_.StumpBroken = true;
                break;
            case "golpeTronco":
                var log = Logs[WorldChangesLib._int(c["l"])];
                if (log is { } t15_) t15_.Hits.Hit(WorldChangesLib._d(c["a"]), WorldChangesLib._d(c["d"]), now);
                if (log is { } t16_) t16_.Touched = now;
                break;
            case "tronco":
                var log2 = Logs[WorldChangesLib._int(c["l"])];
                if (log2 is not null)
                {
                    log2.Center = WorldChangesLib._v(c["c"]);
                    log2.Axis = WorldChangesLib._v(c["x"]);
                    log2.Settled = true;
                    log2.Touched = now;
                }
                break;
            case "partir":
                var old = Logs.Remove(WorldChangesLib._int(c["l"]));
                foreach (var p2 in (D.AsList<object>(c["nuevos"])) ?? new DartList<object>())
                {
                    var m = D.AsMap<object, object>(p2);
                    long id3 = WorldChangesLib._int(m["l"]);
                    Logs[id3] = new LogRecord(id: id3, tree: (old is { } t17_ ? ((long?)t17_.Tree) : default(long?)) ?? 0, center: WorldChangesLib._v(m["c"]), axis: WorldChangesLib._v(m["x"]), length: WorldChangesLib._d(m["ll"]), radius: WorldChangesLib._d(m["r"]), top: D.NumOrNull(m["r2"]), species: (old is { } t18_ ? ((long?)t18_.Species) : default(long?)) ?? -1L, @short: true, touched: now);
                    _bump(id3);
                }
                break;
            case "deshecho":
                Logs.Remove(WorldChangesLib._int(c["l"]));
                break;
            case "vencido":
                // Lo que nadie tocó en [expireAfter] (§9.6): ya se fundió.
                foreach (var l2 in (D.AsList<object>(c["l"])) ?? new DartList<object>())
                {
                    Logs.Remove(WorldChangesLib._int(l2));
                }
                foreach (var d2 in (D.AsList<object>(c["i"])) ?? new DartList<object>())
                {
                    Drops.Remove(WorldChangesLib._int(d2));
                }
                break;
            case "tomado":
                Taken[WorldChangesLib._int(c["n"])] = now;
                if (D.Eq(c["j"], me))
                {
                    gain(c["o"]);
                }
                break;
            case "bayas":
                Berries[WorldChangesLib._int(c["n"])] = now;
                if (D.Eq(c["j"], me))
                {
                    gain(c["o"]);
                }
                break;
            case "suelto":
                long id = WorldChangesLib._int(c["i"]);
                Drops[id] = new DropRecord(id, (string)c["o"], WorldChangesLib._int(c["c"]), WorldChangesLib._v(c["p"]), touched: now);
                _bump(id);
                _capDrops();
                break;
            case "recogido":
                var d = Drops.Remove(WorldChangesLib._int(c["i"]));
                if ((d is not null) && (D.Eq(c["j"], me)))
                {
                    gain(new DartMap<string, long> { { d.Item, d.Count } });
                }
                break;
            case "colocado":
                long id2 = WorldChangesLib._int(c["i"]);
                Placed[id2] = new PlacedRecord(id2, (string)c["o"], WorldChangesLib._v(c["p"]), WorldChangesLib._v(c["u"]), WorldChangesLib._d(c["g"]), ((string)c["j"]) ?? "");
                _bump(id2);
                break;
            case "desarmado":
                var p = Placed.Remove(WorldChangesLib._int(c["i"]));
                if ((p is not null) && (D.Eq(c["j"], me)))
                {
                    gain(c["o"]);
                }
                break;
            case "plantado":
                var t = new PlantedTree(id: WorldChangesLib._int(c["i"]), kind: WorldChangesLib._int(c["e"]), position: WorldChangesLib._v(c["p"]), up: WorldChangesLib._v(c["u"]), yaw: WorldChangesLib._d(c["g"]), plantedAt: now, author: ((string)c["j"]) ?? "");
                Planted[t.Id] = t;
                _bump(t.Id - PlantedIds.Base);
                break;
            case "arbolRegado":
                if (Planted[WorldChangesLib._int(c["i"])] is { } t19_) t19_.Water(now);
                break;
        }
        // Lo que se suelta junto con otro cambio (la copa al caer, la madera
        // de un tronco, el tocón roto).
        foreach (var d in (D.AsList<object>(c["sueltos"])) ?? new DartList<object>())
        {
            Apply(D.Build(new DartMap<string, object>(), l20_ =>
            {
                l20_.AddAll((D.AsMap<object, object>(d)).Cast<string, object>());
                l20_["k"] = "suelto";
                l20_["t"] = now;
            }));
        }
        Revision++;
        return gained;
    }

    public void _bump(long id)
    {
        if (id >= NextId)
        {
            NextId = id + 1;
        }
    }

    /// <summary>
    /// Más de [maxDrops]: el más viejo se suma al más cercano del mismo
    /// objeto (no se pierde nada).
    /// </summary>
    public void _capDrops()
    {
        while (Drops.Length > MaxDrops)
        {
            long oldest = Drops.Keys.Reduce(System.Math.Min);
            var d = Drops.Remove(oldest);
            DropRecord best = default;
            double bestD = DartDouble.Infinity;
            foreach (var o in Drops.Values)
            {
                if (o.Item != d.Item)
                {
                    continue;
                }
                double dist = o.Position.DistanceToSquared(d.Position);
                if (dist < bestD)
                {
                    bestD = dist;
                    best = o;
                }
            }
            if (best is not null)
            {
                best.Count += d.Count;
                best.Touched = System.Math.Max(best.Touched, d.Touched);
            }
            else
            {
                // No hay otro igual: vuelve a entrar como el más nuevo.
                long id = NextId++;
                Drops[id] = new DropRecord(id, d.Item, d.Count, d.Position, touched: d.Touched);
                break;
            }
        }
    }

    /// <summary>Todo el estado, compacto: lo que ya volvió a crecer no se guarda.</summary>
    public DartMap<string, object> ToJson(double now)
    {
        return new DartMap<string, object>
        {
            { "v", 1L },
            { "seq", Seq },
            { "next", NextId },
            { "golpes", D.Build(new DartMap<string, DartMap<string, object>>(), l21_ =>
            {
                foreach (var e in Hits.Entries)
                {
                    if (!((TreeHits)(object)e.Value).Healed(now))
                    {
                        l21_[$"{D.L(e.Key)}"] = ((TreeHits)(object)e.Value).ToJson();
                    }
                }
            }) },
            { "tomados", D.Build(new DartMap<string, double>(), l22_ =>
            {
                foreach (var e in Taken.Entries)
                {
                    if (now - D.R(e.Value) < ChopTuning.SmallRegrow)
                    {
                        l22_[$"{D.L(e.Key)}"] = D.R(e.Value);
                    }
                }
            }) },
            { "bayas", D.Build(new DartMap<string, double>(), l23_ =>
            {
                foreach (var e in Berries.Entries)
                {
                    if (now - D.R(e.Value) < ChopTuning.SmallRegrow)
                    {
                        l23_[$"{D.L(e.Key)}"] = D.R(e.Value);
                    }
                }
            }) },
            { "talados", D.Build(new DartMap<string, DartMap<string, object>>(), l24_ =>
            {
                foreach (var e in Felled.Entries)
                {
                    if (((global::Worldloom.Features.Resources.Domain.Felled)(object)e.Value).StumpBroken || now - ((global::Worldloom.Features.Resources.Domain.Felled)(object)e.Value).Time < ChopTuning.GrownAt)
                    {
                        l24_[$"{D.L(e.Key)}"] = D.Build(new DartMap<string, object>(), l25_ =>
                        {
                            l25_["t"] = ((global::Worldloom.Features.Resources.Domain.Felled)(object)e.Value).Time;
                            l25_["b"] = WorldChangesLib._j(((global::Worldloom.Features.Resources.Domain.Felled)(object)e.Value).Base);
                            l25_["u"] = WorldChangesLib._j(((global::Worldloom.Features.Resources.Domain.Felled)(object)e.Value).Up);
                            l25_["h"] = ((global::Worldloom.Features.Resources.Domain.Felled)(object)e.Value).Height;
                            l25_["r"] = ((global::Worldloom.Features.Resources.Domain.Felled)(object)e.Value).Radius;
                            l25_["p"] = ((global::Worldloom.Features.Resources.Domain.Felled)(object)e.Value).Pine;
                            l25_["roto"] = ((global::Worldloom.Features.Resources.Domain.Felled)(object)e.Value).StumpBroken;
                            l25_["ch"] = ((global::Worldloom.Features.Resources.Domain.Felled)(object)e.Value).CutHeight;
                            if (((global::Worldloom.Features.Resources.Domain.Felled)(object)e.Value).Burned)
                            {
                                l25_["q"] = true;
                            }
                            l25_["g"] = ((global::Worldloom.Features.Resources.Domain.Felled)(object)e.Value).StumpHits.ToJson();
                        });
                    }
                }
            }) },
            { "picadas", D.Build(new DartMap<string, DartMap<string, object>>(), l26_ =>
            {
                foreach (var e in Chipped.Entries)
                {
                    l26_[$"{D.L(e.Key)}"] = ((HitState)(object)e.Value).ToJson();
                }
            }) },
            { "rotas", D.Build(new DartMap<string, double>(), l27_ =>
            {
                foreach (var e in Broken.Entries)
                {
                    l27_[$"{D.L(e.Key)}"] = D.R(e.Value);
                }
            }) },
            { "troncos", D.Build(new DartList<DartMap<string, object>>(), l28_ =>
            {
                foreach (var l in Logs.Values)
                {
                    l28_.Add(new DartMap<string, object>
                    {
                        { "l", l.Id },
                        { "n", l.Tree },
                        { "c", WorldChangesLib._j(l.Center) },
                        { "x", WorldChangesLib._j(l.Axis) },
                        { "ll", l.Length },
                        { "r", l.Foot },
                        { "r2", l.Top },
                        { "sp", l.Species },
                        { "corto", l.Short },
                        { "g", l.Hits.ToJson() },
                        { "v", l.Touched },
                    });
                }
            }) },
            { "sueltos", D.Build(new DartList<DartMap<string, object>>(), l29_ =>
            {
                foreach (var d in Drops.Values)
                {
                    l29_.Add(new DartMap<string, object>
                    {
                        { "i", d.Id },
                        { "o", d.Item },
                        { "c", d.Count },
                        { "p", WorldChangesLib._j(d.Position) },
                        { "v", d.Touched },
                    });
                }
            }) },
            { "piezas", D.Build(new DartList<DartMap<string, object>>(), l30_ =>
            {
                foreach (var p in Placed.Values)
                {
                    l30_.Add(new DartMap<string, object>
                    {
                        { "i", p.Id },
                        { "o", p.Type },
                        { "p", WorldChangesLib._j(p.Position) },
                        { "u", WorldChangesLib._j(p.Up) },
                        { "g", p.Yaw },
                        { "j", p.Author },
                    });
                }
            }) },
            { "plantados", D.Build(new DartList<DartMap<string, object>>(), l31_ =>
            {
                foreach (var t in Planted.Values)
                {
                    l31_.Add(t.ToJson());
                }
            }) },
        };
    }

    public void LoadJson(DartMap<string, object> m)
    {
        // Lo guardado antes de §9.6 no tiene `v`: cuenta desde la carga.
        double loaded = ((D.NumOrNull(m["edad"])) is { } t32_ ? t32_ : default(double?)) ?? 0.0;
        Hits.Clear();
        Taken.Clear();
        Berries.Clear();
        Felled.Clear();
        Chipped.Clear();
        Broken.Clear();
        Logs.Clear();
        Drops.Clear();
        Placed.Clear();
        Planted.Clear();
        Seq = WorldChangesLib._int(m["seq"]);
        NextId = System.Math.Max(1L, WorldChangesLib._int(m["next"]));
        foreach (var e in ((D.AsMap<object, object>(m["golpes"])) ?? new DartMap<object, object>()).Entries)
        {
            Hits[DartInt.Parse((string)e.Key)] = TreeHits.FromJson((D.AsMap<object, object>(e.Value)).Cast<string, object>());
        }
        foreach (var e in ((D.AsMap<object, object>(m["picadas"])) ?? new DartMap<object, object>()).Entries)
        {
            Chipped[DartInt.Parse((string)e.Key)] = HitState.FromJson((D.AsMap<object, object>(e.Value)).Cast<string, object>());
        }
        foreach (var e in ((D.AsMap<object, object>(m["rotas"])) ?? new DartMap<object, object>()).Entries)
        {
            Broken[DartInt.Parse((string)e.Key)] = WorldChangesLib._d(e.Value);
        }
        foreach (var e in ((D.AsMap<object, object>(m["tomados"])) ?? new DartMap<object, object>()).Entries)
        {
            Taken[DartInt.Parse((string)e.Key)] = WorldChangesLib._d(e.Value);
        }
        foreach (var e in ((D.AsMap<object, object>(m["bayas"])) ?? new DartMap<object, object>()).Entries)
        {
            Berries[DartInt.Parse((string)e.Key)] = WorldChangesLib._d(e.Value);
        }
        foreach (var e in ((D.AsMap<object, object>(m["talados"])) ?? new DartMap<object, object>()).Entries)
        {
            var f = D.AsMap<object, object>(e.Value);
            Felled[DartInt.Parse((string)e.Key)] = new global::Worldloom.Features.Resources.Domain.Felled(time: WorldChangesLib._d(f["t"]), @base: WorldChangesLib._v(f["b"]), up: WorldChangesLib._v(f["u"]), height: WorldChangesLib._d(f["h"]), radius: WorldChangesLib._d(f["r"]), pine: D.Eq(f["p"], true), stumpBroken: D.Eq(f["roto"], true), cutHeight: ((D.NumOrNull(f["ch"])) is { } t33_ ? t33_ : default(double?)), burned: D.Eq(f["q"], true), stumpHits: HitState.FromJson(((D.AsMap<object, object>(f["g"])) ?? new DartMap<object, object>()).Cast<string, object>()));
        }
        foreach (var l in (D.AsList<object>(m["troncos"])) ?? new DartList<object>())
        {
            var r = D.AsMap<object, object>(l);
            long id = WorldChangesLib._int(r["l"]);
            var center = WorldChangesLib._v(r["c"]);
            var axis = WorldChangesLib._v(r["x"]);
            Logs[id] = new LogRecord(id: id, tree: WorldChangesLib._int(r["n"]), center: center, axis: axis, length: WorldChangesLib._d(r["ll"]), radius: WorldChangesLib._d(r["r"]), top: D.NumOrNull(r["r2"]), species: (r["sp"] is null) ? -1L : WorldChangesLib._int(r["sp"]), @short: D.Eq(r["corto"], true), settled: !FallingLog.TooSteep(center, axis), hits: HitState.FromJson(((D.AsMap<object, object>(r["g"])) ?? new DartMap<object, object>()).Cast<string, object>()), touched: ((D.NumOrNull(r["v"])) is { } t34_ ? t34_ : default(double?)) ?? loaded);
            _bump(id);
        }
        foreach (var d in (D.AsList<object>(m["sueltos"])) ?? new DartList<object>())
        {
            var r = D.AsMap<object, object>(d);
            long id = WorldChangesLib._int(r["i"]);
            Drops[id] = new DropRecord(id, (string)r["o"], WorldChangesLib._int(r["c"]), WorldChangesLib._v(r["p"]), touched: ((D.NumOrNull(r["v"])) is { } t35_ ? t35_ : default(double?)) ?? loaded);
            _bump(id);
        }
        foreach (var p in (D.AsList<object>(m["piezas"])) ?? new DartList<object>())
        {
            var r = D.AsMap<object, object>(p);
            long id = WorldChangesLib._int(r["i"]);
            Placed[id] = new PlacedRecord(id, (string)r["o"], WorldChangesLib._v(r["p"]), WorldChangesLib._v(r["u"]), WorldChangesLib._d(r["g"]), ((string)r["j"]) ?? "");
            _bump(id);
        }
        foreach (var t in (D.AsList<object>(m["plantados"])) ?? new DartList<object>())
        {
            var p = PlantedTree.FromJson((D.AsMap<object, object>(t)).Cast<string, object>());
            Planted[p.Id] = p;
            _bump(p.Id - PlantedIds.Base);
        }
        Revision++;
    }
}
public static partial class WorldChangesLib
{

    // ── Ayudas de JSON ───────────────────────────────────────────────────
    public static long _int(object v)
    {
        return ((D.NumOrNull(v)) is { } t36_ ? D.ToInt(t36_) : default(long?)) ?? 0;
    }

    public static double _d(object v)
    {
        return ((D.NumOrNull(v)) is { } t37_ ? t37_ : default(double?)) ?? 0.0;
    }

    public static Vector3 _v(object v)
    {
        if ((D.IsList(v)) && (D.AsList<object>(v).Length == 3))
        {
            return Vector3.Create(WorldChangesLib._d(D.AsList<object>(v)[0]), WorldChangesLib._d(D.AsList<object>(v)[1]), WorldChangesLib._d(D.AsList<object>(v)[2]));
        }
        return new Vector3(default(Vector3.CtorZero));
    }

    public static DartList<double> _j(Vector3 v)
    {
        return DartList<double>.Of(new double[] { v.X, v.Y, v.Z });
    }

    /// <summary>Para armar cambios fuera de este archivo.</summary>
    public static DartList<double> VecJson(Vector3 v)
    {
        return WorldChangesLib._j(v);
    }

    public static Vector3 VecFromJson(object v)
    {
        return WorldChangesLib._v(v);
    }
}
