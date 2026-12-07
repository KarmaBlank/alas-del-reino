part of 'building_controller.dart';

/// Lo que mira el martillo: la pieza (si mira una), el marco donde cae lo
/// nuevo, la colocación y si se puede.
class _HammerAim {
  _HammerAim({
    required this.base,
    required this.frame,
    required this.place,
    required this.why,
    required this.tilt,
    required this.piece,
    required this.foundAt,
  });

  /// La base donde va (null: la pieza funda una nueva en [foundAt]).
  final BuildBase? base;
  final BaseFrame frame;
  final Placement place;
  final String? why;

  /// Inclinación del camino (nx, nz de la normal del terreno), o null.
  final (double, double)? tilt;

  /// La pieza apuntada (para desarmar y copiar).
  final PieceRecord? piece;
  final vm.Vector3? foundAt;

  bool get ok => why == null;

  /// Clave del lugar (para pintar arrastrando: una vez por lugar).
  String get key =>
      place.slot ??
      '${(place.x / 0.05).round()}:${(place.z / 0.05).round()}:'
          '${(place.h / 0.05).round()}';
}

/// El martillo de obra (`construccion.md` §2): construir caminando, en
/// 1.ª persona, con la grilla sí o no, pintando con el clic mantenido.
/// También apunta para la vista de obra (B). Vive dentro del controlador.
class _Hammer {
  _Hammer(this.c);

  final BuildingController c;

  /// Grilla sí / no (G).
  bool grid = true;

  /// Giro pedido (R o la rueda).
  double rotate = 0;

  _HammerAim? aim;
  bool painting = false;
  String? _lastKey;
  double _paintT = 0;

  /// Alcance desde los ojos (§2); en la vista de obra, más.
  static const reach = 4.0, freeCamReach = 30.0;

  /// Pinta como mucho 10 piezas por segundo.
  static const paintGap = 0.1;

  bool get inHand =>
      c.inventory.slots[c.camp.selected.value]?.id == BuildMaterials.martillo;

  /// El martillo manda ahora (en la mano y a pie), o la vista de obra.
  bool get live =>
      c.active.value ||
      (inHand &&
          c.camp.freeOnFoot &&
          !c.game.localState.mounted &&
          c.panel.value == null);

  PieceDef get def => c.selectedPiece;

  // ── Cada cuadro ───────────────────────────────────────────────────

  void frame(double dt) {
    final view = c._view;
    if (view == null) return;
    if (!live) {
      if (aim != null || painting) {
        aim = null;
        painting = false;
        view.showGhost(null, null, false);
      }
      return;
    }
    aim = _aimNow();
    final a = aim;
    if (a == null) {
      view.showGhost(null, null, false);
    } else {
      final rec = _record(a);
      view.showGhost(def.id, PieceRecords.matrix(_frameBase(a), rec), a.ok);
    }
    c.hint.value = _hint(a);
    // Pintar: el clic mantenido pone en cada lugar nuevo.
    _paintT -= dt;
    if (painting && a != null && a.ok && a.key != _lastKey && _paintT <= 0) {
      _place(a, quiet: true);
    }
  }

  BuildBase _frameBase(_HammerAim a) =>
      a.base ?? BuildBase(-1, a.frame.center, a.frame.up, '');

  PieceRecord _record(_HammerAim a) => PieceRecord(
        id: 0,
        base: a.base?.id ?? -1,
        type: def.id,
        x: a.place.x,
        z: a.place.z,
        h: a.place.h,
        yaw: a.place.yaw,
        author: '',
        born: 0,
        free: a.place.free,
        tilt: a.tilt,
      );

  String _hint(_HammerAim? a) {
    final mode = grid ? 'G  Grilla' : 'G  Libre';
    final name = def.name.toLowerCase();
    final what = a == null
        ? 'Apunta donde construir'
        : (a.why ?? 'Clic  Colocar $name');
    final undo = c._state.undoTarget() == null ? '' : '  ·  Ctrl+Z  Deshacer';
    final off = a?.piece != null ? '  ·  Clic der.  Desarmar' : '';
    return '$what$off  ·  Q  Piezas  ·  R  Girar  ·  $mode$undo';
  }

  // ── Apuntar ───────────────────────────────────────────────────────

