import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/noise.dart';

import 'biome.dart';
import 'planet_config.dart';
import 'world_atlas.dart';
import 'worldgen/biome_table.dart';
import 'worldgen/continents.dart';
import 'worldgen/terrain_spline.dart';
import 'worldgen/world_shape.dart';
import '../../sky/domain/day_cycle.dart';

/// Lo que el planeta "es" en un punto de su superficie.
class TerrainSample {
  const TerrainSample({
    required this.elevation,
    required this.moisture,
    required this.biome,
    required this.color,
  });

  /// Altura normalizada en [-1, 1]. 0 es el nivel del mar.
  final double elevation;

  /// Humedad en [0, 1].
  final double moisture;

  final Biome biome;
  final LinearColor color;
}

/// Los valores "climáticos" de un punto (`worldgen.md` §2).
class Climate {
  double continentalness = 0;
  double erosion = 0;

  /// Rareza: de aquí salen picos y valles; sus ceros son los cauces.
  double weirdness = 0;
  double temperature = 0;
  double humidity = 0;

  /// Picos y valles: −1 en el fondo de un valle, 1 en una cresta.
  double get peaksValleys => 1 - (3 * weirdness.abs() - 2).abs();
}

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
class TerrainSampler {
  TerrainSampler(this.config)
    : plates = Continents(
        config.seed,
        startX: startDirection.x,
        startY: startDirection.y,
        startZ: startDirection.z,
      ),
      atlas = config.atlas {
    final s = config.seed;
    FastNoiseLite fbm(int seed, double wavelength, int octaves) =>
        FastNoiseLite(seed: s * 31 + seed)
          ..noiseType = NoiseType.openSimplex2
          ..fractalType = FractalType.fbm
          ..octaves = octaves
          ..frequency = 1 / wavelength;
    _continents = fbm(1, 2600, 4);
    _warp = FastNoiseLite(seed: s * 31 + 2)
      ..domainWarpType = DomainWarpType.openSimplex2
      ..domainWarpAmp = 260
      ..frequency = 1 / 1500;
    _erosion = fbm(3, 1300, 3);
    _weirdness = fbm(4, 900, 3);
    _temperature = fbm(5, 2200, 3);
    _humidity = fbm(6, 1500, 3);
    _islands = fbm(7, 320, 3);
    _rivers = fbm(8, 1400, 2);
    _lakes = FastNoiseLite(seed: s * 31 + 9)..frequency = 1 / 140;
    _hills = fbm(10, 110, 4);
    _jagged = FastNoiseLite(seed: s * 31 + 11)
      ..fractalType = FractalType.ridged
      ..octaves = 4
      ..frequency = 1 / 70;
    _knolls = fbm(12, 19, 4);
    _rolling = fbm(16, 380, 3);
    _arretes = FastNoiseLite(seed: s * 31 + 15)
      ..fractalType = FractalType.ridged
      ..octaves = 3
      ..frequency = 1 / 45;
    _detail = fbm(13, 28, 3);
    _bands = fbm(14, 90, 3);
  }

  final PlanetConfig config;

  /// Los continentes (`worldgen.md` §11): siempre están, son baratos.
  final Continents plates;

  /// Los puntos de interés (§12), si la configuración trae el atlas.
  final WorldAtlas? atlas;

  /// Donde amanece al empezar (la dirección preferida de aparición, la
  /// misma que usa el mundo): su placa es la de inicio.
  static final startDirection = () {
    const cycle = DayCycle();
    return cycle.sunDirection((12 - cycle.startHour) / 24 * cycle.dayLength);
  }();

  /// El empuje de los continentes del último [climate].
  final _mix = ContinentMix();

  late final FastNoiseLite _continents;
  late final FastNoiseLite _warp;
  late final FastNoiseLite _erosion;
  late final FastNoiseLite _weirdness;
  late final FastNoiseLite _temperature;
  late final FastNoiseLite _humidity;
  late final FastNoiseLite _islands;
  late final FastNoiseLite _rivers;
  late final FastNoiseLite _lakes;
  late final FastNoiseLite _hills;
  late final FastNoiseLite _jagged;
  late final FastNoiseLite _knolls;
  late final FastNoiseLite _rolling;
  late final FastNoiseLite _arretes;
  late final FastNoiseLite _detail;
  late final FastNoiseLite _bands;

  /// Hasta dónde llega la playa sobre el agua, en unidades del mundo.
  static const beachTop = 0.14;

