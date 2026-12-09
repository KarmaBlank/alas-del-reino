part of 'building_controller.dart';

/// `--prueba-obra [carpeta]` (`construccion.md` §7.2): con `--prueba`, al
/// cargar arma la obra de prueba delante del viajero, corre las
/// caminatas de [ObraProbe] sobre el terreno de verdad, escribe
/// `prueba_obra.txt` y pasa por tres vistas fijas (la escalera de
/// costado, el viajero arriba y el viajero contra la pared). Cuando cada
/// vista está lista escribe su nombre en `estado.txt` para que un script
/// de afuera saque la captura; al final, «fin».
class _ObraProbeRun {
  _ObraProbeRun(this.c);

  final BuildingController c;

  static const _views = ['escalera_costado', 'jugador_arriba', 'contra_pared'];

  double _clock = 0, _at = 0;
  int _phase = 0;
  int _view = -1;
  bool _shot = false;
  int? _base;
  vm.Vector3? _eye, _look;

  String get _dir => BuildingController.probeDir ?? Directory.current.path;

  void tick(double dt) {
    _clock += dt;
    switch (_phase) {
      case 0:
        // Espera a que el mundo cargue y el viajero esté parado.
        if (_clock < 20 ||
            c.game.localState.mounted ||
            c.game.localState.rider.mode != MotionMode.grounded) {
          return;
        }
        final why = c._hammer.buildTestYard();
        if (why != null) {
          _write('prueba_obra.txt', 'Prueba de obra: no se pudo armar · $why');
          _write('estado.txt', 'fin');
          _phase = 9;
          return;
        }
        _base = c._hammer.testBase;
        _phase = 1;
        _at = _clock;
      case 1:
        // Que las piezas y sus choques entren al mundo.
        if (_clock - _at < 2) return;
        final b = c._state.bases[_base];
        final pieces = b == null ? const <PieceRecord>[] : c._state.piecesOf(b.id).toList();
        final w = c.game.flightWorld;
        // Solo lo que choca de la obra (sobre el terreno de verdad): un
        // árbol o una piedra que quedó adentro no es falla de la obra.
        if (b != null) _door(b, pieces, false);
        final text = b == null
            ? 'Prueba de obra: no encontré la obra'
            : ObraProbe.report(b, pieces,
                ground: w.floorRadius,
                push: _solids.push,
                setDoor: (open) => _door(b, pieces, open));
        _write('prueba_obra.txt', '$text\n');
        c.camp.say(text.split('\n').first);
        _phase = 2;
        _next();
      case 2:
        final t = _clock - _at;
        if (!_shot && t > 3) {
          _shot = true;
          _write('estado.txt', _views[_view]);
        } else if (t > 5) {
          _next();
        }
    }
  }

  /// La cámara de la vista (después de la de construcción, que la suelta
  /// cada cuadro).
  void camera() {
    final eye = _eye, look = _look;
    if (eye == null || look == null) return;
    c.game.followOverride(eye, (look - eye)..normalize(), 1);
  }

  void _next() {
    _view++;
    _at = _clock;
    _shot = false;
    final b = c._state.bases[_base];
    final found =
        b == null ? null : ObraProbe.find(c._state.piecesOf(b.id).toList());
    if (_view >= _views.length || b == null || found == null) {
      _eye = _look = null;
      c.game.followOverride(null, null, 0);
      _write('estado.txt', 'fin');
      _phase = 9;
      return;
    }
    final f = b.frame;
    final (:stair, :upper, :wall, :door, :fence) = found;
    final ux = -math.sin(stair.yaw), uz = math.cos(stair.yaw);
    final px = uz, pz = -ux;
    final nx = -math.sin(wall.yaw), nz = math.cos(wall.yaw);
    final ax = math.cos(wall.yaw), az = math.sin(wall.yaw);
    vm.Vector3 at(double x, double z, double h) => f.toWorld(x, z, h);
    switch (_views[_view]) {
      case 'escalera_costado':
        // El viajero a un lado; la cámara de costado a la escalera.
        _put(at(stair.x - ux * 2.2 * ObraProbe.c, stair.z - uz * 2.2 * ObraProbe.c,
            stair.h + 0.1));
        _eye = at(stair.x - px * 2.6 + ux * 0.2, stair.z - pz * 2.6 + uz * 0.2,
            stair.h + 1.1);
        _look = at(stair.x, stair.z, stair.h + 0.4);
      case 'jugador_arriba':
        final top = upper.h + WalkSurfaces.slabTop;
        _put(at(upper.x, upper.z, top + 0.05));
        _eye = at(upper.x - px * 2.4 - ux * 2.4, upper.z - pz * 2.4 - uz * 2.4,
            top + 1.6);
        _look = at(upper.x, upper.z, top + 0.3);
      case 'contra_pared':
        // Del lado de la cerca (sin piso encima), pegado a la pared.
        final side = ((fence.x - wall.x) * nx + (fence.z - wall.z) * nz).sign;
        final sx = nx * side, sz = nz * side;
        _put(at(wall.x + sx * 0.26, wall.z + sz * 0.26, wall.h + 0.05));
        _eye = at(wall.x + sx * 2.4 + ax * 1.6, wall.z + sz * 2.4 + az * 1.6,
            wall.h + 1.2);
        _look = at(wall.x + sx * 0.2, wall.z + sz * 0.2, wall.h + 0.35);
    }
  }

  /// Lleva al viajero a [to] (a sus pies, más el alto del cuerpo).
  void _put(vm.Vector3 to) {
    final want = to + to.normalized() * TravelerBody.feetBelowCenter;
    c.game.carry(want - c.game.localState.rider.position);
  }

  /// Abre o cierra la puerta de la obra ya mismo (la prueba no espera al
  /// pedido): el estado, lo que choca y la hoja.
  void _door(BuildBase b, List<PieceRecord> pieces, bool open) {
    for (final p in pieces) {
      if (p.def.use != PieceUse.door) continue;
      open ? c._state.openDoors.add(p.id) : c._state.openDoors.remove(p.id);
    }
    c._state.revision++;
    final solids = PieceRecords.solids(b, c._state.piecesOf(b.id),
        open: c._state.openDoors,
        groundAt: (x, z) => c._terrainH(b.frame, x, z));
    c.game.flightWorld.obstacles.put(('base', b.id), solids);
    _solids.put('obra', solids);
  }

  /// Lo que choca de la obra sola, para la prueba.
  final _solids = SceneryObstacles();

  void _write(String name, String text) {
    try {
      File('$_dir${Platform.pathSeparator}$name').writeAsStringSync(text);
    } on FileSystemException {
      // Sin carpeta: no hay registro.
    }
  }
}
