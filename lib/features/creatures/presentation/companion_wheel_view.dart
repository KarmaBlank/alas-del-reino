import 'dart:math' as math;

import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../domain/companion_wheel.dart';

/// La rueda de compañeras (`criaturas.md` §7.4), mientras se mantiene V:
/// el ave arriba y el grupo alrededor, cada una con su icono de color y su
/// nombre. Aparece y se va con un fundido corto.
class CompanionWheelView extends StatelessWidget {
  const CompanionWheelView({super.key, required this.view});
  final ValueNotifier<WheelView?> view;

  static const _radius = 120.0, _icon = 46.0;

  @override
  Widget build(BuildContext context) => ValueListenableBuilder<WheelView?>(
    valueListenable: view,
    builder: (context, v, _) => AnimatedOpacity(
      opacity: v == null ? 0 : 1,
      duration: const Duration(milliseconds: 140),
      child: v == null ? const SizedBox.shrink() : _wheel(v),
    ),
  );

  Widget _wheel(WheelView v) {
    final n = v.slots.length;
    const box = 2 * (_radius + 70);
    return SizedBox(
      width: box,
      height: box,
      child: Stack(
        children: [
          Positioned.fill(
            child: DecoratedBox(
              decoration: BoxDecoration(
                shape: BoxShape.circle,
                color: Colors.black.withValues(alpha: 0.28),
              ),
            ),
          ),
          for (var i = 0; i < n; i++) _slot(v.slots[i], i, n, v.selected == i),
          const Center(
            child: Text(
              'Suelta V',
              style: TextStyle(color: Colors.white70, fontSize: 12),
            ),
          ),
        ],
      ),
    );
  }

  Widget _slot(WheelSlot s, int i, int n, bool selected) {
    final a = CompanionWheel.angleOf(i, n);
    const c = _radius + 70;
    final x = c + _radius * math.sin(a), y = c - _radius * math.cos(a);
    final color = Color(0xff000000 | s.color);
    final dim = !s.available;
    return Positioned(
      left: x - 60,
      top: y - _icon / 2 - 4,
      width: 120,
      child: Opacity(
        opacity: dim ? 0.4 : 1,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            AnimatedScale(
              scale: selected ? 1.18 : 1,
              duration: const Duration(milliseconds: 90),
              child: Container(
                width: _icon,
                height: _icon,
                decoration: BoxDecoration(
                  shape: BoxShape.circle,
                  gradient: RadialGradient(
                    center: const Alignment(-0.35, -0.4),
                    colors: [
                      Color.lerp(color, Colors.white, 0.35)!,
                      color,
                      Color.lerp(color, Colors.black, 0.35)!,
                    ],
                    stops: const [0, 0.6, 1],
                  ),
                  border: Border.all(
                    color: selected
                        ? Colors.white
                        : (s.out ? const Color(0xffffe08a) : Colors.white38),
                    width: selected || s.out ? 3 : 1.5,
                  ),
                ),
                alignment: Alignment.center,
                child: Text(
                  s.kind == WheelSlotKind.bird ? '▲' : (s.rideable ? '◆' : ''),
                  style: const TextStyle(color: Colors.white, fontSize: 16),
                ),
              ),
            ),
            const SizedBox(height: 4),
            Text(
              '${i + 1}  ${s.name}',
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
              style: TextStyle(
                color: Colors.white,
                fontSize: 13,
                fontWeight: selected ? FontWeight.bold : FontWeight.normal,
                shadows: const [Shadow(blurRadius: 3)],
              ),
            ),
            if (dim)
              const Text(
                'no puede aquí',
                style: TextStyle(color: Colors.white70, fontSize: 10),
              ),
          ],
        ),
      ),
    );
  }
}

/// Quién está afuera (abajo a la izquierda): icono de color y nombre, y
/// «V» para recordar la rueda (`criaturas.md` §7.4).
class CompanionOutView extends StatelessWidget {
  const CompanionOutView({super.key, required this.out});
  final ValueNotifier<WheelSlot?> out;

  @override
  Widget build(BuildContext context) => ValueListenableBuilder<WheelSlot?>(
    valueListenable: out,
    builder: (context, s, _) {
      if (s == null) return const SizedBox.shrink();
      final color = Color(0xff000000 | s.color);
      // Igual para el ave que para cualquier criatura
      // (`fauna_por_planeta.md` §5).
      final what = s.available ? 'Afuera: ${s.name}' : s.name;
      // Qué hace, debajo y más chico (`loop_criaturas.md` §5.1): en una
      // línea no cabía junto a la barra a 720p.
      final role = !s.available
          ? null
          : (s.rideable ? 'se monta' : 'te acompaña');
      final k = UiScale.of(context);
      // Píldora de papel con la tecla de la rueda (`ui.md`).
      return AnimatedSwitcher(
        duration: UiMotion.enter,
        child: UiCard(
          key: ValueKey('$what$role'),
          radius: UiRadius.lg,
          padding: EdgeInsets.fromLTRB(
            UiSpace.sm * k,
            UiSpace.xs * k,
            UiSpace.md * k,
            UiSpace.xs * k,
          ),
          child: Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              Container(
                width: 20 * k,
                height: 20 * k,
                decoration: BoxDecoration(
                  shape: BoxShape.circle,
                  color: color,
                  border: Border.all(color: UiColors.ink, width: 1.5 * k),
                ),
              ),
              SizedBox(width: UiSpace.sm * k),
              Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(what, style: UiText.body(k)),
                  if (role != null)
                    Text(role, style: UiText.detail(k, color: UiColors.moss)),
                ],
              ),
              SizedBox(width: UiSpace.md * k),
              const UiKey('V'),
              SizedBox(width: UiSpace.xs * k),
              Text('cambiar', style: UiText.detail(k)),
            ],
          ),
        ),
      );
    },
  );
}
