import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../domain/codex.dart';
import '../domain/codex_research.dart';
import '../domain/planet_diary.dart';

/// La página «Diario» del libro de la J (`codice_v2.md` §4): el planeta
/// como algo propio. Se arma solo con el libro abierto en esta página.
class PlanetDiaryPage extends StatelessWidget {
  const PlanetDiaryPage({super.key, required this.data, required this.codex});
  final PlanetDiaryData data;
  final Codex codex;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    final d = data;
    final possible = d.possible;
    final seenHere = possible
        ?.where((n) => codex.levelOf(n).index >= CodexLevel.seen.index)
        .length;
    final pct = d.totalCells == 0 ? 0.0 : 100 * d.exploredCells / d.totalCells;
    final next = CodexResearch.next(codex.claimed);
    Widget row(String label, String value) => Padding(
      padding: EdgeInsets.only(bottom: UiSpace.xs * k),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.baseline,
        textBaseline: TextBaseline.alphabetic,
        children: [
          SizedBox(
            width: 260 * k,
            child: Text(label, style: UiText.detail(k)),
          ),
          Expanded(child: Text(value, style: UiText.body(k))),
        ],
      ),
    );
    return SingleChildScrollView(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        mainAxisSize: MainAxisSize.min,
        children: [
          Text(
            d.name,
            style: UiText.body(k)
                .copyWith(fontSize: 28 * k, fontWeight: FontWeight.w700),
          ),
          Text(
            'Semilla ${d.seed} · Este mundo es tuyo',
            style: UiText.detail(k),
          ),
          SizedBox(height: UiSpace.md * k),
          const UiSectionTitle('Criaturas de este planeta'),
          row(
            'Especies vistas aquí',
            possible == null
                ? 'calculando… ${(d.surveyProgress * 100).round()} %'
                : '$seenHere de ${possible.length} posibles',
          ),
          row('Vinculadas (todo el Códice)', '${codex.bondedSpecies}'),
          SizedBox(height: UiSpace.md * k),
          const UiSectionTitle('Investigación'),
          row('Puntos', '${codex.points} de ${CodexResearch.totalTasks}'),
          row('Especies estudiadas ★', '${codex.studiedCount}'),
          row(
            'Próximo hito',
            next == null
                ? 'todos cobrados'
                : '${next.points} puntos: '
                      '${CodexResearch.rewardLabel(next.reward)}',
          ),
          SizedBox(height: UiSpace.md * k),
          const UiSectionTitle('Viaje'),
          row(
            'Explorado del mapa',
            '${pct.toStringAsFixed(pct < 10 ? 2 : 1).replaceAll('.', ',')} %',
          ),
          row('Santuarios despiertos', '${d.shrinesAwake}'),
          row('Aldeas visitadas', '${d.villagesVisited} de ${d.villagesTotal}'),
          row(
            'Legendarios',
            '${d.legendsSeen} vistos · ${d.legendsDefeated} vencidos '
                'de ${d.legendsTotal}',
          ),
          if (d.legendHomes.isNotEmpty) ...[
            SizedBox(height: UiSpace.sm * k),
            for (final h in d.legendHomes)
              Text('✦ $h', style: UiText.detail(k, color: UiColors.ink)),
          ] else
            Text(
              'Sus moradas se revelan a los 130 puntos de investigación.',
              style: UiText.detail(k),
            ),
        ],
      ),
    );
  }
}
