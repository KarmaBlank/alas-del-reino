import 'package:flutter/widgets.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../../inventory/presentation/icon_atlas.dart';
import '../domain/blueprints.dart';
import '../domain/pieces.dart';
import 'building_controller.dart';
import 'building_icons.dart';
import '../../../core/session/paused_features.dart';

/// El catálogo del martillo (`construccion.md` §2): pestañas por categoría
/// y las piezas de cada una con su costo, más la de **Planos** (§9). Clic
/// elige y cierra; Q o Esc cierran. [onClose] vuelve a capturar el mouse.
class BuildCatalog extends StatefulWidget {
  const BuildCatalog({super.key, required this.controller, this.onClose});

  final BuildingController controller;
  final VoidCallback? onClose;

  @override
  State<BuildCatalog> createState() => _BuildCatalogState();
}

class _BuildCatalogState extends State<BuildCatalog> {
  /// La pestaña: una [PieceCategory] o [_plansTab].
  Object? _tab;
  static const _plansTab = 'planos';

  BuildingController get c => widget.controller;

  void _close() {
    c.catalog.value = false;
    widget.onClose?.call();
  }

  @override
  Widget build(BuildContext context) {
    return ValueListenableBuilder<bool>(
      valueListenable: c.catalog,
      builder: (context, open, _) => open ? _sheet(context) : const SizedBox(),
    );
  }

  Widget _sheet(BuildContext context) {
    final k = UiScale.of(context);
    final sel = c.selectedPiece;
    final tab = _tab ?? (c.plan != null ? _plansTab : sel.category);
    final pieces =
        tab is PieceCategory
            ? [
                for (final p in Pieces.inCategory(tab))
                  // El altar de carreras, en pausa (dueño 2026-12-11).
                  if (!(Paused.races && p.id == Pieces.altar)) p,
              ]
            : const <PieceDef>[];
    return Stack(children: [
      Positioned.fill(
        child: GestureDetector(
          onTap: _close,
          child: const ColoredBox(color: UiColors.scrim),
        ),
      ),
      Center(
        child: UiEnter(
          child: Container(
            width: 760 * k,
            padding: EdgeInsets.all(UiSpace.xl * k),
            decoration: BoxDecoration(
              color: UiColors.paperSolid,
              borderRadius: BorderRadius.circular(UiRadius.lg * k),
              border: Border.all(color: UiColors.inkSoft, width: 1.6 * k),
              boxShadow: UiShadows.card(k),
            ),
            child: Column(mainAxisSize: MainAxisSize.min, children: [
              Row(children: [
                Text('Piezas', style: UiText.title(k)),
                const Spacer(),
                GestureDetector(
                  onTap: _close,
                  child: const UiKeyHint(keyLabel: 'Q', action: 'cerrar'),
                ),
              ]),
              SizedBox(height: UiSpace.md * k),
              // Pestañas.
              Wrap(
                spacing: UiSpace.xs * k,
                runSpacing: UiSpace.xs * k,
                children: [
                  for (final (Object cat, String label) in [
                    for (final cc in PieceCategory.values)
                      if (cc.inCatalog) (cc, cc.label),
                    (_plansTab, 'Planos'),
                  ])
                    GestureDetector(
                      onTap: () => setState(() => _tab = cat),
                      child: Container(
                        padding: EdgeInsets.symmetric(
                            horizontal: UiSpace.md * k,
                            vertical: UiSpace.xs * k),
                        decoration: BoxDecoration(
                          color: cat == tab
                              ? UiColors.paperDeep
                              : UiColors.paper,
                          borderRadius:
                              BorderRadius.circular(UiRadius.sm * k),
                          border: Border.all(
                            color: cat == tab
                                ? UiColors.gold
                                : UiColors.inkFaint,
                            width: (cat == tab ? 2.4 : 1.2) * k,
                          ),
                        ),
                        child: Text(label, style: UiText.body(k)),
                      ),
                    ),
                ],
              ),
              SizedBox(height: UiSpace.lg * k),
              Wrap(
                spacing: UiSpace.sm * k,
                runSpacing: UiSpace.sm * k,
                children: [
                  if (tab == _plansTab)
                    for (final b in [...Blueprints.all, ...c.myPlans])
                      GestureDetector(
                        onTap: () {
                          c.selectPlan(b);
                          _close();
                        },
                        onSecondaryTap: c.myPlans.contains(b)
                            ? () => setState(() => c.removePlan(b))
                            : null,
                        child: _PlanCell(b,
                            selected: identical(c.plan, b),
                            mine: c.myPlans.contains(b),
                            missing: c.missingFor(b.cost),
                            k: k),
                      ),
                  for (final p in pieces)
                    GestureDetector(
                      onTap: () {
                        c.select(Pieces.indexOf(p.id));
                        _close();
                      },
                      child: _CatalogCell(p, selected: p.id == sel.id, k: k),
                    ),
                ],
              ),
              SizedBox(height: UiSpace.lg * k),
              if (tab == _plansTab)
                Padding(
                  padding: EdgeInsets.only(bottom: UiSpace.sm * k),
                  child: Text(
                    'Clic proyecta un andamio azul (se asienta solo, con '
                    'cimiento si hace falta); clic en cada pieza o Enter para '
                    'todas; Supr quita el andamio. Ctrl+C en dos esquinas '
                    'guarda un plano tuyo (clic derecho aquí lo borra).',
                    style: UiText.detail(k),
                  ),
                ),
              const UiKeyLegend([
                ('G', 'grilla sí / no'),
                ('R · Rueda', 'girar'),
                ('F', 'copiar la apuntada'),
                ('Ctrl+C', 'plano propio'),
                ('Ctrl+Z', 'deshacer'),
              ]),
            ]),
          ),
        ),
      ),
    ]);
  }
}