  _HammerAim? _aimNow() {
    final eye = c.game.cameraPosition;
    final dir = c._cameraForward();
    final far = c.active.value ? freeCamReach : reach;
    // Piezas de las bases cercanas: la cara más cercana.
    PieceRecord? hitP;
    BuildBase? hitB;
    var best = far;
    vm.Vector3? hitN;
    for (final b in c._state.bases.values) {
      final r = c._state.radiusOf(b.id) + far + 1;
      if (b.center.distanceToSquared(eye) > r * r) continue;
      for (final p in c._state.piecesOf(b.id)) {
        final h = _rayBox(b, p, eye, dir, best);
        if (h != null) {
          best = h.$1;
          hitN = h.$2;
          hitP = p;
          hitB = b;
        }
      }
    }
    // El terreno, hasta la pieza (no lo atraviesa).
    final world = c.game.flightWorld;
    var t = 0.0;
    vm.Vector3? ground;
    for (var k = 0; k < 120 && t < best; k++) {
      final p = eye + dir * t;
      final d = p.normalized();
      final alt = p.length - world.surfaceRadius(d);
      if (alt < 0.005) {
        ground = d * world.surfaceRadius(d);
        break;
      }
      t += (alt * 0.6).clamp(0.01, 1.0);
    }
    final pieceFirst = hitP != null && (ground == null || best <= t);
    final at = pieceFirst ? eye + dir * best : ground;
    if (at == null) return null;

    // El marco: el de la pieza, la base que contiene el punto o uno nuevo.
    var base = pieceFirst ? hitB : c._state.baseAt(at);
    final frame = base?.frame ?? BaseFrame(at.clone(), at.normalized());
    final l = frame.toLocal(at);
    late final double nx, ny, nz;
    if (pieceFirst) {
      final n = hitN!;
      nx = n.dot(frame.east);
      ny = n.dot(frame.up);
      nz = n.dot(frame.north);
    } else {
      (nx, ny, nz) = (0.0, 1.0, 0.0);
    }
    final aimed = (
      x: l.x,
      h: l.h,
      z: l.z,
      nx: nx,
      ny: ny,
      nz: nz,
      ground: !pieceFirst,
    );
    double groundAt(double x, double z) => _groundH(frame, x, z);
    var place = BuildGrid.place(def, aimed, rotate,
        grid: grid, groundAt: groundAt);
    // Ocupado (con grilla): prueba arriba (mirar una pared la apila).
    if (base != null && place.slot != null) {
      for (var k = 0; k < 2; k++) {
        if (!_taken(base.id, place.slot!)) break;
        if (def.snap == Snap.edge ||
            def.walk == WalkShape.block ||
            def.walk == WalkShape.halfBlock) {
          place = BuildGrid.up(def, place);
        } else {
          break;
        }
      }
    }
    (double, double)? tilt;
    if (def.isPath) tilt = _tiltAt(frame, place.x, place.z);
    // Un cofre sobre otro se apila (`inventario.md` §7).
    if (base != null && def.use == PieceUse.chest) {
      final s = c._state.chestStackAt(base.id, place.x, place.z);
      if (s != null) {
        place = (
          x: s.x,
          z: s.z,
          h: s.h,
          yaw: s.yaw,
          level: place.level,
          slot: place.slot,
          free: place.free,
        );
      }
    }

    // Una pieza fuera de toda base funda una nueva (§4).
    vm.Vector3? foundAt;
    String? why;
    if (base == null) {
      foundAt = frame.toWorld(place.x, place.z, place.h);
      why = c._state.foundProblem(foundAt);
    } else {
      // Lejos del centro: si cae fuera del radio, ¿otra base o una nueva?
      final w = frame.toWorld(place.x, place.z, place.h);
      if (frame.center.distanceTo(w) > c._state.radiusOf(base.id)) {
        why = 'Fuera de ${base.name}';
      }
    }
    if (base != null) {
      final reemplaza = def.isPath ? _pathAt(base.id, place) : null;
      why ??= c._state.placementProblem(
          base.id, def.id, place.x, place.z, place.yaw,
          h: place.h, free: place.free, replacing: reemplaza?.id);
    }
    final plan = BuildState.planPayment(def.cost, c.inventory,
        base == null ? const [] : c._state.chestsOf(base.id));
    if (why == null && plan == null) why = 'Te faltan materiales';
    return _HammerAim(
      base: base,
      frame: frame,
      place: place,
      why: why,
      tilt: tilt,
      piece: pieceFirst ? hitP : null,
      foundAt: foundAt,
    );
  }

