// Traducido de features/planet/domain/terrain_sampler.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain;


/// <summary>Lo que el planeta "es" en un punto de su superficie.</summary>
public partial class TerrainSample
{
    /// <summary>Altura normalizada en [-1, 1]. 0 es el nivel del mar.</summary>
    public readonly double Elevation;
    /// <summary>Humedad en [0, 1].</summary>
    public readonly double Moisture;
    public readonly global::Worldloom.Features.Planet.Domain.Biome Biome;
    public readonly LinearColor Color;

    public TerrainSample(double elevation, double moisture, global::Worldloom.Features.Planet.Domain.Biome biome, LinearColor color)
    {
        this.Elevation = elevation;
        this.Moisture = moisture;
        this.Biome = biome;
        this.Color = color;
    }
}

/// <summary>Los valores "climáticos" de un punto (`worldgen.md` §2).</summary>
public partial class Climate
{
    public double Continentalness = 0.0;
    public double Erosion = 0.0;
    /// <summary>Rareza: de aquí salen picos y valles; sus ceros son los cauces.</summary>
    public double Weirdness = 0.0;
    public double Temperature = 0.0;
    public double Humidity = 0.0;

    /// <summary>Picos y valles: −1 en el fondo de un valle, 1 en una cresta.</summary>
    public double PeaksValleys
    {
        get => 1L - System.Math.Abs((3L * System.Math.Abs(Weirdness) - 2L));
    }
}

/// <summary>
/// Generador del planeta (v2, multi-ruido): dirección unitaria → terreno.
///
/// Unos pocos ruidos grandes (continentalidad, erosión, rareza,
/// temperatura y humedad) pasan por las curvas de [WorldShape] y la tabla
/// de [BiomeTable]. Todas las frecuencias están en unidades del mundo, así
/// que lomas, valles y cordilleras miden lo mismo con cualquier radio.
///
/// Es determinista: la misma [PlanetConfig.seed] da el mismo planeta en
/// cualquier máquina, que es lo que permite el multijugador sin enviar el
/// mundo por la red.
/// </summary>
public partial class TerrainSampler
{
    /// <summary>
    /// Donde amanece al empezar (la dirección preferida de aparición, la
    /// misma que usa el mundo): su placa es la de inicio.
    /// </summary>
    public static readonly Vector3 StartDirection = ((System.Func<Vector3>)(() =>
    {
        var cycle = new DayCycle();
        return cycle.SunDirection(((12L - cycle.StartHour) / 24L) * cycle.DayLength);
    }))();
    /// <summary>Hasta dónde llega la playa sobre el agua, en unidades del mundo.</summary>
    public const double BeachTop = 0.14;
    /// <summary>Distancia (unidades del mundo) para medir la pendiente.</summary>
    public const double _slopeStep = 4.0;
    public readonly PlanetConfig Config;
    /// <summary>Los continentes (`worldgen.md` §11): siempre están, son baratos.</summary>
    public readonly Continents Plates;
    /// <summary>Los puntos de interés (§12), si la configuración trae el atlas.</summary>
    public readonly WorldAtlas Atlas;
    /// <summary>El empuje de los continentes del último [climate].</summary>
    public readonly ContinentMix _mix = new ContinentMix();
    public FastNoiseLite _continents;
    public FastNoiseLite _warp;
    public FastNoiseLite _erosion;
    public FastNoiseLite _weirdness;
    public FastNoiseLite _temperature;
    public FastNoiseLite _humidity;
    public FastNoiseLite _islands;
    public FastNoiseLite _rivers;
    public FastNoiseLite _lakes;
    public FastNoiseLite _hills;
    public FastNoiseLite _jagged;
    public FastNoiseLite _knolls;
    public FastNoiseLite _rolling;
    public FastNoiseLite _arretes;
    public FastNoiseLite _detail;
    public FastNoiseLite _bands;
    /// <summary>La forma grande del último [_height] (evita calcularla dos veces).</summary>
    public double _lastBroad = 0.0;
    /// <summary>Arreglo reutilizable para las curvas (evita crear uno por muestra).</summary>
    public readonly double[] _axes = new double[ClimateAxis.Count];
    /// <summary>
    /// Más de trabajo, por lo mismo: el terreno pide cientos de miles de
    /// muestras por segundo, y la basura de un hilo frena también al que
    /// dibuja (`rendimiento.md` §10.21). [_here] es el clima del punto que se
    /// pide, [_beside] el de los vecinos de [_slope].
    /// </summary>
    public readonly double[] _bent = new double[3L];
    /// <summary>Lo que puso la montaña grande en el último [_height] (§22).</summary>
    Massif.At _massif;
    /// <summary>Los surcos de las montañas de siempre, y la pendiente que sumaron en el último [_height].</summary>
    readonly Gullies _gullies;
    double _gullyX, _gullyY, _gullyZ;
    public readonly global::Worldloom.Features.Planet.Domain.Climate _here = new global::Worldloom.Features.Planet.Domain.Climate();
    public readonly global::Worldloom.Features.Planet.Domain.Climate _beside = new global::Worldloom.Features.Planet.Domain.Climate();

