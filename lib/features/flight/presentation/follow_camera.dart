import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../core/math/smooth_follow.dart';
import '../domain/camera_clearance.dart';
import '../domain/camera_view.dart';

import '../domain/flight_state.dart';
import '../domain/flight_world.dart';

/// Cámara en tercera persona que sigue al viajero con suavidad.
///
/// No usa `FollowCameraController` del motor porque ese asume que "arriba"
/// es siempre +Y; aquí arriba depende de dónde estás en el planeta.
class FollowCamera {
  FollowCamera({required this.world, required double far}) {
    _projection = PerspectiveProjection(far: far, fovRadiansY: _baseFov);
    component = CameraComponent(projection: _projection);
    node = Node(name: 'follow-camera')..addComponent(component);
  }

  /// Se reemplaza al cambiar de planeta.
  FlightWorld world;

  /// Cuerpos grandes que la cámara no atraviesa (el caparazón de un
  /// titán, `colosales.md` §9.1), además del suelo y los obstáculos.
  bool Function(vm.Vector3 p)? solidAt;

  /// El viajero bajo tierra (en un túnel o una cueva, `cuevas_v2.md` §7):
  /// la cámara no se sube al suelo de afuera (lo veía a través del techo);
  /// la frena lo sólido de [solidAt] (la densidad de la cueva).
  bool Function()? buried;

  /// Brazo libre bajo el que, bajo tierra, la vista pasa por encima del
  /// hombro (techo bajo, sin lugar detrás).
  static const crampedArm = 0.5;

  /// Bajo tierra, el brazo se mira cada esto (u) como mucho.
  static const buriedStep = 0.15;
  late final Node node;
  late final CameraComponent component;
  late final PerspectiveProjection _projection;

  static const _baseFov = 50 * math.pi / 180;
  static const _maxExtraFov = 16 * math.pi / 180;

  vm.Vector3? _eye;

  /// Cuánto del brazo de la cámara se usa (0–1) por lo que tapa (§3.1).
  double _clearK = 1;

  /// Lo que se muestra (con la cámara libre mezclada, si hay).
  vm.Vector3? _shownEye;

  /// Cámara libre del modo construcción (`construccion.md` §5): con
  /// [overrideAmount] > 0 la cámara se mezcla hacia [overrideEye] mirando
  /// hacia [overrideView] (el seguimiento sigue corriendo debajo, así al
  /// volver no salta).
  vm.Vector3? overrideEye, overrideView;
  double overrideAmount = 0;

  /// Dónde está la cámara ahora (para decidir el detalle del terreno).
  vm.Vector3 get eye => _shownEye ?? _eye ?? vm.Vector3.zero();

  /// 0 en el suelo, 1 en el aire (suavizado): acerca la cámara al caminar.
  double _air = 0;

  /// Inclinación del vuelo que sigue la cámara (suavizada).
  double _pitch = 0;

  /// Tiempo acumulado, para la vibración del viento.
  double _clock = 0;

  // Mirar con el mouse (`camera.md` §6): la cámara tiene su PROPIO rumbo
  // ([_heading], en el plano del suelo) que solo mueve el mouse. A/D giran
  // al viajero, no a la cámara; si no tocas el mouse, el rumbo vuelve de a
  // poco detrás del viajero.
  vm.Vector3? _heading;
  double _lookPitch = 0;
  double _idle = 99;
  double _zoom = 1;

  /// 3.ª persona de frente (F3, `primera_persona.md` §3.2): la cámara
  /// va delante del viajero, en el mismo rumbo, mirándole la cara. En
  /// 1.ª persona no cuenta (queda puesta para que el paso de frente a 1.ª
  /// vaya de la cara a los ojos, sin dar la vuelta).
  bool facing = false;
  bool _wasFacing = false;

  /// La vista de ahora (1.ª, 3.ª detrás o 3.ª de frente).
  CameraView get cameraView =>
      CameraView.of(firstPerson: firstPerson, facing: facing);

