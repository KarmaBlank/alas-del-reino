import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';
import 'package:material_ui/material_ui.dart';

import '../../../app/app_version.dart';
import '../../../core/session/test_mode.dart';
import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../data/patch_notes_store.dart';
import '../data/update_service.dart';
import '../domain/patch_notes.dart';
import '../domain/release_info.dart';
import 'update_controller.dart';

/// Las notas del parche que trae el juego (assets), la más nueva primero.
Future<List<PatchNoteEntry>> loadPatchNotes() async {
  try {
    final manifest = await AssetManifest.loadFromAssetBundle(rootBundle);
    return patchNotesFrom(manifest.listAssets());
  } catch (_) {
    return const [];
  }
}

/// Muestra las notas del parche (todas las versiones, la más nueva
/// arriba) y las marca como vistas.
Future<void> showPatchNotes(
  BuildContext context, {
  List<PatchNoteEntry>? entries,
  PatchNotesStore? store,
}) async {
  final list = entries ?? await loadPatchNotes();
  if (list.isNotEmpty) {
    (store ?? PatchNotesStore()).saveSeen(list.first.version);
  }
  final texts = <String, String>{};
  for (final e in list) {
    try {
      texts[e.version] = await rootBundle.loadString(e.asset);
    } catch (_) {}
  }
  if (!context.mounted) return;
  await showDialog<void>(
    context: context,
    builder: (context) => _PatchNotesDialog(entries: list, texts: texts),
  );
}

/// Esquina de la pantalla de inicio (`distribution.md` §3, §5, §6): la
/// versión instalada, el aviso de actualización y el botón de las notas
/// del parche (con la marca NUEVO). Nunca bloquea el juego.
class UpdateCorner extends StatefulWidget {
  const UpdateCorner({
    super.key,
    this.beforeExit,
    this.service,
    this.autoCheck,
    this.autoOpenNotes = true,
    this.store,
    this.controller,
  });

  /// Si viene de afuera (el panel de ajustes también busca), lo comparte
  /// y no lo libera.
  final UpdateController? controller;

  /// Antes de cerrar para instalar: salir de la sala del coop.
  final Future<void> Function()? beforeExit;

  /// `null`: GitHub Releases del repo, con [appVersion].
  final UpdateService? service;

  /// Buscar al abrir. `null`: solo en el build de release.
  final bool? autoCheck;

  /// Al estrenar versión, las notas se abren solas una vez (§6.3).
  final bool autoOpenNotes;

  /// `null`: el archivo de `%APPDATA%` (las pruebas pasan otro).
  final PatchNotesStore? store;

  @override
  State<UpdateCorner> createState() => _UpdateCornerState();
}

class _UpdateCornerState extends State<UpdateCorner> {
  late final UpdateController _c =
      widget.controller ??
      UpdateController(
        widget.service ??
            GitHubUpdateService(
              currentVersion: appVersion,
              beforeExit: widget.beforeExit,
            ),
      );
  late final PatchNotesStore _store = widget.store ?? PatchNotesStore();
  List<PatchNoteEntry> _notes = const [];
  bool _unseen = false;

  @override
  void initState() {
    super.initState();
    if ((widget.autoCheck ?? kReleaseMode) && _c.phase == UpdatePhase.idle) {
      _c.check();
    }
    _loadNotes();
  }

  Future<void> _loadNotes() async {
    final notes = await loadPatchNotes();
    if (!mounted) return;
    setState(() {
      _notes = notes;
      _unseen = hasUnseenPatchNotes(notes, _store.loadSeen());
    });
    // En las pruebas (`--prueba`, fotos) no se abren solas: taparían las
    // fotos, y no se marcan como vistas para el jugador.
    if (_unseen && widget.autoOpenNotes && !TestMode.on) await _openNotes();
  }

  Future<void> _openNotes() async {
    setState(() => _unseen = false);
    await showPatchNotes(context, entries: _notes, store: _store);
  }

