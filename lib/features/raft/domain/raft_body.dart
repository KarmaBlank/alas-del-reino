import 'dart:math' as math;

import 'package:vector_math/vector_math_64.dart';

import 'raft_rules.dart';
import 'raft_wind.dart';

/// Lo que empuja a la balsa en un paso.
class RaftDrive {
  const RaftDrive({
    this.row = 0,
    this.turn = 0,
    this.hoisted = false,
    this.wind = 0,
    this.windTo,
    this.blow = 0,
    this.blowTo,
  });

  /// Remo (−1 atrás, 1 adelante) y giro (1 a la derecha).
  final double row, turn;
  final bool hoisted;

  /// Viento del clima (0..1) y hacia dónde sopla.
  final double wind;
  final Vector3? windTo;

  /// El hechizo Soplo (0..1) y hacia dónde.
  final double blow;
  final Vector3? blowTo;
}

/// La balsa en el agua (`balsa_y_viento.md` §3): un cuerpo con paso fijo
/// que sigue la altura y la inclinación de las olas. Dart puro, en doble
/// precisión (a 12 500 u del centro la simple salta de a 1 mm).
class RaftBody {
  RaftBody({
    required Vector3 pivot,
    required Vector3 bow,
    required this.water,
    required this.floor,
  }) : radial = pivot.normalized(),
       radius = pivot.length,
       bow = bow.clone() {
    _straighten();
    _save();
  }

  static const step = 1 / 60;

  /// Radio del agua y del fondo en una dirección unitaria.
  final double Function(Vector3 dir) water, floor;

  /// Dónde está el centro de los troncos, su radio y la proa (tangente).
  final Vector3 radial, bow;
  double radius;

  /// Rapidez a lo largo y de costado (u/s), giro (rad/s) y al subir.
  double speed = 0, slip = 0, spin = 0, rise = 0;

  /// Pendiente a lo largo y de costado, y cuánto cambian.
  double pitch = 0, roll = 0, _pitchV = 0, _rollV = 0;

  /// Lo que pedía el agua en el paso anterior: los resortes siguen también
  /// lo rápido que cambia, y no se atrasan en cada cresta.
  double? _top, _tp, _tr;

  /// Toca el fondo.
  bool aground = false;

  double _left = 0;

  /// El tiempo del agua del paso que corre: [water] la mira en ese
  /// instante, así 30 FPS dan lo mismo que 60.
  double time = 0;
  final _was = _Snap(), _now = _Snap();

  static const rowSpeed = 2.6, backSpeed = 1.3;
  static const _drag = 0.25, _calm = 0.12, _keel = 2.5;
  static const _heaveW = 9.0, _tiltW = 6.0, _maxTilt = 0.35;

  /// Lo que se hunde bajo la cubierta, y lo que asoma según la carga.
  static const draft = 0.16;
  static double freeboard(double load) => 0.17 - 0.09 * load;

  /// A la derecha de la proa, vista desde arriba.
  Vector3 get side => bow.cross(radial);

  void _straighten() {
    radial.normalize();
    bow
      ..sub(radial * bow.dot(radial))
      ..normalize();
  }

  /// Avanza [dt] s en pasos de [step]; no depende de los FPS.
  void advance(double dt, RaftLayout l, RaftDrive d, {double now = 0}) {
    _left = math.min(_left + dt, 0.25);
    while (_left >= step - 1e-9) {
      _left -= step;
      time = now - _left;
      _was.copy(_now);
      _tick(l, d);
      _save();
    }
  }

  void _save() => _now
    ..radial.setFrom(radial)
    ..bow.setFrom(bow)
    ..radius = radius
    ..pitch = pitch
    ..roll = roll;

  static double _force(double v) => _drag * v * v.abs() + _calm * v;

