import 'package:flutter/services.dart';
import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../../worlds/presentation/worlds.dart';
import '../../worlds/presentation/worlds_panel.dart';
import 'coop_controller.dart';

/// Pantalla de inicio sobre el mundo (`coop.md` §7): jugar solo, crear
/// sala o unirse con un código.
class CoopStartPanel extends StatefulWidget {
  const CoopStartPanel({super.key, required this.coop, required this.onClose});

  final CoopController coop;

  /// Se cierra (jugar solo, o ya entró a una sala).
  final VoidCallback onClose;

  /// Para `--foto-dev`: abre directo en la lista de mundos.
  static bool openWorlds = false;

  @override
  State<CoopStartPanel> createState() => _CoopStartPanelState();
}

class _CoopStartPanelState extends State<CoopStartPanel> {
  late final TextEditingController _name = TextEditingController(
    text: widget.coop.name,
  );
  final TextEditingController _code = TextEditingController();

  /// La lista de mundos en vez del inicio (`mundos.md` §5).
  late bool _worlds = CoopStartPanel.openWorlds;

  @override
  void dispose() {
    _name.dispose();
    _code.dispose();
    super.dispose();
  }

  Future<void> _run(Future<void> Function() action) async {
    widget.coop.name = _name.text;
    await action();
    if (mounted && widget.coop.inRoom) widget.onClose();
  }

  @override
  Widget build(BuildContext context) {
    final online = CoopController.online;
    return ValueListenableBuilder<CoopView>(
      valueListenable: widget.coop.view,
      builder: (context, v, _) {
        final busy = v.busy != null;
        // Panel modal de papel (`ui.md` R10) con el tema de papel para
        // los campos y botones.
        final k = UiScale.of(context);
        return Center(
          child: UiEnter(
            child: UiPaperTheme(
              child: Builder(
                builder: (context) {
                  final theme = Theme.of(context);
                  return Container(
                    constraints: BoxConstraints(maxWidth: 420 * k),
                    decoration: BoxDecoration(
                      color: UiColors.paperSolid,
                      borderRadius: BorderRadius.circular(UiRadius.lg * k),
                      border: Border.all(
                        color: UiColors.inkSoft,
                        width: 1.6 * k,
                      ),
                      boxShadow: UiShadows.card(k),
                    ),
                    child: Padding(
                      padding: EdgeInsets.all(UiSpace.xl * k),
                      child: _worlds
                          ? WorldsPanel(
                              onBack: () => setState(() => _worlds = false),
                            )
                          : Column(
                        mainAxisSize: MainAxisSize.min,
                        crossAxisAlignment: CrossAxisAlignment.stretch,
                        children: [
                          Text(
                            'Worldloom',
                            textAlign: TextAlign.center,
                            style: UiText.title(k).copyWith(fontSize: 34 * k),
                          ),
                          const SizedBox(height: 16),
                          TextField(
                            controller: _name,
                            enabled: !busy,
                            maxLength: 20,
                            decoration: const InputDecoration(
                              labelText: 'Tu nombre',
                              counterText: '',
                            ),
                            onSubmitted: (t) => widget.coop.name = t,
                          ),
                          const SizedBox(height: 16),
                          FilledButton(
                            onPressed: busy
                                ? null
                                : () {
                                    widget.coop.name = _name.text;
                                    widget.onClose();
                                  },
                            child: Text(
                                'Continuar · ${Worlds.current.name}'),
                          ),
                          const SizedBox(height: 8),
                          OutlinedButton(
                            onPressed: busy
                                ? null
                                : () => setState(() => _worlds = true),
                            child: const Text('Mundos'),
                          ),
                          const SizedBox(height: 8),
                          FilledButton.tonal(
                            onPressed: busy
                                ? null
                                : () => _run(widget.coop.createRoom),
                            child: const Text('Crear sala'),
                          ),
                          const SizedBox(height: 8),
                          Row(
                            children: [
                              if (online)
                                Expanded(
                                  child: TextField(
                                    controller: _code,
                                    enabled: !busy,
                                    textCapitalization:
                                        TextCapitalization.characters,
                                    decoration: const InputDecoration(
                                      labelText: 'Código de la sala',
                                    ),
                                    onSubmitted: (_) => _run(
                                      () => widget.coop.joinRoom(_code.text),
                                    ),
                                  ),
                                ),
                              if (online) const SizedBox(width: 8),
                              Expanded(
                                flex: online ? 0 : 1,
                                child: OutlinedButton(
                                  onPressed: busy
                                      ? null
                                      : () => _run(
                                          () =>
                                              widget.coop.joinRoom(_code.text),
                                        ),
                                  child: Text(
                                    online
                                        ? 'Unirse'
                                        : 'Unirse a la sala local',
                                  ),
                                ),
                              ),
                            ],
                          ),
                          if (!online) ...[
                            const SizedBox(height: 8),
                            Text(
                              'Sala local: para probar con dos copias del juego '
                              'en esta PC (el coop por internet se activa con el '
                              'proyecto de Firebase).',
                              style: theme.textTheme.bodySmall,
                            ),
                          ],
                          if (v.busy != null) ...[
                            const SizedBox(height: 12),
                            Row(
                              children: [
                                const SizedBox(
                                  width: 16,
                                  height: 16,
                                  child: CircularProgressIndicator(
                                    strokeWidth: 2,
                                  ),
                                ),
                                const SizedBox(width: 10),
                                Expanded(
                                  child: Text(
                                    v.busy!,
                                    style: theme.textTheme.bodySmall,
                                  ),
                                ),
                              ],
                            ),
                          ],
                          if (v.notice != null) ...[
                            const SizedBox(height: 12),
                            Text(
                              v.notice!,
                              style: UiText.detail(k, color: UiColors.ember),
                            ),
                          ],
                        ],
                      ),
                    ),
                  );
                },
              ),
            ),
          ),
        );
      },
    );
  }
}

