// Traducido de features/map/presentation/map_photo.dart.
#nullable disable
namespace Worldloom.Features.Map.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// `--foto-mapa &lt;carpeta&gt;` (`mapa_y_marcas.md` §9): con `--prueba`, el
/// minimapa recién empezado y tras un vuelo alto, el mapa grande (cerca y
/// lejos), la vista por el catalejo al poner una marca con haz, y el haz
/// de lejos y de cerca. Cada vista se anuncia en `estado.txt` (para la
/// captura de afuera); los números van a `medidas.txt`.
/// </summary>
public partial class MapPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    public static MapPhoto _run;
    public double _clock = 0.0;
    public double _at = 0.0;
    public double _diag = 0.0;
    public double _shotAt = -99.0;
    public long _phase = 0;
    public Vector3 _home;
    public Vector3 _hold;
    public Vector3 _flyDir;
    public Vector3 _aimF;
    public long _leg = 0;
    public MapMark _beamMark;
    public string _lastShot;

    public struct CtorPrivate { }
    public MapPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new MapPhoto(default(MapPhoto.CtorPrivate));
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
        var camp = CampController.Live;
        var map = MapController.Live;
        if ((camp is null) || (map is null))
        {
            return true;
        }
        var game = camp.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return true;
        }
        _clock += dt;
        var rider = game.LocalState.Rider;
        // Sostener al viajero donde lo puse (en lo alto, o quieto).
        var hold = _hold;
        if (hold is not null)
        {
            rider.Position.SetFrom(hold);
            rider.Speed = 0.0;
        }
        // Tras pedir una foto, nada cambia 1,5 s (la toma es externa).
        if (_clock - _shotAt < 1.5)
        {
            return true;
        }
        double since = _clock - _at;
        void next()
        {
            _phase++;
            _at = _clock;
        }
        switch (_phase)
        {
            case 0:
                if (_clock - _diag > 5L)
                {
                    _diag = _clock;
                    _log(($"t={D.ToStringAsFixed(_clock, 0L)} s: isolate " + $"{(map.WorkerReady ? "listo" : "no")}, " + $"{D.L(map.Explored.Value)} celdas, error: {(map.LastError ?? "-")}"));
                }
                if (_clock < 14L || (D.L(map.Explored.Value) == 0))
                {
                    return true;
                }
                if (since < 4L)
                {
                    return true;
                }
                _home = rider.Position.Clone();
                _log($"Al empezar: {D.L(map.Explored.Value)} celdas cartografiadas.");
                _shot("minimapa_inicio");
                next();
                break;
            case 1:
                // Un «vuelo» en lo alto: cinco puntos a 600 u sobre el suelo, cada
                // 600 u, mirando adelante (§3.2: el radio crece con la altura).
                if (since < 1.5)
                {
                    return true;
                }
                var up = _home.Normalized();
                _flyDir ??= ((System.Func<Vector3>)(() =>
                {
                    var f3 = game.CameraHeading - (up * game.CameraHeading.Dot(up));
                    return (f3.Length2 > 1e-6) ? f3.Normalized() : Vector3.Create(1.0, 0.0, 0.0);
                }))();
                if (_leg < 5)
                {
                    double ang3 = ((_leg + 1) * 600) / map.PlanetRadius;
                    var d4 = ((up * System.Math.Cos(ang3)) + (_flyDir * System.Math.Sin(ang3)));
                    d4.Normalize();
                    double ground = System.Math.Max(game.FlightWorld.FloorRadius(d4), game.FlightWorld.SurfaceRadius(d4));
                    _hold = d4 * (ground + 600L);
                    rider.Mode = MotionMode.Airborne;
                    _leg++;
                    _at = _clock;
                    return true;
                }
                // De vuelta al suelo, al inicio.
                _hold = _home.Clone();
                rider.Mode = MotionMode.Grounded;
                next();
                break;
            case 2:
                // Que el isolate pinte todo lo nuevo.
                if (since < 8L)
                {
                    return true;
                }
                _log($"Tras el vuelo alto: {D.L(map.Explored.Value)} celdas.");
                _shot("minimapa_vuelo");
                next();
                break;
            case 3:
                if (since < 1.5)
                {
                    return true;
                }
                // Abrir el mapa (centrado en ti) y poner dos marcas desde él.
                map.Open();
                var p = map.BigProjection;
                var at1 = p.ToSphere(250.0, 120.0);
                map.Icon.Value = MarkIcon.Casa;
                map.ClickAt(at1, 0.0001);
                map.Icon.Value = MarkIcon.Bandera;
                map.ClickAt(p.ToSphere(-400.0, 500.0), 0.0001);
                // Lugares de ejemplo donde ya entraste (§5.3).
                map.Places = DartList<MapPlace>.Of(new MapPlace[]
                {
                    new MapPlace(MapPlaceKind.Ciudad, p.ToSphere(700.0, 750.0), "Rennota"),
                    new MapPlace(MapPlaceKind.Pueblo, p.ToSphere(-800.0, -300.0), "Tirvanel"),
                    new MapPlace(MapPlaceKind.Ruina, p.ToSphere(600.0, -700.0), "Ruinas de Oru"),
                    new MapPlace(MapPlaceKind.Santuario, p.ToSphere(100.0, -350.0)),
                });
                next();
                break;
            case 4:
                if (since < 3L)
                {
                    return true;
                }
                // La foto primero; la acción, pasada la espera de la toma.
                if (_lastShot != "mapa_grande")
                {
                    _shot("mapa_grande");
                    return true;
                }
                map.ZoomBig(5.0);
                next();
                break;
            case 5:
                if (since < 3L)
                {
                    return true;
                }
                if (_lastShot != "mapa_grande_lejos")
                {
                    _shot("mapa_grande_lejos");
                    return true;
                }
                map.Close();
                next();
                break;
            case 6:
                // El catalejo en la mano, mirando un poco abajo, lejos.
                if (since < 1L)
                {
                    return true;
                }
                var inv = camp.Inventory;
                inv.Add(MapItems.Catalejo, 1L);
                long slot = inv.Slots.IndexWhere((ItemStack s) => (s is { } t1_ ? t1_.Id : default(string)) == MapItems.Catalejo);
                if (slot >= Inventory.HotbarSize)
                {
                    const long bar = 7;
                    var tmp = inv.Slots[bar];
                    inv.Slots[bar] = inv.Slots[slot];
                    inv.Slots[slot] = tmp;
                    inv.Revision++;
                    slot = bar;
                }
                camp.Select(slot);
                next();
                break;
            case 7:
                // Mirar el suelo a ~500 u hacia atrás (al empezar se mira una
                // roca a 3 u).
                var eye = game.CameraPosition;
                var up2 = eye.Normalized();
                var f2 = (_aimF ??= D.Also(-(game.CameraHeading - (up2 * game.CameraHeading.Dot(up2))), o2_ => { o2_.Normalize(); }));
                double ang2 = 500L / map.PlanetRadius;
                var d = ((up2 * System.Math.Cos(ang2)) + (f2.Normalized() * System.Math.Sin(ang2)));
                d.Normalize();
                var target = d * System.Math.Max(game.FlightWorld.FloorRadius(d), game.FlightWorld.SurfaceRadius(d));
                var v = (target - eye);
                v.Normalize();
                // Lazo cerrado con la vista real (la cámara no mira donde dice
                // su `lookPitch` en tercera persona): corrige media diferencia.
                double want = -System.Math.Asin(D.Clamp((double)v.Dot(up2), -1.0, 1.0));
                double cur = -System.Math.Asin(D.Clamp((double)game.CameraLook.Dot(up2), -1.0, 1.0));
                var h = game.CameraHeading;
                double yaw = System.Math.Atan2(h.Cross(f2).Dot(up2), h.Dot(f2));
                double dp = (want - cur) * 0.4;
                game.Look((yaw * 0.3) / FollowCamera.Sensitivity, (FollowCamera.InvertY ? -dp : dp) / FollowCamera.Sensitivity);
                if (since < 3L)
                {
                    return true;
                }
                camp.Use();
                // mirar
                next();
                break;
            case 8:
                if (since < 1.2)
                {
                    return true;
                }
                map.Icon.Value = MarkIcon.Gema;
                camp.Use();
                // marcar
                var marks = map.Marks.All;
                _beamMark = marks.IsEmpty ? (MapMark)(null) : (MapMark)(((MapMark)(object)marks.Last));
                double? d3 = ((((double? Distance, bool OnMark, double Zoom)?)(object)map.Spy.Value) is { } t3_ ? t3_.Distance : default(double?));
                _log(($"Catalejo: marca a {((d3 is { } t4_ ? D.ToStringAsFixed(t4_, 0L) : default(string)) ?? "-")} u " + $"(haz: {D.S((_beamMark is { } t5_ ? ((bool?)t5_.Beam) : default(bool?)))})."));
                next();
                break;
            case 9:
                if (since < 1L)
                {
                    return true;
                }
                _shot("catalejo");
                next();
                break;
            case 10:
                if (since < 1.5)
                {
                    return true;
                }
                map.StopSpy();
                next();
                break;
            case 11:
                if (since < 1.5)
                {
                    return true;
                }
                _shot("haz_lejos");
                next();
                break;
            case 12:
                // A 80 u del haz, mirándolo.
                var m = _beamMark;
                if (m is null)
                {
                    next();
                    return true;
                }
                var to = m.Dir;
                var from = _home.Normalized();
                var f = to - from;
                var o6_ = (f - (from * f.Dot(from)));
                o6_.Normalize();
                f = o6_;
                double ang = System.Math.Max(0.0, System.Math.Acos(D.Clamp((double)from.Dot(to), -1.0, 1.0)) - (80L / map.PlanetRadius));
                var d2 = ((from * System.Math.Cos(ang)) + (f * System.Math.Sin(ang)));
                d2.Normalize();
                _hold = d2 * (System.Math.Max(game.FlightWorld.FloorRadius(d2), game.FlightWorld.SurfaceRadius(d2)) + 0.12);
                rider.Forward = f;
                rider.Mode = MotionMode.Grounded;
                next();
                break;
            case 13:
                if (since < 3L)
                {
                    return true;
                }
                _shot("haz_cerca");
                next();
                break;
            case 14:
                if (since < 1.5)
                {
                    return true;
                }
                _hold = null;
                _write("estado.txt", "fin");
                return false;
        }
        return true;
    }

    public void _shot(string name)
    {
        if (_lastShot == name)
        {
            return;
        }
        _lastShot = name;
        _shotAt = _clock;
        _write("estado.txt", name);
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
