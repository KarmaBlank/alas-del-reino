import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../creatures/domain/body/leg_ik.dart';
import 'colossus_pathfinder.dart';
import 'titan_forms.dart';

/// El radio del suelo en una dirección unitaria (el planeta lo da).
typedef ColossusGround = double Function(Vector3 unitDirection);

/// Las medidas de la tortuga colosal (`colosales.md` §7.1), en u y en el
/// marco del cuerpo: x a la derecha, y arriba, z adelante; el suelo en
/// y = 0 en reposo.
abstract final class ColossusShape {
  /// Alto del caparazón (lo que se ve en el horizonte).
  static const height = 200.0;

  /// Largo y ancho del caparazón.
  static const length = 330.0, width = 240.0;

  /// Altura de las caderas (y del origen del cuerpo) en reposo.
  static const hipHeight = 70.0;

  /// Caderas: x a los lados, z adelante (+) o atrás (−).
  static const hipX = 95.0, hipZ = 100.0;

  /// Dónde apoya el pie, hacia afuera de la cadera (patas abiertas).
  static const footX = 128.0;

  /// Muslo y pierna.
  static const upper = 50.0, lower = 46.0;

  /// Base del cuello, su largo y el de la cabeza.
  static final neckBase = Vector3(0, 95, 150);
  static const neck = 72.0, head = 46.0;

  /// Base de la cola y su largo.
  static final tailBase = Vector3(0, 62, -158);
  static const tail = 46.0;

  /// Articulaciones: cuerpo, cuello, cabeza, cola y dos por pata.
  static const jointCount = 12;
  static const body = 0, neckJ = 1, headJ = 2, tailJ = 3;

  /// Muslo de la pata [leg] (0 del-izq, 1 del-der, 2 tras-izq, 3 tras-der);
  /// la pierna es el siguiente.
  static int thigh(int leg) => 4 + 2 * leg;

  /// Lado (−1 izquierda, 1 derecha) y adelante (1) o atrás (−1).
  static double side(int leg) => leg.isEven ? -1 : 1;
  static double front(int leg) => leg < 2 ? 1 : -1;
}

/// Un colosal que camina por una ruta (`colosales.md` §7.1): paso lento y
/// pesado de una pata a la vez, pies que no se deslizan (IK de dos
/// huesos), cuerpo a la altura de sus pisadas, giro lento y rebote al
/// apoyar. Dart puro, a paso fijo de 1/30 s. Da los marcos de sus 12
/// articulaciones (12 floats cada una:
/// posición y ejes X, Y, Z) para la malla con *skinning*.
class ColossusWalker {
  ColossusWalker(
    this.route,
    this.ground, {
    this.speed = 3,
    double start = 0,
    this.scale = 1,
    this.dims = ColossusDims.classic,
  }) : distance = start {
    _dir.setFrom(route.at(distance));
    _tangentAt(distance, _fwd);
    for (var k = 0; k < 4; k++) {
      _feet.add(Vector3.zero());
      _lift.add(Vector3.zero());
      _target.add(Vector3.zero());
      _base.add(Vector3.zero());
      _swinging.add(false);
      _knees.add(Vector3.zero());
    }
    _placeFeetAtStart();
    _pose(0);
  }

  /// Paso fijo (s).
  static const step = 1 / 30;

  /// Largo de un ciclo de pasos (u): con 3 u/s, 20 s.
  static const stride = 60.0;

  /// Cuánto sube el pie en el aire.
  static const lift = 12.0;

  /// Giro máximo del cuerpo (rad/s).
  static const maxTurn = 0.04;

  /// Fracción del ciclo en el aire de cada pata, y cuándo empieza la de
  /// cada una: secuencia lateral (tras-izq, del-izq, tras-der, del-der).
  static const swing = 0.25;
  static const offsets = [0.25, 0.75, 0.0, 0.5];

  ColossusRoute route;
  final ColossusGround ground;

  /// Tamaño respecto de [ColossusShape] (cada especie el suyo,
  /// `colosales.md` §9.4). Todo el cuerpo crece igual: medidas, paso y
  /// los ejes de los marcos (la malla con *skinning* crece con ellos).
  final double scale;

