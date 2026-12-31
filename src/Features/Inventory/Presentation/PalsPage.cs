#nullable disable
namespace Worldloom.Features.Inventory.Presentation;

/// <summary>
/// El apartado «Criaturas» de la mochila (`inventario.md` §2.4): todas las tuyas
/// y, de la elegida, su nivel, qué le da y qué viene en el siguiente.
/// </summary>
public class PalsPage(CreatureGearHooks pals, Key key = null) : StatefulWidget(key)
{
    public readonly CreatureGearHooks Pals = pals;
    public override State CreateState() => new PalsPageState();
}

public class PalsPageState : State<PalsPage>
{
    static readonly string[] Names = ["Vida", "Fuerza", "Defensa", "Rapidez"];
    static readonly string[] Means = ["lo que aguanta", "cuánto pega", "cuánto daño resta", "cada cuánto ataca"];
    Companion _pick;
    bool _chosen;

    public override Widget Build(BuildContext context) => new ListenableBuilder(listenable: ((PalsPage)(object)Widget).Pals.Changed, builder: (c, _) =>
    {
        double k = UiScale.Of(c);
        var pals = ((PalsPage)(object)Widget).Pals;
        var rows = pals.Rows();
        if (rows.IsEmpty) return new Text("Todavía no tienes criaturas. Acércate a una salvaje con su comida favorita en la mano.", style: UiText.Body(k));
        CreatureRow on = null;
        foreach (var r in rows) if (_chosen ? D.Identical(r.Pal, _pick) : r.Equipped) on = r;
        on ??= rows[0];
        var tiles = new DartList<Widget>();
        foreach (var r in rows) tiles.Add(Tile(r, D.Identical(r, on), pals, k));
        return new Row(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(
        [
            new SizedBox(width: 330 * k, child: new SingleChildScrollView(child: new Wrap(spacing: 6 * k, runSpacing: 6 * k, children: tiles))),
            new SizedBox(width: UiSpace.Xl * k),
            new Expanded(child: new SingleChildScrollView(child: Detail(on, pals, k))),
        ]));
    });

    Widget Tile(CreatureRow r, bool on, CreatureGearHooks pals, double k)
    {
        double w = 104 * k;
        var l = new DartList<Widget>
        {
            new PortraitView(r.Pal?.Genome, r.Pal is null ? pals.Bird() : null, r.Color, 74 * k),
            new Text(r.Name, style: UiText.Detail(k, color: UiColors.Ink), maxLines: 1, overflow: TextOverflow.Ellipsis),
            new Text(r.Pal is null ? "Tu ave" : $"Nivel {r.Pal.Level}", style: UiText.Detail(k, color: r.Equipped ? UiColors.GoldInk : UiColors.InkMuted)),
        };
        return new MouseRegion(cursor: SystemMouseCursors.Click, child: new GestureDetector(onTap: () => SetState(() => { _pick = r.Pal; _chosen = true; }), child: new Container(width: w, padding: new EdgeInsets(default(EdgeInsets.CtorAll), 5 * k),
            decoration: new BoxDecoration(color: on ? UiColors.Gold.WithValues(alpha: 0.25) : Notebook.Paper.WithValues(alpha: 0.85), borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), border: Border.All(color: on ? UiColors.Gold : UiColors.InkSoft, width: (on ? 2.2 : 1.2) * k)),
            child: new Column(mainAxisSize: MainAxisSize.Min, children: l))));
    }

    Widget Detail(CreatureRow r, CreatureGearHooks pals, double k)
    {
        var c = r.Pal;
        var head = new DartList<Widget> { new Text(r.Name, style: UiText.Title(k)) };
        if (c is not null)
        {
            var s = CompanionSheet.Of(c);
            head.Add(new Text($"{s.SpeciesName} · {s.ElementLabels.Join(" / ")}", style: UiText.Detail(k)));
            head.Add(new Text(s.HeartsLabel, style: UiText.Subtitle(k, color: UiColors.Ember)));
        }
        head.Add(new Text(r.Role, style: UiText.Detail(k)));
        head.Add(new SizedBox(height: UiSpace.Sm * k));
        head.Add(r.Equipped ? new Text("Va contigo · V la llama", style: UiText.Body(k, color: UiColors.Moss)) : new UiButton(label: "Que vaya contigo", onTap: () => pals.Equip(c)));
        var l = new DartList<Widget>
        {
            new Row(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of([new PortraitView(c?.Genome, c is null ? pals.Bird() : null, r.Color, 170 * k), new SizedBox(width: UiSpace.Lg * k), new Expanded(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: head))])),
        };
        if (c is not null) Growth(l, c, pals, k);
        return new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: l);
    }

    void Growth(DartList<Widget> l, Companion c, CreatureGearHooks pals, double k)
    {
        var s = CompanionSheet.Of(c);
        bool top = s.XpToNext == 0;
        l.Add(new SizedBox(height: UiSpace.Md * k));
        l.Add(new Row(children: DartList<Widget>.Of(
        [
            new Text($"Nivel {c.Level}", style: UiText.Title(k)),
            new SizedBox(width: UiSpace.Md * k),
            new Expanded(child: CombatHudLib._bar(s.LevelProgress, UiColors.Gold, k, height: 12)),
            new SizedBox(width: UiSpace.Md * k),
            new Text(top ? "Al máximo" : $"{s.Xp} / {s.XpToNext}", style: UiText.Detail(k)),
        ])));
        l.Add(new Text("Sube ganando peleas con ella afuera.", style: UiText.Detail(k)));
        l.Add(new SizedBox(height: UiSpace.Sm * k));
        var now = PalStats.Shown(c, c.Level);
        var next = PalStats.Shown(c, top ? c.Level : c.Level + 1);
        for (int i = 0; i < 4; i++)
        {
            var stat = CreatureStat.Values[i];
            var row = new DartList<Widget>
            {
                new SizedBox(width: 84 * k, child: new Text(Names[i], style: UiText.Body(k))),
                new SizedBox(width: 48 * k, child: new Text($"{now[i]}", style: UiText.Subtitle(k))),
                new SizedBox(width: 70 * k, child: new Text(next[i] > now[i] ? $"→ {next[i]}" : "", style: UiText.Body(k, color: UiColors.Moss))),
                new Expanded(child: new Text(Means[i], style: UiText.Detail(k))),
            };
            if (c.Upgrades.CanRaise(stat, c.Level, c.Bond)) row.Add(new UiButton(label: "+5 %", onTap: () => pals.Raise(c, stat)));
            l.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * k), child: new Row(children: row)));
        }
        if (c.UpgradePoints > 0) l.Add(new Text(c.UpgradePoints == 1 ? "1 punto para repartir (tope: sus corazones)" : $"{c.UpgradePoints} puntos para repartir (tope: sus corazones)", style: UiText.Detail(k, color: UiColors.GoldInk)));
        l.Add(new SizedBox(height: UiSpace.Md * k));
        l.Add(new UiSectionTitle("Ataques"));
        foreach (var a in s.Abilities) l.Add(new Text($"{a.Name}: {a.What}", style: UiText.Body(k)));
        foreach (var t in s.NextTechniques) l.Add(new Text($"Nivel {t.Level}: aprende {t.Name}", style: UiText.Body(k, color: UiColors.InkMuted)));
        if (pals.Coat(c) is { } coat)
        {
            l.Add(new SizedBox(height: UiSpace.Md * k));
            l.Add(new UiButton(label: c.Coat ? "Volver a su pelaje" : "Ponerle el pelaje raro", onTap: coat));
        }
    }
}
