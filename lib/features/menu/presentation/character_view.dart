import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/presentation/icon_atlas.dart';
import '../domain/character_sheet.dart';

/// Lo que la pantalla de personaje lee y cambia del juego.
class CharacterHooks {
  const CharacterHooks({
    required this.armor,
    required this.trinket,
    required this.changed,
    required this.count,
    required this.wear,
    required this.takeOff,
    this.hand,
  });

  /// La mano, que es la barra (`combate.md` §6). Sin ella, solo se
  /// explica con texto.
  final HandHooks? hand;

  /// Lo puesto ahora (id o null).
  final String? Function() armor, trinket;

  /// Avisa cuando cambia lo puesto (el equipo del combate).
  final Listenable changed;

  /// Cuántos hay de un id en la mochila.
  final int Function(String id) count;

  /// Ponerse [id] (lo anterior vuelve a la mochila). false: no se pudo
  /// (en plena pelea; el juego lo dice).
  final bool Function(String id) wear;

  /// Quitarse lo de la ranura (vuelve a la mochila).
  final bool Function(GearSlot slot) takeOff;
}

/// La barra vista desde Personaje: lo que hay en cada casilla, cuál
/// está elegida (lo que llevas en la mano) y cómo elegir otra.
class HandHooks {
  const HandHooks({
    required this.bar,
    required this.selected,
    required this.select,
    required this.changed,
  });

  /// Las casillas de la barra, de la 1 a la 8.
  final List<ItemStack?> Function() bar;

  /// La casilla elegida (0–7).
  final int Function() selected;

  /// Elegir otra casilla: es lo mismo que apretar 1–8.
  final void Function(int slot) select;

  /// Avisa cuando cambia la barra o la casilla elegida.
  final Listenable changed;
}

/// Personaje (`ui.md` §13.7): el viajero a la izquierda con lo puesto, las
/// dos ranuras con sus efectos y, abajo, lo que tienes para ponerte. Clic
/// en un objeto lo pone en su ranura; también se arrastra a la ranura.
class CharacterView extends StatefulWidget {
  const CharacterView({super.key, required this.hooks});
  final CharacterHooks hooks;

  @override
  State<CharacterView> createState() => _CharacterViewState();
}

class _CharacterViewState extends State<CharacterView> {
  void _wear(String id) {
    widget.hooks.wear(id);
    setState(() {});
  }

  void _takeOff(GearSlot s) {
    widget.hooks.takeOff(s);
    setState(() {});
  }

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final h = widget.hooks;
    return ListenableBuilder(
      listenable: Listenable.merge([h.changed, h.hand?.changed]),
      builder: (context, _) {
        final armor = h.armor(), trinket = h.trinket();
        final bag = CharacterSheet.wearables(h.count);
        return SingleChildScrollView(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            mainAxisSize: MainAxisSize.min,
            children: [
              Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  TravelerFigure(armor: armor, trinket: trinket),
                  SizedBox(width: UiSpace.xl * k),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: [
                        for (final (slot, id) in [
                          (GearSlot.armor, armor),
                          (GearSlot.trinket, trinket),
                        ])
                          Padding(
                            padding: EdgeInsets.only(bottom: UiSpace.md * k),
                            child: _SlotCard(
                              slot: slot,
                              id: id,
                              onDrop: _wear,
                              onTakeOff: () => _takeOff(slot),
                            ),
                          ),
                        if (h.hand case final hand?)
                          _HandCard(hand: hand)
                        else
                          Text(
                            'En la mano va lo de la barra (1–8): herramientas '
                            'y armas no van aquí.',
                            style: UiText.detail(k),
                          ),
                      ],
                    ),
                  ),
                ],
              ),
              SizedBox(height: UiSpace.md * k),
              const UiSectionTitle('En la mochila'),
              SizedBox(height: UiSpace.xs * k),
              if (bag.isEmpty)
                Text(
                  'No tienes armaduras ni complementos. Se fabrican a mano o '
                  'en la mesa de trabajo.',
                  style: UiText.detail(k),
                )
              else
                Wrap(
                  spacing: UiSpace.sm * k,
                  runSpacing: UiSpace.sm * k,
                  children: [
                    for (final id in bag)
                      _BagItem(
                        id: id,
                        count: h.count(id),
                        onTap: () => _wear(id),
                      ),
                  ],
                ),
              SizedBox(height: UiSpace.sm * k),
              UiKeyLegend([
                ('Clic', 'ponerte'),
                if (h.hand != null) ('1–8', 'cambiar la mano'),
                ('Arrastrar', 'a su ranura'),
                ('Esc', 'volver'),
              ]),
            ],
          ),
        );
      },
    );
  }
}

