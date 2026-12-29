import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter/gestures.dart';
import 'package:material_ui/material_ui.dart';
import 'package:flutter/services.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../../menu/domain/character_sheet.dart';
import '../../storage/domain/storage_category.dart';
import '../../storage/presentation/storage_grid.dart';
import '../domain/inventory.dart';
import '../domain/item_catalog.dart';
import '../domain/recipe_search.dart';
import '../domain/recipes.dart';
import 'icon_atlas.dart';
import 'recipe_list.dart';
import 'recipe_photo.dart';

/// Lo que la UI del inventario necesita del juego (`recursos.md` §8). La
/// UI no conoce el mundo: solo lee estos valores y llama estas acciones.
abstract interface class InventoryUiModel {
  Inventory get inventory;

  /// Sube cuando cambia el inventario o las recetas (rearmar).
  ValueListenable<int> get revision;
  ValueListenable<int> get selected;
  ValueListenable<bool> get open;
  ValueListenable<String?> get prompt;
  ValueListenable<List<String>> get toasts;

  /// Lo elegido en la barra y qué hace, un momento (o null).
  ValueListenable<String?> get slotHint;
  ValueListenable<bool> get hudVisible;

  /// 0..1: barra tenue montado o volando.
  ValueListenable<bool> get barDimmed;

  List<Recipe> get knownRecipes;
  bool nearCampfire();

  /// Junto a una mesa de trabajo (`construccion.md` §4).
  bool nearWorkbench();

  /// Lo que llevas puesto, para comparar en la ficha (§1).
  ({String? armor, String? trinket}) get worn;
  void craft(Recipe r);
  void select(int slot);
  void moveSlot(int from, int to);
  void splitSlot(int i);
  void quickMoveSlot(int i);
  void dropSlot(int i);
  /// Ordena la mochila (sin la barra) con [key] (`inventario.md` §3).
  void sortBag([StorageSort key]);
  void closeInventory();
}

// ── Estilo cuaderno de viaje (§8.1) ──────────────────────────────────

/// Atajo histórico: los colores salen de `UiColors` (`docs/specs/ui.md`).
/// Lo nuevo usa `lib/core/ui/` directamente.
abstract final class Notebook {
  static const paper = UiColors.paper;
  static const paperSolid = UiColors.paperSolid;
  static const ink = UiColors.ink;
  static const inkSoft = UiColors.inkSoft;
  static const gold = UiColors.gold;
  static const missing = UiColors.missing;

  static TextStyle text(double size, {bool bold = false, Color? color}) =>
      TextStyle(
        color: color ?? ink,
        fontSize: size,
        fontWeight: bold ? FontWeight.w700 : FontWeight.w500,
        height: 1.15,
      );

  static BoxDecoration card({double radius = 14}) => BoxDecoration(
        color: paper,
        borderRadius: BorderRadius.circular(radius),
        border: Border.all(color: inkSoft, width: 1.6),
      );
}

/// Escala de la UI con el alto de la ventana (1 a 1080 p).
double uiScale(BuildContext context) => UiScale.of(context);

// ── Una casilla ──────────────────────────────────────────────────────

class _Slot extends StatelessWidget {
  const _Slot({
    required this.stack,
    required this.size,
    this.selected = false,
    this.focused = false,
    this.dim = false,
  });

  final ItemStack? stack;
  final double size;
  final bool selected, focused, dim;

  @override
  Widget build(BuildContext context) {
    final s = stack;
    return Container(
      width: size,
      height: size,
      decoration: BoxDecoration(
        color: Notebook.paper.withValues(alpha: dim ? 0.45 : 0.85),
        borderRadius: BorderRadius.circular(size * 0.18),
        border: Border.all(
          color: selected
              ? Notebook.gold
              : focused
                  ? Notebook.ink
                  : Notebook.inkSoft,
          width: selected || focused ? 3 : 1.4,
        ),
      ),
      child: s == null
          ? null
          : Opacity(
              opacity: dim ? 0.55 : 1,
              child: Stack(children: [
                Center(child: ItemIcon(s.id, size: size * 0.78)),
                if (s.count > 1)
                  Positioned(
                    right: size * 0.08,
                    bottom: size * 0.02,
                    child: Text('${s.count}',
                        style: Notebook.text(size * 0.28, bold: true)),
                  ),
              ]),
            ),
    );
  }
}