    public TerrainSampler(PlanetConfig config)
    {
        this.Config = config;
        this.Plates = new Continents(config.Seed, startX: StartDirection.X, startY: StartDirection.Y, startZ: StartDirection.Z);
        this.Atlas = config.Atlas;
        long s = Config.Seed;
        if (Config.Terrain >= 2) _gullies = new Gullies(s);
        FastNoiseLite fbm(long seed, double wavelength, long octaves)
        {
            var o1_ = new FastNoiseLite(seed: s * 31 + seed);
            o1_.NoiseType = NoiseType.OpenSimplex2;
            o1_.FractalType = FractalType.Fbm;
            o1_.Octaves = octaves;
            o1_.Frequency = 1L / wavelength;
            return o1_;
        }
        _continents = fbm(1L, 2600.0, 4L);
        var o2_ = new FastNoiseLite(seed: s * 31 + 2);
        o2_.DomainWarpType = DomainWarpType.OpenSimplex2;
        o2_.DomainWarpAmp = 260.0;
        o2_.Frequency = (double)1L / 1500L;
        _warp = o2_;
        _erosion = fbm(3L, 1300.0, 3L);
        _weirdness = fbm(4L, 900.0, 3L);
        _temperature = fbm(5L, 2200.0, 3L);
        _humidity = fbm(6L, 1500.0, 3L);
        _islands = fbm(7L, 320.0, 3L);
        _rivers = fbm(8L, 1400.0, 2L);
        var o3_ = new FastNoiseLite(seed: s * 31 + 9);
        o3_.Frequency = (double)1L / 140L;
        _lakes = o3_;
        _hills = fbm(10L, 110.0, 4L);
        var o4_ = new FastNoiseLite(seed: s * 31 + 11);
        o4_.FractalType = FractalType.Ridged;
        o4_.Octaves = 4L;
        o4_.Frequency = (double)1L / 70L;
        _jagged = o4_;
        _knolls = fbm(12L, 19.0, 4L);
        _rolling = fbm(16L, 380.0, 3L);
        var o5_ = new FastNoiseLite(seed: s * 31 + 15);
        o5_.FractalType = FractalType.Ridged;
        o5_.Octaves = 3L;
        o5_.Frequency = (double)1L / 45L;
        _arretes = o5_;
        _detail = fbm(13L, 28.0, 3L);
        _bands = fbm(14L, 90.0, 3L);
    }

    /// <summary>
    /// Los ruidos climáticos en la dirección (x, y, z) de la esfera unitaria.
    /// Con [shapeOnly] solo calcula lo que decide la altura (temperatura y
    /// humedad quedan en 0): sirve para medir pendientes más barato.
    /// </summary>
    public global::Worldloom.Features.Planet.Domain.Climate Climate(double x, double y, double z, bool shapeOnly = false)
    {
        var c = new global::Worldloom.Features.Planet.Domain.Climate();
        _climateInto(c, x, y, z, shapeOnly);
        return c;
    }

