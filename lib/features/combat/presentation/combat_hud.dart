import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';

/// Una criatura en el HUD.
class CombatUnit {
  const CombatUnit({
    required this.name,
    required this.hp,
    required this.breakFill,
    required this.level,
    this.fissured = false,
    this.broken = false,
    this.tired = false,
    this.acting = false,
    this.statuses = '',
  });
  final String name, statuses;
  final double hp, breakFill;
  final int level;
  final bool fissured, broken, tired, acting;

  @override
  bool operator ==(Object other) =>
      other is CombatUnit &&
      other.name == name &&
      other.hp == hp &&
      other.breakFill == breakFill &&
      other.fissured == fissured &&
      other.broken == broken &&
      other.tired == tired &&
      other.acting == acting &&
      other.statuses == statuses;

  @override
  int get hashCode => Object.hash(
    name,
    hp,
    breakFill,
    fissured,
    broken,
    tired,
    acting,
    statuses,
  );
}

/// Una técnica en la barra de la pelea.
class CombatButton {
  const CombatButton(this.key, this.label, this.detail, {this.enabled = true});
  final String key, label, detail;
  final bool enabled;

  @override
  bool operator ==(Object other) =>
      other is CombatButton &&
      other.key == key &&
      other.label == label &&
      other.detail == detail &&
      other.enabled == enabled;

  @override
  int get hashCode => Object.hash(key, label, detail, enabled);
}

/// Lo que muestra el HUD de una pelea (`combate.md` §3.5 y §4).
class CombatView {
  const CombatView({
    required this.phase,
    required this.round,
    required this.seconds,
    required this.wild,
    required this.mine,
    required this.pulse,
    required this.buttons,
    required this.log,
    required this.myTurn,
    this.hint = '',
  });
  final String phase, hint;
  final int round, seconds, pulse;
  final List<CombatUnit> wild;
  final CombatUnit? mine;
  final List<CombatButton> buttons;
  final List<String> log;
  final bool myTurn;

  @override
  bool operator ==(Object other) =>
      other is CombatView &&
      other.phase == phase &&
      other.hint == hint &&
      other.round == round &&
      other.seconds == seconds &&
      other.pulse == pulse &&
      other.myTurn == myTurn &&
      other.mine == mine &&
      _same(other.wild, wild) &&
      _same(other.buttons, buttons) &&
      _same(other.log, log);

  static bool _same<T>(List<T> a, List<T> b) {
    if (a.length != b.length) return false;
    for (var i = 0; i < a.length; i++) {
      if (a[i] != b[i]) return false;
    }
    return true;
  }

  @override
  int get hashCode => Object.hash(phase, round, seconds, pulse, myTurn);
}

/// El HUD de la pelea en tres piezas, cada una en su zona (`ui.md` §6):
/// la línea de tiempo arriba al centro ([CombatTimelineView], zona B), tu
/// criatura y sus técnicas abajo al centro ([CombatBottomView], zona E) y
/// el registro a la izquierda ([CombatLogView]). Papel del cuaderno; cada
/// pieza entra y sale con fundido.
class CombatTimelineView extends StatelessWidget {
  const CombatTimelineView({super.key, required this.view});
  final ValueNotifier<CombatView?> view;

  @override
  Widget build(BuildContext context) => _Switch(view, (v, k) => _timeline(v, k));
}

class CombatBottomView extends StatelessWidget {
  const CombatBottomView({super.key, required this.view});
  final ValueNotifier<CombatView?> view;

  @override
  Widget build(BuildContext context) => _Switch(view, (v, k) => _bottom(v, k));
}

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

/// Las tres piezas juntas en una capa (como antes). `world_page` las pone
/// por separado, cada una en su zona.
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

Widget _timeline(CombatView v, double k) => UiCard(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Text(
            'Ronda ${v.round} · ${v.phase}'
            '${v.seconds >= 0 ? ' · ${v.seconds} s' : ''}',
            style: UiText.body(k).copyWith(fontWeight: FontWeight.w700),
          ),
          SizedBox(height: UiSpace.xs * k),
          Row(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              for (final w in v.wild)
                Padding(
                  padding: EdgeInsets.symmetric(horizontal: UiSpace.sm * k),
                  child: _unit(w, k),
                ),
            ],
          ),
        ],
      ),
    );

