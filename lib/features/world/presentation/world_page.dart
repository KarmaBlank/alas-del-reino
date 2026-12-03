import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';
import 'package:flutter_scene/scene.dart';
import 'package:material_ui/material_ui.dart';

import '../../flight/presentation/flight_keyboard.dart';
import '../../planet/domain/planet_config.dart';
import 'world_game.dart';

/// Pantalla principal: volar sobre el planeta, o verlo desde órbita (Tab).
class WorldPage extends StatefulWidget {
  const WorldPage({super.key});

  @override
  State<WorldPage> createState() => _WorldPageState();
}

const _levelKeys = [
  LogicalKeyboardKey.digit1,
  LogicalKeyboardKey.digit2,
  LogicalKeyboardKey.digit3,
  LogicalKeyboardKey.digit4,
  LogicalKeyboardKey.digit5,
];

class _WorldPageState extends State<WorldPage> {
  final WorldGame _game = WorldGame();
  final math.Random _random = math.Random();

  bool _ready = false;
  bool _generating = false;
  Object? _error;

  @override
  void initState() {
    super.initState();
    _start();
  }

  Future<void> _start() async {
    try {
      await _game.init();
      await _game.loadPlanet(const PlanetConfig(seed: 42));
      if (mounted) setState(() => _ready = true);
    } catch (e) {
      if (mounted) setState(() => _error = e);
    }
  }

  Future<void> _newPlanet() async {
    setState(() => _generating = true);
    final seed = _random.nextInt(1 << 30);
    await _game.loadPlanet(_game.config!.copyWith(seed: seed));
    if (mounted) setState(() => _generating = false);
  }

  KeyEventResult _onKey(FocusNode node, KeyEvent event) {
    if (event is! KeyDownEvent) return KeyEventResult.ignored;
    final key = event.logicalKey;
    if (key == LogicalKeyboardKey.tab) {
      _game.toggleMode();
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.keyR) {
      _game.respawn();
      return KeyEventResult.handled;
    }
    // 1–5: probar los niveles de alas (temporal, hasta tener progresión).
    final digit = _levelKeys.indexOf(key);
    if (digit >= 0) {
      _game.setLevel(digit + 1);
      return KeyEventResult.handled;
    }
    return KeyEventResult.ignored;
  }

  @override
  Widget build(BuildContext context) {
    if (_error != null) {
      return _CenteredText('No se pudo iniciar el motor 3D:\n$_error');
    }
    if (!_ready) {
      return const _CenteredText('Generando el mundo…', loading: true);
    }
    return Focus(
      autofocus: true,
      onKeyEvent: _onKey,
      child: ValueListenableBuilder<ViewMode>(
        valueListenable: _game.mode,
        builder: (context, mode, _) => Stack(
          children: [
            Positioned.fill(
              child: CameraControls(
                controller: _game.orbit,
                enabled: mode == ViewMode.planet,
                child: SceneView(
                  _game.scene,
                  onTick: (_, dt) => _game.tick(dt, FlightKeyboard.read()),
                ),
              ),
            ),
            Positioned(
              left: 16,
              top: 16,
              child: mode == ViewMode.flight
                  ? _FlightHud(data: _game.hud)
                  : _PlanetHud(
                      seed: _game.config!.seed,
                      generating: _generating,
                      onNewPlanet: _generating ? null : _newPlanet,
                    ),
            ),
            Positioned(right: 16, top: 16, child: _FpsBadge(fps: _game.fps)),
          ],
        ),
      ),
    );
  }
}

/// Contador de cuadros por segundo: verde si va a 55+, ámbar si baja, rojo
/// si va mal. Sirve para vigilar que todo vaya a 60.
class _FpsBadge extends StatelessWidget {
  const _FpsBadge({required this.fps});
  final ValueListenable<double> fps;

  @override
  Widget build(BuildContext context) {
    return ValueListenableBuilder<double>(
      valueListenable: fps,
      builder: (context, v, _) {
        final color = v >= 55
            ? const Color(0xFF8BE38B)
            : v >= 40
            ? const Color(0xFFFFD27A)
            : const Color(0xFFFF7A7A);
        return DecoratedBox(
          decoration: BoxDecoration(
            color: Colors.black.withValues(alpha: 0.35),
            borderRadius: BorderRadius.circular(8),
          ),
          child: Padding(
            padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
            child: Text(
              '${v.round()} FPS',
              style: Theme.of(context).textTheme.bodySmall?.copyWith(
                color: color,
                fontFeatures: const [FontFeature.tabularFigures()],
              ),
            ),
          ),
        );
      },
    );
  }
}

class _Panel extends StatelessWidget {
  const _Panel({required this.children});
  final List<Widget> children;

  @override
  Widget build(BuildContext context) {
    return DecoratedBox(
      decoration: BoxDecoration(
        color: Colors.black.withValues(alpha: 0.35),
        borderRadius: BorderRadius.circular(12),
      ),
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          mainAxisSize: MainAxisSize.min,
          children: children,
        ),
      ),
    );
  }
}

