import 'package:flutter/services.dart';
import 'package:flutter/widgets.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../inventory/domain/recipe_search.dart';
import '../../inventory/domain/recipes.dart';
import '../../inventory/presentation/icon_atlas.dart';
import '../../inventory/presentation/recipe_list.dart';
import '../domain/station_state.dart';
import 'station_controller.dart';

/// El panel de una estación (`estaciones.md` §4), con el estilo cuaderno
/// de `ui.md`: sus recetas a la izquierda, la cola a la derecha y la
/// bandeja abajo.
class StationPanel extends StatefulWidget {
  const StationPanel({super.key, required this.controller});
  final StationController controller;

  @override
  State<StationPanel> createState() => _StationPanelState();
}

class _StationPanelState extends State<StationPanel> {
  Recipe? _chosen;

  /// El buscador de recetas (`inventario.md` §2.1).
  final TextEditingController _query = TextEditingController();

  @override
  void initState() {
    super.initState();
    _query.addListener(_onQuery);
  }

  void _onQuery() {
    if (mounted) setState(() {});
  }

  @override
  void dispose() {
    _query.dispose();
    super.dispose();
  }

  /// La última estación abierta: al cerrar, el panel se sigue viendo
  /// mientras se funde (`ui.md` R7).
  int? _last;

  StationController get c => widget.controller;

  @override
  Widget build(BuildContext context) => ListenableBuilder(
    listenable: Listenable.merge([
      c.revision,
      c.opened,
      c.camp.revision,
      c.building.revision,
    ]),
    // Entra con UiEnter, como el inventario (`ui.md` R7).
    builder: (context, _) => _panel(context),
  );

