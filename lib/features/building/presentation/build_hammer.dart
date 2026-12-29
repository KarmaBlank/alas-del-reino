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
    this.pending,
    this.plan,
    this.planMasks = const {},
    this.weak = false,
    this.hit,
    this.point,
  });

  /// Dónde toca el rayo (pieza o terreno), en el mundo.
  final vm.Vector3? point;

  /// Dónde el rayo tocó [piece], en el mundo (para abrir huecos, §5 v3).
  final vm.Vector3? hit;

  /// Al borde del voladizo: se puede, pero el fantasma va ámbar (§3 v3).
  final bool weak;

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

  /// La pendiente de un andamio que se mira (§9.2), o null.
  final ({Scaffold scaffold, int index, PlanPiece piece})? pending;

  /// Con un plano en la mano: sus piezas donde caerían (§9.2).
  final List<PlanPiece>? plan;

  /// Las máscaras que puso el asiento (lo que baja cada pilar).
  final Map<int, int> planMasks;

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

  /// El plano elegido en el catálogo (§9), o null: una pieza.
  Blueprint? plan;
  int planTurn = 0;

  /// En las tomas para las redes: el giro del plano y sin el fantasma de
  /// la pieza elegida.
  int shotTurn = 0;
  bool hideGhost = false;
  String? _planKey, _fitKey, _copyKey;

  /// El plano asentado donde se mira y sus choques (se rehace al cambiar
  /// de celda, de obra o de giro, o si cambia la obra: §13).
  ({
    PlanSeat seat,
    List<({int index, String why})> clashes,
    double ox,
    double oz,
    int w,
    int d,
    BaseFrame frame,
    vm.Vector3 at,
    bool wet,
    int loose,
    List<String> looseWhat,
  })? _fit;

  /// La última dirección horizontal de la mirada (por si miras recto
  /// abajo o arriba).
  vm.Vector3? _ahead;

  /// Primera esquina de Ctrl + C (§9.3): base, celda y alto.
  ({int base, int i, int j, double h})? _corner;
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
          c.helmHint == null &&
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
        release();
        view.showGhost(null, null, false);
        _showPlan(view, null);
        _showCopyBox(view);
      }
      return;
    }
    _paintT -= dt;
    final dragged = painting && _dragging();
    aim = dragged ? _dragFrameAim() : _aimNow();
    final a = aim;
    _showPlan(view, a);
    _showCopyBox(view);
    if (a == null ||
        a.plan != null ||
        a.pending != null ||
        hideGhost ||
        (selecting && plan == null)) {
      view.showGhost(null, null, false);
    } else {
      final rec = _record(a);
      view.showGhost(def.id, PieceRecords.matrix(_frameBase(a), rec), a.ok,
          weak: a.weak, mask: rec.mask);
    }
    c.hint.value = _hint(a);
    _showHoleCell(view, a);
    _showSelection(view);
    _dragFrame(view);
    // X mantenida (o el clic medio): sigue abriendo o cerrando cuadros.
    if (_holePaint != null) {
      final held = HardwareKeyboard.instance.logicalKeysPressed
              .contains(LogicalKeyboardKey.keyX) ||
          _middleHeld;
      if (!held) {
        _holePaint = null;
      } else if (a != null) {
        _holeAt(a, paint: true);
      }
    }
    // Pintar: el clic mantenido pone en cada lugar nuevo.
    if (painting && !dragged && a != null && a.ok && a.key != _lastKey && _paintT <= 0) {
      _place(a, quiet: true);
    }
  }

  // ── Seguir construyendo (`construccion_v3.md` §13) ─────────────────

  /// El arrastre en curso, con su obra y cuántas lleva puestas.
  ({BuildDrag drag, BuildBase base})? _drag;
  int _dragCount = 0;

  /// La pieza que fundó una obra: el arrastre empieza cuando ya está.
  vm.Vector3? _dragSeed;

  /// Hasta dónde llega un arrastre desde los ojos, a pie.
  static const dragReach = 10.0;

  /// Si el clic mantenido va por la línea o el plano de la pieza puesta.
  bool _dragging() {
    if (plan != null || !grid) return false;
    if (_drag case final d?) return d.drag.def.id == def.id;
    final seed = _dragSeed;
    if (seed == null) return false;
    for (final b in c._state.bases.values) {
      if (b.center.distanceTo(seed) > 0.05) continue;
      for (final p in c._state.piecesOf(b.id)) {
        if (p.type == def.id) _startDrag(b, _placeOf(p));
      }
    }
    return true;
  }

  Placement _placeOf(PieceRecord p) => (
        x: p.x,
        z: p.z,
        h: p.h,
        yaw: p.yaw,
        level: p.level,
        slot: p.slot,
        free: p.free,
      );

  ((double, double, double), (double, double, double)) _lookIn(BaseFrame f) {
    final e = f.toLocal(c.game.cameraPosition), d = c._cameraForward();
    return ((e.x, e.h, e.z), (d.dot(f.east), d.dot(f.up), d.dot(f.north)));
  }

  void _startDrag(BuildBase b, Placement at) {
    final (eye, dir) = _lookIn(b.frame);
    final d = BuildDrag.start(def, at, eye, dir);
    _dragSeed = null;
    _drag = d == null ? null : (drag: d, base: b);
  }

  /// La casilla que sigue: la pone si ya toca y se puede; si no, su
  /// fantasma dice por qué se detuvo. null: ya está donde se mira.
  _HammerAim? _dragFrameAim() {
    final d = _drag;
    if (d == null) return null;
    final b = d.base, f = b.frame;
    final (eye, dir) = _lookIn(f);
    for (var k = 0; k < BuildDrag.most; k++) {
      final place = d.drag.next(eye, dir);
      if (place == null) return null;
      final at = f.toWorld(place.x, place.z, place.h);
      if (at.distanceTo(c.game.cameraPosition) >
          (c.active.value ? freeCamReach : dragReach)) {
        return null;
      }
      final ground = _groundH(f, place.x, place.z);
      // Bajo tierra se termina.
      if (d.drag.buried(place, ground)) return null;
      // Lo que ya está puesto se pasa de largo, sin pagarlo.
      if (c._state.piecesOf(b.id).any((p) => p.slot == place.slot)) {
        d.drag.advance(place);
        continue;
      }
      var why = c._state.placementProblem(
              b.id, def.id, place.x, place.z, place.yaw, h: place.h) ??
          c.siteGuard?.call(def, at);
      final support = c._state.supportValue(b.id, _dragRecord(b, place, ground));
      if (support != null && support <= BuildSupport.eps) {
        why ??= BuildState.noSupport;
      }
      if (why == null &&
          BuildState.planPayment(
                  def.cost, c.inventory, c._state.chestsOf(b.id)) ==
              null) {
        why = 'Te faltan materiales';
      }
      final a = _HammerAim(
        base: b,
        frame: f,
        place: place,
        why: why,
        tilt: null,
        piece: null,
        foundAt: null,
        weak: support != null && BuildState.weakSupport(def.id, support),
      );
      if (why == null && _paintT <= 0) {
        _place(a, quiet: true);
        d.drag.advance(place);
        _dragCount++;
      }
      return a;
    }
    return null;
  }

  PieceRecord _dragRecord(BuildBase b, Placement p, double ground) =>
      PieceRecord(id: -1, base: b.id, type: def.id, x: p.x, z: p.z, h: p.h,
          yaw: p.yaw, author: '', born: 0, mask: _depthMask(p, ground));

  /// Lo que baja un poste o cimiento puesto a mano (0: otra pieza).
  int _depthMask(Placement p, double ground) => PillarDepth.applies(def.id)
      ? PillarDepth.maskAt(def.id, p.h - ground)
      : 0;

  /// El fantasma del plano (§9.2, §13): el cuerpo se arma una vez por
  /// plano y giro y se mueve; lo variable (caminos, cimiento, cajas de
  /// choque) se rearma solo al cambiar de lugar.
  void _showPlan(BuildingView view, _HammerAim? a) {
    final bp = plan, fit = _fit;
    if (a == null || a.plan == null || bp == null || fit == null) {
      view.hidePlanBody();
      if (_planKey != null) {
        view
          ..setPlanMesh('fantasma-plano', null)
          ..setPlanMesh('fantasma-choques', null)
          ..setPlanMesh('contorno-plano', null);
        _planKey = null;
      }
      return;
    }
    final b = _frameBase(a);
    final m = PlanMeshes.frameMatrix(b.frame)
      ..multiply(vm.Matrix4.translationValues(
          fit.ox, fit.seat.level * BuildGrid.level, fit.oz));
    view.showPlanBody('${bp.id}:$planTurn',
        () => PlanMeshes.planBody(bp, planTurn), m, a.ok);
    final key = '$_fitKey:${a.ok}';
    if (key == _planKey) return;
    _planKey = key;
    final ps = fit.seat.pieces;
    final firstFoundation = ps.length - fit.seat.foundations;
    view
      ..setPlanMesh(
        'fantasma-plano',
        PlanMeshes.merge([
          for (final (i, p) in ps.indexed)
            if (i >= firstFoundation || Pieces.of(p.type)!.isPath)
              (p.type, PieceRecords.matrix(b, _planRecord(b.id, p))),
        ]),
        look: a.ok ? PlanLook.ghost : PlanLook.bad,
      )
      ..setPlanMesh(
        'fantasma-choques',
        fit.clashes.isEmpty
            ? null
            : PlanMeshes.join([
                for (final k in fit.clashes) _boxOf(b, ps[k.index]),
              ]),
        look: PlanLook.badBox,
      )
      ..setPlanMesh(
        'contorno-plano',
        PlanMeshes.moved(
          PlanMeshes.outline(
            fit.w,
            fit.d,
            fit.ox,
            fit.oz,
            PlanSeat.doorsOf(ps.sublist(0, firstFoundation), fit.w, fit.d,
                fit.ox, fit.oz, fit.seat.level * BuildGrid.level),
            (x, z) => _groundH(b.frame, x, z),
          ),
          PlanMeshes.frameMatrix(b.frame),
        ),
        look: a.ok ? PlanLook.outline : PlanLook.badBox,
      );
  }

  /// La caja de selección de [p] en el mundo.
  static MeshArrays _boxOf(BuildBase b, PlanPiece p) {
    final box = PieceRecords.aimBox(Pieces.of(p.type)!);
    return PlanMeshes.moved(PlanMeshes.selectionBox(box.$1, box.$2),
        PieceRecords.matrix(b, _planRecord(b.id, p)));
  }

  /// La celda (i, j) de lo apuntado (Ctrl + C, §9.3).
  static (int, int) _cellOf(_HammerAim a) {
    const cell = BuildGrid.cell;
    final x = a.piece?.x ?? a.place.x, z = a.piece?.z ?? a.place.z;
    return ((x / cell - 1e-6).floor(), (z / cell - 1e-6).floor());
  }

  /// Las piezas de [base] como piezas de plano.
  List<PlanPiece> _planPiecesOf(int base) => [
        for (final p in c._state.piecesOf(base))
          (type: p.type, x: p.x, z: p.z, h: p.h, yaw: p.yaw),
      ];

  /// La caja dorada de Ctrl + C (§9.3): de la primera esquina a la celda
  /// que se mira, del pie más bajo al tope más alto de lo que hay dentro.
  void _showCopyBox(BuildingView view) {
    final k = _corner, a = aim;
    String? key;
    if (k != null && a != null && a.base?.id == k.base) {
      final (i, j) = _cellOf(a);
      key = '${k.i}:${k.j}:$i:$j:${c._state.seq}';
      if (key == _copyKey) return;
      final b = a.base!;
      final hs = Blueprint.heightsIn(_planPiecesOf(b.id), k.i, k.j, i, j);
      const cell = BuildGrid.cell;
      final lo = hs?.lo ?? k.h, top = hs?.top ?? k.h + 0.3;
      final box = PlanMeshes.selectionBox(
        vm.Vector3(math.min(k.i, i) * cell, lo, math.min(k.j, j) * cell),
        vm.Vector3((math.max(k.i, i) + 1) * cell, top,
            (math.max(k.j, j) + 1) * cell),
        bar: 0.02,
      );
      view.setPlanMesh(
          'caja-copia', PlanMeshes.moved(box, PlanMeshes.frameMatrix(b.frame)),
          look: PlanLook.copyBox);
    } else if (_copyKey != null) {
      view.setPlanMesh('caja-copia', null);
    }
    _copyKey = key;
  }

  static PieceRecord _planRecord(int base, PlanPiece p) => PieceRecord(
        id: 0,
        base: base,
        type: p.type,
        x: p.x,
        z: p.z,
        h: p.h,
        yaw: p.yaw,
        author: '',
        born: 0,
      );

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
        mask: PillarDepth.applies(def.id)
            ? _depthMask(a.place, _groundH(a.frame, a.place.x, a.place.z))
            : 0,
      );

  String _hint(_HammerAim? a) {
    if (selecting && plan == null) {
      final n = selected.length;
      final what = n == 0
          ? 'Clic  Elegir  ·  Arrastrar  Caja  ·  Ctrl+clic  Agregar  ·  '
              'Doble clic  Obra entera'
          : '$n ${n == 1 ? 'pieza' : 'piezas'}  ·  Ctrl+C  Copiar  ·  '
              'M  Mover  ·  Ctrl+S  Guardar  ·  Supr  Desarmar  ·  '
              'Esc  Soltar';
      final paste = clipboard == null ? '' : '  ·  Ctrl+V  Pegar';
      return '$what$paste  ·  V  Construir';
    }
    if (_corner != null) {
      return 'Ctrl+C  Otra esquina: guarda el plano  ·  Clic der.  Cancelar';
    }
    if (painting && _drag != null) {
      final n = _dragCount + 1;
      return '${a?.why ?? 'Arrastra la mirada para seguir'}  ·  '
          '$n ${n == 1 ? 'puesta' : 'puestas'}  ·  Suelta para terminar';
    }
    final pd = a?.pending;
    if (pd != null) {
      final name = Pieces.of(pd.piece.type)!.name.toLowerCase();
      final cost = Blueprint.costOf(pd.scaffold.pending.values);
      return '${a!.why ?? 'Clic  Construir $name'}  ·  '
          '${c.missingText(cost, pd.scaffold.base)}  ·  Enter  Todo'
          '  ·  Clic der.  Quitar esta  ·  Supr  Quitar andamio'
          '  ·  Shift  Atravesar';
    }
    if (plan != null) {
      final what = a == null
          ? 'Mira hacia tierra firme'
          : a.why ?? 'Clic  Proyectar ${plan!.name}';
      return '$what  ·  R  Girar'
          '  ·  Clic der.  Soltar  ·  Q  Piezas';
    }
    final mode = grid ? 'G  Grilla' : 'G  Libre';
    final name = def.name.toLowerCase();
    final what = a == null
        ? 'Apunta donde construir'
        : (a.why ?? 'Clic  Colocar $name');
    final site = a == null || a.why != null || c.siteHint == null
        ? null
        : c.siteHint!(def, a.frame.toWorld(a.place.x, a.place.z, a.place.h));
    final gives = site == null ? '' : '$site  ·  ';
    final undo = c._state.undoTarget() == null ? '' : '  ·  Ctrl+Z  Deshacer';
    final off = a?.piece != null ? '  ·  Clic der.  Desarmar' : '';
    final wall = a?.piece != null && WallHoles.canHole(a!.piece!.type)
        ? '  ·  X  Hueco  ·  Shift+X  Vidrio'
        : '';
    // B a la vista (pedido del dueño, 2026-12-18): cerca de una fogata.
    final free = c.fireNear != null ? '  ·  B  Cámara libre' : '';
    final turn = grid && BuildDrag.isPost(def)
        ? (_under ? 'R  Poner encima' : 'R  Poner debajo')
        : 'R  Girar';
    final hold = grid && BuildDrag.works(def)
        ? '  ·  Mantén y arrastra  Seguir'
        : '';
    return '$gives$what$hold$off$wall  ·  Q  Piezas  ·  $turn  ·  $mode$undo'
        '  ·  V  Elegir$free';
  }

  /// Un poste que va debajo del piso que se mira (R).
  bool get _under =>
      grid && BuildDrag.isPost(def) && GridSnap.quarter(rotate).isOdd;

  // ── Apuntar ───────────────────────────────────────────────────────

  _HammerAim? _aimNow() {
    // A pie, el plano va delante del viajero, no donde pega el rayo
    // (§9.2): así nunca apareces dentro y se ve igual en 3.ª persona.
    final bp0 = plan;
    if (bp0 != null && !c.active.value) return _aimPlanAhead(bp0);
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
    // Las pendientes de los andamios (§9.2): se apuntan como piezas.
    // Con un plano en la mano o con Mayús, el martillo los atraviesa.
    ({Scaffold scaffold, int index, PlanPiece piece})? pend;
    final throughScaffolds =
        plan != null || HardwareKeyboard.instance.isShiftPressed;
    for (final sc in throughScaffolds
        ? const <Scaffold>[]
        : c._state.scaffolds.values) {
      final b = c._state.bases[sc.base];
      if (b == null) continue;
      final r = c._state.radiusOf(b.id) + far + 1;
      if (b.center.distanceToSquared(eye) > r * r) continue;
      for (final e in sc.pending.entries) {
        final h = _rayBox(b, _planRecord(b.id, e.value), eye, dir, best);
        if (h != null) {
          best = h.$1;
          hitN = h.$2;
          hitP = null;
          hitB = b;
          pend = (scaffold: sc, index: e.key, piece: e.value);
        }
      }
    }
    if (pend != null) return _aimPending(pend);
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
    final pieceFirst =
        (hitP != null || pend != null) && (ground == null || best <= t);
    final at = pieceFirst ? eye + dir * best : ground;
    if (at == null) return null;

    // El marco: el de la pieza, la base que contiene el punto o uno nuevo.
    // Sin zonas (`construccion_v3.md` §6): la obra con una pieza cerca;
    // si el punto ya cae más allá de lo que alcanza su grilla, otra nueva.
    // Los troncos siguen a la balsa que tengan al lado; lo demás, desde la
    // orilla, no se pega a ella (`balsa_y_viento.md` §2).
    final logs = def.id == Pieces.balsaTroncos;
    var base = pieceFirst
        ? hitB
        : c._state.baseAt(at,
            where: (b) => RaftRules.isRaft(b.carrier) == logs);
    if (!pieceFirst &&
        base != null &&
        base.center.distanceTo(at) > BaseRules.maxSpan - 1) {
      base = null;
    }
    final frame = base?.frame ?? BaseFrame(at.clone(), at.normalized())
      ..afloat = base?.frame.afloat ?? logs;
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
    final bp = plan;
    if (bp != null) {
      // Vista de obra: centrado en la celda que se mira.
      final floor = Pieces.of(Pieces.suelo)!;
      final p =
          BuildGrid.place(floor, aimed, 0, grid: true, groundAt: groundAt);
      const cell = BuildGrid.cell;
      final (w, d) = bp.sizeTurned(planTurn);
      return _aimPlan(bp, base, frame, ((p.x / cell).floor() - w ~/ 2) * cell,
          ((p.z / cell).floor() - d ~/ 2) * cell, at,
          on: pieceFirst ? p.level : null);
    }
    var place = BuildGrid.place(def, aimed, rotate,
        grid: grid, groundAt: groundAt);
    // Los troncos van siempre a flor de agua y en su celda.
    if (logs) {
      final next = base == null ? null : _nextLog(base, eye, dir);
      place = BuildGrid.place(
          def, (x: next?.$1 ?? l.x, h: 0, z: next?.$2 ?? l.z, nx: nx, ny: 0, nz: nz, ground: true), 0,
          grid: true, groundAt: groundAt);
    }
    // Un poste no se gira: R lo pasa debajo del piso que se mira (§13).
    if (_under && pieceFirst && ny > 0.5 && hitP!.def.snap == Snap.cell) {
      place = (
        x: place.x,
        z: place.z,
        h: place.h - BuildGrid.level,
        yaw: place.yaw,
        level: place.level - 1,
        slot: BuildGrid.slotOf(
            def, place.x, place.z, place.yaw, place.level - 1),
        free: false,
      );
    }
    // Ocupado (con grilla): prueba arriba (mirar una pared la apila).
    if (base != null && !logs) place = c._state.freeAbove(base.id, def, place);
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
      if (logs) {
        final d = foundAt.normalized();
        final deep = world.waterRadius(d, world.time) - world.floorRadius(d);
        if (!world.isWater(d) || deep < RaftRules.minDepth) {
          why ??= RaftRules.needsWater;
        }
      } else if (def.category == PieceCategory.raft) {
        why ??= RaftRules.offDeck;
      }
    }
    if (base != null) {
      final reemplaza = def.isPath ? _pathAt(base.id, place) : null;
      why ??= c._state.placementProblem(
          base.id, def.id, place.x, place.z, place.yaw,
          h: place.h, free: place.free, replacing: reemplaza?.id);
    }
    why ??= c.siteGuard?.call(def, frame.toWorld(place.x, place.z, place.h));
    // Apoyo (`construccion_v3.md` §4): lo que flota va rojo; al borde del
    // voladizo, ámbar.
    final support = c._state.supportValue(
        base?.id,
        PieceRecord(id: -1, base: base?.id ?? -1, type: def.id, x: place.x,
            z: place.z, h: place.h, yaw: place.yaw, author: '', born: 0,
            free: place.free,
            mask: _depthMask(place, groundAt(place.x, place.z))),
        ground: groundAt);
    if (support != null && support <= BuildSupport.eps) {
      why ??= BuildState.noSupport;
    }
    final weak =
        support != null && BuildState.weakSupport(def.id, support);
    final pay = BuildState.planPayment(def.cost, c.inventory,
        base == null ? const [] : c._state.chestsOf(base.id));
    if (why == null && pay == null) why = 'Te faltan materiales';
    return _HammerAim(
      base: base,
      frame: frame,
      place: place,
      why: why,
      tilt: tilt,
      piece: pieceFirst ? hitP : null,
      foundAt: foundAt,
      weak: weak,
      hit: pieceFirst ? at.clone() : null,
      point: at.clone(),
    );
  }

  /// Dónde sigue la balsa [b] mirando desde [eye] hacia [dir]: la celda del
  /// plano de la cubierta que se mira o, si ya tiene troncos, la primera
  /// libre en esa dirección (`balsa_y_viento.md` §2). null: ninguna pegada.
  (double, double)? _nextLog(BuildBase b, vm.Vector3 eye, vm.Vector3 dir) {
    final f = b.frame, up = dir.dot(b.frame.up);
    final e = f.toLocal(eye);
    if (up > -0.02 || e.h < 0.1) return null;
    final t = math.min(reach, (e.h - 0.05) / -up);
    final dx = dir.dot(f.east), dz = dir.dot(f.north);
    final flat = math.sqrt(dx * dx + dz * dz);
    final pieces = c._state.piecesOf(b.id).toList();
    final has = RaftRules.logsOf(pieces);
    for (var k = 0; k <= 12; k++) {
      final far = k * BuildGrid.cell / 4;
      final x = e.x + dx * t + (flat < 1e-6 ? 0 : dx / flat * far);
      final z = e.z + dz * t + (flat < 1e-6 ? 0 : dz / flat * far);
      if (has.contains(RaftRules.cellOf(x, z))) continue;
      return RaftRules.placeProblem(pieces, def, x, z) == null ? (x, z) : null;
    }
    return null;
  }

  /// Mirando una pendiente de andamio: construirla (§9.2).
  _HammerAim _aimPending(
      ({Scaffold scaffold, int index, PlanPiece piece}) pd) {
    final b = c._state.bases[pd.scaffold.base]!;
    final p = pd.piece;
    var why = c._state.placementProblem(b.id, p.type, p.x, p.z, p.yaw, h: p.h);
    if (why == null &&
        BuildState.planPayment(Pieces.of(p.type)!.cost, c.inventory,
                c._state.chestsOf(b.id)) ==
            null) {
      why = 'Te faltan materiales';
    }
    return _HammerAim(
      base: b,
      frame: b.frame,
      place: (
        x: p.x,
        z: p.z,
        h: p.h,
        yaw: p.yaw,
        level: BuildGrid.levelOf(p.h + 0.01),
        slot: null,
        free: false,
      ),
      why: why,
      tilt: null,
      piece: null,
      foundAt: null,
      pending: pd,
    );
  }

  /// Con un plano a pie (§9.2): delante del viajero, con el borde cercano
  /// a `PlanAnchor.gap`, en la grilla de la obra donde cae su centro.
  _HammerAim? _aimPlanAhead(Blueprint bp) {
    final me = _meOverride ?? c._pos;
    final up = me.normalized();
    final f = _aheadOverride?.clone() ?? c._cameraForward();
    f.sub(up * f.dot(up));
    if (f.length2 > 1e-6) {
      _ahead = f.normalized();
    }
    final ahead = _ahead;
    if (ahead == null) return null;
    const cell = BuildGrid.cell;
    final (w, d) = bp.sizeTurned(planTurn);
    final here = BaseFrame(me.clone(), up);
    final (cx, cz) = PlanAnchor.center(
        w, d, 0, 0, ahead.dot(here.east), ahead.dot(here.north));
    final dir = here.toWorld(cx, cz).normalized();
    final at = dir * c.game.flightWorld.surfaceRadius(dir);
    final half = math.sqrt(w * w + d * d) * cell / 2;
    final base = c._state.baseAt(at, extra: half);
    final frame = base?.frame ?? BaseFrame(at.clone(), dir);
    double ox, oz;
    if (base != null) {
      final p = frame.toLocal(me);
      (ox, oz) = PlanAnchor.corner(w, d, p.x, p.z, ahead.dot(frame.east),
          ahead.dot(frame.north));
    } else {
      // Obra nueva: su centro bajo el del plano, en su grilla.
      (ox, oz) = (-(w ~/ 2) * cell, -(d ~/ 2) * cell);
    }
    return _aimPlan(bp, base, frame, ox, oz, at);
  }

  /// Con un plano: dónde cae entero con la esquina en (ox, oz), asentado
  /// en el terreno y probado contra lo que hay (§9.2). [on]: el nivel de
  /// la pieza que se mira (una copia se puede poner encima).
  _HammerAim _aimPlan(Blueprint bp, BuildBase? base, BaseFrame frame,
      double ox, double oz, vm.Vector3 at, {int? on}) {
    const cell = BuildGrid.cell;
    final (w, d) = bp.sizeTurned(planTurn);
    // Fuera de toda obra el marco sigue al punto: se rehace cada 0,2 u.
    final where = base != null
        ? '${base.id}:$ox:$oz'
        : '${(at.x / 0.2).round()}:${(at.y / 0.2).round()}:'
            '${(at.z / 0.2).round()}';
    final key = '${bp.id}:$planTurn:$where:$on:${c._state.seq}:'
        '${c._state.scaffolds.length}';
    if (key != _fitKey || _fit == null) {
      _fitKey = key;
      double groundAt(double x, double z) => _groundH(frame, x, z);
      final there = base == null
          ? const <PieceRecord>[]
          : c._state.piecesOf(base.id).toList();
      List<({int index, String why})> clashesOf(PlanSeat s) => base == null
          ? const []
          : c._state.planClashes(base.id, s.pieces);
      PlanSeat? pick;
      if (bp.exact) {
        // Igual al original: en el nivel del suelo (o de lo que se mira) o
        // el de arriba, el primero que se apoya y no choca.
        final first =
            on ?? PlanSeat.exactLevel(bp, planTurn, ox, oz, groundAt);
        for (final level in [first, first + 1]) {
          final s = PlanSeat.exact(bp, planTurn, ox, oz, level, groundAt);
          pick ??= s;
          if (PlanSeat.holds(s, groundAt, existing: there) &&
              clashesOf(s).isEmpty) {
            pick = s;
            break;
          }
        }
      }
      final seat = pick ?? PlanSeat.seat(bp, planTurn, ox, oz, groundAt);
      // ¿Alguna celda de la huella sobre el agua?
      final world = c.game.flightWorld;
      var wet = false;
      for (var j = 0; j < d && !wet; j++) {
        for (var i = 0; i < w && !wet; i++) {
          final p = frame.toWorld(ox + (i + 0.5) * cell, oz + (j + 0.5) * cell);
          wet = world.isWater(p.normalized());
        }
      }
      // Apoyo (`construccion_v3.md` §4): el plano entero, con lo que ya
      // hay en la obra; lo que quedaría en el aire no se proyecta.
      // Una copia solo tiene que apoyarse en algo (§7).
      final looseRecs =
          bp.exact && PlanSeat.holds(seat, groundAt, existing: there)
              ? const <PieceRecord>[]
              : PlanSeat.looseOf(seat, groundAt,
                  base: base?.id ?? -1, existing: there);
      final loose = looseRecs.length;
      // Para el diagnóstico de la prueba: cada suelta con el suelo del
      // juego y el del terreno sin voxels (`TerrainSampler`).
      final sampler = c.game.flightWorld.sampler;
      double natural(double x, double z) {
        final d = frame.toWorld(x, z).normalized();
        final e = sampler.elevation(d.x, d.y, d.z);
        final r = sampler.config.radius + e * sampler.config.maxElevation;
        return frame.toLocal(d * r).h;
      }

      final looseWhat = [
        for (final r in looseRecs.take(12))
          '${r.type} x ${r.x.toStringAsFixed(2)} z ${r.z.toStringAsFixed(2)} '
              'pie ${r.h.toStringAsFixed(2)} suelo '
              '${groundAt(r.x, r.z).toStringAsFixed(2)} (sin voxels '
              '${natural(r.x, r.z).toStringAsFixed(2)})',
      ];
      _fit = (
        loose: loose,
        looseWhat: looseWhat,
        seat: seat,
        clashes: clashesOf(seat),
        ox: ox,
        oz: oz,
        w: w,
        d: d,
        frame: frame,
        at: at.clone(),
        wet: wet,
      );
    }
    final fit = _fit!;
    String? why;
    vm.Vector3? foundAt;
    if (fit.wet) why = 'Hay agua: busca tierra firme';
    if (base == null) {
      foundAt = fit.at;
      why ??= c._state.foundProblem(fit.at);
    }
    why ??= fit.seat.why;
    if (why == null && bp.exact && fit.loose > 0) {
      why = 'Sin apoyo: tiene que tocar el suelo u otra pieza';
    }
    if (why == null && fit.loose > 0) {
      why = fit.loose == 1
          ? 'Sin apoyo: 1 pieza quedaría en el aire'
          : 'Sin apoyo: ${fit.loose} piezas quedarían en el aire';
    }
    if (why == null && fit.clashes.isNotEmpty) {
      final n = fit.clashes.length;
      why = n == 1 ? fit.clashes.first.why : '${fit.clashes.first.why} ($n)';
    }
    final h = fit.seat.level * BuildGrid.level;
    return _HammerAim(
      base: base,
      frame: base?.frame ?? fit.frame,
      place: (
        x: ox,
        z: oz,
        h: h,
        yaw: 0,
        level: fit.seat.level,
        slot: null,
        free: false,
      ),
      why: why,
      tilt: null,
      piece: null,
      foundAt: foundAt,
      plan: fit.seat.pieces,
      planMasks: fit.seat.masks,
    );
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
    if (f.afloat) return 0;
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
          vm.Vector3 dir, double maxT) =>
      PieceRecords.rayHit(b, p, eye, dir, maxT);

  // ── Acciones ──────────────────────────────────────────────────────

  /// Clic izquierdo: coloca y empieza a pintar.
  bool primary() {
    if (!live) return false;
    if (selecting && plan == null) return _selectClick();
    final a = aim;
    release();
    painting = true;
    _paintT = 0;
    if (a == null) {
      if (plan != null) c.camp.say('Mira hacia tierra firme');
      return true;
    }
    if (!a.ok) {
      // Clic en una igual ya puesta: se sigue desde ella.
      final b = a.base;
      if (grid && b != null && plan == null && a.pending == null &&
          BuildDrag.works(def)) {
        for (final p in c._state.piecesOf(b.id)) {
          if (p.type == def.id && p.slot != null && p.slot == a.place.slot) {
            _startDrag(b, _placeOf(p));
            return true;
          }
        }
      }
      c.camp.say(a.why ?? 'Aquí no se puede');
      return true;
    }
    if (a.plan != null) {
      _project(a);
    } else if (a.pending != null) {
      _buildPending(a);
    } else if (_place(a) && grid && !a.place.free && BuildDrag.works(def)) {
      // Mantener el clic sigue la obra desde esta pieza.
      if (a.base case final b?) {
        _startDrag(b, a.place);
      } else {
        _dragSeed = a.foundAt;
      }
    }
    return true;
  }

  /// Proyecta el plano como andamio (sin costo, §9.2).
  void _project(_HammerAim a) {
    final b = a.base, bp = plan!;
    c._request({
      'k': 'proyectar',
      'b': ?b?.id,
      if (b == null)
        'fb': {
          'c': buildVecJson(a.foundAt!),
          'u': buildVecJson(a.foundAt!.normalized()),
        },
      'nombre': bp.name,
      'p': [
        for (final (i, p) in a.plan!.indexed)
          Scaffold.row(p, a.planMasks[i] ?? bp.masks[i] ?? 0),
      ],
    });
    painting = false;
    // Se suelta el plano (§9.2): su fantasma tapaba el andamio recién
    // puesto y el clic atravesaba las pendientes.
    plan = null;
    c.camp.say('Andamio listo: clic en cada pieza o Enter para todas');
    c.revision.value++;
  }

  void _buildPending(_HammerAim a) {
    final pd = a.pending!, p = pd.piece, b = a.base!;
    final plan = BuildState.planPayment(
        Pieces.of(p.type)!.cost, c.inventory, c._state.chestsOf(b.id));
    if (plan == null) return;
    _lastKey = a.key;
    _paintT = paintGap;
    c._request({
      'k': 'construir',
      'b': b.id,
      'a': [pd.scaffold.id, pd.index],
      'o': p.type,
      'x': p.x,
      'z': p.z,
      'h': p.h,
      'g': p.yaw,
      'inv': plan.inv,
      'cofres': {for (final e in plan.chests.entries) '${e.key}': e.value},
    });
    c.game.cameraKick(0.002, -0.012);
  }

  /// Enter: construye las pendientes que alcancen del andamio que se mira
  /// (o del más cercano en la obra), de abajo arriba, de un solo pago.
  bool buildAll({Scaffold? only}) {
    if (!live && only == null) return false;
    var sc = only ?? aim?.pending?.scaffold;
    if (sc == null) {
      final b = c._state.baseAt(c._pos, extra: 2);
      for (final s in c._state.scaffolds.values) {
        if (s.base == b?.id) sc = s;
      }
    }
    if (sc == null) return false;
    final chests = c._state.chestsOf(sc.base);
    final order = sc.pending.entries.toList()
      ..sort((x, y) => x.value.h.compareTo(y.value.h));
    final cost = <String, int>{};
    final picked = <int>[];
    for (final e in order) {
      final p = e.value;
      if (c._state.placementProblem(sc.base, p.type, p.x, p.z, p.yaw,
              h: p.h) !=
          null) {
        continue;
      }
      final more = {...cost};
      for (final k in Pieces.of(p.type)!.cost.entries) {
        more[k.key] = (more[k.key] ?? 0) + k.value;
      }
      if (BuildState.planPayment(more, c.inventory, chests) == null) continue;
      cost
        ..clear()
        ..addAll(more);
      picked.add(e.key);
    }
    // Lo que falta para terminarlo entero (antes de pagar, §9.2).
    final total = sc.pending.length;
    final missing =
        c.missingFor(Blueprint.costOf(sc.pending.values), base: sc.base);
    final missingText = missing.isEmpty
        ? ''
        : 'Faltan: ${[
            for (final e in missing.entries)
              '${e.value} ${Items.of(e.key).name.toLowerCase()}',
          ].join(', ')}';
    if (picked.isEmpty) {
      c.camp.say(missingText.isEmpty
          ? 'Nada del andamio cabe: algo está en el camino'
          : 'No alcanza para ninguna pieza · $missingText');
      return true;
    }
    final pay = BuildState.planPayment(cost, c.inventory, chests)!;
    c._request({
      'k': 'construir_todo',
      'i': sc.id,
      'x': picked,
      'inv': pay.inv,
      'cofres': {for (final e in pay.chests.entries) '${e.key}': e.value},
    });
    final left = total - picked.length;
    if (left == 0) {
      c.camp.say('¡${sc.name} ${Blueprint.builtWord(sc.name)}!');
    } else {
      // Las que no son por materiales es que algo está en el camino.
      final notes = [
        'Construidas ${picked.length} de $total',
        if (missingText.isNotEmpty) missingText else '$left no caben',
      ];
      c.camp.say(notes.join('  ·  '));
    }
    return true;
  }

  /// La base de la última obra de prueba.
  int? testBase;

  /// El andamio de la última obra de prueba (si queda, lo que no se pudo
  /// construir).
  int? testScaffold;

  /// La obra de prueba (§7.2) delante del viajero: se proyecta como un
  /// plano y se construye entera. El motivo si no se pudo, o null.
  String? buildTestYard() =>
      buildPlanAhead(ObraProbe.blueprint, search: true);

  /// El rumbo que tuvo que probar la última obra de prueba (0: el de la
  /// cámara; k: k × 45° a la izquierda).
  int lastHeading = 0;

  /// Rumbo forzado para el plano delante (la búsqueda de la prueba).
  vm.Vector3? _aheadOverride;

  /// Desde dónde se proyecta el plano delante (la prueba prueba otros
  /// lugares); null: el viajero.
  vm.Vector3? _meOverride;

  /// Lo que pasó en cada rumbo de la última búsqueda (diagnóstico de la
  /// prueba de obra).
  final List<String> searchLog = [];

  /// Proyecta [bp] delante del viajero, como con el plano en la mano, y lo
  /// construye entero con lo que alcance (la obra de prueba, §7.2, y la
  /// casa de `--prueba-obra`, §16). null si quedó proyectado; si no, por
  /// qué. Deja su base en [testBase].
  String? buildPlanAhead(Blueprint bp,
      {bool search = false,
      vm.Vector3? from,
      vm.Vector3? ahead,
      bool build = true}) {
    final turn = planTurn;
    planTurn = shotTurn;
    searchLog.clear();
    _meOverride = from;
    // Con [search] (la prueba de obra), si delante no se puede, prueba
    // los otros 7 rumbos de a 45°: el terreno de verdad suele tener
    // barrancos de un lado (`construccion_v3.md` §11).
    final me = from ?? c._pos;
    final up = me.normalized();
    final cam = (ahead ?? c._cameraForward()).clone();
    cam.sub(up * cam.dot(up));
    if (cam.length2 < 1e-6) cam.setFrom(BaseFrame(me, up).east);
    cam.normalize();
    final side = up.cross(cam)..normalize();
    _HammerAim? a;
    String? first;
    for (var k = 0; k < (search ? 8 : 1); k++) {
      final ang = k * math.pi / 4;
      _aheadOverride = k == 0 && !search
          ? null
          : cam * math.cos(ang) + side * math.sin(ang);
      final got = _aimPlanAhead(bp);
      // La prueba deja cada obra aparte: pegada a otra, el doble clic y la
      // copia las tomarían como una sola (§11).
      final near = search && got != null && got.why == null
          ? _nearOther(got)
          : null;
      if (got != null && got.why == null && near == null) {
        a = got;
        lastHeading = k;
        break;
      }
      if (near != null) {
        first ??= near;
        searchLog.add('rumbo +${k * 45}°: $near');
        continue;
      }
      first ??= got?.why ?? 'Mira hacia tierra firme';
      final fit = _fit;
      searchLog.add('rumbo +${k * 45}°: ${got?.why ?? 'sin tierra'}'
          '${fit != null && fit.loose > 0 ? '\n    ${fit.looseWhat.join('\n    ')}' : ''}');
    }
    _aheadOverride = null;
    _meOverride = null;
    planTurn = turn;
    if (a == null) return first;
    final before = c._state.scaffolds.keys.toSet();
    plan = bp;
    _project(a);
    Scaffold? sc;
    for (final e in c._state.scaffolds.entries) {
      if (!before.contains(e.key)) sc = e.value;
    }
    if (sc == null) return 'No se pudo proyectar';
    testBase = sc.base;
    testScaffold = sc.id;
    if (build) buildAll(only: sc);
    return null;
  }

  /// Construye la pendiente [index] del andamio de la obra de prueba.
  void buildIndex(int index) {
    final sc = c._state.scaffolds[testScaffold], p = sc?.pending[index];
    if (sc == null || p == null) return;
    final pay = BuildState.planPayment(
        Pieces.of(p.type)!.cost, c.inventory, c._state.chestsOf(sc.base));
    if (pay == null) return;
    c._request({
      'k': 'construir',
      'b': sc.base,
      'a': [sc.id, index],
      'o': p.type,
      'x': p.x,
      'z': p.z,
      'h': p.h,
      'g': p.yaw,
      'inv': pay.inv,
      'cofres': {for (final e in pay.chests.entries) '${e.key}': e.value},
    });
    c.game.cameraKick(0.002, -0.012);
  }

  /// Lo que la prueba considera pegado: a menos de esto de otra pieza.
  static const apart = 1.2;

  /// Si el plano de [a] cae a menos de [apart] u (de costado) de una pieza
  /// que ya está en su obra, cuál; si no, null.
  String? _nearOther(_HammerAim a) {
    final b = a.base, plan = a.plan;
    if (b == null || plan == null) return null;
    for (final q in c._state.pieces.values) {
      if (q.base != b.id) continue;
      for (final p in plan) {
        final dx = p.x - q.x, dz = p.z - q.z;
        if (dx * dx + dz * dz < apart * apart) {
          return 'Pegado a otra obra (${Pieces.of(q.type)?.name ?? q.type} '
              'en x ${q.x.toStringAsFixed(2)} z ${q.z.toStringAsFixed(2)})';
        }
      }
    }
    return null;
  }

  /// Ctrl + C (§9.3): primera esquina y luego la otra; guarda el plano.
  bool copyCorner() {
    final a = aim;
    if (!live || a == null || a.base == null) return false;
    final b = a.base!;
    final h = a.piece?.h ?? a.place.h;
    final (i, j) = _cellOf(a);
    final first = _corner;
    if (first == null || first.base != b.id) {
      _corner = (base: b.id, i: i, j: j, h: h);
      c.camp.say('Ctrl+C en la otra esquina para guardar el plano');
      return true;
    }
    _corner = null;
    // La altura: todo lo que hay en la huella, apuntes donde apuntes.
    final all = _planPiecesOf(b.id);
    final hs = Blueprint.heightsIn(all, first.i, first.j, i, j);
    final n = c.myPlans.length + 1;
    final bp = hs == null
        ? null
        : Blueprint.capture(
            'propio_${DateTime.now().millisecondsSinceEpoch}',
            'Plano $n',
            all,
            i0: first.i,
            j0: first.j,
            i1: i,
            j1: j,
            lo: hs.lo,
            hi: hs.hi,
            masks: [for (final p in c._state.piecesOf(b.id)) p.mask],
          );
    if (bp == null) {
      c.camp.say('No hay piezas en esa caja');
      return true;
    }
    c.addPlan(bp);
    return true;
  }

  void release() {
    painting = false;
    _drag = null;
    _dragSeed = null;
    _dragCount = 0;
  }

  bool _place(_HammerAim a, {bool quiet = false}) {
    final b = a.base;
    final plan = BuildState.planPayment(def.cost, c.inventory,
        b == null ? const [] : c._state.chestsOf(b.id));
    if (plan == null) {
      if (!quiet) c.camp.say('Te faltan materiales');
      return false;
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
          if (def.id == Pieces.balsaTroncos) 'balsa': true,
        },
      'o': def.id,
      'x': a.place.x,
      'z': a.place.z,
      'h': a.place.h,
      'g': a.place.yaw,
      // El último tramo de un poste toca el terreno (§2.1 v3).
      if (PillarDepth.applies(def.id))
        'm': _depthMask(
            a.place, _groundH(a.frame, a.place.x, a.place.z)),
      if (a.place.free) 'l': true,
      if (a.tilt != null) 'n': [a.tilt!.$1, a.tilt!.$2],
      'reemplaza': ?replace?.id,
      'inv': plan.inv,
      'cofres': {for (final e in plan.chests.entries) '${e.key}': e.value},
    });
    c.game.cameraKick(0.002, -0.012);
    return true;
  }

  // ── Selección (`construccion_v3.md` §7) ────────────────────────────

  /// La herramienta «seleccionar» (V).
  bool selecting = false;

  /// Las piezas elegidas (de una sola obra).
  final Set<int> selected = {};

  /// Lo último copiado (Ctrl+C con selección o M), para Ctrl+V.
  Blueprint? clipboard;

  int? _lastClickId;
  double _lastClickAt = -10;
  String? _selKey;

  /// V: elegir o construir.
  void toggleSelect() {
    selecting = !selecting;
    plan = null;
    c.camp.say(selecting
        ? 'Seleccionar: clic elige, Ctrl+clic agrega, doble clic la obra '
            'entera'
        : 'Construir');
    c.revision.value++;
  }

  /// La caja arrastrada (§7): desde dónde (base y punto local) y hasta
  /// dónde llega ahora.
  ({int base, double x, double z, double h})? _dragFrom;
  ({double x, double z, double h})? _dragTo;
  String? _dragKey;

  bool _selectClick() {
    // Se decide al soltar: si se arrastró, es una caja; si no, un clic.
    final a = aim;
    final b = a?.base, at = a?.point;
    if (b != null && at != null) {
      final l = b.frame.toLocal(at);
      _dragFrom = (base: b.id, x: l.x, z: l.z, h: l.h);
      _dragTo = (x: l.x, z: l.z, h: l.h);
    } else {
      _dragFrom = null;
      _dragTo = null;
    }
    _pressPiece = a?.piece;
    return true;
  }

  PieceRecord? _pressPiece;

  /// Mientras se mantiene el clic eligiendo: la caja sigue a la mira.
  void _dragFrame(BuildingView view) {
    final from = _dragFrom, a = aim;
    String? key;
    if (from != null && a != null && a.point != null) {
      final b = c._state.bases[from.base];
      if (b != null) {
        final l = b.frame.toLocal(a.point!);
        _dragTo = (x: l.x, z: l.z, h: l.h);
        final dx = (l.x - from.x).abs(), dz = (l.z - from.z).abs();
        if (dx > 0.3 || dz > 0.3) {
          key = '${(l.x / 0.1).round()}:${(l.z / 0.1).round()}';
          if (key != _dragKey) {
            final lo = math.min(from.h, l.h) - 0.3;
            final box = PlanMeshes.selectionBox(
              vm.Vector3(math.min(from.x, l.x), lo, math.min(from.z, l.z)),
              vm.Vector3(math.max(from.x, l.x), lo + 3.5,
                  math.max(from.z, l.z)),
              bar: 0.03,
            );
            view.setPlanMesh('caja-elegir',
                PlanMeshes.moved(box, PlanMeshes.frameMatrix(b.frame)),
                look: PlanLook.copyBox);
          }
        }
      }
    }
    if (key == null && _dragKey != null) view.setPlanMesh('caja-elegir', null);
    _dragKey = key;
  }

  /// Soltar el clic eligiendo: caja (si se arrastró) o clic.
  void selectRelease() {
    if (!selecting) return;
    final from = _dragFrom, to = _dragTo;
    final press = _pressPiece;
    _dragFrom = null;
    _dragTo = null;
    _pressPiece = null;
    if (from == null && press == null) {
      _clickSelect(null);
      return;
    }
    if (from != null &&
        to != null &&
        ((to.x - from.x).abs() > 0.3 || (to.z - from.z).abs() > 0.3)) {
      // Lo que cae en la caja (vista desde arriba, todos los niveles).
      final inBox =
          c._state.piecesInBox(from.base, from.x, from.z, to.x, to.z);
      final ctrl = HardwareKeyboard.instance.isControlPressed;
      final same = selected.isEmpty ||
          c._state.pieces[selected.first]?.base == from.base;
      _setSelection(ctrl && same ? {...selected, ...inBox} : inBox);
      c.camp.say('${inBox.length} piezas en la caja');
      return;
    }
    _clickSelect(press);
  }

  void _clickSelect(PieceRecord? p) {
    final ctrl = HardwareKeyboard.instance.isControlPressed;
    if (p == null) {
      if (!ctrl && selected.isNotEmpty) _setSelection(const {});
      return;
    }
    // De una sola obra: lo de otra base empieza de nuevo.
    final other = selected.isNotEmpty &&
        c._state.pieces[selected.first]?.base != p.base;
    final now = c._clock;
    final twice = _lastClickId == p.id && now - _lastClickAt < 0.4;
    _lastClickId = p.id;
    _lastClickAt = now;
    if (twice) {
      final sup = c._state.supportOf(p.base);
      _setSelection(sup?.connected(p.id) ?? {p.id});
      _lastClickId = null;
    } else if (ctrl && !other) {
      final next = {...selected};
      if (!next.remove(p.id)) next.add(p.id);
      _setSelection(next);
    } else {
      _setSelection({p.id});
    }
  }

  void _setSelection(Set<int> ids) {
    final changed = {...selected, ...ids};
    selected
      ..clear()
      ..addAll(ids);
    c._refreshPieces(changed);
  }

  /// Esc: suelta la selección. true si había.
  bool clearSelection() {
    if (selected.isEmpty) return false;
    _setSelection(const {});
    return true;
  }

  List<PieceRecord> _selectedPieces() => [
        for (final id in selected) ?c._state.pieces[id],
      ];

  Blueprint? _selectionPlan(String id, String name) =>
      Blueprint.fromPieces(id, name, [
        for (final p in _selectedPieces())
          ((type: p.type, x: p.x, z: p.z, h: p.h, yaw: p.yaw), p.mask),
      ]);

  /// Ctrl+C con selección: el plano en la mano (y para Ctrl+V).
  bool copySelection() {
    final bp = _selectionPlan('copia', 'Copia');
    if (bp == null) return false;
    clipboard = bp;
    plan = bp;
    planTurn = 0;
    c.camp.say('Copiaste ${bp.pieces.length} piezas: clic proyecta, R gira');
    c.revision.value++;
    return true;
  }

  /// Ctrl+V: lo copiado, otra vez en la mano.
  bool paste() {
    final bp = clipboard;
    if (!live || bp == null) return false;
    plan = bp;
    c.camp.say('Pegar: clic proyecta, R gira, clic der. suelta');
    c.revision.value++;
    return true;
  }

  /// Ctrl+S: guarda la selección como plano propio.
  bool saveSelection() {
    final bp = _selectionPlan('propio_${DateTime.now().millisecondsSinceEpoch}',
        'Plano ${c.myPlans.length + 1}');
    if (bp == null) return false;
    c.addPlan(bp);
    return true;
  }

  /// M: copia, desarma lo elegido (devuelve todo) y deja el fantasma.
  bool moveSelection() {
    if (selected.isEmpty) return false;
    final bp = _selectionPlan('copia', 'Copia');
    if (bp == null) return false;
    final left = _dismantleSelection();
    if (left > 0) {
      c.camp.say('No se pudo mover: $left piezas no se desarman');
      return true;
    }
    clipboard = bp;
    plan = bp;
    planTurn = 0;
    c.camp.say('Moviendo ${bp.pieces.length} piezas: clic proyecta');
    c.revision.value++;
    return true;
  }

  /// Supr con selección: la desarma de arriba hacia abajo.
  bool deleteSelection() {
    if (selected.isEmpty) return false;
    final n = selected.length;
    final left = _dismantleSelection();
    c.camp.say(left == 0
        ? 'Desarmaste $n piezas'
        : 'Desarmaste ${n - left}; $left no se pueden quitar');
    return true;
  }

  /// Desarma lo elegido, de arriba hacia abajo y en varias vueltas (lo
  /// que sostiene a otra elegida sale después). Devuelve cuántas quedan.
  int _dismantleSelection() {
    var todo = _selectedPieces()..sort((a, b) => b.h.compareTo(a.h));
    for (var pass = 0; pass < 6 && todo.isNotEmpty; pass++) {
      final next = <PieceRecord>[];
      for (final p in todo) {
        final why = c._state.dismantleGuard?.call(p) ??
            (!(c._state.chests[p.id]?.isEmpty ?? true)
                ? 'cofre'
                : c._state.removalProblem(p.id));
        if (why != null) {
          next.add(p);
          continue;
        }
        c._request({'k': 'desarmar', 'i': p.id});
        if (c._state.pieces.containsKey(p.id)) next.add(p);
      }
      if (next.length == todo.length) break;
      todo = next;
    }
    final gone = {
      for (final id in selected)
        if (!c._state.pieces.containsKey(id)) id,
    };
    _setSelection({...selected}..removeAll(gone));
    return selected.length;
  }

  /// El contorno de lo elegido (cajas, como las del plano).
  void _showSelection(BuildingView view) {
    selected.removeWhere((id) => !c._state.pieces.containsKey(id));
    final key = '${selected.length}:${c._state.revision}:'
        '${selected.isEmpty ? 0 : selected.reduce((a, b) => a ^ (b * 31))}';
    if (key == _selKey) return;
    _selKey = key;
    final parts = <MeshArrays>[];
    for (final p in _selectedPieces().take(300)) {
      final b = c._state.bases[p.base];
      if (b == null) continue;
      final box = PieceRecords.aimBox(p.def);
      parts.add(PlanMeshes.moved(PlanMeshes.selectionBox(box.$1, box.$2),
          PieceRecords.matrix(b, p)));
    }
    view.setPlanMesh('seleccion', parts.isEmpty ? null : PlanMeshes.join(parts),
        look: PlanLook.copyBox);
  }

  // ── Huecos en las paredes (`construccion_v3.md` §5) ────────────────

  /// Abrir (true) o cerrar (false) mientras se mantiene X; null: suelta.
  bool? _holePaint;
  bool _middleHeld = false;

  /// El último cuadro tocado al pintar (pieza:fila:columna).
  String? _holeLast;

  /// X (o clic medio): abre o cierra el cuadro de la pared que se mira;
  /// con [glass] (Mayús), le pone o le quita el vidrio a un hueco.
  bool hole({bool glass = false, bool middle = false}) {
    if (!live) return false;
    final a = aim;
    if (a == null) return false;
    _middleHeld = middle;
    _holePaint = null;
    _holeLast = null;
    return _holeAt(a, glass: glass);
  }

  String? _holeCellKey;

  /// La caja del cuadro de la pared que X abriría (§5 v3).
  void _showHoleCell(BuildingView view, _HammerAim? a) {
    final p = a?.piece, at = a?.hit, b = a?.base;
    String? key;
    MeshArrays? mesh;
    if (p != null && at != null && b != null && WallHoles.canHole(p.type)) {
      final f = b.frame;
      final d = at - f.toWorld(p.x, p.z, p.h);
      final s = p.def.scale;
      final cell = WallHoles.cellAt(
          p.type, d.dot(f.direction(p.yaw)) / s, d.dot(f.up) / s);
      if (cell != null) {
        key = '${p.id}:${p.mask}:${cell.$1}:${cell.$2}';
        if (key != _holeCellKey) {
          const cw = WallHoles.cellW, ch = WallHoles.cellH;
          final x0 = (-BaseRules.modelCell / 2 + cell.$2 * cw) * s;
          final y0 = cell.$1 * ch * s;
          mesh = PlanMeshes.moved(
              PlanMeshes.selectionBox(vm.Vector3(x0, y0, -0.04 * s),
                  vm.Vector3(x0 + cw * s, y0 + ch * s, 0.04 * s),
                  bar: 0.008, minHeight: 0, pad: 0.004),
              PieceRecords.matrix(b, p));
        }
      }
    }
    if (key == _holeCellKey) return;
    _holeCellKey = key;
    view.setPlanMesh('cuadro-hueco', mesh, look: PlanLook.copyBox);
  }

  /// Soltar el clic medio.
  void holeRelease() => _middleHeld = false;

  bool _holeAt(_HammerAim a, {bool glass = false, bool paint = false}) {
    final p = a.piece, at = a.hit, b = a.base;
    if (p == null || at == null || b == null) return false;
    if (!WallHoles.canHole(p.type)) {
      if (!paint) c.camp.say('Esa pieza no se abre: prueba en una pared');
      return !paint;
    }
    final f = b.frame;
    final foot = f.toWorld(p.x, p.z, p.h);
    final d = at - foot;
    final s = p.def.scale;
    final cell = WallHoles.cellAt(
        p.type, d.dot(f.direction(p.yaw)) / s, d.dot(f.up) / s);
    if (cell == null) return !paint;
    final (row, col) = cell;
    final key = '${p.id}:$row:$col';
    if (paint && key == _holeLast) return true;
    _holeLast = key;
    final bit = WallHoles.bit(row, col);
    final isOpen = WallHoles.holes(p.mask) & bit != 0;
    int to;
    if (glass) {
      if (!isOpen) {
        c.camp.say('Abre el hueco primero (X)');
        return true;
      }
      to = p.mask ^ (bit << 16);
    } else {
      final open = paint ? _holePaint! : !isOpen;
      if (!paint) _holePaint = open;
      if (open == isOpen) return true;
      // Cerrar quita también el vidrio.
      to = open ? p.mask | bit : p.mask & ~bit & ~(bit << 16);
    }
    final why = WallHoles.why(p.type, to);
    if (why != null) {
      if (!paint) c.camp.say(why);
      return true;
    }
    final cost = WallHoles.cost(p.type, p.mask, to);
    final pay =
        BuildState.planPayment(cost, c.inventory, c._state.chestsOf(b.id));
    if (pay == null) {
      if (!paint) {
        c.camp.say(glass ? 'Te falta vidrio' : 'Te faltan materiales');
      }
      return true;
    }
    c._request({
      'k': 'hueco',
      'p': p.id,
      'm': to,
      'inv': pay.inv,
      'cofres': {for (final e in pay.chests.entries) '${e.key}': e.value},
    });
    return true;
  }

  /// Clic derecho: desarma lo apuntado.
  bool secondary() {
    if (!live) return false;
    if (_corner != null) {
      _corner = null;
      c.camp.say('Esquina cancelada');
      return true;
    }
    if (plan != null) {
      plan = null;
      c.revision.value++;
      return true;
    }
    // Sobre un andamio, solo esa pendiente (Supr quita el entero, §9.2).
    final pd = aim?.pending;
    if (pd != null) {
      c._request(
          {'k': 'quitar_pendiente', 'i': pd.scaffold.id, 'x': pd.index});
      return true;
    }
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
    // Lo que sostiene a otras no se quita (`construccion_v3.md` §4).
    final holds = c._state.removalProblem(p.id);
    if (holds != null) {
      c.camp.say(holds);
      return true;
    }
    c._request({'k': 'desarmar', 'i': p.id});
    return true;
  }

  /// Supr: quita entero el andamio que se mira (§9.2).
  bool removeScaffold() {
    final pd = aim?.pending;
    if (!live || pd == null) return false;
    c._request({'k': 'quitar_andamio', 'i': pd.scaffold.id});
    c.camp.say('Quitaste el andamio de ${pd.scaffold.name}');
    return true;
  }

  /// F: copia la pieza apuntada (tipo y giro).
  bool pick() {
    final p = aim?.piece;
    if (!live || p == null) return false;
    plan = null;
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

  void turn(int dir) {
    if (plan != null) {
      planTurn = (planTurn + dir) % 4;
      return;
    }
    rotate += dir *
        (grid || def.snap == Snap.edge ? def.yawStep : BuildGrid.freeYawStep);
  }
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
