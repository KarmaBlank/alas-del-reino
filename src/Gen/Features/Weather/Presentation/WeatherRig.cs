// Traducido de features/weather/presentation/weather_rig.dart.
#nullable disable
namespace Worldloom.Features.Weather.Presentation;


/// <summary>
/// El clima en la escena (`clima.md` §10): mide el clima donde está la
/// cámara y lo reparte a nubes, luz, lluvia, rayos, mar y suelo. El juego
/// lo llama una vez por cuadro; lo pesado (las partículas, los charcos)
/// vive en la GPU.
/// </summary>
public partial class WeatherRig
{
    /// <summary>`WL_VIENTO`: `calma`, `brisa`, `ventoso`, `tormenta` o un número.</summary>
    public static readonly DartMap<string, double> WindNamed = new DartMap<string, double> { { "calma", 0.0 }, { "brisa", 0.3 }, { "ventoso", 0.65 }, { "tormenta", 1.0 } };
    /// <summary>
    /// `WL_SIN_TECHOS=1`: sin el mapa de techos (para comparar en las
    /// fotos, §10.11).
    /// </summary>
    public static readonly bool _noRoofs = DartPlatform.Environment["WL_SIN_TECHOS"] == "1";
    /// <summary>
    /// Cuánto baja la base de las nubes con [WeatherSample.cloudLower] = 1
    /// (u): de 50 a 32 sobre el mar, nubes de tormenta bajas y altas.
    /// </summary>
    public const double LowerBy = 18.0;
    public static readonly Vector3 _grey = Vector3.Create(0.55, 0.58, 0.62);
    /// <summary>
    /// La capa de nubes para el clima de ahora, o null si casi no cambió
    /// desde la última (así los materiales se tocan solo cada tanto).
    /// Cobertura fija de la capa baja (null: la del clima). Solo para fotos
    /// que piden el cielo despejado (`fauna_por_planeta.md` §7.1).
    /// </summary>
    public static double? PhotoCoverage;
    public RainRenderer _rain;
    public LightningRenderer _bolt;
    /// <summary>La semilla del mundo (el viento sale de ella, `clima.md` §11).</summary>
    public readonly long Seed;
    /// <summary>
    /// El viento donde está la cámara ahora (`clima.md` §11): rumbo, fondo
    /// del clima de ahí y la ráfaga que pasa. **El sonido lee esto**
    /// (`wind.gust` 0..1, `wind.strength` 0..1), no inventa ráfagas.
    /// </summary>
    public WindSample Wind = WindSample.Calm;
    /// <summary>Las ráfagas cercanas para el pasto y los árboles (§11.3).</summary>
    public readonly global::Worldloom.Features.Weather.Presentation.WindUniforms WindUniforms = new global::Worldloom.Features.Weather.Presentation.WindUniforms();
    /// <summary>
    /// Fuerza de fondo fija (`WL_VIENTO` o `--foto-rafaga`); null: la del
    /// clima del lugar.
    /// </summary>
    public double? WindBaseOverride;
    /// <summary>El planeta (para la nieve de siempre de las cimas).</summary>
    public readonly TerrainSampler Sampler;
    /// <summary>Huellas en la nieve cerca de la cámara (`clima.md` §10.8).</summary>
    public readonly SnowTrails Trails = new SnowTrails();
    /// <summary>
    /// El mapa de techos de la lluvia (§10.11) para `rain.fmat` y
    /// `terrain.fmat`.
    /// </summary>
    public readonly global::Worldloom.Features.Weather.Presentation.ShelterUniforms ShelterUniforms = new global::Worldloom.Features.Weather.Presentation.ShelterUniforms();
    /// <summary>Los uniformes de nieve y huellas para `terrain.fmat`.</summary>
    public readonly global::Worldloom.Features.Weather.Presentation.SnowUniforms SnowUniforms = new global::Worldloom.Features.Weather.Presentation.SnowUniforms();
    /// <summary>Nieve de siempre bajo cada caminante: (dónde se midió, cuánta).</summary>
    public readonly DartMap<object, (Vector3, double)> _oldSnow = new DartMap<object, (Vector3, double)>();
    /// <summary>Los rayos que ve este jugador (deterministas, `clima.md` §10.4).</summary>
    public LightningSchedule Lightning;
    public readonly StormHazard _hazard = new StormHazard();
    public double? _prevTime;
    public readonly DartRandom _rnd = new DartRandom();
    /// <summary>
    /// Un rayo le pegó al jugador (vuela sobre las nubes en plena
    /// tormenta, tras dos avisos): el juego le quita [damage] de vida.
    /// </summary>
    public System.Action<double> OnHurt;
    /// <summary>
    /// Cuánto alumbran ahora los rayos (0..1): el juego aclara las nubes y
    /// la luz del cielo con esto.
    /// </summary>
    public double Flash = 0.0;
    /// <summary>
    /// Nodos para precompilar en la pantalla de carga (`warmUpExtras`): el
    /// motor salta lo oculto, y la lluvia empieza oculta. Son copias que
    /// ninguna escena tiene.
    /// </summary>
    private DartList<Node> WarmUpNodesLate;
    private bool WarmUpNodesLateSet;
    public DartList<Node> WarmUpNodes
    {
        get
        {
            if (!WarmUpNodesLateSet) { WarmUpNodesLate = D.Build(new DartList<Node>(), l1_ =>
            {
                if (_rain is not null)
                {
                    l1_.Add(new Node(name: "rain-warm-up", mesh: _rain.Root.Mesh));
                }
                if (_bolt is not null)
                {
                    l1_.Add(new Node(name: "lightning-warm-up", mesh: _bolt.Root.Mesh));
                }
            }); WarmUpNodesLateSet = true; }
            return WarmUpNodesLate;
        }
        set { WarmUpNodesLate = value; WarmUpNodesLateSet = true; }
    }
    public readonly WeatherField Field;
    public readonly WeatherState State;
    public WeatherTracker Tracker;
    /// <summary>La capa de nubes de cielo limpio (la de `clouds.md`).</summary>
    public readonly CloudField BaseClouds;
    public CloudField _lastClouds;
    /// <summary>El clima alrededor, para que cada nube use el de su lugar (`clouds.md` §15).</summary>
    public global::Worldloom.Features.Weather.Domain.WeatherMap Around;
    WeatherOverride _mapped;
    /// <summary>Cuánto se abre el cielo aquí por una montaña grande (`clouds.md` §17.3).</summary>
    double _open;

