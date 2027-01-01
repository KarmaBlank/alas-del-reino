// Traducido de features/combat/presentation/comida_clic_photo.dart.
#nullable disable
namespace Worldloom.Features.Combat.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// `--foto-comida-clic &lt;carpeta&gt;` (`criaturas.md` §17.10.4): el clic con
/// comida en la mano y una salvaje al lado, por el camino de verdad de la
/// página (combate y, si no lo toma, lo de la mano). Primero bayas a una
/// de tierra en un llano; después un pez a una acuática, nadando a su
/// lado. Mide la confianza antes y después, que no empiece una pelea y
/// que se gaste una. Cada vista va a `estado.txt` y lo medido a
/// `medidas.txt`.
/// </summary>
public partial class ComidaClicPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string On;
    /// <summary>La de tierra: el Colafarol (#13), curiosa, le encantan las bayas.</summary>
    public const long LandSpecies = 13;
    /// <summary>El pez que se le da a la acuática (el objeto, `pez_trucha`).</summary>
    public static readonly string Fish = ((FishDef)(object)FishCatalog.All.First).ItemId;
    public readonly string Dir;
    public double _clock = 0.0;
    public double _at = 0.0;
    public double _wait = 0.0;
    public double _waitLog = 0.0;
    public long _phase = 0;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _spot;
    public Vector3 _dir;
    public System.Action<double> _hook;
    public string _key;
    public double _before = 0.0;
    public long _countBefore = 0;
    public long _ok = 0;
    public string _lastShot;

    public struct CtorPrivate { }
    public ComidaClicPhoto(CtorPrivate _, string dir)
    {
        this.Dir = dir;
    }

    /// <summary>Arranca el recorrido con su propio reloj.</summary>
    public static void Start()
    {
        var d = On;
        if (d is null)
        {
            return;
        }
        var run = new ComidaClicPhoto(default(ComidaClicPhoto.CtorPrivate), d);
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
        var cc = CreatureController.Live;
        var camp = CampController.Live;
        var combat = CombatController.Live;
        if ((cc is null) || (camp is null) || (combat is null))
        {
            return _waiting("sin controladores");
        }
        var game = cc.Game;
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
            };
            game.OnBuildFrame = _hook;
        }
        var w = game.FlightWorld;
        var r = game.LocalState.Rider;
        var key = _key;
        (Vector3 Center, double Gap, bool Tamed, double Trust)? wild = (key is null) ? ((Vector3 Center, double Gap, bool Tamed, double Trust)?)(null) : ((Vector3 Center, double Gap, bool Tamed, double Trust)?)(cc.DebugWild(key));
        if ((key is not null) && (wild is null))
        {
            return _fail("La salvaje se fue.");
        }
        if (wild is not null)
        {
            _frame(r, wild.Value.Center, water: _phase >= 10);
        }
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
                if (game.FirstPersonAmount > 0.01)
                {
                    game.Zoom(40.0);
                    return true;
                }
                (Vector3, Vector3)? flat = _flatSpot(w, r.Position);
                if (flat is null)
                {
                    return _fail("Sin llano a < 600 u.");
                }
                _spot = flat.Value.Item1;
                _dir = flat.Value.Item2;
                _stand(w, r, _spot, _dir);
                _phase = 1L;
                _at = _clock;
                break;
            case 1:
                _stand(w, r, _spot, _dir);
                if (_clock - _at < 2L)
                {
                    return true;
                }
                // Ya vio el aviso: que no tape los corazones.
                cc.Codex.TameIntroSeen = true;
                var sp = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Number == LandSpecies);
                var at = (_spot + (_dir * 2.2)).Normalized();
                _key = cc.DebugSpawnWild(sp, at * w.SurfaceRadius(at), seed: 1414L);
                cc.DebugSetTrust(_key, 0.0);
                _hold(camp, Items.Baya);
                _log(($"Tierra: {sp.Name} (#{sp.Number}, le encantan las " + $"{sp.Favorite.EnumName}) delante; bayas en la mano, a pie."));
                _phase = 2L;
                _at = _clock;
                break;
            case 2:
                _stand(w, r, _spot, _dir);
                if (!_ate && _clock - _at > 1.5)
                {
                    // El clic es para uno: a ella no le llega nada.
                    _ate = true;
                    _before = cc.DebugWild(key).Value.Trust;
                    _countBefore = camp.Inventory.Count(Items.Baya);
                    if (!combat.Use()) camp.Use();
                }
                if (_ate && !_told && _clock - _at > 5)
                {
                    _told = true;
                    _log($"El clic: bayas {_countBefore} → {camp.Inventory.Count(Items.Baya)}, su confianza {D.ToStringAsFixed(_before, 1L)} → {D.ToStringAsFixed(cc.DebugWild(key).Value.Trust, 1L)}.");
                }
                if (_clock - _at > 5.5)
                {
                    _shot("01_bayas_antes");
                }
                if (_clock - _at < 6.5)
                {
                    return true;
                }
                _click(cc, camp, combat, key, Items.Baya, "Bayas a pie");
                _phase = 3L;
                _at = _clock;
                break;
            case 3:
                _stand(w, r, _spot, _dir);
                if (_clock - _at > 0.6)
                {
                    _shot("02_bayas_le_encanta");
                }
                if (_clock - _at < 2.5)
                {
                    return true;
                }
                _after(cc, combat, key);
                _shot("03_bayas_corazon");
                // La de tierra se queda en el llano; el pez va a la acuática,
                // la más cercana.
                _key = null;
                _phase = 9L;
                _at = _clock;
                break;
            case 9:
                // Agua honda cerca: la acuática a media agua, el viajero nadando.
                if (_clock - _at < 1.5)
                {
                    return true;
                }
                var deep = _deepWater(w, r.Position, 3.0);
                if (deep is null)
                {
                    return _fail("Sin agua honda a < 1500 u.");
                }
                var sp2 = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Aquatic && (s.Favorite == Food.Fish));
                var up = deep.Normalized();
                _dir = _tangent(up);
                _spot = up * (w.SurfaceRadius(up) + 0.12);
                _float(r, w);
                var away = (deep + (_dir * 3.2)).Normalized();
                double floor = w.FloorRadius(away);
                double surf = w.SurfaceRadius(away);
                double depth = System.Math.Min(1.2, 0.5 * (surf - floor));
                _key = cc.DebugSpawnWild(sp2, away * (surf - depth), seed: 1515L);
                cc.DebugSetTrust(_key, 0.0);
                _hold(camp, Fish);
                _log(($"Agua: {sp2.Name} (#{sp2.Number}, acuática, le encantan los " + $"{sp2.Favorite.EnumName}) a {D.ToStringAsFixed(depth, 1L)} u bajo el " + "agua; un pez en la mano, nadando."));
                _phase = 10L;
                _at = _clock;
                break;
            case 10:
                _float(r, w);
                if (_clock - _at > 3L)
                {
                    _shot("04_pez_antes");
                }
                if (_clock - _at < 4L)
                {
                    return true;
                }
                _log(($"Nadando: afloat {D.S(r.Afloat)}, en el agua {D.S(r.InWater)}, " + $"a {D.ToStringAsFixed(wild.Value.Gap, 1L)} u de ella."));
                _click(cc, camp, combat, key, Fish, "Pez nadando");
                _phase = 11L;
                _at = _clock;
                break;
            case 11:
                _float(r, w);
                if (_clock - _at > 0.6)
                {
                    _shot("05_pez_le_encanta");
                }
                if (_clock - _at < 2.5)
                {
                    return true;
                }
                _after(cc, combat, key);
                _shot("06_pez_corazon");
                _phase = 12L;
                _at = _clock;
                break;
            case 12:
                _float(r, w);
                if (_clock - _at < 1.5)
                {
                    return true;
                }
                _log((_ok == 2) ? "Fin: las dos subieron." : $"Fin: subieron {_ok} de 2.");
                _write("estado.txt", "fin");
                return false;
        }
        return true;
    }

    bool _ate, _told;

    /// <summary>La E sobre la criatura con comida en la mano.</summary>
    public void _click(CreatureController cc, CampController camp, CombatController combat, string key, string item, string what)
    {
        _before = cc.DebugWild(key).Value.Trust;
        _countBefore = camp.Inventory.Count(item);
        bool fight = combat.Busy;
        // La E (`criaturas.md` §17.10.11): la oferta que tiene esa criatura.
        var offer = System.Linq.Enumerable.FirstOrDefault(cc._foodOffers(), o => Equals(o.Key, $"comida:{key}"));
        _log($"{what}: {(offer is null ? "NO se ofrece la E (mal)" : offer.Label)}.");
        offer?.Act();
        _log(($"{what}: pelea {(fight ? "SÍ (mal)" : "no")}; " + $"confianza {D.ToStringAsFixed(_before, 1L)} → " + $"{D.ToStringAsFixed(cc.DebugWild(key).Value.Trust, 1L)}; " + $"{((item == Items.Baya) ? "bayas" : "peces")} " + $"{_countBefore} → {camp.Inventory.Count(item)}."));
    }

    public void _after(CreatureController cc, CombatController combat, string key)
    {
        (Vector3 Center, double Gap, bool Tamed, double Trust) l = cc.DebugWild(key).Value;
        bool up = l.Trust > _before;
        if (up && (!combat.Busy))
        {
            _ok++;
        }
        _log(($"  2,5 s después: confianza {D.ToStringAsFixed(l.Trust, 1L)} " + $"({D.Floor((l.Trust / 20L))} ♥), pelea {(combat.Busy ? "SÍ" : "no")}."));
    }

    /// <summary>[item] en la última casilla de la barra, elegida.</summary>
    public void _hold(CampController camp, string item)
    {
        const long slot = 7;
        camp.Inventory.Slots[slot] = new ItemStack(item, 6L);
        camp.Select(slot);
    }

    /// <summary>Cámara de lado: el viajero y la salvaje, los dos en el cuadro.</summary>
    public void _frame(FlightState r, Vector3 wild, bool water = false)
    {
        var mid = (r.Position + wild) * 0.5;
        var up = mid.Normalized();
        var along = wild - r.Position;
        along = along - (up * along.Dot(up));
        double span = System.Math.Max(2.5, along.Length);
        var dir = along.Normalized();
        var side = up.Cross(dir);
        side.Normalize();
        if (water)
        {
            // Por detrás del hombro: la acuática y sus corazones al centro.
            _eye = r.Position - (dir * 2.6) + (side * 1.2) + (up * 1.5);
            _look = wild + (up * 0.6);
            return;
        }
        _eye = mid + (side * (1.8 + 0.9 * span)) + (up * 1.4);
        _look = mid + (up * 0.5);
    }

    public void _stand(FlightWorld w, FlightState r, Vector3 at, Vector3 dir)
    {
        var up = at.Normalized();
        var f = dir - (up * dir.Dot(up));
        var o3_ = r;
        o3_.Position = up * (w.SurfaceRadius(up) + 0.3);
        o3_.Forward = f.Normalized();
        o3_.Speed = 0.0;
        o3_.Mode = MotionMode.Grounded;
        o3_.InWater = false;
    }

    /// <summary>Flota quieto sobre el agua en [_spot], mirando a [_dir].</summary>
    public void _float(FlightState r, FlightWorld w)
    {
        var up = _spot.Normalized();
        r.Position.SetFrom(up * (w.SurfaceRadius(up) + 0.12));
        var f = _dir - (up * _dir.Dot(up));
        if (f.Length2 > 1e-8)
        {
            r.Forward = f.Normalized();
        }
        var o4_ = r;
        o4_.Speed = 0.0;
        o4_.Mode = MotionMode.Grounded;
    }

    /// <summary>Un llano cerca de [from]: 14 u sin agua y con la tierra a ±0,3 u.</summary>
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
                    for (double x = -8.0; x <= 14L && worst <= 0.3; x += 2L)
                    {
                        foreach (double y in DartList<double>.Of(new double[] { -6.0, 0.0, 6.0 }))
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

    /// <summary>El punto de agua con ≥ [depth] u de hondo más cerca de [from].</summary>
    public Vector3 _deepWater(FlightWorld w, Vector3 from, double depth)
    {
        var up = from.Normalized();
        var t = _tangent(up);
        var b = up.Cross(t);
        b.Normalize();
        for (double r = 0.0; r < 1500L; r += 12L)
        {
            long n = System.Math.Max(1L, D.Ceil(((2L * System.Math.PI * r) / 12L)));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var p = (from + (t * (r * System.Math.Cos(a))) + (b * (r * System.Math.Sin(a)))).Normalized();
                if (!w.IsWater(p))
                {
                    continue;
                }
                if (w.SurfaceRadius(p) - w.FloorRadius(p) < depth)
                {
                    continue;
                }
                bool open = true;
                foreach (var o in DartList<Vector3>.Of(new Vector3[] { t, -t, b, -b }))
                {
                    var p2 = ((p * w.SurfaceRadius(p)) + (o * 8.0)).Normalized();
                    if ((!w.IsWater(p2)) || w.SurfaceRadius(p2) - w.FloorRadius(p2) < depth * 0.7)
                    {
                        open = false;
                        break;
                    }
                }
                if (open)
                {
                    return p * w.SurfaceRadius(p);
                }
            }
        }
        return null;
    }

    public static Vector3 _tangent(Vector3 up)
    {
        var o5_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o5_.Normalize();
        return o5_;
    }

    public bool _waiting(string why)
    {
        if (_wait - _waitLog >= 10L)
        {
            _waitLog = _wait;
            _log($"Esperando ({D.ToStringAsFixed(_wait, 0L)} s): {why}.");
        }
        return true;
    }

    public bool _fail(string why)
    {
        _log(why);
        _write("estado.txt", "fin");
        return false;
    }

    public void _shot(string name)
    {
        if (_lastShot == name)
        {
            return;
        }
        _lastShot = name;
        _write("estado.txt", name);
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