class _FlightHud extends StatelessWidget {
  const _FlightHud({required this.data});
  final ValueListenable<FlightHudData?> data;

  @override
  Widget build(BuildContext context) {
    final small = Theme.of(context).textTheme.bodySmall;
    return ValueListenableBuilder<FlightHudData?>(
      valueListenable: data,
      builder: (_, d, _) {
        if (d == null) return const SizedBox.shrink();
        final state = d.diving
            ? 'Buceando'
            : d.grounded
            ? (d.inWater ? 'Nadando' : 'En tierra')
            : (d.inUpdraft ? 'Corriente ascendente' : 'Planeando');
        return _Panel(
          children: [
            Text(
              'Alas · nivel ${d.level}',
              style: small?.copyWith(color: Colors.white),
            ),
            const SizedBox(height: 6),
            _ChargePips(charges: d.charges, max: d.maxCharges),
            const SizedBox(height: 6),
            Text(
              '$state · altura ${d.altitude.toStringAsFixed(1)} '
              '/ ${d.ceiling.toStringAsFixed(0)}',
              style: small?.copyWith(
                color: d.inUpdraft ? const Color(0xFFFFD27A) : Colors.white70,
              ),
            ),
            const SizedBox(height: 6),
            _Speedometer(speed: d.speed, max: d.maxSpeed),
            const SizedBox(height: 8),
            Text(
              'W/S adelante·atrás (suelo) · subir·bajar (aire)\n'
              'A/D girar · Espacio saltar/aletear/brazada\n'
              'Pica rápido al agua para bucear; sube rápido para salir\n'
              'Shift correr/impulso · R reaparecer\n'
              '1–5 probar nivel de alas · Tab ver el planeta',
              style: small?.copyWith(color: Colors.white60, height: 1.4),
            ),
          ],
        );
      },
    );
  }
}

/// Una pluma por aleteo disponible; la que se está recargando, a medias.
class _ChargePips extends StatelessWidget {
  const _ChargePips({required this.charges, required this.max});
  final double charges;
  final int max;

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        for (var i = 0; i < max; i++)
          Padding(
            padding: const EdgeInsets.only(right: 4),
            child: Icon(
              Icons.air,
              size: 18,
              color: Color.lerp(
                Colors.white24,
                const Color(0xFFFFD27A),
                (charges - i).clamp(0.0, 1.0),
              ),
            ),
          ),
      ],
    );
  }
}

class _PlanetHud extends StatelessWidget {
  const _PlanetHud({
    required this.seed,
    required this.generating,
    required this.onNewPlanet,
  });

  final int seed;
  final bool generating;
  final VoidCallback? onNewPlanet;

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;
    return _Panel(
      children: [
        Text(
          'Alas del Reino',
          style: text.titleMedium?.copyWith(color: Colors.white),
        ),
        Text(
          'Semilla $seed',
          style: text.bodySmall?.copyWith(color: Colors.white70),
        ),
        const SizedBox(height: 4),
        Text(
          'Arrastra para girar · rueda para acercar · Tab volar',
          style: text.bodySmall?.copyWith(color: Colors.white54),
        ),
        const SizedBox(height: 8),
        FilledButton.tonalIcon(
          onPressed: onNewPlanet,
          icon: generating
              ? const SizedBox.square(
                  dimension: 16,
                  child: CircularProgressIndicator(strokeWidth: 2),
                )
              : const Icon(Icons.public),
          label: const Text('Nuevo planeta'),
        ),
      ],
    );
  }
}

class _CenteredText extends StatelessWidget {
  const _CenteredText(this.message, {this.loading = false});
  final String message;
  final bool loading;

  @override
  Widget build(BuildContext context) {
    return ColoredBox(
      color: const Color(0xFF0E1A24),
      child: Center(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (loading) const CircularProgressIndicator(),
            const SizedBox(height: 16),
            Text(
              message,
              textAlign: TextAlign.center,
              style: const TextStyle(color: Colors.white70),
            ),
          ],
        ),
      ),
    );
  }
}

/// Velocímetro: la rapidez con número y una barra que se llena hacia el
/// tope; se pone dorada cuando vas a más de 3/4 del tope.
class _Speedometer extends StatelessWidget {
  const _Speedometer({required this.speed, required this.max});

  final double speed;
  final double max;

  @override
  Widget build(BuildContext context) {
    final small = Theme.of(context).textTheme.bodySmall;
    final fraction = (speed / max).clamp(0.0, 1.0);
    final color = fraction > 0.75
        ? const Color(0xFFFFD27A)
        : const Color(0xFF9FD8FF);
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        SizedBox(
          width: 92,
          child: Text(
            'rapidez ${speed.toStringAsFixed(1)}',
            style: small?.copyWith(color: Colors.white70),
          ),
        ),
        SizedBox(
          width: 110,
          height: 5,
          child: ClipRRect(
            borderRadius: BorderRadius.circular(3),
            child: LinearProgressIndicator(
              value: fraction,
              backgroundColor: Colors.white12,
              valueColor: AlwaysStoppedAnimation(color),
            ),
          ),
        ),
      ],
    );
  }
}