    public WeatherRig(TerrainSampler sampler, long seed, CloudField baseClouds)
    {
        this.Sampler = sampler;
        this.Seed = seed;
        this.BaseClouds = baseClouds;
        this.Field = new WeatherField(seed: seed, region: new PlanetWeatherRegion(sampler));
        this.State = new WeatherState(seed: seed);
        Tracker = new WeatherTracker(Field, State);
        Around = new global::Worldloom.Features.Weather.Domain.WeatherMap((Vector3 p, double t) => State.IntensityAt(Field, p, t), (Vector3 p) => MountainSky.Open(sampler.Config.Massifs, p, sampler.Config.Radius));
        Lightning = new LightningSchedule(new LightningField((Vector3 p, double t) => State.IntensityAt(Field, p, t)), BaseClouds.SeaRadius);
    }

    /// <summary>El clima con sus piezas de dibujo ya cargadas (lluvia).</summary>
    public static async Task<WeatherRig> Create(TerrainSampler sampler, long seed, CloudField baseClouds)
    {
        var rig = new WeatherRig(sampler: sampler, seed: seed, baseClouds: baseClouds);
        rig._rain = await RainRenderer.Create();
        rig._bolt = await LightningRenderer.Create();
        return rig;
    }

    /// <summary>
    /// La ráfaga (0..1) en [p] al tiempo [time], con el fondo de donde
    /// está la cámara (para los hilos de viento y lo que pase cerca).
    /// </summary>
    public double WindGustAt(Vector3 p, double time)
    {
        return WindField.GustAt(p, time, Wind.Base, seed: Seed);
    }

    /// <summary>
    /// Los truenos que llegaron desde la última vez (para el audio; los
    /// olvida al leerlos).
    /// </summary>
    public DartList<ThunderCue> TakeThunder()
    {
        return Lightning.TakeThunder();
    }

    /// <summary>El clima de ahora donde está la cámara (suavizado).</summary>
    public WeatherSample Now
    {
        get => Tracker.Current;
    }

    /// <summary>
    /// Si `WL_CLIMA` fuerza un clima (`despejado`, `nublado`, `lluvia`,
    /// `tormenta` o un número 0..1), lo aplica desde [time].
    /// </summary>
    public void ApplyEnvironment(double time)
    {
        var wv = (DartPlatform.Environment["WL_VIENTO"] is { } t2_ ? DartString.ToLowerCase(DartString.Trim(t2_)) : default(string));
        if ((wv is not null) && DartString.IsNotEmpty(wv))
        {
            WindBaseOverride = WindNamed.Get(wv) ?? DartDouble.TryParse(wv);
        }
        var v = DartPlatform.Environment["WL_CLIMA"];
        if ((v is null) || DartString.IsEmpty(v))
        {
            return;
        }
        var name = DartString.ToLowerCase(DartString.Trim(v));
        // Con frío (§10.8): `nevada` y `ventisca` (nieve con tormenta).
        double? cold = WeatherState.Snowy.Get(name);
        if (cold is not null)
        {
            Force(cold.Value, time, temperature: WeatherState.ColdTemperature);
            return;
        }
        double? i = WeatherState.Named.Get(name) ?? DartDouble.TryParse(v);
        if (i is null)
        {
            return;
        }
        Force(i.Value, time);
    }