/// Una criatura: nombre y nivel, vida (musgo), quiebre (azul; oro si está
/// fisurada; teja si quebrada) y su estado en texto (R5: nunca solo color).
Widget _unit(CombatUnit u, double k) => Opacity(
      opacity: u.tired ? 0.5 : 1,
      child: SizedBox(
        width: 160 * k,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          mainAxisSize: MainAxisSize.min,
          children: [
            Text(
              '${u.acting ? '▶ ' : ''}${u.name} · Nv ${u.level}'
              '${u.tired ? ' (cansada)' : ''}',
              overflow: TextOverflow.ellipsis,
              style: UiText.detail(k, color: UiColors.ink).copyWith(
                  fontWeight: u.acting ? FontWeight.w700 : FontWeight.w500),
            ),
            SizedBox(height: 3 * k),
            _bar(u.hp, UiColors.moss, k),
            SizedBox(height: 2 * k),
            _bar(
              u.breakFill,
              u.broken
                  ? UiColors.ember
                  : (u.fissured ? UiColors.gold : UiColors.sky),
              k,
              height: 4,
            ),
            if (u.statuses.isNotEmpty || u.fissured || u.broken)
              Text(
                [
                  if (u.broken) 'Quebrada',
                  if (u.fissured) 'Fisurada',
                  if (u.statuses.isNotEmpty) u.statuses,
                ].join(' · '),
                overflow: TextOverflow.ellipsis,
                style: UiText.detail(k),
              ),
          ],
        ),
      ),
    );

Widget _bar(double f, Color c, double k, {double height = 6}) => Container(
      height: height * k,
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
  final mine = v.mine;
  return UiCard(
    padding: EdgeInsets.all(UiSpace.md * k),
    child: Column(
      mainAxisSize: MainAxisSize.min,
      children: [
        if (mine != null)
          Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              _unit(mine, k),
              SizedBox(width: UiSpace.md * k),
              Text('Pulso ', style: UiText.detail(k)),
              for (var i = 0; i < 5; i++)
                Padding(
                  padding: EdgeInsets.only(left: 3 * k),
                  child: Container(
                    width: 12 * k,
                    height: 12 * k,
                    decoration: BoxDecoration(
                      shape: BoxShape.circle,
                      color: i < v.pulse ? UiColors.gold : Colors.transparent,
                      border: Border.all(color: UiColors.goldInk, width: 1.2 * k),
                    ),
                  ),
                ),
              SizedBox(width: UiSpace.xs * k),
              Text('${v.pulse}/5', style: UiText.detail(k)),
            ],
          ),
        if (v.hint.isNotEmpty) ...[
          SizedBox(height: UiSpace.xs * k),
          Text(v.hint, style: UiText.body(k, color: UiColors.goldInk)),
        ],
        if (v.myTurn) ...[
          SizedBox(height: UiSpace.sm * k),
          // Con tope de ancho: a 720p, en una sola fila, pisaba la zona F.
          ConstrainedBox(
            constraints: BoxConstraints(maxWidth: 520 * k),
            child: Wrap(
              spacing: UiSpace.md * k,
              runSpacing: UiSpace.xs * k,
              alignment: WrapAlignment.center,
              children: [for (final b in v.buttons) _button(b, k)],
            ),
          ),
        ],
      ],
    ),
  );
}

/// Una técnica: su tecla en píldora, el nombre y el dato en Detalle.
/// Desactivada: tenue (y el motivo lo dice el dato).
Widget _button(CombatButton b, double k) => Opacity(
      opacity: b.enabled ? 1 : 0.45,
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          UiKey(b.key),
          SizedBox(width: UiSpace.xs * k),
          Text(b.label, style: UiText.body(k)),
          if (b.detail.isNotEmpty) ...[
            SizedBox(width: UiSpace.xs * k),
            Text(b.detail, style: UiText.detail(k)),
          ],
        ],
      ),
    );
