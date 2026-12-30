// Traducido de features/digging/presentation/dig_probe_run.dart.
#nullable disable
namespace Worldloom.Features.Digging.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// `--prueba-aplanar [carpeta]` (`picar.md` §12): con `--prueba`, al
/// cargar busca cerca una ladera de pasto, la nivela 4 × 4 u con tajos de
/// aplanar de verdad, funda una base y ara la huerta encima. Pasa por
/// tres vistas fijas (`antes`, `aplanado`, `huerta`): cuando cada una
/// está lista escribe su nombre en `estado.txt` para que un script de
/// afuera saque la foto; al final, «fin». Escribe `prueba_aplanar.txt`.
/// </summary>
public partial class DigProbeRun
{
    /// <summary>Medio lado del cuadro que se nivela (u).</summary>
    public const double Half = 2.0;
    public static readonly DartSet<Biome> _grassy = DartSet<Biome>.Of(new Biome[] { Biome.Meadow, Biome.Hills, Biome.Forest, Biome.DryGrass, Biome.Tundra });
    /// <summary>Dónde se mina: 2,2 u más arriba del cuadro aplanado.</summary>
    public const double _mineAlong = -4.2;
    public readonly DigController C;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public bool _hooked = false;
    public Vector3 _center;
    public Vector3 _up;
    public Vector3 _down;
    public Vector3 _across;
    public double _plane = 0.0;
    public double _slope = 0.0;
    public Vector3 _eye;
    public Vector3 _look;
    public readonly DartList<string> _lines = new DartList<string>();
    public long _good = 0;
    public long _bad = 0;
    public double _zoomedAt = -1.0;
    public readonly DartList<(Vector3, Vector3)> _still = new DartList<(Vector3, Vector3)>();
    /// <summary>
    /// Túnel desde la pared alta de la zanja hacia adentro de la loma, a
    /// 0,7 u bajo el suelo natural, como un jugador: rayo desde el ojo,
    /// golpe, avanzar.
    /// </summary>
    public Vector3 _tunnelStart;
    /// <summary>
    /// Túnel desde la pared alta de la zanja hacia adentro de la loma, a
    /// 0,7 u bajo el suelo natural, como un jugador: rayo desde el ojo,
    /// golpe, avanzar.
    /// </summary>
    public Vector3 _tunnelEnd;

    public DigProbeRun(DigController c)
    {
        this.C = c;
    }

    public string _dir
    {
        get => DigController.ProbeDir ?? DartDirectory.Current.Path;
    }

    public void Tick(double dt)
    {
        _clock += dt;
        if (!_hooked)
        {
            // La cámara después de todo lo demás (construcción la suelta cada
            // cuadro).
            _hooked = true;
            System.Action<double> previous = C.Game.OnBuildFrame;
            C.Game.OnBuildFrame = (double dt2) =>
            {
                if (previous is { } t1_) t1_(dt2);
                _camera();
            };
        }
        double t = _clock - _at;
        switch (_phase)
        {
            case 0:
                if (_clock < 20L || C.Game.LocalState.Mounted || (C.Game.LocalState.Rider.Mode != MotionMode.Grounded))
                {
                    return;
                }
                if (!_findSlope())
                {
                    _lines.Add("falla  No encontré una ladera de pasto de 8–20° cerca");
                    _end();
                    return;
                }
                _put(_center + (_across * (Half + 1.6)));
                var hoe = C.LevelTool;
                if (hoe is not null)
                {
                    _hold(hoe);
                }
                _view();
                _next();
                break;
            case 1:
                if (t > 5L)
                {
                    _write("estado.txt", "antes");
                    _next();
                }
                break;
            case 2:
                if (t > 2L)
                {
                    _flatten();
                    // Parado en lo aplanado, de cara a la loma, con la azada.
                    _put(_sq(Half - 0.6, Half - 0.6));
                    _next();
                }
                break;
            case 3:
                // Que los trozos se re-mallen.
                if (t > 6L)
                {
                    _write("estado.txt", "aplanado");
                    _next();
                }
                break;
            case 4:
                if (t > 2L)
                {
                    _farm();
                    _next();
                }
                break;
            case 5:
                if (t > 5L)
                {
                    _write("estado.txt", "huerta");
                    _next();
                }
                break;
            case 6:
                if (t > 2L)
                {
                    _hold(DigItems.Pico);
                    _mine();
                    _next();
                }
                break;
            case 7:
                if (t > 1L)
                {
                    // Al borde de la zanja, del lado bajo, con el pico.
                    _put(_at2(_mineAlong + 0.75, 1.3) * 1.0);
                    _viewTrench();
                    _next();
                }
                break;
            case 8:
                // Que los trozos se re-mallen.
                if (t > 6L)
                {
                    _write("estado.txt", "zanja");
                    _next();
                }
                break;
            case 9:
                if (t > 2L)
                {
                    _viewTunnel();
                    _next();
                }
                break;
            case 10:
                if (t > 4L)
                {
                    _write("estado.txt", "tunel");
                    _next();
                }
                break;
            case 11:
                if (t > 2L)
                {
                    // La cámara de siempre: el viajero parado en el fondo de la
                    // zanja (`picar.md` §6).
                    _eye = _look = null;
                    C.Game.FollowOverride(null, null, 0.0);
                    _put(_trenchAt(0.6) * 1.0);
                    _next();
                }
                break;
            case 12:
                if (t < 3L)
                {
                    return;
                }
                if (t < 5L)
                {
                    _still.Add((C._me.Clone(), C.Game.CameraPosition.Clone()));
                    return;
                }
                _checkStill();
                _write("estado.txt", "hoyo_quieto");
                _next();
                break;
            case 13:
                if (t > 2L)
                {
                    _end();
                }
                break;
        }
    }

