import 'package:flutter/widgets.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/presentation/icon_atlas.dart';
import '../../inventory/presentation/inventory_ui.dart';
import '../domain/travel.dart';
import '../../storage/presentation/chest_panel.dart';
import '../../creatures/domain/gear.dart';
import '../domain/pieces.dart';
import 'building_controller.dart';
import 'building_icons.dart';

/// Lo que se ve de la fase 9 (`construccion.md` §5–§8), con el estilo
/// cuaderno de la fase 3: la barra de piezas y el aviso del modo
/// construcción, el aviso de la E a pie, los paneles (cofre, alforjas,
/// viaje, ave) y el negro del viaje rápido.
class BuildingOverlay extends StatelessWidget {
  const BuildingOverlay({super.key, required this.controller});
  final BuildingController controller;

  /// El panel de la estación abierta (`estaciones.md` §4): lo pone el
  /// controlador de las estaciones.
  static Widget Function()? stationPanel;

  @override
  Widget build(BuildContext context) {
    final c = controller;
    return Stack(children: [
      Positioned.fill(
        child: IgnorePointer(
          child: ValueListenableBuilder<double>(
            valueListenable: c.fade,
            builder: (context, f, _) => f <= 0
                ? const SizedBox.shrink()
                : ColoredBox(color: const Color(0xFF000000).withValues(alpha: f)),
          ),
        ),
      ),
      Positioned.fill(
        child: ValueListenableBuilder<bool>(
          valueListenable: c.active,
          // Fuera del modo construcción, la pista va en la columna de
          // abajo al centro de `world_page` (`BuildingHintView`, zona E).
          builder: (context, active, _) => active
              ? IgnorePointer(child: _BuildBar(c))
              : const SizedBox.shrink(),
        ),
      ),
      Positioned.fill(
        child: ValueListenableBuilder<BuildPanel?>(
          valueListenable: c.panel,
          // Los paneles entran con su `UiEnter` y se van con fundido
          // (`ui.md` R7); mientras se van no reciben clics.
          builder: (context, p, _) => AnimatedSwitcher(
            duration: UiMotion.enter,
            reverseDuration: UiMotion.exit,
            transitionBuilder: (child, anim) => FadeTransition(
              opacity: anim,
              child: _IgnoreWhileLeaving(animation: anim, child: child),
            ),
            child: p == null
              ? const SizedBox.shrink()
              : ListenableBuilder(
                  key: ValueKey(p),
                  // Al cerrar se borra lo abierto (cofre, alforjas); el
                  // panel que se va deja de redibujarse para no fundirse
                  // en blanco.
                  listenable: _WhileOpen(c.revision, () => c.panel.value == p),
                  builder: (context, _) => switch (p) {
                    BuildPanel.chest => ChestPanel(
                        storage: c.storage,
                        refresh: _WhileOpen(
                            Listenable.merge([c.revision, c.camp.revision]),
                            () => c.panel.value == p),
                        onClose: c.closePanel,
                      ),
                    BuildPanel.bags => _ChestPanel(c),
                    BuildPanel.travel => _TravelPanel(c),
                    BuildPanel.gear => _GearPanel(c),
                    BuildPanel.station =>
                      stationPanel?.call() ?? const SizedBox.shrink(),
                  },
                ),
          ),
        ),
      ),
    ]);
  }
}

/// Pasa los avisos de [source] solo mientras [open] diga que sí.
class _WhileOpen implements Listenable {
  _WhileOpen(this.source, this.open);
  final Listenable source;
  final bool Function() open;
  final _wrapped = <VoidCallback, VoidCallback>{};

  @override
  void addListener(VoidCallback listener) {
    void gated() {
      if (open()) listener();
    }

    _wrapped[listener] = gated;
    source.addListener(gated);
  }

  @override
  void removeListener(VoidCallback listener) {
    final gated = _wrapped.remove(listener);
    if (gated != null) source.removeListener(gated);
  }
}

