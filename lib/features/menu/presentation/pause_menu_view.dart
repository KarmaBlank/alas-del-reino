import 'package:flutter/foundation.dart';
import 'package:material_ui/material_ui.dart';

import '../../../app/app_version.dart';
import '../../../core/display/display_controller.dart';
import '../../../core/display/display_mode.dart';
import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../../audio/presentation/music_controller.dart';
import '../../flight/data/camera_settings_store.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../update/presentation/update_controller.dart';
import '../../world/domain/render_quality.dart';
import '../../world/presentation/quality_picker.dart';
import '../../world/presentation/world_game.dart';
import '../domain/pause_menu.dart';
import 'character_view.dart';
import 'pause_menu_controller.dart';
import '../../devtools/domain/dev_tools.dart';
import '../../../core/display/draw_distance.dart';

/// Lo que Opciones › Gráficos lee y cambia del juego.
class GraphicsHooks {
  const GraphicsHooks({
    required this.quality,
    required this.renderScale,
    required this.setQuality,
  });
  final ValueListenable<QualityMode> quality;
  final ValueListenable<double> renderScale;
  final ValueChanged<QualityMode> setQuality;
}

/// El menú de pausa (`ui.md` §13): velo, tarjeta y, adentro, la
/// principal u Opciones. Los clics no pasan al mundo.
class PauseMenuView extends StatelessWidget {
  const PauseMenuView({
    super.key,
    required this.menu,
    required this.onChoose,
    required this.graphics,
    required this.inRoom,
    required this.guideHidden,
    required this.onToggleGuide,
    required this.onShowControls,
    this.onChanged,
    this.updates,
    this.character,
  });

  /// La pantalla de personaje (§13.7); null: la entrada no hace nada.
  final CharacterHooks? character;

  final PauseMenuController menu;

  /// Un ajuste cambió (p. ej. el tamaño de la interfaz: la página se
  /// redibuja entera).
  final VoidCallback? onChanged;

  /// Lo que hace la página con una entrada que sale del menú.
  final ValueChanged<PauseEntry> onChoose;
  final GraphicsHooks graphics;

  /// En una sala del coop el mundo no se detiene (§13.1).
  final bool Function() inRoom;
  final bool Function() guideHidden;
  final VoidCallback onToggleGuide;
  final VoidCallback onShowControls;
  final UpdateController? updates;

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: menu,
      builder: (context, _) {
        final s = menu.state;
        final options = s.screen == PauseScreen.options;
        final sheet = s.screen == PauseScreen.character;
        final sub = options || sheet;
        return UiPaperTheme(
          child: UiPanel(
            open: s.open,
            title: options
                ? 'Opciones'
                : sheet
                ? 'Personaje'
                : inRoom()
                ? 'Menú'
                : 'En pausa',
            closeHint: sub ? 'Esc volver' : 'Esc continuar',
            onClose: sub ? menu.back : menu.close,
            maxWidth: sheet
                ? 820
                : options
                ? 760
                : 460,
            maxHeight: sub ? 720 : 760,
            child: AnimatedSwitcher(
              duration: UiMotion.quick,
              child: sheet && character != null
                  ? CharacterView(
                      key: const ValueKey('personaje'),
                      hooks: character!,
                    )
                  : options
                  ? _Options(
                      key: const ValueKey('opciones'),
                      menu: menu,
                      graphics: graphics,
                      guideHidden: guideHidden,
                      onToggleGuide: onToggleGuide,
                      onShowControls: onShowControls,
                      onChanged: onChanged,
                    )
                  : _Main(
                      key: const ValueKey('principal'),
                      menu: menu,
                      onChoose: onChoose,
                      inRoom: inRoom(),
                      updates: updates,
                    ),
            ),
          ),
        );
      },
    );
  }
}

class _Main extends StatelessWidget {
  const _Main({
    super.key,
    required this.menu,
    required this.onChoose,
    required this.inRoom,
    this.updates,
  });

  final PauseMenuController menu;
  final ValueChanged<PauseEntry> onChoose;
  final bool inRoom;
  final UpdateController? updates;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final s = menu.state;
    return SingleChildScrollView(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        mainAxisSize: MainAxisSize.min,
        children: [
          for (final e in PauseEntry.values)
            Padding(
              padding: EdgeInsets.only(bottom: UiSpace.sm * k),
              child: _Entry(
                label: e.label,
                selected: s.open && s.selected == e.index,
                onTap: () {
                  final out = menu.choose(e);
                  if (out != null) onChoose(out);
                },
              ),
            ),
          SizedBox(height: UiSpace.xs * k),
          Text(
            inRoom
                ? 'Estás en una sala: el mundo sigue mientras miras el menú.'
                : 'El mundo está en pausa. Se guarda solo mientras juegas.',
            style: UiText.detail(k),
          ),
          if (updates case final u?) _UpdateLine(updates: u),
        ],
      ),
    );
  }
}

