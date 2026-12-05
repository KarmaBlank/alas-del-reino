import 'package:flutter/services.dart';
import 'package:material_ui/material_ui.dart';

import 'coop_controller.dart';

/// Pantalla de inicio sobre el mundo (`coop.md` §7): jugar solo, crear
/// sala o unirse con un código.
class CoopStartPanel extends StatefulWidget {
  const CoopStartPanel({
    super.key,
    required this.coop,
    required this.onClose,
  });

  final CoopController coop;

  /// Se cierra (jugar solo, o ya entró a una sala).
  final VoidCallback onClose;

  @override
  State<CoopStartPanel> createState() => _CoopStartPanelState();
}

class _CoopStartPanelState extends State<CoopStartPanel> {
  late final TextEditingController _name =
      TextEditingController(text: widget.coop.name);
  final TextEditingController _code = TextEditingController();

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
    final theme = Theme.of(context);
    final online = CoopController.online;
    return ValueListenableBuilder<CoopView>(
      valueListenable: widget.coop.view,
      builder: (context, v, _) {
        final busy = v.busy != null;
        return Center(
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 380),
            child: DecoratedBox(
              decoration: BoxDecoration(
                color: Colors.black.withValues(alpha: 0.55),
                borderRadius: BorderRadius.circular(16),
              ),
              child: Padding(
                padding: const EdgeInsets.all(20),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    Text('Alas del Reino',
                        textAlign: TextAlign.center,
                        style: theme.textTheme.headlineSmall
                            ?.copyWith(color: Colors.white)),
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
                      child: const Text('Jugar solo'),
                    ),
                    const SizedBox(height: 8),
                    FilledButton.tonal(
                      onPressed:
                          busy ? null : () => _run(widget.coop.createRoom),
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
                                  () => widget.coop.joinRoom(_code.text)),
                            ),
                          ),
                        if (online) const SizedBox(width: 8),
                        Expanded(
                          flex: online ? 0 : 1,
                          child: OutlinedButton(
                            onPressed: busy
                                ? null
                                : () => _run(
                                    () => widget.coop.joinRoom(_code.text)),
                            child: Text(online
                                ? 'Unirse'
                                : 'Unirse a la sala local'),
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
                        style: theme.textTheme.bodySmall
                            ?.copyWith(color: Colors.white60),
                      ),
                    ],
                    if (v.busy != null) ...[
                      const SizedBox(height: 12),
                      Row(children: [
                        const SizedBox(
                            width: 16,
                            height: 16,
                            child: CircularProgressIndicator(strokeWidth: 2)),
                        const SizedBox(width: 10),
                        Expanded(
                          child: Text(v.busy!,
                              style: theme.textTheme.bodySmall
                                  ?.copyWith(color: Colors.white70)),
                        ),
                      ]),
                    ],
                    if (v.notice != null) ...[
                      const SizedBox(height: 12),
                      Text(v.notice!,
                          style: theme.textTheme.bodySmall
                              ?.copyWith(color: const Color(0xFFFFB38A))),
                    ],
                  ],
                ),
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
    final small = Theme.of(context).textTheme.bodySmall;
    return ValueListenableBuilder<CoopView>(
      valueListenable: coop.view,
      builder: (context, v, _) {
        final code = v.code;
        return DecoratedBox(
          decoration: BoxDecoration(
            color: Colors.black.withValues(alpha: 0.35),
            borderRadius: BorderRadius.circular(12),
          ),
          child: Padding(
            padding: const EdgeInsets.all(12),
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
                          width: 260,
                          child: Text(v.notice!,
                              style: small?.copyWith(
                                  color: const Color(0xFFFFB38A))),
                        ),
                    ]
                  : [
                      Row(mainAxisSize: MainAxisSize.min, children: [
                        Text('Sala ',
                            style: small?.copyWith(color: Colors.white70)),
                        SelectableText(code,
                            style: Theme.of(context)
                                .textTheme
                                .titleMedium
                                ?.copyWith(
                                    color: Colors.white, letterSpacing: 3)),
                        const SizedBox(width: 6),
                        IconButton(
                          tooltip: 'Copiar código',
                          icon: const Icon(Icons.copy, size: 16),
                          onPressed: () =>
                              Clipboard.setData(ClipboardData(text: code)),
                        ),
                      ]),
                      Text(
                        '${v.isHost ? 'Eres el anfitrión' : 'Invitado'}'
                        '${v.ping == null ? '' : ' · ping ${v.ping} ms'}',
                        style: small?.copyWith(color: Colors.white60),
                      ),
                      const SizedBox(height: 6),
                      if (v.players.isEmpty)
                        Text('Esperando a los demás…',
                            style: small?.copyWith(color: Colors.white60)),
                      for (final p in v.players)
                        Text(
                          '${p.name}'
                          '${v.isHost && p.ping != null ? ' · ${p.ping} ms' : ''}',
                          style: small?.copyWith(color: Colors.white),
                        ),
                      const SizedBox(height: 6),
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