/// Deja pasar los clics a través de un panel que se está yendo.
class _IgnoreWhileLeaving extends StatelessWidget {
  const _IgnoreWhileLeaving({required this.animation, required this.child});
  final Animation<double> animation;
  final Widget child;

  @override
  Widget build(BuildContext context) => AnimatedBuilder(
        animation: animation,
        builder: (context, child) => IgnorePointer(
          ignoring: animation.status == AnimationStatus.reverse ||
              animation.status == AnimationStatus.dismissed,
          child: child,
        ),
        child: child,
      );
}

/// La pista de construir (`'B  Fundar una base aquí'`, …) como aviso de
/// interacción con teclas (`ui.md` R8), con fundido.
class BuildingHintView extends StatelessWidget {
  const BuildingHintView({super.key, required this.controller});
  final BuildingController controller;

  @override
  Widget build(BuildContext context) => ValueListenableBuilder<String?>(
        valueListenable: controller.hint,
        builder: (context, text, _) => AnimatedSwitcher(
          duration: UiMotion.quick,
          child: text == null
              ? const SizedBox.shrink()
              : UiPrompt(text, key: ValueKey(text)),
        ),
      );
}

/// La barra de piezas: la página de 9, con el costo de la elegida.
class _BuildBar extends StatelessWidget {
  const _BuildBar(this.c);
  final BuildingController c;

  @override
  Widget build(BuildContext context) {
    final k = uiScale(context);
    return ListenableBuilder(
      listenable: Listenable.merge([c.selected, c.revision]),
      builder: (context, _) {
        final sel = c.selected.value;
        final page = sel ~/ BuildingController.pageSize;
        final pages = (Pieces.all.length / BuildingController.pageSize).ceil();
        final first = page * BuildingController.pageSize;
        final def = Pieces.all[sel];
        final base = c.activeBase;
        final chests = base == null ? const <(int, Inventory)>[] : c.state.chestsOf(base.id);
        int have(String id) {
          var n = c.inventory.count(id);
          for (final (_, ch) in chests) {
            n += ch.count(id);
          }
          return n;
        }

        return Stack(children: [
          // La mira.
          Center(
            child: Container(
              width: 6 * k,
              height: 6 * k,
              decoration: BoxDecoration(
                color: Notebook.paperSolid,
                shape: BoxShape.circle,
                border: Border.all(color: Notebook.ink, width: 1.2),
              ),
            ),
          ),
          Align(
            alignment: Alignment.topCenter,
            child: Padding(
              padding: EdgeInsets.only(top: UiSpace.edge * k),
              child: UiCard(
                child: Text(
                  base == null
                      ? 'Modo construcción'
                      : '${base.name}  ·  ${c.state.countOf(base.id)} piezas',
                  style: UiText.subtitle(k),
                ),
              ),
            ),
          ),
          Align(
            alignment: Alignment.bottomCenter,
            child: Padding(
              padding: EdgeInsets.only(bottom: UiSpace.edge * k),
              child: Column(mainAxisSize: MainAxisSize.min, children: [
                BuildingHintView(controller: c),
                SizedBox(height: UiSpace.sm * k),
                UiCard(
                  padding: EdgeInsets.all(UiSpace.md * k),
                  child: Column(mainAxisSize: MainAxisSize.min, children: [
                    Text(def.name, style: UiText.subtitle(k)),
                    SizedBox(height: UiSpace.xs * k),
                    Row(mainAxisSize: MainAxisSize.min, children: [
                      for (final e in def.cost.entries) ...[
                        ItemIcon(e.key, size: 22 * k),
                        Text(' ${have(e.key)}/${e.value}   ',
                            style: UiText.body(k,
                                color: have(e.key) >= e.value
                                    ? UiColors.ink
                                    : UiColors.ember)),
                      ],
                      if (def.stone)
                        Text('· pide mesa de trabajo',
                            style: UiText.detail(k)),
                    ]),
                    SizedBox(height: 6 * k),
                    Row(mainAxisSize: MainAxisSize.min, children: [
                      for (var i = 0; i < BuildingController.pageSize; i++)
                        if (first + i < Pieces.all.length)
                          Padding(
                            padding: EdgeInsets.symmetric(horizontal: 3 * k),
                            child: _PieceSlot(
                              Pieces.all[first + i],
                              key: ValueKey(first + i),
                              number: i + 1,
                              selected: first + i == sel,
                              size: 54 * k,
                            ),
                          ),
                    ]),
                    SizedBox(height: UiSpace.sm * k),
                    UiKeyLegend([
                      ('F', 'página ${page + 1}/$pages'),
                      ('WASD · Espacio / Ctrl o C · Shift', 'mover · subir / bajar · rápido'),
                      ('Q', 'catálogo'),
                      ('Rueda', 'acercar'),
                      ('B', 'salir'),
                    ]),
                  ]),
                ),
              ]),
            ),
          ),
        ]);
      },
    );
  }
}

