#nullable disable
using Worldloom.Features.Graphics.Domain;

namespace Worldloom.Features.Graphics.Presentation;

/// <summary>
/// La medición de «Buscar lo mejor para esta PC» (`opciones_graficas.md` §4):
/// gira la cámara donde está el jugador, mide cada paso y al final pregunta.
/// </summary>
public sealed class GraphicsBench(WorldGame game) : ChangeNotifier
{
    /// <summary>Lo que se espera después de cada cambio, y una vuelta entera midiendo (s).</summary>
    const double FirstSettle = 2.5, Settle = 0.7, Turn = 2.4;

    public GraphicsSearch Search { get; private set; }
    /// <summary>Midiendo: sin tope de FPS ni sincronía y sin entrada del jugador.</summary>
    public bool Running { get; private set; }
    /// <summary>Midiendo o esperando la respuesta: se queda con las teclas.</summary>
    public bool Open => Search is not null;

    /// <summary>La meta pasa de los Hz de la pantalla: con sincronía no se llegaría nunca.</summary>
    public bool DropsSync => GraphicsOptions.VSync && Search.TargetFps > GraphicsOptions.ScreenHz + 1;

    readonly List<double> _frames = [];
    GraphicsOptions _before;
    QualityMode _mode;
    double _time, _wait;

    public void Start(double targetFps)
    {
        if (Open) return;
        (_before, _mode) = (GraphicsOptions.Current, game.QualityMode.Value);
        Search = new(targetFps, _before.Distance);
        Running = GraphicsOptions.Unlocked = true;
        Next(FirstSettle);
    }

    void Next(double wait)
    {
        game.SetGraphics(Search.Now);
        (_time, _wait) = (0, wait);
        _frames.Clear();
        NotifyListeners();
    }

    /// <summary>Un cuadro que tardó [dt] segundos de verdad.</summary>
    public void Tick(double dt)
    {
        if (!Running) return;
        _time += dt;
        if (_time < _wait) return;
        _frames.Add(dt * 1000);
        game.Turn(System.Math.Min(dt, 0.1) * 2 * System.Math.PI / Turn);
        if (_time < _wait + Turn) return;
        _frames.Sort();
        Search.Report(System.Linq.Enumerable.Average(_frames), _frames[(int)((_frames.Count - 1) * 0.95)]);
        if (!Search.Done) { Next(Settle); return; }
        Running = GraphicsOptions.Unlocked = false;
        game.SetGraphics(Search.Now);
        NotifyListeners();
    }

    /// <summary>Enter o Esc.</summary>
    public void Key(LogicalKeyboardKey key)
    {
        if (key == LogicalKeyboardKey.Escape) Close(use: false);
        else if (!Running && key == LogicalKeyboardKey.Enter) Close(use: true);
    }

    void Close(bool use)
    {
        if (use)
        {
            CameraSettingsStore.SaveGraphics(Search.Now);
            if (DropsSync)
            {
                GraphicsOptions.VSync = false;
                CameraSettingsStore.SaveFlag("sin_sincronia", true);
            }
        }
        else if (_mode == QualityMode.Custom) game.SetGraphics(_before);
        else game.SetQualityMode(_mode, _before.Distance);
        Search = null;
        Running = GraphicsOptions.Unlocked = false;
        NotifyListeners();
    }
}

/// <summary>El cartel de la medición: por dónde va y, al final, qué eligió.</summary>
public sealed class GraphicsBenchView(GraphicsBench bench) : StatelessWidget
{
    public override Widget Build(BuildContext context) => new ListenableBuilder(listenable: bench, builder: (_, _) =>
    {
        if (bench.Search is not { } s) return new SizedBox();
        var k = UiScale.Of(context);
        var rows = new DartList<Widget>();
        void Line(string text, bool detail = false) =>
            rows.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * k), child: new Text(text, style: detail ? UiText.Detail(k) : UiText.Body(k))));
        if (bench.Running)
        {
            rows.Add(new UiSectionTitle($"Buscando {s.TargetFps:0} FPS"));
            Line(s.Best.Mean > 0 ? $"Ahora va a {1000 / s.Best.Mean:0} FPS" : "Midiendo en calidad Alta");
            rows.Add(new LinearProgressIndicator(value: s.Progress, minHeight: 6 * k));
            rows.Add(new SizedBox(height: UiSpace.Sm * k));
            rows.Add(new UiKeyLegend(DartList<(string, string)>.Of(new[] { ("Esc", "cancelar") })));
        }
        else
        {
            rows.Add(new UiSectionTitle(s.Met ? "Listo" : $"Esta PC no llega a {s.TargetFps:0} FPS aquí"));
            Line($"{1000 / s.Best.Mean:0} FPS de promedio; en lo más pesado, {1000 / s.Best.Bad:0}.");
            Line(s.Lowered.Count == 0 ? (s.Met ? "Calidad Alta, sin bajar nada." : "Bajar los gráficos no ayuda: el límite es el procesador.") : $"Bajó: {string.Join(", ", s.Lowered)}.", detail: true);
            if (bench.DropsSync) Line($"Apaga la sincronía vertical: tu pantalla es de {GraphicsOptions.ScreenHz:0} Hz.", detail: true);
            rows.Add(new SizedBox(height: UiSpace.Sm * k));
            rows.Add(new UiKeyLegend(DartList<(string, string)>.Of(new[] { ("Enter", "usar esto"), ("Esc", "dejar como estaba") })));
        }
        return new Align(alignment: Alignment.TopCenter, child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: 60 * k), child: new SizedBox(width: 420 * k, child: new UiCard(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: rows)))));
    });
}
