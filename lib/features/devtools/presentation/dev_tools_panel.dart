import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../../combat/domain/elements.dart';
import '../../creatures/domain/codex.dart';
import '../../creatures/domain/creature_family.dart';
import '../../creatures/domain/planet_codex.dart';
import '../../inventory/presentation/icon_atlas.dart';
import '../../wildlife/domain/game_animals.dart';
import '../domain/dev_tools.dart';

/// Lo que el panel le pide al juego (`herramientas_dev.md`). Lo arma la
/// página del mundo con sus controladores.
class DevHost {
  const DevHost({
    required this.give,
    required this.spawnWild,
    required this.tame,
    required this.spawnAnimal,
    required this.hour,
    required this.setHour,
    required this.setWeather,
    required this.goCave,
    required this.goTitan,
    required this.goVillage,
    required this.say,
  });

  final void Function(String id, int n) give;
  final void Function(SpeciesDef s) spawnWild;
  final void Function(SpeciesDef s) tame;
  final void Function(AnimalDef a) spawnAnimal;
  final ValueListenable<double> hour;
  final void Function(double h) setHour;
  final void Function(double intensity) setWeather;
  final bool Function() goCave, goTitan, goVillage;
  final void Function(String text) say;
}

enum _Tab { items, creatures, world }

/// El panel de F9 (`herramientas_dev.md` §1): objetos, criaturas y mundo.
class DevToolsPanel extends StatefulWidget {
  const DevToolsPanel({
    super.key,
    required this.host,
    required this.onClose,
    this.initialTab = 0,
  });

  final DevHost host;
  final VoidCallback onClose;

  /// La pestaña al abrir (0 objetos, 1 criaturas, 2 mundo; para fotos).
  final int initialTab;

  @override
  State<DevToolsPanel> createState() => _DevToolsPanelState();
}

class _DevToolsPanelState extends State<DevToolsPanel> {
  late _Tab _tab = _Tab.values[widget.initialTab.clamp(0, 2)];
  DevCategory _cat = DevCategory.all;
  final _query = TextEditingController();
  final _creatureQuery = TextEditingController();

