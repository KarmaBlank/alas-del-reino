import 'dart:io';
import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../sky/domain/night_look.dart';

import '../../sky/domain/day_cycle.dart';

/// Cielo, sol y luna para un mundo redondo con ciclo de día
/// (`lighting.md` §2).
///
/// El cielo del motor supone que "arriba" es +Y. En un planeta, arriba es
/// la dirección desde el centro hacia ti, así que cada cuadro se rota el
/// cielo (`environmentTransform`) para que su +Y coincida con tu arriba.
/// El sol gira alrededor del planeta según [DayCycle]: amanece, atardece y
/// anochece de verdad según dónde estés.
class SkyRig {
  SkyRig(this.scene, {this.cycle = const DayCycle()}) {
    sunDirection = cycle.sunDirection(0);
    _sky = GradientSkySource(
      sunDirection: sunDirection,
      zenithColor: _day.zenith,
      horizonColor: _day.horizon,
      groundColor: _day.ground,
      sunColor: vm.Vector3(4.5, 3.9, 3.0),
      // Disco más chico que antes (260): con el disco ancho, el bloom y la
      // neblina, mirar hacia el sol dejaba la pantalla casi blanca.
      sunSharpness: 600,
    );
    _light = DirectionalLight(
      direction: -sunDirection,
      intensity: 3.0,
      castsShadow: true,
      shadowMaxDistance: 220,
      shadowCascadeCount: 4,
      shadowMapResolution: 2048,
      // PCF bilineal: sin el giro por píxel del Poisson, que en el borde
      // sombra/sol de la hierba se veía como grano y puntitos duros
      // (`lighting.md`, «Sombras limpias»). Mismas 16 lecturas; es un
      // uniforme, no compila otra variante. Penumbra algo menor para que
      // sus 4 tomas no se vean como copias.
      shadowFilter: DirectionalShadowFilter.bilinearPcf,
      shadowSoftness: 0.16,
      shadowFadeRange: 30,
    );
    scene
      ..skybox = Skybox(_sky)
      // La luz ambiental se re-hornea cada medio segundo: el sol se mueve
      // despacio.
      ..skyEnvironment = SkyEnvironment(
        _sky,
        refresh: SkyEnvironmentRefresh.interval,
        interval: const Duration(milliseconds: 500),
      )
      ..directionalLight = _light;
  }

  final Scene scene;
  final DayCycle cycle;

  /// Dirección hacia el sol ahora, en coordenadas del mundo.
  late vm.Vector3 sunDirection;

  /// Color de la luz del sol ahora (para nubes y agua).
  vm.Vector3 sunColor = vm.Vector3(1, 0.95, 0.85);

  /// Colores del cielo ahora: arriba y cerca del horizonte.
  vm.Vector3 skyTop = vm.Vector3(0.62, 0.74, 0.92);
  vm.Vector3 skyBottom = vm.Vector3(0.42, 0.5, 0.62);

  /// Color del cielo en lo alto (para lo que refleja el agua).
  vm.Vector3 skyZenith = vm.Vector3(0.05, 0.19, 0.62);

  /// Color del horizonte (para la neblina azul de lo lejano).
  vm.Vector3 skyHorizon = vm.Vector3(0.5, 0.68, 0.92);

  /// Qué tan de día es donde estás (0 noche, 1 pleno día).
  double daylight = 1;

  /// Qué tan dorada es la hora (1 con el sol en el horizonte, 0 con el sol
  /// alto o de noche): el ambiente se entibia solo al amanecer y al
  /// atardecer, como la referencia del dueño.
  double goldenHour = 0;

  /// Cuánto alumbra la luna (0 de día y en el crepúsculo, 1 con el sol
  /// bien bajo el horizonte). `lighting.md`, «Noche con luna».
  double moonlight = 0;

  /// Cuánto se ve el disco de la luna en el cielo (entra antes que su
  /// luz: se ve salir).
  double moonGlow = 0;

