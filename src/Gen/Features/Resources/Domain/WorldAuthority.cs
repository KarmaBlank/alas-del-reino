// Traducido de features/resources/domain/world_authority.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>
/// Quien decide (§10.2): el anfitrión, o uno mismo jugando solo. Recibe
/// **pedidos** y devuelve los **cambios** que todos aplican. El primero que
/// llega gana: un pedido que ya no vale devuelve una lista vacía.
/// </summary>
public partial class WorldAuthority
{
    /// <summary>Cuánto sobre el suelo nace un suelto que quedaba enterrado (u).</summary>
    public const double DropLift = 0.05;
    public readonly WorldChanges World;
    /// <summary>
    /// El radio del suelo real en una dirección (terreno picado incluido,
    /// `FlightWorld.floorRadius`): ningún suelto nace bajo él (§6.1). Null
    /// en las pruebas sin terreno.
    /// </summary>
    public readonly System.Func<Vector3, double> Floor;
    public long _ids = 0;

    public WorldAuthority(WorldChanges world, System.Func<Vector3, double> floor = null)
    {
        this.World = world;
        this.Floor = floor;
    }

    /// <summary>
    /// Arma los cambios de un pedido hecho a la hora [now]. Cada cambio sale
    /// con su número de orden `s` y su hora `t`, pero **no** se aplica aquí:
    /// lo aplica quien los recibe (incluido el anfitrión).
    /// </summary>
    public DartList<DartMap<string, object>> Handle(DartMap<string, object> req, double now)
    {
        DartList<DartMap<string, object>> @out = new DartList<DartMap<string, object>>();
        long seq = World.Seq;
        void emit(DartMap<string, object> c)
        {
            @out.Add(D.Build(new DartMap<string, object>(), l1_ =>
            {
                l1_.AddAll(c);
                l1_["s"] = (++seq);
                l1_["t"] = now;
            }));
        }
        var who = ((string)req["j"]) ?? "";
        switch (req["k"])
        {
            case "golpe":
                _hitNode(req, now, who, emit);
                break;
            case "tomar":
                _take(req, now, who, emit);
                break;
            case "plantar":
                _plant(req, who, emit);
                break;
            case "regarArbol":
                var t = World.Planted[WorldAuthorityLib._int(req["i"])];
                if ((t is not null) && (!t.IsAdult(now)))
                {
                    emit(new DartMap<string, object> { { "k", "arbolRegado" }, { "i", t.Id } });
                }
                break;
            case "golpeTronco":
                _hitLog(req, now, emit);
                break;
            case "quemar":
                _burnTree(req, now, emit);
                break;
            case "socavado":
                _undermine(req, now, emit);
                break;
            case "tronco":
                if (World.Logs.ContainsKey(WorldAuthorityLib._int(req["l"])))
                {
                    emit(new DartMap<string, object> { { "k", "tronco" }, { "l", req["l"] }, { "c", req["c"] }, { "x", req["x"] } });
                }
                break;
            case "recoger":
                if (World.Drops.ContainsKey(WorldAuthorityLib._int(req["i"])))
                {
                    emit(new DartMap<string, object> { { "k", "recogido" }, { "i", req["i"] }, { "j", who } });
                }
                break;
            case "soltar":
                long n = WorldAuthorityLib._int(req["c"]);
                if (n > 0)
                {
                    emit(new DartMap<string, object>
                    {
                        { "k", "suelto" },
                        { "i", _newId() },
                        { "o", req["o"] },
                        { "c", n },
                        { "p", req["p"] },
                    });
                }
                break;
            case "colocar":
                _place(req, who, emit);
                break;
            case "vencer":
                // Troncos y sueltos sin tocar (`rendimiento.md` §9.6): lo pide el
                // anfitrión cada tanto; se calcula aquí, no se cree al pedido.
                var l = World.ExpiredLogs(now);
                var d = World.ExpiredDrops(now);
                if (l.IsNotEmpty || d.IsNotEmpty)
                {
                    emit(new DartMap<string, object> { { "k", "vencido" }, { "l", l }, { "i", d } });
                }
                break;
            case "desarmar":
                var p = World.Placed[WorldAuthorityLib._int(req["i"])];
                if (p is not null)
                {
                    emit(new DartMap<string, object>
                    {
                        { "k", "desarmado" },
                        { "i", p.Id },
                        { "j", who },
                        { "o", new DartMap<string, long> { { p.Type, 1L } } },
                    });
                }
                break;
        }
        return @out;
    }

