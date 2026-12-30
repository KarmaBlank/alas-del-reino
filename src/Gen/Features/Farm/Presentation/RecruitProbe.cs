// Traducido de features/farm/presentation/recruit_probe.dart.
#nullable disable
namespace Worldloom.Features.Farm.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// `--prueba-recluta &lt;carpeta&gt;` (`aldeas_y_liga.md` §15.7): con
/// `--prueba`, recorre el reclutamiento de punta a punta en el juego de
/// verdad y anota cada paso en `recluta.txt` (BIEN / FALLA):
///
/// 1. funda una base al pie del viajero con mesa, horno, telar, yunque,
///    cofre con materiales y pedidos, y una huerta arada (sin lecho);
/// 2. va al aldeano reclutable más cercano y abre su panel: tiene que
///    estar «Invitar a vivir en tu base»;
/// 3. prueba lo que falta, en orden: amistad (0 de 60), pago (amistad
///    20), aceptar la misión y, con amistad 60, el lecho de la base;
/// 4. pone un lecho en la base y lo invita por amistad: se muda;
/// 5. vuelve a la base: el aldeano aparece y va a trabajar a su estación
///    o a la huerta.
///
/// Cada vista lista escribe su nombre en `estado.txt` para un script de
/// afuera que saca la captura; al final, «fin».
/// </summary>
public partial class RecruitProbe
{
    /// <summary>Carpeta de las fotos y del registro; null: sin prueba.</summary>
    public static string Dir;
    /// <summary>Las piezas de la base: estaciones en fila mirando al sur y el cofre.</summary>
    public static readonly DartList<(string, double)> _row = DartList<(string, double)>.Unmodifiable(new (string, double)[]
    {
        ("mesa_trabajo", -1.6),
        ("horno", -0.8),
        ("telar", 0.0),
        ("yunque", 0.8),
    });
    public readonly WorldGame Game;
    public readonly VillageController Villages;
    public readonly FarmController Farm;
    public readonly BuildingController Building;
    public readonly CampController Camp;
    public readonly StationController Stations;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _step = 0;
    public bool _shot = false;
    public readonly DartList<string> _log = new DartList<string>();
    public Vector3 _eye;
    public Vector3 _look;
    public long? _base;
    public Vector3 _baseFoot;
    public readonly DartMap<string, long> _ids = new DartMap<string, long>();
    public Village _village;
    public Villager _person;

    public RecruitProbe(WorldGame game, VillageController villages, FarmController farm, BuildingController building, CampController camp, StationController stations)
    {
        this.Game = game;
        this.Villages = villages;
        this.Farm = farm;
        this.Building = building;
        this.Camp = camp;
        this.Stations = stations;
    }