  /// Las medidas del esqueleto (`fauna_por_planeta.md` §7: cada titán del
  /// planeta las suyas). El paso crece con el largo de la pata: los de
  /// patas largas van con zancadas largas y lentas.
  final ColossusDims dims;
  double get _stride => stride * scale * dims.legScale;

  /// Nadar (`colosales.md` §11.4, un domado de tierra cruzando el mar):
  /// radio del fondo virtual mientras nada (null: no nada) y del agua
  /// ([swimWater]). Con más de 3 u de agua se va hundiendo hasta este
  /// fondo (a 18 u de agua, del todo; las patas pasan por el lecho, bajo
  /// el agua; nada, a [swimPace], desde 10 u): el cuerpo va medio hundido con el lomo afuera, y a
  /// [swimPace] del paso.
  double? get swimFloor => _swimFloor;
  set swimFloor(double? v) {
    if (v == _swimFloor) return;
    _swimFloor = v;
    // Los pies, de nuevo en su suelo (como al volver de avanzar barato).
    _stale = true;
  }

  double? _swimFloor;
  double swimWater = 0;
  static const swimPace = 0.5;

  /// Si ahora va nadando (el suelo de verdad, más abajo que [swimFloor]).
  bool get swimming => _swim > 0.5;
  double _swim = 0;

  double _floor(Vector3 d) {
    final g = ground(d);
    final f = swimFloor;
    if (f == null || g < f) return f ?? g;
    final t = ((swimWater - g - 3) / 15).clamp(0.0, 1.0);
    return g + (f - g) * t * t * (3 - 2 * t);
  }

  /// Rapidez de crucero (u/s) y la de ahora (arranca y frena despacio).
  final double speed;
  double currentSpeed = 0;

  /// Cuánto más rápido va de crucero (§11.1: al doble lejos de la vista).
  double pace = 1;

  /// Parar (§11.4): frena y queda quieto al terminar un paso, con las
  /// cuatro patas en el suelo. Al soltarlo sigue su ruta.
  bool get hold => _hold;
  set hold(bool v) {
    if (v == _hold) return;
    _hold = v;
    if (v) {
      // El primer fin de paso (cuarto de ciclo) a ≥ 10 u.
      final q = _stride / 4;
      _stopAt = ((travel + 10) / q).ceilToDouble() * q;
    }
  }

  bool _hold = false;
  double _stopAt = 0;

  /// Parado del todo (por [hold]).
  bool get stopped => _hold && currentSpeed == 0;

  /// Recorrido a lo largo de [route] y en total (la fase de los pasos).
  double distance;
  double travel = 0;

  /// Marcos de las articulaciones (12 floats cada una, en el mundo).
  final Float64List frames = Float64List(ColossusShape.jointCount * 12);

  /// Pisadas desde la última vez que se vaciaron (el polvo y la fauna).
  final List<Vector3> footfalls = [];

  final List<Vector3> _feet = [], _lift = [], _target = [], _base = [];
  final List<Vector3> _knees = [];
  final List<bool> _swinging = [];
  final Vector3 _dir = Vector3.zero(), _fwd = Vector3.zero();
  final Vector3 _origin = Vector3.zero(),
      _up = Vector3.zero(),
      _right = Vector3.zero(),
      _f = Vector3.zero();
  double _acc = 0, _time = 0;
  double _bob = 0, _bobV = 0, _pitch = 0, _roll = 0, _yawRate = 0;

  // Temporales.
  final Vector3 _a = Vector3.zero(),
      _b = Vector3.zero(),
      _c = Vector3.zero(),
      _d = Vector3.zero(),
      _e = Vector3.zero(),
      _x = Vector3.zero();

  /// El centro del cuerpo (las caderas) en el mundo.
  Vector3 get center => _origin;
  Vector3 get up => _up;
  Vector3 get forward => _f;
  Vector3 get right => _right;

  /// Dirección (unitaria) del punto de la ruta donde va.
  Vector3 get direction => _dir;

  /// Rumbo en el plano del suelo (sin la inclinación).
  Vector3 get heading => _fwd;

  /// El pie [leg] (en el suelo o en el aire) y si está en el aire.
  Vector3 foot(int leg) => _feet[leg];
  bool swinging(int leg) => _swinging[leg];