class _PieceSlot extends StatelessWidget {
  const _PieceSlot(this.def,
      {super.key,
      required this.number,
      required this.selected,
      required this.size});
  final PieceDef def;
  final int number;
  final bool selected;
  final double size;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: size,
      height: size,
      decoration: BoxDecoration(
        color: Notebook.paper.withValues(alpha: 0.85),
        borderRadius: BorderRadius.circular(size * 0.18),
        border: Border.all(
          color: selected ? Notebook.gold : Notebook.inkSoft,
          width: selected ? 3 : 1.4,
        ),
      ),
      child: Stack(children: [
        Positioned.fill(
          child: Padding(
            padding: EdgeInsets.all(size * 0.12),
            child: CustomPaint(painter: PieceIconPainter(def.id)),
          ),
        ),
        Positioned(
          left: size * 0.08,
          top: size * 0.02,
          child: Text('$number', style: Notebook.text(size * 0.22, bold: true)),
        ),
      ]),
    );
  }
}

/// Un panel de papel centrado con título y «Esc cerrar».
class _Sheet extends StatelessWidget {
  const _Sheet({required this.title, required this.child, required this.c});
  final String title;
  final Widget child;
  final BuildingController c;

  @override
  Widget build(BuildContext context) {
    final k = uiScale(context);
    // Panel modal del sistema (`ui.md` R10).
    return Stack(children: [
      Positioned.fill(
        child: GestureDetector(
          onTap: c.closePanel,
          child: const ColoredBox(color: UiColors.scrim),
        ),
      ),
      Center(
        child: UiEnter(
          child: Container(
            padding: EdgeInsets.all(UiSpace.xl * k),
            decoration: BoxDecoration(
              color: UiColors.paperSolid,
              borderRadius: BorderRadius.circular(UiRadius.lg * k),
              border: Border.all(color: UiColors.inkSoft, width: 1.6 * k),
              boxShadow: UiShadows.card(k),
            ),
            child: Column(mainAxisSize: MainAxisSize.min, children: [
              Row(mainAxisSize: MainAxisSize.min, children: [
                Text(title, style: UiText.title(k)),
                SizedBox(width: UiSpace.xl * k),
                GestureDetector(
                  onTap: c.closePanel,
                  child: const UiKeyHint(keyLabel: 'Esc', action: 'cerrar'),
                ),
              ]),
              SizedBox(height: UiSpace.md * k),
              child,
            ]),
          ),
        ),
      ),
    ]);
  }
}

class _Grid extends StatelessWidget {
  const _Grid(this.inv,
      {required this.columns, required this.onTap, this.count});
  final Inventory inv;
  final int columns;
  final void Function(int) onTap;

  /// Casillas a mostrar (las alforjas: 10, o 14 con una compañera de
  /// carga); null: todas.
  final int? count;

