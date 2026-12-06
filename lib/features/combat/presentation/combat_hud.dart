import 'package:material_ui/material_ui.dart';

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

/// El HUD: línea de tiempo arriba (salvajes y fase), tu criatura y sus
/// técnicas abajo. Se reconstruye solo cuando cambia [view].
class CombatHudView extends StatelessWidget {
  const CombatHudView({super.key, required this.view});

  final ValueNotifier<CombatView?> view;

  @override
  Widget build(BuildContext context) => ValueListenableBuilder<CombatView?>(
    valueListenable: view,
    builder: (context, v, _) => AnimatedSwitcher(
      duration: const Duration(milliseconds: 400),
      child: v == null ? const SizedBox.shrink() : _Hud(v),
    ),
  );
}

class _Hud extends StatelessWidget {
  const _Hud(this.v);
  final CombatView v;

  static const _ink = Color(0xFFF7EFD8);
  static const _panel = Color(0x8C1E1A14);

  @override
  Widget build(BuildContext context) {
    final style = const TextStyle(color: _ink, fontSize: 13, height: 1.2);
    return DefaultTextStyle(
      style: style,
      child: Stack(
        children: [
          Positioned(
            top: 14,
            left: 0,
            right: 0,
            child: Center(child: _timeline()),
          ),
          Positioned(
            bottom: 96,
            left: 0,
            right: 0,
            child: Center(child: _bottom()),
          ),
          if (v.log.isNotEmpty)
            Positioned(
              top: 120,
              right: 18,
              child: _box(
                Column(
                  crossAxisAlignment: CrossAxisAlignment.end,
                  children: [for (final l in v.log) Text(l)],
                ),
              ),
            ),
        ],
      ),
    );
  }

  Widget _box(Widget child) => DecoratedBox(
    decoration: BoxDecoration(
      color: _panel,
      borderRadius: BorderRadius.circular(10),
    ),
    child: Padding(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
      child: child,
    ),
  );

  Widget _timeline() => _box(
    Column(
      mainAxisSize: MainAxisSize.min,
      children: [
        Text(
          'Ronda ${v.round} · ${v.phase}'
          '${v.seconds >= 0 ? ' · ${v.seconds} s' : ''}',
          style: const TextStyle(fontWeight: FontWeight.w600, fontSize: 14),
        ),
        const SizedBox(height: 6),
        Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            for (final w in v.wild)
              Padding(
                padding: const EdgeInsets.symmetric(horizontal: 6),
                child: _unit(w),
              ),
          ],
        ),
      ],
    ),
  );

  Widget _unit(CombatUnit u) => Opacity(
    opacity: u.tired ? 0.45 : 1,
    child: SizedBox(
      width: 132,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            '${u.acting ? '▶ ' : ''}${u.name} · Nv ${u.level}'
            '${u.tired ? ' (cansada)' : ''}',
            overflow: TextOverflow.ellipsis,
          ),
          const SizedBox(height: 3),
          _bar(u.hp, const Color(0xFF9FD86B)),
          const SizedBox(height: 2),
          _bar(
            u.breakFill,
            u.broken
                ? const Color(0xFFFF7A4D)
                : (u.fissured
                      ? const Color(0xFFFFC94D)
                      : const Color(0xFF8FB8E8)),
            height: 3,
          ),
          if (u.statuses.isNotEmpty || u.fissured || u.broken)
            Text(
              [
                if (u.broken) 'Quebrada',
                if (u.fissured) 'Fisurada',
                if (u.statuses.isNotEmpty) u.statuses,
              ].join(' · '),
              style: const TextStyle(fontSize: 11, color: Color(0xFFE8D9B0)),
            ),
        ],
      ),
    ),
  );

  Widget _bar(double f, Color c, {double height = 5}) => ClipRRect(
    borderRadius: BorderRadius.circular(3),
    child: SizedBox(
      height: height,
      child: Stack(
        fit: StackFit.expand,
        children: [
          const ColoredBox(color: Color(0x33FFFFFF)),
          FractionallySizedBox(
            alignment: Alignment.centerLeft,
            widthFactor: f.clamp(0.0, 1.0),
            child: ColoredBox(color: c),
          ),
        ],
      ),
    ),
  );

  Widget _bottom() {
    final mine = v.mine;
    return _box(
      Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          if (mine != null)
            Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                _unit(mine),
                const SizedBox(width: 12),
                Text('Pulso ', style: const TextStyle(fontSize: 12)),
                for (var i = 0; i < 5; i++)
                  Padding(
                    padding: const EdgeInsets.only(left: 3),
                    child: Icon(
                      i < v.pulse ? Icons.circle : Icons.circle_outlined,
                      size: 11,
                      color: const Color(0xFFFFD36B),
                    ),
                  ),
              ],
            ),
          if (v.hint.isNotEmpty) ...[
            const SizedBox(height: 4),
            Text(v.hint, style: const TextStyle(color: Color(0xFFFFE7A6))),
          ],
          if (v.myTurn) ...[
            const SizedBox(height: 6),
            Wrap(
              spacing: 6,
              runSpacing: 4,
              children: [for (final b in v.buttons) _button(b)],
            ),
          ],
        ],
      ),
    );
  }

  Widget _button(CombatButton b) => Opacity(
    opacity: b.enabled ? 1 : 0.4,
    child: DecoratedBox(
      decoration: BoxDecoration(
        border: Border.all(color: const Color(0x66F7EFD8)),
        borderRadius: BorderRadius.circular(6),
      ),
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
        child: Text.rich(
          TextSpan(
            children: [
              TextSpan(
                text: '${b.key} ',
                style: const TextStyle(
                  fontWeight: FontWeight.w700,
                  color: Color(0xFFFFD36B),
                ),
              ),
              TextSpan(text: b.label),
              if (b.detail.isNotEmpty)
                TextSpan(
                  text: '  ${b.detail}',
                  style: const TextStyle(
                    fontSize: 11,
                    color: Color(0xFFD8CBA8),
                  ),
                ),
            ],
          ),
        ),
      ),
    ),
  );
}