  /// La forma grande del último [_height] (evita calcularla dos veces).
  double _lastBroad = 0;

  /// Arreglo reutilizable para las curvas (evita crear uno por muestra).
  final _axes = Float64List(ClimateAxis.count);

  /// Más de trabajo, por lo mismo: el terreno pide cientos de miles de
  /// muestras por segundo, y la basura de un hilo frena también al que
  /// dibuja (`rendimiento.md` §10.21). [_here] es el clima del punto que se
  /// pide, [_beside] el de los vecinos de [_slope].
  final _bent = Float64List(3);
  final _here = Climate(), _beside = Climate();

  /// Los ruidos climáticos en la dirección (x, y, z) de la esfera unitaria.
  /// Con [shapeOnly] solo calcula lo que decide la altura (temperatura y
  /// humedad quedan en 0): sirve para medir pendientes más barato.
  Climate climate(double x, double y, double z, {bool shapeOnly = false}) {
    final c = Climate();
    _climateInto(c, x, y, z, shapeOnly);
    return c;
  }

  void _climateInto(
      Climate out, double x, double y, double z, bool shapeOnly) {
    final r = config.radius;
    final wx = x * r, wy = y * r, wz = z * r;
    // Deformar las coordenadas da costas con bahías y penínsulas.
    _warp.domainWarp3Into(wx, wy, wz, _bent);
    // Los polos son más fríos: casquetes y bosques fríos hacia el norte y
    // el sur, praderas cálidas en el ecuador.
    final latitude = shapeOnly ? 0.0 : math.pow(y.abs(), 1.5).toDouble();
    // Cada continente empuja los ruidos con su carácter (§11).
    final m = _mix;
    plates.at(x, y, z, m);
    var erosion = _erosion.getNoise3(wx, wy, wz) * 1.7 + m.erosion;
    if (m.erosionPull > 0) {
      erosion += (m.erosionTarget - erosion) * m.erosionPull;
    }
    out
      ..continentalness =
          _continents.getNoise3(_bent[0], _bent[1], _bent[2]) * 1.6 -
              0.02 +
              m.continentalness
      ..erosion = erosion
      ..weirdness = _weirdness.getNoise3(wx, wy, wz) * 2.2
      ..temperature = shapeOnly
          ? 0
          : _temperature.getNoise3(wx, wy, wz) * 0.7 +
                0.35 -
                latitude * 0.9 +
                m.temperature
      ..humidity =
          shapeOnly ? 0 : _humidity.getNoise3(wx, wy, wz) * 1.6 + m.humidity;
  }

  /// Lo mismo, solo con lo que decide la altura, en [_here].
  Climate _shapeHere(double x, double y, double z) {
    _climateInto(_here, x, y, z, true);
    return _here;
  }

  /// La forma grande del terreno (continentes, cordilleras, islas), sin
  /// lomas, ríos ni lagos, en unidades del mundo. Sirve para saber si un
  /// punto es mar abierto o agua encerrada entre tierras.
  double _broadHeight(Climate c, double wx, double wy, double wz) {
    _axes[ClimateAxis.continentalness] = c.continentalness;
    _axes[ClimateAxis.erosion] = c.erosion;
    _axes[ClimateAxis.peaksValleys] = c.peaksValleys;
    var h = WorldShape.offset.at(_axes);

    // Riscos en las crestas de las cordilleras.
    final jag = WorldShape.jaggedness.at(_axes);
    if (jag > 0) {
      h += (_jagged.getNoise3(wx, wy, wz) + 1) * 0.5 * jag;
    }

    // Aristas en las montañas altas: crestas filosas y picos piramidales
    // (look alpino, `worldgen.md` §7). Al cuadrado para que lo alto sea
    // la cresta y no una loma.
    if (h > 45) {
      final a = (_arretes.getNoise3(wx, wy, wz) + 1) * 0.5;
      h += a * a * 22 * _smoothstep(45, 110, h);
    }

    // Islas: en mar medio, algunos montes asoman sobre el agua.
    final sea =
        _smoothstep(-0.05, -0.2, c.continentalness) *
        _smoothstep(-0.75, -0.45, c.continentalness);
    if (sea > 0) {
      final n = _islands.getNoise3(wx, wy, wz);
      h += _smoothstep(0.18, 0.5, n) * sea * 20 * _mix.islands;
    }

    return h;
  }