  /// Llegó al final de la ruta (la siguiente la pone el controlador).
  bool get atEnd => distance >= route.length - 0.5;

  /// Cambia de ruta sin saltos: la nueva empieza donde está.
  void follow(ColossusRoute next) {
    route = next;
    distance = 0;
  }

  /// Lo pone de golpe al inicio de [next], mirando por la ruta (las
  /// fotos: `--foto-titan-cruza`).
  void place(ColossusRoute next) {
    follow(next);
    _dir.setFrom(next.at(0));
    _tangentAt(0, _fwd);
    _stale = true;
  }

  /// Avanza [dt] (en pasos fijos de [step]).
  void update(double dt) {
    if (_stale) {
      // Vuelve de avanzar barato: acomoda los pies donde está.
      _stale = false;
      _coastAcc = 0;
      _placeFeetAtStart();
      _pose(0);
    }
    _acc += math.min(dt, 0.25);
    while (_acc >= step) {
      _acc -= step;
      _step(step);
    }
  }

  /// Avance barato lejos de la vista (`colosales.md` §12.5): una vez por
  /// segundo corre por su ruta (distancia, rumbo y centro), sin pies,
  /// marcos ni rebote. El próximo [update] acomoda los pies.
  void coast(double dt) {
    _coastAcc += math.min(dt, 0.25);
    if (_coastAcc < 1) return;
    final h = _coastAcc;
    _coastAcc = 0;
    _time += h;
    _advance(h);
    _coastPose();
    _stale = true;
  }

  bool _stale = false;
  double _coastAcc = 0;

  /// El centro sin pies (avance barato): sobre el suelo, a la altura de
  /// la cadera.
  void _coastPose() {
    _up.setFrom(_dir);
    _f.setFrom(_fwd);
    _dir.crossInto(_fwd, _right);
    _right.normalize();
    _origin
      ..setFrom(_dir)
      ..scale(_floor(_dir) + scale * dims.hipHeight);
  }

  void _step(double dt) {
    _time += dt;
    _advance(dt);
    _stepFeet();
    _pose(dt);
  }

  /// Rapidez, recorrido y rumbo de un paso de [dt].
  void _advance(double dt) {
    // Arranca y frena en ~5 s; frena al final de la ruta.
    final left = route.length - distance;
    // Nadando, a la mitad (entra y sale del agua en ~4 s).
    final f = swimFloor;
    final wet = f != null && ground(_dir) < swimWater - 10 ? 1.0 : 0.0;
    _swim += (wet - _swim) * (1 - math.exp(-0.5 * dt));
    final cruise = speed * pace * (1 - (1 - swimPace) * _swim);
    var want = left > 1 ? math.min(cruise, math.max(0.0, left * 0.2)) : 0.0;
    if (_hold) want = math.min(want, math.max(0.0, (_stopAt - travel) * 0.2));
    currentSpeed += (want - currentSpeed) * (1 - math.exp(-0.6 * dt));
    if (currentSpeed < 1e-4 && want == 0) currentSpeed = 0;
    var ds = currentSpeed * dt;
    if (_hold) {
      // Llega justo al fin del paso y ahí queda (sin pie en el aire).
      final rest = _stopAt - travel;
      if (rest <= 0.05 || ds >= rest) {
        ds = math.max(0.0, rest);
        currentSpeed = 0;
      }
    }
    distance = math.min(route.length, distance + ds);
    travel += ds;
    _dir.setFrom(route.at(distance));
    // Rumbo: hacia la tangente de la ruta, sin pasar del giro máximo.
    _tangentAt(distance, _a);
    _projectTangent(_fwd, _dir);
    final cross = _fwd.cross(_a).dot(_dir);
    final ang = math.atan2(cross, _fwd.dot(_a).clamp(-1.0, 1.0));
    final turn = ang.clamp(-maxTurn * dt, maxTurn * dt);
    _rotateAbout(_fwd, _dir, turn);
    _yawRate += (turn / dt - _yawRate) * (1 - math.exp(-2 * dt));
  }

