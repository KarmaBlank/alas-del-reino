import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../inventory/presentation/icon_atlas.dart';
import '../../menu/domain/character_sheet.dart';
import '../domain/storage_category.dart';

/// Filtro, búsqueda y orden de una grilla (`inventario.md` §2–§3). Vive
/// lo que dura el panel; la grilla solo dibuja.
class StorageFilter extends ChangeNotifier {
  StorageCategory? _category;
  String _query = '';
  StorageSort _sort = StorageSort.type;
  final TextEditingController search = TextEditingController();
  final FocusNode searchFocus = FocusNode(debugLabel: 'buscar');

  StorageFilter() {
    search.addListener(() {
      if (search.text == _query) return;
      _query = search.text;
      notifyListeners();
    });
  }

  StorageCategory? get category => _category;
  String get query => _query;
  StorageSort get sort => _sort;

  set category(StorageCategory? c) {
    if (c == _category) return;
    _category = c;
    notifyListeners();
  }

  set sort(StorageSort s) {
    if (s == _sort) return;
    _sort = s;
    notifyListeners();
  }

  /// Si [id] pasa el filtro.
  bool shows(String id) =>
      StorageQuery.matches(id, filter: _category, query: _query);

  bool get active => _category != null || _query.trim().isNotEmpty;

  /// Las casillas de [inv] desde [from] en el orden en que se dibujan:
  /// sin filtro, todas; con filtro, solo las que coinciden, juntas y en su
  /// orden (lo demás se esconde: §1).
  List<int> order(Inventory inv, {int from = 0}) => [
    for (var i = from; i < inv.size; i++)
      if (!active || (inv.slots[i] != null && shows(inv.slots[i]!.id))) i,
  ];

  /// La categoría siguiente (Todo → Materiales → … → Todo).
  void nextCategory(int delta) {
    const all = StorageCategory.values;
    final i = _category == null ? -1 : all.indexOf(_category!);
    final n = (i + 1 + delta) % (all.length + 1);
    category = n == 0 ? null : all[n - 1];
  }

  /// Esc: vacía la búsqueda; devuelve false si ya estaba vacía.
  bool clear() {
    if (_query.isEmpty && _category == null) return false;
    search.clear();
    _query = '';
    _category = null;
    searchFocus.unfocus();
    notifyListeners();
    return true;
  }

  @override
  void dispose() {
    search.dispose();
    searchFocus.dispose();
    super.dispose();
  }
}

/// Una casilla bonita (como Ecos, en papel): el ícono grande, el número
/// abajo a la derecha, borde de oro con foco y atenuada si no pasa el
/// filtro.
class StorageCell extends StatelessWidget {
  const StorageCell({
    super.key,
    required this.stack,
    required this.size,
    this.focused = false,
    this.held = false,
    this.dimmed = false,
  });

  final ItemStack? stack;
  final double size;
  final bool focused, held, dimmed;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final s = stack;
    return AnimatedOpacity(
      duration: UiMotion.quick,
      opacity: dimmed ? 0.28 : 1,
      child: AnimatedContainer(
        duration: UiMotion.quick,
        width: size,
        height: size,
        decoration: BoxDecoration(
          color: held
              ? UiColors.gold.withValues(alpha: 0.25)
              : s == null
              ? UiColors.paperDeep
              : UiColors.paper,
          borderRadius: BorderRadius.circular(UiRadius.sm * k),
          border: Border.all(
            color: focused || held ? UiColors.gold : UiColors.inkFaint,
            width: (focused || held ? 2.4 : 1.2) * k,
          ),
        ),
        child: s == null
            ? null
            : Stack(
                children: [
                  Center(child: ItemIcon(s.id, size: size * 0.72)),
                  if (s.count > 1)
                    Positioned(
                      right: 3 * k,
                      bottom: 1 * k,
                      child: Text(
                        '${s.count}',
                        style: UiText.detail(
                          k,
                          color: UiColors.ink,
                        ).copyWith(fontWeight: FontWeight.w700),
                      ),
                    ),
                ],
              ),
      ),
    );
  }
}

/// La grilla de [inv] desde la casilla [from], en [columns] columnas.
/// Clic, clic derecho y pasar el mouse se avisan con el índice real.
class StorageGrid extends StatelessWidget {
  const StorageGrid({
    super.key,
    required this.inv,
    required this.filter,
    this.from = 0,
    this.columns = 8,
    this.cell = 50,
    this.focus,
    this.held,
    this.onTap,
    this.onSecondary,
    this.onHover,
  });

  final Inventory inv;
  final StorageFilter filter;
  final int from, columns;