    public void _next()
    {
        _phase++;
        _at = _clock;
    }

    public void _camera()
    {
        var eye = _eye;
        var look = _look;
        if ((eye is null) || (look is null))
        {
            return;
        }
        // En 3.ª persona: se ve al viajero con la herramienta (en 1.ª la
        // mano tapa la foto).
        if (C.Game.FirstPersonAmount > 0.5 && _clock - _zoomedAt > 0.6)
        {
            _zoomedAt = _clock;
            C.Game.Zoom(1.0);
        }
        C.Game.FollowOverride(eye, D.Also((look - eye), o2_ => { o2_.Normalize(); }), 1.0);
    }

    /// <summary>Pone [id] en la mano (lo trae a la barra; si no hay, lo da).</summary>
    public void _hold(string id)
    {
        var inv = C.Camp.Inventory;
        if (inv.Count(id) == 0)
        {
            inv.Add(id, 1L);
        }
        long? slot = inv.BringToBar(id, swapWith: () => 7);
        if (slot is not null)
        {
            C.Camp.Select(slot.Value);
        }
    }

    /// <summary>De tres cuartos, del lado bajo: se ve la caída y lo nivelado.</summary>
    public void _view()
    {
        _eye = _center + (_across * (-4.0)) + (_down * 3.2) + (_up * 2.6);
        _look = _center + (_up * 0.1);
    }

    /// <summary>Lleva al viajero a [to] (sobre el suelo).</summary>
    public void _put(Vector3 to)
    {
        var d = to.Normalized();
        var want = d * (C.SurfaceAt(d) + TravelerBody.FeetBelowCenter + 0.02);
        C.Game.Carry(want - C.Game.LocalState.Rider.Position);
    }

    /// <summary>Ejes del suelo en [up]: dos tangentes.</summary>
    public (Vector3, Vector3) _axes(Vector3 up)
    {
        Vector3 @ref = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e1 = up.Cross(@ref);
        e1.Normalize();
        var e2 = up.Cross(e1);
        e2.Normalize();
        return (e1, e2);
    }

    /// <summary>La dirección a (x, z) u de [up] sobre los ejes (e1, e2).</summary>
    public Vector3 _dirAt(Vector3 up, Vector3 e1, Vector3 e2, double x, double z)
    {
        return ((up * C._radius) + (e1 * x) + (e2 * z)).Normalized();
    }