    public void _climateInto(global::Worldloom.Features.Planet.Domain.Climate @out, double x, double y, double z, bool shapeOnly)
    {
        double r = Config.Radius;
        double wx = x * r;
        double wy = y * r;
        double wz = z * r;
        // Deformar las coordenadas da costas con bahías y penínsulas.
        _warp.DomainWarp3Into(wx, wy, wz, _bent);
        // Los polos son más fríos: casquetes y bosques fríos hacia el norte y
        // el sur, praderas cálidas en el ecuador.
        double latitude = shapeOnly ? 0.0 : D.Pow(System.Math.Abs(y), 1.5);
        // Cada continente empuja los ruidos con su carácter (§11).
        var m = _mix;
        Plates.At(x, y, z, m);
        double erosion = _erosion.GetNoise3(wx, wy, wz) * 1.7 + m.Erosion;
        if (m.ErosionPull > 0L)
        {
            erosion += (m.ErosionTarget - erosion) * m.ErosionPull;
        }
        var o6_ = @out;
        o6_.Continentalness = _continents.GetNoise3(_bent[0], _bent[1], _bent[2]) * 1.6 - 0.02 + m.Continentalness;
        o6_.Erosion = erosion;
        o6_.Weirdness = _weirdness.GetNoise3(wx, wy, wz) * 2.2;
        o6_.Temperature = shapeOnly ? 0.0 : _temperature.GetNoise3(wx, wy, wz) * 0.7 + 0.35 - latitude * 0.9 + m.Temperature;
        o6_.Humidity = shapeOnly ? 0.0 : _humidity.GetNoise3(wx, wy, wz) * 1.6 + m.Humidity;
    }

    /// <summary>Lo mismo, solo con lo que decide la altura, en [_here].</summary>
    public global::Worldloom.Features.Planet.Domain.Climate _shapeHere(double x, double y, double z)
    {
        _climateInto(_here, x, y, z, true);
        return _here;
    }

    /// <summary>
    /// La forma grande del terreno (continentes, cordilleras, islas), sin
    /// lomas, ríos ni lagos, en unidades del mundo. Sirve para saber si un
    /// punto es mar abierto o agua encerrada entre tierras.
    /// </summary>
    public double _broadHeight(global::Worldloom.Features.Planet.Domain.Climate c, double wx, double wy, double wz)
    {
        _axes[ClimateAxis.Continentalness] = c.Continentalness;
        _axes[ClimateAxis.Erosion] = c.Erosion;
        _axes[ClimateAxis.PeaksValleys] = c.PeaksValleys;
        double h = WorldShape.Offset.At(_axes);
        // Riscos en las crestas de las cordilleras.
        double jag = WorldShape.Jaggedness.At(_axes);
        if (jag > 0L)
        {
            h += (_jagged.GetNoise3(wx, wy, wz) + 1L) * 0.5 * jag;
        }
        // Aristas en las montañas altas: crestas filosas y picos piramidales
        // (look alpino, `worldgen.md` §7). Al cuadrado para que lo alto sea
        // la cresta y no una loma.
        if (h > 45L)
        {
            double a = (_arretes.GetNoise3(wx, wy, wz) + 1L) * 0.5;
            h += a * a * 22L * _smoothstep(45.0, 110.0, h);
        }
        // Islas: en mar medio, algunos montes asoman sobre el agua.
        double sea = _smoothstep(-0.05, -0.2, c.Continentalness) * _smoothstep(-0.75, -0.45, c.Continentalness);
        if (sea > 0L)
        {
            double n = _islands.GetNoise3(wx, wy, wz);
            h += _smoothstep(0.18, 0.5, n) * sea * 20L * _mix.Islands;
        }
        return h;
    }

