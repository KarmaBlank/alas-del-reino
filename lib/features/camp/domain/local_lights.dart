import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Una luz local pedida este cuadro (antorcha o fogata, `recursos.md`
/// §9.2). Se reusa de un cuadro al otro (sin reservar memoria).
class LocalLightRequest {
  LocalLightRequest(this.position, this.range, this.color, this.intensity);
  final Vector3 position;

  /// Alcance (u): la luz llega a 0 ahí, sin escalón.
  double range;
  final Vector3 color;
  double intensity;

  void setFrom(LocalLightRequest o) {
    position.setFrom(o.position);
    range = o.range;
    color.setFrom(o.color);
    intensity = o.intensity;
  }
}

/// Una luz que se dibuja: lo pedido por última vez (copiado) y su
/// fundido.
class LocalLightSlot {
  LocalLightSlot(this.key, LocalLightRequest l)
      : light = LocalLightRequest(
            l.position.clone(), l.range, l.color.clone(), l.intensity);
  final Object key;
  final LocalLightRequest light;
  double fade = 0;

  /// Intensidad con el fundido.
  double get shownIntensity => light.intensity * fade;
}

/// Elige hasta [maxLights] luces (§9.2): las de mayor intensidad /
/// distancia² a la cámara. Cada una entra y sale con fundido de
/// [fadeTime]; una que deja de pedirse se apaga con fundido en su último
/// lugar. Sin ordenar listas ni reservar memoria en cada cuadro: las
/// mejores 4 salen de una pasada. Dart puro.
class LocalLightPicker {
  static const maxLights = 4;
  static const fadeTime = 0.5;

  // Lo pedido este cuadro: claves y pedidos reusados, [_n] en uso.
  final List<Object> _keys = [];
  final List<LocalLightRequest> _asked = [];
  int _n = 0;

  // Las mejores de este cuadro (índices en lo pedido), de mejor a peor.
  final List<int> _top = List.filled(maxLights, -1);
  final List<double> _topScore = List.filled(maxLights, 0);
  int _topN = 0;

  /// Los lugares ocupados (a lo sumo [maxLights]).
  final List<LocalLightSlot> slots = [];

  /// El pedido de [key] para este cuadro, para llenarlo en su lugar (el
  /// mismo objeto si ya se pidió este cuadro).
  LocalLightRequest ask(Object key) {
    final i = _indexOf(key);
    if (i >= 0) return _asked[i];
    if (_n == _asked.length) {
      _keys.add(key);
      _asked.add(LocalLightRequest(Vector3.zero(), 0, Vector3.zero(), 0));
    } else {
      _keys[_n] = key;
    }
    return _asked[_n++];
  }

  /// Pide la luz [key] este cuadro (copia [light]).
  void submit(Object key, LocalLightRequest light) => ask(key).setFrom(light);

  int _indexOf(Object key) {
    for (var i = 0; i < _n; i++) {
      if (_keys[i] == key) return i;
    }
    return -1;
  }

  bool _inTop(Object key) {
    for (var t = 0; t < _topN; t++) {
      if (_keys[_top[t]] == key) return true;
    }
    return false;
  }

  /// Avanza [dt] con la cámara en [camera] y olvida lo pedido.
  void step(double dt, Vector3 camera) {
    // Las mejores [maxLights], de una pasada.
    _topN = 0;
    for (var i = 0; i < _n; i++) {
      final l = _asked[i];
      final sc =
          l.intensity / math.max(l.position.distanceToSquared(camera), 1e-4);
      var at = _topN;
      while (at > 0 && _topScore[at - 1] < sc) {
        at--;
      }
      if (at >= maxLights) continue;
      final last = math.min(_topN, maxLights - 1);
      for (var k = last; k > at; k--) {
        _top[k] = _top[k - 1];
        _topScore[k] = _topScore[k - 1];
      }
      _top[at] = i;
      _topScore[at] = sc;
      if (_topN < maxLights) _topN++;
    }
    final rate = dt / fadeTime;
    for (var k = slots.length - 1; k >= 0; k--) {
      final s = slots[k];
      final i = _indexOf(s.key);
      if (i >= 0) s.light.setFrom(_asked[i]);
      final top = _inTop(s.key);
      final up = i >= 0 && top;
      s.fade = (s.fade + (up ? rate : -rate)).clamp(0.0, 1.0);
      if (s.fade <= 0 && !top) slots.removeAt(k);
    }
    for (var t = 0; t < _topN; t++) {
      if (slots.length >= maxLights) break;
      final key = _keys[_top[t]];
      var has = false;
      for (final s in slots) {
        if (s.key == key) {
          has = true;
          break;
        }
      }
      // Nace en 0 y sube en los cuadros que siguen.
      if (!has) slots.add(LocalLightSlot(key, _asked[_top[t]]));
    }
    _n = 0;
  }
}