  @override
  void dispose() {
    _query.dispose();
    _creatureQuery.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return Align(
      alignment: Alignment.centerRight,
      child: Padding(
        padding: EdgeInsets.fromLTRB(16 * k, 60 * k, 16 * k, 200 * k),
        child: UiPaperTheme(
          child: Builder(builder: (context) {
            return Container(
              width: 470 * k,
              decoration: BoxDecoration(
                color: UiColors.paperSolid,
                borderRadius: BorderRadius.circular(UiRadius.lg * k),
                border: Border.all(color: UiColors.inkSoft, width: 1.6 * k),
                boxShadow: UiShadows.card(k),
              ),
              padding: EdgeInsets.all(UiSpace.md * k),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Row(
                    children: [
                      Text('Herramientas de desarrollo',
                          style: UiText.title(k).copyWith(fontSize: 20 * k)),
                      const Spacer(),
                      Text('F9', style: UiText.detail(k)),
                      IconButton(
                        onPressed: widget.onClose,
                        icon: const Icon(Icons.close),
                        tooltip: 'Cerrar (F9)',
                      ),
                    ],
                  ),
                  SegmentedButton<_Tab>(
                    segments: const [
                      ButtonSegment(value: _Tab.items, label: Text('Objetos')),
                      ButtonSegment(
                          value: _Tab.creatures, label: Text('Criaturas')),
                      ButtonSegment(value: _Tab.world, label: Text('Mundo')),
                    ],
                    selected: {_tab},
                    showSelectedIcon: false,
                    onSelectionChanged: (s) => setState(() => _tab = s.first),
                  ),
                  SizedBox(height: 10 * k),
                  Expanded(
                    child: switch (_tab) {
                      _Tab.items => _items(k),
                      _Tab.creatures => _creatures(k),
                      _Tab.world => _world(k),
                    },
                  ),
                ],
              ),
            );
          }),
        ),
      ),
    );
  }

  Widget _items(double k) {
    final list = DevTools.items(_query.text, _cat);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        TextField(
          controller: _query,
          decoration: const InputDecoration(
            labelText: 'Buscar',
            prefixIcon: Icon(Icons.search),
            isDense: true,
          ),
          onChanged: (_) => setState(() {}),
        ),
        SizedBox(height: 8 * k),
        Wrap(
          spacing: 6 * k,
          runSpacing: 4 * k,
          children: [
            for (final c in DevCategory.values)
              ChoiceChip(
                label: Text(c.label),
                selected: _cat == c,
                visualDensity: VisualDensity.compact,
                onSelected: (_) => setState(() => _cat = c),
              ),
          ],
        ),
        SizedBox(height: 6 * k),
        Text('Clic: 1 · Shift+clic: un montón · ${list.length} objetos',
            style: UiText.detail(k)),
        SizedBox(height: 6 * k),
        Expanded(
          child: GridView.builder(
            gridDelegate: SliverGridDelegateWithMaxCrossAxisExtent(
              maxCrossAxisExtent: 52 * k,
              mainAxisSpacing: 4 * k,
              crossAxisSpacing: 4 * k,
            ),
            itemCount: list.length,
            itemBuilder: (context, i) {
              final d = list[i];
              return Tooltip(
                message: d.name,
                waitDuration: const Duration(milliseconds: 250),
                child: InkWell(
                  borderRadius: BorderRadius.circular(8 * k),
                  onTap: () {
                    final n = DevTools.amountFor(d,
                        shift: HardwareKeyboard.instance.isShiftPressed);
                    widget.host.give(d.id, n);
                  },
                  child: Container(
                    decoration: BoxDecoration(
                      color: UiColors.paper,
                      borderRadius: BorderRadius.circular(8 * k),
                      border: Border.all(color: UiColors.inkSoft),
                    ),
                    alignment: Alignment.center,
                    child: ItemIcon(d.id, size: 38 * k),
                  ),
                ),
              );
            },
          ),
        ),
      ],
    );
  }

  Widget _creatures(double k) {
    final q = DevTools.fold(_creatureQuery.text.trim());
    final codex = PlanetCodex.active;
    final species = [
      for (final s in codex.species)
        if (q.isEmpty || DevTools.fold(s.name).contains(q) || '${s.number}' == q)
          s,
    ];
    Widget row(String title, String sub, List<Widget> actions) => Padding(
          padding: EdgeInsets.symmetric(vertical: 2 * k),
          child: Row(
            children: [
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(title, style: UiText.body(k)),
                    if (sub.isNotEmpty) Text(sub, style: UiText.detail(k)),
                  ],
                ),
              ),
              ...actions,
            ],
          ),
        );
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        TextField(
          controller: _creatureQuery,
          decoration: const InputDecoration(
            labelText: 'Buscar en el Códice',
            prefixIcon: Icon(Icons.search),
            isDense: true,
          ),
          onChanged: (_) => setState(() {}),
        ),
        SizedBox(height: 6 * k),
        Expanded(
          child: ListView(
            children: [
              Text(
                  'Códice ${codex.isClassic ? 'clásico' : 'del planeta'} · '
                  '${codex.species.length} especies',
                  style: UiText.detail(k)),
              for (final s in species)
                row('#${s.number.toString().padLeft(3, '0')} ${s.name}',
                    [
                  ...s.elements.map(Elements.label),
                  Codex.rideLabel(s),
                ].join(' · '), [
                  TextButton(
                      onPressed: () => widget.host.spawnWild(s),
                      child: const Text('Salvaje')),
                  TextButton(
                      onPressed: () => widget.host.tame(s),
                      child: const Text('Domada')),
                ]),
              const Divider(),
              Text('Titanes', style: UiText.title(k).copyWith(fontSize: 16 * k)),
              row('El más cercano', 'Te deja junto a él (otra vez: el siguiente)',
                  [
                TextButton(
                    onPressed: () => _report(widget.host.goTitan(),
                        'Los titanes todavía no caminan'),
                    child: const Text('Ir')),
              ]),
              const Divider(),
              Text('Granja', style: UiText.title(k).copyWith(fontSize: 16 * k)),
              for (final a in Animals.farm)
                row(a.name, '', [
                  TextButton(
                      onPressed: () => widget.host.spawnAnimal(a),
                      child: const Text('Aparecer')),
                ]),
              const Divider(),
              Text('Fauna', style: UiText.title(k).copyWith(fontSize: 16 * k)),
              for (final a in Animals.all)
                row(a.name, '', [
                  TextButton(
                      onPressed: () => widget.host.spawnAnimal(a),
                      child: const Text('Aparecer')),
                ]),
            ],
          ),
        ),
      ],
    );
  }

  void _report(bool ok, String failure) {
    if (!ok) widget.host.say(failure);
  }

  Widget _world(double k) {
    Widget toggle(String label, String sub, bool value, void Function(bool) set) =>
        SwitchListTile(
          dense: true,
          contentPadding: EdgeInsets.zero,
          title: Text(label),
          subtitle: Text(sub),
          value: value,
          onChanged: (v) => setState(() => set(v)),
        );
    return ListView(
      children: [
        Text('Hora del día', style: UiText.body(k)),
        ValueListenableBuilder<double>(
          valueListenable: widget.host.hour,
          builder: (context, h, _) => Row(
            children: [
              Expanded(
                child: Slider(
                  value: h.clamp(0.0, 24.0),
                  max: 24,
                  divisions: 48,
                  label: _clock(h),
                  onChanged: widget.host.setHour,
                ),
              ),
              SizedBox(
                  width: 52 * k, child: Text(_clock(h), style: UiText.body(k))),
            ],
          ),
        ),
        Text('Clima', style: UiText.body(k)),
        SizedBox(height: 4 * k),
        Wrap(
          spacing: 6 * k,
          children: [
            for (final (name, i) in const [
              ('Despejado', 0.0),
              ('Nublado', 0.35),
              ('Lluvia', 0.6),
              ('Tormenta', 0.95),
            ])
              OutlinedButton(
                  onPressed: () => widget.host.setWeather(i), child: Text(name)),
          ],
        ),
        const Divider(),
        Text('Ir a…', style: UiText.body(k)),
        SizedBox(height: 4 * k),
        Wrap(
          spacing: 6 * k,
          runSpacing: 4 * k,
          children: [
            OutlinedButton(
                onPressed: () => _report(
                    widget.host.goCave(), 'No hay bocas de cueva cerca'),
                child: const Text('Boca de cueva')),
            OutlinedButton(
                onPressed: () => _report(
                    widget.host.goTitan(), 'Los titanes todavía no caminan'),
                child: const Text('Titán')),
            OutlinedButton(
                onPressed: () =>
                    _report(widget.host.goVillage(), 'No hay aldeas'),
                child: const Text('Aldea')),
          ],
        ),
        const Divider(),
        toggle('Volar libre', 'Espacio sube · C baja · Shift rápido',
            DevTools.freeFly, (v) => DevTools.freeFly = v),
        toggle('Sin daño', 'Nada te quita vida', DevTools.noDamage,
            (v) => DevTools.noDamage = v),
        toggle('Recetas: todas', 'Todas a la vista; no se aprenden',
            DevTools.allRecipes, (v) => DevTools.allRecipes = v),
        SizedBox(height: 6 * k),
        Text('Nada de esto se guarda: al cerrar el juego se apaga. '
            'Solo quedan los objetos y las criaturas que te diste.',
            style: UiText.detail(k)),
      ],
    );
  }

  static String _clock(double h) {
    final m = ((h % 24) * 60).round();
    return '${(m ~/ 60).toString().padLeft(2, '0')}:'
        '${(m % 60).toString().padLeft(2, '0')}';
  }
}