    /// <summary>
    /// La altura del suelo sin el relieve chico ni los puntos de interés
    /// (forma grande, ríos y lagos de llanura). Sobre ella se colocan los
    /// puntos de interés al armar el atlas (§12.1).
    /// </summary>
    public double GroundHeight(double x, double y, double z)
    {
        return _height(_shapeHere(x, y, z), x, y, z, relief: false);
    }

    /// <summary>
    /// Relieve a escala del viajero, apagado en la costa (sin islotes). En
    /// terreno abrupto, más. Antes ±1 u en lomas de 110 u: los prados se
    /// veían planos. Ahora ondulan en tres escalas (colinas suaves, lomas y
    /// montículos).
    /// </summary>
    public double _bumps(global::Worldloom.Features.Planet.Domain.Climate c, double wx, double wy, double wz, double h)
    {
        double coast = _smoothstep(0.0, 0.84, h);
        double rugged = 1L - _smoothstep(0.1, 0.55, c.Erosion);
        return _rolling.GetNoise3(wx, wy, wz) * coast * 9.0 + _hills.GetNoise3(wx, wy, wz) * coast * (3.2 + 4.0 * rugged) + _knolls.GetNoise3(wx, wy, wz) * 1.3 * coast;
    }

    /// <summary>Nivel del lago de montaña en esa dirección (null si no hay).</summary>
    public double? LakeLevel(double x, double y, double z)
    {
        return (Atlas is { } t7_ ? t7_.LakeLevel(x, y, z) : default(double?));
    }

    /// <summary>
    /// Cuánto oleaje del mar llega a este punto, de 0 a 1. Mar abierto: 1.
    /// Lagos y ríos (agua rodeada de tierra): 0, quietos. Cerca de la costa
    /// del mar el oleaje se va apagando, como en el agua baja de verdad.
    /// </summary>
    public double Swell(double x, double y, double z)
    {
        double r = Config.Radius;
        double broad = _broadHeight(_shapeHere(x, y, z), x * r, y * r, z * r);
        return 1L - _smoothstep(-2.2, -0.14, broad);
    }

    /// <summary>
    /// Altura normalizada en el punto (x, y, z) de la esfera unitaria: 1 es
    /// [PlanetConfig.maxElevation] sobre el mar.
    /// </summary>
    public double Elevation(double x, double y, double z)
    {
        return _height(_shapeHere(x, y, z), x, y, z) / Config.MaxElevation;
    }

