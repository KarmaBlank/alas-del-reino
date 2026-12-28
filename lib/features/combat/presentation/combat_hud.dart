import '../domain/mount_controls.dart';
import '../domain/mount_guard.dart';
import 'dart:math' as math;

import 'package:flutter/scheduler.dart' show Ticker;
import 'package:material_ui/material_ui.dart';

import '../../player/domain/hunger.dart';
import '../../../core/ui/hud_icon_image.dart';
import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../../inventory/presentation/icon_atlas.dart';

/// Una criatura en el HUD (`combate.md` v2).
class CombatUnit {
  const CombatUnit({
    required this.name,
    required this.hp,
    required this.posture,
    required this.level,
    this.broken = false,
    this.staggered = false,
    this.tired = false,
    this.onMe = false,
    this.statuses = '',
    this.hit = 0,
  });
  final String name, statuses;

  /// El último daño que le hiciste (en el último segundo), 0 si nada.
  final int hit;

  /// Aguante y postura, 0–1 (redondeados para no reconstruir de más).
  final double hp, posture;
  final int level;
  final bool broken, staggered, tired;

  /// Te está preparando un golpe a ti.
  final bool onMe;

  @override
  bool operator ==(Object other) =>
      other is CombatUnit &&
      other.name == name &&
      other.hp == hp &&
      other.posture == posture &&
      other.level == level &&
      other.broken == broken &&
      other.staggered == staggered &&
      other.tired == tired &&
      other.onMe == onMe &&
      other.statuses == statuses &&
      other.hit == hit;

  @override
  int get hashCode => Object.hash(
    name,
    hp,
    posture,
    level,
    broken,
    staggered,
    tired,
    onMe,
    statuses,
    hit,
  );
}

/// Lo que muestra el HUD del combate. Non-null en una pelea, tensando el
/// arco, cargando un fuerte o con la estamina sin llenar.
class CombatView {
  const CombatView({
    this.inFight = false,
    this.wild = const [],
    this.mine,
    this.charge = 0,
    this.stamina = 1,
    this.exhausted = false,
    this.arrows = -1,
    this.draw = 0,
    this.heavy = 0,
    this.hint = '',
    this.log = const [],
    this.mana = -1,
    this.spell = '',
    this.spellReady = true,
    this.hp = 1,
    this.mount = const [],
  });
  final bool inFight;

  /// Montado en pelea: qué hace cada tecla y su recarga (§9.1).
  final List<MountSlot> mount;

  /// Tu vida (0–1, §18.1).
  final double hp;
  final List<CombatUnit> wild;
  final CombatUnit? mine;

  /// Carga de la habilidad de tu criatura (1 = lista para Q).
  final double charge;

  /// Tu estamina (§4.1), la tensión del arco y la carga del fuerte (0–1).
  final double stamina, draw, heavy;

  /// Sin estamina: no atacas ni esquivas hasta que vuelva.
  final bool exhausted;

  /// Flechas que llevas, con el arco en la mano (−1 sin arco, §17.3).
  final int arrows;
  final String hint;
  final List<String> log;

  /// Tu maná (0–1; −1 no se muestra, §17.5).
  final double mana;

  /// El hechizo elegido con su costo ('' sin bastón ni varita) y si
  /// alcanza el maná (si no, gris).
  final String spell;
  final bool spellReady;

  @override
  bool operator ==(Object other) =>
      other is CombatView &&
      other.inFight == inFight &&
      other.mine == mine &&
      other.charge == charge &&
      other.stamina == stamina &&
      other.exhausted == exhausted &&
      other.arrows == arrows &&
      other.draw == draw &&
      other.heavy == heavy &&
      other.hint == hint &&
      other.mana == mana &&
      other.hp == hp &&
      other.spell == spell &&
      other.spellReady == spellReady &&
      _same(other.wild, wild) &&
      _same(other.mount, mount) &&
      _same(other.log, log);

  static bool _same<T>(List<T> a, List<T> b) {
    if (a.length != b.length) return false;
    for (var i = 0; i < a.length; i++) {
      if (a[i] != b[i]) return false;
    }
    return true;
  }

  @override
  int get hashCode =>
      Object.hash(inFight, charge, stamina, exhausted, arrows, draw, heavy, hint,
          mana, spell, spellReady, hp);
}

/// Las 3 casillas (§6): armadura, mano y complemento.
class GearView {
  const GearView({this.armor, this.hand, this.trinket});
  final String? armor, hand, trinket;

  @override
  bool operator ==(Object other) =>
      other is GearView &&
      other.armor == armor &&
      other.hand == hand &&
      other.trinket == trinket;

  @override
  int get hashCode => Object.hash(armor, hand, trinket);
}

/// Arriba al centro: las salvajes de la pelea (aguante y postura).
class CombatTimelineView extends StatelessWidget {
  const CombatTimelineView({super.key, required this.view});
  final ValueNotifier<CombatView?> view;