  /// La altura del suelo sin el relieve chico ni los puntos de interés
  /// (forma grande, ríos y lagos de llanura). Sobre ella se colocan los
  /// puntos de interés al armar el atlas (§12.1).
  double groundHeight(double x, double y, double z) =>
      _height(_shapeHere(x, y, z), x, y, z, relief: false);

  /// Relieve a escala del viajero, apagado en la costa (sin islotes). En
  /// terreno abrupto, más. Antes ±1 u en lomas de 110 u: los prados se
  /// veían planos. Ahora ondulan en tres escalas (colinas suaves, lomas y
  /// montículos).
  double _bumps(Climate c, double wx, double wy, double wz, double h) {
    final coast = _smoothstep(0.0, 0.84, h);
    final rugged = 1 - _smoothstep(0.1, 0.55, c.erosion);
    return _rolling.getNoise3(wx, wy, wz) * coast * 9.0 +
        _hills.getNoise3(wx, wy, wz) * coast * (3.2 + 4.0 * rugged) +
        _knolls.getNoise3(wx, wy, wz) * 1.3 * coast;
  }

  /// Nivel del lago de montaña en esa dirección (null si no hay).
  double? lakeLevel(double x, double y, double z) =>
      atlas?.lakeLevel(x, y, z);

  /// Cuánto oleaje del mar llega a este punto, de 0 a 1. Mar abierto: 1.
  /// Lagos y ríos (agua rodeada de tierra): 0, quietos. Cerca de la costa
  /// del mar el oleaje se va apagando, como en el agua baja de verdad.
  double swell(double x, double y, double z) {
    final r = config.radius;
    final broad = _broadHeight(_shapeHere(x, y, z), x * r, y * r, z * r);
    return 1 - _smoothstep(-2.2, -0.14, broad);
  }

  /// Altura normalizada en el punto (x, y, z) de la esfera unitaria: 1 es
  /// [PlanetConfig.maxElevation] sobre el mar.
  double elevation(double x, double y, double z) =>
      _height(_shapeHere(x, y, z), x, y, z) / config.maxElevation;

  /// Altura sobre el nivel del mar, en unidades del mundo. Sin [relief]
  /// no suma lomas ni montículos (lo que usa el atlas para colocar).
  double _height(Climate c, double x, double y, double z,
      {bool relief = true}) {
    final r = config.radius;
    final wx = x * r, wy = y * r, wz = z * r;
    final top = config.maxElevation;
    var h = _broadHeight(c, wx, wy, wz);
    _lastBroad = h;
    var bumps = 0.0;
    if (h <= 0) {
      h = math.max(h, -top);
    } else {
      if (relief) {
        bumps = _bumps(c, wx, wy, wz, h);
        h += bumps;
      }

      // Ríos por el fondo de los valles (ceros de la rareza), a nivel del
      // mar. Solo donde "llueve" lo bastante; si no, queda un valle seco.
      final flow = _smoothstep(-0.15, 0.15, _rivers.getNoise3(wx, wy, wz));
      if (flow > 0) {
        // Más anchos cuanto más cerca del mar.
        final width =
            0.024 + 0.024 * (1 - _smoothstep(0.0, 0.5, c.continentalness));
        // Fondo a −2 (antes −0,84: el río era una lámina sobre arena) con
        // orillas suaves: con orillas paradas, a través del agua clara se
        // veía una pared de triángulos en sierra.
        final bank = -2.0 + math.max(0.0, c.weirdness.abs() - width) * 22;
        final riverBed = bank + (1 - flow) * 400;
        // El relieve sigue contado aparte (la base queda en cauce − relieve):
        // sin atlas da lo mismo, y con atlas la orilla de un río dentro de
        // la franja de un lago ya no salta (`worldgen.md` §13.3).
        if (riverBed < h) h = riverBed;
      }

      // Lagos en las llanuras: hunden algunos bajos bajo el nivel del mar,
      // hasta −5 en el centro (antes −1,1: eran charcos con playas anchas y
      // la orilla se veía en terrazas).
      if (h > 0 && h < 8.4) {
        // Solo en tierras llanas y gastadas.
        final carve =
            // Rango ancho: el fondo baja de a poco (sin pared bajo el agua).
            _smoothstep(0.5, 0.82, _lakes.getNoise3(wx, wy, wz)) *
            _smoothstep(0.0, 0.4, c.erosion);
        final fade = 1 - h / 8.4;
        h = _lerp(h, -4.0, carve * fade);
      }
      h = math.min(h, top);
    }

    // Puntos de interés (§12): agujas, islas, cañones, lagos, volcanes.
    // Se aplican al suelo SIN el relieve chico y el relieve vuelve encima:
    // así la cima de una isla, el cono de un volcán o el fondo de un cañón
    // tienen lomas como todo lo demás y nada queda liso como una mesa
    // (pedido del dueño, 2026-12-05). Solo el agua de un lago y su orilla,
    // y la canaleta de una cascada, apagan el relieve ([WorldAtlas.calm]).
    final a = atlas;
    if (a != null) {
      final base = h - bumps;
      final shaped = a.shape(x, y, z, base);
      if (shaped != base || bumps != 0) {
        var detail = bumps;
        // Lo que el atlas levantó (islas del mar, la franja de un lago
        // sobre un río o un bajo) recibe el relieve de su altura nueva,
        // mezclado según cuánto subió (14 u). Entra de a poco en los
        // primeros 14 u sobre el mar: con la rampa normal (0,84 u) el pie
        // de un farallón se volvía un escalón de hasta 17 u (§13.5). Antes
        // se elegía uno u otro según la base cruzara el mar, y eso dejaba
        // paredes de 3–7 u junto a los lagos (§13.3).
        if (relief && shaped > base) {
          final lifted =
              _bumps(c, wx, wy, wz, shaped) * _smoothstep(0, 14, shaped);
          detail += (lifted - detail) * _smoothstep(0, 14, shaped - base);
        }
        final calm = a.calm(x, y, z);
        h = shaped + detail * (1 - calm);
        if (h < -top) h = -top;
        if (h > top) h = top;
      }
    }
    return h;
  }

