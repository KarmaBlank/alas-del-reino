// Traducido de features/villages/presentation/pueblo_photo.dart.
#nullable disable
namespace Worldloom.Features.Villages.Presentation;


/// <summary>
/// `--foto-pueblo &lt;carpeta&gt;` (`aldeas_y_liga.md` §16.9): con `--prueba`,
/// busca el pueblo cercano con casas de piezas y saca el pueblo de lejos,
/// la plaza, una puerta abriéndose, el interior en 1.ª y en 3.ª persona
/// (de noche, con el farol) y un aldeano entrando a su casa. Cada vista
/// se anuncia en `estado.txt`; los FPS van a `medidas.txt`.
/// </summary>
public partial class PuebloPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    /// <summary>
    /// `ALAS_FOTO_LLUVIA=1` (con `WL_CLIMA=lluvia`, `clima.md` §10.11): al
    /// aire libre, desde adentro de la casa mirando por la puerta, y adentro
    /// en 3.ª persona; de día.
    /// </summary>
    public static readonly bool _rain = DartPlatform.Environment["ALAS_FOTO_LLUVIA"] == "1";
    /// <summary>
    /// `ALAS_FOTO_CASAS=1` (§17.6): las casas con carácter de un pueblo, por
    /// fuera y por dentro.
    /// </summary>
    public static readonly bool _grand = DartPlatform.Environment["ALAS_FOTO_CASAS"] == "1";
    public static readonly DartList<string> _grandShots = DartList<string>.Unmodifiable(new string[]
    {
        "pueblo_lejos",
        "plaza",
        "fuera_posada",
        "dentro_posada",
        "fuera_herreria",
        "dentro_herreria",
        "fuera_casa_sabio",
        "dentro_casa_sabio",
        "fuera_casa_granja",
        "dentro_casa_granja",
    });
    public static readonly DartList<string> _rainShots = DartList<string>.Unmodifiable(new string[] { "lluvia_aire_libre", "lluvia_casa_puerta", "lluvia_casa_3a" });
    public static readonly DartList<string> _townShots = DartList<string>.Unmodifiable(new string[]
    {
        "pueblo_lejos",
        "plaza",
        "puerta_abriendose",
        "interior_1a_persona",
        "interior_3a_persona",
        "aldeano_entrando",
    });
    // ── `ALAS_ALDEA_AB=1` (`rendimiento.md` §10.8) ──────────────────────
    // La cámara quieta a varias distancias de la plaza; por cuadros se
    // alternan los modos (nada, sin niveles en cero, además la aldea junta)
    // y se saca la misma vista con cada uno. Las guarda en la
    // misma carpeta.
    // Con `ALAS_ALDEA_AB=tapado` (§10.11), a la altura de los ojos, alrededor
    // de la aldea, con y sin lo que tapa el terreno.
    public static readonly string _abWhat = DartPlatform.Environment["ALAS_ALDEA_AB"];
    /// <summary>`una` (§10.10): los mismos lugares, con la profundidad del color.</summary>
    public static readonly bool _once = _abWhat == "una";
    public static readonly bool _hiding = (_abWhat == "tapado") || _once;
    public static readonly bool _ab = (_abWhat == "1") || _hiding;
    public static readonly DartList<double> _abAt = _hiding ? DartList<double>.Unmodifiable(new double[] { 60.0, 100.0, 150.0, 210.0, 280.0, 360.0, 470.0, 600.0 }) : DartList<double>.Unmodifiable(new double[] { 12.0, 46.0, 110.0, 180.0, 300.0 });
    public static readonly DartList<string> _modes = _once ? DartList<string>.Unmodifiable(new string[] { "hoy", "fxaa", "una" }) : _hiding ? DartList<string>.Unmodifiable(new string[] { "todo", "tapado", "tapado" }) : DartList<string>.Unmodifiable(new string[] { "nada", "niveles", "junta" });
    public readonly WorldGame Game;
    public readonly VillageController Villages;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _step = 0;
    public bool _hooked = false;
    public Village _village;
    public Villager _walker;
    public FolkPlan _home;
    public Vector3 _eye;
    public Vector3 _look;
    public readonly DartList<double> _ms = new DartList<double>();
    public readonly DartList<double> _fps = new DartList<double>();
    public long _abFrame = 0;
    public readonly DartSet<long> _abSaid = new DartSet<long>();
    public readonly DartList<DartList<double>> _abMs = DartList<DartList<double>>.Of(new DartList<double>[]
    {
        new DartList<double>(),
        new DartList<double>(),
        new DartList<double>(),
    });
    public readonly DartList<DartList<double>> _abDraws = DartList<DartList<double>>.Of(new DartList<double>[]
    {
        new DartList<double>(),
        new DartList<double>(),
        new DartList<double>(),
    });
    public string _said;

    public PuebloPhoto(WorldGame game, VillageController villages)
    {
        this.Game = game;
        this.Villages = villages;
    }

    public static DartList<string> _shots
    {
        get => _rain ? _rainShots : _grand ? _grandShots : _townShots;
    }

    public void Frame(double dt)
    {
        _clock += dt;
        if (!_hooked)
        {
            _hooked = true;
            SchedulerBinding.Instance.AddTimingsCallback(_onTimings);
        }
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
                if (_clock < 18L || Game.LocalState.Mounted || (rider.Mode != MotionMode.Grounded) || (Villages.World is null))
                {
                    return;
                }
                if (!_pick())
                {
                    _finish();
                    return;
                }
                _next();
                break;
            case 1:
                // Que carguen las casas, la gente y la escenografía alrededor.
                if (t < 16L)
                {
                    return;
                }
                _next();
                break;
            default:
                if (_ab)
                {
                    _compare();
                    return;
                }
                long shot = _step - 2;
                if (shot >= _shots.Length)
                {
                    _finish();
                    return;
                }
                var name = _shots[shot];
                if (t < 0.05)
                {
                    _setup(name);
                }
                double wait = ((double)(name switch
                {
                    "puerta_abriendose" => 2.4,
                    "aldeano_entrando" => 4.0,
                    "pueblo_lejos" => 4.0,
                    _ => 3.0,
                }));
                if (t > 0.3)
                {
                    _fps.Add(D.R(Game.Fps.Value));
                }
                if (t > wait)
                {
                    _say(name);
                }
                if (t > wait + 1.6)
                {
                    _next();
                }
                break;
        }
    }

    public void _mode(long k)
    {
        if (_once)
        {
            Game.Scene.AntiAliasingMode = (k > 0) ? AntiAliasingMode.Fxaa : AntiAliasingMode.Auto;
            SceneDepthReuse.Enabled = k > 1;
            if (_abSaid.Add(k))
            {
                _log($"{_modes[k]}: bordes {Game.Scene.EffectiveAntiAliasingMode.EnumName}");
            }
            return;
        }
        if (_hiding)
        {
            Occlusion.Enabled = k > 0;
            return;
        }
        InstanceRange.Enabled = k > 0;
        FolkTowns.JoinFar = k > 1;
    }

    public void _compare()
    {
        long k = _step - 2;
        if (k >= _abAt.Length)
        {
            if (!TrailerCapture.Idle)
            {
                return;
            }
            _mode(2L);
            _finish();
            return;
        }
        if (_abFrame == 0)
        {
            var v = _village;
            var (e1, e2) = v.Basis;
            var up = v.Direction;
            var center = up * (Game.Config.Radius + v.Ground);
            _eye = center + (((e1 * 0.8) + (e2 * 0.6)).Normalized() * _abAt[k]) + (up * (4L + _abAt[k] * 0.3));
            _look = center + (up * 1.5);
            if (_hiding)
            {
                double t = k * 0.8;
                var d = ((((e1 * System.Math.Cos(t)) + (e2 * System.Math.Sin(t))) * _abAt[k]) + center);
                d.Normalize();
                _eye = d * (Game.FlightWorld.FloorRadius(d) + 1.2);
                _standAt(_eye - ((_look - _eye).Normalized() * 3.0));
            }
        }
        long f = _abFrame++ - 200;
        if (f < 0)
        {
            return;
        }
        // De a 20 cuadros por modo; los 4 primeros no cuentan.
        if (f < 600)
        {
            long turn = D.Mod((D.DivInt(f, 20)), 3);
            if ((D.Mod(f, 20)) == 0)
            {
                _mode(turn);
            }
            if ((D.Mod(f, 20)) >= 4)
            {
                _abMs[turn].Add(Game.LastLaps.Get("render") ?? 0.0);
                _abDraws[turn].Add(Game.LastLaps.Get("#draws") ?? 0.0);
            }
            return;
        }
        // Las fotos: sin nada, juntas y sin nada otra vez (lo que cambia solo).
        long g = f - 600;
        long shot = D.DivInt(g, 6);
        if (shot < 4)
        {
            var order = DartList<long>.Unmodifiable(new long[] { 0L, 2L, 1L, 0L });
            if ((D.Mod(g, 6)) == 0)
            {
                _mode(order[shot]);
            }
            if ((D.Mod(g, 6)) == 4)
            {
                TrailerCapture.Grab(name: $"{D.Round(_abAt[k])}_{shot}{_modes[order[shot]]}");
            }
            return;
        }
        double mid(DartList<double> v)
        {
            return (D.Also(D.Build(new DartList<double>(), l4_ =>
            {
                l4_.AddAll(v);
            }), o3_ => { o3_.Sort(); }))[D.DivInt(v.Length, 2)];
        }
        _log($"{D.Round(_abAt[k])} u · {D.Build(new DartList<string>(), l5_ =>
        {
            for (long m = 0; m < 3; m++)
            {
                l5_.Add(($"{_modes[m]} {D.ToStringAsFixed(mid(_abMs[m]), 2L)} ms " + $"{D.Round(mid(_abDraws[m]))} dibujos"));
            }
        }).Join(" · ")}");
        foreach (var l in D.Build(new DartList<DartList<double>>(), l6_ =>
        {
            l6_.AddAll(_abMs);
            l6_.AddAll(_abDraws);
        }))
        {
            l.Clear();
        }
        _abFrame = 0L;
        _next();
    }

    public void _next()
    {
        _step++;
        _at = _clock;
    }

    public FolkBuilt _built
    {
        get
        {
            var v = _village;
            var h = _home;
            if ((v is null) || (h is null))
            {
                return null;
            }
            foreach (var b in Villages.Folk.BuiltOf(v.Id))
            {
                if (D.Identical(b.Plan, h))
                {
                    return b;
                }
            }
            return null;
        }
    }

    public bool _pick()
    {
        var world = Villages.World;
        double r = Game.Config.Radius;
        var me = Game.LocalState.Rider.Position.Normalized();
        double rank(Village v2)
        {
            return ((double)(v2.Kind switch
            {
                var c7_ when c7_ == VillageKind.Town => 0.0,
                var c8_ when c8_ == VillageKind.Metropolis => 1.0,
                var c9_ when c9_ == VillageKind.Hamlet => 2.0,
                _ => 3.0,
            }));
        }
        var near = D.Build(new DartList<(double, Village)>(), l11_ =>
        {
            foreach (var v2 in world.Villages)
            {
                if (v2.Inhabited && v2.Plans.Where((FolkPlan p) => p.House is not null).Length >= 4)
                {
                    l11_.Add((System.Math.Acos(D.Clamp((double)v2.Direction.Dot(me), -1.0, 1.0)) * r, v2));
                }
            }
        });
        near.Sort(((double, Village) a, (double, Village) b) => D.Compare(a.Item1, b.Item1));
        if (_grand)
        {
            long kinds(Village v2)
            {
                return D.Build(new DartSet<string>(), l12_ =>
                {
                    foreach (var p in v2.Plans)
                    {
                        if ((p.House is { } t14_ ? t14_.Grand : default(string)) is { } t13_) l12_.Add(t13_);
                    }
                }).Length;
            }
            long most = near.Fold(0L, (long n, (double, Village) e) => System.Math.Max(n, kinds(e.Item2)));
            near.RemoveWhere(((double, Village) e) => kinds(e.Item2) < most);
        }
        var pool = near.Take(8L).ToList();
        pool.Sort(((double, Village) a, (double, Village) b) => D.Compare(rank(a.Item2), rank(b.Item2)));
        if (pool.IsEmpty)
        {
            _log("No hay un pueblo con casas de piezas cerca.");
            return false;
        }
        var v = _village = (((double, Village))(object)pool.First).Item2;
        // El aldeano que vive más cerca de la plaza, en una casa de un piso.
        double best = DartDouble.Infinity;
        foreach (var p in v.People)
        {
            if ((!p.Indoors) || p.Night)
            {
                continue;
            }
            foreach (var plan in v.Plans)
            {
                var hs = plan.House;
                if ((hs is null) || (hs.Floors != 1))
                {
                    continue;
                }
                var at = plan.VillagePoint(hs.Stand);
                if ((at.Xy - p.Home.Xy).Length > 0.01)
                {
                    continue;
                }
                double d = plan.U * plan.U + plan.V * plan.V;
                if (d < best)
                {
                    best = d;
                    _walker = p;
                    _home = plan;
                }
            }
        }
        var h = _home;
        if (h is null)
        {
            _log($"{v.Name}: nadie vive en una casa de un piso.");
            return false;
        }
        long houses = v.Plans.Where((FolkPlan p) => p.House is not null).Length;
        _log(($"{v.KindLabel} {v.Name} · {houses} casas de piezas · " + $"{v.People.Length} personas · casa de {_walker.Name}: " + $"{h.House.Style.EnumName}, {h.House.Width} celdas, " + $"{h.Pieces.Length} piezas"));
        Game.SetHour(15.5);
        _stand(v.At(0.0, 3.2, r));
        return true;
    }

    /// <summary>Pone al viajero de pie en la dirección [dir].</summary>
    public void _stand(Vector3 dir)
    {
        var foot = dir * Game.FlightWorld.FloorRadius(dir);
        Game.Carry(foot + (dir * TravelerBody.FeetBelowCenter) - Game.LocalState.Rider.Position);
    }

    public void _setup(string name)
    {
        var v = _village;
        var plan = _home;
        double r = Game.Config.Radius;
        var b = _built;
        var f = plan.Frame(v, r);
        var hs = plan.House;
        Vector3 world(double x, double z, double h)
        {
            return f.ToWorld(x, z, h);
        }
        if (DartString.StartsWith(name, "fuera_") || DartString.StartsWith(name, "dentro_"))
        {
            _grandShot(name, v, r);
            return;
        }
        switch (name)
        {
            case "lluvia_aire_libre":
                // Afuera, frente a la casa (la lluvia al aire, para comparar).
                // Al salir por la puerta, mirando afuera (el mismo lugar que mira
                // lluvia_casa_puerta).
                (double H, double X, double Z) o2 = hs.Outside;
                _standAt(f.ToWorld(o2.X, o2.Z - 1.0, o2.H));
                _eye = world(o2.X, o2.Z - 1.0, 0.45);
                _look = world(o2.X, o2.Z - 4.5, 0.3);
                break;
            case "lluvia_casa_puerta":
                // Adentro, pasada la puerta, mirando afuera por ella.
                FolkTowns.DoorTime = 0.45;
                (double H, double X, double Z) t = hs.Threshold;
                (double H, double X, double Z) o = hs.Outside;
                _standAt(f.ToWorld(t.X, t.Z + 0.55, 0.0));
                _eye = world(t.X, t.Z + 0.75, 0.42);
                _look = world(o.X, o.Z - 2.5, 0.3);
                break;
            case "lluvia_casa_3a":
                _eye = _look = null;
                Game.FollowOverride(null, null, 0.0);
                Game.FirstPersonView = false;
                (double H, double X, double Z) st = hs.Stand;
                _standAt(f.ToWorld(st.X, st.Z - 0.1, 0.0));
                var rider = Game.LocalState.Rider;
                var toDoor = world(hs.Threshold.X, hs.Threshold.Z, 0.0) - world(st.X, st.Z, 0.0);
                if (toDoor.Length2 > 1e-6)
                {
                    rider.Forward.SetFrom(toDoor.Normalized());
                }
                break;
            case "pueblo_lejos":
                var (e1, e2) = v.Basis;
                var up = v.Direction;
                var center = up * (r + v.Ground);
                var away = ((e1 * 0.8) + (e2 * 0.6));
                away.Normalize();
                _eye = center + (away * 46.0) + (up * 20.0);
                _look = center + (up * 1.5);
                break;
            case "plaza":
                var up2 = v.Direction;
                var (e12, e22) = v.Basis;
                var center2 = up2 * (r + v.Ground);
                _eye = center2 + (((e12 * 0.7) - (e22 * 0.7)).Normalized() * 11.0) + (up2 * 4.5);
                _look = center2 + (up2 * 0.4);
                break;
            case "puerta_abriendose":
                FolkTowns.DoorTime = 4.0;
                // El viajero llega a la puerta; la cámara, de frente y a un lado.
                (double H, double X, double Z) o3 = hs.Outside;
                (double H, double X, double Z) t2 = hs.Threshold;
                _standAt(f.ToWorld(o3.X, o3.Z - 0.3, o3.H));
                _eye = world(t2.X + 1.3, t2.Z - 2.6, 1.0);
                _look = world(t2.X, t2.Z, 0.4);
                break;
            case "interior_1a_persona":
                FolkTowns.DoorTime = 0.45;
                Game.SetHour(21.8);
                (double H, double X, double Z) t3 = hs.Threshold;
                // Adentro, pasada la puerta, a la altura de los ojos.
                // A un lado del dueño (que está en su lugar, junto a la puerta).
                double side = (hs.Bed.X > t3.X) ? -0.45 : 0.45;
                double inX = t3.X + side;
                double inZ = t3.Z + 0.3;
                _standAt(f.ToWorld(inX, inZ, 0.0));
                _eye = world(inX, inZ, 0.42);
                _look = world(hs.Bed.X, hs.Bed.Z, hs.Bed.H + 0.1);
                break;
            case "interior_3a_persona":
                // Sin la cámara fija: la de siempre, detrás del viajero, que no
                // atraviesa paredes ni techo (§16.4).
                _eye = _look = null;
                Game.FollowOverride(null, null, 0.0);
                Game.FirstPersonView = false;
                (double H, double X, double Z) st2 = hs.Stand;
                _standAt(f.ToWorld(st2.X, st2.Z - 0.1, 0.0));
                var rider2 = Game.LocalState.Rider;
                var toBed = world(hs.Bed.X, hs.Bed.Z, 0.0) - world(st2.X, st2.Z, 0.0);
                if (toBed.Length2 > 1e-6)
                {
                    rider2.Forward.SetFrom(toBed.Normalized());
                }
                break;
            case "aldeano_entrando":
                // Al anochecer, unos segundos antes de que llegue a la puerta.
                var p = _walker;
                float[] leg = p.Legs[2];
                long n = D.DivInt(leg.Length, 3);
                double seg(long i)
                {
                    double du = (double)leg[i * 3 + 3] - (double)leg[i * 3];
                    double dv = (double)leg[i * 3 + 4] - (double)leg[i * 3 + 1];
                    return System.Math.Sqrt(du * du + dv * dv);
                }
                double toDoor2 = Routine.Length(leg) - seg(n - 2) - seg(n - 3);
                double pace = Routine.Speed * v.Scale;
                double sph = VillageController.SecondsPerHour;
                double hour = Routine.HomeAt + p.Shift + (((toDoor2 / pace) - 2.5) / sph);
                Game.SetHour(D.Mod(hour, 24L));
                // El viajero, lejos de la puerta (si no, la abre él).
                (double H, double X, double Z) o4 = hs.Outside;
                _standAt(f.ToWorld(o4.X + 4L, o4.Z - 3L, o4.H));
                _eye = world(o4.X + 1.6, o4.Z - 2.4, 1.1);
                _look = world(hs.Threshold.X, hs.Threshold.Z, 0.35);
                break;
        }
        if ((b is null) && (name != "pueblo_lejos") && (name != "plaza"))
        {
            _log($"{name}: la casa todavía no se cargó");
        }
    }

    public void _grandShot(string name, Village v, double r)
    {
        long cut = DartString.IndexOf(name, "_");
        var id = DartString.Substring(name, cut + 1);
        var plan = ((FolkPlan)(object)v.Plans.Where((FolkPlan p) => (p.House is { } t15_ ? t15_.Grand : default(string)) == id).FirstOrNull);
        if (plan is null)
        {
            _log($"{name}: este pueblo no tiene");
            return;
        }
        FolkTowns.DoorTime = 0.45;
        var f = plan.Frame(v, r);
        var hs = plan.House;
        (double H, double X, double Z) t = hs.Threshold;
        (double H, double X, double Z) o = hs.Outside;
        if (DartString.StartsWith(name, "fuera"))
        {
            _standAt(f.ToWorld(o.X, o.Z - 0.8, o.H));
            double d = hs.HalfDepth + 2.7;
            _eye = f.ToWorld((-hs.HalfWidth) * 0.75, -d, 1.9);
            _look = f.ToWorld(0.0, 0.0, hs.WallTop * 0.42);
        }
        else
        {
            _standAt(f.ToWorld(t.X, t.Z + 0.35, 0.0));
            _eye = f.ToWorld(t.X, t.Z + 0.65, 0.45);
            _look = f.ToWorld(hs.Bed.X, hs.Bed.Z, 0.32);
        }
    }

    public void _standAt(Vector3 p)
    {
        var d = p.Normalized();
        double floor = System.Math.Max(p.Length, Game.FlightWorld.FloorRadius(d));
        Game.Carry((d * (floor + TravelerBody.FeetBelowCenter)) - Game.LocalState.Rider.Position);
    }

    public void _say(string name)
    {
        if (_said == name)
        {
            return;
        }
        _said = name;
        var ms = D.Build(new DartList<double>(), l16_ =>
        {
            l16_.AddAll(_ms);
        });
        ms.Sort();
        double avg = ms.IsEmpty ? (double)(0L) : (double)(ms.Reduce((double a, double b) => a + b) / ms.Length);
        double fps = _fps.IsEmpty ? (double)(0L) : (double)(_fps.Reduce((double a, double b) => a + b) / _fps.Length);
        _log(($"{name} · {D.ToStringAsFixed(fps, 0L)} FPS · raster " + $"{D.ToStringAsFixed(avg, 2L)} ms (peor " + $"{D.S(ms.IsEmpty ? (object)(0L) : (object)(D.ToStringAsFixed(D.R(ms.Last), 1L)))}) · casas cargadas " + $"{Villages.Folk.HousesLoaded} · mallas {Villages.Folk.LiveMeshes} · " + $"hora {D.ToStringAsFixed(D.R(Game.Hour.Value), 1L)} · techos de lluvia " + $"{ShelterUniforms.TakeCost()}{_rainLine()}"));
        _ms.Clear();
        _fps.Clear();
        if (_grand)
        {
            TrailerCapture.Grab(name: name);
        }
        _write("estado.txt", name);
    }

    /// <summary>La lluvia y el mapa de techos ahora (para las fotos de §10.11).</summary>
    public string _rainLine()
    {
        var w = Game.Weather;
        if (w is null)
        {
            return "";
        }
        var sh = w.ShelterUniforms.Shelter;
        var cam = Game.CameraPosition;
        long roofs = D.Wide(sh.Map).Where((long v) => v > RainShelter.Encode(0.0)).Length;
        return ($" · lluvia {D.ToStringAsFixed(w.Now.Rain, 2L)} · techo sobre la " + $"cámara {D.ToStringAsFixed(w.ShelterUniforms.CameraCover, 2L)} · " + $"columnas con techo {roofs}/{sh.Map.Length} · gota 1 u arriba " + $"{D.ToStringAsFixed(sh.OpenAt(cam + cam.Normalized()), 2L)}");
    }

    public void _finish()
    {
        _step = 99L;
        _eye = _look = null;
        FolkTowns.DoorTime = 0.45;
        Game.FollowOverride(null, null, 0.0);
        _write("estado.txt", "fin");
    }

    public void _onTimings(DartList<FrameTiming> list)
    {
        foreach (var f in list)
        {
            _ms.Add((double)f.RasterDuration.InMicroseconds / 1000);
        }
    }

    public void _log(string text)
    {
        _write("medidas.txt", $"{text}\n", append: true);
    }

    public void _write(string file, string text, bool append = false)
    {
        var d = Dir;
        if (d is null)
        {
            return;
        }
        try
        {
            new DartDirectory(d).CreateSync(recursive: true);
            new DartFile($"{d}{DartPlatform.PathSeparator}{file}").WriteAsStringSync(text, mode: append ? DartFileMode.Append : DartFileMode.Write);
        }
        catch (DartFileSystemException)
        {
        }
    }
}