  bool _taken(int base, String slot) {
    for (final p in c._state.piecesOf(base)) {
      if (p.slot == slot) return true;
    }
    return false;
  }

  /// El camino que ya hay en ese lugar (para cambiarle el material).
  PieceRecord? _pathAt(int base, Placement place) {
    if (place.slot == null) return null;
    for (final p in c._state.piecesOf(base)) {
      if (p.def.isPath && p.slot == place.slot && p.type != def.id) return p;
    }
    return null;
  }

  /// Alto del terreno (sobre el centro del marco) en (x, z).
  double _groundH(BaseFrame f, double x, double z) {
    final d = f.toWorld(x, z).normalized();
    final g = d * c.game.flightWorld.surfaceRadius(d);
    return f.toLocal(g).h;
  }

  /// La normal del terreno en (x, z) del marco: (nx, nz).
  (double, double) _tiltAt(BaseFrame f, double x, double z) {
    const e = 0.2;
    final dx = (_groundH(f, x + e, z) - _groundH(f, x - e, z)) / (2 * e);
    final dz = (_groundH(f, x, z + e) - _groundH(f, x, z - e)) / (2 * e);
    final n = vm.Vector3(-dx, 1, -dz)..normalize();
    return (n.x, n.z);
  }

  /// Rayo contra la caja de la pieza [p]: (distancia, normal en el mundo)
  /// si pega antes de [maxT].
  (double, vm.Vector3)? _rayBox(BuildBase b, PieceRecord p, vm.Vector3 eye,
      vm.Vector3 dir, double maxT) {
    // Prueba barata: la esfera que envuelve la pieza.
    final center = b.frame.toWorld(p.x, p.z, p.h + 0.2);
    final oc = center - eye;
    final along = oc.dot(dir);
    if (along < -0.6 || along > maxT + 0.6) return null;
    if ((oc - dir * along).length2 > 0.5) return null;
    final m = PieceRecords.matrix(b, p);
    final inv = vm.Matrix4.inverted(m);
    final o = inv.transformed3(eye.clone());
    final d = inv.rotated3(dir.clone());
    final box = PieceRecords.aimBox(p.def);
    var t0 = -1e9, t1 = 1e9;
    var axis = 0;
    var sign = 1.0;
    final os = [o.x, o.y, o.z], ds = [d.x, d.y, d.z];
    final lo = [box.$1.x, box.$1.y, box.$1.z], hi = [box.$2.x, box.$2.y, box.$2.z];
    for (var k = 0; k < 3; k++) {
      if (ds[k].abs() < 1e-9) {
        if (os[k] < lo[k] || os[k] > hi[k]) return null;
        continue;
      }
      var a = (lo[k] - os[k]) / ds[k], e = (hi[k] - os[k]) / ds[k];
      var s = -1.0;
      if (a > e) {
        (a, e) = (e, a);
        s = 1.0;
      }
      if (a > t0) {
        t0 = a;
        axis = k;
        sign = s;
      }
      t1 = math.min(t1, e);
      if (t0 > t1) return null;
    }
    if (t0 <= 0 || t0 >= maxT) return null;
    final ln = vm.Vector3.zero()..[axis] = sign;
    final n = m.rotated3(ln)..normalize();
    return (t0, n);
  }

  // ── Acciones ──────────────────────────────────────────────────────

  /// Clic izquierdo: coloca y empieza a pintar.
  bool primary() {
    if (!live) return false;
    final a = aim;
    painting = true;
    _paintT = 0;
    if (a == null) return true;
    if (!a.ok) {
      c.camp.say(a.why ?? 'Aquí no se puede');
      return true;
    }
    _place(a);
    return true;
  }

  void release() => painting = false;