  /// F3: pasa a la vista siguiente (1.ª → detrás → de frente → 1.ª).
  void cycleView() {
    final next = cameraView.next;
    firstPerson = next.firstPerson;
    if (!next.firstPerson) facing = next.facing;
  }

  /// Radianes por píxel (se ajusta en el menú, Esc).
  static double sensitivity = defaultSensitivity;
  static const defaultSensitivity = 0.0022;

  /// Campo de visión vertical en primera persona, en grados (slider del
  /// panel, pedido del dueño). En tercera persona sigue en 50°.
  static double firstPersonFov = defaultFirstPersonFov;

  /// Zoom de apuntar (0–1): la tensión del arco (`combate.md` §17.3).
  double aimZoom = 0;

  /// Aumento del catalejo (`mapa_y_marcas.md` §6.2): 1 sin catalejo; el
  /// campo de visión se divide por él.
  double scope = 1;

  /// Cuánto cierra el campo de visión [aimZoom] a tope (`combate.md`
  /// §18.11).
  static const aimFovClose = 0.2;

  /// La vista con peso del golpe (`combate.md` §18.11): inclinación (rad,
  /// + baja la derecha), cabeceo (rad, + abajo) y avance (u). Las pide el
  /// combate cada cuadro; la cámara las sigue suave.
  double leanRoll = 0, leanPitch = 0, leanPush = 0;

  /// El tirón del pez (`pesca_y_cocina.md` §4.2.10): giro (rad, + derecha)
  /// e inclinación (rad, + baja la derecha) hacia el lado al que jalas.
  /// La cámara los sigue en ~0,3 s y vuelve sola al centro cuando bajan.
  double pullYaw = 0, pullRoll = 0;
  double _pullYaw = 0, _pullRoll = 0;

  /// Apuntar en 3.ª persona (`combate.md` §17.9), 0–1: tensando el arco o
  /// cargando un hechizo, la cámara se pone sobre el hombro derecho (se
  /// acerca y se corre a la derecha) y la mira queda al centro.
  double shoulderAim = 0;
  double _shoulder = 0;

  /// Tensando el arco (0–1; a pie, montado o en el aire): la vista de 3.ª
  /// persona sube a la de los ojos, así la mira no toca el suelo a ~2 u
  /// por el encuadre (`combate.md` §5.0).
  double aimLift = 0;
  double _aimLift = 0;

  /// Pescando con la línea afuera en 3.ª persona (`pesca_y_cocina.md`
  /// §4.2.12), 0–1: el mismo hombro, más suave; manda el mayor de los
  /// dos (el combate pone [shoulderAim] cada cuadro).
  double fishingShoulder = 0;

  /// Cuánto se acerca y cuánto se corre a la derecha sobre el hombro
  /// (fracción de la distancia, u a la escala del viajero).
  static const shoulderCloser = 0.45, shoulderSide = 0.4;

  /// Nadando en la superficie, los ojos en 1.ª persona quedan al menos
  /// así de arriba del agua (u; `pesca_y_cocina.md` §5.4.1). En 3.ª, 0,6.
  static const swimEyeClear = 0.24;
  double _roll = 0, _leanP = 0, _push = 0;
  static const defaultFirstPersonFov = 50.0;
  static const _returnAfter = 1.2; // s sin tocar el mouse

  /// Opción (Esc): mouse arriba mira abajo, como en los simuladores.
  static bool invertY = false;

  /// Opción (Esc): el ave va hacia donde mira la cámara. Entonces el
  /// rumbo de la cámara no vuelve solo detrás del ave (si no, nunca
  /// llegaría a girar).
  static bool steerByCamera = false;

  /// Cuánto mira la cámara hacia abajo (+) o arriba (−), en radianes.
  double get lookPitch => _lookPitch;

  /// Giro horizontal pendiente (lo aplica [update], que conoce el "arriba").
  double _pendingYaw = 0;