    /// <summary>
    /// Altura sobre el nivel del mar, en unidades del mundo. Sin [relief]
    /// no suma lomas ni montículos (lo que usa el atlas para colocar).
    /// </summary>
    public double _height(global::Worldloom.Features.Planet.Domain.Climate c, double x, double y, double z, bool relief = true)
    {
        double r = Config.Radius;
        double wx = x * r;
        double wy = y * r;
        double wz = z * r;
        double top = Config.MaxElevation;
        double h = _broadHeight(c, wx, wy, wz);
        _lastBroad = h;
        double bumps = 0.0;
        _gullyX = _gullyY = _gullyZ = 0;
        if (_gullies is not null && h > 10) h += _gully(c, x, y, z, h);
        if (h <= 0L)
        {
            h = System.Math.Max(h, -top);
        }
        else
        {
            if (relief)
            {
                bumps = _bumps(c, wx, wy, wz, h);
                h += bumps;
            }
            // Ríos por el fondo de los valles (ceros de la rareza), a nivel del
            // mar. Solo donde "llueve" lo bastante; si no, queda un valle seco.
            double flow = _smoothstep(-0.15, 0.15, _rivers.GetNoise3(wx, wy, wz));
            if (flow > 0L)
            {
                // Más anchos cuanto más cerca del mar.
                double width = 0.024 + 0.024 * (1L - _smoothstep(0.0, 0.5, c.Continentalness));
                // Fondo a −2 (antes −0,84: el río era una lámina sobre arena) con
                // orillas suaves: con orillas paradas, a través del agua clara se
                // veía una pared de triángulos en sierra.
                double bank = (-2.0) + System.Math.Max(0.0, System.Math.Abs(c.Weirdness) - width) * 22L;
                // Desde el terreno 2 el cauce solo talla su valle: más allá la orilla se
                // empina y la montaña queda entera (`worldgen.md` §22.3).
                if (_gullies is not null)
                {
                    double off = System.Math.Abs(c.Weirdness) - width - 0.07;
                    if (off > 0) bank += off * off * 900;
                }
                double riverBed = bank + (1L - flow) * 400L;
                // El relieve sigue contado aparte (la base queda en cauce − relieve):
                // sin atlas da lo mismo, y con atlas la orilla de un río dentro de
                // la franja de un lago ya no salta (`worldgen.md` §13.3).
                if (riverBed < h)
                {
                    h = riverBed;
                }
            }
            // Lagos en las llanuras: hunden algunos bajos bajo el nivel del mar,
            // hasta −5 en el centro (antes −1,1: eran charcos con playas anchas y
            // la orilla se veía en terrazas).
            if (h > 0L && h < 8.4)
            {
                // Solo en tierras llanas y gastadas.
                double carve = _smoothstep(0.5, 0.82, _lakes.GetNoise3(wx, wy, wz)) * _smoothstep(0.0, 0.4, c.Erosion);
                double fade = 1L - (h / 8.4);
                h = _lerp(h, -4.0, carve * fade);
            }
            h = System.Math.Min(h, top);
        }
        // Puntos de interés (§12): agujas, islas, cañones, lagos, volcanes.
        // Se aplican al suelo SIN el relieve chico y el relieve vuelve encima:
        // así la cima de una isla, el cono de un volcán o el fondo de un cañón
        // tienen lomas como todo lo demás y nada queda liso como una mesa
        // (pedido del dueño, 2026-12-05). Solo el agua de un lago y su orilla,
        // y la canaleta de una cascada, apagan el relieve ([WorldAtlas.calm]).
        var a = Atlas;
        // Las montañas grandes (§22.2), debajo de los puntos de interés.
        _massif = default;
        if (Config.Massifs is { } massifs)
        {
            foreach (var m in massifs)
            {
                if (!m.Sample(x, y, z, out var one)) continue;
                // Hasta el terreno 4 nunca se tocan; desde el 5, las cordilleras se cruzan (§24).
                Massif.Join(ref _massif, one);
                if (Config.Terrain < 5) break;
            }
            if (_massif.Weight > 0)
            {
                double flat = Massif.Over(_massif, h - bumps);
                bumps *= 1 - 0.88 * _massif.Weight;
                h = flat + bumps;
            }
        }
        if (a is not null)
        {
            double @base = h - bumps;
            double shaped = a.Shape(x, y, z, @base);
            if ((shaped != @base) || (bumps != 0))
            {
                double detail = bumps;
                // Lo que el atlas levantó (islas del mar, la franja de un lago
                // sobre un río o un bajo) recibe el relieve de su altura nueva,
                // mezclado según cuánto subió (14 u). Entra de a poco en los
                // primeros 14 u sobre el mar: con la rampa normal (0,84 u) el pie
                // de un farallón se volvía un escalón de hasta 17 u (§13.5). Antes
                // se elegía uno u otro según la base cruzara el mar, y eso dejaba
                // paredes de 3–7 u junto a los lagos (§13.3).
                if (relief && shaped > @base)
                {
                    double lifted = _bumps(c, wx, wy, wz, shaped) * _smoothstep(0.0, 14.0, shaped);
                    detail += (lifted - detail) * _smoothstep(0.0, 14.0, shaped - @base);
                }
                double calm = a.Calm(x, y, z);
                h = shaped + detail * (1L - calm);
                if (h < (-top))
                {
                    h = -top;
                }
                if (h > top)
                {
                    h = top;
                }
            }
        }
        return h;
    }