  Widget _panel(BuildContext context) {
    final id = _last = c.opened.value ?? _last;
    final kind = id == null ? null : StationState.stationOf(c.build, id);
    if (id == null || kind == null) {
      return const SizedBox.shrink();
    }
    final k = UiScale.of(context);
    final known = c.knownOf(kind);
    final recipes = RecipeSearch.filter(known, _query.text);
    final chosen = recipes.contains(_chosen)
        ? _chosen
        : (recipes.isEmpty ? null : recipes.first);
    final q = c.state.queues[id];
    return UiPanel(
      key: ValueKey(id),
      open: true,
      title: StationRules.nameOf(kind),
      closeHint: 'Esc cerrar',
      onClose: c.close,
      maxWidth: 980,
      maxHeight: 720,
      child: UiEnter(
        child: SingleChildScrollView(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            mainAxisSize: MainAxisSize.min,
            children: [
              Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  SizedBox(
                    width: 300 * k,
                    child: _recipes(known, recipes, chosen, k),
                  ),
                  SizedBox(width: UiSpace.lg * k),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        if (chosen != null) _detail(chosen, k),
                        SizedBox(height: UiSpace.md * k),
                        _queue(q, k),
                      ],
                    ),
                  ),
                ],
              ),
              SizedBox(height: UiSpace.md * k),
              _tray(q, k),
              const UiKeyLegend([
                ('Clic', 'encargar 1'),
                ('Mayús+clic', 'encargar 5'),
                ('Clic der. en receta', 'mantener 20'),
                ('Clic der. en pedido', 'cancelarlo'),
              ]),
            ],
          ),
        ),
      ),
    );
  }

  Widget _recipes(
    List<Recipe> known,
    List<Recipe> recipes,
    Recipe? chosen,
    double k,
  ) {
    if (known.isEmpty) {
      return Text(
        'Aún no conoces recetas de aquí: recoge materiales nuevos para '
        'aprenderlas.',
        style: UiText.detail(k),
      );
    }
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      mainAxisSize: MainAxisSize.min,
      children: [
        UiSectionTitle('Recetas'),
        SizedBox(height: UiSpace.xs * k),
        RecipeSearchField(controller: _query),
        SizedBox(height: UiSpace.sm * k),
        SizedBox(
          height: 340 * k,
          child: HintedScrollList(
            itemCount: recipes.length,
            empty: Text(
              'Ninguna receta coincide con «${_query.text.trim()}».',
              style: UiText.detail(k),
            ),
            itemBuilder: (context, i) {
              final r = recipes[i];
              final ok = _enough(r);
              return GestureDetector(
                onTap: () {
                  setState(() => _chosen = r);
                  c.order(r, HardwareKeyboard.instance.isShiftPressed ? 5 : 1);
                },
                onSecondaryTap: () {
                  setState(() => _chosen = r);
                  c.keep(r);
                },
                child: Container(
                  margin: EdgeInsets.only(bottom: UiSpace.xs * k),
                  padding: EdgeInsets.all(5 * k),
                  decoration: BoxDecoration(
                    borderRadius: BorderRadius.circular(UiRadius.md * k),
                    color: r == chosen
                        ? UiColors.paperDeep
                        : const Color(0x00000000),
                    border: Border.all(
                      color: r == chosen
                          ? UiColors.gold
                          : const Color(0x00000000),
                      width: 2 * k,
                    ),
                  ),
                  child: Row(
                    children: [
                      ItemIcon(r.result, size: 34 * k),
                      SizedBox(width: 8 * k),
                      Expanded(
                        child: Text(
                          r.count > 1
                              ? '${Items.of(r.result).name} ×${r.count}'
                              : Items.of(r.result).name,
                          style: UiText.body(
                            k,
                            color: ok ? UiColors.ink : UiColors.missing,
                          ),
                        ),
                      ),
                      Text(
                        '${StationRules.secondsOf(r).round()} s',
                        style: UiText.detail(k),
                      ),
                    ],
                  ),
                ),
              );
            },
          ),
        ),
      ],
    );
  }

  bool _enough(Recipe r) =>
      r.ingredients.entries.every((e) => c.available(e.key) >= e.value);

  Widget _detail(Recipe r, double k) => Container(
    padding: EdgeInsets.all(UiSpace.md * k),
    decoration: BoxDecoration(
      color: UiColors.paperDeep.withValues(alpha: 0.5),
      borderRadius: BorderRadius.circular(UiRadius.md * k),
      border: Border.all(color: UiColors.inkSoft, width: 1.2 * k),
    ),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      mainAxisSize: MainAxisSize.min,
      children: [
        Text(Items.of(r.result).name, style: UiText.subtitle(k)),
        SizedBox(height: UiSpace.xs * k),
        for (final e in r.ingredients.entries)
          Padding(
            padding: EdgeInsets.symmetric(vertical: 1.5 * k),
            child: Row(
              children: [
                ItemIcon(e.key, size: 24 * k),
                SizedBox(width: 6 * k),
                Text(
                  '${Items.of(e.key).name}  ${c.available(e.key)} / '
                  '${e.value}',
                  style: UiText.detail(
                    k,
                    color: c.available(e.key) >= e.value
                        ? UiColors.ink
                        : UiColors.ember,
                  ),
                ),
              ],
            ),
          ),
        SizedBox(height: 4 * k),
        Text(
          'Cuenta tu mochila y los cofres de la base',
          style: UiText.detail(k),
        ),
      ],
    ),
  );

  Widget _queue(StationQueue? q, double k) {
    final orders = q?.orders ?? const <StationOrder>[];
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      mainAxisSize: MainAxisSize.min,
      children: [
        UiSectionTitle('Cola  ${orders.length} / ${StationRules.maxOrders}'),
        SizedBox(height: UiSpace.xs * k),
        if (orders.isEmpty) Text('Nada encargado', style: UiText.detail(k)),
        // Solo la orden nueva entra animada (id estable).
        for (final o in orders)
          UiEnter(key: ValueKey(o.id), child: _orderRow(q!, o, k)),
        if (q != null && q.speed > 0)
          Padding(
            padding: EdgeInsets.only(top: UiSpace.xs * k),
            child: Text(
              q.workers.any(StationRules.isHelper)
                  ? 'Trabajando, con ayuda'
                  : 'Trabajando',
              style: UiText.detail(k, color: UiColors.moss),
            ),
          ),
      ],
    );
  }

  Widget _orderRow(StationQueue q, StationOrder o, double k) {
    final r = o.def;
    final current = q.unit?.order == o.id;
    final waiting = c.waiting(q, o);
    return GestureDetector(
      onSecondaryTap: () => c.cancel(o.id),
      child: Container(
        margin: EdgeInsets.only(bottom: UiSpace.xs * k),
        padding: EdgeInsets.all(5 * k),
        decoration: BoxDecoration(
          borderRadius: BorderRadius.circular(UiRadius.sm * k),
          border: Border.all(
            color: current ? UiColors.gold : UiColors.inkFaint,
            width: 1.2 * k,
          ),
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          mainAxisSize: MainAxisSize.min,
          children: [
            Row(
              children: [
                ItemIcon(r?.result ?? o.recipe, size: 26 * k),
                SizedBox(width: 6 * k),
                Expanded(
                  child: Text(
                    o.keep == null
                        ? '${Items.of(r?.result ?? o.recipe).name}  ×${o.left}'
                        : '${Items.of(r?.result ?? o.recipe).name}  '
                              'mantener ${o.keep} · hay '
                              '${StationState.haveOf(c.build, q, o)}',
                    style: UiText.body(k),
                  ),
                ),
                if (waiting)
                  Text(
                    'Faltan materiales',
                    style: UiText.detail(k, color: UiColors.ember),
                  ),
              ],
            ),
            if (current) ...[
              SizedBox(height: 4 * k),
              _bar(q.unit!.progress, k),
            ],
          ],
        ),
      ),
    );
  }

  Widget _bar(double p, double k) => ClipRRect(
    borderRadius: BorderRadius.circular(3 * k),
    child: SizedBox(
      height: 7 * k,
      child: Stack(
        children: [
          Positioned.fill(child: ColoredBox(color: UiColors.paperDeep)),
          FractionallySizedBox(
            widthFactor: p.clamp(0.0, 1.0),
            child: const ColoredBox(color: UiColors.gold),
          ),
        ],
      ),
    ),
  );

  Widget _tray(StationQueue? q, double k) {
    final tray = q?.tray ?? const <String, int>{};
    if (tray.isEmpty) return const SizedBox.shrink();
    return Padding(
      padding: EdgeInsets.only(bottom: UiSpace.sm * k),
      child: Row(
        children: [
          Text('Bandeja', style: UiText.subtitle(k)),
          SizedBox(width: UiSpace.sm * k),
          for (final e in tray.entries) ...[
            ItemIcon(e.key, size: 28 * k),
            Text(' ${e.value}  ', style: UiText.body(k)),
          ],
          const Spacer(),
          UiButton(label: 'Recoger', primary: true, onTap: c.collect),
        ],
      ),
    );
  }
}