// ── Barra de herramientas (§4.3, §8.2) ───────────────────────────────

class HotbarView extends StatelessWidget {
  const HotbarView({super.key, required this.model});
  final InventoryUiModel model;

  @override
  Widget build(BuildContext context) {
    final k = uiScale(context);
    return ValueListenableBuilder<bool>(
      valueListenable: model.hudVisible,
      builder: (context, visible, _) => !visible
          ? const SizedBox.shrink()
          : RepaintBoundary(
              child: AnimatedBuilder(
                animation: Listenable.merge(
                    [model.revision, model.selected, model.barDimmed]),
                builder: (context, _) {
                  final inv = model.inventory;
                  final sel = model.selected.value;
                  final dim = model.barDimmed.value;
                  final row = Row(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      for (var i = 0; i < Inventory.hotbarSize; i++)
                        Padding(
                          padding: EdgeInsets.all(3 * k),
                          child: Column(mainAxisSize: MainAxisSize.min, children: [
                            _Slot(
                              stack: inv.slots[i],
                              size: 52 * k,
                              selected: i == sel,
                              dim: dim,
                            ),
                            // Sobre el mundo: claro y con sombra azulada
                            // (`ui.md` §4), si no, se pierde en el cielo.
                            Text('${i + 1}',
                                style: Notebook.text(13 * k,
                                        bold: true, color: UiColors.onWorld)
                                    .copyWith(shadows: UiShadows.text)),
                          ]),
                        ),
                    ],
                  );
                  return Column(mainAxisSize: MainAxisSize.min, children: [
                    // Lo elegido, un momento, sobre la barra (no en el
                    // centro): entra y sale con fundido (`ui.md` §5).
                    IgnorePointer(
                      child: ValueListenableBuilder<String?>(
                        valueListenable: model.slotHint,
                        builder: (context, hint, _) => AnimatedSwitcher(
                          duration: UiMotion.change,
                          child: hint == null
                              ? SizedBox(height: 26 * k)
                              : SizedBox(
                                  key: ValueKey(hint),
                                  height: 26 * k,
                                  child: Text(hint,
                                      style: Notebook.text(14 * k,
                                              bold: true,
                                              color: UiColors.onWorld)
                                          .copyWith(
                                              shadows: UiShadows.text)),
                                ),
                        ),
                      ),
                    ),
                    row,
                  ]);
                },
              ),
            ),
    );
  }
}

/// Aviso del nodo apuntado junto a la mira (§5.1).
class PromptView extends StatelessWidget {
  const PromptView({super.key, required this.model});
  final InventoryUiModel model;

  @override
  Widget build(BuildContext context) {
    // Entra y sale con fundido corto (`docs/specs/ui.md` §5).
    return RepaintBoundary(
      child: ValueListenableBuilder<String?>(
        valueListenable: model.prompt,
        builder: (context, text, _) => AnimatedSwitcher(
          duration: UiMotion.quick,
          child: text == null
              ? const SizedBox.shrink()
              : UiPrompt(text, key: ValueKey(text)),
        ),
      ),
    );
  }
}

/// Avisos cortos arriba al centro («Receta nueva…», «Mochila llena»),
/// máx. 4 (§8.2). Lo que entra a la mochila va en `LootFeedView`.
class ToastView extends StatelessWidget {
  const ToastView({super.key, required this.model});
  final InventoryUiModel model;