  /// Distancia del centro a lo primero sólido en esa dirección: el suelo,
  /// o el agua si el suelo queda bajo el nivel del mar.
  double surfaceRadius(double x, double y, double z) {
    final e = elevation(x, y, z);
    return config.radius + (e > 0 ? e : 0) * config.maxElevation;
  }

  /// Distancia (unidades del mundo) para medir la pendiente.
  static const _slopeStep = 4.0;

  /// Pendiente de la forma grande del terreno (tangente: 1 = 45°), medida
  /// con dos vecinos a [_slopeStep]. Usa la forma grande (cordilleras,
  /// riscos, mesetas) y no las lomas: es lo que hace las paredes, y es
  /// más barata. No depende del nivel de detalle de la malla: el color es
  /// el mismo de cerca y de lejos.
  double _slope(double x, double y, double z, double h) {
    // Dos direcciones tangentes cualquiera a la esfera en (x, y, z).
    var ax = 0.0, ay = 1.0, az = 0.0;
    if (y.abs() > 0.9) {
      ax = 1;
      ay = 0;
    }
    var t1x = ay * z - az * y, t1y = az * x - ax * z, t1z = ax * y - ay * x;
    final l1 = math.sqrt(t1x * t1x + t1y * t1y + t1z * t1z);
    t1x /= l1;
    t1y /= l1;
    t1z /= l1;
    final t2x = y * t1z - z * t1y,
        t2y = z * t1x - x * t1z,
        t2z = x * t1y - y * t1x;
    final d = _slopeStep / config.radius;
    double at(double px, double py, double pz) {
      final len = math.sqrt(px * px + py * py + pz * pz);
      final nx = px / len, ny = py / len, nz = pz / len;
      final r = config.radius;
      _climateInto(_beside, nx, ny, nz, true);
      final b = _broadHeight(_beside, nx * r, ny * r, nz * r);
      final a = atlas;
      return a == null ? b : a.shape(nx, ny, nz, b);
    }

    final h1 = at(x + t1x * d, y + t1y * d, z + t1z * d);
    final h2 = at(x + t2x * d, y + t2y * d, z + t2z * d);
    final g1 = (h1 - h) / _slopeStep, g2 = (h2 - h) / _slopeStep;
    return math.sqrt(g1 * g1 + g2 * g2);
  }

