import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../domain/codex.dart';
import '../domain/codex_research.dart';
import '../domain/planet_diary.dart';
import 'planet_diary_view.dart';
import '../domain/creature_family.dart';
import '../domain/planet_codex.dart';
import '../domain/tame_diet.dart';
import 'creature_controller.dart';
import 'creature_menu_view.dart';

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

/// El libro de la J (`criaturas.md` §8.2, `menu_criaturas.md`): dos
/// páginas, «Tus criaturas» y el Códice, con las entradas por familia.
/// Solo se arma al abrirlo (no cuesta nada cerrado, §21.5 del paraguas).
/// El dibujo de cada criatura llega en una versión siguiente.
class CodexView extends StatelessWidget {
  const CodexView({
    super.key,
    required this.controller,
    this.trinket,
    this.diary,
  });
  final CreatureController controller;

  /// La página «Diario» del planeta (`codice_v2.md` §4); se pide solo
  /// con esa página abierta.
  final PlanetDiaryData Function()? diary;

  /// El complemento que lleva el jugador (`combate.md` §6.2).
  final String? Function()? trinket;

  @override
  Widget build(BuildContext context) => ListenableBuilder(
    listenable: Listenable.merge([
      controller.codexOpen,
      controller.codexPage,
      controller.menuIndex,
      controller.menuRow,
      controller.menuTick,
      controller.research,
    ]),
    // Panel modal del sistema (`ui.md` R10): entra y sale con fundido.
    // Cerrado no se arma (no cuesta nada, §21.5 del paraguas).
    builder: (context, _) => AnimatedSwitcher(
      duration: UiMotion.quick,
      child: controller.codexOpen.value
          ? UiEnter(child: _book(context))
          : const SizedBox.shrink(),
    ),
  );

