// Traducido de features/audio/presentation/music_controller.dart.
#nullable disable
namespace Worldloom.Features.Audio.Presentation;


/// <summary>
/// La música del mundo (`audio.md` §8, §8.8): cada 0,5 s mira dónde
/// estás y qué pasa, elige el tema (o el silencio de la pelea) y, si
/// cambia, se lo dice al isolate que la sintetiza. Cada cuadro cuenta
/// los pasos y los hilos de viento (§10). En el hilo del juego cuesta
/// casi nada.
/// </summary>
public partial class MusicController
{
    public static MusicController _live;
    public static double? _volume;
    public static double? _ambientVolume;
    /// <summary>
    /// El video por cuadros (`trailer.md` §6): la mezcla no suena, avanza
    /// con cada cuadro del juego y se graba en un `.wav`.
    /// </summary>
    public static bool Capture = false;
    public readonly WorldGame Game;
    /// <summary>Hay una pelea mía en curso.</summary>
    public readonly System.Func<bool> Fighting;
    public readonly MusicDirector _director = new MusicDirector();
    public DartSendPort _port;
    public bool _starting = false;
    public DartMap<string, object> _lastPlay;
    public double _acc = 0.0;
    bool? _menuSent;
    public ShrineField _shrines;
    public AmbientLevels _lastAmbient;
    public readonly StepClock _steps = new StepClock();
    public readonly SwimStrokes _swim = new SwimStrokes();
    /// <summary>Roce al deslizarse (`flight.md` «Deslizarse con C»).</summary>
    public double _slideRub = 0.0;
    public readonly DartRandom _rng = new DartRandom(5L);
    public long _mountSteps = 0;
    public long _mountBrush = 0;

    public MusicController(WorldGame game, System.Func<bool> fighting)
    {
        this.Game = game;
        this.Fighting = fighting;
        _live = this;
    }

    /// <summary>El isolate ya está (en [capture], para no perder el principio).</summary>
    public static bool Ready
    {
        get => (_live is { } t1_ ? t1_._port : default(DartSendPort)) is not null;
    }

    /// <summary>Desde ahora se graba (en [capture]).</summary>
    public static void StartRecording()
    {
        if (_live is { } t2_) t2_._send(new DartMap<string, object> { { "record", true } });
    }

    /// <summary>Hasta acá se graba (el último cuadro del video).</summary>
    public static void StopRecording()
    {
        if (_live is { } t3_) t3_._send(new DartMap<string, object> { { "record", false } });
    }

    /// <summary>Escribe el `.wav` grabado en [path]; true si quedó.</summary>
    public static async Task<bool> SaveRecording(string path)
    {
        var port = (_live is { } t4_ ? t4_._port : default(DartSendPort));
        if (port is null)
        {
            return false;
        }
        var rx = new DartReceivePort();
        port.Send(new DartMap<string, object> { { "save", path }, { "reply", rx.SendPort } });
        try
        {
            var ok = await rx.First.Timeout(new DartDuration(seconds: 20L));
            return D.Eq(ok, true);
        }
        catch (DartTimeoutException)
        {
            return false;
        }
        finally
        {
            rx.Close();
        }
    }

    /// <summary>Manda un efecto al isolate (`audio.md` §10); sin isolate, nada.</summary>
    public static void PlaySfx(SfxEvent e)
    {
        if (_live is { } t5_) t5_._send(new DartMap<string, object> { { "sfx", e.ToList() } });
    }

    /// <summary>Un mensaje para la voz de los titanes (§13).</summary>
    public static void SendTitan(DartMap<string, object> m) => _live?._send(m);

    /// <summary>Volumen de la música (0..1; por defecto 0,6), guardado en ajustes.</summary>
    public static double Volume
    {
        get => (_volume ??= D.Clamp((double)(MusicSettingsStore.LoadVolume() ?? 0.6), 0.0, 1.0));
        set
        {
            _volume = D.Clamp((double)@value, 0.0, 1.0);
            if (_live is { } t6_) t6_._send(new DartMap<string, object> { { "volume", _volume } });
        }
    }