  /// La tangente (unitaria) de la ruta en [s], en el plano de [_dir].
  void _tangentAt(double s, Vector3 out) {
    final p = route.at(s);
    final ahead = route.at(math.min(route.length, s + 20));
    final back = route.at(math.max(0, s - 20));
    out
      ..setFrom(ahead)
      ..sub(back);
    out.sub(p * out.dot(p));
    if (out.length2 < 1e-12) {
      // Ruta de un punto: cualquier rumbo en el plano.
      out.setFrom(p.cross(Vector3(0, 1, 0)));
      if (out.length2 < 1e-12) out.setFrom(p.cross(Vector3(1, 0, 0)));
    }
    out.normalize();
  }

  static void _projectTangent(Vector3 v, Vector3 n) {
    v.sub(n * v.dot(n));
    v.normalize();
  }

  /// Rota [v] alrededor del eje unitario [axis] en [angle] (Rodrigues; [v]
  /// es perpendicular al eje).
  static void _rotateAbout(Vector3 v, Vector3 axis, double angle) {
    if (angle == 0) return;
    final c = math.cos(angle), s = math.sin(angle);
    final x = axis.y * v.z - axis.z * v.y,
        y = axis.z * v.x - axis.x * v.z,
        z = axis.x * v.y - axis.y * v.x;
    v.setValues(v.x * c + x * s, v.y * c + y * s, v.z * c + z * s);
  }

  /// Dónde va el pie [leg] (en el suelo) con el cuerpo a [s] de la ruta,
  /// corrido [ahead] u hacia adelante de la cadera.
  void _footHome(int leg, double s, double ahead, Vector3 out) {
    final p = route.at(s);
    _tangentAt(s, _b);
    // Con el rumbo de ahora si está cerca: el cuerpo gira despacio.
    if (s - distance < _stride) {
      _c.setFrom(_fwd);
      _projectTangent(_c, p);
      _b.setFrom(_c);
    }
    p.crossInto(_b, _d); // derecha = arriba × adelante
    _d.normalize();
    out
      ..setFrom(p * _floor(p))
      ..addScaled(_d, ColossusShape.side(leg) * (scale * dims.footX))
      ..addScaled(
        _b,
        ColossusShape.front(leg) * (scale * dims.hipZ) + ahead,
      );
    // Al suelo de verdad en ese lugar.
    _e
      ..setFrom(out)
      ..normalize();
    out.setFrom(_e * _floor(_e));
  }

  /// Fase (0–1) de la pata [leg] dentro de su ciclo: < [swing] en el aire.
  double _phase(int leg) {
    final p = travel / _stride - offsets[leg];
    return p - p.floorToDouble();
  }

  void _placeFeetAtStart() {
    for (var k = 0; k < 4; k++) {
      final u = _phase(k);
      // Apoyada desde u = swing: aterrizó 0,375 de paso adelante y el
      // cuerpo avanzó desde entonces. En el aire: sale de atrás del todo.
      final ahead = u < swing
          ? -0.375 * _stride
          : 0.375 * _stride - (u - swing) * _stride;
      _footHome(k, distance, ahead, _feet[k]);
      _base[k].setFrom(_feet[k]);
      _swinging[k] = false;
    }
  }

  void _stepFeet() {
    for (var k = 0; k < 4; k++) {
      final u = _phase(k);
      final inAir = u < swing;
      if (inAir && !_swinging[k]) {
        // Levanta: de donde está a 0,375 de paso adelante de la cadera,
        // donde estará el cuerpo al aterrizar.
        _lift[k].setFrom(_base[k]);
        final land = distance + (swing - u) * _stride;
        _footHome(k, math.min(route.length, land), 0.375 * _stride, _target[k]);
      } else if (!inAir && _swinging[k]) {
        // Aterriza: queda clavado ahí.
        _feet[k].setFrom(_target[k]);
        _base[k].setFrom(_target[k]);
        // Nadando no hay pisada (ni polvo ni temblor): rema.
        if (!swimming) {
          footfalls.add(_target[k].clone());
          _bobV -= 4.5 * scale;
        }
      }
      _swinging[k] = inAir;
      if (inAir) {
        final t = u / swing;
        // Lento al salir y al llegar (pesado).
        final e = t * t * (3 - 2 * t);
        _base[k]
          ..setFrom(_lift[k])
          ..scale(1 - e)
          ..addScaled(_target[k], e);
        _a
          ..setFrom(_base[k])
          ..normalize();
        _feet[k]
          ..setFrom(_base[k])
          ..addScaled(_a, lift * scale * math.sin(math.pi * t));
      }
    }
  }