  void _tick(RaftLayout l, RaftDrive d) {
    final slow = 1 - 0.4 * l.load;
    final right = side;

    // Lo que empuja a lo largo: remo, viento y soplo.
    var push = 0.0;
    if (l.oar != null) {
      push += _force((d.row >= 0 ? rowSpeed : backSpeed) * d.row * slow);
    }
    final n = d.hoisted ? RaftWind.sails(l.sails) : 0.0;
    void blow(double strength, Vector3? to) {
      if (n == 0 || strength <= 0 || to == null) return;
      final flat = to - radial * to.dot(radial);
      if (flat.length2 < 1e-9) return;
      flat.normalize();
      push += n * _force(RaftWind.speed(strength, bow.dot(flat)) * slow);
    }

    blow(d.wind, d.windTo);
    blow(d.blow, d.blowTo);
    var shove = 0.0;
    if (d.blow > 0 && d.blowTo != null) {
      // Al casco también lo corre un poco.
      push += 0.8 * d.blow * bow.dot(d.blowTo!);
      shove = 1.5 * d.blow * right.dot(d.blowTo!);
    }
    speed += (push - _force(speed)) * step;
    slip += (shove - _keel * slip) * step;
    final heavy = 1 / (0.6 + 0.2 * l.halfLength);
    final want = l.oar == null
        ? 0.0
        : d.turn * heavy * (0.55 + 0.1 * speed.abs().clamp(0.0, 4.0));
    spin += (want - spin) * step * 2.2;

    // Mueve; si el fondo sube hasta los troncos, no avanza hacia allá.
    final r0 = radial.clone(), b0 = bow.clone();
    radial.add((bow * speed + right * slip) * (step / radius));
    radial.normalize();
    final cs = math.cos(spin * step), sn = math.sin(spin * step);
    bow.setFrom(bow * cs + right * sn);
    _straighten();
    aground = _shallow(l, radial, bow) < draft;
    if (aground && _climbs(l, right)) {
      radial.setFrom(r0);
      bow.setFrom(b0);
      speed *= 0.6;
      slip = 0;
      spin *= 0.6;
    }

    // Sigue la ola con resortes críticos.
    final s = side;
    final hb = _height(bow * l.halfLength), hs = _height(bow * -l.halfLength);
    final hr = _height(s * l.halfWidth), hl = _height(s * -l.halfWidth);
    final mid = (_height(Vector3.zero()) * 2 + hb + hs + hr + hl) / 6;
    final top = mid + freeboard(l.load);
    final up = _rate(_top, top);
    _top = top;
    rise +=
        (_heaveW * _heaveW * (top - radius) - 2 * _heaveW * (rise - up)) *
        step;
    radius += rise * step;
    final tp = ((hb - hs) / (2 * l.halfLength)).clamp(-_maxTilt, _maxTilt);
    final tr = ((hr - hl) / (2 * l.halfWidth)).clamp(-_maxTilt, _maxTilt);
    final dp = _rate(_tp, tp), dr = _rate(_tr, tr);
    _tp = tp;
    _tr = tr;
    _pitchV +=
        (_tiltW * _tiltW * (tp - pitch) - 2 * _tiltW * (_pitchV - dp)) * step;
    pitch += _pitchV * step;
    _rollV +=
        (_tiltW * _tiltW * (tr - roll) - 2 * _tiltW * (_rollV - dr)) * step;
    roll += _rollV * step;
  }

  static double _rate(double? was, double now) =>
      was == null ? 0 : ((now - was) / step).clamp(-6.0, 6.0);

  /// La altura donde se apoya: el agua o el fondo si no la hay.
  double _height(Vector3 off) {
    final d = (radial * radius + off)..normalize();
    return math.max(water(d), floor(d) + draft);
  }

  /// Si hacia donde va el fondo sube. Se mira a [_probe] u, no en el paso
  /// mismo: así una ola que baja no parece tierra.
  bool _climbs(RaftLayout l, Vector3 right) {
    final v = bow * speed + right * slip;
    if (v.length2 < 1e-10) return spin.abs() > 1e-4;
    v.scale(_probe / v.length);
    double highest(Vector3 at) {
      final s = side;
      var most = 0.0;
      for (final (a, b) in const [(1, 0), (-1, 0), (0, 1), (0, -1)]) {
        final d = (at + bow * (a * l.halfLength) + s * (b * l.halfWidth))
          ..normalize();
        most = math.max(most, floor(d));
      }
      return most;
    }

    final at = radial * radius;
    return highest(at + v) > highest(at) + 0.004;
  }