  /// Cielo gris del clima (`clima.md` §10.2): 0 limpio, 1 tormenta. El
  /// cielo pierde color y se oscurece, el sol pierde fuerza y la hora
  /// dorada se apaga. Lo pone el clima antes de [update].
  double gloom = 0;

  /// Bajo techo de roca (`picar.md` §13): 0 al aire, 1 en una cueva. El
  /// sol (y la luna) se apagan con él.
  double cover = 0;

  /// Color de la luz de luna (fría, algo cian: `NightLook.moonColor`).
  static final vm.Vector3 moonColor = NightLook.moonColor;

  /// Intensidad de la luz de la luna (`lighting.md`, «Noche más oscura»).
  /// `WL_LUNA=<número>` la cambia para comparar en las fotos.
  static final double moonIntensity =
      double.tryParse(Platform.environment['WL_LUNA'] ?? '') ??
      NightLook.moonIntensity;

  /// Dirección hacia la luna: siempre llena, del lado contrario al sol.
  vm.Vector3 get moonDirection => -sunDirection;

  /// Color del contraluz (puntas del pasto, hojas): el sol de día, la luna
  /// de noche.
  vm.Vector3 get glowColor => daylight > 0.02
      ? sunColor * daylight
      // De noche más tenue: las puntas brillaban verde lima.
      : moonColor * (0.25 * moonlight);

  late final GradientSkySource _sky;
  late final DirectionalLight _light;

  static final vm.Vector3 _yUp = vm.Vector3(0, 1, 0);

  // Paletas del cielo (lineales).
  // De día, como la referencia del dueño: arriba azul turquesa, el
  // horizonte casi blanco verdoso-cian (aire lleno de luz).
  static final _day = _SkyPalette(
    zenith: vm.Vector3(0.03, 0.24, 0.58),
    horizon: vm.Vector3(0.4, 0.7, 0.8),
    ground: vm.Vector3(0.4, 0.55, 0.52),
  );
  static final _golden = _SkyPalette(
    zenith: vm.Vector3(0.16, 0.22, 0.48),
    horizon: vm.Vector3(0.95, 0.55, 0.32),
    ground: vm.Vector3(0.55, 0.40, 0.36),
  );
  // Noche verde azulada (`lighting.md`, «Noche como BotW»), no negra: el
  // cielo más claro que el suelo y el paisaje se lee.
  static final _night = _SkyPalette(
    zenith: NightLook.skyZenith,
    horizon: NightLook.skyHorizon,
    ground: NightLook.skyGround,
  );

