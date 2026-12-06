import 'package:flutter/widgets.dart';
import 'package:material_ui/material_ui.dart';

import '../domain/item_catalog.dart';
import '../domain/loot_feed.dart';
import 'icon_atlas.dart';
import 'inventory_ui.dart';

/// La pila de avisos de botín, abajo a la izquierda (`recursos.md` §8.2):
/// ícono, «+N Nombre» y el total. Se redibuja solo mientras hay avisos.
class LootFeedView extends StatelessWidget {
  const LootFeedView({
    super.key,
    required this.feed,
    required this.frame,
    required this.clock,
  });

  final LootFeed feed;

  /// Sube cada cuadro mientras haya avisos.
  final ValueNotifier<int> frame;

  /// El reloj con el que se cargan los avisos.
  final double Function() clock;

  @override
  Widget build(BuildContext context) {
    final k = uiScale(context);
    return RepaintBoundary(
      child: ValueListenableBuilder<int>(
        valueListenable: frame,
        builder: (context, _, _) {
          final now = clock();
          return Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              for (final e in feed.entries) _row(e, now, k),
            ],
          );
        },
      ),
    );
  }

  Widget _row(LootEntry e, double now, double k) {
    final a = LootFeed.alpha(e, now);
    final pulse = LootFeed.pulse(e, now);
    final name = Items.of(e.id).name;
    return Opacity(
      opacity: a,
      child: Transform.translate(
        // Entra deslizándose desde la izquierda.
        offset: Offset(-14 * k * (1 - a), 0),
        child: Padding(
          padding: EdgeInsets.only(top: 4 * k),
          child: Container(
            padding: EdgeInsets.fromLTRB(6 * k, 3 * k, 12 * k, 3 * k),
            decoration: BoxDecoration(
              color: Notebook.paper,
              borderRadius: BorderRadius.circular(10),
              border: Border.all(
                color: Color.lerp(Notebook.inkSoft, Notebook.gold, pulse)!,
                width: 1.6 + pulse * 1.2,
              ),
            ),
            child: Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                ItemIcon(e.id, size: 28 * k),
                SizedBox(width: 8 * k),
                Transform.scale(
                  scale: 1 + 0.12 * pulse,
                  alignment: Alignment.centerLeft,
                  child: Text('+${e.amount} $name',
                      style: Notebook.text(15 * k, bold: true)),
                ),
                SizedBox(width: 10 * k),
                Text('${e.total}',
                    style: Notebook.text(13 * k, color: Notebook.inkSoft)),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