/// Una entrada de la principal: tarjeta ancha; la marcada (flechas o
/// mouse encima) con borde de oro.
class _Entry extends StatefulWidget {
  const _Entry({
    required this.label,
    required this.selected,
    required this.onTap,
  });
  final String label;
  final bool selected;
  final VoidCallback onTap;

  @override
  State<_Entry> createState() => _EntryState();
}

class _EntryState extends State<_Entry> {
  bool _hover = false;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final on = widget.selected || _hover;
    return MouseRegion(
      cursor: SystemMouseCursors.click,
      onEnter: (_) => setState(() => _hover = true),
      onExit: (_) => setState(() => _hover = false),
      child: GestureDetector(
        onTap: widget.onTap,
        child: AnimatedContainer(
          duration: UiMotion.quick,
          padding: EdgeInsets.symmetric(
            horizontal: UiSpace.lg * k,
            vertical: UiSpace.sm * k,
          ),
          decoration: BoxDecoration(
            color: on
                ? UiColors.gold.withValues(alpha: 0.25)
                : UiColors.paperSolid,
            borderRadius: BorderRadius.circular(UiRadius.md * k),
            border: Border.all(
              color: on ? UiColors.gold : UiColors.inkSoft,
              width: (on ? 2.2 : 1.4) * k,
            ),
          ),
          child: Text(widget.label, style: UiText.subtitle(k)),
        ),
      ),
    );
  }
}

/// Versión y buscar actualización, al pie de la principal
/// (`distribution.md`).
class _UpdateLine extends StatelessWidget {
  const _UpdateLine({required this.updates});
  final UpdateController updates;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    return ListenableBuilder(
      listenable: updates,
      builder: (context, _) {
        final status = switch (updates.phase) {
          UpdatePhase.idle => 'Worldloom $appVersion',
          UpdatePhase.checking => 'Buscando…',
          UpdatePhase.upToDate =>
            updates.message ?? 'Tienes la última versión ($appVersion).',
          UpdatePhase.available =>
            'Hay una versión nueva: ${updates.release?.version}',
          UpdatePhase.downloading =>
            'Descargando… ${(updates.progress * 100).round()} %',
          UpdatePhase.installing => 'Instalando (el juego se cierra)…',
          UpdatePhase.failed =>
            'No se pudo: ${updates.message ?? 'sin conexión'}',
        };
        return Padding(
          padding: EdgeInsets.only(top: UiSpace.md * k),
          child: Wrap(
            crossAxisAlignment: WrapCrossAlignment.center,
            spacing: UiSpace.md * k,
            runSpacing: UiSpace.xs * k,
            children: [
              Text(status, style: UiText.detail(k)),
              if (updates.phase == UpdatePhase.available)
                UiButton(
                  label: 'Actualizar',
                  primary: true,
                  onTap: updates.update,
                )
              else
                UiButton(
                  label: 'Buscar actualización',
                  enabled: !updates.busy,
                  onTap: updates.check,
                ),
            ],
          ),
        );
      },
    );
  }
}

class _Options extends StatefulWidget {
  const _Options({
    super.key,
    required this.menu,
    required this.graphics,
    required this.guideHidden,
    required this.onToggleGuide,
    required this.onShowControls,
    this.onChanged,
  });

  final PauseMenuController menu;
  final VoidCallback? onChanged;
  final GraphicsHooks graphics;
  final bool Function() guideHidden;
  final VoidCallback onToggleGuide;
  final VoidCallback onShowControls;

  @override
  State<_Options> createState() => _OptionsState();
}