    /// <summary>
    /// Los surcos en una ladera de siempre (§22.1). La subida la da la rareza, el ruido
    /// que hace las crestas: dos muestras más y solo en lo alto.
    /// </summary>
    double _gully(global::Worldloom.Features.Planet.Domain.Climate c, double x, double y, double z, double h)
    {
        const double step = 9.0;
        double ax = 0, ay = 1;
        if (System.Math.Abs(y) > 0.9) { ax = 1; ay = 0; }
        double ux = ay * z, uy = -ax * z, uz = ax * y - ay * x;
        double l = System.Math.Sqrt(ux * ux + uy * uy + uz * uz); ux /= l; uy /= l; uz /= l;
        double vx = y * uz - z * uy, vy = z * ux - x * uz, vz = x * uy - y * ux;
        double r = Config.Radius, wx = x * r, wy = y * r, wz = z * r, w = c.Weirdness / 2.2;
        double du = (_weirdness.GetNoise3(wx + ux * step, wy + uy * step, wz + uz * step) - w) / step;
        double dv = (_weirdness.GetNoise3(wx + vx * step, wy + vy * step, wz + vz * step) - w) / step;
        double g = System.Math.Sqrt(du * du + dv * dv);
        // Lo empinada que es la ladera: la misma curva de alturas, un poco más arriba y un
        // poco más abajo. En una loma suave no hay surcos.
        _axes[ClimateAxis.Continentalness] = c.Continentalness;
        _axes[ClimateAxis.Erosion] = c.Erosion;
        double Curve(double weird) { _axes[ClimateAxis.PeaksValleys] = 1 - System.Math.Abs(3 * System.Math.Abs(weird) - 2); return WorldShape.Offset.At(_axes); }
        double steep = System.Math.Abs(Curve(c.Weirdness + g * 26) - Curve(c.Weirdness - g * 26)) * (2.2 / 52);
        double force = _smoothstep(8, 34, h) * _smoothstep(0.34, 0.85, steep);
        if (force <= 0) return 0;
        return _gullies.At(wx, wy, wz, x, y, z, ux * du + vx * dv, uy * du + vy * dv, uz * du + vz * dv, force, out _gullyX, out _gullyY, out _gullyZ);
    }

    /// <summary>
    /// Distancia del centro a lo primero sólido en esa dirección: el suelo,
    /// o el agua si el suelo queda bajo el nivel del mar.
    /// </summary>
    public double SurfaceRadius(double x, double y, double z)
    {
        double e = Elevation(x, y, z);
        return Config.Radius + ((e > 0L) ? (double)(e) : (double)(0L)) * Config.MaxElevation;
    }

    /// <summary>
    /// Pendiente de la forma grande del terreno (tangente: 1 = 45°), medida
    /// con dos vecinos a [_slopeStep]. Usa la forma grande (cordilleras,
    /// riscos, mesetas) y no las lomas: es lo que hace las paredes, y es
    /// más barata. No depende del nivel de detalle de la malla: el color es
    /// el mismo de cerca y de lejos.
    /// </summary>
    public double _slope(double x, double y, double z, double h)
    {
        // Dos direcciones tangentes cualquiera a la esfera en (x, y, z).
        double ax = 0.0;
        double ay = 1.0;
        double az = 0.0;
        if (System.Math.Abs(y) > 0.9)
        {
            ax = 1.0;
            ay = 0.0;
        }
        double t1x = ay * z - az * y;
        double t1y = az * x - ax * z;
        double t1z = ax * y - ay * x;
        double l1 = System.Math.Sqrt(t1x * t1x + t1y * t1y + t1z * t1z);
        t1x /= l1;
        t1y /= l1;
        t1z /= l1;
        double t2x = y * t1z - z * t1y;
        double t2y = z * t1x - x * t1z;
        double t2z = x * t1y - y * t1x;
        double d = _slopeStep / Config.Radius;
        double at(double px, double py, double pz)
        {
            double len = System.Math.Sqrt(px * px + py * py + pz * pz);
            double nx = px / len;
            double ny = py / len;
            double nz = pz / len;
            double r = Config.Radius;
            _climateInto(_beside, nx, ny, nz, true);
            double b = _broadHeight(_beside, nx * r, ny * r, nz * r);
            var a = Atlas;
            return (a is null) ? b : a.Shape(nx, ny, nz, b);
        }
        double h1 = at(x + t1x * d, y + t1y * d, z + t1z * d);
        double h2 = at(x + t2x * d, y + t2y * d, z + t2z * d);
        double g1 = (h1 - h) / _slopeStep + _gullyX * t1x + _gullyY * t1y + _gullyZ * t1z;
        double g2 = (h2 - h) / _slopeStep + _gullyX * t2x + _gullyY * t2y + _gullyZ * t2z;
        return System.Math.Sqrt(g1 * g1 + g2 * g2);
    }