    public long _newId()
    {
        // Ids nuevos sin repetir aunque varios cambios salgan del mismo pedido.
        long id = System.Math.Max(World.NextId, _ids);
        _ids = id + 1;
        return id;
    }

    public void _hitNode(DartMap<string, object> req, double now, string who, System.Action<DartMap<string, object>> emit)
    {
        long id = WorldAuthorityLib._int(req["n"]);
        var node = ((D.AsMap<object, object>(req["node"])) is { } t2_ ? t2_.Cast<string, object>() : default(DartMap<string, object>)) ?? new DartMap<string, object>();
        var kind = NodeKind.Values[D.Clamp(WorldAuthorityLib._int(node["k"]), 0L, NodeKind.Values.Length - 1)];
        double angle = WorldAuthorityLib._d(req["a"]);
        double dmg = WorldAuthorityLib._d(req["d"]);
        var up = WorldChangesLib.VecFromJson(node["u"]);
        double height = WorldAuthorityLib._d(node["h"]);
        double radius = WorldAuthorityLib._d(node["r"]);
        if (kind == NodeKind.Bush)
        {
            if (World.PresenceOf(id, now).Show != NodeShow.Present)
            {
                return;
            }
            var h2 = World.Hits[id];
            double total = (((h2 is null) || h2.Healed(now)) ? (double)(0L) : (double)(h2.Damage)) + dmg;
            emit(new DartMap<string, object> { { "k", "golpe" }, { "n", id }, { "a", angle }, { "d", dmg } });
            // Un golpe que no lo corta lo sacude (§5.7).
            if (total < ChopTuning.BushHits && World.CanShake(id, now))
            {
                emit(new DartMap<string, object> { { "k", "bayas" }, { "n", id }, { "j", who }, { "o", _shake(id, node, now) } });
            }
            if (total >= ChopTuning.BushHits)
            {
                (long Leaves, long Sticks) y = Yields.Bush(ChoppingLib.RollOf(id), dry: WorldAuthorityLib._int(node["sp"]) == ResourceNode.DrySpecies);
                long berries = ((D.Eq(node["be"], true)) && World.HasBerries(id, now)) ? Yields.BerriesPerShake : 0L;
                emit(new DartMap<string, object>
                {
                    { "k", "tomado" },
                    { "n", id },
                    { "j", who },
                    { "o", D.Build(new DartMap<string, long>(), l3_ =>
                    {
                        l3_[Items.Palo] = y.Sticks;
                        if (y.Leaves > 0)
                        {
                            l3_[Items.Hoja] = y.Leaves;
                        }
                        if (berries > 0)
                        {
                            l3_[Items.Baya] = berries;
                        }
                    }) },
                });
            }
            return;
        }
        if (kind == NodeKind.TallGrass)
        {
            _take(req, now, who, emit);
            return;
        }
        if (kind == NodeKind.Rock)
        {
            _hitRock(id, node, req, angle, dmg, emit);
            return;
        }
        if (kind != NodeKind.Tree)
        {
            return;
        }
        var f = World.Felled[id];
        if ((f is not null) && (!World.TreeStanding(id, now)))
        {
            // El tocón: 5 golpes más y ya no vuelve.
            if (f.StumpBroken)
            {
                return;
            }
            double total = (f.StumpHits.Healed(now) ? (double)(0L) : (double)(f.StumpHits.Damage)) + dmg;
            emit(new DartMap<string, object> { { "k", "tocon" }, { "n", id }, { "a", angle }, { "d", dmg } });
            if (total >= ChopTuning.StumpHits)
            {
                (long Resin, long Wood) y = Yields.Stump(ChoppingLib.RollOf(id, 3L), f.Pine);
                emit(new DartMap<string, object>
                {
                    { "k", "toconRoto" },
                    { "n", id },
                    { "sueltos", D.Build(new DartList<DartMap<string, object>>(), l4_ =>
                    {
                        l4_.Add(_drop(Items.Madera, y.Wood, f.Base + (f.Up * 0.05)));
                        if (y.Resin > 0)
                        {
                            l4_.Add(_drop(Items.Resina, y.Resin, f.Base + (f.Up * 0.08)));
                        }
                    }) },
                });
            }
            return;
        }
        if (!World.TreeStanding(id, now))
        {
            return;
        }
        // Donde pegó la hoja (§5.13), acotado.
        double? hitY = (D.IsNum(req["y"])) ? (double?)(ChopTuning.CutAt(WorldAuthorityLib._d(req["y"]), height)) : (double?)(null);
        emit(D.Build(new DartMap<string, object>(), l5_ =>
        {
            l5_["k"] = "golpe";
            l5_["n"] = id;
            l5_["a"] = angle;
            l5_["d"] = dmg;
            if (hitY is { } t6_) l5_["y"] = t6_;
        }));
        // Cae cuando la madera que queda en la grieta golpeada no lo sostiene
        // (`golpes_reales.md` §2), hacia el lado más cortado. Lo decide el
        // anfitrión y viaja en la caída: la misma dirección en todas las PCs.
        var h = ((World.Hits[id] is { } t7_ ? t7_.Copy() : default(TreeHits)) ?? new TreeHits());
        h.Hit(angle, dmg, now, height: hitY);
        var cut = h.Active;
        if (cut.Left(ChopTuning.HitsToFell(radius)) > 0L)
        {
            return;
        }
        _fellTree(id, node, now, emit, fall: WorldAuthorityLib.DirAt(up, ChoppingLib.FallAngle(cut.Side, id)), cut: (cut.Height ?? hitY) ?? ResourceNode.CutHeight(height));
    }