  @override
  Widget build(BuildContext context) => _Switch(view, (v, k) {
    // Una barra discreta, sin tarjeta (§18.1): la que te ataca o a la que
    // le pegaste; si no, la primera en pie.
    if (!v.inFight || v.wild.isEmpty) return const SizedBox.shrink();
    final up = v.wild.where((w) => !w.tired).toList();
    if (up.isEmpty) return const SizedBox.shrink();
    final u = up.firstWhere(
      (w) => w.onMe || w.hit > 0,
      orElse: () => up.first,
    );
    return SizedBox(
      width: 220 * k,
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Text(
            u.broken ? '${u.name} · Quebrada' : u.name,
            style: UiText.detail(k, color: Colors.white70).copyWith(
              shadows: const [Shadow(blurRadius: 3, color: Colors.black54)],
            ),
          ),
          SizedBox(height: 2 * k),
          _bar(u.hp, const Color(0xFFD9534F), k, height: 4),
          SizedBox(height: 2 * k),
          _bar(u.posture, u.broken ? UiColors.ember : Colors.white70, k, height: 2),
        ],
      ),
    );
  });
}

/// Abajo al centro: tu criatura y su carga (Q), el arco y el fuerte. Cambia como mucho 10 veces por segundo.
class CombatBottomView extends StatelessWidget {
  const CombatBottomView({super.key, required this.view});
  final ValueNotifier<CombatView?> view;

  @override
  Widget build(BuildContext context) => _Switch(view, _bottom);
}

/// Montado en pelea (§9.2): a la derecha, el aguante de la montura (con
/// aviso cuando se cansa) y una fila por tecla con su nombre entero y su
/// recarga. Cada tecla sale una vez.
class CombatMountView extends StatelessWidget {
  const CombatMountView({super.key, required this.view, this.gap = 0});
  final ValueNotifier<CombatView?> view;

  /// Espacio debajo del panel cuando se ve (en una columna con más cosas).
  final double gap;

  @override
  Widget build(BuildContext context) => _Switch(view, (v, k) {
        final panel = _mountPanel(v, k);
        if (gap <= 0 || panel is SizedBox) return panel;
        return Padding(padding: EdgeInsets.only(bottom: gap * k), child: panel);
      });
}

Widget _mountPanel(CombatView v, double k) {
  final m = v.mine;
  if (v.mount.isEmpty || m == null) return const SizedBox.shrink();
  final low = m.hp <= MountGuard.warnAt;
  return UiCard(
    padding: EdgeInsets.all(UiSpace.sm * k),
    child: ConstrainedBox(
      constraints: BoxConstraints(minWidth: 190 * k),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        mainAxisSize: MainAxisSize.min,
        children: [
          Text(
            '${m.name} · Nv ${m.level}',
            style: UiText.detail(k, color: UiColors.ink)
                .copyWith(fontWeight: FontWeight.w600),
          ),
          SizedBox(height: 2 * k),
          Text(
            low ? 'Aguante · ¡se cansa!' : 'Aguante',
            style: UiText.detail(k,
                color: low ? UiColors.ember : UiColors.inkMuted),
          ),
          SizedBox(height: 2 * k),
          SizedBox(
            width: 190 * k,
            child: _bar(m.hp, low ? UiColors.ember : UiColors.moss, k, height: 7),
          ),
          SizedBox(height: UiSpace.sm * k),
          for (final s in v.mount)
            Padding(
              padding: EdgeInsets.only(bottom: UiSpace.xs * k),
              child: Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  SizedBox(
                    width: 74 * k,
                    child: Align(
                      alignment: Alignment.centerLeft,
                      child: UiKey(s.key),
                    ),
                  ),
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      Text(
                        s.label,
                        softWrap: false,
                        style: UiText.detail(k,
                            color: s.ready >= 1
                                ? UiColors.ink
                                : UiColors.inkMuted),
                      ),
                      SizedBox(height: 2 * k),
                      _bar(s.ready,
                          s.ready >= 1 ? UiColors.moss : UiColors.goldInk, k,
                          height: 4, width: 110),
                    ],
                  ),
                ],
              ),
            ),
        ],
      ),
    ),
  );
}

/// A la izquierda: lo último que pasó.
class CombatLogView extends StatelessWidget {
  const CombatLogView({super.key, required this.view});
  final ValueNotifier<CombatView?> view;

  @override
  Widget build(BuildContext context) => _Switch(
    view,
    (v, k) => v.log.isEmpty
        ? const SizedBox.shrink()
        : UiCard(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              mainAxisSize: MainAxisSize.min,
              children: [
                for (final l in v.log) Text(l, style: UiText.detail(k)),
              ],
            ),
          ),
  );
}