    /// <summary>
    /// Fuerza la intensidad [intensity] (0..1) desde [time] por [seconds]
    /// (con [temperature], también el frío a nivel del mar).
    /// </summary>
    public void Force(double intensity, double time, double seconds = 1000000000.0, double? temperature = default)
    {
        State.Force(D.Clamp((double)intensity, 0.0, 1.0), time, seconds: seconds, temperature: temperature);
    }

    /// <summary>
    /// Avanza el clima: la cámara en [camera] y el reloj del mundo en
    /// [time]. [light] es la luz del cielo que reciben las gotas;
    /// [underwater] apaga la lluvia; [roofAt] da el techo de cada columna
    /// (§10.11: bajo él no caen gotas ni salpica el suelo).
    /// </summary>
    public WeatherSample Update(double dt, Vector3 camera, double time, Vector3 light = null, bool underwater = false, System.Func<Vector3, double?> roofAt = null)
    {
        double altitude = camera.Length - BaseClouds.SeaRadius;
        var w = Tracker.Update(dt, camera, time, altitude: altitude);
        _open = Around.Open(camera);
        Around.Update(camera, time, again: !ReferenceEquals(_mapped, State.Override));
        _mapped = State.Override;
        double? @fixed = WindBaseOverride;
        Wind = (@fixed is null) ? WindField.Sample(w, camera, time, seed: Seed) : new WindSample(direction: WindField.Direction, @base: @fixed.Value, gust: WindField.GustAt(camera, time, @fixed.Value, seed: Seed));
        WindUniforms.Pack(camera, time, Wind.Base, seed: Seed);
        bool hidden = underwater || altitude > BaseClouds.Bottom - LowerBy * w.CloudLower + 25L;
        // El mapa de techos solo mientras cae algo (§10.11).
        if ((!hidden) && System.Math.Max(w.Rain, w.Snow) > 0.01 && (!_noRoofs))
        {
            ShelterUniforms.Update(camera, roofAt, dt);
        }
        if (_rain is { } t3_) t3_.Update(shelter: _noRoofs ? (global::Worldloom.Features.Weather.Presentation.ShelterUniforms)(null) : (global::Worldloom.Features.Weather.Presentation.ShelterUniforms)(ShelterUniforms), dt: dt, time: time, camera: camera, rain: w.Rain, snow: w.Snow, wind: System.Math.Max(w.Wind, Wind.Strength), color: ((light ?? _grey) * 0.9) + (_grey * 0.15), hidden: hidden);
        _updateLightning(dt, camera, time, altitude, w);
        return w;
    }

    /// <summary>
    /// Rayos: los de la agenda (iguales para todos) y los avisos y el golpe
    /// de este jugador si vuela sobre las nubes en plena tormenta.
    /// </summary>
    public void _updateLightning(double dt, Vector3 camera, double time, double altitude, WeatherSample w)
    {
        double prev = _prevTime ?? time;
        // Si el reloj saltó (cambio de hora), se empieza de nuevo.
        if (time < prev || time - prev > 5L)
        {
            prev = time;
        }
        _prevTime = time;
        double sea = BaseClouds.SeaRadius;
        double @base = BaseClouds.Bottom - LowerBy * w.CloudLower;
        var started = Lightning.Update(camera, prev, time);
        if (started.IsNotEmpty)
        {
            if (_bolt is { } t4_) t4_.Show(((LightningStrike)(object)started.Last), sea, @base + 20L, camera);
        }
        var @event = _hazard.Step(dt, altitude: altitude, cloudBase: @base, storm: w.Storm);
        if (@event != StormEvent.None)
        {
            bool hit = @event == StormEvent.Hit;
            var up = camera.Normalized();
            // El aviso cae cerca (30–60 u, de costado); el golpe, encima.
            var side = Vector3.Create(_rnd.NextDouble() - 0.5, _rnd.NextDouble() - 0.5, _rnd.NextDouble() - 0.5);
            var o5_ = (side - (up * side.Dot(up)));
            o5_.Normalize();
            side = o5_;
            Vector3 at = hit ? camera : camera + (side * (30L + 30L * _rnd.NextDouble()));
            var s = new LightningStrike(ground: at.Normalized() * sea, time: time, seed: _rnd.NextInt(D.Shl(1L, 30)), warning: true);
            Lightning.AddLocal(s);
            if (_bolt is { } t6_) t6_.Show(s, sea, System.Math.Max(@base + 20L, altitude + 30L), camera);
            if (hit)
            {
                if (OnHurt is { } t7_) t7_(StormHazard.Damage);
            }
        }
        if (_bolt is { } t8_) t8_.Update(time);
        Flash = Lightning.Flash(camera, time);
    }