    /// <summary>
    /// El suelo picado bajo el tronco del árbol de pie (`recursos.md`
    /// §5.11.4): cae como talado, del lado [req]['fd'] si viene, y el tocón
    /// (que quedaría colgado sobre el hoyo) se rompe con lo suyo.
    /// </summary>
    public void _undermine(DartMap<string, object> req, double now, System.Action<DartMap<string, object>> emit)
    {
        long id = WorldAuthorityLib._int(req["n"]);
        var node = ((D.AsMap<object, object>(req["node"])) is { } t8_ ? t8_.Cast<string, object>() : default(DartMap<string, object>)) ?? new DartMap<string, object>();
        if (WorldAuthorityLib._int(node["k"]) != NodeKind.Tree.Index)
        {
            return;
        }
        if (!World.TreeStanding(id, now))
        {
            return;
        }
        var @base = WorldChangesLib.VecFromJson(node["b"]);
        var up = WorldChangesLib.VecFromJson(node["u"]);
        double height = WorldAuthorityLib._d(node["h"]);
        Vector3 fall = (req["fd"] is null) ? WorldAuthorityLib.DirAt(up, ChoppingLib.FallAngle(0.0, id)) : WorldChangesLib.VecFromJson(req["fd"]);
        fall = fall - (up * fall.Dot(up));
        if (fall.Length2 < 1e-8)
        {
            fall = WorldAuthorityLib.DirAt(up, ChoppingLib.FallAngle(0.0, id));
        }
        fall.Normalize();
        _fellTree(id, node, now, emit, fall: fall, cut: ResourceNode.CutHeight(height));
        (long Resin, long Wood) y = Yields.Stump(ChoppingLib.RollOf(id, 3L), WorldAuthorityLib._int(node["sp"]) == 0);
        emit(new DartMap<string, object>
        {
            { "k", "toconRoto" },
            { "n", id },
            { "sueltos", D.Build(new DartList<DartMap<string, object>>(), l9_ =>
            {
                l9_.Add(_drop(Items.Madera, y.Wood, @base + (up * 0.05)));
                if (y.Resin > 0)
                {
                    l9_.Add(_drop(Items.Resina, y.Resin, @base + (up * 0.08)));
                }
            }) },
        });
    }