  @override
  Widget build(BuildContext context) {
    final k = uiScale(context);
    return RepaintBoundary(
      child: ValueListenableBuilder<List<String>>(
        valueListenable: model.toasts,
        builder: (context, list, _) => Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            for (final t in list)
              Padding(
                padding: EdgeInsets.only(bottom: 4 * k),
                child: UiToast(t),
              ),
          ],
        ),
      ),
    );
  }
}

// ── Inventario + crafteo (Tab) ───────────────────────────────────────

/// Pide al panel que mueva el foco o actúe (control y teclado).
enum PanelCommand {
  up,
  down,
  left,
  right,
  confirm,
  split,
  quick,
  drop,
  sort,

  /// / : al buscador (`inventario.md` §2).
  search,
}

class InventoryPanel extends StatefulWidget {
  const InventoryPanel({super.key, required this.model, required this.commands});
  final InventoryUiModel model;

  /// Órdenes del control o del teclado (cruceta, A, X…).
  final Stream<PanelCommand> commands;

  @override
  State<InventoryPanel> createState() => _InventoryPanelState();
}

class _InventoryPanelState extends State<InventoryPanel> {
  /// Casilla tomada con un clic (el próximo clic la suelta ahí).
  int? _held;

  /// Foco del control: casilla (0..39) o receta (1000 + índice).
  int _focus = 0;
  int? _hover;
  RecipeGroup? _tab;
  Recipe? _recipe;
  Timer? _repeat;
  StreamSubscription<PanelCommand>? _sub;

  /// Filtro, buscador y orden de la mochila (`inventario.md` §2–§3).
  final StorageFilter _filter = StorageFilter();

  /// Lo que está bajo el mouse, para la ficha.
  final ValueNotifier<int?> _tip = ValueNotifier(null);

  /// El buscador de recetas (`inventario.md` §2.1): busca en todas las
  /// pestañas.
  final TextEditingController _recipeQuery = TextEditingController();

  static const _cols = 8;

  /// Ancho de la columna de crafteo (por [uiScale]).
  static const craftingWidth = 330.0;

  @override
  void initState() {
    super.initState();
    _sub = widget.commands.listen(_command);
    _filter.addListener(_onFilter);
    _recipeQuery.addListener(_onFilter);
    RecipePhoto.typed.addListener(_photoTyped);
  }

  /// `--foto-recetas`: escribe en el buscador como si fuera el jugador.
  void _photoTyped() {
    final t = RecipePhoto.typed.value;
    if (t != null) _recipeQuery.text = t;
  }

  /// Al escribir o elegir categoría la grilla se rearma (§1).
  void _onFilter() {
    if (mounted) setState(() {});
  }

  @override
  void dispose() {
    _repeat?.cancel();
    _sub?.cancel();
    _filter.dispose();
    RecipePhoto.typed.removeListener(_photoTyped);
    _recipeQuery.dispose();
    _tip.dispose();
    super.dispose();
  }

  InventoryUiModel get m => widget.model;

  List<Recipe> get _recipes {
    final known = m.knownRecipes;
    // Con algo escrito se busca en todas las pestañas (`inventario.md` §2.1).
    if (_recipeQuery.text.trim().isNotEmpty) {
      return RecipeSearch.filter(known, _recipeQuery.text);
    }
    final tab = _tab;
    return tab == null ? known : known.where((r) => r.group == tab).toList();
  }

  void _clickSlot(int i) {
    final shift = HardwareKeyboard.instance.isShiftPressed;
    if (shift) {
      m.quickMoveSlot(i);
      _held = null;
    } else if (_held == null) {
      if (m.inventory.slots[i] != null) _held = i;
      if (i < Inventory.hotbarSize) m.select(i);
    } else {
      m.moveSlot(_held!, i);
      _held = null;
    }
    setState(() => _focus = i);
  }