/// La sala, con el mouse suelto (Esc): código para copiar, jugadores con
/// su ping y salir. Fuera de una sala, un botón para abrir el inicio.
class CoopRoomPanel extends StatelessWidget {
  const CoopRoomPanel({
    super.key,
    required this.coop,
    required this.onOpenStart,
  });

  final CoopController coop;
  final VoidCallback onOpenStart;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final small = UiText.detail(k);
    // Tarjeta de papel en la columna de arriba a la derecha (zona C).
    return ValueListenableBuilder<CoopView>(
      valueListenable: coop.view,
      builder: (context, v, _) {
        final code = v.code;
        return UiPaperTheme(
          child: UiCard(
            padding: EdgeInsets.all(UiSpace.md * k),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              mainAxisSize: MainAxisSize.min,
              children: code == null
                  ? [
                      TextButton(
                        onPressed: onOpenStart,
                        child: const Text('Jugar con amigos'),
                      ),
                      if (v.notice != null)
                        SizedBox(
                          width: 260 * k,
                          child: Text(
                            v.notice!,
                            style: UiText.detail(k, color: UiColors.ember),
                          ),
                        ),
                    ]
                  : [
                      Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Text('Sala ', style: small),
                          SelectableText(
                            code,
                            style: UiText.subtitle(k)
                                .copyWith(letterSpacing: 3),
                          ),
                          const SizedBox(width: 6),
                          IconButton(
                            tooltip: 'Copiar código',
                            icon: const Icon(Icons.copy, size: 16),
                            onPressed: () =>
                                Clipboard.setData(ClipboardData(text: code)),
                          ),
                        ],
                      ),
                      Text(
                        '${v.isHost ? 'Eres el anfitrión' : 'Invitado'}'
                        '${v.ping == null ? '' : ' · ping ${v.ping} ms'}',
                        style: small,
                      ),
                      SizedBox(height: UiSpace.xs * k),
                      if (v.players.isEmpty)
                        Text('Esperando a los demás…', style: small),
                      for (final p in v.players)
                        Text(
                          '${p.name}'
                          '${v.isHost && p.ping != null ? ' · ${p.ping} ms' : ''}',
                          style: UiText.body(k),
                        ),
                      SizedBox(height: UiSpace.xs * k),
                      TextButton(
                        onPressed: coop.leave,
                        child: const Text('Salir de la sala'),
                      ),
                    ],
            ),
          ),
        );
      },
    );
  }
}