    /// <summary>
    /// Emite la caída del árbol [id] hacia [fall], cortado a [cut] sobre su
    /// pie: el tronco del fuste y lo que suelta la copa (§5.11).
    /// </summary>
    public void _fellTree(long id, DartMap<string, object> node, double now, System.Action<DartMap<string, object>> emit, Vector3 fall, double cut)
    {
        var @base = WorldChangesLib.VecFromJson(node["b"]);
        var up = WorldChangesLib.VecFromJson(node["u"]);
        double height = WorldAuthorityLib._d(node["h"]);
        double radius = WorldAuthorityLib._d(node["r"]);
        bool pine = WorldAuthorityLib._int(node["sp"]) == 0;
        // El fuste, del corte a donde empezaba la copa (§5.11.2), no el árbol
        // entero.
        double length = ChopTuning.FallenLength(height, WorldAuthorityLib._d(node["st"]), cut);
        var center = @base + (up * (cut + (length / 2L)));
        var crown = @base + (fall * (height * 0.7)) + (up * 0.1);
        (long Leaves, long Resin, long Sticks) y = Yields.Crown(ChoppingLib.RollOf(id, 1L), pine);
        // Semillas de su especie, a veces (§5.16); cambia con cada caída.
        var seed = TreeSeeds.ItemOf(TreeSeeds.KindOfNode(WorldAuthorityLib._int(node["sp"])));
        long seeds = (seed is null) ? 0L : TreeSeeds.OnFell(ChoppingLib.RollOf(id, 11 + D.Round((now * 10L))));
        emit(new DartMap<string, object>
        {
            { "k", "caida" },
            { "n", id },
            { "b", WorldChangesLib.VecJson(@base) },
            { "u", WorldChangesLib.VecJson(up) },
            { "h", height },
            { "r", radius },
            { "p", pine },
            { "sp", node["sp"] },
            { "ch", cut },
            { "l", _newId() },
            { "lc", WorldChangesLib.VecJson(center) },
            { "la", WorldChangesLib.VecJson(up) },
            { "ll", length },
            { "fd", WorldChangesLib.VecJson(fall) },
            { "sueltos", D.Build(new DartList<DartMap<string, object>>(), l10_ =>
            {
                l10_.Add(_drop(Items.Hoja, y.Leaves, crown, snap: true));
                l10_.Add(_drop(Items.Palo, y.Sticks, crown + (fall * 0.4), snap: true));
                if (y.Resin > 0)
                {
                    l10_.Add(_drop(Items.Resina, y.Resin, crown - (fall * 0.4), snap: true));
                }
                if (seeds > 0)
                {
                    l10_.Add(_drop(seed, seeds, crown + (fall * 0.2), snap: true));
                }
            }) },
        });
    }