  @override
  Widget build(BuildContext context) {
    final k = uiScale(context);
    final s = 50 * k;
    return SizedBox(
      width: columns * (s + 4 * k),
      child: Wrap(spacing: 4 * k, runSpacing: 4 * k, children: [
        for (var i = 0; i < (count ?? inv.size); i++)
          GestureDetector(
            onTap: () => onTap(i),
            child: _Cell(inv.slots[i], size: s),
          ),
      ]),
    );
  }
}

class _Cell extends StatelessWidget {
  const _Cell(this.stack, {required this.size});
  final ItemStack? stack;
  final double size;

  @override
  Widget build(BuildContext context) {
    final s = stack;
    return Container(
      width: size,
      height: size,
      decoration: BoxDecoration(
        color: Notebook.paper.withValues(alpha: 0.85),
        borderRadius: BorderRadius.circular(size * 0.18),
        border: Border.all(color: Notebook.inkSoft, width: 1.4),
      ),
      child: s == null
          ? null
          : Stack(children: [
                Center(child: ItemIcon(s.id, size: size * 0.78)),
                if (s.count > 1)
                  Positioned(
                    right: size * 0.08,
                    bottom: size * 0.02,
                    child: Text('${s.count}',
                        style: Notebook.text(size * 0.26, bold: true)),
                  ),
              ]),
    );
  }
}

/// Cofre (o alforjas) a la izquierda y la mochila a la derecha: clic
/// mueve la casilla entera al otro lado (§6).
class _ChestPanel extends StatelessWidget {
  const _ChestPanel(this.c);
  final BuildingController c;

  @override
  Widget build(BuildContext context) {
    final k = uiScale(context);
    final chest = c.openChest;
    if (chest == null) return const SizedBox.shrink();
    return _Sheet(
      title: c.openChestName,
      c: c,
      child: Row(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Column(mainAxisSize: MainAxisSize.min, children: [
            _Grid(chest,
                columns: 6,
                onTap: c.takeFromChest,
                count: c.panel.value == BuildPanel.bags
                    ? c.gear.shownSlots
                    : null),
            SizedBox(height: 8 * k),
            UiButton(
                label: 'Dejar lo que ya hay aquí', onTap: c.depositMatching),
          ]),
          SizedBox(width: 18 * k),
          Column(mainAxisSize: MainAxisSize.min, children: [
            Text('Mochila', style: UiText.subtitle(k)),
            SizedBox(height: UiSpace.sm * k),
            _Grid(c.inventory, columns: 8, onTap: c.putInChest),
          ]),
        ],
      ),
    );
  }
}

/// Destinos con su costo en cristales de viaje (§7).
class _TravelPanel extends StatelessWidget {
  const _TravelPanel(this.c);
  final BuildingController c;

  @override
  Widget build(BuildContext context) {
    final k = uiScale(context);
    final list = c.destinations;
    final have = c.inventory.count(TravelRules.crystal);
    return _Sheet(
      title: 'Viaje rápido',
      c: c,
      child: SizedBox(
        width: 420 * k,
        child: Column(mainAxisSize: MainAxisSize.min, children: [
          Row(children: [
            ItemIcon(TravelRules.crystal, size: 24 * k),
            Text('  Tienes $have', style: UiText.body(k)),
          ]),
          SizedBox(height: 8 * k),
          if (list.isEmpty)
            Text('Aún no hay otro lugar al que viajar: enciende fogatas o '
                'despierta santuarios.',
                style: UiText.detail(k)),
          ConstrainedBox(
            constraints: BoxConstraints(maxHeight: 360 * k),
            child: ListView(shrinkWrap: true, children: [
              for (final (spot, cost) in list)
                GestureDetector(
                  onTap: () => c.travel(spot, cost),
                  child: Container(
                    margin: EdgeInsets.only(bottom: 4 * k),
                    padding: EdgeInsets.symmetric(
                        horizontal: 10 * k, vertical: 6 * k),
                    decoration: BoxDecoration(
                      color: UiColors.paperDeep,
                      borderRadius: BorderRadius.circular(UiRadius.md * k),
                      border: Border.all(
                          color: UiColors.inkFaint, width: 1.2 * k),
                    ),
                    child: Row(children: [
                      Expanded(
                        child: Text(
                            '${spot.name}  ·  ${(c.distanceTo(spot) / 1000).toStringAsFixed(1)} km',
                            style: UiText.body(k)),
                      ),
                      Text(cost == 0 ? 'gratis' : '$cost ',
                          style: UiText.body(k,
                                  color: have >= cost
                                      ? UiColors.ink
                                      : UiColors.ember)
                              .copyWith(fontWeight: FontWeight.w700)),
                      if (cost > 0)
                        ItemIcon(TravelRules.crystal, size: 20 * k),
                    ]),
                  ),
                ),
            ]),
          ),
        ]),
      ),
    );
  }
}