/// Una ranura: ícono, nombre, efectos y «Quitar». Recibe lo que se
/// arrastra si es de esa ranura (borde de oro mientras pasa encima).
class _SlotCard extends StatelessWidget {
  const _SlotCard({
    required this.slot,
    required this.id,
    required this.onDrop,
    required this.onTakeOff,
  });
  final GearSlot slot;
  final String? id;
  final ValueChanged<String> onDrop;
  final VoidCallback onTakeOff;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final id = this.id;
    return DragTarget<String>(
      onWillAcceptWithDetails: (d) => CharacterSheet.slotOf(d.data) == slot,
      onAcceptWithDetails: (d) => onDrop(d.data),
      builder: (context, candidates, _) => UiCard(
        shadow: false,
        highlight: candidates.isNotEmpty ? 1 : 0,
        padding: EdgeInsets.all(UiSpace.md * k),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Container(
              width: 56 * k,
              height: 56 * k,
              alignment: Alignment.center,
              decoration: BoxDecoration(
                color: UiColors.paperDeep,
                borderRadius: BorderRadius.circular(UiRadius.md * k),
                border: Border.all(color: UiColors.inkSoft, width: 1.2 * k),
              ),
              child: id == null
                  ? Text(
                      slot.label[0],
                      style: UiText.subtitle(k, color: UiColors.missing),
                    )
                  : ItemIcon(id, size: 44 * k),
            ),
            SizedBox(width: UiSpace.md * k),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(slot.label, style: UiText.label(k)),
                  Text(
                    id == null ? 'Nada puesto' : CharacterSheet.name(id),
                    style: UiText.body(k).copyWith(fontWeight: FontWeight.w700),
                  ),
                  for (final line in CharacterSheet.effects(slot, id))
                    Text(
                      line,
                      style: UiText.detail(
                        k,
                        color: id == null ? UiColors.inkMuted : UiColors.moss,
                      ),
                    ),
                ],
              ),
            ),
            if (id != null) UiButton(label: 'Quitar', onTap: onTakeOff),
          ],
        ),
      ),
    );
  }
}

/// La mano: lo elegido en la barra, cómo pega y las 8 casillas para
/// elegir otra con un clic (igual que 1–8). No es una ranura aparte: la
/// mano es la barra (`combate.md` §6).
class _HandCard extends StatelessWidget {
  const _HandCard({required this.hand});
  final HandHooks hand;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final bar = hand.bar();
    final sel = hand.selected();
    final held = sel < bar.length ? bar[sel] : null;
    return UiCard(
      shadow: false,
      padding: EdgeInsets.all(UiSpace.md * k),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('Mano · casilla ${sel + 1} de la barra', style: UiText.label(k)),
          Text(
            held == null ? 'Nada: los puños' : held.def.name,
            style: UiText.body(k).copyWith(fontWeight: FontWeight.w700),
          ),
          for (final line in CharacterSheet.handLines(held?.id))
            Text(line, style: UiText.detail(k, color: UiColors.moss)),
          SizedBox(height: UiSpace.sm * k),
          Wrap(
            spacing: UiSpace.xs * k,
            runSpacing: UiSpace.xs * k,
            children: [
              for (var i = 0; i < bar.length; i++)
                _BarSlot(
                  number: i + 1,
                  stack: bar[i],
                  selected: i == sel,
                  onTap: () => hand.select(i),
                ),
            ],
          ),
        ],
      ),
    );
  }
}