  void _pose(double dt) {
    // Rebote al apoyar (resorte lento y pesado).
    _bobV += (-9 * _bob - 2.4 * _bobV) * dt;
    _bob += _bobV * dt;
    // Altura: el promedio de las cuatro pisadas (sin el arco del aire).
    var r = 0.0;
    for (final b in _base) {
      r += b.length;
    }
    r /= 4;
    // Inclinación por las pisadas: adelante–atrás y derecha–izquierda.
    _dir.crossInto(_fwd, _right); // derecha = arriba × adelante
    _right.normalize();
    _a
      ..setFrom(_base[0])
      ..add(_base[1])
      ..sub(_base[2])
      ..sub(_base[3]); // del − tras (×2)
    _b
      ..setFrom(_base[1])
      ..add(_base[3])
      ..sub(_base[0])
      ..sub(_base[2]); // der − izq (×2)
    final along = _a.dot(_fwd), across = _b.dot(_right);
    final pitch = along.abs() < 1 ? 0.0 : _a.dot(_dir) / along;
    final roll = across.abs() < 1 ? 0.0 : _b.dot(_dir) / across;
    final k = dt == 0 ? 1.0 : 1 - math.exp(-1.5 * dt);
    _pitch += (pitch.clamp(-0.4, 0.4) - _pitch) * k;
    _roll += (roll.clamp(-0.4, 0.4) - _roll) * k;
    _f
      ..setFrom(_fwd)
      ..addScaled(_dir, _pitch)
      ..normalize();
    _right
      ..addScaled(_dir, _roll)
      ..normalize();
    _f.crossInto(_right, _up); // arriba = adelante × derecha
    _up.normalize();
    _up.crossInto(_f, _right);
    _right.normalize();
    // Se mece hacia el lado que apoya (el contrario a la pata en el aire).
    final sway = math.sin(2 * math.pi * (travel / _stride)) * 1.5 * scale;
    _origin
      ..setFrom(_dir * r)
      ..addScaled(_up, (scale * dims.hipHeight) + _bob)
      ..addScaled(_right, sway);
    _writeFrames();
  }

  // ── Marcos ───────────────────────────────────────────────────────────

  /// El punto del cuerpo (x, y, z en el marco del cuerpo, y desde el
  /// suelo) en el mundo.
  void _local(double x, double y, double z, Vector3 out) {
    out
      ..setFrom(_origin)
      ..addScaled(_right, x)
      ..addScaled(_up, y - (scale * dims.hipHeight))
      ..addScaled(_f, z);
  }