/// Abajo a la izquierda: las 3 casillas de equipo, chicas (§6).
class GearSlotsView extends StatelessWidget {
  const GearSlotsView({super.key, required this.gear});
  final ValueNotifier<GearView> gear;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return ValueListenableBuilder<GearView>(
      valueListenable: gear,
      builder: (context, g, _) => Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          _slot(g.armor, 'Armadura', k, HudIcon.armadura),
          SizedBox(width: 4 * k),
          _slot(g.hand, 'Mano', k),
          SizedBox(width: 4 * k),
          _slot(g.trinket, 'Complemento', k, HudIcon.complemento),
        ],
      ),
    );
  }

  /// Vacía y llena se distinguen de un vistazo (`iconografia.md` §4.1):
  /// - vacía: sin papel, solo un borde tenue, y su ícono (sin ícono, la
  ///   inicial) al 30 %;
  /// - llena: papel sólido, el objeto a color, borde de tinta y un punto
  ///   de oro arriba a la derecha.
  static Widget _slot(String? id, String label, double k, [HudIcon? icon]) {
    final full = id != null;
    return Tooltip(
      message: full ? label : '$label: vacía. Equípala en Esc → Personaje',
      child: SizedBox(
        width: 32 * k,
        height: 32 * k,
        child: Stack(
          children: [
            Positioned.fill(
              child: DecoratedBox(
                decoration: BoxDecoration(
                  color: full ? UiColors.paperSolid : null,
                  borderRadius: BorderRadius.circular(6 * k),
                  border: Border.all(
                    color: full ? UiColors.inkSoft : UiColors.inkFaint,
                    width: (full ? 1.2 : 0.8) * k,
                  ),
                ),
                child: Center(
                  child: full
                      ? ItemIcon(id, size: 28 * k)
                      : Opacity(
                          opacity: 0.3,
                          child: icon != null
                              ? HudIconView(icon, size: 22 * k, mono: true)
                              : Text(label[0], style: UiText.detail(k)),
                        ),
                ),
              ),
            ),
            if (full)
              Positioned(
                top: 2.5 * k,
                right: 2.5 * k,
                child: Container(
                  width: 6 * k,
                  height: 6 * k,
                  decoration: BoxDecoration(
                    color: UiColors.gold,
                    shape: BoxShape.circle,
                    border: Border.all(color: UiColors.goldInk, width: 0.6 * k),
                  ),
                ),
              ),
          ],
        ),
      ),
    );
  }
}

/// Bajo la mira: tu estamina (§4.1), fina y verde; parpadea roja si
/// estás agotado. Encima, el destello blanco del parry (§4.4). Ocupa la
/// pantalla y no toma el mouse.
class CombatCrossView extends StatefulWidget {
  const CombatCrossView({
    super.key,
    required this.view,
    required this.flash,
    this.aim,
    this.hitMark,
    this.hitMarkFull,
    this.hurt,
    this.hurtAngle,
  });
  final ValueNotifier<CombatView?> view;
  final ValueNotifier<int> flash;

  /// Cada golpe recibido (§18.4) y de dónde vino (radianes, NaN sin dato).
  final ValueNotifier<int>? hurt;
  final double Function()? hurtAngle;

  /// La tensión del arco (−1 sin arco): la mira que se cierra (§17.3).
  final ValueNotifier<double>? aim;

  /// Cada acierto de flecha: el hit-marker; [hitMarkFull] lo pinta
  /// dorado.
  final ValueNotifier<int>? hitMark;
  final bool Function()? hitMarkFull;

  @override
  State<CombatCrossView> createState() => _CombatCrossViewState();
}

class _CombatCrossViewState extends State<CombatCrossView>
    with SingleTickerProviderStateMixin {
  late final AnimationController _flash = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 150),
    value: 1,
  );
  late final AnimationController _mark = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 250),
    value: 1,
  );
  late final AnimationController _hurt = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 350),
    value: 1,
  );
  double _hurtAngle = double.nan;

  @override
  void initState() {
    super.initState();
    widget.flash.addListener(_onFlash);
    widget.hitMark?.addListener(_onMark);
    widget.hurt?.addListener(_onHurt);
  }

  void _onHurt() {
    _hurtAngle = widget.hurtAngle?.call() ?? double.nan;
    _hurt.forward(from: 0);
  }

  @override
  void dispose() {
    widget.flash.removeListener(_onFlash);
    widget.hitMark?.removeListener(_onMark);
    widget.hurt?.removeListener(_onHurt);
    _hurt.dispose();
    _flash.dispose();
    _mark.dispose();
    super.dispose();
  }

  void _onFlash() => _flash.forward(from: 0);
  void _onMark() => _mark.forward(from: 0);

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return IgnorePointer(
      child: Stack(
        children: [
          // Vida, estamina y maná viven abajo a la izquierda (§4.1.1).
          // El hechizo elegido, a la izquierda de la mira (R lo cambia).
          Center(
            child: Padding(
              padding: EdgeInsets.only(right: 190 * k, top: 6 * k),
              child: ValueListenableBuilder<CombatView?>(
                valueListenable: widget.view,
                builder: (context, v, _) => (v?.spell ?? '').isEmpty
                    ? const SizedBox.shrink()
                    : Text(
                        '✦ ${v!.spell}',
                        style: UiText.detail(
                          k,
                          color: v.spellReady
                              ? const Color(0xFFBFE0FF)
                              : Colors.white38,
                        ).copyWith(fontWeight: FontWeight.w700),
                      ),
              ),
            ),
          ),
          // La mira del arco: 4 marcas que se cierran con la tensión.
          if (widget.aim case final aim?)
            Center(
              child: ValueListenableBuilder<double>(
                valueListenable: aim,
                builder: (context, d, _) => d < 0
                    ? const SizedBox.shrink()
                    : CustomPaint(
                        size: Size.square(64 * k),
                        painter: _AimPainter(d, k),
                      ),
              ),
            ),
          // Hit-marker: una X chica 0,25 s (dorada si fue a tope).
          if (widget.hitMark != null)
            Center(
              child: AnimatedBuilder(
                animation: _mark,
                builder: (context, _) => _mark.value >= 1
                    ? const SizedBox.shrink()
                    : CustomPaint(
                        size: Size.square(30 * k),
                        painter: _HitMarkPainter(
                          1 - _mark.value,
                          (widget.hitMarkFull?.call() ?? false)
                              ? UiColors.gold
                              : Colors.white,
                          k,
                        ),
                      ),
              ),
            ),
          // Flechas que quedan, junto a la mira.
          Center(
            child: Padding(
              padding: EdgeInsets.only(left: 120 * k, top: 6 * k),
              child: ValueListenableBuilder<CombatView?>(
                valueListenable: widget.view,
                builder: (context, v, _) => (v?.arrows ?? -1) < 0
                    ? const SizedBox.shrink()
                    : Text(
                        '🏹 ${v!.arrows}',
                        style: UiText.detail(
                          k,
                          color: v.arrows < 5 ? UiColors.ember : Colors.white,
                        ).copyWith(fontWeight: FontWeight.w700),
                      ),
              ),
            ),
          ),
          // Golpe recibido (§18.4): viñeta roja en el borde y la marca de
          // dónde vino; nunca un velo en toda la pantalla.
          AnimatedBuilder(
            animation: _hurt,
            builder: (context, _) => _hurt.value >= 1
                ? const SizedBox.shrink()
                : Positioned.fill(
                    child: CustomPaint(
                      painter: _HurtPainter(1 - _hurt.value, _hurtAngle),
                    ),
                  ),
          ),
          AnimatedBuilder(
            animation: _flash,
            builder: (context, _) {
              final a = (1 - _flash.value) * 0.25;
              return a <= 0.001
                  ? const SizedBox.shrink()
                  : Positioned.fill(
                      child: ColoredBox(
                        color: Colors.white.withValues(alpha: a),
                      ),
                    );
            },
          ),
        ],
      ),
    );
  }
}

