// Traducido de features/race/presentation/race_hud.dart.
#nullable disable
namespace Worldloom.Features.Race.Presentation;


/// <summary>
/// Lo de la carrera que va en la columna de arriba al centro (zona B,
/// `ui.md` §6): tiempo, aro y lugar, flecha al próximo aro, poderes y
/// avisos. Tarjeta de papel; aparece y se va con fundido.
/// </summary>
public partial class RaceTopView : StatelessWidget
{
    public readonly ValueListenable<(double? Arrow, string Best, long Climb, string Countdown, string Distance, bool Fogged, string Notice, long Place, DartList<(string Name, string Time)> Podium, string Power, long Racers, long Ring, long Rings, bool Shield, bool SlapReady, string Time)?> Hud;

    public RaceTopView(ValueListenable<(double? Arrow, string Best, long Climb, string Countdown, string Distance, bool Fogged, string Notice, long Place, DartList<(string Name, string Time)> Podium, string Power, long Racers, long Ring, long Rings, bool Shield, bool SlapReady, string Time)?> hud, Key key = null) : base(key: key)
    {
        this.Hud = hud;
    }

    public override Widget Build(BuildContext context)
    {
        return new ValueListenableBuilder<(double? Arrow, string Best, long Climb, string Countdown, string Distance, bool Fogged, string Notice, long Place, DartList<(string Name, string Time)> Podium, string Power, long Racers, long Ring, long Rings, bool Shield, bool SlapReady, string Time)?>(valueListenable: Hud, builder: (BuildContext context2, (double? Arrow, string Best, long Climb, string Countdown, string Distance, bool Fogged, string Notice, long Place, DartList<(string Name, string Time)> Podium, string Power, long Racers, long Ring, long Rings, bool Shield, bool SlapReady, string Time)? h, Widget _1) => new AnimatedSwitcher(duration: UiMotion.Change, child: (h is null) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(_card(context2, h.Value))));
    }

    public Widget _card(BuildContext context, (double? Arrow, string Best, long Climb, string Countdown, string Distance, bool Fogged, string Notice, long Place, DartList<(string Name, string Time)> Podium, string Power, long Racers, long Ring, long Rings, bool Shield, bool SlapReady, string Time) h)
    {
        double k = UiScale.Of(context);
        return new UiCard(key: new ValueKey<string>("carrera"), padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Lg * k, vertical: UiSpace.Sm * k), child: new Column(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l1_ =>
        {
            l1_.Add(new Text(h.Time, style: UiText.Title(k).CopyWith(fontFeatures: DartList<FontFeature>.Unmodifiable(new FontFeature[]
            {
                new FontFeature(default(FontFeature.CtorTabularFigures)),
            }))));
            l1_.Add(new Text((h.Racers > 1) ? $"Aro {h.Ring}/{h.Rings} · {h.Place}.º de {h.Racers}" : $"Aro {h.Ring}/{h.Rings}", style: UiText.Body(k)));
            if (h.Arrow is not null)
            {
                l1_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Xs * k), child: new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
                {
                    new Transform(default(Transform.CtorRotate), angle: h.Arrow.Value, child: new Icon(Icons.Navigation, size: 30L * k, color: UiColors.GoldInk)),
                    new SizedBox(width: UiSpace.Xs * k),
                    new Text(($"{(h.Distance ?? "")}" + $"{((h.Climb > 0) ? " ▲ sube" : (h.Climb < 0) ? " ▼ baja" : "")}"), style: UiText.Detail(k)),
                }))));
            }
            if ((h.Power is not null) || h.Shield || h.SlapReady)
            {
                l1_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Xs * k), child: new Wrap(spacing: UiSpace.Md * k, runSpacing: UiSpace.Xs * k, children: D.Build(new DartList<Widget>(), l2_ =>
                {
                    if (h.Power is not null)
                    {
                        l2_.Add(new UiKeyHint(keyLabel: "Q", action: h.Power));
                    }
                    if (h.Shield)
                    {
                        l2_.Add(new Text("Escudo activo", style: UiText.Body(k, color: UiColors.Sky)));
                    }
                    if (h.SlapReady)
                    {
                        l2_.Add(new UiKeyHint(keyLabel: "F", action: "aletazo"));
                    }
                }))));
            }
            if (h.Notice is not null)
            {
                l1_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Xs * k), child: new Text(h.Notice, style: UiText.Subtitle(k, color: UiColors.GoldInk))));
            }
        })));
    }
}

