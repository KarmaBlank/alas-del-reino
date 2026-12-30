// Traducido de features/creatures/presentation/creature_menu_view.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// La página «Tus criaturas» del libro de la J (`menu_criaturas.md`):
/// fichas del grupo arriba y, de la elegida, su progreso, vínculo,
/// mejoras, equipo y habilidades a pie y montada. Lee `CompanionSheet`
/// (`criaturas.md` §17.9).
/// </summary>
public partial class CreatureMenuPage : StatelessWidget
{
    public readonly DartList<CompanionSheet> Sheets;
    public readonly long Selected;
    /// <summary>Índice de la que está afuera (null: ninguna).</summary>
    public readonly long? Out;
    /// <summary>La mejora elegida con ↑ / ↓.</summary>
    public readonly long Row;
    /// <summary>Cuántas hay en el establo (no se ven hasta la fase 9).</summary>
    public readonly long Stable;
    /// <summary>El complemento del jugador (`combate.md` §6.2).</summary>
    public readonly string Trinket;

    public CreatureMenuPage(DartList<CompanionSheet> sheets, long selected, Key key = null, long? @out = default, long row = 0, long stable = 0, string trinket = null) : base(key: key)
    {
        this.Sheets = sheets;
        this.Selected = selected;
        this.Out = @out;
        this.Row = row;
        this.Stable = stable;
        this.Trinket = trinket;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        if (Sheets.IsEmpty)
        {
            return new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), vertical: UiSpace.Xl * k), child: new Text(("Todavía no tienes criaturas. Dale su comida favorita a una " + "salvaje hasta 3 corazones: si se monta, súbete y aguanta; si no, mantén H. O vence a una hostil y, " + "cuando se rinda, acércate y mantén H para apoyarle la mano."), style: UiText.Body(k, color: UiColors.InkMuted)));
        }
        long i = D.Clamp(Selected, 0L, Sheets.Length - 1);
        return new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
        {
            new Wrap(spacing: UiSpace.Sm * k, runSpacing: UiSpace.Sm * k, crossAxisAlignment: WrapCrossAlignment.Center, children: D.Build(new DartList<Widget>(), l1_ =>
            {
                for (long j = 0; j < Sheets.Length; j++)
                {
                    l1_.Add(new Tab(sheet: Sheets[j], selected: j == i, @out: j == Out, k: k));
                }
                if (Stable > 0)
                {
                    l1_.Add(new Text($"En el establo: {Stable}", style: UiText.Detail(k)));
                }
            })),
            new SizedBox(height: UiSpace.Md * k),
            new Flexible(child: new SingleChildScrollView(child: new AnimatedSwitcher(duration: UiMotion.Change, child: new CreatureMenuViewSheet(key: new ValueKey<long>(i), sheet: Sheets[i], @out: i == Out, row: Row, trinket: Trinket, k: k)))),
        }));
    }
}

/// <summary>Ficha chica del grupo: color, nombre, nivel y «Afuera» en texto (R5).</summary>
public partial class Tab : StatelessWidget
{
    public readonly CompanionSheet Sheet;
    public readonly bool Selected;
    public readonly bool Out;
    public readonly double K;

    public Tab(CompanionSheet sheet, bool selected, bool @out, double k)
    {
        this.Sheet = sheet;
        this.Selected = selected;
        this.Out = @out;
        this.K = k;
    }

    public override Widget Build(BuildContext context)
    {
        return new AnimatedContainer(duration: UiMotion.Quick, padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Md * K, vertical: UiSpace.Sm * K), decoration: new BoxDecoration(color: Selected ? UiColors.PaperSolid : UiColors.Paper, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * K), border: Border.All(color: Selected ? UiColors.Gold : UiColors.InkFaint, width: (Selected ? 2.4 : 1.2) * K)), child: new Row(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l2_ =>
        {
            l2_.Add(new Dot(color: Sheet.Species.Palette.Base, k: K));
            l2_.Add(new SizedBox(width: UiSpace.Sm * K));
            l2_.Add(new Text(Sheet.Name, style: UiText.Body(K).CopyWith(fontWeight: Selected ? FontWeight.W700 : FontWeight.W500)));
            l2_.Add(new SizedBox(width: UiSpace.Sm * K));
            l2_.Add(new Text($"Nv {Sheet.Level}", style: UiText.Detail(K)));
            if (Sheet.Points > 0)
            {
                l2_.AddAll(DartList<Widget>.Of(new Widget[]
                {
                    new SizedBox(width: UiSpace.Sm * K),
                    new Text($"{Sheet.Points} pt", style: UiText.Detail(K, color: UiColors.GoldInk)),
                }));
            }
            if (Out)
            {
                l2_.AddAll(DartList<Widget>.Of(new Widget[]
                {
                    new SizedBox(width: UiSpace.Sm * K),
                    new Text("Afuera", style: UiText.Detail(K, color: UiColors.Moss)),
                }));
            }
        })));
    }
}

