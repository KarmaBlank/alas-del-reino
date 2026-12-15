import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import '../domain/chest_rules.dart';
import 'chest_storage.dart';
import 'storage_grid.dart';

/// El panel del cofre (`inventario.md` §4): el cofre a la izquierda y la
/// mochila a la derecha, con filtro, buscador y orden en cada lado; la
/// pila arriba; tipo y nivel del cofre; depositar y tomar. Teclado y
/// ratón.
class ChestPanel extends StatelessWidget {
  const ChestPanel({
    super.key,
    required this.storage,
    required this.refresh,
    this.onClose,
  });

  final ChestStorage storage;

  /// Lo que cambia el contenido (revisión de la construcción y del
  /// inventario).
  final Listenable refresh;
  final VoidCallback? onClose;

  static const _cell = 50.0;

  @override
  Widget build(BuildContext context) => ListenableBuilder(
    listenable: Listenable.merge([
      refresh,
      storage.tick,
      storage.chestFilter,
      storage.bagFilter,
    ]),
    builder: (context, _) {
      final chest = storage.chest;
      if (chest == null) return const SizedBox.shrink();
      final k = UiScale.of(context);
      final gridW = 8 * _cell * k + 7 * UiSpace.xs * k;
      return UiPanel(
        open: true,
        title: ChestRules.title(storage.meta),
        closeHint: 'Esc cerrar',
        onClose: onClose,
        maxWidth: 1100,
        maxHeight: 1000,
        child: SingleChildScrollView(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            mainAxisSize: MainAxisSize.min,
            children: [
              Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                mainAxisSize: MainAxisSize.min,
                children: [
                  _chestSide(context, chest, gridW, k),
                  SizedBox(width: UiSpace.xl * k),
                  _bagSide(context, gridW, k),
                ],
              ),
              SizedBox(height: UiSpace.sm * k),
              StorageTip(
                inv: storage.hover != null
                    ? (storage.hover! >= 1000 ? storage.host.inventory : chest)
                    : (storage.side == 0 ? chest : storage.host.inventory),
                index: storage.hover != null
                    ? storage.hover! % 1000
                    : storage.focus,
              ),
              const UiKeyLegend([
                ('Clic', 'pasar al otro lado'),
                ('Tab', 'cambiar de lado'),
                ('K', 'depositar'),
                ('T', 'tomar lo filtrado'),
                ('R', 'ordenar'),
                ('U', 'mejorar'),
                ('/', 'buscar'),
              ]),
            ],
          ),
        ),
      );
    },
  );

  Widget _chestSide(
    BuildContext context,
    Inventory chest,
    double gridW,
    double k,
  ) {
    final s = storage;
    final stack = s.stack;
    final meta = s.meta;
    final missing = s.upgradeMissing;
    return SizedBox(
      width: gridW,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        mainAxisSize: MainAxisSize.min,
        children: [
          // La pila (§7): pestañas con su número.
          if (stack.length > 1) ...[
            Wrap(
              spacing: UiSpace.xs * k,
              runSpacing: UiSpace.xs * k,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                for (var i = 0; i < stack.length; i++) ...[
                  UiKey('${i + 1}'),
                  UiChip(
                    label: ChestStorage.stackLabel(i, stack.length),
                    selected: stack[i] == s.chestId,
                    onTap: () => s.openStack(i),
                  ),
                ],
              ],
            ),
            SizedBox(height: UiSpace.sm * k),
          ],
          Row(
            children: [
              Expanded(
                child: Text(
                  'Nivel ${meta.level} · ${s.usage}',
                  style: UiText.body(k),
                ),
              ),
              UiChip(
                label: 'Tipo: ${meta.tag?.label ?? 'Auto'}',
                selected: meta.tag != null,
                onTap: s.cycleTag,
              ),
            ],
          ),
          // Lo de los trabajadores (`progresion_y_automatizacion.md` §4.2).
          SizedBox(height: UiSpace.xs * k),
          Wrap(
            spacing: UiSpace.sm * k,
            runSpacing: UiSpace.xs * k,
            children: [
              UiChip(
                label: 'Filtro: ${meta.filter.label}',
                selected: meta.filter != ChestFilter.all,
                onTap: s.cycleFilter,
              ),
              UiChip(
                label: s.haulLabel,
                selected: meta.haul != null,
                onTap: s.cycleHaul,
              ),
            ],
          ),
          SizedBox(height: UiSpace.xs * k),
          _upgradeLine(missing, meta, k),
          SizedBox(height: UiSpace.sm * k),
          StorageToolbar(
            inv: chest,
            filter: s.chestFilter,
            onSort: (key) {
              s.side = 0;
              s.sort(key);
            },
            width: gridW,
          ),
          SizedBox(height: UiSpace.sm * k),
          StorageGrid(
            inv: chest,
            filter: s.chestFilter,
            cell: _cell,
            focus: s.side == 0 ? s.focus : null,
            onTap: s.tapChest,
            onHover: (i) {
              s.hover = i;
              s.tick.value++;
            },
          ),
          SizedBox(height: UiSpace.sm * k),
          Wrap(
            spacing: UiSpace.sm * k,
            runSpacing: UiSpace.xs * k,
            children: [
              UiButton(
                label: 'Depositar  [K]',
                primary: true,
                onTap: s.deposit,
              ),
              UiButton(label: 'Tomar  [T]', onTap: s.takeFiltered),
            ],
          ),
        ],
      ),
    );
  }

  Widget _upgradeLine(Map<String, int>? missing, ChestMeta meta, double k) {
    if (missing == null) {
      return Text('Nivel máximo', style: UiText.detail(k));
    }
    final next = meta.level + 1;
    final cost = ChestRules.costTo(next).entries
        .map((e) => '${Items.of(e.key).name.toLowerCase()} ${e.value}')
        .join(', ');
    final can = missing.isEmpty && !storage.needsWorkbench;
    return Row(
      children: [
        Expanded(
          child: Text(
            storage.needsWorkbench
                ? 'Nivel $next (${ChestRules.slotsAt(next)} casillas): '
                      'pide una mesa de trabajo en la base'
                : 'Nivel $next (${ChestRules.slotsAt(next)} casillas): $cost',
            style: UiText.detail(
              k,
              color: can ? UiColors.inkMuted : UiColors.ember,
            ),
          ),
        ),
        SizedBox(width: UiSpace.sm * k),
        UiButton(label: 'Mejorar  [U]', enabled: can, onTap: storage.upgrade),
      ],
    );
  }

  Widget _bagSide(BuildContext context, double gridW, double k) {
    final s = storage;
    final bag = s.host.inventory;
    return SizedBox(
      width: gridW,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        mainAxisSize: MainAxisSize.min,
        children: [
          Text('Mochila', style: UiText.subtitle(k)),
          SizedBox(height: UiSpace.xs * k),
          Text('La barra (1–8) no se deposita', style: UiText.detail(k)),
          SizedBox(height: UiSpace.sm * k),
          StorageToolbar(
            inv: bag,
            filter: s.bagFilter,
            from: Inventory.hotbarSize,
            onSort: (key) {
              s.side = 1;
              s.sort(key);
            },
            width: gridW,
          ),
          SizedBox(height: UiSpace.sm * k),
          StorageGrid(
            inv: bag,
            filter: s.bagFilter,
            from: Inventory.hotbarSize,
            cell: _cell,
            focus: s.side == 1 ? s.focus : null,
            onTap: s.tapBag,
            onHover: (i) {
              s.hover = i == null ? null : 1000 + i;
              s.tick.value++;
            },
          ),
        ],
      ),
    );
  }
}
