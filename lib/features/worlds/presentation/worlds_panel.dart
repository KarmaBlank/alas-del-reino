import 'package:flutter/services.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_tokens.dart';
import '../domain/world_list.dart';
import 'worlds.dart';

/// La lista de mundos del inicio (`mundos.md` §5): cada uno con su nombre,
/// semilla y última partida, y «Nuevo mundo» con nombre y semilla al azar
/// (editable). Va dentro del panel de inicio.
class WorldsPanel extends StatefulWidget {
  const WorldsPanel({super.key, required this.onBack, this.onOpen});

  /// Vuelve al inicio.
  final VoidCallback onBack;

  /// Abre un mundo (por defecto, [Worlds.open]: sin cerrar el juego).
  final Future<void> Function(String id)? onOpen;

  @override
  State<WorldsPanel> createState() => _WorldsPanelState();
}

class _WorldsPanelState extends State<WorldsPanel> {
  bool _creating = false;
  bool _opening = false;
  final _name = TextEditingController();
  final _seed = TextEditingController();

  @override
  void dispose() {
    _name.dispose();
    _seed.dispose();
    super.dispose();
  }

  void _startNew() {
    setState(() {
      _creating = true;
      _name.text = 'Mundo ${Worlds.list.worlds.length + 1}';
      _seed.text = '${WorldList.randomSeed()}';
    });
  }

  Future<void> _open(String id) async {
    if (id == Worlds.current.id) {
      widget.onBack();
      return;
    }
    setState(() => _opening = true);
    await (widget.onOpen ?? Worlds.open)(id);
  }

  Future<void> _create() async {
    final seed = int.tryParse(_seed.text.trim()) ?? WorldList.randomSeed();
    final w = Worlds.create(_name.text, seed.abs() % (1 << 30));
    await _open(w.id);
  }

  static String _date(DateTime? d) {
    if (d == null) return 'sin jugar';
    String two(int n) => n.toString().padLeft(2, '0');
    return '${two(d.day)}/${two(d.month)}/${d.year} ${two(d.hour)}:${two(d.minute)}';
  }

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final theme = Theme.of(context);
    if (_opening) {
      return Padding(
        padding: EdgeInsets.all(24 * k),
        child: Text('Abriendo el mundo…',
            textAlign: TextAlign.center, style: theme.textTheme.titleMedium),
      );
    }
    if (_creating) {
      return Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text('Nuevo mundo', style: UiText.title(k)),
          const SizedBox(height: 12),
          TextField(
            controller: _name,
            maxLength: 28,
            decoration:
                const InputDecoration(labelText: 'Nombre', counterText: ''),
          ),
          const SizedBox(height: 8),
          Row(
            children: [
              Expanded(
                child: TextField(
                  controller: _seed,
                  keyboardType: TextInputType.number,
                  inputFormatters: [FilteringTextInputFormatter.digitsOnly],
                  decoration: const InputDecoration(labelText: 'Semilla'),
                ),
              ),
              IconButton(
                tooltip: 'Otra al azar',
                onPressed: () =>
                    setState(() => _seed.text = '${WorldList.randomSeed()}'),
                icon: const Icon(Icons.casino_outlined),
              ),
            ],
          ),
          const SizedBox(height: 6),
          Text(
            'Empieza desde cero: Códice y titanes propios de la semilla. '
            'Tus otros mundos no se tocan.',
            style: theme.textTheme.bodySmall,
          ),
          const SizedBox(height: 12),
          FilledButton(onPressed: _create, child: const Text('Crear y jugar')),
          const SizedBox(height: 8),
          TextButton(
            onPressed: () => setState(() => _creating = false),
            child: const Text('Volver'),
          ),
        ],
      );
    }
    final worlds = Worlds.list.sorted;
    return Column(
      mainAxisSize: MainAxisSize.min,
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text('Mundos', style: UiText.title(k)),
        const SizedBox(height: 10),
        ConstrainedBox(
          constraints: BoxConstraints(maxHeight: 300 * k),
          child: ListView(
            shrinkWrap: true,
            children: [
              for (final w in worlds)
                Card(
                  margin: EdgeInsets.only(bottom: 6 * k),
                  child: ListTile(
                    title: Text(w.name),
                    subtitle: Text('Semilla ${w.seed} · ${_date(w.lastPlayed)}'),
                    trailing: w.id == Worlds.current.id
                        ? const Text('Abierto')
                        : FilledButton.tonal(
                            onPressed: () => _open(w.id),
                            child: const Text('Jugar'),
                          ),
                    onTap: () => _open(w.id),
                  ),
                ),
            ],
          ),
        ),
        const SizedBox(height: 10),
        FilledButton(onPressed: _startNew, child: const Text('Nuevo mundo')),
        const SizedBox(height: 8),
        TextButton(onPressed: widget.onBack, child: const Text('Volver')),
      ],
    );
  }
}
