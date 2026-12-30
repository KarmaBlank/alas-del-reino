// Traducido de features/creatures/presentation/codex_view.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>Aviso de criaturas (abajo al centro): Códice, doma y compañeras.</summary>
public partial class CreatureHudView : StatelessWidget
{
    public readonly ValueNotifier<(string Detail, string Line)?> Hud;

    public CreatureHudView(ValueNotifier<(string Detail, string Line)?> hud, Key key = null) : base(key: key)
    {
        this.Hud = hud;
    }

    public override Widget Build(BuildContext context)
    {
        return new ValueListenableBuilder<(string Detail, string Line)?>(valueListenable: Hud, builder: (BuildContext context2, (string Detail, string Line)? h, Widget _1) =>
        {
            double k = UiScale.Of(context2);
            // Papel del cuaderno (`ui.md`); entra y sale con fundido.
            return new AnimatedSwitcher(duration: UiMotion.Change, child: (h is null) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(new UiCard(key: new ValueKey<string>(h.Value.Line), padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Lg * k, vertical: UiSpace.Sm * k), child: new Column(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l1_ =>
            {
                l1_.Add(new Text(h.Value.Line, style: UiText.Body(k)));
                if (h.Value.Detail is not null)
                {
                    l1_.Add(new Text(h.Value.Detail, style: UiText.Detail(k)));
                }
            })))));
        });
    }
}

/// <summary>
/// El libro de la J (`criaturas.md` §8.2, `menu_criaturas.md`): dos
/// páginas, «Tus criaturas» y el Códice, con las entradas por familia.
/// Solo se arma al abrirlo (no cuesta nada cerrado, §21.5 del paraguas).
/// El dibujo de cada criatura llega en una versión siguiente.
/// </summary>
public partial class CodexView : StatelessWidget
{
    public readonly CreatureController Controller;
    /// <summary>
    /// La página «Diario» del planeta (`codice_v2.md` §4); se pide solo
    /// con esa página abierta.
    /// </summary>
    public readonly System.Func<(long ExploredCells, DartList<string> LegendHomes, long LegendsDefeated, long LegendsSeen, long LegendsTotal, string Name, DartSet<long> Possible, long Seed, long ShrinesAwake, double SurveyProgress, long TotalCells, long VillagesTotal, long VillagesVisited)> Diary;
    /// <summary>El complemento que lleva el jugador (`combate.md` §6.2).</summary>
    public readonly System.Func<string> Trinket;

    public CodexView(CreatureController controller, Key key = null, System.Func<string> trinket = null, System.Func<(long ExploredCells, DartList<string> LegendHomes, long LegendsDefeated, long LegendsSeen, long LegendsTotal, string Name, DartSet<long> Possible, long Seed, long ShrinesAwake, double SurveyProgress, long TotalCells, long VillagesTotal, long VillagesVisited)> diary = null) : base(key: key)
    {
        this.Controller = controller;
        this.Trinket = trinket;
        this.Diary = diary;
    }

    public override Widget Build(BuildContext context)
    {
        return new ListenableBuilder(listenable: Listenable.Merge(DartList<Listenable>.Of(new Listenable[]
        {
            Controller.CodexOpen,
            Controller.CodexPage,
            Controller.MenuIndex,
            Controller.MenuRow,
            Controller.MenuTick,
            Controller.Research,
        })), builder: (BuildContext context2, Widget _1) => new AnimatedSwitcher(duration: UiMotion.Quick, child: ((bool)(object)Controller.CodexOpen.Value) ? (Widget)(new UiEnter(child: _book(context2))) : (Widget)(new SizedBox(default(SizedBox.CtorShrink)))));
    }