  /// El mouse se movió [dx], [dy] píxeles (y hacia abajo).
  void look(double dx, double dy) {
    if (dx == 0 && dy == 0) return;
    _idle = 0;
    // Mouse a la derecha: la vista gira a la derecha (probado en el juego;
    // con `-=` quedaba al revés).
    _pendingYaw += dx * sensitivity;
    // Mouse hacia abajo: la cámara sube y mira hacia abajo. Hacia arriba
    // se puede mirar casi al cielo (−1,45 rad).
    final y = invertY ? -dy : dy;
    _lookPitch = (_lookPitch + y * sensitivity).clamp(-1.45, 1.1);
  }

  /// La vista gira [angle] con lo que te lleva (una balsa), con el signo de
  /// `atan2(a×b·arriba, a·b)`.
  void carry(double angle) => _pendingYaw += angle;

  /// Rueda: [steps] > 0 aleja, < 0 acerca (de 1,2 a 8 u). Pasado el
  /// acercamiento mínimo entra a primera persona; hacia atrás sale
  /// (`mount.md` §2).
  void zoom(double steps) {
    if (steps < 0 && _zoom <= _minZoom + 1e-3) {
      firstPerson = true;
      return;
    }
    if (steps > 0 && firstPerson) {
      firstPerson = false;
      return;
    }
    _zoom = (_zoom * math.pow(1.12, steps)).clamp(_minZoom, _maxZoomNow).toDouble();
  }

  static const _minZoom = 0.85;

  /// Tope del alejamiento: montado, [maxZoom]; a pie, [footMaxZoom]
  /// (§3.1: ×5,5 dejaba al viajero diminuto, a ~13 u).
  static const maxZoom = 5.5, footMaxZoom = 2.0;
  double _maxZoomNow = maxZoom;

  /// El radio de la cámara contra rocas y troncos (× el tamaño).
  static const cameraRadius = 0.06;

  /// Distancia mínima de los ojos a una roca, tronco o pieza: más que la
  /// esquina del plano cercano pegado ([nearTight] a 100° y 21:9: ~0,115).
  static const nearClearance = 0.14;

  /// Plano cercano de siempre (el del motor) y el de pegado a algo sólido
  /// (a menos de [nearTightReach]); solo ahí se pierde algo de precisión
  /// de profundidad.
  static const nearWide = 0.1, nearTight = 0.035, nearTightReach = 0.45;

  /// Las manos de 1.ª persona están encogidas hacia los ojos para no
  /// entrar en el mundo (`combate.md` §18.27): el plano cercano se acerca
  /// para no cortarlas.
  bool tightNear = false;

  /// Si se pidió primera persona (la transición dura [_fpTime]). El juego
  /// empieza en 1.ª persona (`primera_persona.md` §3).
  bool firstPerson = true;
  double _fp = 1;

  /// Sacudida al golpear (rad): giro y cabeceo que se apagan en ~0,15 s.
  double _kickYaw = 0, _kickPitch = 0;

  /// Suma una sacudida (`primera_persona.md` §3): en 3.ª persona, la mitad.
  void kick(double yaw, double pitch) {
    final k = firstPerson ? 1.0 : 0.5;
    _kickYaw += yaw * k;
    _kickPitch += pitch * k;
  }
  static const _fpTime = 0.25;

  /// 0 en tercera persona, 1 en primera (con la transición).
  double get firstPersonAmount => _fp * _fp * (3 - 2 * _fp);

  /// Hacia dónde mira la cámara en el plano del suelo (para caminar en
  /// relación a ella).
  vm.Vector3 get heading => _heading ?? vm.Vector3.zero();

  /// Coloca la cámara de golpe detrás del jugador (al aparecer).
  void snap(FlightState s) {
    _eye = null;
    _heading = null;
    _lookPitch = 0;
    _air = s.isGrounded ? 0 : 1;
    update(s, 1 / 60);
  }