    /// <summary>
    /// Un golpe de pico a una piedra del mundo (§5.12): suma (no se cura);
    /// cada etapa nueva suelta 1 piedra donde pegó; al tope se parte y
    /// suelta el resto.
    /// </summary>
    public void _hitRock(long id, DartMap<string, object> node, DartMap<string, object> req, double angle, double dmg, System.Action<DartMap<string, object>> emit)
    {
        if (World.Broken.ContainsKey(id))
        {
            return;
        }
        double width = WorldAuthorityLib._d(node["w"]);
        var @base = WorldChangesLib.VecFromJson(node["b"]);
        var up = WorldChangesLib.VecFromJson(node["u"]);
        Vector3 at = (req["p"] is null) ? @base + (up * 0.1) : WorldChangesLib.VecFromJson(req["p"]);
        long need = RockTuning.HitsToBreak(width);
        double prev = (World.Chipped[id] is { } t11_ ? ((double?)t11_.Damage) : default(double?)) ?? 0.0;
        double now = prev + dmg;
        if (now < need)
        {
            bool chip = RockTuning.StageOf(now, need) > RockTuning.StageOf(prev, need);
            emit(D.Build(new DartMap<string, object>(), l12_ =>
            {
                l12_["k"] = "picar";
                l12_["n"] = id;
                l12_["a"] = angle;
                l12_["d"] = dmg;
                if (chip)
                {
                    l12_["sueltos"] = DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
                    {
                        _drop(Items.Piedra, 1L, at + (up * 0.05)),
                    });
                }
            }));
            return;
        }
        // Las lascas que ya soltaron su piedra.
        long chips = RockTuning.StageOf(prev, need);
        (long Flint, long Stone) y = Yields.Rock(width, ChoppingLib.RollOf(id, 6L));
        var top = @base + (up * (WorldAuthorityLib._d(node["h"]) * 0.5));
        emit(new DartMap<string, object>
        {
            { "k", "roca" },
            { "n", id },
            { "sueltos", D.Build(new DartList<DartMap<string, object>>(), l13_ =>
            {
                l13_.Add(_drop(Items.Piedra, System.Math.Max(1L, y.Stone - chips), top));
                if (y.Flint > 0)
                {
                    l13_.Add(_drop(Items.Pedernal, y.Flint, top + (up * 0.05)));
                }
            }) },
        });
    }

    public void _take(DartMap<string, object> req, double now, string who, System.Action<DartMap<string, object>> emit)
    {
        long id = WorldAuthorityLib._int(req["n"]);
        var node = ((D.AsMap<object, object>(req["node"])) is { } t14_ ? t14_.Cast<string, object>() : default(DartMap<string, object>)) ?? new DartMap<string, object>();
        var kind = NodeKind.Values[D.Clamp(WorldAuthorityLib._int(node["k"]), 0L, NodeKind.Values.Length - 1)];
        if (kind == NodeKind.Bush)
        {
            // Sacudir (§5.7): ramas siempre, bayas si tiene; una vez al día.
            if (!World.CanShake(id, now))
            {
                return;
            }
            if (World.PresenceOf(id, now).Show != NodeShow.Present)
            {
                return;
            }
            emit(new DartMap<string, object> { { "k", "bayas" }, { "n", id }, { "j", who }, { "o", _shake(id, node, now) } });
            return;
        }
        if (World.PresenceOf(id, now).Show != NodeShow.Present)
        {
            return;
        }
        double roll = ChoppingLib.RollOf(id, 2L);
        DartMap<string, long> items = ((DartMap<string, long>)(kind switch
        {
            var c15_ when c15_ == NodeKind.Branch => new DartMap<string, long> { { Items.Palo, 1L } },
            var c16_ when c16_ == NodeKind.Pebble => Yields.IsFlint(roll) ? new DartMap<string, long> { { Items.Pedernal, 1L } } : new DartMap<string, long> { { Items.Piedra, 1L } },
            var c17_ when c17_ == NodeKind.Flint => new DartMap<string, long> { { Items.Pedernal, 1L } },
            var c18_ when c18_ == NodeKind.TallGrass => new DartMap<string, long> { { Items.Fibra, Yields.Fiber(roll) } },
            var c19_ when c19_ == NodeKind.GlowPlant => new DartMap<string, long> { { Items.BroteLuz, 1L } },
            _ => new DartMap<string, long>(),
        }));
        if (items.IsEmpty)
        {
            return;
        }
        // Una rama bajo la copa de un árbol: a veces, también su semilla
        // (§5.16). `bajo`: la especie del árbol (la de `ResourceNode`).
        var under = req["bajo"];
        if ((kind == NodeKind.Branch) && (D.IsNum(under)))
        {
            var seed = TreeSeeds.ItemOf(TreeSeeds.KindOfNode(D.ToInt(D.Num(under))));
            if ((seed is not null) && TreeSeeds.UnderCrown(ChoppingLib.RollOf(id, 13 + D.Floor((now / ChopTuning.Day)))))
            {
                items[seed] = 1L;
            }
        }
        emit(new DartMap<string, object> { { "k", "tomado" }, { "n", id }, { "j", who }, { "o", items } });
    }

    /// <summary>Plantar una semilla de árbol (§5.16).</summary>
    public void _plant(DartMap<string, object> req, string who, System.Action<DartMap<string, object>> emit)
    {
        long? kind = TreeSeeds.SpeciesOf((string)req["o"]);
        if (kind is null)
        {
            return;
        }
        if (World.Planted.Length >= PlantTuning.MaxPerWorld)
        {
            return;
        }
        var p = WorldChangesLib.VecFromJson(req["p"]);
        foreach (var t in World.Planted.Values)
        {
            if (t.Position.DistanceTo(p) < PlantTuning.MinGap)
            {
                return;
            }
        }
        foreach (var o in World.Placed.Values)
        {
            if (o.Position.DistanceTo(p) < PlantTuning.MinGap)
            {
                return;
            }
        }
        emit(new DartMap<string, object>
        {
            { "k", "plantado" },
            { "i", PlantedIds.Of(_newId()) },
            { "e", kind.Value },
            { "o", req["o"] },
            { "p", req["p"] },
            { "u", req["u"] },
            { "g", req["g"] },
            { "j", who },
        });
    }

    /// <summary>
    /// Lo que suelta un arbusto al sacudirlo (§5.7): 1–2 palos (2–3 el de
    /// rama seca, que cambian cada día) y sus bayas si las tiene.
    /// </summary>
    public DartMap<string, long> _shake(long id, DartMap<string, object> node, double now)
    {
        return D.Build(new DartMap<string, long>(), l21_ =>
        {
            l21_[Items.Palo] = Yields.ShakeSticks(ChoppingLib.RollOf(id, 5 + D.Floor((now / ChopTuning.Day))), dry: WorldAuthorityLib._int(node["sp"]) == ResourceNode.DrySpecies);
            if (D.Eq(node["be"], true))
            {
                l21_[Items.Baya] = Yields.BerriesPerShake;
            }
        });
    }

    public void _hitLog(DartMap<string, object> req, double now, System.Action<DartMap<string, object>> emit)
    {
        var log = World.Logs[WorldAuthorityLib._int(req["l"])];
        if (log is null)
        {
            return;
        }
        double dmg = WorldAuthorityLib._d(req["d"]);
        double prev = log.Hits.Healed(now) ? 0.0 : log.Hits.Damage;
        emit(new DartMap<string, object> { { "k", "golpeTronco" }, { "l", log.Id }, { "a", req["a"] }, { "d", dmg } });
        long need = log.Short ? ChopTuning.LogHits : ChopTuning.SplitHits;
        if (prev + dmg < need)
        {
            return;
        }
        if (log.Short)
        {
            emit(new DartMap<string, object>
            {
                { "k", "deshecho" },
                { "l", log.Id },
                { "sueltos", DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
                {
                    _drop(Items.Madera, Yields.WoodPerLog(ChoppingLib.RollOf(log.Id, 4L)), log.Center + (log.Center.Normalized() * log.Radius)),
                }) },
            });
            return;
        }
        // Se parte en troncos cortos a lo largo del eje, en la pose que ve
        // quien lo parte (`c`, `x`) si la manda: la del registro puede ser
        // todavía la del árbol de pie (la física no la fijó al dormirse).
        long n = System.Math.Max(2L, D.Round((log.Length / ChopTuning.LogLength)));
        double piece = log.Length / n;
        bool seen = (req["c"] is not null) && (req["x"] is not null);
        Vector3 center = seen ? WorldChangesLib.VecFromJson(req["c"]) : log.Center;
        var axis = (seen ? WorldChangesLib.VecFromJson(req["x"]) : log.Axis).Normalized();
        emit(new DartMap<string, object>
        {
            { "k", "partir" },
            { "l", log.Id },
            { "nuevos", D.Build(new DartList<DartMap<string, object>>(), l22_ =>
            {
                for (long i = 0; i < n; i++)
                {
                    l22_.Add(new DartMap<string, object>
                    {
                        { "l", _newId() },
                        { "c", WorldChangesLib.VecJson(center + (axis * ((i + 0.5) * piece - (log.Length / 2L)))) },
                        { "x", WorldChangesLib.VecJson(axis) },
                        { "ll", piece * 0.96 },
                        // Cada corto con el grosor de su parte del tronco.
                        { "r", log.Foot + (log.Top - log.Foot) * i / n },
                        { "r2", log.Foot + (log.Top - log.Foot) * (i + 1) / n },
                    });
                }
            }) },
        });
    }

    public void _place(DartMap<string, object> req, string who, System.Action<DartMap<string, object>> emit)
    {
        var type = (string)req["o"];
        // Fogata, lecho y trampa (fase 8, `pesca_y_cocina.md` §3.5).
        if ((type is null) || (WorldChanges.CapOf(type) == 0))
        {
            return;
        }
        if (World.Count(type) >= WorldChanges.CapOf(type))
        {
            return;
        }
        var p = WorldChangesLib.VecFromJson(req["p"]);
        foreach (var o in World.Placed.Values)
        {
            if (o.Position.DistanceTo(p) < PlaceRules.MinGap)
            {
                return;
            }
        }
        emit(new DartMap<string, object>
        {
            { "k", "colocado" },
            { "i", _newId() },
            { "o", type },
            { "p", req["p"] },
            { "u", req["u"] },
            { "g", req["g"] },
            { "j", who },
        });
    }

    /// <summary>
    /// Un árbol de pie que el fuego terminó de quemar (`fuego.md` §7.1):
    /// queda el fuste chamuscado y suelta carbón al pie. Rebrota como uno
    /// talado.
    /// </summary>
    public void _burnTree(DartMap<string, object> req, double now, System.Action<DartMap<string, object>> emit)
    {
        long id = WorldAuthorityLib._int(req["n"]);
        var node = ((D.AsMap<object, object>(req["node"])) is { } t23_ ? t23_.Cast<string, object>() : default(DartMap<string, object>)) ?? new DartMap<string, object>();
        if (WorldAuthorityLib._int(node["k"]) != NodeKind.Tree.Index)
        {
            return;
        }
        if (!World.TreeStanding(id, now))
        {
            return;
        }
        var @base = WorldChangesLib.VecFromJson(node["b"]);
        var up = WorldChangesLib.VecFromJson(node["u"]);
        double height = WorldAuthorityLib._d(node["h"]);
        double radius = WorldAuthorityLib._d(node["r"]);
        var side = WorldAuthorityLib.DirAt(up, ChoppingLib.RollOf(id, 6L) * 2L * System.Math.PI);
        emit(new DartMap<string, object>
        {
            { "k", "quemado" },
            { "n", id },
            { "b", WorldChangesLib.VecJson(@base) },
            { "u", WorldChangesLib.VecJson(up) },
            { "h", height },
            { "r", radius },
            { "p", WorldAuthorityLib._int(node["sp"]) == 0 },
            { "ch", height * Yields.BurntStump },
            { "sueltos", DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
            {
                _drop(Items.Carbon, Yields.Charcoal(ChoppingLib.RollOf(id, 5L), height), @base + (side * (radius + 0.15)) + (up * 0.05)),
            }) },
        });
    }

    public DartMap<string, object> _drop(string item, long count, Vector3 at, bool snap = false)
    {
        return new DartMap<string, object>
        {
            { "i", _newId() },
            { "o", item },
            { "c", count },
            { "p", WorldChangesLib.VecJson(OnFloor(at, snap: snap)) },
        };
    }

    /// <summary>
    /// [at] subido sobre el suelo real si quedaba debajo (§6.1): la copa
    /// de un árbol que cae hacia la ladera apunta bajo el terreno. Con
    /// [snap], también bajado si quedaba en el aire.
    /// </summary>
    public Vector3 OnFloor(Vector3 at, bool snap = false)
    {
        System.Func<Vector3, double> f = Floor;
        if ((f is null) || at.Length2 < 1e-12)
        {
            return at;
        }
        var dir = at.Normalized();
        double min = f(dir) + DropLift;
        return (at.Length < min || snap) ? dir * min : at;
    }
}