  Widget _book(BuildContext context) {
    final k = UiScale.of(context);
    final page = controller.codexPage.value;
    return UiPanel(
      open: true,
      title: 'Códice',
      closeHint: 'J cerrar',
      maxWidth: 1180,
      maxHeight: 820,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        mainAxisSize: MainAxisSize.min,
        children: [
          // Pestañas (`menu_criaturas.md` §1): Q y E pasan página.
          Row(
            children: [
              const UiKey('Q'),
              SizedBox(width: UiSpace.sm * k),
              UiChip(label: 'Tus criaturas', selected: page == 0),
              SizedBox(width: UiSpace.sm * k),
              UiChip(label: 'Códice', selected: page == 1),
              SizedBox(width: UiSpace.sm * k),
              if (diary != null) ...[
                UiChip(label: 'Diario', selected: page == 2),
                SizedBox(width: UiSpace.sm * k),
              ],
              const UiKey('E'),
            ],
          ),
          SizedBox(height: UiSpace.md * k),
          Flexible(
            child: AnimatedSwitcher(
              duration: UiMotion.change,
              child: page == 0
                  ? CreatureMenuPage(
                      key: const ValueKey('criaturas'),
                      sheets: controller.sheets(),
                      selected: controller.menuIndex.value,
                      out: controller.party.outIndex,
                      row: controller.menuRow.value,
                      stable: controller.party.stable.length,
                      trinket: trinket?.call(),
                    )
                  : page == 2 && diary != null
                  ? PlanetDiaryPage(
                      key: const ValueKey('diario'),
                      data: diary!(),
                      codex: controller.codex,
                    )
                  : KeyedSubtree(
                      key: const ValueKey('codice'),
                      child: _codexPage(k),
                    ),
            ),
          ),
          SizedBox(height: UiSpace.sm * k),
          UiKeyLegend([
            ('Q E', 'página'),
            if (page == 0) ...[
              ('← →', 'criatura'),
              ('↑ ↓', 'mejora'),
              ('Enter', 'subir'),
            ],
            ('J', 'cerrar'),
            ('V', 'sacar o guardar tu criatura'),
            ('X', 'llamarla'),
          ]),
        ],
      ),
    );
  }

  Widget _codexPage(double k) {
    final codex = controller.codex;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      mainAxisSize: MainAxisSize.min,
      children: [
        Text(
          '${codex.bondedSpecies} vinculadas · '
          '${codex.countAtLeast(CodexLevel.seen)} vistas de ${Codex.total}',
          style: UiText.detail(k),
        ),
        // Investigación (`codice_v2.md` §1–§2): puntos y el próximo hito.
        Text(_researchLine(codex), style: UiText.detail(k, color: UiColors.moss)),
        SizedBox(height: UiSpace.md * k),
        Flexible(
          child: ListView(
            shrinkWrap: true,
            children: [
              // Por familia en modo clásico; por bioma y rol en un planeta
              // generado (`fauna_por_planeta.md` §6.2). Nunca vacías.
              for (final sec in PlanetCodex.active.sections()) ...[
                _sectionTitle(sec, codex, k),
                Wrap(
                  spacing: UiSpace.sm * k,
                  runSpacing: UiSpace.sm * k,
                  children: [
                    for (final s in sec.species) _cell(s, codex, k),
                  ],
                ),
                SizedBox(height: UiSpace.lg * k),
              ],
            ],
          ),
        ),
      ],
    );
  }

  /// Título de la sección con su progreso («3 / 12 vistas»).
  Widget _sectionTitle(CodexSection sec, Codex codex, double k) {
    final all = sec.species;
    final seen = all
        .where((s) => codex.levelOf(s.number).index >= CodexLevel.seen.index)
        .length;
    return Row(
      crossAxisAlignment: CrossAxisAlignment.baseline,
      textBaseline: TextBaseline.alphabetic,
      children: [
        Expanded(child: UiSectionTitle(sec.title)),
        Padding(
          padding: EdgeInsets.only(left: UiSpace.sm * k),
          child: Text('$seen / ${all.length}', style: UiText.detail(k)),
        ),
      ],
    );
  }

  /// Una ficha: «???» si no la viste; el nombre si la viste; los datos si
  /// la conoces; borde de oro y su color si está vinculada. El nivel
  /// también va en texto o forma, nunca solo en el color (R5).
  Widget _cell(SpeciesDef s, Codex codex, double k) {
    final level = codex.levelOf(s.number);
    final e = codex.entry(s.number);
    final unknown = level == CodexLevel.unknown;
    final bonded = level == CodexLevel.bonded;
    final details = <String>[
      // Si se monta, apenas la viste (§19.4).
      if (!unknown) Codex.rideLabel(s),
      if (!unknown) ?Codex.needsLabel(s),
      if (level.index >= CodexLevel.known.index) ...[
        s.elements.map(_element).join(' / '),
        // Conocerla ya dice qué le encanta (§17.10.4); la rara, el
        // cultivo o el pez exacto (§17.12).
        'Le encanta: ${TameDiet.favoriteLabel(s)}',
        _temper(s.temperament),
      ],
      // Vista y aún sin conocer: la pista de lo que le gusta (§17.12).
      if (level == CodexLevel.seen) TameDiet.hint(s),
      // Pista de montura y dónde vive, aun sin verla (§8.2.1).
      ...Codex.hints(s),
      if (e.rareSeen) '✦ viste la rara',
      // Sus tareas (`codice_v2.md` §1): ✓ hecha, ○ por hacer.
      if (!unknown)
        for (final t in CodexResearch.tasksOf(s))
          '${e.done(t) ? '✓' : '○'} ${CodexResearch.label(s, t)}',
    ];
    final studied = codex.studied(s.number);
    return Container(
      width: 210 * k,
      constraints: BoxConstraints(minHeight: 64 * k),
      padding: EdgeInsets.all(UiSpace.sm * k),
      decoration: BoxDecoration(
        color: unknown ? UiColors.paperDeep : UiColors.paper,
        borderRadius: BorderRadius.circular(UiRadius.md * k),
        border: Border.all(
          color: bonded ? UiColors.gold : UiColors.inkFaint,
          width: (bonded ? 2.4 : 1.2) * k,
        ),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        mainAxisSize: MainAxisSize.min,
        children: [
          Row(
            children: [
              // Mancha de su color (silueta tenue si no la viste).
              Container(
                width: 14 * k,
                height: 14 * k,
                decoration: BoxDecoration(
                  shape: BoxShape.circle,
                  color: unknown
                      ? UiColors.inkFaint
                      : Color(0xff000000 | s.palette.base),
                  border: Border.all(color: UiColors.ink, width: 1 * k),
                ),
              ),
              SizedBox(width: UiSpace.xs * k),
              Text(
                '#${s.number.toString().padLeft(3, '0')}',
                style: UiText.detail(k),
              ),
              SizedBox(width: UiSpace.xs * k),
              Expanded(
                child: Text(
                  Codex.displayName(s, level),
                  overflow: TextOverflow.ellipsis,
                  style:
                      UiText.body(
                        k,
                        color: unknown ? UiColors.missing : UiColors.ink,
                      ).copyWith(
                        fontWeight: bonded ? FontWeight.w700 : FontWeight.w500,
                      ),
                ),
              ),
            ],
          ),
          for (final d in details) Text(d, style: UiText.detail(k)),
          if (bonded || studied)
            Text(
              [if (studied) '★ Estudiada', if (bonded) 'Vinculada'].join(' · '),
              style: UiText.detail(k, color: UiColors.moss),
            ),
        ],
      ),
    );
  }

  /// «12 puntos de investigación · 2 estudiadas · próximo: 20 → …».
  static String _researchLine(Codex c) {
    final next = CodexResearch.next(c.claimed);
    return '${c.points} puntos de investigación · ${c.studiedCount} estudiadas'
        '${next == null ? ' · todos los hitos cobrados' : ' · a los ${next.points}: ${CodexResearch.rewardLabel(next.reward)}'}';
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


  static String _temper(Temperament t) => switch (t) {
    Temperament.shy => 'Tímida',
    Temperament.curious => 'Curiosa',
    Temperament.territorial => 'Territorial',
    Temperament.sleepy => 'Dormilona',
  };
}
