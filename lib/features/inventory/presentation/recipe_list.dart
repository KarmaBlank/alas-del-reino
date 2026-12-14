import 'package:flutter/gestures.dart';
import 'package:flutter/services.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';

/// El buscador de arriba de una lista de recetas (`inventario.md` §2.1):
/// filtra mientras escribes; la X o Esc lo limpian (Esc con el campo ya
/// vacío lo suelta). Mientras tiene el foco, las teclas no llegan al
/// juego (`world_page` las ignora con un campo de texto enfocado).
class RecipeSearchField extends StatefulWidget {
  const RecipeSearchField({
    super.key,
    required this.controller,
    this.focusNode,
    this.hint = 'Buscar receta o ingrediente…',
  });

  final TextEditingController controller;
  final FocusNode? focusNode;
  final String hint;

  @override
  State<RecipeSearchField> createState() => _RecipeSearchFieldState();
}

class _RecipeSearchFieldState extends State<RecipeSearchField> {
  FocusNode? _own;
  FocusNode get _focus => widget.focusNode ?? (_own ??= FocusNode());

  @override
  void dispose() {
    _own?.dispose();
    super.dispose();
  }

  KeyEventResult _onKey(FocusNode node, KeyEvent e) {
    // Tab no saca el foco del campo: si no, lo que sigue escribiéndose
    // movería al viajero.
    if (e.logicalKey == LogicalKeyboardKey.tab) return KeyEventResult.handled;
    if (e is! KeyDownEvent || e.logicalKey != LogicalKeyboardKey.escape) {
      return KeyEventResult.ignored;
    }
    if (widget.controller.text.isNotEmpty) {
      widget.controller.clear();
    } else {
      _focus.unfocus();
    }
    return KeyEventResult.handled;
  }

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    // Papel y Material propios: el campo sirve en cualquier panel.
    return UiPaperTheme(
      child: Material(
        type: MaterialType.transparency,
        child: Focus(
          onKeyEvent: _onKey,
          skipTraversal: true,
          child: SizedBox(
            height: 38 * k,
            child: ValueListenableBuilder<TextEditingValue>(
              valueListenable: widget.controller,
              builder: (context, value, _) => TextField(
                controller: widget.controller,
                focusNode: _focus,
                style: UiText.body(k),
                decoration: InputDecoration(
                  isDense: true,
                  hintText: widget.hint,
                  hintStyle: UiText.detail(k),
                  prefixIcon: Icon(
                    Icons.search,
                    size: 18 * k,
                    color: UiColors.inkMuted,
                  ),
                  suffixIcon: value.text.isEmpty
                      ? null
                      : IconButton(
                          tooltip: 'Limpiar (Esc)',
                          iconSize: 18 * k,
                          color: UiColors.inkMuted,
                          onPressed: widget.controller.clear,
                          icon: const Icon(Icons.close),
                        ),
                  contentPadding: EdgeInsets.symmetric(
                    horizontal: UiSpace.sm * k,
                    vertical: UiSpace.xs * k,
                  ),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

/// Una lista que se nota que sigue (`inventario.md` §2.1): barra de
/// desplazamiento siempre a la vista, un fundido arriba o abajo cuando hay
/// más, y se mueve con la rueda, arrastrando la lista o la barra.
class HintedScrollList extends StatefulWidget {
  const HintedScrollList({
    super.key,
    required this.itemCount,
    required this.itemBuilder,
    this.empty,
  });

  final int itemCount;
  final IndexedWidgetBuilder itemBuilder;

  /// Lo que se ve sin nada (p. ej. «Nada coincide»).
  final Widget? empty;

  @override
  State<HintedScrollList> createState() => _HintedScrollListState();
}

class _HintedScrollListState extends State<HintedScrollList> {
  final ScrollController _scroll = ScrollController();
  bool _above = false, _below = false;

  @override
  void dispose() {
    _scroll.dispose();
    super.dispose();
  }

  bool _onMetrics(ScrollMetrics m) {
    final above = m.pixels > m.minScrollExtent + 1;
    final below = m.pixels < m.maxScrollExtent - 1;
    if (above != _above || below != _below) {
      // Durante el layout no se puede reconstruir: al cuadro siguiente.
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (mounted) {
          setState(() {
            _above = above;
            _below = below;
          });
        }
      });
    }
    return false;
  }

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    if (widget.itemCount == 0 && widget.empty != null) return widget.empty!;
    final fade = 22 * k;
    Widget edge({required bool top, required bool on}) => Positioned(
      left: 0,
      right: 12 * k, // la barra queda a la vista
      top: top ? 0 : null,
      bottom: top ? null : 0,
      height: fade,
      child: IgnorePointer(
        child: AnimatedOpacity(
          opacity: on ? 1 : 0,
          duration: UiMotion.quick,
          child: DecoratedBox(
            decoration: BoxDecoration(
              gradient: LinearGradient(
                begin: top ? Alignment.topCenter : Alignment.bottomCenter,
                end: top ? Alignment.bottomCenter : Alignment.topCenter,
                colors: [
                  UiColors.paperSolid,
                  UiColors.paperSolid.withValues(alpha: 0),
                ],
              ),
            ),
          ),
        ),
      ),
    );
    return NotificationListener<ScrollMetricsNotification>(
      onNotification: (n) => _onMetrics(n.metrics),
      child: NotificationListener<ScrollNotification>(
        onNotification: (n) => _onMetrics(n.metrics),
        child: ScrollConfiguration(
          // En PC también se arrastra con el mouse.
          behavior: ScrollConfiguration.of(context).copyWith(
            scrollbars: false,
            dragDevices: {
              PointerDeviceKind.mouse,
              PointerDeviceKind.touch,
              PointerDeviceKind.trackpad,
              PointerDeviceKind.stylus,
            },
          ),
          child: RawScrollbar(
            controller: _scroll,
            thumbVisibility: true,
            trackVisibility: true,
            interactive: true,
            thickness: 8 * k,
            radius: Radius.circular(4 * k),
            thumbColor: UiColors.inkSoft,
            trackColor: UiColors.paperDeep,
            trackBorderColor: UiColors.inkFaint,
            child: Stack(
              children: [
                ListView.builder(
                  controller: _scroll,
                  padding: EdgeInsets.only(right: 14 * k),
                  itemCount: widget.itemCount,
                  itemBuilder: widget.itemBuilder,
                ),
                edge(top: true, on: _above),
                edge(top: false, on: _below),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