class _CatalogCell extends StatelessWidget {
  const _CatalogCell(this.def, {required this.selected, required this.k});

  final PieceDef def;
  final bool selected;
  final double k;

  @override
  Widget build(BuildContext context) {
    final size = 64 * k;
    return SizedBox(
      width: 112 * k,
      child: Column(mainAxisSize: MainAxisSize.min, children: [
        Container(
          width: size,
          height: size,
          decoration: BoxDecoration(
            color: UiColors.paper,
            borderRadius: BorderRadius.circular(size * 0.18),
            border: Border.all(
              color: selected ? UiColors.gold : UiColors.inkSoft,
              width: selected ? 3 : 1.4,
            ),
          ),
          padding: EdgeInsets.all(size * 0.12),
          child: CustomPaint(painter: PieceIconPainter(def.id)),
        ),
        SizedBox(height: UiSpace.xs * k),
        Text(def.name,
            textAlign: TextAlign.center,
            maxLines: 2,
            style: UiText.detail(k, color: UiColors.ink)),
        Row(mainAxisSize: MainAxisSize.min, children: [
          for (final e in def.cost.entries) ...[
            ItemIcon(e.key, size: 16 * k),
            Text('${e.value} ', style: UiText.detail(k)),
          ],
        ]),
      ]),
    );
  }
}

class _PlanCell extends StatelessWidget {
  const _PlanCell(this.plan,
      {required this.selected,
      required this.mine,
      required this.missing,
      required this.k});

  final Blueprint plan;
  final bool selected, mine;

  /// Lo que falta para construirlo entero (§9.2).
  final Map<String, int> missing;
  final double k;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 220 * k,
      padding: EdgeInsets.all(UiSpace.sm * k),
      decoration: BoxDecoration(
        color: UiColors.paper,
        borderRadius: BorderRadius.circular(UiRadius.md * k),
        border: Border.all(
          color: selected ? UiColors.gold : UiColors.inkSoft,
          width: selected ? 3 : 1.4,
        ),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        mainAxisSize: MainAxisSize.min,
        children: [
          Text(plan.name, style: UiText.body(k)),
          Text(
            '${plan.width} × ${plan.depth} celdas · ${plan.pieces.length} '
            'piezas${mine ? ' · tuyo' : ''}',
            style: UiText.detail(k),
          ),
          SizedBox(height: UiSpace.xs * k),
          // Costo total; en rojo, lo que falta.
          Wrap(
            spacing: UiSpace.xs * k,
            runSpacing: 2 * k,
            children: [
              for (final e in plan.cost.entries)
                Row(mainAxisSize: MainAxisSize.min, children: [
                  ItemIcon(e.key, size: 16 * k),
                  Text(
                    missing.containsKey(e.key)
                        ? '${e.value} (faltan ${missing[e.key]})'
                        : '${e.value}',
                    style: UiText.detail(k,
                        color: missing.containsKey(e.key)
                            ? UiColors.ember
                            : UiColors.inkMuted),
                  ),
                ]),
            ],
          ),
          if (missing.isEmpty)
            Text('Tienes todo', style: UiText.detail(k, color: UiColors.moss)),
        ],
      ),
    );
  }
}