  /// Mueve el sol a la hora de [time] y orienta el cielo para quien está
  /// parado con su "arriba" en [localUp].
  void update(vm.Vector3 localUp, double time) {
    sunDirection = cycle.sunDirection(time);
    final up = localUp.normalized();
    // Rotación mundo → cielo que lleva el arriba local a +Y.
    final toSky = vm.Quaternion.fromTwoVectors(up, _yUp).asRotationMatrix();
    scene.environmentTransform = toSky;
    _sky.sunDirection = toSky.transformed(sunDirection);

    final elevation = sunDirection.dot(up);
    daylight = _smoothstep(-0.12, 0.15, elevation);
    final grey = gloom.clamp(0.0, 1.0);
    final golden = (1 - _smoothstep(0.0, 0.35, elevation)) * (1 - 0.8 * grey);
    goldenHour = golden * daylight;
    moonlight = _smoothstep(-0.1, -0.3, elevation);
    moonGlow = _smoothstep(-0.02, -0.2, elevation);

    // Cielo: noche → dorado → día.
    final dusk = _night.lerp(_golden, _smoothstep(-0.15, 0.02, elevation));
    var sky = dusk.lerp(_day, _smoothstep(0.02, 0.3, elevation));
    // Nublado: el mismo cielo pasado a gris azulado y algo más oscuro.
    if (grey > 0) sky = sky.lerp(sky.overcast(1 - 0.4 * grey), 0.8 * grey);
    _sky
      ..zenithColor = sky.zenith
      ..horizonColor = sky.horizon
      ..groundColor = sky.ground
      ..sunColor =
          vm.Vector3(6.0, 5.2 - 1.8 * golden, 4.0 - 2.6 * golden) * daylight;
    skyTop = sky.zenith * 0.6 + sky.horizon * 0.4;
    skyBottom = sky.horizon * 0.75;
    skyHorizon = sky.horizon;
    skyZenith = sky.zenith;

    if (daylight > 0.02) {
      // De día: el sol, cálido al amanecer y al atardecer.
      // Sol dorado y cálido aun a mediodía (Ghibli / BotW).
      sunColor = vm.Vector3(1.0, 0.9 - 0.3 * golden, 0.72 - 0.42 * golden);
      // Bajo nubes de lluvia la luz llega blanca y difusa.
      if (grey > 0) {
        final w = 0.6 * grey;
        sunColor = sunColor * (1 - w) + vm.Vector3(0.92, 0.94, 1.0) * w;
      }
      _light
        ..direction = _stepped(-sunDirection)
        // Sol fuerte (referencia del dueño): cimas brillantes y sombras
        // marcadas; el cielo solo rellena.
        // Se apaga del todo antes de pasarle la luz a la luna (si no,
        // la luz saltaba de 0,1 a 0,45 al cambiar de dirección).
        ..intensity =
            5.8 *
            daylight *
            _smoothstep(0.02, 0.1, daylight) *
            (1 - 0.72 * grey) *
            (1 - cover)
        ..color = sunColor
        ..castsShadow = daylight > 0.2;
    } else {
      // De noche: la luna (del lado contrario), fría y suave; entra de a
      // poco después del crepúsculo.
      sunColor = moonColor.clone();
      _light
        ..direction = sunDirection
        // `lighting.md`, «Noche más oscura»: 1,7 → 0,85 → 0,4.
        ..intensity = moonIntensity * moonlight * (1 - 0.8 * grey) * (1 - cover)
        ..color = sunColor
        ..castsShadow = false;
    }
  }

  /// La luz gira a pasos de [_sunStep] (`rendimiento.md` §7): con el sol
  /// quieto entre pasos, la sombra del terreno (`shadowStatic`) se guarda
  /// entre cuadros en vez de rehacerse en cada uno. Un cuarto de grado no
  /// se nota.
  vm.Vector3 _stepped(vm.Vector3 dir) {
    if (_lightDir.dot(dir) < _sunStepCos) _lightDir.setFrom(dir);
    return _lightDir;
  }

  final vm.Vector3 _lightDir = vm.Vector3.zero();
  static const _sunStep = 0.25 * math.pi / 180;
  static final _sunStepCos = math.cos(_sunStep);

  static double _smoothstep(double e0, double e1, double x) {
    final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}

class _SkyPalette {
  _SkyPalette({
    required this.zenith,
    required this.horizon,
    required this.ground,
  });

  final vm.Vector3 zenith, horizon, ground;

  /// El mismo cielo cubierto: cada color a su brillo en gris azulado,
  /// por [dim].
  _SkyPalette overcast(double dim) {
    vm.Vector3 g(vm.Vector3 c) {
      final l = 0.3 * c.x + 0.55 * c.y + 0.15 * c.z;
      return vm.Vector3(l * 0.95, l, l * 1.08) * dim;
    }

    // Arriba casi tan claro como el horizonte: el cielo cubierto es
    // parejo, no un degradado azul.
    final h = g(horizon);
    return _SkyPalette(
      zenith: g(zenith) * 0.4 + h * 0.6,
      horizon: h,
      ground: g(ground),
    );
  }

  _SkyPalette lerp(_SkyPalette o, double t) => _SkyPalette(
    zenith: zenith + (o.zenith - zenith) * t,
    horizon: horizon + (o.horizon - horizon) * t,
    ground: ground + (o.ground - ground) * t,
  );
}
