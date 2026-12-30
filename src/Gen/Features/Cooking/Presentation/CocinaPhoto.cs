// Traducido de features/cooking/presentation/cocina_photo.dart.
#nullable disable
namespace Worldloom.Features.Cooking.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// `--foto-cocina &lt;carpeta&gt;` (`pesca_y_cocina.md` §6.7): con `--prueba`,
/// en un llano pone una fogata y cocina con las mismas entradas del
/// jugador (clic, E y rueda): una trucha en el palo, de cruda a en su
/// punto (y la saca fina), una carne que se deja quemar, la olla con la
/// sopa (echa de a uno, revuelve, vapor) y, montado, le da el plato fino a
/// la montura con el efecto en el HUD. Cada vista va a `estado.txt` (el
/// script de afuera saca la foto) y lo medido, con los FPS, a
/// `medidas.txt`.
/// </summary>
public partial class CocinaPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string On;
    public readonly string Dir;
    public double _clock = 0.0;
    public double _at = 0.0;
    public double _turnAt = 0.0;
    public double _wait = 0.0;
    public double _waitLog = 0.0;
    public long _phase = 0;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _spot;
    public Vector3 _dir;
    public Vector3 _fireAt;
    public PlacedRecord _fire;
    public System.Action<double> _hook;
    public readonly DartList<double> _fps = new DartList<double>();
    public readonly DartSet<string> _shots = new DartSet<string>();
    public long _drops = 0;
    // ── El plato a la montura (§6.5) ──
    public double _summonAt = 0.0;

    public struct CtorPrivate { }
    public CocinaPhoto(CtorPrivate _, string dir)
    {
        this.Dir = dir;
    }

    public static void Start()
    {
        var d = On;
        if (d is null)
        {
            return;
        }
        var run = new CocinaPhoto(default(CocinaPhoto.CtorPrivate), d);
        var last = DartDateTime.Now();
        DartTimer.Periodic(new DartDuration(milliseconds: 16L), (DartTimer t) =>
        {
            var now = DartDateTime.Now();
            double dt = now.Difference(last).InMicroseconds / 1e6;
            last = now;
            if (!run._tick(D.Clamp((double)dt, 0.0, 0.1)))
            {
                t.Cancel();
            }
        });
    }

    public bool _tick(double dt)
    {
        _wait += dt;
        var camp = CampController.Live;
        var wild = WildController.Live;
        if ((camp is null) || (wild is null))
        {
            return _waiting("sin campamento");
        }
        var game = camp.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return _waiting("sombreadores sin cargar");
        }
        _clock += dt;
        if ((_hook is null) || (!D.Identical(game.OnBuildFrame, _hook)))
        {
            System.Action<double> previous = game.OnBuildFrame;
            _hook = (double dt2) =>
            {
                if (previous is { } t1_) t1_(dt2);
                if (_eye is not null)
                {
                    game.FollowOverride(_eye, D.Also((_look - _eye), o2_ => { o2_.Normalize(); }), 1.0);
                }
                else
                {
                    game.FollowOverride(null, null, 0.0);
                }
            };
            game.OnBuildFrame = _hook;
        }
        _fps.Add(D.R(game.Fps.Value));
        if (_fps.Length > 90)
        {
            _fps.RemoveAt(0L);
        }
        var w = game.FlightWorld;
        var r = game.LocalState.Rider;
        var cook = wild.Cooking;
        double t = _clock - _at;
        switch (_phase)
        {
            case 0:
                if (_clock < 12L)
                {
                    return true;
                }
                if (game.LocalState.Mounted)
                {
                    return _waiting("montado en el ave");
                }
                (Vector3, Vector3)? flat = _flatSpot(w, r.Position);
                if (flat is null)
                {
                    return _fail("Sin llano a < 600 u.");
                }
                _spot = flat.Value.Item1;
                _dir = flat.Value.Item2;
                var up = _spot.Normalized();
                var f = (_spot + (_tangentTo(up, _dir) * 0.3)).Normalized();
                _fireAt = f * w.SurfaceRadius(f);
                camp.PlaceForProbe(Items.Fogata, _fireAt);
                var inv = camp.Inventory;
                foreach (var it3_ in DartList<(string, long)>.Of(new (string, long)[]
                {
                    ("pez_trucha", 3L),
                    ("pez_sardina", 2L),
                    (Items.Carne, 2L),
                    (Items.Palo, 4L),
                    (Items.Hoja, 3L),
                    (Items.Olla, 1L),
                }))
                {
                    var id = it3_.Item1;
                    long n = it3_.Item2;
                    inv.Add(id, n);
                }
                _next(1L);
                break;
            case 1:
                _stand(w, r, _spot);
                if (_fire is null)
                {
                    foreach (var p in camp.Placed)
                    {
                        if ((p.Type == Items.Fogata) && p.Position.DistanceTo(_fireAt) < 0.05)
                        {
                            _fire = p;
                        }
                    }
                    if (_fire is null)
                    {
                        if (t > 5L)
                        {
                            return _fail("No apareció la fogata.");
                        }
                        return true;
                    }
                }
                _frameSkewer(r);
                if (t < 2L)
                {
                    return true;
                }
                _hold(camp, "pez_trucha");
                camp.Use();
                var sk = cook.SkewerAt(_fire.Id);
                if (sk is null)
                {
                    return _fail(("El clic con la trucha no la puso al fuego " + $"(aviso «{D.S(((string)(object)camp.Prompt.Value))}»)."));
                }
                _log($"Ensartada: {sk.Dish.Name}; aviso «{D.S(((string)(object)camp.Prompt.Value))}».");
                _next(2L);
                break;
            case 2:
                // Sin girar: el lado de abajo se dora, el de arriba sigue crudo.
                _stand(w, r, _spot);
                _frameSkewer(r);
                var sk2 = cook.SkewerAt(_fire.Id);
                if (t > 0.8)
                {
                    _shot("brocheta_0_cruda", sk2);
                }
                if (t < 3.0)
                {
                    return true;
                }
                // Media vuelta: el lado que se doró mira a la cámara.
                cook.Interact();
                cook.Interact();
                _next(3L);
                break;
            case 3:
                _stand(w, r, _spot);
                _frameSkewer(r);
                var sk3 = cook.SkewerAt(_fire.Id);
                if (t > 1.2 && (!_shots.Contains("brocheta_1_un_lado")))
                {
                    _shot("brocheta_1_un_lado", sk3);
                    _turnAt = _clock;
                }
                if (t < 1.5)
                {
                    return true;
                }
                // Ahora la gira parejo con la rueda (como el jugador).
                if (_clock - _turnAt > 1.2)
                {
                    _turnAt = _clock;
                    // Dos pasos de rueda: un cuarto de vuelta.
                    camp.Wheel(2.0);
                }
                if (sk3.Doneness == Doneness.Golden)
                {
                    _shot("brocheta_2_dorandose", sk3);
                }
                if (sk3.Grade == DishGrade.Fine)
                {
                    _shot("brocheta_3_en_su_punto", sk3);
                    _next(4L);
                }
                if (t > 60L)
                {
                    return _fail("No llegó al punto en 60 s.");
                }
                break;
            case 4:
                _stand(w, r, _spot);
                _frameSkewer(r);
                if (t < 0.7)
                {
                    return true;
                }
                long before = camp.Inventory.Count("pescado_asado_fino");
                camp.Use();
                long got = camp.Inventory.Count("pescado_asado_fino") - before;
                _log($"Sacada con clic: pescado asado fino +{got}.");
                if (got != 1)
                {
                    return _fail("No salió fina.");
                }
                _hold(camp, Items.Carne);
                camp.Use();
                _next(5L);
                break;
            case 5:
                // La carne: se gira pero se deja de más hasta quemarse.
                _stand(w, r, _spot);
                _frameSkewer(r);
                var sk4 = cook.SkewerAt(_fire.Id);
                if (sk4 is null)
                {
                    return _fail("No se ensartó la carne.");
                }
                if (_clock - _turnAt > 1.2)
                {
                    _turnAt = _clock;
                    cook.Interact();
                }
                if (sk4.Least >= Skewer.BurntAt + 0.1)
                {
                    _shot("brocheta_4_quemada", sk4);
                    _next(6L);
                }
                if (t > 90L)
                {
                    return _fail("No se quemó en 90 s.");
                }
                break;
            case 6:
                _stand(w, r, _spot);
                _frameSkewer(r);
                if (t < 1.2)
                {
                    return true;
                }
                camp.Use();
                _log(("Sacada: brocheta quemada " + $"{camp.Inventory.Count("brocheta_quemado")}."));
                _hold(camp, Items.Olla);
                camp.Use();
                if (cook.PotAt(_fire.Id) is null)
                {
                    return _fail($"No se colgó la olla (aviso «{D.S(((string)(object)camp.Prompt.Value))}»).");
                }
                _drops = 0L;
                _turnAt = _clock;
                _next(7L);
                break;
            case 7:
                // Echa de a uno: trucha, sardina, hoja, hoja.
                _stand(w, r, _spot);
                _framePot(r);
                var items = DartList<string>.Unmodifiable(new string[] { "pez_trucha", "pez_sardina", Items.Hoja, Items.Hoja });
                if (_drops < items.Length && _clock - _turnAt > 1.4)
                {
                    _turnAt = _clock;
                    _hold(camp, items[_drops]);
                    camp.Use();
                    _drops++;
                    if (_drops == 2)
                    {
                        _at = _clock;
                    }
                }
                if ((_drops == 2) && t > 0.22 && t < 0.4)
                {
                    _shot("olla_0_echando");
                }
                var pot = cook.PotAt(_fire.Id);
                if ((_drops == items.Length) && (pot.Added.Length == items.Length))
                {
                    _log($"En la olla: {pot.Added.Join(", ")} → {D.S((pot.Recipe is { } t4_ ? t4_.Name : default(string)))}.");
                    _hold(camp, Items.Palo);
                    _next(8L);
                }
                if (t > 20L && _drops < 2)
                {
                    return _fail("No echó a la olla.");
                }
                break;
            case 8:
                _stand(w, r, _spot);
                _framePot(r);
                var pot2 = cook.PotAt(_fire.Id);
                if (_clock - _turnAt > 2L)
                {
                    _turnAt = _clock;
                    camp.Wheel(1.0);
                }
                if (pot2.Cook > 0.3)
                {
                    _shot("olla_1_calentando");
                }
                if (pot2.Cook > 1.05)
                {
                    _shot("olla_2_vapor");
                    _log(($"Olla: cocción {D.ToStringAsFixed(pot2.Cook, 2L)}, pegado " + $"{D.ToStringAsFixed(pot2.Stuck, 2L)}, vapor " + $"{D.ToStringAsFixed(pot2.Steam, 2L)}, punto {pot2.Grade.EnumName}."));
                    _next(9L);
                }
                if (t > 60L)
                {
                    return _fail("La olla no hirvió en 60 s.");
                }
                break;
            case 9:
                _stand(w, r, _spot);
                _framePot(r);
                if (t < 1.2)
                {
                    return true;
                }
                _hold(camp, Items.Palo);
                camp.Use();
                _log(($"Servida: sopa fina {camp.Inventory.Count("sopa_pescador_fino")}, " + $"normal {camp.Inventory.Count("sopa_pescador")}."));
                _eye = null;
                _next(10L);
                break;
            default:
                return _mount(camp, wild, game, w, r);
        }
        return true;
    }

    public bool _mount(CampController camp, WildController wild, WorldGame game, FlightWorld w, FlightState r)
    {
        var cc = CreatureController.Live;
        if (cc is null)
        {
            return _fail("Sin criaturas.");
        }
        double t = _clock - _at;
        switch (_phase)
        {
            case 10:
                if (t < 1L)
                {
                    return true;
                }
                var sp = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => (s.Mount == MountKind.Land) && (s.Plan == BodyPlan.Quadruped) && s.MaxSize > 0.8);
                _log($"Montura: #{sp.Number} {sp.Name}.");
                cc.Party.Add(new Companion(genome: CreatureGenome.Create(sp, 1L), name: sp.Name));
                cc.DebugSummon(cc.Party.Party.Length - 1);
                _summonAt = t;
                _next(11L);
                break;
            case 11:
                if (cc.DebugCompanion is null)
                {
                    if (t > 12L)
                    {
                        return _fail("No salió la montura.");
                    }
                    if (t - _summonAt > 3L)
                    {
                        _summonAt = t;
                        cc.DebugSummon(cc.Party.Party.Length - 1);
                    }
                    return true;
                }
                if (t < 3L)
                {
                    return true;
                }
                cc.DebugMount();
                if (!cc.Riding)
                {
                    return _fail("No se pudo montar.");
                }
                _next(12L);
                break;
            case 12:
                if (t < 2.5)
                {
                    return true;
                }
                var fine = Dishes.ById("guiso_cazador").FineId;
                // La mochila de prueba viene llena: se hace lugar con lo que
                // sobró de cocinar.
                var inv = camp.Inventory;
                foreach (var id in DartList<string>.Of(new string[] { Items.Palo, Items.Hoja, "brocheta_quemado" }))
                {
                    if (inv.RoomFor(fine) > 0)
                    {
                        break;
                    }
                    inv.Remove(id, inv.Count(id));
                }
                inv.Add(fine, 1L);
                _hold(camp, fine);
                long before = game.CreatureMeals.Mount.Active.Length;
                _log(($"Antes de dar: mano {D.S((camp.InHand is { } t5_ ? t5_.Id : default(string)))}, montado ave " + $"{D.S(game.LocalState.Mounted)}, criatura {D.S(game.OnCreature)}, " + $"campo ocupado {D.S(camp.Busy)}."));
                camp.Use();
                _log($"Avisos: {((DartList<string>)(object)camp.Toasts.Value).Join(" | ")}.");
                var m = game.CreatureMeals;
                _log(($"Plato a la montura: {m.Mount.Active.Length - before} efectos; " + $"estamina +{D.Round((m.MountStaminaBonus * 100L))} %, aguante " + $"+{D.Round((m.Mount.Endurance * 100L))} %, rapidez ×" + $"{D.ToStringAsFixed(m.MountSpeedScale, 2L)}."));
                if (m.MountStaminaBonus <= 0L)
                {
                    return _fail("La montura no lo comió.");
                }
                _next(13L);
                break;
            case 13:
                if (t > 0.6)
                {
                    _shot("montura_plato_y_buff");
                }
                if (t < 2.5)
                {
                    return true;
                }
                // Que se vea la carrera con el buff: sale al trote con boost.
                game.DebugWalk = r.Forward.Clone();
                game.DebugBoost = true;
                _next(14L);
                break;
            case 14:
                if (t > 3L)
                {
                    _shot("montura_corre_con_buff");
                    _log($"Corre montada con el buff: {D.ToStringAsFixed(System.Math.Abs(r.Speed), 2L)} u/s.");
                    game.DebugWalk = null;
                    game.DebugBoost = false;
                    _write("estado.txt", "fin");
                    _log("Fin.");
                    return false;
                }
                break;
        }
        return true;
    }

    /// <summary>Como en 1.ª persona, un poco de lado: se ve la pieza y el fuego.</summary>
    public void _frameSkewer(FlightState r)
    {
        var up = _fireAt.Normalized();
        var fw = _tangentTo(up, _dir);
        var side = up.Cross(fw);
        side.Normalize();
        _look = _fireAt + (up * 0.065);
        _eye = _fireAt - (fw * 0.16) + (side * 0.09) + (up * 0.12);
    }

    public void _framePot(FlightState r)
    {
        var up = _fireAt.Normalized();
        var fw = _tangentTo(up, _dir);
        var side = up.Cross(fw);
        side.Normalize();
        _look = _fireAt + (up * 0.06);
        _eye = _fireAt - (fw * 0.2) + (side * 0.06) + (up * 0.17);
    }

    public void _hold(CampController camp, string id)
    {
        long? slot = camp.Inventory.BringToBar(id, swapWith: () => D.L(camp.Selected.Value));
        if (slot is not null)
        {
            camp.Select(slot.Value);
        }
    }

    public void _stand(FlightWorld w, FlightState r, Vector3 at)
    {
        var up = at.Normalized();
        var o6_ = r;
        o6_.Position = up * (w.SurfaceRadius(up) + 0.12);
        o6_.Forward = _tangentTo(up, _dir);
        o6_.Speed = 0.0;
        o6_.Mode = MotionMode.Grounded;
        o6_.InWater = false;
    }

    public static Vector3 _tangentTo(Vector3 up, Vector3 dir)
    {
        var o7_ = (dir - (up * dir.Dot(up)));
        o7_.Normalize();
        return o7_;
    }

    public (Vector3, Vector3)? _flatSpot(FlightWorld w, Vector3 from)
    {
        var up0 = from.Normalized();
        var t0 = _tangent(up0);
        var b0 = up0.Cross(t0);
        b0.Normalize();
        for (double rad = 0.0; rad < 600L; rad += 8L)
        {
            long n = System.Math.Max(1L, D.Ceil(((2L * System.Math.PI * rad) / 8L)));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var p = from + (t0 * (rad * System.Math.Cos(a))) + (b0 * (rad * System.Math.Sin(a)));
                var up = p.Normalized();
                if (w.IsWater(up))
                {
                    continue;
                }
                double h0 = w.SurfaceRadius(up);
                if (w.ObstaclePush(up * (h0 + 0.12), 1.5) is not null)
                {
                    continue;
                }
                var t = _tangent(up);
                var b = up.Cross(t);
                b.Normalize();
                for (long j = 0; j < 8; j++)
                {
                    double c = (2L * System.Math.PI * j) / 8L;
                    var dir = (t * System.Math.Cos(c)) + (b * System.Math.Sin(c));
                    var side = up.Cross(dir);
                    side.Normalize();
                    double worst = 0.0;
                    for (double x = -8.0; x <= 8L && worst <= 0.3; x += 2L)
                    {
                        foreach (double y in DartList<double>.Of(new double[] { -4.0, 0.0, 4.0 }))
                        {
                            var q = ((up * h0) + (dir * x) + (side * y)).Normalized();
                            worst = w.IsWater(q) ? 99.0 : System.Math.Max(worst, System.Math.Abs((w.SurfaceRadius(q) - h0)));
                        }
                    }
                    if (worst <= 0.3)
                    {
                        return (up * h0, dir);
                    }
                }
            }
        }
        return null;
    }

    public static Vector3 _tangent(Vector3 up)
    {
        var o8_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o8_.Normalize();
        return o8_;
    }

    public void _next(long phase)
    {
        _phase = phase;
        _at = _clock;
    }

    public double _meanFps
    {
        get => _fps.IsEmpty ? 0.0 : _fps.Reduce((double a, double b) => a + b) / _fps.Length;
    }

    public void _shot(string name, Skewer sk = null)
    {
        if (!_shots.Add(name))
        {
            return;
        }
        _write("estado.txt", name);
        var cam = (CampController.Live is { } t9_ ? t9_.Game : default(WorldGame));
        string extra = (sk is null) ? "" : ($" · caras {D.Build(new DartList<string>(), l10_ =>
        {
            foreach (double c in sk.Cook)
            {
                l10_.Add(D.ToStringAsFixed(c, 2L));
            }
        }).Join(" ")}" + $" · {SkewerLib.DonenessLabel(sk.Doneness)} · {sk.Grade.EnumName}");
        _log(($"{name} · {D.ToStringAsFixed(_meanFps, 0L)} FPS (ahora " + $"{D.S((cam is { } t11_ ? D.ToStringAsFixed(D.R(t11_.Fps.Value), 0L) : default(string)))}){extra} · aviso " + $"«{D.S((CampController.Live is { } t12_ ? ((string)(object)t12_.Prompt.Value) : default(string)))}»"));
    }

    public bool _waiting(string why)
    {
        if (_wait - _waitLog >= 10L)
        {
            _waitLog = _wait;
            _log($"Esperando ({D.ToStringAsFixed(_wait, 0L)} s): {why}.");
        }
        if (_wait > 240L)
        {
            return _fail($"Esperó 240 s: {why}.");
        }
        return true;
    }

    public bool _fail(string why)
    {
        _log(why);
        _write("estado.txt", "fin");
        if (CampController.Live is { } t13_) t13_.Game.FollowOverride(null, null, 0.0);
        return false;
    }

    public void _log(string text)
    {
        _write("medidas.txt", $"{text}\n", append: true);
    }

    public void _write(string file, string text, bool append = false)
    {
        try
        {
            new DartFile($"{Dir}{DartPlatform.PathSeparator}{file}").WriteAsStringSync(text, mode: append ? DartFileMode.Append : DartFileMode.Write);
        }
        catch (DartFileSystemException)
        {
        }
    }
}