    public static void SaveVolume()
    {
        MusicSettingsStore.SaveVolume(Volume);
    }

    /// <summary>
    /// Volumen del ambiente (0..1; por defecto 0,6), guardado en ajustes
    /// (`audio.md` §9.2).
    /// </summary>
    public static double AmbientVolume
    {
        get => (_ambientVolume ??= D.Clamp((double)(MusicSettingsStore.LoadAmbientVolume() ?? 0.6), 0.0, 1.0));
        set
        {
            _ambientVolume = D.Clamp((double)@value, 0.0, 1.0);
            if (_live is { } t7_) t7_._send(new DartMap<string, object> { { "ambientVolume", _ambientVolume } });
        }
    }

    public static void SaveAmbientVolume()
    {
        MusicSettingsStore.SaveAmbientVolume(AmbientVolume);
    }

    /// <summary>Un cuadro del juego.</summary>
    public void Frame(double dt)
    {
        if (Capture)
        {
            _send(new DartMap<string, object> { { "render", dt } });
        }
        _effects(dt);
        _acc += dt;
        if (_acc < 0.5)
        {
            return;
        }
        double step = _acc;
        _acc = 0.0;
        _start();
        if (_port is not null && _menuSent != GameSounds.InMenu)
        {
            _menuSent = GameSounds.InMenu;
            _send(new DartMap<string, object> { { "menu", GameSounds.InMenu } });
        }
        MusicContext c = default;
        AmbientContext a = default;
        try
        {
            _ = (c, a) = _context();
        }
        catch (System.Exception _)
        {
            return;
        }
        // Ambiente (§9): se manda si algo cambió; el isolate funde.
        var levels = AmbientDirector.Levels(a);
        var last = _lastAmbient;
        if ((last is null) || (!last.Near(levels)))
        {
            _lastAmbient = levels;
            _send(new DartMap<string, object> { { "ambient", levels.ToList() } });
        }
        (double FadeIn, double FadeOut, MusicTheme Theme)? change = _director.Update(c, step);
        if (change is null)
        {
            return;
        }
        _lastPlay = new DartMap<string, object>
        {
            { "play", (change.Value.Theme is { } t8_ ? t8_.EnumName : default(string)) },
            { "in", change.Value.FadeIn },
            { "out", change.Value.FadeOut },
        };
        _send(_lastPlay);
    }

    /// <summary>Pasos, roce de hierbas y soplo de los hilos (§10.2–§10.4).</summary>
    public void _effects(double dt)
    {
        if (_port is null)
        {
            return;
        }
        try
        {
            var s = Game.LocalState;
            var body = s.Active;
            double speed = System.Math.Abs(body.Speed);
            bool moving = body.IsGrounded && (!body.InWater) && speed > SfxRules.MinStepSpeed;
            double cycles = s.Mounted ? SfxRules.BirdCycles : SfxRules.TravelerCycles(speed);
            bool sliding = (!s.Mounted) && body.Sliding && body.IsGrounded;
            if (Game.OnCreature)
            {
                // En una criatura suenan sus patas al pisar, no un reloj
                // (§10.2): así el galope suena «ta-ta-tam».
                long td = Game.CreatureTouchdowns;
                long n = td - _mountSteps;
                _mountSteps = td;
                if (n > 0 && n < 8 && body.IsGrounded && (!body.InWater))
                {
                    // El roce de hierbas, una vez por ciclo, no por pata.
                    _mountBrush += n;
                    bool brush = _mountBrush >= 4;
                    if (brush)
                    {
                        _mountBrush = 0L;
                    }
                    _footstep(body.Position, mounted: true, size: Game.CreatureSize, brush: brush);
                }
            }
            else if (_steps.Advance(dt, cycles, moving: moving && (!sliding)) > 0)
            {
                _footstep(body.Position, mounted: s.Mounted);
            }
            // Nadando (§10.11): una brazada grave y lenta cada tanto, del
            // viajero, del ave o de la montura (más grave si es grande, no más
            // fuerte). Buceando, nada: abajo todo va apagado.
            var stroke = _swim.Step(dt, swimming: (!body.IsDiving) && (s.Mounted ? body.InWater : body.Afloat), speed: speed, size: Game.OnCreature ? Game.CreatureSize : (s.Mounted ? 1.6 : 0.0));
            if (stroke is not null)
            {
                PlaySfx(stroke);
            }
            // Deslizando: un roce suave y seguido, más fuerte con la rapidez.
            _slideRub -= dt;
            if (sliding && _slideRub <= 0L)
            {
                _slideRub = 0.11;
                PlaySfx(new SfxEvent(SfxKind.Brush, gain: D.Clamp((double)(0.15 + 0.05 * speed), 0.0, 0.5), pitch: 0.7 + 0.03 * speed, pan: 0.5));
            }
            var wisps = Game.WindWisps;
            if (wisps is not null)
            {
                // En calma el soplo casi no se oye; con la brisa, sí (§9.5).
                double breeze = 0.3 + 0.7 * _wind(body.Position).Gust;
                foreach (double life in wisps.TakeBirths())
                {
                    if (wisps.Strength < 0.05)
                    {
                        continue;
                    }
                    bool side = _rng.NextBool();
                    PlaySfx(new SfxEvent(SfxKind.Whoosh, gain: wisps.Strength * breeze * (0.6 + 0.4 * _rng.NextDouble()), pan: side ? 0.15 : 0.85, length: life));
                }
            }
        }
        catch (System.Exception _)
        {
        }
    }