public partial class Dot : StatelessWidget
{
    public readonly long Color;
    public readonly double K;

    public Dot(long color, double k)
    {
        this.Color = color;
        this.K = k;
    }

    public override Widget Build(BuildContext context)
    {
        return new Container(width: 16L * K, height: 16L * K, decoration: new BoxDecoration(shape: BoxShape.Circle, color: new global::Worldloom.Interfaz.Color(0xff000000L | Color), border: Border.All(color: UiColors.Ink, width: 1L * K)));
    }
}

/// <summary>
/// La ficha de la elegida: dos columnas (progreso y mejoras a la
/// izquierda; habilidades a la derecha).
/// </summary>
public partial class CreatureMenuViewSheet : StatelessWidget
{
    public readonly CompanionSheet Sheet;
    public readonly bool Out;
    public readonly long Row;
    public readonly string Trinket;
    public readonly double K;

    public CreatureMenuViewSheet(CompanionSheet sheet, bool @out, long row, string trinket, double k, Key key = null) : base(key: key)
    {
        this.Sheet = sheet;
        this.Out = @out;
        this.Row = row;
        this.Trinket = trinket;
        this.K = k;
    }

    public override Widget Build(BuildContext context)
    {
        var s = Sheet;
        var left = new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l3_ =>
        {
            l3_.Add(new Text(($"{s.Name} · {s.SpeciesName} " + $"#{DartString.PadLeft(D.S(s.Number), 3L, "0")}"), style: UiText.Subtitle(K)));
            l3_.Add(new Text(D.Build(new DartList<string>(), l4_ =>
            {
                l4_.Add(s.ElementLabels.Join(" / "));
                l4_.Add(_cap(s.Stage));
                if (Out)
                {
                    l4_.Add("Afuera");
                }
                if (s.Stars.IsNotEmpty)
                {
                    l4_.Add($"Potencial {_stars(s.Stars)}");
                }
            }).Join(" · "), style: UiText.Detail(K)));
            l3_.Add(new Text(s.Role, style: UiText.Detail(K, color: UiColors.Moss)));
            l3_.Add(new SizedBox(height: UiSpace.Md * K));
            l3_.Add(new UiSectionTitle("Progreso"));
            l3_.Add(_bar($"Nivel {s.Level}", s.LevelProgress, (s.XpToNext == 0) ? "máximo" : $"{s.Xp} / {s.XpToNext}", UiColors.Gold));
            l3_.Add(_bar("Vínculo", s.Bond / 100L, $"{_hearts(s.Hearts)}  {s.Hearts} / {CompanionSheet.MaxHearts}", UiColors.Ember));
            l3_.Add(new Text(("Gana experiencia peleando afuera contigo; el vínculo sube al " + "darle de comer, ganar juntos y llevarla contigo."), style: UiText.Detail(K)));
            foreach ((long Level, string Name) t in s.NextTechniques)
            {
                l3_.Add(_line($"Nivel {t.Level}: aprende {t.Name}"));
            }
            l3_.Add(new SizedBox(height: UiSpace.Md * K));
            l3_.Add(new global::Worldloom.Interfaz.Row(crossAxisAlignment: CrossAxisAlignment.Baseline, textBaseline: TextBaseline.Alphabetic, children: DartList<Widget>.Of(new Widget[]
            {
                new Expanded(child: new UiSectionTitle("Mejoras")),
                new Text((s.Points == 1) ? "1 punto" : $"{s.Points} puntos", style: UiText.Detail(K, color: (s.Points > 0) ? UiColors.GoldInk : UiColors.InkMuted)),
            })));
            for (long j = 0; j < s.Upgrades.Length; j++)
            {
                l3_.Add(_upgrade(s.Upgrades[j], j == Row));
            }
            l3_.Add(new Text("Cada stat sube hasta tantos rangos como corazones tenga", style: UiText.Detail(K)));
            l3_.Add(new SizedBox(height: UiSpace.Md * K));
            l3_.Add(new UiSectionTitle("Equipo"));
            foreach (var slot in s.Slots)
            {
                l3_.Add(_slot(slot));
            }
            l3_.Add((Trinket == CombatItems.Lazo) ? (Widget)(_line("Tu Lazo de vínculo: su habilidad carga 30 % más rápido")) : (Widget)(new Text(("Tú puedes llevar un Lazo de vínculo (mesa): su habilidad " + "carga 30 % más rápido"), style: UiText.Detail(K))));
        }));
        var right = new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l5_ =>
        {
            l5_.Add(new UiSectionTitle("Habilidades en la pelea"));
            foreach (var a in s.Abilities)
            {
                l5_.AddAll(DartList<Widget>.Of(new Widget[] { _ability(a), new SizedBox(height: UiSpace.Sm * K) }));
            }
            l5_.Add(new SizedBox(height: UiSpace.Sm * K));
            l5_.Add(new UiSectionTitle("Fuera de la pelea"));
            foreach (var f in s.FieldAbilities)
            {
                // Lo que todavía no anda no se promete (`textos_viejos.md`).
                if (f.Ready) l5_.Add(_line($"{f.Name}: {f.What}"));
            }
        }));
        return new LayoutBuilder(builder: (BuildContext context2, BoxConstraints c) =>
        {
            // Lado a lado si entra (720p incluido); si no, una debajo de otra.
            if (c.MaxWidth >= 640L * K)
            {
                return new global::Worldloom.Interfaz.Row(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(new Widget[]
                {
                    new Expanded(flex: 5L, child: left),
                    new SizedBox(width: UiSpace.Xl * K),
                    new Expanded(flex: 6L, child: right),
                }));
            }
            return new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(new Widget[] { left, new SizedBox(height: UiSpace.Lg * K), right }));
        });
    }

    public static string _cap(string s)
    {
        return DartString.IsEmpty(s) ? s : DartString.ToUpperCase(DartString.At(s, 0L)) + DartString.Substring(s, 1L);
    }

    public static string _stars(DartList<long> stars)
    {
        double avg = (double)stars.Reduce((long a, long b) => a + b) / stars.Length;
        long n = D.Clamp(D.Round(avg), 1L, 5L);
        return $"{DartString.Repeat("★", n)}{DartString.Repeat("☆", (5 - n))}";
    }

    public static string _hearts(long n)
    {
        return $"{DartString.Repeat("♥", n)}{DartString.Repeat("♡", (CompanionSheet.MaxHearts - n))}";
    }

    public Widget _line(string t, bool muted = false)
    {
        return new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * K), child: new Text($"· {t}", style: muted ? UiText.Detail(K) : UiText.Body(K)));
    }

    /// <summary>Barra con su nombre y su número en texto (R5).</summary>
    public Widget _bar(string label, double f, string value, Color color)
    {
        return new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * K), child: new global::Worldloom.Interfaz.Row(children: DartList<Widget>.Of(new Widget[]
        {
            new SizedBox(width: 110L * K, child: new Text(label, style: UiText.Body(K))),
            new Expanded(child: new Container(height: 12L * K, decoration: new BoxDecoration(color: UiColors.PaperDeep, border: Border.All(color: UiColors.InkFaint, width: 1L * K), borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Sm * K)), alignment: Alignment.CenterLeft, child: new FractionallySizedBox(widthFactor: D.Clamp((double)f, 0.0, 1.0), child: new Container(decoration: new BoxDecoration(color: color, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Sm * K)))))),
            new SizedBox(width: UiSpace.Sm * K),
            new Text(value, style: UiText.Detail(K)),
        })));
    }

    /// <summary>
    /// Una mejora: rangos `●●○○○`, tope por corazones y si se puede subir.
    /// La elegida (↑ / ↓) lleva borde de oro y `[Enter] subir`.
    /// </summary>
    public Widget _upgrade(UpgradeView u, bool chosen)
    {
        var ranks = DartList<string>.Generate(UpgradeView.MaxRank, (long r) =>
        {
            if (r < u.Rank)
            {
                return "●";
            }
            if (r < u.Cap)
            {
                return "○";
            }
            return "·";
        }).Join();
        return new AnimatedContainer(duration: UiMotion.Quick, margin: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * K), padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Sm * K, vertical: UiSpace.Xs * K), decoration: new BoxDecoration(borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Sm * K), border: Border.All(color: chosen ? UiColors.Gold : new Color(0x00000000L), width: 2L * K)), child: new global::Worldloom.Interfaz.Row(children: D.Build(new DartList<Widget>(), l6_ =>
        {
            l6_.Add(new SizedBox(width: 96L * K, child: new Text(u.Label, style: UiText.Body(K))));
            l6_.Add(new Text(ranks, style: UiText.Body(K, color: UiColors.GoldInk)));
            l6_.Add(new SizedBox(width: UiSpace.Sm * K));
            l6_.Add(new Expanded(child: new Text((u.Rank == 0) ? u.Describe : $"+{D.Round((u.Bonus * 100L))} % · {u.Describe}", style: UiText.Detail(K))));
            if (chosen && u.CanRaise)
            {
                l6_.Add(new UiKeyHint(keyLabel: "Enter", action: "subir"));
            }
            if (chosen && (!u.CanRaise))
            {
                l6_.Add(new Text((u.Rank >= u.Cap && u.Rank < UpgradeView.MaxRank) ? "Más corazones" : ((u.Rank >= UpgradeView.MaxRank) ? "Al máximo" : "Sin puntos"), style: UiText.Detail(K)));
            }
        })));
    }

    public Widget _slot(SlotView v)
    {
        var worn = v.Worn;
        string text = (!v.Usable) ? $"{v.Label}: no se monta" : (worn is null) ? $"{v.Label}: vacía" : $"{v.Label}: {worn.Name} ({worn.Effect})";
        return new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * K), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<Widget>(), l7_ =>
        {
            l7_.Add(new Text($"· {text}", style: UiText.Body(K)));
            if (v.Usable && v.Options.IsNotEmpty)
            {
                l7_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), left: UiSpace.Lg * K), child: new Text(("Se le puede poner: " + $"{(v.Options.Where((GearPiece g) => g.Id != (worn is { } t9_ ? t9_.Id : default(string))).Map((System.Func<GearPiece, string>)((GearPiece g) => $"{g.Name} ({g.Effect})")).Join(" · "))}"), style: UiText.Detail(K))));
            }
        })));
    }

    public Widget _ability(AbilityInfo a)
    {
        return new UiCard(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Sm * K), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l10_ =>
        {
            l10_.Add(new Text(default(Text.CtorRich), new TextSpan(children: DartList<InlineSpan>.Of(new InlineSpan[]
            {
                new TextSpan(text: a.Name, style: UiText.Body(K).CopyWith(fontWeight: FontWeight.W700)),
                new TextSpan(text: $"  {Elements.Label(a.Element)}", style: UiText.Detail(K)),
            }))));
            l10_.Add(new Text(a.What, style: UiText.Detail(K, color: UiColors.Ink)));
            if (a.Uses.IsEmpty)
            {
                l10_.Add(_labeled("Cuándo", "La sabe, pero no la lleva a mano"));
            }
            else
            {
                foreach (var u in _ordered(a.Uses))
                {
                    l10_.Add(_use(AbilityInfo.UseLabel(u)));
                }
            }
            if (DartString.IsNotEmpty(a.Helps))
            {
                l10_.Add(_labeled("Te ayuda", a.Helps));
            }
            if (a.StrongAgainst.IsNotEmpty)
            {
                l10_.Add(_labeled("Fuerte contra", a.StrongAgainst.Map(Elements.Label).Join(" y ")));
            }
        })));
    }

    /// <summary>A pie primero, luego montado.</summary>
    public static DartList<AbilityUse> _ordered(DartSet<AbilityUse> uses)
    {
        return D.Build(new DartList<AbilityUse>(), l11_ =>
        {
            foreach (var u in DartList<AbilityUse>.Unmodifiable(new AbilityUse[]
            {
                AbilityUse.OnFoot,
                AbilityUse.Release,
                AbilityUse.MountedPrimary,
                AbilityUse.MountedSecondary,
                AbilityUse.MountedCharged,
            }))
            {
                if (uses.Contains(u))
                {
                    l11_.Add(u);
                }
            }
        });
    }

    /// <summary>«A pie: la usa sola» → «A pie» en azul y lo demás en tinta.</summary>
    public Widget _use(string label)
    {
        long i = DartString.IndexOf(label, ": ");
        return (i < 0) ? (Widget)(new Text(label, style: UiText.Detail(K))) : (Widget)(_labeled(DartString.Substring(label, 0L, i), DartString.Substring(label, i + 2)));
    }

    public Widget _labeled(string label, string text)
    {
        return new Text(default(Text.CtorRich), new TextSpan(children: DartList<InlineSpan>.Of(new InlineSpan[]
        {
            new TextSpan(text: $"{label}: ", style: UiText.Detail(K, color: UiColors.Sky).CopyWith(fontWeight: FontWeight.W700)),
            new TextSpan(text: text, style: UiText.Detail(K)),
        })));
    }
}