/// Las 4 marcas de la mira del arco: de 26 px a 4 px con la tensión
/// [d] (doradas a tope).
/// La viñeta roja del borde y la cuña de dirección (§18.4).
class _HurtPainter extends CustomPainter {
  _HurtPainter(this.a, this.angle);
  final double a, angle;

  @override
  void paint(Canvas canvas, Size size) {
    final rect = Offset.zero & size;
    final c = rect.center;
    final r = size.longestSide * 0.62;
    canvas.drawRect(
      rect,
      Paint()
        ..shader = RadialGradient(
          colors: [
            const Color(0x00C0281E),
            const Color(0x00C0281E),
            Color.fromRGBO(190, 30, 20, 0.45 * a),
          ],
          stops: const [0, 0.72, 1],
        ).createShader(Rect.fromCircle(center: c, radius: r)),
    );
    if (angle.isNaN) return;
    // La cuña: en el borde de un óvalo, hacia donde vino (0 = arriba).
    final rx = size.width * 0.36, ry = size.height * 0.36;
    final dir = Offset(math.sin(angle), -math.cos(angle));
    final at = c + Offset(dir.dx * rx, dir.dy * ry);
    final side = Offset(-dir.dy, dir.dx);
    final path = Path()
      ..moveTo(at.dx + dir.dx * 22, at.dy + dir.dy * 22)
      ..lineTo(at.dx + side.dx * 26, at.dy + side.dy * 26)
      ..lineTo(at.dx - side.dx * 26, at.dy - side.dy * 26)
      ..close();
    canvas.drawPath(
      path,
      Paint()..color = Color.fromRGBO(230, 60, 40, 0.85 * a),
    );
  }

  @override
  bool shouldRepaint(_HurtPainter old) => old.a != a || old.angle != angle;
}

class _AimPainter extends CustomPainter {
  _AimPainter(this.d, this.k);
  final double d, k;

  @override
  void paint(Canvas canvas, Size size) {
    final c = size.center(Offset.zero);
    final r = (26 - 22 * d.clamp(0.0, 1.0)) * k;
    final p = Paint()
      ..color = d >= 1 ? UiColors.gold : Colors.white.withValues(alpha: 0.85)
      ..strokeWidth = 2 * k
      ..strokeCap = StrokeCap.round;
    final l = 6 * k;
    for (final dir in const [
      Offset(1, 0),
      Offset(-1, 0),
      Offset(0, 1),
      Offset(0, -1),
    ]) {
      canvas.drawLine(c + dir * r, c + dir * (r + l), p);
    }
  }

  @override
  bool shouldRepaint(_AimPainter old) => old.d != d || old.k != k;
}

/// La X del acierto, que se desvanece con [a] (1 → 0).
class _HitMarkPainter extends CustomPainter {
  _HitMarkPainter(this.a, this.color, this.k);
  final double a, k;
  final Color color;

  @override
  void paint(Canvas canvas, Size size) {
    final c = size.center(Offset.zero);
    final p = Paint()
      ..color = color.withValues(alpha: a)
      ..strokeWidth = 2.2 * k
      ..strokeCap = StrokeCap.round;
    const gap = 4.0, len = 7.0;
    for (final d in const [
      Offset(1, 1),
      Offset(-1, 1),
      Offset(1, -1),
      Offset(-1, -1),
    ]) {
      canvas.drawLine(c + d * gap * k, c + d * (gap + len) * k, p);
    }
  }