    /// <summary>
    /// La ráfaga y el viento base donde está el jugador (§9.5): del clima
    /// si lo da, si no del reloj de brisas.
    /// </summary>
    public (double Base, double Gust) _wind(Vector3 pos)
    {
        double t = Game.WorldTime;
        return (GameSounds.WindAt is { } t9_ ? t9_(pos, t) : default((double Base, double Gust)?)) ?? (Base: 0.0, Gust: Breeze.At(t));
    }

    /// <summary>
    /// [size]: el tamaño de la criatura montada (más grande, más grave);
    /// 0 en el ave.
    /// </summary>
    public void _footstep(Vector3 pos, bool mounted, double size = 0.0, bool brush = true)
    {
        var dir = pos.Normalized();
        var world = Game.FlightWorld;
        double ground = world.SurfaceRadius(dir);
        var sample = world.Sampler.Sample(dir.X, dir.Y, dir.Z);
        var c = sample.Color;
        var surface = SfxRules.Surface(sample.Biome, r: c.R, g: c.G, b: c.B, underSea: ground < world.SeaRadius);
        // El viajero (1,8 ×) pisa grave; la montura, más grave y fuerte.
        // Corriendo, cada apoyo pesa: más grave, no más seguido (§10.2).
        double run = mounted ? 0.0 : D.Clamp((double)((System.Math.Abs(Game.LocalState.Active.Speed) - 2.2) / 2L), 0.0, 1.0);
        double pitch = (size > 0L) ? D.Clamp((double)(0.75 / System.Math.Sqrt(size)), 0.45, 0.9) : mounted ? 0.65 : 0.85 - 0.1 * run;
        double pan = 0.5 + ((_steps.Foot == 0) ? -0.06 : 0.06);
        PlaySfx(new SfxEvent(SfxKind.Step, surface: surface, gain: (size > 0L) ? 0.45 : (mounted ? 1.2 : 0.9 - 0.15 * run), pitch: pitch, pan: pan));
        bool tall = (GameSounds.TallPlantsNear is { } t10_ ? t10_(pos, SfxRules.BrushRadius) : default(bool?)) ?? false;
        double rub = brush ? SfxRules.Brush(tallPlants: tall, surface: surface) : 0.0;
        if (rub > 0L)
        {
            PlaySfx(new SfxEvent(SfxKind.Brush, gain: rub, pitch: pitch, pan: pan));
        }
    }

    public void Dispose()
    {
        _send(new DartMap<string, object> { { "stop", true } });
        _port = null;
        if (D.Identical(_live, this))
        {
            _live = null;
        }
    }

