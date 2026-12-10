part of 'building_controller.dart';

/// `--prueba-obra [carpeta]` (`construccion.md` §7.2): con `--prueba`, al
/// cargar arma la obra de prueba delante del viajero, corre las
/// caminatas de [ObraProbe] sobre el terreno de verdad, escribe
/// `prueba_obra.txt` y pasa por cinco vistas fijas (la escalera de
/// costado, el viajero arriba, el viajero contra la pared y, con el
/// martillo y el bloque de piedra, el fantasma sobre el piso alto y contra
/// la pared: §7.4, que anota en `fantasma.txt`). Cuando cada
/// vista está lista escribe su nombre en `estado.txt` para que un script
/// de afuera saque la captura; al final, «fin».
class _ObraProbeRun {
  _ObraProbeRun(this.c);

  final BuildingController c;

  static const _views = [
    'escalera_costado',
    'jugador_arriba',
    'contra_pared',
    'bloque_sobre_piso',
    'bloque_contra_pared',
  ];

  /// Lo que dijo el fantasma en cada vista con el martillo (§7.4).
  final List<String> _ghostLines = [];

  /// Qué pieza y qué lado debe tocar el fantasma de la vista actual.
  ({PieceRecord piece, double sx, double sz})? _expect;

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
          _noteGhost();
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
    // Del lado de la cerca (sin piso encima).
    final side = ((fence.x - wall.x) * nx + (fence.z - wall.z) * nz).sign;
    final sx = nx * side, sz = nz * side;
    _expect = null;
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
        // Del lado de la cerca, pegado a la pared.
        _put(at(wall.x + sx * 0.26, wall.z + sz * 0.26, wall.h + 0.05));
        _eye = at(wall.x + sx * 2.4 + ax * 1.6, wall.z + sz * 2.4 + az * 1.6,
            wall.h + 1.2);
        _look = at(wall.x + sx * 0.2, wall.z + sz * 0.2, wall.h + 0.35);
      case 'bloque_sobre_piso':
        // Con el martillo y el bloque, mirando desde arriba la tapa del
        // piso alto: el fantasma va apoyado en él (§7.4). El viajero, abajo
        // al lado de la escalera (fuera del lugar).
        _holdBlock();
        _put(at(stair.x - ux * 2.2 * ObraProbe.c, stair.z - uz * 2.2 * ObraProbe.c,
            stair.h + 0.1));
        final top = upper.h + WalkSurfaces.slabTop;
        _eye = at(upper.x - px * 1.3 - ux * 1.3, upper.z - pz * 1.3 - uz * 1.3,
            top + 1.5);
        _look = at(upper.x, upper.z, top);
        _expect = (piece: upper, sx: 0, sz: 0);
      case 'bloque_contra_pared':
        // Mirando la cara de la pared del lado de la cerca, a media altura:
        // el bloque en la celda de este lado.
        _holdBlock();
        _put(at(wall.x + sx * 2.0 + ax * 1.2, wall.z + sz * 2.0 + az * 1.2,
            wall.h + 0.05));
        _eye = at(wall.x + sx * 1.6 + ax * 0.5, wall.z + sz * 1.6 + az * 0.5,
            wall.h + 0.9);
        _look = at(wall.x + sx * 0.03, wall.z + sz * 0.03, wall.h + 0.3);
        _expect = (piece: wall, sx: sx, sz: sz);
    }
  }

  /// El martillo en la mano y el bloque de piedra elegido.
  void _holdBlock() {
    final inv = c.inventory;
    const id = BuildMaterials.martillo;
    if (inv.count(id) == 0) inv.add(id, 1);
    final slot = inv.bringToBar(id, swapWith: () => 7);
    if (slot != null) c.camp.select(slot);
    final k = Pieces.all.indexWhere((d) => d.id == Pieces.bloquePiedra);
    if (k >= 0 && c.selectedPiece.id != Pieces.bloquePiedra) c.select(k);
  }

  /// Anota en `fantasma.txt` qué mira el martillo en esta vista y dónde
  /// cae el bloque (BIEN si toca la pieza esperada y va de su lado).
  void _noteGhost() {
    final want = _expect;
    if (want == null) return;
    final a = c._hammer.aim;
    final name = _views[_view];
    final String line;
    if (a == null) {
      line = 'FALLA $name: sin fantasma (el martillo no mira nada)';
    } else {
      final p = a.place, w = want.piece;
      final hit = a.piece?.id == w.id;
      final bool ok;
      if (want.sx == 0 && want.sz == 0) {
        // Sobre el piso: su celda y su nivel, apoyado.
        ok = hit &&
            (p.x - w.x).abs() < 0.36 &&
            (p.z - w.z).abs() < 0.36 &&
            (p.h - w.h).abs() < 0.01;
      } else {
        // Contra la pared: su nivel, del lado que se mira.
        ok = hit &&
            (p.h - w.h).abs() < 0.01 &&
            (p.x - w.x) * want.sx + (p.z - w.z) * want.sz > 0.2;
      }
      line = '${ok ? 'BIEN' : 'FALLA'} $name: mira '
          '${a.piece?.def.name.toLowerCase() ?? 'el terreno'}; el bloque va en '
          'x ${p.x.toStringAsFixed(2)}, z ${p.z.toStringAsFixed(2)}, '
          'alto ${p.h.toStringAsFixed(3)} (nivel ${p.level}; la pieza '
          'mirada: x ${w.x.toStringAsFixed(2)}, z ${w.z.toStringAsFixed(2)}, '
          'alto ${w.h.toStringAsFixed(3)})'
          '${a.why == null ? ', verde' : ', rojo: ${a.why}'}';
    }
    _ghostLines.add(line);
    _write('fantasma.txt', '${_ghostLines.join('\n')}\n');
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