    public TerrainSample Sample(double x, double y, double z)
    {
        var c = _here;
        _climateInto(c, x, y, z, false);
        double h = _height(c, x, y, z);
        // La forma grande con los puntos de interés: las paredes de una aguja
        // o de un cañón son roca.
        var at = Atlas;
        // Lejos de una montaña grande (§22.2), cero.
        double massif = _massif.Weight, raised = _massif.Height;
        double plain = (at is null) ? _lastBroad : at.Shape(x, y, z, _lastBroad);
        double broad = plain;
        if (massif > 0)
        {
            broad = Massif.Over(_massif, _lastBroad);
            if (at is not null) broad = at.Shape(x, y, z, broad);
        }
        double r = Config.Radius;
        double grain = _detail.GetNoise3(x * r, y * r, z * r);
        double humidity = c.Humidity;
        if (humidity < (-1L))
        {
            humidity = -1.0;
        }
        if (humidity > 1L)
        {
            humidity = 1.0;
        }
        // La altura que "siente" el bioma se mueve con un ruido: así la línea
        // de nieve y los bordes entre biomas no salen como franjas rectas.
        // En una montaña grande el frío sube más despacio: si no, sería toda nieve.
        double felt = System.Math.Max(h - raised * (_massif.Range ? 0.84 : 0.62), (double)0L) + _bands.GetNoise3(x * r, y * r, z * r) * 14L;
        var land = BiomeTable.Pick(c.Temperature - System.Math.Max(felt, (double)0L) * 0.013, humidity, System.Math.Max(felt, 0.0));
        Biome biome = default;
        LinearColor color = default;
        double? lake = (h > 0L) ? (double?)(LakeLevel(x, y, z)) : (double?)(null);
        bool underLake = (lake is not null) && h < lake.Value;
        if (h < (-7L))
        {
            biome = Biome.DeepSea;
        }
        else if (h < 0L || underLake)
        {
            biome = Biome.ShallowSea;
        }
        else if (h < BeachTop)
        {
            biome = Biome.Beach;
        }
        else
        {
            biome = land.Biome;
        }
        if (underLake)
        {
            color = BiomePalette.ShallowSea.Lerp(BiomePalette.DeepSea, _smoothstep(0.0, 11.0, lake.Value - h));
        }
        else if (h < 0L)
        {
            color = BiomePalette.ShallowSea.Lerp(BiomePalette.DeepSea, _smoothstep(0.0, 11.0, -h));
        }
        else
        {
            var m = _mix;
            color = new LinearColor(land.Color.R * m.LandR, land.Color.G * m.LandG, land.Color.B * m.LandB);
            double rockR = m.RockR;
            double rockG = m.RockG;
            double rockB = m.RockB;
            // Acantilados: costa alta y poco erosionada.
            double cliff = _smoothstep(-0.25, -0.55, c.Erosion) * _smoothstep(0.12, 0.0, c.Continentalness) * _smoothstep(1.0, 4.0, h);
            // Lo empinado es roca desnuda (desde ~30°, del todo a ~45°): en las
            // paredes de las montañas no crece pasto ni se queda la nieve.
            double slope = (broad > 3L && massif < 1) ? _slope(x, y, z, plain) : 0.0;
            if (massif > 0) slope = System.Math.Max(slope * (1 - massif), System.Math.Sqrt(_massif.SlopeU * _massif.SlopeU + _massif.SlopeV * _massif.SlopeV));
            // El acantilado es la pared; lo plano de arriba es tierra con
            // pasto, no piedra clara (`iluminacion.md` §10).
            if (cliff > 0L)
            {
                double wall = _smoothstep(0.35, 0.8, slope);
                var top = color.Lerp(BiomePalette.Soil, 0.5 + 0.25 * grain);
                color = color.Lerp(top.Lerp(BiomePalette.Cliffs, wall), cliff);
            }
            if (broad > 3L)
            {
                double steep = _smoothstep(0.55, 1.0, slope);
                // Las capas y los bloques los pinta cada píxel (`worldgen.md` §23): en los
                // vértices de una pared se estiraban como cortina.
                var rock = BiomePalette.Rock;
                // Entre el pasto y la roca hay tierra (`iluminacion.md` §10):
                // sin ella, el piso de un bosque en ladera era gris cemento.
                // Donde ya no crece nada (roca, nieve), sigue la roca.
                double green = _smoothstep(0.02, 0.09, land.Color.G - land.Color.B);
                double bare = _smoothstep(0.85, 1.2, slope);
                var soil = BiomePalette.Soil.Lerp(land.Color, 0.15).Scale(1L + 0.18 * grain);
                var under = soil.Lerp(new LinearColor(rock.R * rockR, rock.G * rockG, rock.B * rockB), 1L - green * (1L - bare));
                color = color.Lerp(under, steep);
                grain *= 1 - bare;
            }
            // Nieve en las cimas: más baja donde hace frío. Se queda en lo poco
            // empinado (hasta ~40°); en las paredes queda la roca.
            double snowLine = 78L + (c.Temperature - 0.35) * 40L;
            double snow = _smoothstep(snowLine - 6L, snowLine + 6L, felt) * (1L - (_massif.Range ? _smoothstep(1.15, 1.75, 0.7 * _massif.Broad + 0.3 * slope) : _smoothstep(0.75, 0.95, slope)));
            if (snow > 0L)
            {
                color = color.Lerp(BiomePalette.Snow, snow);
            }
            color = BiomePalette.Beach.Lerp(color, _smoothstep(BeachTop * 0.4, BeachTop, h));
        }
        return new TerrainSample(elevation: h / Config.MaxElevation, moisture: (humidity + 1L) * 0.5, biome: biome, color: new LinearColor(color.R * (1L + grain * 0.3), color.G * (1L + grain * 0.1), color.B * (1L - grain * 0.25)));
    }

