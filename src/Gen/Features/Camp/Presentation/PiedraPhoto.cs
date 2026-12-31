// Traducido de features/camp/presentation/piedra_photo.dart.
#nullable disable
namespace Worldloom.Features.Camp.Presentation;


/// <summary>
/// `--foto-piedra &lt;carpeta&gt;` (`recursos.md` §5.12): con `--prueba`, busca
/// la piedra mediana (o enorme, con `--foto-piedra-grande`) más cercana
/// al inicio, se para delante con el pico en 1.ª persona y la pica de
/// verdad (los mismos clics que el jugador). Las vistas: antes, a medio
/// picar (en 1.ª y de cerca), partiéndose, el botín y después. Cada vista
/// se anuncia en `estado.txt` y los ms de raster de la rotura van a
/// `medidas.txt`.
/// </summary>
public partial class PiedraPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    /// <summary>Una piedra enorme (≥ 1,8 u) en vez de una mediana.</summary>
    public static bool Big = false;
    public static PiedraPhoto _run;
    public double _clock = 0.0;
    public long _phase = 0;
    public double _at = 0.0;
    public ResourceNode _rock;
    public SceneryTreeSource _source;
    public Vector3 _toward;
    public double _brokeAt = 0.0;
    public bool _hooked = false;
    public bool _reported = false;
    public long? _hits0;
    public Vector3 _eye;
    public Vector3 _look;
    public DartList<double> _ms;
    public string _lastShot;

    public struct CtorPrivate { }
    public PiedraPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new PiedraPhoto(default(PiedraPhoto.CtorPrivate));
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

    /// <summary>Un golpe de pico (s).</summary>
    public bool _tick(double dt)
    {
        var camp = CampController.Live;
        if (camp is null)
        {
            return true;
        }
        var game = camp.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return true;
        }
        _clock += dt;
        if (!_hooked)
        {
            _hooked = true;
            SchedulerBinding.Instance.AddTimingsCallback(_onTimings);
            System.Action<double> previous = game.OnBuildFrame;
            game.OnBuildFrame = (double dt2) =>
            {
                if (previous is { } t1_) t1_(dt2);
                if (_eye is not null)
                {
                    game.FollowOverride(_eye, D.Also((_look - _eye), o2_ => { o2_.Normalize(); }), 1.0);
                }
            };
        }
        var rider = game.LocalState.Rider;
        switch (_phase)
        {
            case 0:
                if (_clock < 6L || game.LocalState.Mounted)
                {
                    return true;
                }
                _source ??= new SceneryTreeSource(game.FlightWorld.Sampler);
                ResourceNode best = default;
                double bestD = DartDouble.Infinity;
                double reach = System.Math.Min(45L + 30L * (_clock - 6L), 600.0);
                foreach (var n in _source.Near(rider.Position, reach))
                {
                    if (n.Kind != NodeKind.Rock)
                    {
                        continue;
                    }
                    double w = n.Scale;
                    if (Big ? w < 1.8 : (w < 0.8 || w > 1.6))
                    {
                        continue;
                    }
                    if (game.FlightWorld.IsWater(n.Base.Normalized()))
                    {
                        continue;
                    }
                    // Mejor una con pasto encima (`scenery_v2.md` §20.7), si hay
                    // alguna a menos de 60 u más.
                    float[] rec2 = (SceneryRenderer.Current is { } t3_ ? t3_.RockRecord(n.Id, far: true) : default(float[]));
                    bool grassy = (rec2 is not null) && (double)rec2[23] > 1L;
                    double d = n.Base.DistanceTo(rider.Position) + (grassy ? 0L : 150L);
                    if (d < bestD)
                    {
                        bestD = d;
                        best = n;
                    }
                }
                if (best is null)
                {
                    if (_clock > 40L)
                    {
                        _write("estado.txt", "fin");
                        _log("No encontré una piedra cerca del inicio.");
                        return false;
                    }
                    return true;
                }
                _rock = best;
                var away = rider.Position - best.Base;
                var flat = away - (best.Up * away.Dot(best.Up));
                _toward = (flat.Length2 > 1e-6) ? -flat.Normalized() : _anyTangent(best.Up);
                float[] rec = (SceneryRenderer.Current is { } t4_ ? t4_.RockRecord(best.Id) : default(float[]));
                _log($"Pasto encima: {(((rec is not null) && (double)rec[23] > 1L) ? "sí" : "no")}.");
                if (rec is not null)
                {
                    _log(($"Registro: fundido {D.S(D.Build(new DartList<string>(), l5_ =>
                    {
                        for (long i = 16; i < 20; i++)
                        {
                            l5_.Add(D.ToStringAsFixed((double)rec[i], 2L));
                        }
                    }))}" + $" variante {D.S((double)rec[28])} alto {D.ToStringAsFixed((double)rec[29], 2L)}" + $" musgo {D.ToStringAsFixed((double)rec[23], 2L)}"));
                }
                _log(($"Piedra {best.Id}: {D.ToStringAsFixed(best.Scale, 2L)} u de ancho, " + $"{D.ToStringAsFixed(best.Height, 2L)} u de alto, " + $"{RockTuning.HitsToBreak(best.Scale)} golpes."));
                _phase = 1L;
                _at = _clock;
                break;
            case 1:
                _stand(camp);
                camp.Select(1L);
                if (game.FirstPersonAmount < 0.5 && _clock - _at > 0.3)
                {
                    game.Zoom(-40.0);
                }
                if (_clock - _at > 3L && game.FirstPersonAmount > 0.99)
                {
                    _closeUp();
                    _phase = 2L;
                    _at = _clock;
                }
                break;
            case 2:
                if (_clock - _at > 1.5)
                {
                    _shot("antes");
                }
                if (_clock - _at > 3L)
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    _stand(camp);
                    _aim(camp);
                    _phase = 3L;
                    _at = _clock;
                }
                break;
            case 3:
                if (_clock - _at > 0.6)
                {
                    var t = _rock;
                    double d = t.Scale * 0.3 + 0.25;
                    double want = System.Math.Atan2(0.17 - t.Height * 0.45, d);
                    game.Look(0.0, (want - game.LookPitch) / FollowCamera.Sensitivity);
                    _phase = 4L;
                    _at = _clock;
                }
                break;
            case 4:
                // Hasta pasar la mitad de los golpes.
                long half = D.Ceil(((double)RockTuning.HitsToBreak(_rock.Scale) / 2));
                _stand(camp);
                // Cuenta los golpes que llegaron, no el tiempo (el pico va a su
                // propio ritmo).
                _hits0 ??= camp.RockHits;
                if (camp.RockHits - _hits0.Value < half)
                {
                    if (!_reported)
                    {
                        _reported = true;
                        _log($"Mano: {camp.AimReport(_rock.Id)}");
                    }
                    camp.Use();
                    // Clic suelto: mantenido, el pico sigue solo (`picar.md` §1).
                    camp.UseUp();
                    _at = _clock;
                    return true;
                }
                if (_clock - _at > 1.2)
                {
                    _shot("a_medio");
                    _log($"A medio: {camp.AimReport(_rock.Id)}");
                    _phase = 5L;
                    _at = _clock;
                }
                break;
            case 5:
                if (_clock - _at > 2.2)
                {
                    _closeUp();
                    _phase = 6L;
                    _at = _clock;
                }
                break;
            case 6:
                if (_clock - _at > 1.5)
                {
                    _shot("a_medio_cerca");
                }
                if (_clock - _at > 3.5)
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    _phase = 7L;
                    _at = _clock;
                }
                break;
            case 7:
                if (_clock - _at < 1.2)
                {
                    _stand(camp);
                    return true;
                }
                var breaks = (SceneryRenderer.Current is { } t6_ ? t6_.Breaks : default(RockBreakView));
                if ((breaks is not null) && breaks.Breaking(_rock.Id))
                {
                    _brokeAt = _clock;
                    _ms = new DartList<double>();
                    _closeUp(far: true);
                    _phase = 8L;
                    return true;
                }
                _stand(camp);
                camp.Use();
                // Clic suelto: mantenido, el pico sigue solo (`picar.md` §1).
                camp.UseUp();
                if (_clock - _at > 30L)
                {
                    _log($"Mano: {camp.AimReport(_rock.Id)}");
                    _log("No se partió en 30 s.");
                    _write("estado.txt", "fin");
                    return false;
                }
                break;
            case 8:
                if (_clock - _brokeAt > 0.2)
                {
                    _shot("partiendo");
                }
                if (_clock - _brokeAt > 0.9)
                {
                    _shot("partiendo_2");
                    _phase = 9L;
                }
                break;
            case 9:
                if (_clock - _brokeAt > 4.0)
                {
                    _logMs("rotura");
                    _lootView(camp);
                    _phase = 10L;
                    _at = _clock;
                }
                break;
            case 10:
                if (_clock - _at > 2.5)
                {
                    _shot("botin");
                    _reportLoot(camp);
                    _phase = 11L;
                    _at = _clock;
                }
                break;
            case 11:
                if (_clock - _at > 2.5)
                {
                    _closeUp(far: true);
                    _phase = 12L;
                    _at = _clock;
                }
                break;
            case 12:
                if (_clock - _at > 1.5)
                {
                    _shot("despues");
                }
                if (_clock - _at > 3L)
                {
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    _write("estado.txt", "fin");
                    _log($"Piedra {_rock.Id} picada.");
                    return false;
                }
                break;
        }
        return true;
    }

    /// <summary>Delante de la piedra, a tiro de pico, mirándola.</summary>
    public void _stand(CampController camp)
    {
        var t = _rock;
        var game = camp.Game;
        var rider = game.LocalState.Rider;
        // La cara de la piedra está a 0,8–1,2 anchos del eje.
        var at = t.Base - (_toward * (t.Scale * 0.62 + 0.25));
        var up = at.Normalized();
        rider.Position.SetFrom(up * (game.FlightWorld.SurfaceRadius(up) + 0.12));
        var f = _toward - (up * _toward.Dot(up));
        rider.Forward = f.Normalized();
        rider.Speed = 0.0;
        rider.Mode = MotionMode.Grounded;
    }

    public Vector3 _side
    {
        get => _rock.Up.Cross(_toward).Normalized();
    }

    /// <summary>La cámara de costado y algo arriba, con la piedra entera a la vista.</summary>
    public void _closeUp(bool far = false)
    {
        var t = _rock;
        double k = far ? 1.6 : 1.0;
        var mid = t.Base + (t.Up * (t.Height * 0.4));
        _eye = mid - (_toward * ((t.Scale * 1.2 + 0.45) * k)) + (_side * ((t.Scale * 0.5 + 0.2) * k)) + (t.Up * ((t.Height * 0.7 + 0.35) * k));
        _look = mid;
    }

    /// <summary>Lo que soltó la piedra, de cerca y un poco desde arriba.</summary>
    public void _lootView(CampController camp)
    {
        var t = _rock;
        var near = D.Build(new DartList<Vector3>(), l7_ =>
        {
            foreach (var d in camp.Drops.Values)
            {
                if (d.Position.DistanceTo(t.Base) < t.Scale * 2L + 1L)
                {
                    l7_.Add(d.Position);
                }
            }
        });
        if (near.IsEmpty)
        {
            _closeUp(far: true);
            return;
        }
        var mid = near.Fold(new Vector3(default(Vector3.CtorZero)), (System.Func<Vector3, Vector3, Vector3>)((Vector3 s, Vector3 p) => s + p)) / (double)near.Length;
        var up = mid.Normalized();
        _eye = mid + (_side * 0.6) - (_toward * 0.6) + (up * 0.5);
        _look = mid;
    }

    public void _reportLoot(CampController camp)
    {
        var t = _rock;
        var game = camp.Game;
        var near = D.Build(new DartList<DropRecord>(), l8_ =>
        {
            foreach (var d in camp.Drops.Values)
            {
                if (d.Position.DistanceTo(t.Base) < t.Scale * 2L + 1L)
                {
                    l8_.Add(d);
                }
            }
        });
        var lines = D.Build(new DartList<string>(), l9_ =>
        {
            foreach (var d in near)
            {
                l9_.Add(($"  {d.Item} ×{d.Count}: a " + $"{D.ToStringAsFixed((d.Position.Length - game.FlightWorld.SurfaceRadius(d.Position.Normalized())), 2L)} u " + "del suelo"));
            }
        });
        int ghosts = 0;
        foreach (var q in SceneryRenderer.Current.Obstacles._patches.Values)
            if (q.Ids is not null) foreach (long id in q.Ids) if (id == t.Id) ghosts++;
        _log($"Choque que queda de la piedra partida: {ghosts} (debe ser 0)");
        _log($"Botín: {near.Length} sueltos\n{lines.Join("\n")}");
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

    public void _aim(CampController camp)
    {
        var game = camp.Game;
        var up = game.LocalState.Rider.Position.Normalized();
        var h = game.CameraHeading;
        var want = _toward - (up * _toward.Dot(up));
        if (h.Length2 < 1e-8 || want.Length2 < 1e-8)
        {
            return;
        }
        want = want.Normalized();
        double angle = System.Math.Atan2(h.Cross(want).Dot(up), h.Dot(want));
        game.Look(angle / FollowCamera.Sensitivity, 0.0);
    }

    public static Vector3 _anyTangent(Vector3 up)
    {
        var o10_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o10_.Normalize();
        return o10_;
    }

    public void _onTimings(DartList<FrameTiming> list)
    {
        var ms = _ms;
        if (ms is null)
        {
            return;
        }
        foreach (var f in list)
        {
            ms.Add((double)f.RasterDuration.InMicroseconds / 1000);
        }
    }

    public void _logMs(string name)
    {
        var ms = _ms;
        _ms = null;
        if ((ms is null) || ms.IsEmpty)
        {
            return;
        }
        ms.Sort();
        double avg = ms.Reduce((double a, double b) => a + b) / ms.Length;
        double p95 = ms[D.Clamp(D.Floor((ms.Length * 0.95)), 0L, ms.Length - 1)];
        _log(($"{name} · raster {D.ToStringAsFixed(avg, 2L)} ms (p95 " + $"{D.ToStringAsFixed(p95, 2L)}) · {ms.Length} cuadros"));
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
            new DartFile($"{d}{DartPlatform.PathSeparator}{file}").WriteAsStringSync(text, mode: append ? DartFileMode.Append : DartFileMode.Write);
        }
        catch (DartFileSystemException)
        {
        }
    }
}
