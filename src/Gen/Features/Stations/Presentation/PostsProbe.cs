// Traducido de features/stations/presentation/posts_probe.dart.
#nullable disable
namespace Worldloom.Features.Stations.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// `--prueba-puestos &lt;carpeta&gt;` (`progresion_y_automatizacion.md` §4,
/// fase B): con `--prueba`, arma un taller con leñera, dos hornos, un
/// cofre y un establo, pone una criatura de fuego en el establo y contrata
/// a una leñadora y a un herrero. Deja correr la cadena leña → carbón
/// vegetal → lingote y saca tres vistas: la criatura en el horno, la
/// leñadora con el hacha y el taller entero. Anota en `puestos.txt` lo que
/// hay en el cofre y quién atiende qué (BIEN / FALLA); cada vista lista
/// escribe su nombre en `estado.txt` y, al final, «fin».
/// </summary>
public partial class PostsProbe
{
    /// <summary>Carpeta de las fotos y del registro; null: sin prueba.</summary>
    public static string Dir;
    /// <summary>
    /// El taller (x, z en la base): leñera, horno de carbón, horno de
    /// lingotes, cofre al medio y el establo atrás.
    /// </summary>
    public static readonly DartList<(string, double, double, double)> _layout = DartList<(string, double, double, double)>.Unmodifiable(new (string, double, double, double)[]
    {
        ("lenera", 1.9, 0.0, System.Math.PI),
        ("horno", 0.0, 0.0, System.Math.PI),
        ("horno", 0.9, 0.0, System.Math.PI),
        ("cofre", 0.9, 0.9, System.Math.PI),
        ("establo", 3.6, -2.6, System.Math.PI),
    });
    public readonly WorldGame Game;
    public readonly FarmController Farm;
    public readonly BuildingController Building;
    public readonly StationController Stations;
    public double _clock = 0.0;
    public double _at = 0.0;
    public double _logT = 0.0;
    public long _step = 0;
    public bool _shot = false;
    public readonly DartList<string> _log = new DartList<string>();
    public Vector3 _eye;
    public Vector3 _look;
    public long? _base;
    public readonly DartList<long> _ids = new DartList<long>();
    public long _seed = 0;
    public string _species = "";

    public PostsProbe(WorldGame game, FarmController farm, BuildingController building, StationController stations)
    {
        this.Game = game;
        this.Farm = farm;
        this.Building = building;
        this.Stations = stations;
    }

    public long _lenera
    {
        get => _ids[0];
    }

    public long _hornoCarbon
    {
        get => _ids[1];
    }

    public long _hornoLingote
    {
        get => _ids[2];
    }