  void _command(PanelCommand c) {
    if (!mounted) return;
    final inRecipes = _focus >= 1000;
    final recipes = _recipes;
    // Las flechas van por lo que se ve: con filtro, la mochila muestra
    // solo lo que coincide, junto (`inventario.md` §1).
    const bar = Inventory.hotbarSize;
    final order = _filter.order(m.inventory, from: bar);
    final count = bar + order.length;
    final pos = _focus < bar ? _focus : bar + order.indexOf(_focus).clamp(0, 1 << 30);
    int at(int p) => p < bar ? p : order[(p - bar).clamp(0, order.length - 1)];
    setState(() {
      switch (c) {
        case PanelCommand.up:
          if (inRecipes) {
            _focus = 1000 + ((_focus - 1000 - 1).clamp(0, recipes.length - 1));
          } else if (pos >= _cols) {
            _focus = at(pos - _cols);
          }
        case PanelCommand.down:
          if (inRecipes) {
            _focus = 1000 + ((_focus - 1000 + 1).clamp(0, recipes.length - 1));
          } else if (pos + _cols < count) {
            _focus = at(pos + _cols);
          }
        case PanelCommand.left:
          if (inRecipes) {
            _focus = _cols - 1;
          } else if (pos % _cols > 0) {
            _focus = at(pos - 1);
          }
        case PanelCommand.right:
          if (!inRecipes && pos % _cols == _cols - 1 && recipes.isNotEmpty) {
            _focus = 1000;
          } else if (!inRecipes && pos + 1 < count) {
            _focus = at(pos + 1);
          }
        case PanelCommand.confirm:
          if (inRecipes) {
            if (recipes.isNotEmpty) {
              final r = recipes[(_focus - 1000).clamp(0, recipes.length - 1)];
              _recipe = r;
              m.craft(r);
            }
          } else {
            _clickSlot(_focus);
          }
        case PanelCommand.split:
          if (!inRecipes) m.splitSlot(_hover ?? _focus);
        case PanelCommand.quick:
          if (!inRecipes) m.quickMoveSlot(_hover ?? _focus);
        case PanelCommand.drop:
          if (!inRecipes) m.dropSlot(_hover ?? _focus);
        case PanelCommand.sort:
          m.sortBag(_filter.sort);
        case PanelCommand.search:
          _filter.searchFocus.requestFocus();
      }
      if (_focus >= 1000 && recipes.isNotEmpty) {
        _recipe = recipes[(_focus - 1000).clamp(0, recipes.length - 1)];
      }
    });
  }

  void _startRepeat(Recipe r) {
    m.craft(r);
    _repeat?.cancel();
    _repeat = Timer.periodic(const Duration(milliseconds: 250), (_) {
      if (!Crafting.inTab(r) ||
          !Crafting.canCraft(r, m.inventory,
              nearCampfire: m.nearCampfire(),
              nearWorkbench: m.nearWorkbench())) {
        _repeat?.cancel();
        return;
      }
      m.craft(r);
    });
  }