    // ── El cuadro (después del de la obra: la cámara es la de la prueba) ─
    public void Frame(double dt)
    {
        _clock += dt;
        var eye = _eye;
        var look = _look;
        if ((eye is not null) && (look is not null))
        {
            Game.FollowOverride(eye, D.Also((look - eye), o1_ => { o1_.Normalize(); }), 1.0);
        }
        if (_step >= 99)
        {
            return;
        }
        double t = _clock - _at;
        switch (_step)
        {
            case 0:
                var rider = Game.LocalState.Rider;
                if (_clock < 20L || Game.LocalState.Mounted || (rider.Mode != MotionMode.Grounded) || (Villages.World is null))
                {
                    return;
                }
                _foundBase();
                break;
            case 1:
                // Que la base, el cofre y la huerta entren al mundo.
                if (t < 3L)
                {
                    return;
                }
                _goToVillager();
                break;
            case 2:
                // Que cargue la aldea alrededor.
                if (t < 8L)
                {
                    return;
                }
                _talk();
                _shoot("recluta_1_aldeano", 3L);
                break;
            case 3:
                _afterShot(t, () =>
                {
                    _invite();
                    _choose("Por amistad");
                    _expect("amistad 0", "Todavía no te conoce");
                    _shoot("recluta_2_falta_amistad", 4L);
                });
                break;
            case 4:
                _afterShot(t, () =>
                {
                    Villages.Progress.AddFriend(_person.Id, RecruitRules.ListenFrom);
                    _talk();
                    _invite();
                    _choose("Pagar");
                    _expect($"pago con amistad {RecruitRules.ListenFrom}", null);
                    _shoot("recluta_3_pago", 5L);
                });
                break;
            case 5:
                _afterShot(t, () =>
                {
                    _choose("Misión");
                    _expect("aceptar la misión", "Aceptaste");
                    _shoot("recluta_4_mision", 6L);
                });
                break;
            case 6:
                _afterShot(t, () =>
                {
                    Villages.Progress.AddFriend(_person.Id, RecruitRules.FriendNeeded);
                    _talk();
                    _invite();
                    _choose("Por amistad");
                    _expect("amistad 60 sin lecho", "Necesita un lecho libre");
                    _shoot("recluta_5_falta_lecho", 7L);
                });
                break;
            case 7:
                _afterShot(t, () =>
                {
                    // El lecho dentro de la base, a 2 u del centro.
                    var b = Building.State.Bases.GetN(_base);
                    if (b is not null)
                    {
                        var at = b.Frame.ToWorld(1.8, 1.8);
                        var d = at.Normalized();
                        Camp.PlaceForProbe(Items.Lecho, d * Game.FlightWorld.SurfaceRadius(d));
                    }
                    _step = 8L;
                    _at = _clock;
                });
                break;
            case 8:
                if (t < 1.5)
                {
                    return;
                }
                _talk();
                _invite();
                _choose("Por amistad");
                bool moved = Farm.IsRecruited(_person.Id);
                _note(moved, "se muda con amistad 60 y un lecho", moved ? "vive en la base" : $"no se mudó · {_message()}");
                _shoot("recluta_6_se_muda", 9L);
                break;
            case 9:
                _afterShot(t, () =>
                {
                    Villages.Close();
                    _goBack();
                });
                break;
            case 10:
                // Llega a la base: se lo ve junto a las estaciones.
                if (t < 6L)
                {
                    return;
                }
                _lookAtHand("aldeano_llega");
                _shoot("aldeano_llega", 11L);
                break;
            case 11:
                // Le da tiempo de ir a su estación o a la huerta y trabajar.
                if (t < 30L)
                {
                    if (t > 2L)
                    {
                        _lookAtHand(null);
                    }
                    return;
                }
                _lookAtHand("aldeano_trabaja");
                _shoot("aldeano_trabaja", 12L);
                break;
            case 12:
                _afterShot(t, _finish);
                break;
        }
    }

    // ── Pasos ──────────────────────────────────────────────────────────
    public void _foundBase()
    {
        var rider = Game.LocalState.Rider;
        var foot = rider.Position.Normalized();
        _baseFoot = foot * Game.FlightWorld.FloorRadius(foot);
        long? @base = _base = Building.PlaceForPhoto(D.Build(new DartList<(string, double, double, double)>(), l2_ =>
        {
            foreach (var it3_ in _row)
            {
                var type = it3_.Item1;
                double x = it3_.Item2;
                l2_.Add((type, x, 0.0, System.Math.PI));
            }
            l2_.Add(("cofre", 0.0, 0.9, System.Math.PI));
        }));
        if (@base is null)
        {
            _note(false, "fundar la base de prueba", "no se pudo");
            _finish();
            return;
        }
        foreach (var p in Building.State.PiecesOf(@base.Value))
        {
            _ids[p.Type] = p.Id;
        }
        var chest = Building.State.Chests.GetN(_ids.Get("cofre"));
        foreach (var it4_ in DartList<(string, long)>.Unmodifiable(new (string, long)[]
        {
            ("mena_cobre", 20L),
            ("mena_hierro", 12L),
            ("madera", 30L),
            ("lana", 12L),
            ("palo", 10L),
            ("cuero", 6L),
            ("lingote_hierro", 6L),
            ("cuerda", 8L),
            ("fibra", 12L),
        }))
        {
            var item = it4_.Item1;
            long n = it4_.Item2;
            if (chest is { } t5_) t5_.Add(item, n);
        }
        Camp.Receive(new DartMap<string, long>
        {
            { "mena_cobre", 1L },
            { "mena_hierro", 1L },
            { "lana", 1L },
            { "lingote_hierro", 1L },
            { "cuerda", 1L },
        });
        foreach (var it6_ in DartList<(string, string, long)>.Unmodifiable(new (string, string, long)[]
        {
            ("horno", "lingote_hierro", 6L),
            ("yunque", "hacha_hierro", 2L),
            ("telar", "tela", 4L),
            ("mesa_trabajo", "silla_montura", 2L),
        }))
        {
            var station = it6_.Item1;
            var recipe = it6_.Item2;
            long n = it6_.Item3;
            long? id = _ids.Get(station);
            if (id is null)
            {
                continue;
            }
            Stations.RequestFromHelper(new DartMap<string, object> { { "k", "est_pedir" }, { "i", id.Value }, { "r", recipe }, { "n", n } });
        }
        // La huerta: 3 × 3 celdas al norte de las estaciones.
        var b = Building.State.Bases[@base.Value];
        (long Ok, long Total, string Why) till = Farm.ProbeTill(b.Frame.ToWorld(0.0, -3.2), 1.3);
        _note(till.Ok > 0, "base con estaciones, cofre y huerta", ($"base {D.S(DartString.IsEmpty(b.Name) ? (object)(@base.Value) : (object)(b.Name))}; {till.Ok} de {till.Total} " + $"celdas aradas{((till.Why is null) ? "" : $" ({D.S(till.Why)})")}"));
        _step = 1L;
        _at = _clock;
    }