  void _writeFrames() {
    final out = frames;
    _put(out, ColossusShape.body, _origin, _right, _up, _f);
    final phase = travel / _stride;
    // Cuello: cabecea con el paso y mira hacia donde gira; despacio mira
    // alrededor.
    final look = 0.12 * math.sin(_time * 0.07) + 0.08 * math.sin(_time * 0.023);
    final yaw = (_yawRate * 6).clamp(-0.25, 0.25) + look;
    final nod =
        0.05 * math.sin(2 * math.pi * 2 * phase) - _bob * 0.01 + 0.03 * look;
    // Sin patas (§7.1): el cuerpo ondula en S; el cuello y la cola van con
    // la onda donde nacen.
    final wt = travel / scale;
    final wake = dims.legless ? math.min(1.0, travel / (40 * scale)) : 0.0;
    final (nx, nyaw) = dims.waveAt(dims.neckBaseZ, wt);
    final (tx, tyaw) = dims.waveAt(dims.tailBaseZ, wt);
    final s = dims.neckBase * scale;
    _local(s.x + nx * scale * wake, s.y, s.z, _a);
    _dirInBody(
      yaw + nyaw * wake,
      dims.neckPitch + nod,
      _b,
    ); // ~20° arriba (el de siempre)
    _frameAlong(ColossusShape.neckJ, _a, _b);
    _c
      ..setFrom(_a)
      ..addScaled(_b, (scale * dims.neck));
    _dirInBody(yaw * 1.4, 0.05 - nod * 1.5, _b);
    _frameAlong(ColossusShape.headJ, _c, _b);
    // Cola: atrás y abajo; sigue el giro con retraso y se mece.
    final t = dims.tailBase * scale;
    _local(t.x + tx * scale * wake, t.y, t.z, _a);
    final tailYaw =
        math.pi -
        tyaw * wake +
        (_yawRate * 10).clamp(-0.3, 0.3) +
        0.08 * math.sin(2 * math.pi * phase);
    _dirInBody(tailYaw, -0.35, _b);
    _frameAlong(ColossusShape.tailJ, _a, _b);
    if (dims.legless) {
      _writeSpine(wt, wake);
      return;
    }
    // Patas: IK de dos huesos; la rodilla hacia afuera y arriba.
    for (var k = 0; k < 4; k++) {
      final sd = ColossusShape.side(k);
      _local(
        sd * (scale * dims.hipX),
        (scale * dims.hipHeight),
        ColossusShape.front(k) * (scale * dims.hipZ),
        _a,
      );
      _c
        ..setFrom(_right)
        ..scale(sd * dims.kneeOut)
        ..addScaled(_up, 0.5);
      // Patas de columna (§7.1): la rodilla dobla hacia adelante.
      if (dims.kneeOut < 1) {
        _c.addScaled(_f, (1 - dims.kneeOut) * ColossusShape.front(k));
      }
      solveTwoBone(
        _a,
        _feet[k],
        (scale * dims.upper),
        (scale * dims.lower),
        _c,
        _knees[k],
      );
      _b
        ..setFrom(_knees[k])
        ..sub(_a);
      _boneFrame(ColossusShape.thigh(k), _a, _b);
      _b
        ..setFrom(_feet[k])
        ..sub(_knees[k]);
      _boneFrame(ColossusShape.thigh(k) + 1, _knees[k], _b);
    }
  }

  /// Las 8 vértebras de los sin patas (en las articulaciones de las
  /// patas): cada una corrida de costado y girada por la onda.
  void _writeSpine(double wt, double wake) {
    for (var i = 0; i < 8; i++) {
      final z = dims.spineZ(i);
      final (x, yaw) = dims.waveAt(z, wt);
      _local(x * scale * wake, scale * dims.hipHeight, z * scale, _a);
      final c = math.cos(yaw * wake), sn = math.sin(yaw * wake);
      _d
        ..setFrom(_f)
        ..scale(c)
        ..addScaled(_right, sn);
      _up.crossInto(_d, _x); // derecha = arriba × adelante
      _put(frames, 4 + i, _a, _x, _up, _d);
    }
  }

  /// Dirección en el marco del cuerpo: [yaw] desde adelante hacia la
  /// derecha y [pitch] hacia arriba.
  void _dirInBody(double yaw, double pitch, Vector3 out) {
    final cp = math.cos(pitch);
    out
      ..setFrom(_f)
      ..scale(cp * math.cos(yaw))
      ..addScaled(_right, cp * math.sin(yaw))
      ..addScaled(_up, math.sin(pitch))
      ..normalize();
  }

  /// Marco con Z a lo largo de [along] e Y hacia arriba del cuerpo.
  void _frameAlong(int j, Vector3 at, Vector3 along) {
    _d.setFrom(along);
    _d.normalize();
    _e
      ..setFrom(_up)
      ..addScaled(_d, -_up.dot(_d));
    if (_e.length2 < 1e-9) _e.setFrom(_f);
    _e.normalize();
    _e.crossInto(_d, _x); // X = Y × Z
    _put(frames, j, at, _x, _e, _d);
  }

  /// Marco de un hueso: Y a lo largo del hueso, Z hacia adelante.
  void _boneFrame(int j, Vector3 at, Vector3 along) {
    _d.setFrom(along);
    _d.normalize();
    _e
      ..setFrom(_f)
      ..addScaled(_d, -_f.dot(_d));
    if (_e.length2 < 1e-9) _e.setFrom(_up);
    _e.normalize();
    _d.crossInto(_e, _x); // X = Y × Z
    _put(frames, j, at, _x, _d, _e);
  }

  void _put(
    Float64List out,
    int j,
    Vector3 p,
    Vector3 x,
    Vector3 y,
    Vector3 z,
  ) {
    _putAxes(out, j, p, x * scale, y * scale, z * scale);
  }