    /// <summary>
    /// Roca con vetas: capas de ~7 u más claras y más oscuras (un poco más
    /// cálidas o frías), torcidas por el grano para que no sean rayas.
    /// </summary>
    public static LinearColor StrataRock(double h, double grain)
    {
        var rock = BiomePalette.Rock;
        // Vetas anchas: las finas, en los parches lejanos (vértices cada
        // 10–30 u), se mezclaban en manchas sin forma ("textura sin cargar").
        double band = System.Math.Sin((h + grain * 8L) * ((2L * System.Math.PI) / 16L));
        double fine = System.Math.Sin((h + grain * 5L) * ((2L * System.Math.PI) / 6.5) + 1.3);
        double shade = 1L + band * 0.18 + fine * 0.07;
        double warm = band * 0.05;
        return new LinearColor(rock.R * (shade + warm), rock.G * shade, rock.B * (shade - warm));
    }

    public static double _lerp(double a, double b, double t)
    {
        return a + (b - a) * t;
    }

    public static double _smoothstep(double e0, double e1, double x)
    {
        double t = (x - e0) / (e1 - e0);
        if (t < 0L)
        {
            t = 0.0;
        }
        if (t > 1L)
        {
            t = 1.0;
        }
        return t * t * (3L - 2L * t);
    }
}