    /// <summary>
    /// El aldeano reclutable más cercano: de preferencia uno de oficio (no
    /// de huerta), así se lo ve en una estación.
    /// </summary>
    public void _goToVillager()
    {
        var world = Villages.World;
        double r = Game.Config.Radius;
        var me = Game.LocalState.Rider.Position.Normalized();
        (double D, Villager P, Village V)? best = default;
        (double D, Villager P, Village V)? crafty = default;
        foreach (var v2 in world.Villages)
        {
            double d = System.Math.Acos(D.Clamp((double)v2.Direction.Dot(me), -1.0, 1.0)) * r;
            foreach (var p2 in v2.People)
            {
                if ((!RecruitRules.CanRecruit(v2, p2)) || p2.Night)
                {
                    continue;
                }
                if ((best is null) || d < best.Value.D)
                {
                    best = (D: d, P: p2, V: v2);
                }
                bool farmer = RecruitRules.Craft(world, v2, p2) == RecruitCraft.Farmer;
                if ((!farmer) && ((crafty is null) || d < crafty.Value.D))
                {
                    crafty = (D: d, P: p2, V: v2);
                }
            }
        }
        (double D, Villager P, Village V)? pick = ((crafty is not null) && crafty.Value.D < ((best is { } t7_ ? t7_.D : default(double?)) ?? 0.0) + 3000L) ? ((double D, Villager P, Village V)?)(crafty.Value) : ((double D, Villager P, Village V)?)(best);
        if (pick is null)
        {
            _note(false, "buscar un aldeano reclutable", "no hay ninguno");
            _finish();
            return;
        }
        var v = _village = pick.Value.V;
        var p = _person = pick.Value.P;
        var craft = RecruitRules.CraftLabel(RecruitRules.Craft(world, v, p));
        _note(true, "aldeano reclutable", ($"{p.Name}, {RecruitRules.Trade(v, p)} de {v.Name} " + $"({v.KindLabel}) a {D.Round((pick.Value.D / 100L)) * 100} u; oficio: {craft}"));
        // Junto a su lugar en la plaza, mirándolo.
        var spot = v.At(p.Plaza.X + 1.6, p.Plaza.Y, r);
        var who = v.At(p.Plaza.X, p.Plaza.Y, r);
        var foot = spot * Game.FlightWorld.FloorRadius(spot);
        var face = who * Game.FlightWorld.FloorRadius(who);
        _put(foot);
        var up = foot.Normalized();
        var away = (foot - face);
        away.Sub(up * (foot - face).Dot(up));
        if (away.Length2 > 1e-6)
        {
            away.Normalize();
        }
        _eye = foot + (away * 2.2) + (up * 1.5);
        _look = face + (up * 0.6);
        _step = 2L;
        _at = _clock;
    }

    public void _goBack()
    {
        var foot = _baseFoot;
        var b = Building.State.Bases.GetN(_base);
        if ((foot is null) || (b is null))
        {
            _finish();
            return;
        }
        _put(b.Frame.ToWorld(0.0, 2.6));
        // La cámara ya en la base: la gente se dibuja cerca de la cámara. En
        // 3.ª persona, sin el hacha de la mano delante.
        _lookAtHand(null);
        Game.Zoom(1.0);
        _step = 10L;
        _at = _clock;
    }

    /// <summary>La cámara a la gente contratada de la base (o a la base si no hay).</summary>
    public void _lookAtHand(string note)
    {
        var b = Building.State.Bases.GetN(_base);
        if (b is null)
        {
            return;
        }
        (Vector3 At, FarmHand H)? hand = (((Vector3 At, FarmHand H)?)(object)Farm.HandsShown.Where(((Vector3 At, FarmHand H) s) => s.H.From == (_person is { } t8_ ? t8_.Id : default(string))).FirstOrNullV());
        var up = b.Frame.Up;
        var target = (hand is { } t9_ ? t9_.At : default(Vector3)) ?? b.Center;
        var toMe = (b.Frame.ToWorld(0.0, 2.6) - target);
        toMe.Sub(up * 0.0);
        toMe.Sub(up * toMe.Dot(up));
        if (toMe.Length2 < 1e-6)
        {
            toMe.SetFrom(b.Frame.North);
        }
        toMe.Normalize();
        _eye = target + (toMe * 2.4) + (up * 1.1);
        _look = target + (up * 0.35);
        if (note is null)
        {
            return;
        }
        var h = (hand is { } t10_ ? t10_.H : default(FarmHand));
        _note(hand is not null, (note == "aldeano_llega") ? "aparece en la base" : "trabaja en la base", (h is null) ? "no se ve en la base" : ($"{h.Name} ({h.Trade.EnumName}) · tarea {h.Task_} · a " + $"{D.ToStringAsFixed(hand.Value.At.DistanceTo(b.Center), 1L)} u del " + $"centro{_nearStation(hand.Value.At)}"));
    }