/// <summary>Reglas de colocar (§7.4), a la escala del viajero (mide 0,2).</summary>
public static partial class PlaceRules
{
    public const double MinGap = 0.5;
    public const double MinReach = 0.3;
    public const double MaxReach = 1.2;
    public const double MaxSlope = 0.45;
}
public static partial class WorldAuthorityLib
{

    /// <summary>
    /// Dos ejes de lado fijos para un "arriba" (los mismos en todas las PCs):
    /// los ángulos de los golpes y de la caída se miden en este marco.
    /// </summary>
    public static (Vector3, Vector3) TangentFrame(Vector3 up)
    {
        var u = up.Normalized();
        var t1 = u.Cross((System.Math.Abs(u.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        t1.Normalize();
        var t2 = u.Cross(t1);
        t2.Normalize();
        return (t1, t2);
    }

    /// <summary>Ángulo de [p] alrededor del eje que pasa por [base] con [up].</summary>
    public static double AngleAround(Vector3 @base, Vector3 up, Vector3 p)
    {
        var (t1, t2) = WorldAuthorityLib.TangentFrame(up);
        var d = p - @base;
        return System.Math.Atan2(d.Dot(t2), d.Dot(t1));
    }

    public static Vector3 DirAt(Vector3 up, double angle)
    {
        var (t1, t2) = WorldAuthorityLib.TangentFrame(up);
        var o24_ = ((t1 * System.Math.Cos(angle)) + (t2 * System.Math.Sin(angle)));
        o24_.Normalize();
        return o24_;
    }

    /// <summary>
    /// Describe un nodo dentro de un pedido (el anfitrión puede no tener ese
    /// lugar cargado).
    /// </summary>
    public static DartMap<string, object> NodeJson(ResourceNode n)
    {
        return D.Build(new DartMap<string, object>(), l25_ =>
        {
            l25_["k"] = n.Kind.Index;
            l25_["b"] = WorldChangesLib.VecJson(n.Base);
            l25_["u"] = WorldChangesLib.VecJson(n.Up);
            l25_["h"] = n.Height;
            l25_["r"] = n.TrunkRadius * n.Scale;
            l25_["sp"] = n.Species;
            l25_["be"] = n.HasBerries;
            if (n.Kind == NodeKind.Rock)
            {
                l25_["w"] = n.Scale;
            }
            if (n.StemTop > 0L)
            {
                l25_["st"] = n.StemTop;
            }
        });
    }

    public static long _int(object v)
    {
        return ((D.NumOrNull(v)) is { } t26_ ? D.ToInt(t26_) : default(long?)) ?? 0;
    }

    public static double _d(object v)
    {
        return ((D.NumOrNull(v)) is { } t27_ ? t27_ : default(double?)) ?? 0.0;
    }
}