  /// [size]: cuánto más grande es lo que se sigue (el ave montada: la
  /// cámara se aleja para que quepa). [head]: dónde van los ojos en
  /// primera persona. [freeLook]: a pie en primera persona la vista no
  /// vuelve sola atrás (W camina hacia donde miras).
  void update(
    FlightState s,
    double dt, {
    double size = 1,
    vm.Vector3? head,
    bool freeLook = false,
    bool onFoot = false,
  }) {
    _maxZoomNow = onFoot ? footMaxZoom : maxZoom;
    if (_zoom > _maxZoomNow) _zoom = _maxZoomNow;
    _fp = (_fp + (firstPerson ? dt : -dt) / _fpTime).clamp(0.0, 1.0);
    _air += ((s.isGrounded ? 0.0 : 1.0) - _air) * (1 - math.exp(-3 * dt));
    _clock += dt;
    // 0 a rapidez de crucero, 1 a la máxima (solo en el aire).
    final speed01 = ((s.speed.abs() - 4.5) / 17.5).clamp(0.0, 1.0) * _air;
    // Pegada al viajero, como en la referencia del dueño (más inmersivo);
    // a toda velocidad, todavía más cerca: el campo de visión se abre y
    // así el viajero no se ve lejos.
    final distance = (_lerp(1.3, 1.5, _air) - 0.35 * speed01) * size;
    final height = (_lerp(0.5, 0.45, _air) - 0.1 * speed01) * size;

    final up = s.up;
    // Montado (§8): la altura del ancla y de los ojos siguen suave; el
    // rebote de los pasos y las facetas del terreno no pasan.
    final anchor = _smoothRadial(_anchorFollow, s.position, s, dt, size,
        mounted: !onFoot);
    if (head != null) {
      head = _smoothRadial(_headFollow, head, s, dt, size, mounted: !onFoot);
    }

    // Rumbo de la cámara: en el plano del suelo de aquí (el planeta es
    // redondo: se vuelve a aplanar cada cuadro).
    final fwd = (s.forward - up * s.forward.dot(up));
    final flatFwd = fwd.length2 > 1e-8 ? fwd.normalized() : _anyTangent(up);
    var heading = _heading ?? flatFwd;
    heading = heading - up * heading.dot(up);
    heading = heading.length2 > 1e-8 ? heading.normalized() : flatFwd;
    if (_pendingYaw != 0) {
      heading = _rotate(heading, up, _pendingYaw).normalized();
      _pendingYaw = 0;
    }

    // Sin tocar el mouse un rato, vuelve sola y suave detrás del viajero
    // (más lento en el suelo; un poco más rápido volando rápido, para no
    // perder de vista hacia dónde vas).
    _idle += dt;
    // Manejando con la cámara, la cámara es el timón: no vuelve sola
    // detrás ni se endereza (pedido del dueño, 2026-12-05). Si no, al
    // soltar el mouse el ave cambiaba de rumbo por su cuenta.
    final steering = steerByCamera && !freeLook;
    if (_idle > _returnAfter && !(freeLook && firstPerson) && !steering) {
      final rate = 0.6 + 0.8 * _air + 1.2 * speed01;
      final k = 1 - math.exp(-rate * dt);
      final angle = math.atan2(heading.cross(flatFwd).dot(up),
          heading.dot(flatFwd));
      heading = _rotate(heading, up, angle * k).normalized();
      _lookPitch -= _lookPitch * k;
    }
    _heading = heading;
    // Qué tan desalineada está la cámara del viajero (0 detrás, 1 de lado
    // o más): la inclinación del vuelo solo se sigue estando detrás.
    final behind = heading.dot(flatFwd).clamp(0.0, 1.0);

    // Como en la referencia del dueño: en el aire la cámara va detrás de
    // la DIRECCIÓN DEL VUELO. En picada queda arriba y detrás, mirando
    // hacia donde caes; al subir, abajo y detrás.
    // Cayendo sin ave (salto, caída libre) la cámara casi no se inclina:
    // apuntar al suelo mareaba. En picada baja un poco, para ver a dónde.
    // Manejando con la cámara tampoco sigue la inclinación del vuelo: la
    // cámara manda y el ave la sigue (si no, mirar abajo hacía picar,
    // la cámara bajaba con el ave y picaba más).
    // De frente tampoco: la cara del viajero queda a la altura de siempre.
    final follow =
        steering || facing ? 0.0 : (s.isFalling ? 0.35 : 0.9);
    final wantedPitch =
        s.pitchAngle.clamp(-1.3, 1.0) * follow * _air * behind;
    _pitch += (wantedPitch - _pitch) * (1 - math.exp(-5 * dt));
    final along = heading * math.cos(_pitch) + up * math.sin(_pitch);
    // De frente (F3): el mismo lugar, pero delante del viajero.
    var back = (facing ? along : -along) * (distance * _zoom) +
        up * (height * _zoom);
    if (_lookPitch != 0) {
      final side = back.cross(up);
      if (side.length2 > 1e-8) {
        // No pasar por encima de la cabeza (75°); por debajo sí puede ir
        // hasta casi el suelo del viajero: el suelo la frena abajo.
        final elevation = math.asin(
          (back.normalized().dot(up)).clamp(-1.0, 1.0),
        );
        final pitch = _lookPitch.clamp(
          -85 * math.pi / 180 - elevation,
          75 * math.pi / 180 - elevation,
        );
        back = _rotate(back, side.normalized(), pitch);
      }
    }
    var desired = anchor + back;
    // Sobre el hombro al apuntar (§17.9): solo en 3.ª persona.
    final isBuried = buried?.call() ?? false;
    final cramped = isBuried && _clearK < crampedArm ? 1.0 : 0.0;
    final aim = facing
        ? 0.0
        : math.max(math.max(shoulderAim, fishingShoulder), cramped)
            .clamp(0.0, 1.0);
    _shoulder += (aim * (1 - firstPersonAmount) - _shoulder) *
        (1 - math.exp(-10 * dt));
    final shoulderShift = vm.Vector3.zero();
    if (_shoulder > 1e-4) {
      final right = up.cross(along);
      if (right.length2 > 1e-8) {
        right.normalize();
        // Más cerca (hacia el viajero) y a la derecha; lo mismo se corre
        // el punto al que mira, así la mira sigue al centro.
        desired = anchor + back * (1 - shoulderCloser * _shoulder);
        shoulderShift.setFrom(right * (shoulderSide * size * _shoulder));
        desired += shoulderShift;
      }
    }
    // El viento sacude un poco la cámara a toda velocidad.
    if (speed01 > 0) {
      final side = s.forward.cross(up);
      final shake = 0.012 * speed01 * speed01;
      desired += side * (math.sin(_clock * 23) * shake) +
          up * (math.sin(_clock * 31 + 1.7) * shake);
    }
    // Firme: casi no se queda atrás aunque vayas rapidísimo.
    final t = 1 - math.exp(-(8 + s.speed.abs() * 1.4) * dt);
    // De detrás a de frente (o al revés) corta al otro lado: girar
    // alrededor pasaría por el cuerpo del viajero (§3.2).
    if (facing != _wasFacing) {
      _wasFacing = facing;
      _eye = null;
    }
    final eye = _eye == null ? desired : _eye! + (desired - _eye!) * t;

    // Mirando hacia otro lado, el viajero queda al centro.
    final looking =
        math.min(1.0, ((1 - behind) + _lookPitch.abs()) * 2);
    final target = anchor +
        up * (0.25 * size) +
        along * (facing ? 0.0 : 0.4 * size * (1 - looking)) +
        shoulderShift;
    // Hacia dónde mira: desde donde QUERÍA estar la cámara. Si el suelo la
    // empuja hacia arriba, igual sigue mirando hacia arriba (antes, en el
    // suelo, al subir la vista la cámara chocaba y volvía a mirar abajo).
    var view = (target - desired).normalized();

    // Que la cámara no se meta bajo tierra al pasar cerca de colinas.
    final dir = eye.normalized();
    // Buceando, la cámara puede bajar al agua (solo no atraviesa el fondo).
    double minAt(vm.Vector3 d) =>
        (s.isDiving ? world.floorRadius(d) : world.surfaceRadius(d)) + 0.25;
    final minR = minAt(dir);
    if (!isBuried && eye.length < minR) {
      // Primero se acerca al viajero por la línea de vista (como chocar
      // con la loma): al pie de un barranco, subirla en vertical la
      // dejaba en la cima, lejos y alta, sin ver al viajero ni la caña
      // (fotos de la tensión, `pesca_y_cocina.md` §4.2.12). Solo si ni
      // cerca hay lugar, se sube como antes.
      final closer = CameraClearance.pullIn(anchor + up * (0.25 * size),
          eye, (c) => c.length >= minAt(c.normalized()));
      eye.setFrom(closer ?? dir * minR);
    }
    // Lo que sigue al viajero es el ojo sin recortar: si se guardaba el
    // recortado, al cuadro siguiente volvía a alejarse, chocaba y se
    // recortaba otra vez (en un hoyo la cámara temblaba sin parar).
    _eye = eye.clone();
    // Ni dentro de rocas, troncos o lomas (§3.1): se acerca al viajero
    // hasta lo primero que tapa (al instante; vuelve a alejarse suave).
    if (firstPersonAmount < 0.999) {
      final pivot = anchor + up * (0.25 * size);
      final r = cameraRadius * size;
      final free = CameraClearance.reachFine(pivot, eye, (p) {
        final d = p.normalized();
        return (!isBuried && p.length < world.surfaceRadius(d) + 0.05) ||
            world.obstaclePush(p, r) != null ||
            (solidAt?.call(p) ?? false);
      }, maxStep: isBuried ? buriedStep : null);
      _clearK = CameraClearance.follow(_clearK, free, dt);
      if (_clearK < 1) eye.setFrom(pivot + (eye - pivot) * _clearK);
    } else {
      _clearK = 1;
    }

    // Tensando el arco: la vista sube a la de los ojos
    // (horizontal con el mouse quieto). La de 3.ª mira 6–12° abajo para
    // encuadrar al viajero, y así la mira tocaba el suelo a ~2 u y la
    // flecha iba ahí (`combate.md` §5.0, dueño v0.5.2).
    _aimLift += ((facing ? 0.0 : aimLift.clamp(0.0, 1.0)) - _aimLift) *
        (1 - math.exp(-10 * dt));
    if (_aimLift > 1e-4) {
      final side = up.cross(along);
      if (side.length2 > 1e-8) {
        final aimLook =
            _rotate(along, side.normalized(), _lookPitch.clamp(-1.45, 1.45));
        final k = _aimLift;
        view = (view * (1 - k) + aimLook * k).normalized();
      }
    }
    // Primera persona: los ojos del viajero, mirando con el mouse.
    final fp = firstPersonAmount;
    if (fp > 0 && head != null) {
      final side = up.cross(along);
      final look = side.length2 > 1e-8
          ? _rotate(along, side.normalized(), _lookPitch.clamp(-1.45, 1.45))
          : along;
      eye.setFrom(eye + (head - eye) * fp);
      view = (view * (1 - fp) + look * fp).normalized();
    }
    // Nadando en la superficie (`pesca_y_cocina.md` §5.4.1): la cámara
    // nunca roza el agua. Con el crol la cabeza baja y los ojos quedaban
    // en la línea del agua (media vista adentro, y con olas entraba y
    // salía); en 3.ª, al mirar arriba, bajaba hasta el agua.
    if (s.afloat && !s.isDiving) {
      final d = eye.normalized();
      final min = world.surfaceRadius(d) + _lerp(0.6, swimEyeClear, fp);
      if (eye.length < min) eye.setFrom(d * min);
    }
    // Pegado a una piedra, el plano cercano no la corta (`scenery_v2.md`
    // §20.6): los ojos quedan a [nearClearance] de toda forma sólida, en
    // 1.ª y 3.ª persona, a pie y montado; y si hay una cerca, el plano
    // cercano se acerca (con la vista de 1.ª persona a 100° y pantalla
    // ancha sus esquinas llegan a ~0,26 u con 0,1 de distancia).
    final clear = world.obstaclePush(eye, nearClearance);
    if (clear != null) eye.add(clear);
    // También junto a lo picado y a las cuevas ([solidAt]: a menos de
    // 0,35 u de la roca): las paredes de lo picado empujan solo con los
    // pies a más de 0,3 u bajo el suelo, así que en un hoyo bajo, en 1.ª
    // persona, los ojos llegaban a la pared y el plano cercano ancho la
    // cortaba (se veía dentro del terreno, `picar.md` §6).
    _projection.near = tightNear ||
            world.obstaclePush(eye, nearTightReach) != null ||
            (solidAt?.call(eye) ?? false)
        ? nearTight
        : nearWide;
    var shown = eye;
    final free = overrideAmount.clamp(0.0, 1.0);
    final oEye = overrideEye, oView = overrideView;
    if (free > 0 && oEye != null && oView != null) {
      final k = free * free * (3 - 2 * free);
      shown = eye + (oEye - eye) * k;
      final mixed = view * (1 - k) + oView * k;
      if (mixed.length2 > 1e-8) view = mixed.normalized();
    }
    // Sacudida del golpe: gira la vista un poco y se apaga sola.
    if (_kickYaw != 0 || _kickPitch != 0) {
      final side = view.cross(up);
      if (side.length2 > 1e-8) {
        side.normalize();
        view = _rotate(_rotate(view, up, _kickYaw), side, _kickPitch)
            .normalized();
      }
      final decay = math.exp(-20 * dt);
      _kickYaw *= decay;
      _kickPitch *= decay;
      if (_kickYaw.abs() < 1e-5) _kickYaw = 0;
      if (_kickPitch.abs() < 1e-5) _kickPitch = 0;
    }
    // La vista con peso: sigue lo pedido en ~0,04 s; en 3.ª persona, la
    // mitad.
    final lk = 1 - math.exp(-25 * dt);
    final share = 0.5 + 0.5 * firstPersonAmount;
    _roll += (leanRoll * share - _roll) * lk;
    _leanP += (leanPitch * share - _leanP) * lk;
    _push += (leanPush * share - _push) * lk;
    final pk = 1 - math.exp(-6 * dt);
    _pullYaw += (pullYaw - _pullYaw) * pk;
    _pullRoll += (pullRoll - _pullRoll) * pk;
    if (_pullYaw.abs() > 1e-5) view = _rotate(view, up, _pullYaw).normalized();
    final roll = _roll + _pullRoll;
    var camUp = up;
    if (roll.abs() > 1e-5 || _leanP.abs() > 1e-5) {
      final side = view.cross(up);
      if (side.length2 > 1e-8) {
        side.normalize();
        view = _rotate(view, side, _leanP).normalized();
        camUp = _rotate(up, view, -roll);
      }
    }
    if (_push.abs() > 1e-5) shown = shown + view * _push;
    _shownEye = shown;
    _view.setFrom(view);
    _up.setFrom(up);

    node.lookAtFrom(shown, shown + view, up: camUp);

    // Más rapidez, campo de visión más abierto: sensación de velocidad.
    final base = _baseFov +
        (firstPersonFov * math.pi / 180 - _baseFov) * firstPersonAmount;
    // Apuntar con el arco cierra la vista hasta 20 % (`combate.md` §17.3,
    // §18.11).
    final fov = (base + _maxExtraFov * speed01) *
        (1 - aimFovClose * aimZoom.clamp(0.0, 1.0)) /
        math.max(scope, 1);
    // El catalejo entra y sale rápido (~0,25 s); lo demás, suave.
    final rate =
        scope > 1.01 || _projection.fovRadiansY < fov * 0.8 ? 12.0 : 3.0;
    _projection.fovRadiansY +=
        (fov - _projection.fovRadiansY) * (1 - math.exp(-rate * dt));
  }