  void _place(_HammerAim a, {bool quiet = false}) {
    final b = a.base;
    final plan = BuildState.planPayment(def.cost, c.inventory,
        b == null ? const [] : c._state.chestsOf(b.id));
    if (plan == null) {
      if (!quiet) c.camp.say('Te faltan materiales');
      return;
    }
    _lastKey = a.key;
    _paintT = paintGap;
    final replace = b == null ? null : _pathAt(b.id, a.place);
    c._request({
      'k': 'construir',
      'b': ?b?.id,
      if (b == null)
        'fb': {
          'c': buildVecJson(a.foundAt!),
          'u': buildVecJson(a.foundAt!.normalized()),
        },
      'o': def.id,
      'x': a.place.x,
      'z': a.place.z,
      'h': a.place.h,
      'g': a.place.yaw,
      if (a.place.free) 'l': true,
      if (a.tilt != null) 'n': [a.tilt!.$1, a.tilt!.$2],
      'reemplaza': ?replace?.id,
      'inv': plan.inv,
      'cofres': {for (final e in plan.chests.entries) '${e.key}': e.value},
    });
    c.game.cameraKick(0.002, -0.012);
  }

  /// Clic derecho: desarma lo apuntado.
  bool secondary() {
    if (!live) return false;
    final p = aim?.piece;
    if (p == null) return c.active.value;
    final guard = c._state.dismantleGuard?.call(p);
    if (guard != null) {
      c.camp.say(guard);
      return true;
    }
    if (!(c._state.chests[p.id]?.isEmpty ?? true)) {
      c.camp.say('Vacía el cofre primero');
      return true;
    }
    if (c._state.chestHasAbove(p.id)) {
      c.camp.say('Saca primero el cofre de arriba');
      return true;
    }
    c._request({'k': 'desarmar', 'i': p.id});
    return true;
  }

  /// F: copia la pieza apuntada (tipo y giro).
  bool pick() {
    final p = aim?.piece;
    if (!live || p == null) return false;
    c.selected.value = Pieces.indexOf(p.type);
    rotate = p.yaw;
    grid = !p.free;
    c.revision.value++;
    return true;
  }

  void toggleGrid() {
    grid = !grid;
    c.camp.say(grid ? 'Grilla: las piezas encajan' : 'Libre: donde apuntas');
    c.revision.value++;
  }

  void turn(int dir) =>
      rotate += dir * (grid || def.snap == Snap.edge ? def.yawStep : BuildGrid.freeYawStep);
}

/// El martillo en la mano: mango a lo largo de −Y (como el pico) y una
/// cabeza de piedra atada.
mount.MeshArrays _hammerMesh() {
  final m = mount.MeshArrays();
  void box(vm.Vector3 lo, vm.Vector3 hi, vm.Vector3 c) {
    vm.Vector3 p(int x, int y, int z) => vm.Vector3(
        x == 0 ? lo.x : hi.x, y == 0 ? lo.y : hi.y, z == 0 ? lo.z : hi.z);
    void quad(vm.Vector3 a, vm.Vector3 b, vm.Vector3 cc, vm.Vector3 dd,
        vm.Vector3 col) {
      m.tri(a, b, cc, col, col, col);
      m.tri(a, cc, dd, col, col, col);
    }

    quad(p(0, 1, 0), p(0, 1, 1), p(1, 1, 1), p(1, 1, 0), c);
    quad(p(0, 0, 0), p(1, 0, 0), p(1, 0, 1), p(0, 0, 1), c * 0.7);
    quad(p(0, 0, 1), p(1, 0, 1), p(1, 1, 1), p(0, 1, 1), c * 0.9);
    quad(p(0, 0, 0), p(0, 1, 0), p(1, 1, 0), p(1, 0, 0), c * 0.9);
    quad(p(1, 0, 0), p(1, 1, 0), p(1, 1, 1), p(1, 0, 1), c * 0.85);
    quad(p(0, 0, 0), p(0, 0, 1), p(0, 1, 1), p(0, 1, 0), c * 0.85);
  }

  box(vm.Vector3(-0.004, -0.08, -0.004), vm.Vector3(0.004, 0.01, 0.004),
      vm.Vector3(0.5, 0.34, 0.2));
  box(vm.Vector3(-0.022, -0.096, -0.01), vm.Vector3(0.022, -0.074, 0.01),
      vm.Vector3(0.55, 0.54, 0.5));
  box(vm.Vector3(-0.008, -0.078, -0.011), vm.Vector3(0.008, -0.07, 0.011),
      vm.Vector3(0.75, 0.62, 0.38));
  return m;
}