  static const _probe = 0.2;

  /// La hondura del punto menos hondo bajo la balsa.
  double _shallow(RaftLayout l, Vector3 at, Vector3 ahead) {
    final s = ahead.cross(at);
    var least = double.infinity;
    for (final (a, b) in const [(1, 0), (-1, 0), (0, 1), (0, -1)]) {
      final d = (at * radius +
          ahead * (a * l.halfLength) +
          s * (b * l.halfWidth))
        ..normalize();
      least = math.min(least, water(d) - floor(d));
    }
    return least;
  }

  /// El marco de la obra ahora (interpolado entre dos pasos): su centro,
  /// arriba y su eje este.
  ({Vector3 center, Vector3 up, Vector3 east}) frame(RaftLayout l) {
    final k = (_left / step).clamp(0.0, 1.0);
    double mix(double a, double b) => a + (b - a) * k;
    final r = (_was.radial * (1 - k) + _now.radial * k)..normalize();
    final b = _was.bow * (1 - k) + _now.bow * k;
    final s = b.cross(r);
    final up = (r -
        b * mix(_was.pitch, _now.pitch) -
        s * mix(_was.roll, _now.roll))
      ..normalize();
    b
      ..sub(up * b.dot(up))
      ..normalize();
    // Los ejes de la obra desde la proa: proa = este·bx + norte·bz, con
    // norte = este × arriba.
    final q = up.cross(b);
    final east = b * l.bowX + q * l.bowZ;
    final north = east.cross(up);
    final center = r * mix(_was.radius, _now.radius) -
        east * l.cx -
        north * l.cz;
    return (center: center, up: up, east: east);
  }

  /// La pone en el marco de su obra (al cargar, o si cambió de forma).
  void setFrame(RaftLayout l, Vector3 center, Vector3 up, Vector3 east) {
    final u = up.normalized();
    final e = (east - u * east.dot(u))..normalize();
    final north = e.cross(u);
    final p = center + e * l.cx + north * l.cz;
    radius = p.length;
    radial.setFrom(p);
    bow.setFrom(e * l.bowX + north * l.bowZ);
    // La inclinación que ya traía, para que no salte.
    final r = p.normalized();
    final along = u.dot(r);
    _straighten();
    pitch = -u.dot(bow) / along;
    roll = -u.dot(side) / along;
    _save();
    _was.copy(_now);
  }

  /// Lo que manda quien la mueve (§7) y cómo lo sigue el resto.
  Map<String, Object?> toJson() => {
    'r': [radial.x, radial.y, radial.z],
    'p': [bow.x, bow.y, bow.z],
    'v': [speed, slip, spin],
  };

  /// Se acerca a lo que mandó quien la mueve; [k] 1: de una.
  void follow(Map<String, Object?> j, double k) {
    final r = j['r'], p = j['p'], v = j['v'];
    if (r is! List || p is! List || v is! List) return;
    if (r.length != 3 || p.length != 3 || v.length != 3) return;
    double at(List l, int i) => (l[i] as num).toDouble();
    radial.setFrom(radial * (1 - k) + Vector3(at(r, 0), at(r, 1), at(r, 2)) * k);
    bow.setFrom(bow * (1 - k) + Vector3(at(p, 0), at(p, 1), at(p, 2)) * k);
    speed = at(v, 0);
    slip = at(v, 1);
    spin = at(v, 2);
    _straighten();
  }
}

class _Snap {
  final radial = Vector3.zero(), bow = Vector3.zero();
  double radius = 0, pitch = 0, roll = 0;
  void copy(_Snap o) {
    radial.setFrom(o.radial);
    bow.setFrom(o.bow);
    radius = o.radius;
    pitch = o.pitch;
    roll = o.roll;
  }
}