  /// Cámara montada (`camera.md` §8): la altura (distancia al centro del
  /// planeta) de [p] pasa por un [SmoothFollow]: sigue las pendientes sin
  /// atraso y deja solo un balanceo leve, bajo y amortiguado de los pasos
  /// y las facetas. En tierra o en el agua, ω = [mountOmega]; en el aire
  /// casi rígida ([mountAirOmega]), para no atrasarse al subir o picar. A
  /// pie, nada.
  vm.Vector3 _smoothRadial(
    SmoothFollow f,
    vm.Vector3 p,
    FlightState s,
    double dt,
    double size, {
    required bool mounted,
  }) {
    if (!mounted) {
      f.clear();
      return p;
    }
    final r = p.length;
    if (r < 1e-6) return p;
    f
      ..omega = s.isGrounded || s.inWater ? mountOmega : mountAirOmega
      ..maxLag = mountMaxLag * size;
    return p * (f.step(dt, r) / r);
  }

  /// Resorte de la altura montada en tierra y en el aire (rad/s).
  static const mountOmega = 4.0, mountAirOmega = 25.0;

  /// Lo más que se aparta la altura de la real (× tamaño de la cámara).
  static const mountMaxLag = 0.06;

  final SmoothFollow _anchorFollow = SmoothFollow(),
      _headFollow = SmoothFollow();