    public void _start()
    {
        if (_starting)
        {
            return;
        }
        _starting = true;
        MusicEngineLib.SpawnMusicEngine(capture: Capture).Then((DartSendPort port) =>
        {
            if ((port is null) || (!D.Identical(_live, this)))
            {
                if (port is { } t11_) t11_.Send(new DartMap<string, bool> { { "stop", true } });
                return;
            }
            _port = port;
            port.Send(new DartMap<string, double> { { "volume", Volume } });
            port.Send(new DartMap<string, double> { { "ambientVolume", AmbientVolume } });
            var amb = _lastAmbient;
            if (amb is not null)
            {
                port.Send(new DartMap<string, DartList<double>> { { "ambient", amb.ToList() } });
            }
            var play = _lastPlay;
            if (play is not null)
            {
                port.Send(play);
            }
        });
    }

    public void _send(DartMap<string, object> m)
    {
        if (_port is { } t12_) t12_.Send(m);
    }

    public (MusicContext, AmbientContext) _context()
    {
        var s = Game.LocalState;
        var pos = s.Active.Position;
        var dir = pos.Normalized();
        var world = Game.FlightWorld;
        double ground = world.SurfaceRadius(dir);
        var biome = world.Sampler.Sample(dir.X, dir.Y, dir.Z).Biome;
        var cfg = Game.Config;
        if (cfg is not null)
        {
            _shrines ??= HomeShrineLib.ShrineFieldOf(world.Sampler);
        }
        var shrines = _shrines;
        bool forest = (biome == Biome.Forest) || (biome == Biome.ColdForest) || (biome == Biome.Swamp);
        double height = pos.Length - ground;
        var (water, sea) = _waterAround(world, pos);
        (double Base, double Gust) wind = _wind(pos);
        var music = new MusicContext(daylight: Game.Daylight, flying: s.Mounted && (!s.Bird.Body.IsGrounded), heightAboveGround: height, forest: forest, nearShrine: (shrines is not null) && shrines.Near(Vector3.Copy(pos), MusicDirector.ShrineRadius).IsNotEmpty, fighting: Fighting());
        return (music, new AmbientContext(heightAboveGround: height, speed: s.Active.Velocity.Length, daylight: Game.Daylight, forest: forest, cloud: Game.CloudInside, breeze: wind.Gust, windBase: wind.Base, underwater: Game.UnderwaterAmount, water: water, sea: sea));
    }

    /// <summary>
    /// Cuánta agua hay cerca (§9.6): 8 rumbos a 2, 5 y 10 u (los cercanos
    /// pesan más), más el punto mismo. Cada ½ s: 25 preguntas, barato.
    /// También cuánto es mar (la marejada más alta en los puntos con agua:
    /// parado en la arena, la del punto mismo es casi 0).
    /// </summary>
    public static (double, double) _waterAround(PlanetFlightWorld w, Vector3 pos)
    {
        var up = pos.Normalized();
        var t = ((System.Math.Abs(up.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 0.0, 1.0)).Cross(up);
        t.Normalize();
        var b = up.Cross(t);
        b.Normalize();
        double r = pos.Length;
        double got = 0.0;
        double all = 1.0;
        double sea = 0.0;
        void probe(Vector3 d, double weight)
        {
            if (!w.IsWater(d))
            {
                return;
            }
            got += weight;
            sea = System.Math.Max(sea, w.Sampler.Swell(d.X, d.Y, d.Z));
        }
        probe(up, 1.0);
        var rings = DartList<(double, double)>.Unmodifiable(new (double, double)[] { (2.0, 1.0), (5.0, 0.7), (10.0, 0.4) });
        foreach (var it13_ in rings)
        {
            double dist = it13_.Item1;
            double weight = it13_.Item2;
            for (long k = 0; k < 8; k++)
            {
                double a = (k * System.Math.PI) / 4L;
                var p = (pos + (t * (dist * System.Math.Cos(a))) + (b * (dist * System.Math.Sin(a))));
                p.Scale(1L / r);
                p.Normalize();
                probe(p, weight);
                all += weight;
            }
        }
        return (D.Clamp((double)((got / all) * 1.4), 0.0, 1.0), sea);
    }
}