/// Una casilla de la barra en Personaje: número, ícono y borde de oro
/// si es la elegida (R5: además, el número va en negrita).
class _BarSlot extends StatelessWidget {
  const _BarSlot({
    required this.number,
    required this.stack,
    required this.selected,
    required this.onTap,
  });
  final int number;
  final ItemStack? stack;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final stack = this.stack;
    return Semantics(
      button: true,
      selected: selected,
      label:
          'Casilla $number${stack == null ? ', vacía' : ', ${stack.def.name}'}',
      child: MouseRegion(
        cursor: SystemMouseCursors.click,
        child: GestureDetector(
          onTap: onTap,
          child: AnimatedContainer(
            duration: UiMotion.quick,
            width: 44 * k,
            height: 44 * k,
            decoration: BoxDecoration(
              color: selected ? UiColors.paperSolid : UiColors.paperDeep,
              borderRadius: BorderRadius.circular(UiRadius.sm * k),
              border: Border.all(
                color: selected ? UiColors.gold : UiColors.inkSoft,
                width: (selected ? 2.4 : 1.2) * k,
              ),
            ),
            child: ExcludeSemantics(
              child: Stack(
                children: [
                  if (stack != null)
                    Center(child: ItemIcon(stack.id, size: 30 * k)),
                  Positioned(
                    left: 3 * k,
                    top: 1 * k,
                    child: Text(
                      '$number',
                      style:
                          UiText.detail(
                            k,
                            color: selected
                                ? UiColors.goldInk
                                : UiColors.inkMuted,
                          ).copyWith(
                            fontSize: UiFontSize.tiny * k,
                            fontWeight: selected
                                ? FontWeight.w800
                                : FontWeight.w500,
                          ),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

/// Un objeto de la mochila que se puede poner: clic lo pone; también se
/// arrastra a su ranura.
class _BagItem extends StatelessWidget {
  const _BagItem({required this.id, required this.count, required this.onTap});
  final String id;
  final int count;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final slot = CharacterSheet.slotOf(id)!;
    final card = UiCard(
      shadow: false,
      width: 200,
      padding: EdgeInsets.all(UiSpace.sm * k),
      child: Row(
        children: [
          ItemIcon(id, size: 32 * k),
          SizedBox(width: UiSpace.sm * k),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  count > 1
                      ? '${CharacterSheet.name(id)} ×$count'
                      : CharacterSheet.name(id),
                  style: UiText.detail(k, color: UiColors.ink),
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                ),
                Text(slot.label, style: UiText.detail(k)),
                // Lo que hace, antes de ponértelo.
                for (final line in CharacterSheet.effects(slot, id))
                  Text(line, style: UiText.detail(k)),
              ],
            ),
          ),
        ],
      ),
    );
    return MouseRegion(
      cursor: SystemMouseCursors.click,
      child: Draggable<String>(
        data: id,
        feedback: Material(
          type: MaterialType.transparency,
          child: Opacity(opacity: 0.85, child: ItemIcon(id, size: 44 * k)),
        ),
        childWhenDragging: Opacity(opacity: 0.4, child: card),
        child: GestureDetector(onTap: onTap, child: card),
      ),
    );
  }
}

/// El viajero dibujado en tinta sobre el papel, con el color de la
/// armadura en el torso y el complemento como un dije al cuello. Una
/// silueta y no una vista 3D: cuesta nada y se lee igual (§13.7).
class TravelerFigure extends StatelessWidget {
  const TravelerFigure({super.key, this.armor, this.trinket});
  final String? armor, trinket;

  /// El tono de cada armadura en la figura (ropa de viaje: lino).
  static Color tint(String? armor) => switch (armor) {
    'peto_corteza' => const Color(0xFF8B5E3C),
    'cota_cuero' => const Color(0xFFA8703F),
    'cota_escamas' => const Color(0xFF4E7D73),
    'manto_plumas' => const Color(0xFFE6D8B8),
    _ => const Color(0xFFCFC2A4),
  };

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return Container(
      width: 170 * k,
      height: 250 * k,
      decoration: BoxDecoration(
        color: UiColors.paperDeep,
        borderRadius: BorderRadius.circular(UiRadius.lg * k),
        border: Border.all(color: UiColors.inkSoft, width: 1.2 * k),
      ),
      child: AnimatedSwitcher(
        duration: UiMotion.change,
        child: CustomPaint(
          key: ValueKey('$armor-$trinket'),
          size: Size(170 * k, 250 * k),
          painter: _FigurePainter(
            tint(armor),
            trinket != null,
            armor == 'manto_plumas',
          ),
        ),
      ),
    );
  }
}

class _FigurePainter extends CustomPainter {
  _FigurePainter(this.body, this.charm, this.cape);
  final Color body;
  final bool charm, cape;

  @override
  void paint(Canvas canvas, Size size) {
    final w = size.width, h = size.height;
    final cx = w / 2;
    final ink = Paint()
      ..color = UiColors.ink
      ..style = PaintingStyle.stroke
      ..strokeWidth = w * 0.018
      ..strokeJoin = StrokeJoin.round;
    final skin = Paint()..color = const Color(0xFFF0D9B5);
    final cloth = Paint()..color = body;
    final legs = Paint()..color = const Color(0xFF6E5C48);

    // Piernas.
    for (final dx in [-0.07, 0.07]) {
      final r = RRect.fromRectAndRadius(
        Rect.fromCenter(
          center: Offset(cx + dx * w, h * 0.78),
          width: w * 0.11,
          height: h * 0.26,
        ),
        Radius.circular(w * 0.04),
      );
      canvas.drawRRect(r, legs);
      canvas.drawRRect(r, ink);
    }
    // Capa (manto de plumas): detrás del torso, más ancha abajo.
    if (cape) {
      final p = Path()
        ..moveTo(cx - w * 0.17, h * 0.33)
        ..lineTo(cx + w * 0.17, h * 0.33)
        ..lineTo(cx + w * 0.30, h * 0.72)
        ..quadraticBezierTo(cx, h * 0.78, cx - w * 0.30, h * 0.72)
        ..close();
      canvas.drawPath(p, cloth);
      canvas.drawPath(p, ink);
    }
    // Brazos.
    for (final s in [-1.0, 1.0]) {
      final r = RRect.fromRectAndRadius(
        Rect.fromCenter(
          center: Offset(cx + s * w * 0.22, h * 0.46),
          width: w * 0.09,
          height: h * 0.24,
        ),
        Radius.circular(w * 0.04),
      );
      canvas.drawRRect(r, cloth);
      canvas.drawRRect(r, ink);
    }
    // Torso.
    final torso = RRect.fromRectAndRadius(
      Rect.fromLTRB(cx - w * 0.17, h * 0.31, cx + w * 0.17, h * 0.66),
      Radius.circular(w * 0.07),
    );
    canvas.drawRRect(torso, cloth);
    canvas.drawRRect(torso, ink);
    // Cinturón.
    canvas.drawLine(
      Offset(cx - w * 0.17, h * 0.6),
      Offset(cx + w * 0.17, h * 0.6),
      ink,
    );
    // Cabeza.
    final head = Offset(cx, h * 0.2);
    canvas.drawCircle(head, w * 0.1, skin);
    canvas.drawCircle(head, w * 0.1, ink);
    // Complemento: un dije de oro al cuello.
    if (charm) {
      final at = Offset(cx, h * 0.37);
      canvas.drawLine(
        Offset(cx - w * 0.06, h * 0.31),
        at,
        ink..strokeWidth = w * 0.01,
      );
      canvas.drawLine(Offset(cx + w * 0.06, h * 0.31), at, ink);
      canvas.drawCircle(at, w * 0.035, Paint()..color = UiColors.gold);
      canvas.drawCircle(at, w * 0.035, ink);
    }
  }

  @override
  bool shouldRepaint(_FigurePainter old) =>
      old.body != body || old.charm != charm || old.cape != cape;
}