  final vm.Vector3 _view = vm.Vector3(0, 0, 1);
  final vm.Vector3 _up = vm.Vector3(0, 1, 0);

  /// Hacia dónde mira la cámara (unitario, del último cuadro).
  vm.Vector3 get view => _view;

  /// El campo de visión vertical de ahora (radianes).
  double get fovY => _projection.fovRadiansY;

  /// Pasa un punto del mundo a píxeles de una vista de [width]×[height].
  /// [behind]: queda detrás de la cámara (x, y apuntan hacia dónde está).
  ({double x, double y, bool behind}) project(
    vm.Vector3 world,
    double width,
    double height,
  ) {
    final f = _view;
    // Con +Z adelante y +Y arriba, +X es la derecha: arriba × adelante
    // (adelante × arriba daba la izquierda y las marcas salían en espejo).
    final right = _up.cross(f);
    if (right.length2 < 1e-9) return (x: width / 2, y: height / 2, behind: true);
    right.normalize();
    final up = f.cross(right);
    final rel = world - eye;
    var z = rel.dot(f);
    final behind = z < 0.05;
    if (behind) z = math.max(z.abs(), 0.05);
    final t = math.tan(_projection.fovRadiansY / 2);
    final aspect = width / math.max(height, 1);
    var nx = rel.dot(right) / (z * t * aspect);
    var ny = rel.dot(up) / (z * t);
    if (behind) {
      nx = -nx;
      ny = -ny;
    }
    return (x: (nx + 1) / 2 * width, y: (1 - ny) / 2 * height, behind: behind);
  }

  static double _lerp(double a, double b, double t) => a + (b - a) * t;

  static vm.Vector3 _anyTangent(vm.Vector3 up) {
    final t = up.cross(vm.Vector3(0, 1, 0));
    return (t.length2 > 1e-6 ? t : up.cross(vm.Vector3(1, 0, 0))).normalized();
  }

  /// Gira [v] un ángulo [a] alrededor del eje unitario [k] (Rodrigues).
  static vm.Vector3 _rotate(vm.Vector3 v, vm.Vector3 k, double a) {
    final c = math.cos(a), s = math.sin(a);
    return v * c + k.cross(v) * s + k * (k.dot(v) * (1 - c));
  }
}
