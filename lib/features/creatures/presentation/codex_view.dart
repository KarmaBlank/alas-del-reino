import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../domain/codex.dart';
import '../domain/creature_family.dart';
import 'creature_controller.dart';

/// Aviso de criaturas (abajo al centro): Códice, doma y compañeras.
class CreatureHudView extends StatelessWidget {
  const CreatureHudView({super.key, required this.hud});
  final ValueNotifier<CreatureHud?> hud;

  @override
  Widget build(BuildContext context) => ValueListenableBuilder<CreatureHud?>(
    valueListenable: hud,
    builder: (context, h, _) {
      final k = UiScale.of(context);
      // Papel del cuaderno (`ui.md`); entra y sale con fundido.
      return AnimatedSwitcher(
        duration: UiMotion.change,
        child: h == null
            ? const SizedBox.shrink()
            : UiCard(
                key: ValueKey(h.line),
                padding: EdgeInsets.symmetric(
                  horizontal: UiSpace.lg * k,
                  vertical: UiSpace.sm * k,
                ),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Text(h.line, style: UiText.body(k)),
                    if (h.detail != null)
                      Text(h.detail!, style: UiText.detail(k)),
                  ],
                ),
              ),
      );
    },
  );
}

/// El Códice (`criaturas.md` §8.2), tecla J: un libro con las entradas
/// por familia. Solo se arma al abrirlo (no cuesta nada cerrado, §21.5
/// del paraguas). El dibujo de cada criatura llega en una versión
/// siguiente; por ahora, nombre, nivel y datos que ya conoces.
class CodexView extends StatelessWidget {
  const CodexView({super.key, required this.controller});
  final CreatureController controller;

  static const _paper = Color(0xfff3e6c8);
  static const _ink = Color(0xff3a2a1a);

  @override
  Widget build(BuildContext context) => ValueListenableBuilder<bool>(
    valueListenable: controller.codexOpen,
    builder: (context, open, _) {
      if (!open) return const SizedBox.shrink();
      final codex = controller.codex;
      return Center(
        child: Container(
          width: 760,
          height: 520,
          decoration: BoxDecoration(
            color: _paper,
            borderRadius: BorderRadius.circular(14),
            border: Border.all(color: const Color(0xff6b4a2a), width: 6),
          ),
          padding: const EdgeInsets.all(18),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                'Códice — ${codex.bondedSpecies} vinculadas · '
                '${codex.countAtLeast(CodexLevel.seen)} vistas de ${Codex.total}',
                style: const TextStyle(
                  color: _ink,
                  fontSize: 20,
                  fontWeight: FontWeight.bold,
                ),
              ),
              const SizedBox(height: 10),
              Expanded(
                child: ListView(
                  children: [
                    for (final f in CreatureFamilyId.values) ...[
                      Padding(
                        padding: const EdgeInsets.only(top: 8, bottom: 4),
                        child: Text(
                          '${f.label} · ${f.culture}',
                          style: const TextStyle(
                            color: _ink,
                            fontSize: 15,
                            fontWeight: FontWeight.w600,
                          ),
                        ),
                      ),
                      Wrap(
                        spacing: 8,
                        runSpacing: 8,
                        children: [
                          for (final s in codexSpecies.where(
                            (s) => s.family == f,
                          ))
                            _cell(s, codex),
                        ],
                      ),
                    ],
                  ],
                ),
              ),
              const Text(
                'J cierra · V saca o guarda la compañera · X la llama',
                style: TextStyle(color: _ink, fontSize: 12),
              ),
            ],
          ),
        ),
      );
    },
  );

  Widget _cell(SpeciesDef s, Codex codex) {
    final level = codex.levelOf(s.number);
    final e = codex.entry(s.number);
    final color = switch (level) {
      CodexLevel.unknown => const Color(0x22000000),
      CodexLevel.seen => const Color(0x553a2a1a),
      CodexLevel.known => const Color(0x88b08850),
      CodexLevel.bonded => Color(0xff000000 | s.palette.base),
    };
    final lines = <String>[
      '#${s.number.toString().padLeft(3, '0')} ${Codex.displayName(s, level)}',
      if (level.index >= CodexLevel.known.index) ...[
        s.elements.map(_element).join(' / '),
        if (e.favoriteKnown) 'Le gusta: ${_food(s.favorite)}',
        _temper(s.temperament),
      ],
      if (level == CodexLevel.bonded && s.rideable) 'Se monta',
      if (e.rareSeen) '✦ viste la rara',
    ];
    return Container(
      width: 170,
      height: 78,
      padding: const EdgeInsets.all(6),
      decoration: BoxDecoration(
        color: color,
        borderRadius: BorderRadius.circular(6),
      ),
      child: Text(
        lines.join('\n'),
        style: TextStyle(
          color: level == CodexLevel.bonded ? Colors.white : _ink,
          fontSize: 11,
        ),
      ),
    );
  }

  static String _element(CreatureElement e) => switch (e) {
    CreatureElement.fire => 'Fuego',
    CreatureElement.wind => 'Viento',
    CreatureElement.water => 'Agua',
    CreatureElement.plant => 'Planta',
    CreatureElement.earth => 'Tierra',
    CreatureElement.stone => 'Piedra',
    CreatureElement.light => 'Luz',
  };

  static String _food(Food f) => switch (f) {
    Food.berries => 'bayas',
    Food.fruit => 'fruta',
    Food.fish => 'peces',
    Food.seeds => 'semillas',
    Food.kelp => 'algas',
    Food.mushrooms => 'hongos',
    Food.honey => 'miel',
  };

  static String _temper(Temperament t) => switch (t) {
    Temperament.shy => 'Tímida',
    Temperament.curious => 'Curiosa',
    Temperament.territorial => 'Territorial',
    Temperament.sleepy => 'Dormilona',
  };
}
