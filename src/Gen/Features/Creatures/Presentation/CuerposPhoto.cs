// Traducido de features/creatures/presentation/cuerpos_photo.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// `--foto-cuerpos &lt;carpeta&gt;` (`criaturas.md` §19.5): en un llano, una
/// por una, 12 criaturas variadas de lado y de tres cuartos, a la misma
/// escala relativa (la cámara se aleja según su tamaño). Sirve para la
/// hoja de antes y después de las proporciones. Cada vista va a
/// `estado.txt` y lo medido (largo y grosor de pata, radio del torso) a
/// `medidas.txt`.
/// </summary>
public partial class CuerposPhoto
{
    /// <summary>Encendido por `main.dart`.</summary>
    public static bool On = false;
    /// <summary>
    /// `--trote`: en vez de quieta, al trote (1,3 largos de pata por
    /// segundo), con 4 cuadros de lado separados 0,35 s
    /// (`fauna_por_planeta.md` §6, (e)).
    /// </summary>
    public static bool Trot = false;
    /// <summary>Separación de los cuadros al trote (s).</summary>
    public const double TrotEvery = 0.35;
    /// <summary>
    /// Variadas: grandes y chicas, bípeda, de caparazón, de muchas
    /// vértebras y montables.
    /// `--foto-planetas 20261214,777001` (`fauna_por_planeta.md` §6): las
    /// especies generadas de cada semilla (`PlanetSpecies.sampler`) en
    /// fila, de lado; después una por una, de lado y de tres cuartos.
    /// </summary>
    public static DartList<long> PlanetSeeds = new DartList<long>();
    public static DartList<long> Species = DartList<long>.Unmodifiable(new long[] { 42L, 65L, 63L, 112L, 46L, 68L, 102L, 82L, 108L, 86L, 52L, 13L });
    public readonly string Dir;
    /// <summary>Las generadas (null: las del Códice de [species]).</summary>
    public DartList<SpeciesDef> _defs;
    public long _seedI = 0;
    public readonly DartList<string> _row = new DartList<string>();
    public double _rowLength = 0.0;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public long _i = 0;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _spot;
    public Vector3 _dir;
    public System.Action<double> _hook;
    public string _key;
    /// <summary>La de ahora va en el agua: (orilla, agua).</summary>
    public (Vector3, Vector3)? _wetNow;
    /// <summary>La de ahora va en el agua: (orilla, agua).</summary>
    public (Vector3, Vector3)? _shoreFound;
    public string _lastShot;

    public CuerposPhoto(string dir)
    {
        this.Dir = dir;
    }

    public long _count
    {
        get => (_defs is { } t1_ ? ((long?)t1_.Length) : default(long?)) ?? Species.Length;
    }

    public static DartList<SpeciesDef> Generated(long seed)
    {
        return D.Build(new DartList<SpeciesDef>(), l2_ =>
        {
            for (long i = 0; i < PlanetSpecies.Sampler.Length; i++)
            {
                l2_.Add(PlanetSpecies.Make(seed, i + 1, PlanetSpecies.Sampler[i]));
            }
        });
    }