  @override
  bool shouldRepaint(_HitMarkPainter old) => old.a != a || old.color != color;
}

/// Las piezas juntas en una capa. `world_page` las pone por separado.
class CombatHudView extends StatelessWidget {
  const CombatHudView({super.key, required this.view});

  final ValueNotifier<CombatView?> view;

  @override
  Widget build(BuildContext context) => Stack(
    children: [
      Positioned(
        top: 14,
        left: 0,
        right: 0,
        child: Center(child: CombatTimelineView(view: view)),
      ),
      Positioned(
        bottom: 96,
        left: 0,
        right: 0,
        child: Center(child: CombatBottomView(view: view)),
      ),
      Positioned(
        left: 16,
        top: 0,
        bottom: 0,
        child: Center(child: CombatLogView(view: view)),
      ),
      Positioned(
        right: 16,
        bottom: 96,
        child: CombatMountView(view: view),
      ),
    ],
  );
}

class _Switch extends StatelessWidget {
  const _Switch(this.view, this.build1);
  final ValueNotifier<CombatView?> view;
  final Widget Function(CombatView v, double k) build1;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return ValueListenableBuilder<CombatView?>(
      valueListenable: view,
      builder: (context, v, _) => AnimatedSwitcher(
        duration: UiMotion.change,
        child: v == null
            ? const SizedBox.shrink()
            : KeyedSubtree(key: const ValueKey('pelea'), child: build1(v, k)),
      ),
    );
  }
}

/// Una criatura: nombre y nivel, aguante (musgo) y postura (azul; teja si
/// quebrada), y su estado en texto (R5: nunca solo color).
Widget _unit(CombatUnit u, double k) => Opacity(
  opacity: u.tired ? 0.5 : 1,
  child: SizedBox(
    width: 150 * k,
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      mainAxisSize: MainAxisSize.min,
      children: [
        Row(
          children: [
            Expanded(
              child: Text(
                '${u.onMe ? '⚠ ' : ''}${u.name} · Nv ${u.level}'
                '${u.tired ? ' (cansada)' : ''}',
                overflow: TextOverflow.ellipsis,
                style: UiText.detail(k, color: UiColors.ink).copyWith(
                  fontWeight: u.onMe ? FontWeight.w700 : FontWeight.w500,
                ),
              ),
            ),
            // El daño que le hiciste (§4.6).
            if (u.hit > 0)
              Text(
                '−${u.hit}',
                style: UiText.detail(k, color: UiColors.ember).copyWith(
                  fontWeight: FontWeight.w700,
                ),
              ),
          ],
        ),
        SizedBox(height: 3 * k),
        _bar(u.hp, UiColors.moss, k),
        SizedBox(height: 2 * k),
        _bar(u.posture, u.broken ? UiColors.ember : UiColors.sky, k, height: 4),
        if (u.statuses.isNotEmpty || u.broken || u.staggered)
          Text(
            [
              if (u.broken) 'Quebrada',
              if (!u.broken && u.staggered) 'Tambaleada',
              if (u.statuses.isNotEmpty) u.statuses,
            ].join(' · '),
            overflow: TextOverflow.ellipsis,
            style: UiText.detail(k),
          ),
      ],
    ),
  ),
);

Widget _bar(double f, Color c, double k, {double height = 6, double width = double.infinity}) =>
    Container(
      height: height * k,
      width: width == double.infinity ? null : width * k,
      decoration: BoxDecoration(
        color: UiColors.paperDeep,
        borderRadius: BorderRadius.circular(height * k),
        border: Border.all(color: UiColors.inkFaint, width: 0.8 * k),
      ),
      clipBehavior: Clip.antiAlias,
      child: FractionallySizedBox(
        alignment: Alignment.centerLeft,
        widthFactor: f.clamp(0.0, 1.0),
        child: ColoredBox(color: c),
      ),
    );

Widget _bottom(CombatView v, double k) {
  // Montado, la montura y sus teclas van aparte, a la derecha
  // ([CombatMountView], §9.2): no tapan la montura ni los avisos.
  final mounted = v.mount.isNotEmpty;
  final mine = mounted ? null : v.mine;
  final ready = v.charge >= 1;
  final rows = <Widget>[
    if (mine != null)
      Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          _unit(mine, k),
          SizedBox(width: UiSpace.md * k),
          UiKey('Q'),
          SizedBox(width: UiSpace.xs * k),
          SizedBox(
            width: 90 * k,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              mainAxisSize: MainAxisSize.min,
              children: [
                Text(
                  ready ? '¡Habilidad lista!' : 'Habilidad',
                  style: UiText.detail(k, color: ready ? UiColors.goldInk : UiColors.inkMuted),
                ),
                SizedBox(height: 2 * k),
                _bar(v.charge, ready ? UiColors.gold : UiColors.goldInk, k),
              ],
            ),
          ),
        ],
      ),
    if (v.draw > 0 || v.heavy > 0)
      Padding(
        padding: EdgeInsets.only(top: UiSpace.xs * k),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (v.draw > 0) ...[
              Text('Arco ', style: UiText.detail(k)),
              _bar(v.draw, v.draw >= 1 ? UiColors.gold : UiColors.moss, k, height: 5, width: 80),
              SizedBox(width: UiSpace.sm * k),
            ],
            if (v.heavy > 0) ...[
              Text('Fuerte ', style: UiText.detail(k)),
              _bar(v.heavy, v.heavy >= 1 ? UiColors.gold : UiColors.ember, k, height: 5, width: 80),
            ],
          ],
        ),
      ),
    if (v.hint.isNotEmpty)
      Padding(
        padding: EdgeInsets.only(top: UiSpace.xs * k),
        child: Text(v.hint, style: UiText.detail(k, color: UiColors.goldInk)),
      ),
  ];
  if (rows.isEmpty) return const SizedBox.shrink();
  return UiCard(
    padding: EdgeInsets.all(UiSpace.sm * k),
    child: Column(mainAxisSize: MainAxisSize.min, children: rows),
  );
}