  /// Lado de la casilla a 1080p (px).
  final double cell;
  final int? focus, held;
  final ValueChanged<int>? onTap, onSecondary;
  final ValueChanged<int?>? onHover;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final size = cell * k;
    final gap = UiSpace.xs * k;
    // Con filtro, lo que coincide va junto al principio y lo demás se
    // esconde; los huecos que quedan mantienen el tamaño de la grilla.
    final order = filter.order(inv, from: from);
    final blanks = inv.size - from - order.length;
    return SizedBox(
      width: columns * size + (columns - 1) * gap,
      child: Wrap(
        spacing: gap,
        runSpacing: gap,
        children: [
          for (final i in order)
            MouseRegion(
              onEnter: (_) => onHover?.call(i),
              onExit: (_) => onHover?.call(null),
              child: GestureDetector(
                onTap: onTap == null ? null : () => onTap!(i),
                onSecondaryTap: onSecondary == null
                    ? null
                    : () => onSecondary!(i),
                child: StorageCell(
                  key: ValueKey(i),
                  stack: inv.slots[i],
                  size: size,
                  focused: i == focus,
                  held: i == held,
                ),
              ),
            ),
          for (var b = 0; b < blanks; b++)
            StorageCell(stack: null, size: size, dimmed: true),
        ],
      ),
    );
  }
}

/// Filtro (píldoras con cuántas hay), buscador y orden (§2–§3).
class StorageToolbar extends StatelessWidget {
  const StorageToolbar({
    super.key,
    required this.inv,
    required this.filter,
    this.from = 0,
    this.onSort,
    this.width,
  });

  final Inventory inv;
  final StorageFilter filter;
  final int from;

  /// Elegir un orden (null: no se ordena aquí).
  final ValueChanged<StorageSort>? onSort;

  /// Ancho de la grilla (px reales).
  final double? width;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final counts = StorageQuery.counts(inv, from: from);
    return SizedBox(
      width: width,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        mainAxisSize: MainAxisSize.min,
        children: [
          Wrap(
            spacing: UiSpace.xs * k,
            runSpacing: UiSpace.xs * k,
            children: [
              UiChip(
                label: 'Todo',
                selected: filter.category == null,
                onTap: () => filter.category = null,
              ),
              for (final c in StorageCategory.values)
                if ((counts[c] ?? 0) > 0 || filter.category == c)
                  UiChip(
                    label: '${c.label} ${counts[c] ?? 0}',
                    selected: filter.category == c,
                    onTap: () => filter.category = c,
                  ),
            ],
          ),
          SizedBox(height: UiSpace.sm * k),
          SizedBox(
            width: double.infinity,
            height: 38 * k,
            child: UiPaperTheme(
              child: TextField(
                controller: filter.search,
                focusNode: filter.searchFocus,
                style: UiText.body(k),
                decoration: InputDecoration(
                  isDense: true,
                  hintText: 'Buscar…  ( / )',
                  hintStyle: UiText.detail(k),
                  prefixIcon: Icon(
                    Icons.search,
                    size: 18 * k,
                    color: UiColors.inkMuted,
                  ),
                  contentPadding: EdgeInsets.symmetric(
                    horizontal: UiSpace.sm * k,
                    vertical: UiSpace.xs * k,
                  ),
                ),
              ),
            ),
          ),
          if (onSort != null) ...[
            SizedBox(height: UiSpace.sm * k),
            Wrap(
              spacing: UiSpace.xs * k,
              runSpacing: UiSpace.xs * k,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                Text('Ordenar', style: UiText.detail(k)),
                for (final s in StorageSort.values)
                  UiChip(
                    label: s.label,
                    selected: filter.sort == s,
                    onTap: () {
                      filter.sort = s;
                      onSort!(s);
                    },
                  ),
              ],
            ),
          ],
        ],
      ),
    );
  }
}

/// La ficha de lo que está bajo el mouse o el foco (§1): nombre,
/// categoría y cuántas hay en total; debajo, para qué sirve si es arma,
/// equipo o herramienta. Alto fijo y sin fundido cruzado:
/// al pasar rápido de una casilla a otra dos fichas no se enciman.
class StorageTip extends StatelessWidget {
  const StorageTip({
    super.key,
    required this.inv,
    required this.index,
    this.worn = (armor: null, trinket: null),
  });
  final Inventory inv;

  /// Lo que llevas puesto, para comparar.
  final ({String? armor, String? trinket}) worn;
  final int? index;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final i = index;
    final s = i == null || i < 0 || i >= inv.size ? null : inv.slots[i];
    return SizedBox(
      height: 48 * k,
      child: s == null
          ? const SizedBox.shrink()
          : Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text.rich(
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  TextSpan(
                    children: [
                      TextSpan(
                        text: Items.of(s.id).name,
                        style: UiText.body(
                          k,
                        ).copyWith(fontWeight: FontWeight.w700),
                      ),
                      TextSpan(
                        text:
                            '  ·  ${StorageCategory.of(s.id).label}'
                            '  ·  ${inv.count(s.id)} en total',
                        style: UiText.detail(k),
                      ),
                    ],
                  ),
                ),
                Text(
                  CharacterSheet.itemLines(
                    s.id,
                    armor: worn.armor,
                    trinket: worn.trinket,
                  ).join('  ·  '),
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: UiText.detail(k),
                ),
              ],
            ),
    );
  }
}
