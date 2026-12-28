import 'package:material_ui/material_ui.dart';

import '../../../core/ui/ui_components.dart';
import '../../../core/ui/ui_tokens.dart';
import '../../combat/domain/combat_items.dart';
import '../../combat/domain/elements.dart';
import '../domain/companion_sheet.dart';

/// La página «Tus criaturas» del libro de la J (`menu_criaturas.md`):
/// fichas del grupo arriba y, de la elegida, su progreso, vínculo,
/// mejoras, equipo y habilidades a pie y montada. Lee `CompanionSheet`
/// (`criaturas.md` §17.9).
class CreatureMenuPage extends StatelessWidget {
  const CreatureMenuPage({
    super.key,
    required this.sheets,
    required this.selected,
    this.out,
    this.row = 0,
    this.stable = 0,
    this.trinket,
  });

  final List<CompanionSheet> sheets;
  final int selected;

  /// Índice de la que está afuera (null: ninguna).
  final int? out;

  /// La mejora elegida con ↑ / ↓.
  final int row;

  /// Cuántas hay en el establo (no se ven hasta la fase 9).
  final int stable;

  /// El complemento del jugador (`combate.md` §6.2).
  final String? trinket;

  @override
  Widget build(BuildContext context) {
    final k = UiScale.of(context);
    if (sheets.isEmpty) {
      return Padding(
        padding: EdgeInsets.symmetric(vertical: UiSpace.xl * k),
        child: Text(
          'Todavía no tienes criaturas. Dale su comida favorita a una '
          'salvaje hasta 3 corazones: si se monta, súbete y aguanta; si no, mantén H. O vence a una hostil y '
          'mantén H para absorberla.',
          style: UiText.body(k, color: UiColors.inkMuted),
        ),
      );
    }
    final i = selected.clamp(0, sheets.length - 1);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      mainAxisSize: MainAxisSize.min,
      children: [
        Wrap(
          spacing: UiSpace.sm * k,
          runSpacing: UiSpace.sm * k,
          crossAxisAlignment: WrapCrossAlignment.center,
          children: [
            for (var j = 0; j < sheets.length; j++)
              _Tab(sheet: sheets[j], selected: j == i, out: j == out, k: k),
            if (stable > 0)
              Text('En el establo: $stable', style: UiText.detail(k)),
          ],
        ),
        SizedBox(height: UiSpace.md * k),
        Flexible(
          child: SingleChildScrollView(
            child: AnimatedSwitcher(
              duration: UiMotion.change,
              child: _Sheet(
                key: ValueKey(i),
                sheet: sheets[i],
                out: i == out,
                row: row,
                trinket: trinket,
                k: k,
              ),
            ),
          ),
        ),
      ],
    );
  }
}

/// Ficha chica del grupo: color, nombre, nivel y «Afuera» en texto (R5).
class _Tab extends StatelessWidget {
  const _Tab({
    required this.sheet,
    required this.selected,
    required this.out,
    required this.k,
  });
  final CompanionSheet sheet;
  final bool selected, out;
  final double k;

  @override
  Widget build(BuildContext context) => AnimatedContainer(
    duration: UiMotion.quick,
    padding: EdgeInsets.symmetric(
      horizontal: UiSpace.md * k,
      vertical: UiSpace.sm * k,
    ),
    decoration: BoxDecoration(
      color: selected ? UiColors.paperSolid : UiColors.paper,
      borderRadius: BorderRadius.circular(UiRadius.md * k),
      border: Border.all(
        color: selected ? UiColors.gold : UiColors.inkFaint,
        width: (selected ? 2.4 : 1.2) * k,
      ),
    ),
    child: Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        _Dot(color: sheet.species.palette.base, k: k),
        SizedBox(width: UiSpace.sm * k),
        Text(
          sheet.name,
          style: UiText.body(
            k,
          ).copyWith(fontWeight: selected ? FontWeight.w700 : FontWeight.w500),
        ),
        SizedBox(width: UiSpace.sm * k),
        Text('Nv ${sheet.level}', style: UiText.detail(k)),
        if (sheet.points > 0) ...[
          SizedBox(width: UiSpace.sm * k),
          Text(
            '${sheet.points} pt',
            style: UiText.detail(k, color: UiColors.goldInk),
          ),
        ],
        if (out) ...[
          SizedBox(width: UiSpace.sm * k),
          Text('Afuera', style: UiText.detail(k, color: UiColors.moss)),
        ],
      ],
    ),
  );
}