/// Equipo de tu criatura (`fauna_por_planeta.md` §5): silla, alforjas y
/// dos amuletos de la que tienes a mano (ave, montura o compañera), y lo
/// de la mochila que le va.
class _GearPanel extends StatelessWidget {
  const _GearPanel(this.c);
  final BuildingController c;

  @override
  Widget build(BuildContext context) {
    final k = uiScale(context);
    final inv = c.inventory;
    final g = c.shownGear;
    final body = c.shownBody;
    final wearable = [
      for (var i = 0; i < inv.size; i++)
        if (inv.slots[i] case final s?
            when GearItems.byId(s.id)?.fits(body) ?? false)
          i,
    ];
    final cells = [
      (GearSlot.saddle, 0),
      (GearSlot.bags, 0),
      for (var i = 0; i < Gear.amuletSlots; i++) (GearSlot.amulet, i),
    ];
    return _Sheet(
      title: 'Equipo de tu criatura · ${c.shownName}',
      c: c,
      child: SizedBox(
        width: 480 * k,
        child: Column(mainAxisSize: MainAxisSize.min, children: [
          Row(mainAxisAlignment: MainAxisAlignment.spaceEvenly, children: [
            for (final (s, i) in cells)
              GestureDetector(
                onTap: () => c.unequip(s, i),
                child: Column(mainAxisSize: MainAxisSize.min, children: [
                  _Cell(
                      g.worn(s, i) == null ? null : ItemStack(g.worn(s, i)!, 1),
                      size: 60 * k),
                  SizedBox(height: 4 * k),
                  Text(
                      s == GearSlot.saddle && !body.rideable
                          ? 'No se monta'
                          : s == GearSlot.amulet
                              ? '${GearItems.label(s)} ${i + 1}'
                              : GearItems.label(s),
                      style: UiText.detail(k, color: UiColors.ink)),
                ]),
              ),
          ]),
          SizedBox(height: 8 * k),
          Text(g.describe(),
              textAlign: TextAlign.center,
              style: UiText.detail(k)),
          SizedBox(height: 10 * k),
          if (g.hasBags)
            UiButton(label: 'Abrir alforjas', onTap: c.openBags),
          SizedBox(height: 10 * k),
          Text(
              wearable.isEmpty
                  ? 'Nada de tu mochila le va. Fabrica equipo en la mesa de trabajo.'
                  : 'Clic para ponerlo (clic en un hueco lo quita):',
              style: UiText.detail(k, color: UiColors.ink)),
          SizedBox(height: UiSpace.sm * k),
          Wrap(spacing: 4 * k, children: [
            for (final i in wearable)
              GestureDetector(
                onTap: () => c.equipFromSlot(i),
                child: _Cell(inv.slots[i], size: 50 * k),
              ),
          ]),
        ]),
      ),
    );
  }
}