  TerrainSample sample(double x, double y, double z) {
    final c = _here;
    _climateInto(c, x, y, z, false);
    final h = _height(c, x, y, z);
    // La forma grande con los puntos de interés: las paredes de una aguja
    // o de un cañón son roca.
    final at = atlas;
    final broad =
        at == null ? _lastBroad : at.shape(x, y, z, _lastBroad);
    final r = config.radius;
    final grain = _detail.getNoise3(x * r, y * r, z * r);
    var humidity = c.humidity;
    if (humidity < -1) humidity = -1;
    if (humidity > 1) humidity = 1;
    // La altura que "siente" el bioma se mueve con un ruido: así la línea
    // de nieve y los bordes entre biomas no salen como franjas rectas.
    final felt = math.max(h, 0) + _bands.getNoise3(x * r, y * r, z * r) * 14;
    final land = BiomeTable.pick(
      // Más frío cuanto más alto: cumbres nevadas.
      c.temperature - math.max(felt, 0) * 0.013,
      humidity,
      math.max(felt, 0),
    );

    final Biome biome;
    LinearColor color;
    final lake = h > 0 ? lakeLevel(x, y, z) : null;
    final underLake = lake != null && h < lake;
    if (h < -7) {
      biome = Biome.deepSea;
    } else if (h < 0 || underLake) {
      biome = Biome.shallowSea;
    } else if (h < beachTop) {
      biome = Biome.beach;
    } else {
      biome = land.biome;
    }

    if (underLake) {
      color = BiomePalette.shallowSea.lerp(
        BiomePalette.deepSea,
        _smoothstep(0, 11, lake - h),
      );
    } else if (h < 0) {
      color = BiomePalette.shallowSea.lerp(
        BiomePalette.deepSea,
        _smoothstep(0, 11, -h),
      );
    } else {
      final m = _mix;
      color = LinearColor(
        land.color.r * m.landR,
        land.color.g * m.landG,
        land.color.b * m.landB,
      );
      final rockR = m.rockR, rockG = m.rockG, rockB = m.rockB;
      // Acantilados: costa alta y poco erosionada.
      final cliff =
          _smoothstep(-0.25, -0.55, c.erosion) *
          _smoothstep(0.12, 0.0, c.continentalness) *
          _smoothstep(1, 4, h);
      color = color.lerp(BiomePalette.cliffs, cliff);
      // Lo empinado es roca desnuda (desde ~30°, del todo a ~45°): en las
      // paredes de las montañas no crece pasto ni se queda la nieve.
      final slope = broad > 3 ? _slope(x, y, z, broad) : 0.0;
      if (broad > 3) {
        final steep = _smoothstep(0.55, 1.0, slope);
        final rock = strataRock(h, grain);
        color = color.lerp(
          LinearColor(rock.r * rockR, rock.g * rockG, rock.b * rockB),
          steep,
        );
      }
      // Nieve en las cimas: más baja donde hace frío. Se queda en lo poco
      // empinado (hasta ~40°); en las paredes queda la roca.
      final snowLine = 78 + (c.temperature - 0.35) * 40;
      final snow =
          _smoothstep(snowLine - 6, snowLine + 6, felt) *
          (1 - _smoothstep(0.75, 0.95, slope));
      if (snow > 0) color = color.lerp(BiomePalette.snow, snow);
      color = BiomePalette.beach.lerp(
        color,
        _smoothstep(beachTop * 0.4, beachTop, h),
      );
    }
    return TerrainSample(
      elevation: h / config.maxElevation,
      moisture: (humidity + 1) * 0.5,
      biome: biome,
      // Color "pintado": el grano mueve el tono entre más cálido
      // (amarillento) y más frío (azulado), no solo el brillo.
      color: LinearColor(
        color.r * (1 + grain * 0.3),
        color.g * (1 + grain * 0.1),
        color.b * (1 - grain * 0.25),
      ),
    );
  }

  /// Roca con vetas: capas de ~7 u más claras y más oscuras (un poco más
  /// cálidas o frías), torcidas por el grano para que no sean rayas.
  static LinearColor strataRock(double h, double grain) {
    const rock = BiomePalette.rock;
    // Vetas anchas: las finas, en los parches lejanos (vértices cada
    // 10–30 u), se mezclaban en manchas sin forma ("textura sin cargar").
    final band = math.sin((h + grain * 8) * (2 * math.pi / 16));
    final fine = math.sin((h + grain * 5) * (2 * math.pi / 6.5) + 1.3);
    final shade = 1 + band * 0.18 + fine * 0.07;
    final warm = band * 0.05;
    return LinearColor(
      rock.r * (shade + warm),
      rock.g * shade,
      rock.b * (shade - warm),
    );
  }

  static double _lerp(double a, double b, double t) => a + (b - a) * t;

  static double _smoothstep(double e0, double e1, double x) {
    var t = (x - e0) / (e1 - e0);
    if (t < 0) t = 0;
    if (t > 1) t = 1;
    return t * t * (3 - 2 * t);
  }
}