/// <summary>
/// Lo de la carrera que va en el centro: la neblina, la cuenta regresiva
/// grande y, al terminar, el podio de la sala.
/// </summary>
public partial class RaceHudView : StatelessWidget
{
    public readonly ValueListenable<(double? Arrow, string Best, long Climb, string Countdown, string Distance, bool Fogged, string Notice, long Place, DartList<(string Name, string Time)> Podium, string Power, long Racers, long Ring, long Rings, bool Shield, bool SlapReady, string Time)?> Hud;

    public RaceHudView(ValueListenable<(double? Arrow, string Best, long Climb, string Countdown, string Distance, bool Fogged, string Notice, long Place, DartList<(string Name, string Time)> Podium, string Power, long Racers, long Ring, long Rings, bool Shield, bool SlapReady, string Time)?> hud, Key key = null) : base(key: key)
    {
        this.Hud = hud;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new ValueListenableBuilder<(double? Arrow, string Best, long Climb, string Countdown, string Distance, bool Fogged, string Notice, long Place, DartList<(string Name, string Time)> Podium, string Power, long Racers, long Ring, long Rings, bool Shield, bool SlapReady, string Time)?>(valueListenable: Hud, builder: (BuildContext context2, (double? Arrow, string Best, long Climb, string Countdown, string Distance, bool Fogged, string Notice, long Place, DartList<(string Name, string Time)> Podium, string Power, long Racers, long Ring, long Rings, bool Shield, bool SlapReady, string Time)? h, Widget _1) =>
        {
            var podium = (h is { } t3_ ? t3_.Podium : default(DartList<(string Name, string Time)>));
            return new Stack(children: DartList<Widget>.Of(new Widget[]
            {
                new Positioned(default(Positioned.CtorFill), child: new AnimatedOpacity(opacity: ((h is not null) && h.Value.Fogged) ? 0.55 : 0.0, duration: UiMotion.Enter, child: new ColoredBox(color: new Color(0xFFE8EDF4L)))),
                new Align(alignment: new Alignment(0.0, -0.35), child: new AnimatedSwitcher(duration: UiMotion.Quick, child: ((h is { } t4_ ? t4_.Countdown : default(string)) is null) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(new Text(h.Value.Countdown, key: new ValueKey<string>(h.Value.Countdown), style: new TextStyle(fontSize: 96L * k, fontWeight: FontWeight.W800, color: UiColors.OnWorld, shadows: UiShadows.Text))))),
                new Align(alignment: new Alignment(0.0, -0.1), child: new AnimatedSwitcher(duration: UiMotion.Change, child: (podium is null) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(new UiEnter(child: _podium(k, h.Value, podium))))),
            }));
        });
    }

    public Widget _podium(double k, (double? Arrow, string Best, long Climb, string Countdown, string Distance, bool Fogged, string Notice, long Place, DartList<(string Name, string Time)> Podium, string Power, long Racers, long Ring, long Rings, bool Shield, bool SlapReady, string Time) h, DartList<(string Name, string Time)> podium)
    {
        return new UiCard(radius: UiRadius.Lg, padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Xl * k), child: new Column(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l5_ =>
        {
            l5_.Add(new Text("Llegada", style: UiText.Title(k)));
            l5_.Add(new SizedBox(height: UiSpace.Sm * k));
            for (long i = 0; i < podium.Length; i++)
            {
                l5_.Add(new Text($"{i + 1}.  {podium[i].Name}  ·  {podium[i].Time}", style: UiText.Body(k, color: (i == 0) ? UiColors.GoldInk : UiColors.Ink).CopyWith(fontWeight: (i == 0) ? FontWeight.W700 : FontWeight.W500)));
            }
            if (h.Best is not null)
            {
                l5_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Xs * k), child: new Text($"Tu récord aquí: {D.S(h.Best)}", style: UiText.Detail(k))));
            }
            l5_.Add(new SizedBox(height: UiSpace.Md * k));
            l5_.Add(new UiKeyLegend(DartList<(string, string)>.Unmodifiable(new (string, string)[]
            {
                ("C", "revancha"),
                ("N", "otra vez desde el santuario"),
            })));
        })));
    }
}
