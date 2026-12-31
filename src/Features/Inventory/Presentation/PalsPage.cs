#nullable disable
namespace Worldloom.Features.Inventory.Presentation;

/// <summary>
/// El apartado «Criaturas» de la mochila (`inventario.md` §2.4): todas las tuyas
/// y, de la elegida, cómo es su cuerpo y qué sabe hacer (`companeras_v2.md`).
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
            new Text(r.Pal is null ? "Tu ave" : char.ToUpper(r.Pal.Stage[0]) + r.Pal.Stage[1..] + (pals.Work(r.Pal).Living ? " · en la base" : ""), style: UiText.Detail(k, color: r.Equipped ? UiColors.GoldInk : UiColors.InkMuted)),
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
        if (c is not null) Work(l, c, pals, k);
        if (c is not null) Growth(l, c, pals, k);
        return new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: l);
    }

    /// <summary>Qué hace en tu base y cómo mandarla (`inventario.md` §2.4).</summary>
    static void Work(DartList<Widget> l, Companion c, CreatureGearHooks pals, double k)
    {
        var w = pals.Work(c);
        l.Add(new SizedBox(height: UiSpace.Md * k));
        l.Add(new UiSectionTitle("En tu base"));
        foreach (var s in w.Knows) l.Add(new Text(s, style: UiText.Body(k)));
        if (w.Knows.IsEmpty) l.Add(new Text("No tiene oficio, pero puede vivir ahí.", style: UiText.Body(k)));
        l.Add(new SizedBox(height: UiSpace.Sm * k));
        if (w.Base is null)
        {
            l.Add(new Text("Para que trabaje hace falta un establo: se construye con el martillo, en Estaciones.", style: UiText.Detail(k, color: UiColors.GoldInk)));
            return;
        }
        if (!w.Living)
        {
            l.Add(new UiButton(label: $"Que se quede a trabajar en {w.Base}", onTap: w.Send));
            return;
        }
        l.Add(new Text($"Vive en {w.Base}. Elige qué hace:", style: UiText.Detail(k)));
        l.Add(new SizedBox(height: UiSpace.Xs * k));
        var chips = new DartList<Widget>();
        foreach (var (id, label) in w.Tasks) chips.Add(new UiChip(label: label, selected: id == w.Task, onTap: () => w.Give(id)));
        l.Add(new Wrap(spacing: UiSpace.Xs * k, runSpacing: UiSpace.Xs * k, children: chips));
    }

    void Growth(DartList<Widget> l, Companion c, CreatureGearHooks pals, double k)
    {
        var s = CompanionSheet.Of(c);
        l.Add(new SizedBox(height: UiSpace.Md * k));
        l.Add(new UiSectionTitle("Su cuerpo"));
        double big = BodyGrade.SizeInSpecies(c.Genome);
        l.Add(new Text((big > 0.75 ? "De las más grandes de su especie: pega y aguanta más." : big < 0.25 ? "De las más chicas de su especie: aguanta menos." : "De tamaño normal para su especie.") + (c.IsYoung ? " Todavía está creciendo." : ""), style: UiText.Detail(k)));
        l.Add(new SizedBox(height: UiSpace.Sm * k));
        var now = PalStats.Shown(c);
        for (int i = 0; i < 4; i++)
        {
            var row = new DartList<Widget>
            {
                new SizedBox(width: 84 * k, child: new Text(Names[i], style: UiText.Body(k))),
                new SizedBox(width: 60 * k, child: new Text($"{now[i]}", style: UiText.Subtitle(k))),
                new Expanded(child: new Text(Means[i], style: UiText.Detail(k))),
            };
            l.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * k), child: new Row(children: row)));
        }
        l.Add(new SizedBox(height: UiSpace.Md * k));
        l.Add(new UiSectionTitle("Ataques"));
        foreach (var a in s.Abilities) l.Add(new Text($"{a.Name}: {a.What}", style: UiText.Body(k)));
        if (pals.Coat(c) is { } coat)
        {
            l.Add(new SizedBox(height: UiSpace.Md * k));
            l.Add(new UiButton(label: c.Coat ? "Volver a su pelaje" : "Ponerle el pelaje raro", onTap: coat));
        }
    }
}