  static void _putAxes(
    Float64List out,
    int j,
    Vector3 p,
    Vector3 x,
    Vector3 y,
    Vector3 z,
  ) {
    final o = j * 12;
    out[o] = p.x;
    out[o + 1] = p.y;
    out[o + 2] = p.z;
    out[o + 3] = x.x;
    out[o + 4] = x.y;
    out[o + 5] = x.z;
    out[o + 6] = y.x;
    out[o + 7] = y.y;
    out[o + 8] = y.z;
    out[o + 9] = z.x;
    out[o + 10] = z.y;
    out[o + 11] = z.z;
  }

  /// Los marcos de reposo (de pie, en suelo plano, cuerpo en el origen
  /// con el suelo en y = 0): la malla se arma en este marco.
  static Float64List restFrames([ColossusDims dims = ColossusDims.classic]) =>
      _rests[dims] ??= _restFrames(dims);

  static final Map<ColossusDims, Float64List> _rests = {};

  static Float64List _restFrames(ColossusDims dims) {
    // Una ruta recta y larga sobre una esfera enorme: casi un plano.
    // (1e5: los Vector3 son de 32 bits; la curva cae < 0,1 u en el cuerpo.)
    const big = 1e5;
    final route = ColossusRoute([
      Vector3(0, 1, 0),
      (Vector3(0, 1, 1e-3)..normalize()),
    ], big);
    final w = ColossusWalker(route, (_) => big, dims: dims);
    // Todas las patas apoyadas bajo la cadera, para el reposo.
    for (var k = 0; k < 4; k++) {
      w._footHome(k, 0, 0, w._feet[k]);
      w._base[k].setFrom(w._feet[k]);
    }
    w._time = 0;
    w.travel = 0;
    w._bob = 0;
    w._pose(0);
    // Al marco del cuerpo: origen en el suelo bajo las caderas.
    final out = Float64List(ColossusShape.jointCount * 12);
    final o = Vector3(0, big, 0);
    for (var j = 0; j < ColossusShape.jointCount; j++) {
      for (var a = 0; a < 4; a++) {
        final i = j * 12 + a * 3;
        final v = Vector3(w.frames[i], w.frames[i + 1], w.frames[i + 2]);
        if (a == 0) v.sub(o);
        // El mundo de reposo tiene arriba = +y, adelante = +z y derecha
        // = arriba × adelante = +x: ya es el marco del cuerpo.
        out[i] = v.x;
        out[i + 1] = v.y;
        out[i + 2] = v.z;
      }
    }
    return out;
  }
}

/// Un titán de mar o de cielo (`colosales.md` §12.3): mismo esqueleto y
/// mismas rutas que [ColossusWalker], pero sin pisar. El de mar flota con
/// el agua justo bajo la plaza ([waterY], en el marco del cuerpo ya
/// escalado) y rema; el de cielo vuela a 700 u sobre el mar o 450 u sobre
/// el suelo y bate las aletas. [ground] es el suelo (el del cielo lo usa
/// para no bajar de más); [seaRadius], el radio del nivel del mar.
class ColossusFloater extends ColossusWalker {
  ColossusFloater(
    super.route,
    super.ground, {
    required this.flies,
    required this.seaRadius,
    this.waterY = 0,
    super.speed,
    super.start,
    super.scale,
    super.dims,
    this.flyHeight = skyHeight,
  });

  /// Alto de vuelo sobre el mar ([skyHeight] en modo clásico; los del
  /// planeta, más bajo, bajo las nubes: `fauna_por_planeta.md` §7.1).
  final double flyHeight;

  final bool flies;
  final double seaRadius, waterY;

  /// Tope de la capa de nubes sobre el mar (`CloudField.top`, u).
  static const cloudTop = 170.0;

  /// Alto de vuelo (el suelo del cuerpo) sobre el mar y mínimo sobre el
  /// suelo (u, §12.3): bien arriba, ~300 u sobre las nubes (prueba
  /// 2026-12-08: a 190 u se veía bajo y a través de las nubes, como un
  /// fantasma).
  static const skyHeight = cloudTop + 280, skyClear = 120.0;