  @override
  Widget build(BuildContext context) {
    final k = uiScale(context);
    return RepaintBoundary(
      child: ValueListenableBuilder<int>(
        valueListenable: m.revision,
        // Panel modal del sistema (`ui.md` R10): velo azul noche, papel
        // sólido al centro y entrada con fundido.
        builder: (context, _, _) => ColoredBox(
          color: UiColors.scrim,
          child: Center(
            child: UiEnter(
              child: Container(
                padding: EdgeInsets.all(UiSpace.xl * k),
                decoration: BoxDecoration(
                  color: UiColors.paperSolid,
                  borderRadius: BorderRadius.circular(UiRadius.lg * k),
                  border: Border.all(color: UiColors.inkSoft, width: 1.6 * k),
                  boxShadow: UiShadows.card(k),
                ),
                // El crafteo mide lo mismo que la mochila: su lista llega
                // hasta el fondo del panel (`inventario.md` §2.1). La
                // mochila da el alto; el crafteo se pone encima de su lugar.
                child: Stack(
                  children: [
                    Row(
                      mainAxisSize: MainAxisSize.min,
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        _grid(k),
                        SizedBox(width: UiSpace.xl * k),
                        SizedBox(width: craftingWidth * k),
                      ],
                    ),
                    Positioned(
                      top: 0,
                      bottom: 0,
                      right: 0,
                      width: craftingWidth * k,
                      child: _crafting(k),
                    ),
                  ],
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }

  Widget _grid(double k) {
    final inv = m.inventory;
    final slot = 54 * k;
    Widget cell(int i) {
      final s = inv.slots[i];
      final view = _Slot(
        stack: s,
        size: slot,
        selected: i == _held || (i < Inventory.hotbarSize && i == m.selected.value && _held == null),
        focused: i == _focus || i == _hover,
      );
      return MouseRegion(
        onEnter: (_) {
          _hover = i;
          _tip.value = i;
        },
        onExit: (_) {
          _hover = _hover == i ? null : _hover;
          if (_tip.value == i) _tip.value = null;
        },
        child: DragTarget<int>(
          onAcceptWithDetails: (d) {
            m.moveSlot(d.data, i);
            setState(() => _held = null);
          },
          builder: (context, cand, _) => Listener(
            onPointerDown: (e) {
              if (e.buttons == kSecondaryMouseButton) {
                m.splitSlot(i);
              }
            },
            child: GestureDetector(
              onTap: () => _clickSlot(i),
              child: s == null
                  ? view
                  : Draggable<int>(
                      data: i,
                      feedback: Material(
                        color: Colors.transparent,
                        child: ItemIcon(s.id, size: slot * 0.8),
                      ),
                      childWhenDragging: _Slot(stack: null, size: slot),
                      onDragEnd: (d) {
                        // Soltado fuera de cualquier casilla: al suelo.
                        if (!d.wasAccepted) m.dropSlot(i);
                      },
                      child: view,
                    ),
            ),
          ),
        ),
      );
    }

    final rows = inv.size ~/ _cols;
    // Con filtro, lo que coincide se junta al principio de la mochila y lo
    // demás se esconde (`inventario.md` §1); la barra no se filtra.
    const bar = Inventory.hotbarSize;
    final order = _filter.order(inv, from: bar);
    Widget at(int p) {
      if (p < bar) return cell(p);
      if (p - bar < order.length) return cell(order[p - bar]);
      return Opacity(opacity: 0.35, child: _Slot(stack: null, size: slot));
    }
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      mainAxisSize: MainAxisSize.min,
      children: [
        Text('Mochila', style: UiText.title(k)),
        SizedBox(height: UiSpace.sm * k),
        // Filtro, buscador y orden, como en Ecos (`inventario.md` §1).
        ListenableBuilder(
          listenable: _filter,
          builder: (context, _) => StorageToolbar(
            inv: inv,
            filter: _filter,
            from: Inventory.hotbarSize,
            width: (slot + 5 * k) * _cols,
            onSort: m.sortBag,
          ),
        ),
        SizedBox(height: UiSpace.sm * k),
        for (var r = 0; r < rows; r++) ...[
          Row(mainAxisSize: MainAxisSize.min, children: [
            for (var c = 0; c < _cols; c++)
              Padding(padding: EdgeInsets.all(2.5 * k), child: at(r * _cols + c)),
          ]),
          if (r == 0)
            Padding(
              padding: EdgeInsets.symmetric(vertical: 4 * k),
              child: Container(
                  height: 1.4 * k,
                  width: (slot + 5 * k) * _cols,
                  color: UiColors.inkFaint),
            ),
        ],
        SizedBox(height: UiSpace.md * k),
        // Las teclas como teclas (`ui.md` R8).
        SizedBox(
          width: (slot + 5 * k) * _cols,
          child: const UiKeyLegend([
            ('Clic', 'tomar / soltar'),
            ('Clic der.', 'partir'),
            ('Shift + clic', 'barra ↔ mochila'),
            ('Q', 'tirar'),
            ('R', 'ordenar'),
            ('/', 'buscar'),
            ('Tab', 'cerrar'),
          ]),
        ),
        ValueListenableBuilder<int?>(
          valueListenable: _tip,
          // Con el ancho de la grilla: un texto largo ensanchaba el panel,
          // corría la casilla de debajo del mouse y todo parpadeaba.
          builder: (context, i, _) => SizedBox(
            width: (slot + 5 * k) * _cols,
            child: StorageTip(
              inv: inv,
              index: i ?? _focus,
              worn: m.worn,
            ),
          ),
        ),
      ],
    );
  }

  Widget _crafting(double k) {
    final recipes = _recipes;
    final known = m.knownRecipes;
    final groups = {for (final r in known) r.group}.toList()
      ..sort((a, b) => a.index.compareTo(b.index));
    final chosen = _recipe != null && recipes.contains(_recipe) ? _recipe : null;
    final searching = _recipeQuery.text.trim().isNotEmpty;
    String groupName(RecipeGroup g) => switch (g) {
          RecipeGroup.tools => 'Herramientas',
          RecipeGroup.fire => 'Luz y fuego',
          RecipeGroup.materials => 'Materiales',
          RecipeGroup.rest => 'Descanso',
          RecipeGroup.cooking => 'Cocina',
          RecipeGroup.mounts => 'Monturas',
          RecipeGroup.travel => 'Viaje',
        };
    return SizedBox(
      key: const ValueKey('crafteo'),
      width: craftingWidth * k,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('Crafteo', style: UiText.title(k)),
          SizedBox(height: UiSpace.sm * k),
          Wrap(spacing: UiSpace.sm * k, runSpacing: UiSpace.xs * k, children: [
            // Con una búsqueda, ninguna pestaña manda; elegir una la borra.
            _tabChip('Todo', _tab == null && !searching, () => setState(() {
                  _tab = null;
                  _recipeQuery.clear();
                }), k),
            for (final g in groups)
              _tabChip(groupName(g), _tab == g && !searching, () => setState(() {
                    _tab = g;
                    _recipeQuery.clear();
                  }), k),
          ]),
          SizedBox(height: UiSpace.sm * k),
          if (known.isEmpty)
            Text('Recoge cosas del mundo para aprender recetas: '
                'ramas, guijarros y pasto alto.',
                style: UiText.detail(k)),
          if (known.isNotEmpty) ...[
            RecipeSearchField(controller: _recipeQuery),
            SizedBox(height: UiSpace.sm * k),
          ],
          // Lo que queda hasta el fondo (10–12 recetas a 1080p sin una
          // elegida); nunca menos de dos.
          Expanded(
            child: HintedScrollList(
              key: const ValueKey('lista-recetas'),
              itemCount: recipes.length,
              empty: known.isEmpty
                  ? const SizedBox.shrink()
                  : Text('Ninguna receta coincide con «${_recipeQuery.text.trim()}».',
                      style: UiText.detail(k)),
              itemBuilder: (context, i) {
                final r = recipes[i];
                final ok = Crafting.inTab(r) &&
                    Crafting.canCraft(r, m.inventory,
                        nearCampfire: m.nearCampfire(),
                        nearWorkbench: m.nearWorkbench());
                final focused = _focus == 1000 + i;
                // Filas compactas: 10–12 a la vista a 1080p (§2.1).
                return GestureDetector(
                  key: ValueKey('receta-$i'),
                  onTap: () => setState(() {
                    _recipe = r;
                    _focus = 1000 + i;
                  }),
                  child: Container(
                    margin: EdgeInsets.only(bottom: 2 * k),
                    padding: EdgeInsets.symmetric(
                        horizontal: 5 * k, vertical: 3 * k),
                    decoration: BoxDecoration(
                      borderRadius: BorderRadius.circular(UiRadius.md * k),
                      color: r == chosen
                          ? UiColors.paperDeep
                          : Colors.transparent,
                      border: Border.all(
                          color: r == chosen
                              ? UiColors.gold
                              : focused
                                  ? UiColors.ink
                                  : Colors.transparent,
                          width: 2 * k),
                    ),
                    child: Row(children: [
                      ItemIcon(r.result, size: 28 * k),
                      SizedBox(width: 8 * k),
                      Expanded(
                        child: Text(Items.of(r.result).name,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: UiText.body(k,
                                color: ok ? UiColors.ink : UiColors.missing)),
                      ),
                    ]),
                  ),
                );
              },
            ),
          ),
          if (chosen != null) ...[
            SizedBox(height: UiSpace.sm * k),
            _detail(chosen, k),
          ],
        ],
      ),
    );
  }

  Widget _tabChip(String label, bool on, VoidCallback tap, double k) =>
      UiChip(label: label, selected: on, onTap: tap);

  Widget _detail(Recipe r, double k) {
    final inv = m.inventory;
    final near = m.nearCampfire(), bench = m.nearWorkbench();
    // Lo de estación se encarga en ella (`estaciones.md` §2).
    final tab = Crafting.inTab(r);
    final atStation =
        tab && Crafting.atStation(r, nearCampfire: near, nearWorkbench: bench);
    final ok = tab &&
        Crafting.canCraft(r, inv, nearCampfire: near, nearWorkbench: bench);
    return Container(
      padding: EdgeInsets.all(UiSpace.md * k),
      decoration: BoxDecoration(
        color: UiColors.paperDeep.withValues(alpha: 0.5),
        borderRadius: BorderRadius.circular(UiRadius.md * k),
        border: Border.all(color: UiColors.inkSoft, width: 1.2 * k),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(Items.of(r.result).name, style: UiText.subtitle(k)),
          // Para qué sirve, antes de gastar los materiales (§1).
          for (final line in CharacterSheet.itemLines(
            r.result,
            armor: m.worn.armor,
            trinket: m.worn.trinket,
          ))
            Text(line, style: UiText.detail(k)),
          SizedBox(height: UiSpace.xs * k),
          for (final e in r.ingredients.entries)
            Padding(
              padding: EdgeInsets.symmetric(vertical: 1.5 * k),
              child: Row(children: [
                ItemIcon(e.key, size: 24 * k),
                SizedBox(width: 6 * k),
                Text(
                  '${Items.of(e.key).name}  ${inv.count(e.key)} / ${e.value}',
                  style: UiText.detail(k,
                      color: inv.count(e.key) >= e.value
                          ? UiColors.ink
                          : UiColors.ember),
                ),
              ]),
            ),
          SizedBox(height: 4 * k),
          Text(
            switch ((r.station, atStation)) {
              (Station.hand, _) => 'Se hace a mano',
              (Station.campfire, true) => 'Junto a la fogata',
              (Station.campfire, false) => 'Necesitas estar junto a una fogata',
              (Station.workbench, _) => 'Se encarga en la mesa de trabajo',
              (Station.kiln, _) => 'Se encarga en el horno',
              (Station.mason, _) => 'Se encarga en la mesa de cantero',
              (Station.loom, _) => 'Se encarga en el telar',
              (Station.anvil, _) => 'Se encarga en el yunque',
              (Station.woodpile, _) => 'Sale de la leñera',
            },
            style: UiText.detail(k,
                color: atStation ? UiColors.inkMuted : UiColors.ember),
          ),
          SizedBox(height: UiSpace.sm * k),
          UiButton(
            label: 'Fabricar (mantén para varias)',
            primary: true,
            enabled: ok,
            onTapDown: (_) => _startRepeat(r),
            onTapUp: (_) => _repeat?.cancel(),
            onTapCancel: () => _repeat?.cancel(),
          ),
        ],
      ),
    );
  }
}