    public long _cofre
    {
        get => _ids[3];
    }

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
        if (_step >= 2 && _step < 7)
        {
            _logT += dt;
            if (_logT >= 10L)
            {
                _logT = 0.0;
                _progress();
            }
        }
        switch (_step)
        {
            case 0:
                var rider = Game.LocalState.Rider;
                if (_clock < 20L || Game.LocalState.Mounted || (rider.Mode != MotionMode.Grounded))
                {
                    return;
                }
                _found();
                break;
            case 1:
                if (t < 2L)
                {
                    return;
                }
                _hire();
                _overview();
                _step = 2L;
                _at = _clock;
                break;
            case 2:
                // Que caminen a sus puestos y la cadena arranque.
                if (t < 45L)
                {
                    return;
                }
                if (((Farm.ProbeTrip($"c:{_seed}") is { } t3_ ? t3_.Attending : default(bool?)) != true) && t < 90L)
                {
                    return;
                }
                _progress();
                _lookAt($"c:{_seed}", "criatura_horno");
                _shoot("criatura_horno", 3L);
                break;
            case 3:
                _afterShot(t, () =>
                {
                    _step = 4L;
                    _at = _clock;
                });
                break;
            case 4:
                // La leñadora tiene que estar leñando (parada en el tajo).
                if (t < 2L)
                {
                    return;
                }
                var h = _hand("Ilse");
                // Parada en el tajo (el viaje a la leñera ya «atiende» al salir).
                Vector3 at = (h is null) ? (Vector3)(null) : (Vector3)(((Vector3)(object)Farm.ProbeShown.Where(((Vector3 At, string Who) x) => x.Who == $"h:{h.Id}").Map((System.Func<(Vector3 At, string Who), Vector3>)(((Vector3 At, string Who) x) => x.At)).FirstOrNull));
                var post = (Building.State.Bases.GetN(_base) is { } t4_ ? t4_.Frame.ToWorld(1.9, 0.0) : default(Vector3));
                bool near = (at is not null) && (post is not null) && at.DistanceTo(post) < 0.6;
                if ((!near) && t < 60L)
                {
                    return;
                }
                _lookAt((h is null) ? "" : $"h:{h.Id}", "aldeano_hacha");
                _shoot("aldeano_hacha", 5L);
                break;
            case 5:
                _afterShot(t, () =>
                {
                    _overview();
                    _step = 6L;
                    _at = _clock;
                });
                break;
            case 6:
                if (t < 60L)
                {
                    return;
                }
                _progress();
                _chain();
                _shoot("cadena", 7L);
                break;
            case 7:
                _afterShot(t, _finish);
                break;
        }
    }

    // ── Pasos ──────────────────────────────────────────────────────────
    public void _found()
    {
        // En 3.ª persona (sin el hacha del viajero delante) y sin la
        // compañera de afuera tapando la vista.
        Game.Zoom(1.0);
        if ((CreatureController.Live is { } t5_ ? t5_.DebugCompanion : default(CreatureBody)) is not null)
        {
            CreatureController.Live.ToggleCompanion();
        }
        long? @base = _base = Building.PlaceForPhoto(_layout);
        if (@base is null)
        {
            _note(false, "fundar el taller", "no se pudo");
            _finish();
            return;
        }
        _ids.AddAll(DartList<long>.Generate(_layout.Length, (long i) => @base.Value + 1 + i));
        var chest = Building.State.Chests[_cofre];
        foreach (var it6_ in DartList<(string, long)>.Unmodifiable(new (string, long)[]
        {
            ("mena_hierro", 12L),
            ("hacha_cobre", 1L),
            ("madera", 3L),
        }))
        {
            var item = it6_.Item1;
            long n = it6_.Item2;
            if (chest is { } t7_) t7_.Add(item, n);
        }
        foreach (var it8_ in DartList<(long, string, long, long?)>.Of(new (long, string, long, long?)[]
        {
            (_lenera, "lena", 1L, 30L),
            (_hornoCarbon, "carbon", 1L, 10L),
            (_hornoLingote, "lingote_hierro", 6L, (long?)(null)),
        }))
        {
            long station = it8_.Item1;
            var recipe = it8_.Item2;
            long n = it8_.Item3;
            long? keep = it8_.Item4;
            Stations.RequestFromHelper(D.Build(new DartMap<string, object>(), l9_ =>
            {
                l9_["k"] = "est_pedir";
                l9_["i"] = station;
                l9_["r"] = recipe;
                l9_["n"] = n;
                if (keep is { } t10_) l9_["m"] = t10_;
            }));
        }
        // Una criatura de fuego que camina (no ave ni pez), chica: sin
        // forjar ni leñar, solo el horno.
        var cc = CreatureController.Live;
        var sp = ((SpeciesDef)(object)CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s) => s.Elements.Contains(CreatureElement.Fire) && (s.Plan != BodyPlan.Bird) && (s.Plan != BodyPlan.Fish) && (s.Plan != BodyPlan.Manta) && (s.Mount != MountKind.Air) && (!s.Aquatic)).FirstOrNull);
        if ((cc is null) || (sp is null))
        {
            _note(false, "criatura de fuego al establo", "no hay especie");
        }
        else
        {
            _seed = 4242L;
            _species = sp.Name;
            cc.Party.Stable.Add(new Companion(genome: CreatureGenome.Create(sp, _seed), name: sp.Name));
            Farm.ProbeTask(_seed, FarmJob.Smelt.EnumName);
            _note(true, "criatura de fuego al establo", $"#{sp.Number} {sp.Name} (tarea Fundir)");
        }
        _note(true, "taller con leñera, dos hornos, cofre y establo", ("cofre: 12 menas de hierro, hacha de cobre, 3 maderas; pedidos: " + "leña (mantener 30), carbón vegetal (mantener 10), 6 lingotes"));
        _step = 1L;
        _at = _clock;
    }

    public void _hire()
    {
        long @base = _base.Value;
        var a = Farm.ProbeHire(@base, "Ilse", HandTrade.Campo, 0x6f8a3cL, FarmJob.Chop.EnumName);
        var b = Farm.ProbeHire(@base, "Bruno", HandTrade.Herreria, 0x8a4a2cL, FarmJob.Smelt.EnumName);
        _note((a is not null) && (b is not null), "contratar leñadora y herrero", $"{((a is { } t11_ ? t11_.Name : default(string)) ?? "—")} ({D.S((a is { } t12_ ? t12_.Task_ : default(string)))}) · {((b is { } t13_ ? t13_.Name : default(string)) ?? "—")} ({D.S((b is { } t14_ ? t14_.Task_ : default(string)))})");
    }

    /// <summary>Lo que hay en el cofre, quién atiende y el hacha.</summary>
    public void _progress()
    {
        var c = Building.State.Chests[_cofre];
        string n(string id)
        {
            return $"{((c is { } t15_ ? t15_.Count(id) : default(long?)) ?? 0)}";
        }
        var s = Stations.State;
        string who(long id)
        {
            var q = s.Queues[id];
            if (q is null)
            {
                return "—";
            }
            var w = q.Workers.Join(",");
            return $"{(DartString.IsEmpty(w) ? "nadie" : w)}{(q.Flames.IsEmpty ? "" : " \ud83d\udd25")}";
        }
        var lq = s.Queues[_lenera];
        _note(true, $"t={D.Round(_clock)} s", ($"madera {n("madera")} · carbón {n("carbon")} · menas " + $"{n("mena_hierro")} · lingotes {n("lingote_hierro")} · hachas " + $"en cofre {n("hacha_cobre")} | leñera: {who(_lenera)}, hacha " + $"{((lq is { } t16_ ? t16_.Axe : default(string)) ?? "—")} ({((lq is { } t17_ ? ((long?)t17_.AxeLeft) : default(long?)) ?? 0)}) | horno carbón: " + $"{who(_hornoCarbon)} | horno lingotes: {who(_hornoLingote)}"));
    }

    public void _chain()
    {
        var c = Building.State.Chests[_cofre];
        long bars = (c is { } t18_ ? t18_.Count("lingote_hierro") : default(long?)) ?? 0;
        var q = Stations.State.Queues[_lenera];
        _note(bars > 0, "la cadena da lingotes", $"{bars} lingotes en el cofre");
        _note((q is { } t19_ ? ((bool?)t19_.HasAxe) : default(bool?)) ?? false, "la leñera tomó el hacha del cofre", $"{((q is { } t20_ ? t20_.Axe : default(string)) ?? "sin hacha")} · le quedan {((q is { } t21_ ? ((long?)t21_.AxeLeft) : default(long?)) ?? 0)}");
    }

    // ── Cámara ─────────────────────────────────────────────────────────
    public FarmHand _hand(string name)
    {
        return ((FarmHand)(object)Farm.HandsShown.Where(((Vector3 At, FarmHand H) s) => s.H.Name == name).Map((System.Func<(Vector3 At, FarmHand H), FarmHand>)(((Vector3 At, FarmHand H) s) => s.H)).FirstOrNull);
    }

    /// <summary>El taller entero, de frente y un poco alto.</summary>
    public void _overview()
    {
        var b = Building.State.Bases.GetN(_base);
        if (b is null)
        {
            return;
        }
        var up = b.Frame.Up;
        var center = b.Frame.ToWorld(1.2, 0.0);
        // El viajero y la compañera que lo sigue, lejos del cuadro.
        _put(b.Frame.ToWorld(1.0, -9.0));
        _eye = b.Frame.ToWorld(1.2, 4.0) + (up * 2.2);
        _look = center + (up * 0.1);
    }

    /// <summary>La cámara a [who] (`c:&lt;semilla&gt;` o `h:&lt;id&gt;`) y anota dónde está.</summary>
    public void _lookAt(string who, string what)
    {
        var b = Building.State.Bases.GetN(_base);
        if (b is null)
        {
            return;
        }
        var at = ((Vector3)(object)Farm.ProbeShown.Where(((Vector3 At, string Who) s) => s.Who == who).Map((System.Func<(Vector3 At, string Who), Vector3>)(((Vector3 At, string Who) s) => s.At)).FirstOrNull);
        (bool Attending, long Station)? trip = Farm.ProbeTrip(who);
        var up = b.Frame.Up;
        var target = at ?? b.Center;
        // De frente (del lado del viajero), un poco de costado y alto.
        var toMe = b.Frame.ToWorld(0.0, 3.2) - target;
        toMe.Sub(up * toMe.Dot(up));
        if (toMe.Length2 < 1e-6)
        {
            toMe.SetFrom(b.Frame.North);
        }
        toMe.Normalize();
        var side = up.Cross(toMe);
        side.Normalize();
        _eye = target + (toMe * 1.15) + (side * 0.35) + (up * 0.6);
        _look = target + (up * 0.12);
        var names = new DartMap<long, string>
        {
            { _lenera, "leñera" },
            { _hornoCarbon, "horno de carbón" },
            { _hornoLingote, "horno de lingotes" },
        };
        _note((at is not null) && ((trip is { } t22_ ? t22_.Attending : default(bool?)) ?? false), what, (at is null) ? $"{who} no se ve" : ($"{(DartString.StartsWith(who, "c:") ? _species : who)} · " + $"{((trip is null) ? "sin puesto" : $"{D.S((object)names[trip.Value.Station] ?? trip.Value.Station)} · {(trip.Value.Attending ? "atiende" : "de camino")}")}"));
    }

    // ── Vistas y registro ──────────────────────────────────────────────
    public void _shoot(string name, long next)
    {
        _write("estado.txt", name);
        _shot = true;
        _step = next;
        _at = _clock;
    }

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
        _log.Insert(0L, $"Prueba de puestos: {_log.Length - bad} bien, {bad} fallas");
        _write("puestos.txt", $"{_log.Join("\n")}\n");
        _write("estado.txt", "fin");
        _step = 99L;
    }

    public void _note(bool ok, string what, string detail)
    {
        _log.Add($"{(ok ? "BIEN " : "FALLA")}  {what}  ·  {detail}");
        _write("puestos.txt", $"{_log.Join("\n")}\n");
    }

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