/// Un número de daño que salta junto a la mira (§18.5).
class DamagePop {
  const DamagePop(this.id, this.value, this.at, {this.strong = false});
  final int id, value;

  /// Cuándo salió (el reloj del combate, s).
  final double at;

  /// A tope o con reacción: más grande y dorado.
  final bool strong;

  /// Cuánto dura a la vista (s).
  static const life = 1.0;
}

/// Los números de daño de tus golpes (§18.5): cada uno sube y se apaga
/// en [DamagePop.life], un poco a la derecha de la mira y en escalera
/// para que no se tapen.
class CombatDamageView extends StatelessWidget {
  const CombatDamageView({super.key, required this.pops});
  final ValueNotifier<List<DamagePop>> pops;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return IgnorePointer(
      child: ValueListenableBuilder<List<DamagePop>>(
        valueListenable: pops,
        builder: (context, list, _) => Stack(
          children: [
            for (final p in list)
              Align(
                key: ValueKey(p.id),
                alignment: Alignment.center,
                child: TweenAnimationBuilder<double>(
                  tween: Tween(begin: 0, end: 1),
                  duration: Duration(
                      milliseconds: (DamagePop.life * 1000).round()),
                  builder: (context, t, child) => Opacity(
                    opacity: (1 - t * t).clamp(0.0, 1.0),
                    child: Transform.translate(
                      offset: Offset(
                        (34 + 10 * (p.id % 3)) * k,
                        (-14 - 46 * t - 12 * (p.id % 2)) * k,
                      ),
                      child: Transform.scale(
                        scale: 1 + 0.35 * math.max(0, 1 - t * 6),
                        child: child,
                      ),
                    ),
                  ),
                  child: Text(
                    '${p.value}',
                    style: UiText.detail(
                      k,
                      color: p.strong ? UiColors.gold : Colors.white,
                    ).copyWith(
                      fontSize: (p.strong ? 26 : 19) * k,
                      fontWeight: FontWeight.w800,
                      shadows: const [
                        Shadow(blurRadius: 4, color: Colors.black87),
                      ],
                    ),
                  ),
                ),
              ),
          ],
        ),
      ),
    );
  }
}

/// Lo que muestran las barras grandes (§4.1.1). Cambia como mucho 10
/// veces por segundo; la animación la hace [PlayerBarsView].
class PlayerBars {
  const PlayerBars({
    this.hp = 1,
    this.stamina = 1,
    this.mana = -1,
    this.exhausted = false,
    this.inFight = false,
    this.highlight = false,
    this.satiety = 1,
  });

  /// Vida, estamina y maná (0–1; maná −1 si no se muestra).
  final double hp, stamina, mana;

  /// La saciedad (0–1, `progresion_y_automatizacion.md` §3.1): la barra
  /// chica de abajo.
  final double satiety;
  final bool exhausted, inFight;

  /// Resaltadas con un borde dorado que late (el circuito de combate,
  /// `tutorial_combate.md` §4, paso «Mira tus barras»).
  final bool highlight;

  @override
  bool operator ==(Object other) =>
      other is PlayerBars &&
      other.hp == hp &&
      other.stamina == stamina &&
      other.mana == mana &&
      other.exhausted == exhausted &&
      other.inFight == inFight &&
      other.highlight == highlight &&
      other.satiety == satiety;

  @override
  int get hashCode =>
      Object.hash(hp, stamina, mana, exhausted, inFight, highlight, satiety);
}

/// Una barra animada: lo lleno sigue rápido, lo gastado queda blanco
/// [ghostHold] s y luego baja a [ghostSpeed]/s (como en los Souls), y se
/// desvanece fuera de pelea [fadeAfter] s después de llenarse.
class BarAnim {
  static const ghostHold = 0.4, ghostSpeed = 0.8, fadeAfter = 1.5;

  double fill = 1, ghost = 1, alpha = 0;
  double _hold = 0, _full = fadeAfter, _last = 1;