    /// <summary>
    /// Qué tan honda es la nieve bajo [id] en [p] (0..1, §10.8): la fresca
    /// del clima de ahora o la de siempre de las cimas (del color del
    /// terreno, que se vuelve a mirar cada 0,5 u).
    /// </summary>
    public double SnowDepthAt(object id, Vector3 p)
    {
        double sea = BaseClouds.SeaRadius;
        (Vector3, double)? hit = _oldSnow.Get(id);
        double old = default;
        if ((hit is not null) && (hit.Value.Item1 - p).Length < 0.5)
        {
            old = hit.Value.Item2;
        }
        else
        {
            var d = p.Normalized();
            var c = Sampler.Sample(d.X, d.Y, d.Z).Color;
            old = SnowGround.OldFromColor(c.R, c.G, c.B);
            if (_oldSnow.Length > 64)
            {
                _oldSnow.Clear();
            }
            _oldSnow[id] = (p.Clone(), old);
        }
        return SnowGround.Depth(Now, p.Length - sea, old: old);
    }

    /// <summary>La ráfaga de tormenta en [p] ahora (u/s, §10.9).</summary>
    public Vector3 GustAt(Vector3 p, double time)
    {
        return StormGust.At(time, p.Normalized(), CloudField.Wind, Now.Storm);
    }

    /// <summary>Aleteos por segundo que cuesta volar con esta tormenta (§10.9).</summary>
    public double FlightDrain
    {
        get => StormGust.Drain * D.Clamp((double)((Now.Storm - StormGust.From) / (StormGust.Full - StormGust.From)), 0.0, 1.0);
    }

    /// <summary>
    /// Huellas y nieve en el suelo (§10.8): cada cosa en [walkers] que pisa
    /// nieve deja su tramo; arma los uniformes del terreno con el origen del
    /// moteado [origin] (ver `setTerrainLook`).
    /// </summary>
    public void UpdateGround(double time, Vector3 camera, Vector3 origin, IEnumerable<(bool Grounded, object Id, Vector3 Position, double Width)> walkers)
    {
        var w = Now;
        foreach ((bool Grounded, object Id, Vector3 Position, double Width) k in walkers)
        {
            bool snowy = k.Grounded && SnowDepthAt(k.Id, k.Position) > 0.05;
            Trails.Step(k.Id, k.Position, width: k.Width, touching: snowy, time: time);
        }
        Trails.Prune(time, camera, snowing: w.Snow);
        SnowUniforms.Pack(cover: w.SnowCover, line: w.SnowLine, sea: BaseClouds.SeaRadius, falling: w.Snow, trails: Trails, time: time, origin: origin);
    }

    public CloudField CloudsChanged()
    {
        var w = Now;
        double coverage = PhotoCoverage ?? w.CloudCover + System.Math.Min(0, MountainSky.Charge(w.Intensity, _open)) * MountainSky.Less;
        double bottom = BaseClouds.Bottom - LowerBy * w.CloudLower;
        var last = _lastClouds;
        if ((last is not null) && System.Math.Abs((last.Coverage - coverage)) < 0.002 && System.Math.Abs((last.Bottom - bottom)) < 0.2)
        {
            return null;
        }
        return _lastClouds = BaseClouds.CopyWith(coverage: coverage, bottom: bottom);
    }

    /// <summary>
    /// Cuánto se oscurece la luz que reciben las nubes (1 nada): las de
    /// tormenta son grises oscuras por debajo.
    /// </summary>
    public double CloudLight
    {
        get => 1L - 0.55 * Now.Storm - 0.15 * Now.Gloom;
    }

    /// <summary>Cuánto queda de los rayos de sol entre nubes.</summary>
    public double ShaftScale
    {
        get => 1L - 0.95 * Now.Gloom;
    }

    /// <summary>Lo agrega a la escena.</summary>
    public void AddTo(Scene scene)
    {
        var rain = _rain;
        if (rain is not null)
        {
            scene.Add(rain.Root);
        }
        var bolt = _bolt;
        if (bolt is not null)
        {
            scene.Add(bolt.Root);
        }
    }

    /// <summary>Lo saca de la escena.</summary>
    public void RemoveFrom(Scene scene)
    {
        var rain = _rain;
        if (rain is not null)
        {
            scene.Remove(rain.Root);
        }
        var bolt = _bolt;
        if (bolt is not null)
        {
            scene.Remove(bolt.Root);
        }
    }
}