  @override
  void dispose() {
    if (widget.controller == null) _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    // Tarjeta de papel abajo a la derecha de la pantalla de inicio
    // (`ui.md`), con el tema de papel para los botones.
    final k = UiScale.of(context);
    return UiPaperTheme(
      child: ConstrainedBox(
        constraints: BoxConstraints(maxWidth: 380 * k),
        child: UiCard(
          padding: EdgeInsets.all(UiSpace.md * k),
          child: ListenableBuilder(
            listenable: _c,
            builder: (context, _) => Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.end,
              children: [
                ..._update(context),
                const SizedBox(height: 6),
                Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    TextButton(
                      key: const ValueKey('patch-notes'),
                      onPressed: _notes.isEmpty ? null : _openNotes,
                      child: const Text('Notas del parche'),
                    ),
                    if (_unseen) const _NewBadge(),
                  ],
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }

  TextStyle get _dim => UiText.detail(UiScale.of(context));

  List<Widget> _update(BuildContext context) {
    final current = 'v$appVersion';
    final rel = _c.release;
    Widget line(String text, {String? button, VoidCallback? onPressed}) => Row(
      key: const ValueKey('update-line'),
      mainAxisSize: MainAxisSize.min,
      children: [
        Flexible(child: Text(text, style: _dim)),
        if (button != null) ...[
          const SizedBox(width: 6),
          TextButton(onPressed: onPressed, child: Text(button)),
        ],
      ],
    );
    switch (_c.phase) {
      case UpdatePhase.idle:
        return [
          line(current, button: 'Buscar actualización', onPressed: _c.check),
        ];
      case UpdatePhase.checking:
        return [line('$current · buscando actualización…')];
      case UpdatePhase.upToDate:
        return [line('$current · ${_c.message ?? 'al día'}')];
      case UpdatePhase.failed when rel == null:
        return [
          line(
            '$current · ${_c.message ?? 'No se pudo buscar.'}',
            button: 'Reintentar',
            onPressed: _c.check,
          ),
        ];
      case UpdatePhase.available:
      case UpdatePhase.downloading:
      case UpdatePhase.installing:
      case UpdatePhase.failed:
        return _available(context, rel!, current);
    }
  }

  List<Widget> _available(
    BuildContext context,
    ReleaseInfo rel,
    String current,
  ) {
    final blocks = parsePatchNotes(rel.notes)
        .where((b) => !(b.kind == NoteBlockKind.heading && b.level == 1))
        .toList();
    return [
      Text(
        'Hay una versión nueva: ${rel.version}',
        key: const ValueKey('update-available'),
        style: UiText.body(
          UiScale.of(context),
          color: UiColors.goldInk,
        ).copyWith(fontWeight: FontWeight.w700),
      ),
      Text('Tienes la $current', style: _dim),
      if (blocks.isNotEmpty) ...[
        const SizedBox(height: 6),
        ConstrainedBox(
          constraints: const BoxConstraints(maxHeight: 140),
          child: SingleChildScrollView(child: _NoteBlocks(blocks: blocks)),
        ),
      ],
      const SizedBox(height: 8),
      ...switch (_c.phase) {
        UpdatePhase.downloading => [
          Text(
            'Descargando… ${(_c.progress * 100).floor()} %',
            key: const ValueKey('update-progress'),
            style: _dim,
          ),
          const SizedBox(height: 4),
          SizedBox(
            width: 220,
            child: LinearProgressIndicator(value: _c.progress),
          ),
        ],
        UpdatePhase.installing => [
          const Text(
            'Instalando: el juego se cierra y se vuelve a abrir solo.',
            key: ValueKey('update-installing'),
            style: TextStyle(color: UiColors.moss, fontSize: UiFontSize.detail),
          ),
        ],
        UpdatePhase.failed => [
          Text(
            _c.message ?? 'No se pudo actualizar.',
            style: _dim.copyWith(color: UiColors.ember),
          ),
          const SizedBox(height: 6),
          _applyButton('Reintentar'),
        ],
        _ => [_applyButton('Actualizar')],
      },
    ];
  }

  Widget _applyButton(String label) => FilledButton(
    key: const ValueKey('update-apply'),
    onPressed: _c.service.canInstall ? _c.update : null,
    child: Text(label),
  );
}

class _NewBadge extends StatelessWidget {
  const _NewBadge();

  @override
  Widget build(BuildContext context) => Container(
    key: const ValueKey('patch-notes-new'),
    padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
    decoration: BoxDecoration(
      color: UiColors.gold,
      borderRadius: BorderRadius.circular(UiRadius.sm),
      border: Border.all(color: UiColors.ink, width: 1.2),
    ),
    child: const Text(
      'Nuevo',
      style: TextStyle(
        color: UiColors.ink,
        fontSize: UiFontSize.tiny,
        fontWeight: FontWeight.w800,
      ),
    ),
  );
}

/// Bloques de markdown simple (encabezados, viñetas, párrafos).
class _NoteBlocks extends StatelessWidget {
  const _NoteBlocks({required this.blocks});
  final List<NoteBlock> blocks;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final body = UiText.detail(k, color: UiColors.ink);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      mainAxisSize: MainAxisSize.min,
      children: [
        for (final b in blocks)
          switch (b.kind) {
            NoteBlockKind.heading => Padding(
              padding: const EdgeInsets.only(top: 8, bottom: 2),
              child: Text(
                b.text,
                style: b.level == 1
                    ? UiText.subtitle(k, color: UiColors.goldInk)
                    : UiText.body(
                        k,
                        color: UiColors.goldInk,
                      ).copyWith(fontWeight: FontWeight.w700),
              ),
            ),
            NoteBlockKind.bullet => Padding(
              padding: EdgeInsets.only(left: 12.0 * b.level, top: 2),
              child: Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text('•  ', style: body),
                  Expanded(child: Text(b.text, style: body)),
                ],
              ),
            ),
            NoteBlockKind.paragraph => Padding(
              padding: const EdgeInsets.only(top: 4),
              child: Text(b.text, style: body),
            ),
          },
      ],
    );
  }
}

class _PatchNotesDialog extends StatelessWidget {
  const _PatchNotesDialog({required this.entries, required this.texts});
  final List<PatchNoteEntry> entries;
  final Map<String, String> texts;

  @override
  Widget build(BuildContext context) {
    // Papel sólido (`ui.md` R10).
    return UiPaperTheme(
      child: Dialog(
        backgroundColor: UiColors.paperSolid,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(UiRadius.lg),
          side: const BorderSide(color: UiColors.inkSoft, width: 1.6),
        ),
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 520, maxHeight: 560),
          child: Padding(
            padding: const EdgeInsets.fromLTRB(20, 16, 20, 8),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Text(
                  'Notas del parche',
                  style: UiText.title(UiScale.of(context)),
                ),
                const SizedBox(height: 8),
                Flexible(
                  child: SingleChildScrollView(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        for (final e in entries)
                          Padding(
                            padding: const EdgeInsets.only(bottom: 16),
                            child: _NoteBlocks(
                              blocks: parsePatchNotes(
                                texts[e.version] ?? '# v${e.version}',
                              ),
                            ),
                          ),
                      ],
                    ),
                  ),
                ),
                Align(
                  alignment: Alignment.centerRight,
                  child: TextButton(
                    key: const ValueKey('patch-notes-close'),
                    onPressed: () => Navigator.of(context).pop(),
                    child: const Text('Cerrar'),
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
