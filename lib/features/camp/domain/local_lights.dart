import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Una luz local pedida este cuadro (antorcha o fogata, `recursos.md`
/// §9.2).
class LocalLightRequest {
  LocalLightRequest(this.position, this.range, this.color, this.intensity);
  final Vector3 position;

  /// Alcance (u): la luz llega a 0 ahí, sin escalón.
  final double range;
  final Vector3 color;
  final double intensity;
}

/// Una luz que se dibuja: lo pedido por última vez y su fundido.
class LocalLightSlot {
  LocalLightSlot(this.key, this.light);
  final Object key;
  LocalLightRequest light;
  double fade = 0;

  /// Intensidad con el fundido.
  double get shownIntensity => light.intensity * fade;
}

/// Elige hasta [maxLights] luces (§9.2): las de mayor intensidad /
/// distancia² a la cámara. Cada una entra y sale con fundido de
/// [fadeTime]; una que deja de pedirse se apaga con fundido en su último
/// lugar. Dart puro.
class LocalLightPicker {
  static const maxLights = 4;
  static const fadeTime = 0.5;

  final Map<Object, LocalLightRequest> _asked = {};

  /// Los lugares ocupados (a lo sumo [maxLights]).
  final List<LocalLightSlot> slots = [];

  /// Pide la luz [key] este cuadro.
  void submit(Object key, LocalLightRequest light) => _asked[key] = light;

  /// Avanza [dt] con la cámara en [camera] y olvida lo pedido.
  void step(double dt, Vector3 camera) {
    double score(LocalLightRequest l) =>
        l.intensity / math.max(l.position.distanceToSquared(camera), 1e-4);
    final wanted = _asked.entries.toList()
      ..sort((a, b) => score(b.value).compareTo(score(a.value)));
    final top = {for (final e in wanted.take(maxLights)) e.key};
    final rate = dt / fadeTime;
    for (final s in slots) {
      final l = _asked[s.key];
      if (l != null) s.light = l;
      final up = l != null && top.contains(s.key);
      s.fade = (s.fade + (up ? rate : -rate)).clamp(0.0, 1.0);
    }
    slots.removeWhere((s) => s.fade <= 0 && !top.contains(s.key));
    for (final e in wanted.take(maxLights)) {
      if (slots.length >= maxLights) break;
      if (slots.any((s) => s.key == e.key)) continue;
      // Nace en 0 y sube en los cuadros que siguen.
      slots.add(LocalLightSlot(e.key, e.value));
    }
    _asked.clear();
  }
}