  /// Avanza [dt] hacia [target]; [shown]: se quiere a la vista (en pelea
  /// o con sentido); fuera de pelea solo mientras no esté llena.
  void step(double dt, double target,
      {required bool inFight, bool shown = true, bool? want}) {
    target = target.clamp(0.0, 1.0);
    if (target < _last - 1e-4) _hold = ghostHold;
    _last = target;
    fill += (target - fill) * (1 - math.exp(-20 * dt));
    if (fill > ghost) ghost = fill;
    if (_hold > 0) {
      _hold -= dt;
    } else {
      ghost = math.max(fill, ghost - ghostSpeed * dt);
    }
    // En pelea no cuenta: al salir, aún se ve [fadeAfter] s.
    _full = target >= 0.999 && !inFight ? _full + dt : 0;
    final on = shown && (want ?? (inFight || _full < fadeAfter)) ? 1.0 : 0.0;
    alpha += (on - alpha) * (1 - math.exp(-8 * dt));
  }

  bool get settled => (ghost - fill).abs() < 1e-3 && (alpha < 0.01 || alpha > 0.99);
}

/// Abajo a la izquierda: vida, estamina y maná grandes (§4.1.1), 220 × 8
/// con borde, sobre las casillas de equipo.
class PlayerBarsView extends StatefulWidget {
  const PlayerBarsView({super.key, required this.bars});
  final ValueNotifier<PlayerBars> bars;

  @override
  State<PlayerBarsView> createState() => _PlayerBarsViewState();
}

class _PlayerBarsViewState extends State<PlayerBarsView>
    with SingleTickerProviderStateMixin {
  final _hp = BarAnim(), _st = BarAnim(), _mp = BarAnim(), _food = BarAnim();
  late final Ticker _ticker = createTicker(_tick);

  /// Un ícono recién rasterizado repinta aunque el ticker duerma.
  void _iconReady() => setState(() {});
  Duration _prev = Duration.zero;
  double _time = 0;

  /// Las barras van juntas (2026-12-18, el dueño): si alguna se mueve
  /// (gastas estamina, te pegan, baja el hambre) se ven todas; quietas
  /// [BarAnim.fadeAfter] s, se difuminan todas. [_ref]: los valores de
  /// la última vez que algo cambió de verdad (el hambre baja de a poco:
  /// cuenta al juntar 1 %).
  double _quiet = BarAnim.fadeAfter;
  (double, double, double, double)? _ref;

  @override
  void initState() {
    super.initState();
    widget.bars.addListener(_wake);
    HudIconImages.ready.addListener(_iconReady);
    _ticker.start();
  }

  void _wake() {
    if (!_ticker.isActive) {
      _prev = Duration.zero;
      _ticker.start();
    }
  }

  void _tick(Duration now) {
    final dt = _prev == Duration.zero
        ? 1 / 60
        : ((now - _prev).inMicroseconds / 1e6).clamp(0.0, 0.1);
    _prev = now;
    _time += dt;
    final b = widget.bars.value;
    final vals = (b.hp, b.stamina, math.max(0.0, b.mana), b.satiety);
    final ref = _ref;
    if (ref == null ||
        (vals.$1 - ref.$1).abs() > 0.002 ||
        (vals.$2 - ref.$2).abs() > 0.002 ||
        (vals.$3 - ref.$3).abs() > 0.002 ||
        (vals.$4 - ref.$4).abs() > 0.01) {
      if (ref != null) _quiet = 0;
      _ref = vals;
    } else {
      _quiet += dt;
    }
    // Con poca vida o hambre (late) también se quedan a la vista.
    final want = b.inFight ||
        b.highlight ||
        b.exhausted ||
        _quiet < BarAnim.fadeAfter ||
        b.hp < 0.25 ||
        b.satiety < PlayerHunger.warnAt;
    _hp.step(dt, b.hp, inFight: b.inFight, want: want);
    _st.step(dt, b.stamina, inFight: b.inFight, want: want);
    _mp.step(dt, math.max(0, b.mana),
        inFight: b.inFight, shown: b.mana >= 0, want: want);
    _food.step(dt, b.satiety, inFight: b.inFight, want: want);
    setState(() {});
    // Quieta e invisible o entera: se duerme hasta el próximo cambio.
    // Contando la quietud no se duerme: si no, nunca se difuminarían.
    final blink = b.exhausted ||
        _quiet < BarAnim.fadeAfter + 1 ||
        b.highlight ||
        (b.hp < 0.25 && _hp.alpha > 0.01) ||
        (b.satiety < PlayerHunger.warnAt && _food.alpha > 0.01);
    if (!blink &&
        _hp.settled &&
        _st.settled &&
        _mp.settled &&
        _food.settled) {
      _ticker.stop();
    }
  }

  @override
  void dispose() {
    widget.bars.removeListener(_wake);
    HudIconImages.ready.removeListener(_iconReady);
    _ticker.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final b = widget.bars.value;
    return IgnorePointer(
      child: RepaintBoundary(
        child: CustomPaint(
          size: Size(
              (220 + _BarsPainter.iconW) * k, _BarsPainter.slot * 4 * k),
          painter: _BarsPainter(
            k: k,
            dpr: MediaQuery.maybeDevicePixelRatioOf(context) ?? 1,
            time: _time,
            rows: [
              (_hp, UiColors.statHp, b.hp < 0.25, HudIcon.vida),
              (_st, UiColors.statStamina, false, HudIcon.estamina),
              (_mp, UiColors.statMana, false, HudIcon.mana),
            ],
            exhausted: b.exhausted,
            highlight: b.highlight,
            food: (_food, b.satiety < PlayerHunger.warnAt),
          ),
        ),
      ),
    );
  }
}