    public Widget _book(BuildContext context)
    {
        double k = UiScale.Of(context);
        long page = D.L(Controller.CodexPage.Value);
        return new UiPanel(open: true, title: "Códice", closeHint: "J cerrar", maxWidth: 1180.0, maxHeight: 820.0, child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
        {
            new Row(children: D.Build(new DartList<Widget>(), l2_ =>
            {
                l2_.Add(new UiKey("Q"));
                l2_.Add(new SizedBox(width: UiSpace.Sm * k));
                l2_.Add(new UiChip(label: "Tus criaturas", selected: page == 0));
                l2_.Add(new SizedBox(width: UiSpace.Sm * k));
                l2_.Add(new UiChip(label: "Códice", selected: page == 1));
                l2_.Add(new SizedBox(width: UiSpace.Sm * k));
                if (Diary is not null)
                {
                    l2_.AddAll(DartList<Widget>.Of(new Widget[]
                    {
                        new UiChip(label: "Diario", selected: page == 2),
                        new SizedBox(width: UiSpace.Sm * k),
                    }));
                }
                l2_.Add(new UiKey("E"));
            })),
            new SizedBox(height: UiSpace.Md * k),
            new Flexible(child: new AnimatedSwitcher(duration: UiMotion.Change, child: (page == 0) ? (StatelessWidget)(new CreatureMenuPage(key: new ValueKey<string>("criaturas"), sheets: Controller.Sheets(), selected: D.L(Controller.MenuIndex.Value), @out: Controller.Party.OutIndex, row: D.L(Controller.MenuRow.Value), stable: Controller.Party.Stable.Length, trinket: (Trinket is { } t3_ ? t3_() : default(string)))) : (StatelessWidget)(((page == 2) && (Diary is not null)) ? (StatelessWidget)(new PlanetDiaryPage(key: new ValueKey<string>("diario"), data: Diary(), codex: Controller.Codex)) : (StatelessWidget)(new KeyedSubtree(key: new ValueKey<string>("codice"), child: _codexPage(k)))))),
            new SizedBox(height: UiSpace.Sm * k),
            new UiKeyLegend(D.Build(new DartList<(string, string)>(), l4_ =>
            {
                l4_.Add(("Q E", "página"));
                if (page == 0)
                {
                    l4_.AddAll(DartList<(string, string)>.Of(new (string, string)[]
                    {
                        ("← →", "criatura"),
                        ("↑ ↓", "mejora"),
                        ("Enter", "subir"),
                    }));
                }
                l4_.Add(("J", "cerrar"));
                l4_.Add(("V", "llamar o despedir"));
                l4_.Add(("X", "silbar: viene"));
            })),
        })));
    }

    public Widget _codexPage(double k)
    {
        var codex = Controller.Codex;
        return new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
        {
            new Text(($"{codex.BondedSpecies} vinculadas · " + $"{codex.CountAtLeast(CodexLevel.Seen)} vistas de {Codex.Total}"), style: UiText.Detail(k)),
            new Text(_researchLine(codex), style: UiText.Detail(k, color: UiColors.Moss)),
            new SizedBox(height: UiSpace.Md * k),
            new Flexible(child: new ListView(shrinkWrap: true, children: D.Build(new DartList<Widget>(), l5_ =>
            {
                foreach (var sec in PlanetCodex.Active.Sections())
                {
                    l5_.AddAll(DartList<Widget>.Of(new Widget[]
                    {
                        _sectionTitle(sec, codex, k),
                        new Wrap(spacing: UiSpace.Sm * k, runSpacing: UiSpace.Sm * k, children: D.Build(new DartList<Widget>(), l6_ =>
                        {
                            foreach (var s in sec.Species)
                            {
                                l6_.Add(_cell(s, codex, k));
                            }
                        })),
                        new SizedBox(height: UiSpace.Lg * k),
                    }));
                }
            }))),
        }));
    }

    /// <summary>Título de la sección con su progreso («3 / 12 vistas»).</summary>
    public Widget _sectionTitle(CodexSection sec, Codex codex, double k)
    {
        var all = sec.Species;
        long seen = all.Where((SpeciesDef s) => codex.LevelOf(s.Number).Index >= CodexLevel.Seen.Index).Length;
        return new Row(crossAxisAlignment: CrossAxisAlignment.Baseline, textBaseline: TextBaseline.Alphabetic, children: DartList<Widget>.Of(new Widget[]
        {
            new Expanded(child: new UiSectionTitle(sec.Title)),
            new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), left: UiSpace.Sm * k), child: new Text($"{seen} / {all.Length}", style: UiText.Detail(k))),
        }));
    }

    /// <summary>
    /// Una ficha: «???» si no la viste; el nombre si la viste; los datos si
    /// la conoces; borde de oro y su color si está vinculada. El nivel
    /// también va en texto o forma, nunca solo en el color (R5).
    /// </summary>
    public Widget _cell(SpeciesDef s, Codex codex, double k)
    {
        var level = codex.LevelOf(s.Number);
        var e = codex.Entry(s.Number);
        bool unknown = level == CodexLevel.Unknown;
        bool bonded = level == CodexLevel.Bonded;
        var details = D.Build(new DartList<string>(), l7_ =>
        {
            if (!unknown)
            {
                l7_.Add(Codex.RideLabel(s));
            }
            if (!unknown)
            {
                if (Codex.NeedsLabel(s) is { } t8_) l7_.Add(t8_);
            }
            if (level.Index >= CodexLevel.Known.Index)
            {
                l7_.AddAll(DartList<string>.Of(new string[]
                {
                    s.Elements.Map(_element).Join(" / "),
                    $"Le encanta: {TameDiet.FavoriteLabel(s)}",
                    _temper(s.Temperament),
                }));
            }
            if (level == CodexLevel.Seen)
            {
                l7_.Add(TameDiet.Hint(s));
            }
            foreach (var h in Codex.Hints(s))
            {
                // Con la ficha abierta «✓ Se monta…» ya salió arriba: queda dónde vive.
                bool again = !unknown && h.StartsWith("Se monta:");
                int at = h.IndexOf("vive en ");
                if (!again) l7_.Add(h);
                else if (at >= 0) l7_.Add($"V{h[(at + 1)..]}");
            }
            if (e.RareSeen)
            {
                l7_.Add("✦ viste la rara");
            }
            if (!unknown)
            {
                foreach (var t in CodexResearch.TasksOf(s))
                {
                    l7_.Add($"{(e.Done(t) ? "✓" : "○")} {CodexResearch.Label(s, t)}");
                }
            }
        });
        bool studied = codex.Studied(s.Number);
        return new Container(width: 210L * k, constraints: new BoxConstraints(minHeight: 64L * k), padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Sm * k), decoration: new BoxDecoration(color: unknown ? UiColors.PaperDeep : UiColors.Paper, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), border: Border.All(color: bonded ? UiColors.Gold : UiColors.InkFaint, width: (bonded ? 2.4 : 1.2) * k)), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l9_ =>
        {
            l9_.Add(new Row(children: DartList<Widget>.Of(new Widget[]
            {
                new Container(width: 14L * k, height: 14L * k, decoration: new BoxDecoration(shape: BoxShape.Circle, color: unknown ? UiColors.InkFaint : new Color(0xff000000L | s.Palette.Base), border: Border.All(color: UiColors.Ink, width: 1L * k))),
                new SizedBox(width: UiSpace.Xs * k),
                new Text($"#{DartString.PadLeft(D.S(s.Number), 3L, "0")}", style: UiText.Detail(k)),
                new SizedBox(width: UiSpace.Xs * k),
                new Expanded(child: new Text(Codex.DisplayName(s, level), overflow: TextOverflow.Ellipsis, style: UiText.Body(k, color: unknown ? UiColors.Missing : UiColors.Ink).CopyWith(fontWeight: bonded ? FontWeight.W700 : FontWeight.W500))),
            })));
            foreach (var d in details)
            {
                l9_.Add(new Text(d, style: UiText.Detail(k)));
            }
            if (bonded || studied)
            {
                l9_.Add(new Text(D.Build(new DartList<string>(), l10_ =>
                {
                    if (studied)
                    {
                        l10_.Add("★ Estudiada");
                    }
                    if (bonded)
                    {
                        l10_.Add("Vinculada");
                    }
                }).Join(" · "), style: UiText.Detail(k, color: UiColors.Moss)));
            }
        })));
    }

    /// <summary>«12 puntos de investigación · 2 estudiadas · próximo: 20 → …».</summary>
    public static string _researchLine(Codex c)
    {
        (long Points, ResearchReward Reward)? next = CodexResearch.Next(c.Claimed);
        return ($"{c.Points} puntos de investigación · {c.StudiedCount} estudiadas" + $"{((next is null) ? " · todos los hitos cobrados" : $" · a los {next.Value.Points}: {CodexResearch.RewardLabel(next.Value.Reward)}")}");
    }

    public static string _element(CreatureElement e)
    {
        return ((string)(e switch
        {
            var c11_ when c11_ == CreatureElement.Fire => "Fuego",
            var c12_ when c12_ == CreatureElement.Wind => "Viento",
            var c13_ when c13_ == CreatureElement.Water => "Agua",
            var c14_ when c14_ == CreatureElement.Plant => "Planta",
            var c15_ when c15_ == CreatureElement.Earth => "Tierra",
            var c16_ when c16_ == CreatureElement.Stone => "Piedra",
            var c17_ when c17_ == CreatureElement.Light => "Luz",
        }));
    }

    public static string _temper(Temperament t)
    {
        return ((string)(t switch
        {
            var c18_ when c18_ == Temperament.Shy => "Tímida",
            var c19_ when c19_ == Temperament.Curious => "Curiosa",
            var c20_ when c20_ == Temperament.Territorial => "Territorial",
            var c21_ when c21_ == Temperament.Sleepy => "Dormilona",
        }));
    }
}
