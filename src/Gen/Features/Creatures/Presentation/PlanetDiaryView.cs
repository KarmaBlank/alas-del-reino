// Traducido de features/creatures/presentation/planet_diary_view.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// La página «Diario» del libro de la J (`codice_v2.md` §4): el planeta
/// como algo propio. Se arma solo con el libro abierto en esta página.
/// </summary>
public partial class PlanetDiaryPage : StatelessWidget
{
    public readonly (long ExploredCells, DartList<string> LegendHomes, long LegendsDefeated, long LegendsSeen, long LegendsTotal, string Name, DartSet<long> Possible, long Seed, long ShrinesAwake, double SurveyProgress, long TotalCells, long VillagesTotal, long VillagesVisited) Data;
    public readonly global::Worldloom.Features.Creatures.Domain.Codex Codex;

    public PlanetDiaryPage((long ExploredCells, DartList<string> LegendHomes, long LegendsDefeated, long LegendsSeen, long LegendsTotal, string Name, DartSet<long> Possible, long Seed, long ShrinesAwake, double SurveyProgress, long TotalCells, long VillagesTotal, long VillagesVisited) data, global::Worldloom.Features.Creatures.Domain.Codex codex, Key key = null) : base(key: key)
    {
        this.Data = data;
        this.Codex = codex;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        (long ExploredCells, DartList<string> LegendHomes, long LegendsDefeated, long LegendsSeen, long LegendsTotal, string Name, DartSet<long> Possible, long Seed, long ShrinesAwake, double SurveyProgress, long TotalCells, long VillagesTotal, long VillagesVisited) d = Data;
        var possible = d.Possible;
        long? seenHere = (possible is { } t1_ ? ((long?)t1_.Where((long n) => Codex.LevelOf(n).Index >= CodexLevel.Seen.Index).Length) : default(long?));
        double pct = (d.TotalCells == 0) ? 0.0 : (double)(100 * d.ExploredCells) / d.TotalCells;
        (long Points, ResearchReward Reward)? next = CodexResearch.Next(Codex.Claimed);
        Widget row(string label, string value)
        {
            return new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * k), child: new Row(crossAxisAlignment: CrossAxisAlignment.Baseline, textBaseline: TextBaseline.Alphabetic, children: DartList<Widget>.Of(new Widget[]
            {
                new SizedBox(width: 260L * k, child: new Text(label, style: UiText.Detail(k))),
                new Expanded(child: new Text(value, style: UiText.Body(k))),
            })));
        }
        return new SingleChildScrollView(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l2_ =>
        {
            l2_.Add(new Text(d.Name, style: UiText.Body(k).CopyWith(fontSize: 28L * k, fontWeight: FontWeight.W700)));
            l2_.Add(new Text($"Semilla {d.Seed} · Este mundo es tuyo", style: UiText.Detail(k)));
            l2_.Add(new SizedBox(height: UiSpace.Md * k));
            l2_.Add(new UiSectionTitle("Criaturas de este planeta"));
            l2_.Add(row("Especies vistas aquí", (possible is null) ? $"calculando… {D.Round((d.SurveyProgress * 100L))} %" : $"{D.S(seenHere)} de {possible.Length} posibles"));
            l2_.Add(row("Vinculadas (todo el Códice)", $"{Codex.BondedSpecies}"));
            l2_.Add(new SizedBox(height: UiSpace.Md * k));
            l2_.Add(new UiSectionTitle("Investigación"));
            l2_.Add(row("Puntos", $"{Codex.Points} de {CodexResearch.TotalTasks}"));
            l2_.Add(row("Especies estudiadas ★", $"{Codex.StudiedCount}"));
            l2_.Add(row("Próximo hito", (next is null) ? "todos cobrados" : ($"{next.Value.Points} puntos: " + $"{CodexResearch.RewardLabel(next.Value.Reward)}")));
            l2_.Add(new SizedBox(height: UiSpace.Md * k));
            l2_.Add(new UiSectionTitle("Viaje"));
            l2_.Add(row("Explorado del mapa", $"{(DartString.ReplaceAll(D.ToStringAsFixed(pct, (pct < 10L) ? 2L : 1L), ".", ","))} %"));
            l2_.Add(row("Santuarios despiertos", $"{d.ShrinesAwake}"));
            l2_.Add(row("Aldeas visitadas", $"{d.VillagesVisited} de {d.VillagesTotal}"));
            l2_.Add(row("Legendarios", ($"{d.LegendsSeen} vistos · {d.LegendsDefeated} vencidos " + $"de {d.LegendsTotal}")));
            if (d.LegendHomes.IsNotEmpty)
            {
                l2_.AddAll(D.Build(new DartList<Widget>(), l3_ =>
                {
                    l3_.Add(new SizedBox(height: UiSpace.Sm * k));
                    foreach (var h in d.LegendHomes)
                    {
                        l3_.Add(new Text($"✦ {h}", style: UiText.Detail(k, color: UiColors.Ink)));
                    }
                }));
            }
            else
            {
                l2_.Add(new Text("Sus moradas se revelan a los 130 puntos de investigación.", style: UiText.Detail(k)));
            }
        })));
    }
}
