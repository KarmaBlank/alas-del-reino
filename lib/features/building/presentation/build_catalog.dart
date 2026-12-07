import 'package:flutter/widgets.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../../inventory/presentation/icon_atlas.dart';
import '../domain/pieces.dart';
import 'building_controller.dart';
import 'building_icons.dart';

/// El catálogo del martillo (`construccion.md` §2): pestañas por categoría
/// y las piezas de cada una con su costo. Clic elige y cierra; Q o Esc
/// cierran. [onClose] vuelve a capturar el mouse.
class BuildCatalog extends StatefulWidget {
  const BuildCatalog({super.key, required this.controller, this.onClose});

  final BuildingController controller;
  final VoidCallback? onClose;

  @override
  State<BuildCatalog> createState() => _BuildCatalogState();
}

class _BuildCatalogState extends State<BuildCatalog> {
  PieceCategory? _tab;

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
    final tab = _tab ?? sel.category;
    final pieces = Pieces.inCategory(tab);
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
                  for (final cat in PieceCategory.values)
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
                        child: Text(cat.label, style: UiText.body(k)),
                      ),
                    ),
                ],
              ),
              SizedBox(height: UiSpace.lg * k),
              Wrap(
                spacing: UiSpace.sm * k,
                runSpacing: UiSpace.sm * k,
                children: [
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
              const UiKeyLegend([
                ('G', 'grilla sí / no'),
                ('R · Rueda', 'girar'),
                ('F', 'copiar la apuntada'),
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