class _Dot extends StatelessWidget {
  const _Dot({required this.color, required this.k});
  final int color;
  final double k;

  @override
  Widget build(BuildContext context) => Container(
    width: 16 * k,
    height: 16 * k,
    decoration: BoxDecoration(
      shape: BoxShape.circle,
      color: Color(0xff000000 | color),
      border: Border.all(color: UiColors.ink, width: 1 * k),
    ),
  );
}

/// La ficha de la elegida: dos columnas (progreso y mejoras a la
/// izquierda; habilidades a la derecha).
class _Sheet extends StatelessWidget {
  const _Sheet({
    super.key,
    required this.sheet,
    required this.out,
    required this.row,
    required this.trinket,
    required this.k,
  });
  final CompanionSheet sheet;
  final bool out;
  final int row;
  final String? trinket;
  final double k;

  @override
  Widget build(BuildContext context) {
    final s = sheet;
    final left = Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      mainAxisSize: MainAxisSize.min,
      children: [
        Text(
          '${s.name} · ${s.speciesName} '
          '#${s.number.toString().padLeft(3, '0')}',
          style: UiText.subtitle(k),
        ),
        Text(
          [
            s.elementLabels.join(' / '),
            _cap(s.stage),
            if (out) 'Afuera',
            if (s.stars.isNotEmpty) 'Potencial ${_stars(s.stars)}',
          ].join(' · '),
          style: UiText.detail(k),
        ),
        // Qué hace (`loop_criaturas.md` §5.1).
        Text(s.role, style: UiText.detail(k, color: UiColors.moss)),
        SizedBox(height: UiSpace.md * k),
        const UiSectionTitle('Progreso'),
        _bar(
          'Nivel ${s.level}',
          s.levelProgress,
          s.xpToNext == 0 ? 'máximo' : '${s.xp} / ${s.xpToNext}',
          UiColors.gold,
        ),
        _bar(
          'Vínculo',
          s.bond / 100,
          '${_hearts(s.hearts)}  ${s.hearts} / ${CompanionSheet.maxHearts}',
          UiColors.ember,
        ),
        Text(
          'Gana experiencia peleando afuera contigo; el vínculo sube al '
          'darle de comer, ganar juntos y llevarla contigo.',
          style: UiText.detail(k),
        ),
        for (final t in s.nextTechniques)
          _line('Nivel ${t.level}: aprende ${t.name}'),
        SizedBox(height: UiSpace.md * k),
        Row(
          crossAxisAlignment: CrossAxisAlignment.baseline,
          textBaseline: TextBaseline.alphabetic,
          children: [
            const Expanded(child: UiSectionTitle('Mejoras')),
            Text(
              s.points == 1 ? '1 punto' : '${s.points} puntos',
              style: UiText.detail(
                k,
                color: s.points > 0 ? UiColors.goldInk : UiColors.inkMuted,
              ),
            ),
          ],
        ),
        for (var j = 0; j < s.upgrades.length; j++)
          _upgrade(s.upgrades[j], j == row),
        Text(
          'Cada stat sube hasta tantos rangos como corazones tenga',
          style: UiText.detail(k),
        ),
        SizedBox(height: UiSpace.md * k),
        const UiSectionTitle('Equipo'),
        for (final slot in s.slots) _slot(slot),
        trinket == CombatItems.lazo
            ? _line('Tu Lazo de vínculo: su habilidad carga 30 % más rápido')
            : Text(
                'Tú puedes llevar un Lazo de vínculo (mesa): su habilidad '
                'carga 30 % más rápido',
                style: UiText.detail(k),
              ),
      ],
    );
    final right = Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      mainAxisSize: MainAxisSize.min,
      children: [
        const UiSectionTitle('Habilidades en la pelea'),
        for (final a in s.abilities) ...[
          _ability(a),
          SizedBox(height: UiSpace.sm * k),
        ],
        SizedBox(height: UiSpace.sm * k),
        const UiSectionTitle('Fuera de la pelea'),
        for (final f in s.fieldAbilities)
          _line(
            '${f.name}: ${f.what}${f.ready ? '' : ' (pronto)'}',
            muted: !f.ready,
          ),
      ],
    );
    return LayoutBuilder(
      builder: (context, c) {
        // Lado a lado si entra (720p incluido); si no, una debajo de otra.
        if (c.maxWidth >= 640 * k) {
          return Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Expanded(flex: 5, child: left),
              SizedBox(width: UiSpace.xl * k),
              Expanded(flex: 6, child: right),
            ],
          );
        }
        return Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            left,
            SizedBox(height: UiSpace.lg * k),
            right,
          ],
        );
      },
    );
  }

  static String _cap(String s) =>
      s.isEmpty ? s : s[0].toUpperCase() + s.substring(1);

  static String _stars(List<int> stars) {
    final avg = stars.reduce((a, b) => a + b) / stars.length;
    final n = avg.round().clamp(1, 5);
    return '${'★' * n}${'☆' * (5 - n)}';
  }

  static String _hearts(int n) =>
      '${'♥' * n}${'♡' * (CompanionSheet.maxHearts - n)}';

  Widget _line(String t, {bool muted = false}) => Padding(
    padding: EdgeInsets.only(bottom: UiSpace.xs * k),
    child: Text('· $t', style: muted ? UiText.detail(k) : UiText.body(k)),
  );

  /// Barra con su nombre y su número en texto (R5).
  Widget _bar(String label, double f, String value, Color color) => Padding(
    padding: EdgeInsets.only(bottom: UiSpace.xs * k),
    child: Row(
      children: [
        SizedBox(
          width: 110 * k,
          child: Text(label, style: UiText.body(k)),
        ),
        Expanded(
          child: Container(
            height: 12 * k,
            decoration: BoxDecoration(
              color: UiColors.paperDeep,
              border: Border.all(color: UiColors.inkFaint, width: 1 * k),
              borderRadius: BorderRadius.circular(UiRadius.sm * k),
            ),
            alignment: Alignment.centerLeft,
            child: FractionallySizedBox(
              widthFactor: f.clamp(0.0, 1.0),
              child: Container(
                decoration: BoxDecoration(
                  color: color,
                  borderRadius: BorderRadius.circular(UiRadius.sm * k),
                ),
              ),
            ),
          ),
        ),
        SizedBox(width: UiSpace.sm * k),
        Text(value, style: UiText.detail(k)),
      ],
    ),
  );

  /// Una mejora: rangos `●●○○○`, tope por corazones y si se puede subir.
  /// La elegida (↑ / ↓) lleva borde de oro y `[Enter] subir`.
  Widget _upgrade(UpgradeView u, bool chosen) {
    final ranks = List.generate(UpgradeView.maxRank, (r) {
      if (r < u.rank) return '●';
      if (r < u.cap) return '○';
      return '·';
    }).join();
    return AnimatedContainer(
      duration: UiMotion.quick,
      margin: EdgeInsets.only(bottom: UiSpace.xs * k),
      padding: EdgeInsets.symmetric(
        horizontal: UiSpace.sm * k,
        vertical: UiSpace.xs * k,
      ),
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(UiRadius.sm * k),
        border: Border.all(
          color: chosen ? UiColors.gold : const Color(0x00000000),
          width: 2 * k,
        ),
      ),
      child: Row(
        children: [
          SizedBox(
            width: 96 * k,
            child: Text(u.label, style: UiText.body(k)),
          ),
          Text(ranks, style: UiText.body(k, color: UiColors.goldInk)),
          SizedBox(width: UiSpace.sm * k),
          Expanded(
            child: Text(
              u.rank == 0
                  ? u.describe
                  : '+${(u.bonus * 100).round()} % · ${u.describe}',
              style: UiText.detail(k),
            ),
          ),
          if (chosen && u.canRaise)
            const UiKeyHint(keyLabel: 'Enter', action: 'subir'),
          if (chosen && !u.canRaise)
            Text(
              u.rank >= u.cap && u.rank < UpgradeView.maxRank
                  ? 'Más corazones'
                  : (u.rank >= UpgradeView.maxRank
                        ? 'Al máximo'
                        : 'Sin puntos'),
              style: UiText.detail(k),
            ),
        ],
      ),
    );
  }

  Widget _slot(SlotView v) {
    final worn = v.worn;
    final text = !v.usable
        ? '${v.label}: no se monta'
        : worn == null
        ? '${v.label}: vacía'
        : '${v.label}: ${worn.name} (${worn.effect})';
    return Padding(
      padding: EdgeInsets.only(bottom: UiSpace.xs * k),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('· $text', style: UiText.body(k)),
          if (v.usable && v.options.isNotEmpty)
            Padding(
              padding: EdgeInsets.only(left: UiSpace.lg * k),
              child: Text(
                'Se le puede poner: '
                '${v.options.where((g) => g.id != worn?.id).map((g) => '${g.name} (${g.effect})').join(' · ')}',
                style: UiText.detail(k),
              ),
            ),
        ],
      ),
    );
  }

  Widget _ability(AbilityInfo a) => UiCard(
    padding: EdgeInsets.all(UiSpace.sm * k),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      mainAxisSize: MainAxisSize.min,
      children: [
        Text.rich(
          TextSpan(
            children: [
              TextSpan(
                text: a.name,
                style: UiText.body(k).copyWith(fontWeight: FontWeight.w700),
              ),
              TextSpan(
                text: '  ${Elements.label(a.element)}',
                style: UiText.detail(k),
              ),
            ],
          ),
        ),
        Text(a.what, style: UiText.detail(k, color: UiColors.ink)),
        if (a.uses.isEmpty)
          _labeled('Cuándo', 'La sabe, pero no la lleva a mano')
        else
          for (final u in _ordered(a.uses)) _use(AbilityInfo.useLabel(u)),
        if (a.helps.isNotEmpty) _labeled('Te ayuda', a.helps),
        if (a.strongAgainst.isNotEmpty)
          _labeled(
            'Fuerte contra',
            a.strongAgainst.map(Elements.label).join(' y '),
          ),
      ],
    ),
  );

  /// A pie primero, luego montado.
  static List<AbilityUse> _ordered(Set<AbilityUse> uses) => [
    for (final u in const [
      AbilityUse.onFoot,
      AbilityUse.release,
      AbilityUse.mountedPrimary,
      AbilityUse.mountedSecondary,
      AbilityUse.mountedCharged,
    ])
      if (uses.contains(u)) u,
  ];

  /// «A pie: la usa sola» → «A pie» en azul y lo demás en tinta.
  Widget _use(String label) {
    final i = label.indexOf(': ');
    return i < 0
        ? Text(label, style: UiText.detail(k))
        : _labeled(label.substring(0, i), label.substring(i + 2));
  }

  Widget _labeled(String label, String text) => Text.rich(
    TextSpan(
      children: [
        TextSpan(
          text: '$label: ',
          style: UiText.detail(
            k,
            color: UiColors.sky,
          ).copyWith(fontWeight: FontWeight.w700),
        ),
        TextSpan(text: text, style: UiText.detail(k)),
      ],
    ),
  );
}