    public bool Tick(double dt)
    {
        if (_phase == 9)
        {
            return false;
        }
        var cc = CreatureController.Live;
        if (cc is null)
        {
            return true;
        }
        var game = cc.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return true;
        }
        _clock += dt;
        if ((_hook is null) || (!D.Identical(game.OnBuildFrame, _hook)))
        {
            System.Action<double> previous = game.OnBuildFrame;
            _hook = (double dt2) =>
            {
                if (previous is { } t3_) t3_(dt2);
                if (_eye is not null)
                {
                    game.FollowOverride(_eye, D.Also((_look - _eye), o4_ => { o4_.Normalize(); }), 1.0);
                }
            };
            game.OnBuildFrame = _hook;
        }
        var w = game.FlightWorld;
        var r = game.LocalState.Rider;
        switch (_phase)
        {
            case 0:
                if (_clock < 12L)
                {
                    return true;
                }
                if (game.LocalState.Mounted)
                {
                    return true;
                }
                if (game.FirstPersonAmount > 0.01)
                {
                    game.Zoom(40.0);
                    return true;
                }
                (Vector3, Vector3)? flat = _flatSpot(w, r.Position);
                if (flat is null)
                {
                    _log("Sin llano a < 600 u.");
                    _write("estado.txt", "fin");
                    return false;
                }
                _spot = flat.Value.Item1;
                _dir = flat.Value.Item2;
                _phase = PlanetSeeds.IsEmpty ? 1L : 20L;
                _at = _clock;
                break;
            case 1:
                var s = (_defs is { } t5_ ? t5_[_i] : default(SpeciesDef)) ?? CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef x2) => x2.Number == Species[_i]);
                // Las acuáticas, en el agua (§6): el viajero en la orilla.
                _wetNow = _wetOf(s) ? ((Vector3, Vector3)?)((_shoreFound ??= _shore(w, _spot))) : ((Vector3, Vector3)?)(null);
                _standFor(w, r);
                if (_clock - _at < 1L)
                {
                    return true;
                }
                (Vector3, Vector3)? wet = _wetNow;
                if (wet is not null)
                {
                    var up3 = wet.Value.Item2.Normalized();
                    double depth = w.SurfaceRadius(up3) - w.FloorRadius(up3);
                    // Casi a flor de agua: el lomo asoma y se ve desde la orilla.
                    double sink = System.Math.Min(depth * 0.3, 0.15 * s.MaxSize);
                    _key = cc.DebugSpawnWild(s, up3 * (w.SurfaceRadius(up3) - sink), seed: 900 + _i, heading: _dir);
                }
                else
                {
                    var up3 = _spot.Normalized();
                    _key = cc.DebugSpawnWild(s, up3 * w.SurfaceRadius(up3), seed: 900 + _i);
                }
                // De pie y quieta, mirando adelante: así se juzga la silueta
                // (`fauna_por_planeta.md` §6).
                double leg = (cc.DebugBody(_key) is { } t6_ ? ((double?)t6_.Genome.LegLength) : default(double?)) ?? 0.0;
                cc.DebugHold(_key, walk: Trot ? leg * 1.3 : 0.0);
                _phase = 2L;
                _at = _clock;
                break;
            case 2:
                _standFor(w, r);
                var b2 = cc.DebugBody(_key);
                if (b2 is null)
                {
                    _log($"{_i}: se fue.");
                    _next(cc);
                    return true;
                }
                long view = (Trot || _clock - _at < 3.2) ? 0L : 1L;
                _frame(b2, view);
                var s2 = b2.Genome.Species;
                string name = (_defs is not null) ? $"p{(D.DivInt(_i, PlanetSpecies.Sampler.Length)) + 1}_{s2.Number}_{_slug(s2.Name)}" : $"{DartString.PadLeft(D.S(s2.Number), 3L, "0")}_{_slug(s2.Name)}";
                if (Trot)
                {
                    double t2 = _clock - _at - 2.0;
                    long k = D.Floor((t2 / TrotEvery));
                    if (t2 >= 0L && k < 4)
                    {
                        _shot($"{name}_trote_{k + 1}");
                    }
                    if (t2 < 4L * TrotEvery + 0.3)
                    {
                        return true;
                    }
                    _next(cc);
                    return true;
                }
                if (_clock - _at > 2.4 && (view == 0))
                {
                    _shot($"{name}_lado");
                }
                if (_clock - _at > 5.0 && _clock - _at < 5.6)
                {
                    _shot($"{name}_tres_cuartos");
                }
                // Las aladas, también con las alas abiertas de planear (§6).
                if (s2.Wings && (s2.Plan != BodyPlan.Manta))
                {
                    if (_clock - _at > 5.6)
                    {
                        b2.Gliding = true;
                    }
                    if (_clock - _at > 7.4)
                    {
                        _shot($"{name}_alas_abiertas");
                    }
                    if (_clock - _at < 8.0)
                    {
                        return true;
                    }
                    b2.Gliding = false;
                }
                if (_clock - _at < 5.6)
                {
                    return true;
                }
                _measure(b2);
                _next(cc);
                break;
            case 20:
                // La fila de un planeta (§6): de lado, todas mirando igual.
                long seed = PlanetSeeds[_seedI];
                var defs = Generated(seed).Where((SpeciesDef d2) => !_wetOf(d2)).ToList();
                var up2 = _spot.Normalized();
                var side2 = up2.Cross(_dir);
                side2.Normalize();
                // El viajero lejos, al fondo de la fila.
                _stand(w, r, _spot + (_dir * 45.0), _dir);
                var reach = D.Build(new DartList<double>(), l7_ =>
                {
                    foreach (var d2 in defs)
                    {
                        l7_.Add(d2.MaxSize * (d2.BodyLength + 0.6 * d2.TailLength) + 0.6);
                    }
                });
                _rowLength = reach.Fold(0.0, (double a, double b3) => a + b3);
                double x = (-_rowLength) / 2L;
                _row.Clear();
                for (long i = 0; i < defs.Length; i++)
                {
                    x += reach[i] / 2L;
                    var p = (_spot + (_dir * x) + (side2 * 0.0)).Normalized();
                    var key = cc.DebugSpawnWild(defs[i], p * w.SurfaceRadius(p), seed: 1000 + _seedI * 20 + i, heading: _dir);
                    cc.DebugHold(key);
                    _row.Add(key);
                    x += reach[i] / 2L;
                    _log(($"Planeta {seed} · {defs[i].Name} — {defs[i].MythIdea} " + $"({defs[i].Plan.EnumName}, pata {D.ToStringAsFixed(defs[i].LegLength, 2L)}, " + $"tamaño {D.ToStringAsFixed(defs[i].MaxSize, 2L)})"));
                }
                _phase = 21L;
                _at = _clock;
                break;
            case 21:
                long seed2 = PlanetSeeds[_seedI];
                _stand(w, r, _spot + (_dir * 45.0), _dir);
                var up = _spot.Normalized();
                var side = up.Cross(_dir);
                side.Normalize();
                double t = _clock - _at;
                // Toda la fila y luego cada mitad, más cerca.
                long part = (t < 4L) ? 0L : ((t < 6.5) ? 1L : 2L);
                double span = (part == 0) ? _rowLength : _rowLength / 2L;
                var c = _spot + (_dir * ((part == 0) ? 0.0 : (((part == 1) ? -1L : 1L) * _rowLength) / 4L));
                double d = 1.5 + span * 0.62;
                _eye = c + (side * d) + (up * (0.6 + span * 0.08));
                _look = c + (up * 0.45);
                if (t > 3.3 && (part == 0))
                {
                    _shot($"planeta{_seedI + 1}_{seed2}_fila");
                }
                if (t > 5.8 && (part == 1))
                {
                    _shot($"planeta{_seedI + 1}_{seed2}_mitad1");
                }
                if (t > 8.3)
                {
                    _shot($"planeta{_seedI + 1}_{seed2}_mitad2");
                }
                if (t < 8.9)
                {
                    return true;
                }
                foreach (var k in _row)
                {
                    cc.DebugRemoveWild(k);
                }
                _row.Clear();
                _seedI++;
                if (_seedI < PlanetSeeds.Length)
                {
                    _phase = 20L;
                }
                else
                {
                    _defs = D.Build(new DartList<SpeciesDef>(), l8_ =>
                    {
                        foreach (long s3 in PlanetSeeds)
                        {
                            l8_.AddAll(Generated(s3));
                        }
                    });
                    _i = 0L;
                    _phase = 1L;
                }
                _at = _clock;
                break;
            case 5:
                // Cuáles se montan (§19.4): una montable a 2,5 u del viajero, con
                // sus corazones y la línea de debajo; luego el Códice.
                _stand(w, r, _spot, _dir);
                if (_key is null)
                {
                    var s3 = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef x2) => x2.Number == 87);
                    var at = (_spot + (_dir * 2.5)).Normalized();
                    _key = cc.DebugSpawnWild(s3, at * w.SurfaceRadius(at), seed: 950L);
                    cc.DebugSetTrust(_key, 30.0);
                }
                var b = cc.DebugBody(_key);
                if (b is not null)
                {
                    var up3 = _spot.Normalized();
                    var side3 = up3.Cross(_dir);
                    side3.Normalize();
                    _eye = _spot + (up3 * 1.6) - (_dir * 2.2) + (side3 * 1.2);
                    _look = b.Center + (up3 * 0.5);
                }
                if (_clock - _at > 3L)
                {
                    _shot("zz_se_monta_corazones");
                }
                if (_clock - _at < 3.5)
                {
                    return true;
                }
                cc.ToggleCodex();
                _phase = 6L;
                _at = _clock;
                break;
            case 6:
                if (_clock - _at > 1.2)
                {
                    _shot("zz_codice");
                }
                if (_clock - _at < 2L)
                {
                    return true;
                }
                cc.ToggleCodex();
                _log("Fin.");
                _write("estado.txt", "fin");
                _phase = 9L;
                break;
        }
        return true;
    }

    public static bool _wetOf(SpeciesDef s)
    {
        return s.Aquatic || (s.Mount == MountKind.Water);
    }

    public void _standFor(FlightWorld w, FlightState r)
    {
        (Vector3, Vector3)? wet = _wetNow;
        if (wet is null)
        {
            _stand(w, r, _spot - (_dir * 25.0), _dir);
        }
        else
        {
            _stand(w, r, wet.Value.Item1, wet.Value.Item2 - wet.Value.Item1);
        }
    }

    /// <summary>Una orilla cerca de [from]: tierra con agua honda (≥ 2,5 u) a 12 u.</summary>
    public (Vector3, Vector3)? _shore(FlightWorld w, Vector3 from)
    {
        var up0 = from.Normalized();
        var t0 = _tangent(up0);
        var b0 = up0.Cross(t0);
        b0.Normalize();
        for (double rad = 0.0; rad < 1500L; rad += 12L)
        {
            long n = System.Math.Max(1L, D.Ceil(((2L * System.Math.PI * rad) / 12L)));
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var p = from + (t0 * (rad * System.Math.Cos(a))) + (b0 * (rad * System.Math.Sin(a)));
                var up = p.Normalized();
                if (w.IsWater(up))
                {
                    continue;
                }
                var t = _tangent(up);
                var b = up.Cross(t);
                b.Normalize();
                var land = up * w.SurfaceRadius(up);
                for (long j = 0; j < 8; j++)
                {
                    double c = (2L * System.Math.PI * j) / 8L;
                    var q = (land + (((t * System.Math.Cos(c)) + (b * System.Math.Sin(c))) * 12.0)).Normalized();
                    if (!w.IsWater(q))
                    {
                        continue;
                    }
                    if (w.SurfaceRadius(q) - w.FloorRadius(q) < 2.5)
                    {
                        continue;
                    }
                    return (land, q * w.SurfaceRadius(q));
                }
            }
        }
        return null;
    }

    public void _next(CreatureController cc)
    {
        if (_key is not null)
        {
            cc.DebugRemoveWild(_key);
        }
        _key = null;
        _i++;
        if (_i >= _count)
        {
            if (Trot || (_defs is not null))
            {
                _write("estado.txt", "fin");
                _phase = 9L;
                return;
            }
            _phase = 5L;
            _at = _clock;
            return;
        }
        _phase = 1L;
        _at = _clock;
    }

    public void _measure(CreatureBody b)
    {
        var g = b.Genome;
        double[] radii = b.Spine.Radii;
        double big = 0.0;
        foreach (double x in radii)
        {
            big = System.Math.Max(big, x);
        }
        double w = g.LegRadius;
        _log(($"{g.Species.Name} (#{g.Species.Number}): tamaño " + $"{D.ToStringAsFixed(g.Size, 2L)}, pata {D.ToStringAsFixed(g.LegLength, 2L)} " + $"u, grosor {D.ToStringAsFixed(w, 3L)} u, torso {D.ToStringAsFixed(big, 2L)} " + $"u (pata/torso {D.ToStringAsFixed((g.LegLength / big), 2L)}, " + $"grosor/torso {D.ToStringAsFixed((w / big), 2L)})."));
    }

    /// <summary>
    /// Cámara de lado (0) o de tres cuartos por delante (1), a una
    /// distancia según el largo del cuerpo.
    /// </summary>
    public void _frame(CreatureBody b, long view)
    {
        var c = b.Center;
        var up = c.Normalized();
        var fwd = b.Forward - (up * b.Forward.Dot(up));
        if (fwd.Length2 < 1e-8)
        {
            fwd = _dir.Clone();
        }
        fwd.Normalize();
        var side = up.Cross(fwd);
        side.Normalize();
        var g = b.Genome;
        double reach = System.Math.Max(g.SpineLength + g.TailLength * 0.5, g.LegLength * 2.2);
        double d = 1.2 + 1.5 * reach;
        double h = g.LegLength * 0.7;
        Vector3 toEye = (view == 0) ? side : (side + (fwd * 1.1));
        toEye.Normalize();
        // De lado, a la altura del lomo (para juzgar la silueta, §6).
        _eye = c + (toEye * d) + (up * ((view == 0) ? h * 0.6 : h + 0.15 * d));
        _look = c + (up * (h * 0.1));
        // En el agua, la cámara siempre arriba de la superficie, mirando
        // hacia abajo al lomo que asoma.
        if (_wetNow is not null)
        {
            _eye = c + (toEye * d) + (up * (0.6 + 0.45 * d));
        }
    }

    public void _stand(FlightWorld w, FlightState r, Vector3 at, Vector3 dir)
    {
        var up = at.Normalized();
        var f = dir - (up * dir.Dot(up));
        var o9_ = r;
        o9_.Position = up * (w.SurfaceRadius(up) + 0.3);
        o9_.Forward = f.Normalized();
        o9_.Speed = 0.0;
        o9_.Mode = MotionMode.Grounded;
        o9_.InWater = false;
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
                    for (double x = -26.0; x <= 14L && worst <= 0.35; x += 2L)
                    {
                        foreach (double y in DartList<double>.Of(new double[] { -8.0, 0.0, 8.0 }))
                        {
                            var q = ((up * h0) + (dir * x) + (side * y)).Normalized();
                            worst = w.IsWater(q) ? 99.0 : System.Math.Max(worst, System.Math.Abs((w.SurfaceRadius(q) - h0)));
                        }
                    }
                    if (worst <= 0.35)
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
        var o10_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o10_.Normalize();
        return o10_;
    }

    public static string _slug(string name)
    {
        return DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ToLowerCase(name), new DartRegExp("[áà]"), "a"), new DartRegExp("[éè]"), "e"), new DartRegExp("[íì]"), "i"), new DartRegExp("[óò]"), "o"), new DartRegExp("[úù]"), "u"), "ñ", "n"), new DartRegExp("[^a-z0-9]+"), "_");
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