class _OptionsState extends State<_Options> {
  void _changed() {
    setState(() {});
    widget.onChanged?.call();
  }

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final tab = widget.menu.state.tab;
    // Deslizadores e interruptores pintan sobre un Material.
    return Material(
      type: MaterialType.transparency,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        mainAxisSize: MainAxisSize.min,
        children: [
          Wrap(
            spacing: UiSpace.sm * k,
            runSpacing: UiSpace.xs * k,
            children: [
              for (final t in OptionsTab.values)
                UiChip(
                  label: t.label,
                  selected: t == tab,
                  onTap: () => widget.menu.pickTab(t),
                ),
            ],
          ),
          SizedBox(height: UiSpace.md * k),
          Flexible(
            child: SingleChildScrollView(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: switch (tab) {
                  OptionsTab.graphics => _graphics(k),
                  OptionsTab.display => _display(k),
                  OptionsTab.sound => _sound(k),
                  OptionsTab.controls => _controls(k),
                  OptionsTab.accessibility => _accessibility(k),
                  OptionsTab.language => _language(k),
                },
              ),
            ),
          ),
          SizedBox(height: UiSpace.sm * k),
          const UiKeyLegend([('← →', 'pestaña'), ('Esc', 'volver')]),
        ],
      ),
    );
  }

  Widget _label(double k, String text, [String? what]) => Padding(
    padding: EdgeInsets.only(top: UiSpace.sm * k),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(text, style: UiText.body(k)),
        if (what != null) Text(what, style: UiText.detail(k)),
      ],
    ),
  );

  Widget _slider({
    required double value,
    required double min,
    required double max,
    required ValueChanged<double> onChanged,
    ValueChanged<double>? onEnd,
  }) => Slider(
    value: value.clamp(min, max),
    min: min,
    max: max,
    onChanged: (v) {
      onChanged(v);
      _changed();
    },
    onChangeEnd: onEnd,
  );

  // Fila propia y no SwitchListTile: sobre el papel (un DecoratedBox con
  // color) el ListTile se queja de que su fondo no se vería.
  Widget _switch(double k, String label, bool value, ValueChanged<bool> set) =>
      Padding(
        padding: EdgeInsets.only(top: UiSpace.xs * k),
        child: Row(
          children: [
            Expanded(child: Text(label, style: UiText.body(k))),
            Switch(
              value: value,
              onChanged: (v) {
                set(v);
                _changed();
              },
            ),
          ],
        ),
      );

  /// Pantalla (`ui.md` §13.3): las tres formas, la elegida resaltada.
  /// Alt+Enter cambia entre pantalla completa y la ventana de antes.
  List<Widget> _display(double k) {
    final d = DisplayController.live;
    return [
      UiSectionTitle('Pantalla'),
      if (d == null)
        _label(k, 'No disponible aquí.')
      else
        ValueListenableBuilder<DisplayMode>(
          valueListenable: d.mode,
          builder: (context, mode, _) => Padding(
            padding: EdgeInsets.only(top: UiSpace.sm * k),
            child: Wrap(
              spacing: UiSpace.sm * k,
              runSpacing: UiSpace.xs * k,
              children: [
                for (final m in DisplayMode.values)
                  UiChip(
                    label: m.label,
                    selected: m == mode,
                    onTap: () => d.set(m),
                  ),
              ],
            ),
          ),
        ),
      _label(
        k,
        'Alt+Enter',
        'Entra y sale de pantalla completa. Se recuerda entre partidas.',
      ),
    ];
  }

  List<Widget> _graphics(double k) {
    final g = widget.graphics;
    return [
      UiSectionTitle('Gráficos'),
      ListenableBuilder(
        listenable: Listenable.merge([g.quality, g.renderScale]),
        builder: (context, _) => Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            _label(
              k,
              'Calidad · ${g.quality.value.label}'
              ' (resolución ${(g.renderScale.value * 100).round()} %)',
              WorldGame.autopilot && WorldGame.measureQuality != null
                  ? 'Fijada por la medición (--medir).'
                  : 'Automática baja la resolución si no llega a 60 FPS.',
            ),
            SizedBox(height: UiSpace.xs * k),
            QualityPicker(
              selected: g.quality.value,
              onPick: (m) {
                CameraSettingsStore.saveQuality(m.name);
                g.setQuality(m);
              },
            ),
          ],
        ),
      ),
      // Tope de FPS (`render_quality.md` §4).
      _label(k, 'Límite de FPS'),
      SizedBox(height: UiSpace.xs * k),
      Wrap(
        spacing: UiSpace.sm * k,
        children: [
          for (final (label, cap) in [
            ('Sin límite', null),
            ('60', 60.0),
            ('30', 30.0),
          ])
            UiChip(
              label: label,
              selected: WorldGame.fpsLimit == cap,
              onTap: () {
                WorldGame.fpsLimit = cap;
                CameraSettingsStore.saveFpsLimit(cap);
                _changed();
              },
            ),
        ],
      ),
      // Distancia de dibujado (`rendimiento.md` §9.7): multiplica los
      // radios de dibujo de cada tipo; más allá, montañas y niebla.
      _label(k, 'Distancia de dibujado',
          'Más corta, más FPS. Lo lejano aparece y se va con fundido.'),
      SizedBox(height: UiSpace.xs * k),
      Wrap(
        spacing: UiSpace.sm * k,
        children: [
          for (final d in DrawDistance.values)
            UiChip(
              label: d.label,
              selected: DrawDistance.current == d,
              onTap: () {
                DrawDistance.current = d;
                CameraSettingsStore.saveDrawDistance(d.name);
                _changed();
              },
            ),
        ],
      ),
      _label(
        k,
        'Campo de visión en primera persona · '
        '${FollowCamera.firstPersonFov.round()}°',
      ),
      _slider(
        value: FollowCamera.firstPersonFov,
        min: 40,
        max: 100,
        onChanged: (v) => FollowCamera.firstPersonFov = v,
        onEnd: CameraSettingsStore.saveFirstPersonFov,
      ),
    ];
  }

  List<Widget> _sound(double k) => [
    UiSectionTitle('Sonido'),
    _label(k, 'Música · ${(MusicController.volume * 100).round()} %'),
    _slider(
      value: MusicController.volume,
      min: 0,
      max: 1,
      onChanged: (v) => MusicController.volume = v,
      onEnd: (_) => MusicController.saveVolume(),
    ),
    _label(
      k,
      'Ambiente · ${(MusicController.ambientVolume * 100).round()} %',
      'Viento, hojas y agua.',
    ),
    _slider(
      value: MusicController.ambientVolume,
      min: 0,
      max: 1,
      onChanged: (v) => MusicController.ambientVolume = v,
      onEnd: (_) => MusicController.saveAmbientVolume(),
    ),
  ];

  List<Widget> _controls(double k) {
    final factor = FollowCamera.sensitivity / FollowCamera.defaultSensitivity;
    return [
      UiSectionTitle('Controles'),
      _label(k, 'Sensibilidad de la cámara · ×${factor.toStringAsFixed(2)}'),
      _slider(
        value: factor,
        min: 0.2,
        max: 2.5,
        onChanged: (v) =>
            FollowCamera.sensitivity = FollowCamera.defaultSensitivity * v,
        onEnd: (_) =>
            CameraSettingsStore.saveSensitivity(FollowCamera.sensitivity),
      ),
      _label(k, 'Manejar el ave'),
      SizedBox(height: UiSpace.xs * k),
      Wrap(
        spacing: UiSpace.sm * k,
        children: [
          for (final (label, camera) in [
            ('Con teclas', false),
            ('Con la cámara', true),
          ])
            UiChip(
              label: label,
              selected: FollowCamera.steerByCamera == camera,
              onTap: () {
                FollowCamera.steerByCamera = camera;
                CameraSettingsStore.saveFlag('ave_con_camara', camera);
                _changed();
              },
            ),
        ],
      ),
      _switch(
        k,
        'Invertir cámara (mouse arriba mira abajo)',
        FollowCamera.invertY,
        (v) {
          FollowCamera.invertY = v;
          CameraSettingsStore.saveFlag('invertir_camara', v);
        },
      ),
      _switch(k, 'Invertir vuelo (W baja, S sube)', WorldGame.invertFlight, (
        v,
      ) {
        WorldGame.invertFlight = v;
        CameraSettingsStore.saveFlag('invertir_vuelo', v);
      }),
      // `herramientas_dev.md` §1: apagado por defecto; F9 abre el panel.
      _switch(k, 'Herramientas de desarrollo (F9)', DevTools.enabled, (v) {
        DevTools.enabled = v;
        if (!v) DevTools.reset();
        CameraSettingsStore.saveFlag('herramientas_dev', v);
      }),
      SizedBox(height: UiSpace.sm * k),
      Wrap(
        spacing: UiSpace.sm * k,
        runSpacing: UiSpace.xs * k,
        children: [
          UiButton(
            label: 'Ver todas las teclas (F1)',
            onTap: widget.onShowControls,
          ),
          UiButton(
            label: 'Valores por defecto',
            onTap: () {
              FollowCamera.sensitivity = FollowCamera.defaultSensitivity;
              FollowCamera.firstPersonFov = FollowCamera.defaultFirstPersonFov;
              CameraSettingsStore.saveSensitivity(FollowCamera.sensitivity);
              CameraSettingsStore.saveFirstPersonFov(
                FollowCamera.firstPersonFov,
              );
              _changed();
            },
          ),
        ],
      ),
    ];
  }

  List<Widget> _accessibility(double k) => [
    UiSectionTitle('Accesibilidad'),
    _label(
      k,
      'Tamaño de la interfaz · ${(UiScale.user * 100).round()} %',
      'Agranda o achica textos, barras y paneles.',
    ),
    _slider(
      value: UiScale.user,
      min: UiScale.userMin,
      max: UiScale.userMax,
      onChanged: (v) => UiScale.user = (v * 20).round() / 20,
      onEnd: (_) =>
          CameraSettingsStore.saveNumber('tamano_interfaz', UiScale.user),
    ),
    _switch(
      k,
      'Mostrar la tarjeta de primeros pasos (F2)',
      !widget.guideHidden(),
      (_) => widget.onToggleGuide(),
    ),
  ];

  List<Widget> _language(double k) => [
    UiSectionTitle('Idioma'),
    SizedBox(height: UiSpace.xs * k),
    Wrap(
      spacing: UiSpace.sm * k,
      children: const [UiChip(label: 'Español', selected: true)],
    ),
    _label(
      k,
      'Por ahora el juego está solo en español.',
      'Otros idiomas llegarán más adelante.',
    ),
  ];
}