class _BarsPainter extends CustomPainter {
  _BarsPainter({
    required this.k,
    this.dpr = 1,
    required this.time,
    required this.rows,
    required this.exhausted,
    this.highlight = false,
    this.food,
  });

  /// Alto de la barra de saciedad (la mitad de las otras).
  static const foodH = 4.0;

  /// Lado del ícono de cada barra y la columna que ocupa, con su aire
  /// (`iconografia.md` §4); cada fila mide [slot] para que quepa.
  static const icon = 18.0, iconW = 22.0, slot = 20.0;

  final double k, dpr, time;

  /// Barra, color, si late y su ícono (null: sin ícono todavía).
  final List<(BarAnim, Color, bool, HudIcon?)> rows;
  final bool exhausted, highlight;

  /// La saciedad y si late (poca).
  final (BarAnim, bool)? food;

  @override
  void paint(Canvas canvas, Size size) {
    final h = 8 * k, s = slot * k, x0 = iconW * k, w = size.width - x0;
    // Cada fila es una franja de [slot]: la barra y su ícono al centro.
    var mid = size.height - s / 2;
    void drawIcon(HudIcon icon, double a) => HudIconImages.paint(
        canvas,
        icon,
        Rect.fromCenter(
            center: Offset(_BarsPainter.icon * k / 2, mid),
            width: _BarsPainter.icon * k,
            height: _BarsPainter.icon * k),
        alpha: a,
        dpr: dpr);
    // Abajo de todo, la saciedad chica (§3.1 de progresión); si no se
    // ve, las otras bajan.
    if (food case (final bar, final low) when bar.alpha >= 0.01) {
      final fh = foodH * k;
      var a = bar.alpha;
      if (low) a *= 0.7 + 0.3 * math.sin(time * 2 * math.pi * 1.2);
      final r = RRect.fromRectAndRadius(
        Rect.fromLTWH(x0, mid - fh / 2, w * 0.6, fh),
        Radius.circular(fh / 2),
      );
      canvas.drawRRect(r, Paint()..color = Color.fromRGBO(10, 8, 6, 0.45 * a));
      canvas.save();
      canvas.clipRRect(r);
      canvas.drawRect(
        Rect.fromLTWH(x0, mid - fh / 2, w * 0.6 * bar.fill, fh),
        Paint()..color = UiColors.statFood.withValues(alpha: a),
      );
      canvas.restore();
      canvas.drawRRect(
        r,
        Paint()
          ..style = PaintingStyle.stroke
          ..strokeWidth = 1 * k
          ..color = Color.fromRGBO(26, 20, 16, 0.85 * a),
      );
      drawIcon(HudIcon.hambre, a);
      mid -= s;
    }
    // De abajo arriba: maná (si está), estamina y vida.
    for (final (i, row) in rows.reversed.indexed) {
      final (bar, color, low, icon) = row;
      if (bar.alpha < 0.01) {
        if (i == 0) continue; // sin maná, las otras bajan
        mid -= s;
        continue;
      }
      final y = mid - h / 2;
      var a = bar.alpha;
      var c = color;
      // Agotado: la estamina parpadea (3 Hz, teja ↔ verde).
      if (i == 1 && exhausted) {
        final t = 0.5 + 0.5 * math.sin(time * 2 * math.pi * 3);
        c = Color.lerp(const Color(0xFFE07A3A), color, t)!;
      }
      // Poca vida: late suave.
      if (low) a *= 0.75 + 0.25 * math.sin(time * 2 * math.pi * 1.5);
      final r = RRect.fromRectAndRadius(
        Rect.fromLTWH(x0, y, w, h),
        Radius.circular(h / 2),
      );
      canvas.drawRRect(r, Paint()..color = Color.fromRGBO(10, 8, 6, 0.45 * a));
      canvas.save();
      canvas.clipRRect(r);
      canvas.drawRect(
        Rect.fromLTWH(x0, y, w * bar.ghost, h),
        Paint()..color = Color.fromRGBO(255, 255, 255, 0.85 * a),
      );
      canvas.drawRect(
        Rect.fromLTWH(x0, y, w * bar.fill, h),
        Paint()..color = c.withValues(alpha: a),
      );
      canvas.restore();
      canvas.drawRRect(
        r,
        Paint()
          ..style = PaintingStyle.stroke
          ..strokeWidth = 1.2 * k
          ..color = Color.fromRGBO(26, 20, 16, 0.85 * a),
      );
      if (highlight) {
        final g = 0.55 + 0.45 * math.sin(time * 2 * math.pi * 1.2);
        canvas.drawRRect(
          r.inflate(2.5 * k),
          Paint()
            ..style = PaintingStyle.stroke
            ..strokeWidth = 2 * k
            ..color = Color.fromRGBO(255, 214, 110, g * a),
        );
      }
      if (icon != null) drawIcon(icon, a);
      mid -= s;
    }
  }

  @override
  bool shouldRepaint(_BarsPainter old) => true;
}