    /// <summary>
    /// Una ladera de pasto de 8–20°, pareja y seca, en anillos de 10 u
    /// alrededor del viajero (hasta 400 u).
    /// </summary>
    public bool _findSlope()
    {
        var up0 = C._me.Normalized();
        var (a1, a2) = _axes(up0);
        for (long ring = 1; ring <= 40; ring++)
        {
            double r = ring * 10.0;
            long n = 8 + ring * 2;
            for (long k = 0; k < n; k++)
            {
                double ang = (k * 2 * System.Math.PI) / n;
                var up = _dirAt(up0, a1, a2, r * System.Math.Cos(ang), r * System.Math.Sin(ang));
                if (_trySite(up))
                {
                    return true;
                }
            }
        }
        return false;
    }

    public bool _trySite(Vector3 up)
    {
        var (e1, e2) = _axes(up);
        double h(double x, double z)
        {
            var d = _dirAt(up, e1, e2, x, z);
            (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
            (Biome Biome, LinearColor Color, double Radius, bool Wet) g2 = C._b.At(f.Face, f.U, f.V);
            if (g2.Wet || (!_grassy.Contains(g2.Biome)) || (DigRules.Layer(g2.Biome, g2.Color, 0L) != DigMaterial.Sod))
            {
                return DartDouble.Nan;
            }
            return g2.Radius;
        }
        const double s = 3.0;
        var hs = D.Build(new DartList<double>(), l3_ =>
        {
            foreach (double z in DartList<double>.Of(new double[] { -s, 0.0, s }))
            {
                foreach (double x in DartList<double>.Of(new double[] { -s, 0.0, s }))
                {
                    l3_.Add(h(x, z));
                }
            }
        });
        if (hs.Any((double v) => double.IsNaN(v)))
        {
            return false;
        }
        double gx = (hs[2] + hs[5] + hs[8] - hs[0] - hs[3] - hs[6]) / (6L * s);
        double gz = (hs[6] + hs[7] + hs[8] - hs[0] - hs[1] - hs[2]) / (6L * s);
        double slope = System.Math.Atan(System.Math.Sqrt(gx * gx + gz * gz));
        if (slope < ((8L * System.Math.PI) / 180L) || slope > ((20L * System.Math.PI) / 180L))
        {
            return false;
        }
        // Pareja: cada punto a ≤ 0,25 u del plano.
        for (long j = 0; j < 3; j++)
        {
            for (long i = 0; i < 3; i++)
            {
                double plane = hs[4] + gx * (i - 1) * s + gz * (j - 1) * s;
                if (System.Math.Abs((hs[j * 3 + i] - plane)) > 0.25)
                {
                    return false;
                }
            }
        }
        _up = up;
        _center = up * hs[4];
        double g = System.Math.Sqrt(gx * gx + gz * gz);
        var o4_ = ((e1 * ((-gx) / g)) + (e2 * ((-gz) / g)));
        o4_.Normalize();
        _down = o4_;
        var o5_ = up.Cross(_down);
        o5_.Normalize();
        _across = o5_;
        _slope = slope;
        return true;
    }

    /// <summary>
    /// La dirección a (x, z) u del centro en los ejes de la grilla de la
    /// base que se funda ahí (`BaseFrame`: x = arriba × (0,1,0)): el cuadro
    /// que se aplana coincide con las celdas de la huerta.
    /// </summary>
    public Vector3 _sq(double x, double z)
    {
        var (e1, e2) = _axes(_up);
        return (_center + (e1 * x) + (e2 * z)).Normalized();
    }

    /// <summary>La dirección a (a lo largo de la caída, de costado) u del centro.</summary>
    public Vector3 _at2(double along, double side)
    {
        return (_center + (_down * along) + (_across * side)).Normalized();
    }

    /// <summary>
    /// Nivela el cuadro al nivel del centro como un jugador: tajos en una
    /// rejilla de 0,7 u sobre la superficie, primero lo alto (corta) y
    /// después lo bajo (rellena), pasadas hasta que queda plano.
    /// </summary>
    public void _flatten()
    {
        var inv = C.Camp.Inventory;
        long count(string id)
        {
            return inv.Count(id);
        }
        var before = D.Build(new DartMap<string, long>(), l6_ =>
        {
            foreach (var id in DartList<string>.Of(new string[] { DigItems.Tierra, Items.Piedra, Items.Pedernal }))
            {
                l6_[id] = count(id);
            }
        });
        _plane = C.SurfaceAt(_center.Normalized());
        long taps = 0;
        long cutOnly = 0;
        double cut = 0.0;
        double fill = 0.0;
        double dev = 0.0;
        // Lo alto primero (corta y junta tierra), después lo bajo (rellena).
        double heightAt((double, double) q)
        {
            return C.SurfaceAt(_sq(q.Item1, q.Item2));
        }
        var spots = D.Build(new DartList<(double, double)>(), l7_ =>
        {
            for (long i = -3; i <= 3; i++)
            {
                for (long j = -3; j <= 3; j++)
                {
                    l7_.Add((i * 0.7, j * 0.7));
                }
            }
        });
        spots.Sort(((double, double) a, (double, double) b) => D.Compare(heightAt(b), heightAt(a)));
        for (long pass = 0; pass < 4; pass++)
        {
            foreach (var it8_ in spots)
            {
                double x = it8_.Item1;
                double z = it8_.Item2;
                var d = _sq(x, z);
                double s = C.SurfaceAt(d);
                if (System.Math.Abs((s - _plane)) < 0.02)
                {
                    continue;
                }
                (double Cut, bool CutOnly, double Fill)? r = C.FlattenAt(d * s, _plane);
                if (r is null)
                {
                    continue;
                }
                taps++;
                cut += r.Value.Cut;
                fill += r.Value.Fill;
                if (r.Value.CutOnly)
                {
                    cutOnly++;
                }
            }
            dev = _deviation();
            if (dev < 0.03)
            {
                break;
            }
        }
        var after = D.Build(new DartMap<string, long>(), l9_ =>
        {
            foreach (var id in before.Keys)
            {
                l9_[id] = count(id);
            }
        });
        string delta(string id, string name)
        {
            long n = after.Get(id).Value - before.Get(id).Value;
            return $"{((n >= 0) ? "+" : "")}{n} {name}";
        }
        _check(_slope >= ((8L * System.Math.PI) / 180L), $"Ladera de pasto: caída {D.ToStringAsFixed(((_slope * 180L) / System.Math.PI), 1L)}°");
        _lines.Add(($"       {taps} tajos de aplanar ({cutOnly} solo cortaron), " + $"corta {D.ToStringAsFixed(cut, 2L)} u³, rellena {D.ToStringAsFixed(fill, 2L)} u³; " + $"mochila: {delta(DigItems.Tierra, "tierra")}, " + $"{delta(Items.Piedra, "piedra")}, {delta(Items.Pedernal, "pedernal")}"));
        _check(dev <= 0.05, $"Desnivel en {D.S(2L * Half)} × {D.S(2L * Half)} u: {D.ToStringAsFixed(dev, 3L)} u (≤ 0,05)");
        long soil = 0;
        var seen = new DartSet<string>();
        foreach (double a in DartList<double>.Of(new double[] { -1.5, 0.0, 1.5 }))
        {
            foreach (double b in DartList<double>.Of(new double[] { -1.5, 0.0, 1.5 }))
            {
                var m = C.TopAt(_sq(a, b));
                if (m == DigMaterial.Soil)
                {
                    soil++;
                }
                seen.Add(m.EnumName);
            }
        }
        _check(soil == 9, $"Capa de arriba: tierra en {soil} de 9 ({seen.Join(", ")})");
    }

    /// <summary>La mayor diferencia con el nivel en el cuadro (rejilla de 0,25 u).</summary>
    public double _deviation()
    {
        double dev = 0.0;
        for (long i = -8; i <= 8; i++)
        {
            for (long j = -8; j <= 8; j++)
            {
                var d = _sq((i * Half) / 8L, (j * Half) / 8L);
                dev = System.Math.Max(dev, System.Math.Abs((C.SurfaceAt(d) - _plane)));
            }
        }
        return dev;
    }

    public void _farm()
    {
        long? found = (C.ProbeFoundBase is { } t10_ ? t10_(_center) : default(long?));
        if (found is null)
        {
            _check(false, "Base: no se pudo fundar en lo aplanado");
            return;
        }
        (long Ok, long Total, string Why)? r = (C.ProbeTill is { } t11_ ? t11_(_center, Half) : default((long Ok, long Total, string Why)?));
        if (r is null)
        {
            _check(false, "Huerta: sin granja");
            return;
        }
        _check(r.Value.Total > 0 && (r.Value.Ok == r.Value.Total), ($"Huerta: {r.Value.Ok} de {r.Value.Total} celdas aradas en lo aplanado" + $"{((r.Value.Why is null) ? "" : $" ({D.S(r.Value.Why)})")}"));
    }

    /// <summary>El fondo de la zanja (o lo que haya) a [side] u del medio.</summary>
    public Vector3 _trenchAt(double side)
    {
        var d = _at2(_mineAlong, side);
        return d * C.SurfaceAt(d);
    }

    /// <summary>
    /// Pica la columna [d] hacia abajo hasta [depth] u bajo el suelo
    /// natural (o hasta la roca dura) como un jugador: golpe donde mira,
    /// 0,08 u adentro. Lo que salió (con la hondura) y si llegó a la roca
    /// dura y a qué hondura.
    /// </summary>
    public (DartList<(DigMaterial, double)> Got, double? Hard) _digDown(Vector3 d, double depth)
    {
        DartList<(DigMaterial, double)> got = new DartList<(DigMaterial, double)>();
        double @base = C._baseAtDir(d);
        for (long guard = 0; guard < 400; guard++)
        {
            double s = C.SurfaceAt(d);
            if (@base - s >= depth)
            {
                break;
            }
            var center = d * (s - 0.08);
            if (DigOps.CarveAt(center, @base) is null)
            {
                C.DigAt(center, at: d * s);
                // el «tock» y el aviso
                return (Got: got, Hard: @base - s);
            }
            var m = C.DigAt(center, at: d * s);
            if (m is not null)
            {
                got.Add((m, @base - s));
            }
        }
        return (Got: got, Hard: (double?)(null));
    }

    public void _mine()
    {
        var inv = C.Camp.Inventory;
        long flint0 = inv.Count(Items.Pedernal);
        // Primero el pozo en el medio, hasta la roca dura: se ven todas las
        // capas desde el pasto.
        (DartList<(DigMaterial, double)> Got, double? Hard) pit = _digDown(_at2(_mineAlong, 0.0), 99.0);
        // Zanja: 7 columnas de 0,25 u de costado, 1 u de hondo.
        long hits = 0;
        for (long k = -3; k <= 3; k++)
        {
            if (k == 0)
            {
                continue;
            }
            hits += _digDown(_at2(_mineAlong, k * 0.25), 1.0).Got.Length;
        }
        double trenchFloor = C._baseAtDir(_at2(_mineAlong, 0.6)) - C.SurfaceAt(_at2(_mineAlong, 0.6));
        _check(trenchFloor > 0.8, $"Zanja: {hits} golpes que cavaron, fondo a {D.ToStringAsFixed(trenchFloor, 2L)} u");
        DartList<string> runs = new DartList<string>();
        DigMaterial last = default;
        long n = 0;
        double from = 0.0;
        double to = 0.0;
        void flush()
        {
            var l = last;
            if (l is null)
            {
                return;
            }
            runs.Add(($"{(DigRules.YieldOf(l) ?? l.EnumName)} ×{n} " + $"({D.ToStringAsFixed(from, 2L)}–{D.ToStringAsFixed(to, 2L)} u)"));
        }
        foreach (var it12_ in pit.Got)
        {
            var m = it12_.Item1;
            double depth = it12_.Item2;
            DigMaterial mm = (m == DigMaterial.Sod) ? DigMaterial.Soil : m;
            if (mm != last)
            {
                flush();
                last = mm;
                n = 0L;
                from = depth;
            }
            n++;
            to = depth;
        }
        flush();
        DigMaterial first = pit.Got.IsEmpty ? (DigMaterial)(null) : (DigMaterial)((((DigMaterial, double))(object)pit.Got.First).Item1);
        bool layersOk = ((first == DigMaterial.Sod) || (first == DigMaterial.Soil)) && pit.Got.IsNotEmpty && ((((DigMaterial, double))(object)pit.Got.Last).Item1 == DigMaterial.Stone);
        _check(layersOk, $"Pozo, capa por capa: {runs.Join(", ")}");
        double? hard = pit.Hard;
        _check((hard is not null) && System.Math.Abs((hard.Value - DigController.MaxDepth)) < 0.1, $"Roca dura a {((hard is { } t13_ ? D.ToStringAsFixed(t13_, 2L) : default(string)) ?? "—")} u bajo el suelo natural ({D.ToStringAsFixed(DigController.MaxDepth, 1L)})");
        _lines.Add($"       pedernal: +{inv.Count(Items.Pedernal) - flint0}");
        _tunnel();
    }

    public void _tunnel()
    {
        var d0 = _at2(_mineAlong, 0.5);
        var eye = d0 * (C._baseAtDir(d0) - 0.7);
        var look = -_down;
        var start = eye.Clone();
        Vector3 end = default;
        long swings = 0;
        while (swings < 60)
        {
            (Vector3 Point, bool Wet)? hit = C.Raycast(eye, look, 1.2);
            if (hit is null)
            {
                eye = eye + (look * 0.3);
                // Re-ajustar la altura: 0,7 u bajo el suelo natural.
                var d = eye.Normalized();
                eye = d * (C._baseAtDir(d) - 0.7);
                if (eye.DistanceTo(start) > 2.6)
                {
                    break;
                }
                continue;
            }
            swings++;
            C.DigAt(hit.Value.Point + (look * 0.08), at: hit.Value.Point);
            end = hit.Value.Point;
            if (hit.Value.Point.DistanceTo(start) > 2.6)
            {
                break;
            }
            eye = hit.Value.Point - (look * 0.45);
        }
        _tunnelStart = start;
        _tunnelEnd = end;
        double len = (end is null) ? 0.0 : end.DistanceTo(start);
        var mid = start + (look * (len * 0.5));
        bool air = C._density(mid) < 0L;
        bool roof = C._density(mid + (mid.Normalized() * 0.55)) > 0L;
        _check(len > 1.8 && air && roof, ($"Túnel: {D.ToStringAsFixed(len, 2L)} u en {swings} golpes, " + $"{(air ? "aire en el eje" : "SIN aire en el eje")}, " + $"{(roof ? "techo sólido" : "SIN techo")}"));
    }

    public void _viewTrench()
    {
        var m = _at2(_mineAlong, 0.0) * C._baseAtDir(_at2(_mineAlong, 0.0));
        _eye = m + (_down * 2.2) + (_across * 1.4) + (_up * 2.0);
        _look = m - (_up * 0.6);
    }

    public void _viewTunnel()
    {
        var s = _tunnelStart;
        var e = _tunnelEnd;
        if (s is null)
        {
            return;
        }
        var up = s.Normalized();
        _eye = s + (_down * 1.1) + (_across * 0.35) + (up * 0.55);
        _look = (e is null) ? s : s + ((e - s) * 0.3);
    }

    public void _checkStill()
    {
        double body = 0.0;
        double cam = 0.0;
        for (long i = 1; i < _still.Length; i++)
        {
            body = System.Math.Max(body, _still[i].Item1.DistanceTo(_still[i - 1].Item1));
            cam = System.Math.Max(cam, _still[i].Item2.DistanceTo(_still[i - 1].Item2));
        }
        bool ok = _still.Length > 10 && body <= 0.001 && cam <= 0.001;
        _check(ok, ($"Quieto en el fondo de la zanja ({_still.Length} cuadros): viajero " + $"{D.ToStringAsFixed((body * 1000L), 2L)} mm, cámara " + $"{D.ToStringAsFixed((cam * 1000L), 2L)} mm por cuadro (≤ 1)"));
    }

    public void _check(bool ok, string text)
    {
        if (ok)
        {
            _good++;
        }
        else
        {
            _bad++;
        }
        _lines.Add($"{(ok ? "bien " : "falla")}  {text}");
    }

    public void _end()
    {
        var head = $"Prueba de aplanar: {_good} bien, {_bad} fallas";
        _write("prueba_aplanar.txt", $"{head}\n{_lines.Join("\n")}\n");
        C.Camp.Say(head);
        _eye = _look = null;
        C.Game.FollowOverride(null, null, 0.0);
        _write("estado.txt", "fin");
        _phase = 99L;
    }

    public void _write(string name, string text)
    {
        try
        {
            new DartDirectory(_dir).CreateSync(recursive: true);
            new DartFile($"{_dir}{DartPlatform.PathSeparator}{name}").WriteAsStringSync(text);
        }
        catch (System.Exception _)
        {
        }
    }
}