  /// Radio del origen del cuerpo (y = 0) ahora, suavizado.
  double _alt = -1;

  /// Inclinación al girar (rad), suavizada.
  double _bank = 0;

  /// Radio que quiere el origen del cuerpo en [d].
  double _targetAlt(Vector3 d) => flies
      // Con margen para el vaivén (sube y baja ~6 u).
      ? math.max(seaRadius + flyHeight, ground(d) + skyClear + 12 * scale)
      : seaRadius - waterY;

  @override
  void _placeFeetAtStart() {}

  @override
  void _stepFeet() {}

  @override
  void _coastPose() {
    final t = _targetAlt(_dir);
    _alt = _alt < 0 ? t : _alt + (t - _alt) * 0.15;
    _up.setFrom(_dir);
    _f.setFrom(_fwd);
    _dir.crossInto(_fwd, _right);
    _right.normalize();
    _origin
      ..setFrom(_dir)
      ..scale(_alt + scale * dims.hipHeight);
  }

  @override
  void _pose(double dt) {
    // Mira ~300 u adelante: sube antes de llegar a la loma.
    final target = math.max(
      _targetAlt(_dir),
      _targetAlt(route.at(distance + 300)),
    );
    _alt = _alt < 0 || dt == 0
        ? (_alt < 0 ? target : _alt)
        : _alt + (target - _alt) * (1 - math.exp(-0.15 * dt));
    _dir.crossInto(_fwd, _right); // derecha = arriba × adelante
    _right.normalize();
    // Vaivén: el de mar cabecea con las olas; el de cielo se inclina al
    // girar y sube y baja despacio.
    final pitch = flies
        ? 0.03 * math.sin(_time * 0.21)
        : 0.015 * math.sin(_time * 0.5);
    // Se inclina poco al girar (≤ 3,4°) y despacio: con 0,25 rad el lomo
    // se volcaba de golpe y el horizonte parecía saltar.
    final roll = flies
        ? (_bank += ((_yawRate * 1.5).clamp(-0.06, 0.06) - _bank) *
              (dt == 0 ? 0 : 1 - math.exp(-0.3 * dt)))
        : 0.012 * math.sin(_time * 0.37);
    final bob = flies
        ? 6 * math.sin(_time * 0.25) * scale
        : 0.8 * math.sin(_time * 0.6) * scale;
    _f
      ..setFrom(_fwd)
      ..addScaled(_dir, pitch)
      ..normalize();
    _right
      ..addScaled(_dir, roll)
      ..normalize();
    _f.crossInto(_right, _up);
    _up.normalize();
    _up.crossInto(_f, _right);
    _right.normalize();
    _origin
      ..setFrom(_dir)
      ..scale(_alt + bob)
      ..addScaled(_up, scale * dims.hipHeight);
    // Aletas: reman (mar, 10 s) o baten (cielo, 14 s); las de adelante
    // y las de atrás, en contra.
    final cycle = flies ? 14.0 : 10.0;
    final reach = (dims.upper + dims.lower) * scale * dims.finReach;
    for (var k = 0; k < 4; k++) {
      final sd = ColossusShape.side(k), fr = ColossusShape.front(k);
      final p = 2 * math.pi * _time / cycle + (fr > 0 ? 0 : math.pi * 0.6);
      _local(
        sd * (scale * dims.hipX),
        scale * dims.hipHeight,
        fr * (scale * dims.hipZ),
        _a,
      );
      // Dirección de la aleta en el cuerpo: (afuera, arriba, adelante).
      // Las del cielo baten alto: arriba asoman sobre el lomo (se ven
      // desde la plaza, §12.2).
      final (ox, oy, oz) = flies
          ? (
              0.95,
              dims.finFlap * math.sin(p) + 0.05,
              -dims.finSweep + 0.05 * math.cos(p),
            )
          : (0.75, -0.45 + 0.2 * math.sin(p), 0.35 * math.cos(p) * fr);
      _b
        ..setFrom(_right)
        ..scale(sd * ox)
        ..addScaled(_up, oy)
        ..addScaled(_f, oz)
        ..normalize();
      _feet[k]
        ..setFrom(_a)
        ..addScaled(_b, reach);
      _base[k].setFrom(_feet[k]);
    }
    _writeFrames();
  }
}