    public string _nearStation(Vector3 at)
    {
        var b = Building.State.Bases.GetN(_base);
        if (b is null)
        {
            return "";
        }
        string best = default;
        double d = 1.2;
        foreach (var e in _ids.Entries)
        {
            var p = Building.State.Pieces[D.L(e.Value)];
            if (p is null)
            {
                continue;
            }
            double x = b.Frame.ToWorld(p.X, p.Z).DistanceTo(at);
            if (x < d)
            {
                d = x;
                best = ((string)(object)e.Key);
            }
        }
        return (best is null) ? "" : $" · junto a: {best}";
    }

    // ── El panel ───────────────────────────────────────────────────────
    public void _talk()
    {
        Villages.TalkTo(_village, _person);
    }

    public void _invite()
    {
        if (!_choose("Invitar a vivir en tu base"))
        {
            _note(false, "opción «Invitar a vivir en tu base»", "no aparece");
        }
    }

    /// <summary>Elige la opción del panel que empieza con [label].</summary>
    public bool _choose(string label)
    {
        var opts = (((VillagePanel)(object)Villages.Panel.Value) is { } t11_ ? t11_.Options : default(DartList<string>)) ?? new DartList<string>();
        long i = opts.IndexWhere((string o) => DartString.StartsWith(o, label));
        if (i < 0)
        {
            return false;
        }
        Villages.Choose(i);
        return true;
    }

    public string _message()
    {
        return (((VillagePanel)(object)Villages.Panel.Value) is { } t12_ ? t12_.Message : default(string)) ?? "(sin mensaje)";
    }

    /// <summary>
    /// Anota el mensaje del panel; BIEN si dice [want] (o si hay alguno,
    /// sin [want]).
    /// </summary>
    public void _expect(string what, string want)
    {
        var m = (((VillagePanel)(object)Villages.Panel.Value) is { } t13_ ? t13_.Message : default(string));
        bool ok = (m is not null) && ((want is null) || DartString.Contains(m, want));
        _note(ok, what, m ?? "(sin mensaje)");
    }

    // ── Vistas y registro ──────────────────────────────────────────────
    public void _shoot(string name, long next)
    {
        _write("estado.txt", name);
        _shot = true;
        _step = next;
        _at = _clock;
    }

    /// <summary>Después de la foto (1,5 s para que el script la saque), sigue.</summary>
    public void _afterShot(double t, System.Action then)
    {
        if (_shot && t < 1.5)
        {
            return;
        }
        _shot = false;
        then();
    }

    public void _finish()
    {
        _eye = _look = null;
        Game.FollowOverride(null, null, 0.0);
        long bad = _log.Where((string l) => DartString.StartsWith(l, "FALLA")).Length;
        _log.Insert(0L, $"Prueba de reclutar: {_log.Length - bad} bien, {bad} fallas");
        _write("recluta.txt", $"{_log.Join("\n")}\n");
        _write("estado.txt", "fin");
        _step = 99L;
    }

    public void _note(bool ok, string what, string detail)
    {
        _log.Add($"{(ok ? "BIEN " : "FALLA")}  {what}  ·  {detail}");
        _write("recluta.txt", $"{_log.Join("\n")}\n");
    }

    /// <summary>Lleva al viajero a [to] (sus pies).</summary>
    public void _put(Vector3 to)
    {
        var want = to + (to.Normalized() * TravelerBody.FeetBelowCenter);
        Game.Carry(want - Game.LocalState.Rider.Position);
    }

    public void _write(string name, string text)
    {
        var d = Dir;
        if (d is null)
        {
            return;
        }
        try
        {
            new DartDirectory(d).CreateSync(recursive: true);
            new DartFile($"{d}{DartPlatform.PathSeparator}{name}").WriteAsStringSync(text);
        }
        catch (DartFileSystemException)
        {
        }
    }
}
