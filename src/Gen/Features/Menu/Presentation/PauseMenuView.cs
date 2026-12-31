// Traducido de features/menu/presentation/pause_menu_view.dart.
#nullable disable
using Worldloom.Features.Graphics.Domain;
using Worldloom.Features.Graphics.Presentation;
namespace Worldloom.Features.Menu.Presentation;


/// <summary>Lo que Opciones › Gráficos lee y cambia del juego.</summary>
public partial class GraphicsHooks
{
    public readonly ValueListenable<QualityMode> Quality;
    public readonly ValueListenable<double> RenderScale;
    public readonly System.Action<QualityMode> SetQuality;
    public readonly System.Action<GraphicsOptions> SetOptions;
    /// <summary>Buscar lo mejor para esta PC a tantos FPS; null fuera de un mundo.</summary>
    public readonly System.Action<double> Search;

    public GraphicsHooks(ValueListenable<QualityMode> quality, ValueListenable<double> renderScale, System.Action<QualityMode> setQuality, System.Action<GraphicsOptions> setOptions = null, System.Action<double> search = null)
    {
        this.Quality = quality;
        this.RenderScale = renderScale;
        this.SetQuality = setQuality;
        this.SetOptions = setOptions;
        this.Search = search;
    }
}

/// <summary>
/// El menú de pausa (`ui.md` §13): velo, tarjeta y, adentro, la
/// principal u Opciones. Los clics no pasan al mundo.
/// </summary>
public partial class PauseMenuView : StatelessWidget
{
    /// <summary>La pantalla de personaje (§13.7); null: la entrada no hace nada.</summary>
    public readonly CharacterHooks Character;
    /// <summary>La pestaña «Tus criaturas» de Equipo (§13.7.1).</summary>
    public readonly CreatureGearHooks Creatures;
    public readonly PauseMenuController Menu;
    /// <summary>
    /// Un ajuste cambió (p. ej. el tamaño de la interfaz: la página se
    /// redibuja entera).
    /// </summary>
    public readonly System.Action OnChanged;
    /// <summary>Lo que hace la página con una entrada que sale del menú.</summary>
    public readonly System.Action<PauseEntry> OnChoose;
    public readonly GraphicsHooks Graphics;
    /// <summary>En una sala del coop el mundo no se detiene (§13.1).</summary>
    public readonly System.Func<bool> InRoom;
    public readonly System.Func<bool> GuideHidden;
    public readonly System.Action OnToggleGuide;
    public readonly System.Action OnShowControls;
    public readonly UpdateController Updates;

    public PauseMenuView(PauseMenuController menu, System.Action<PauseEntry> onChoose, GraphicsHooks graphics, System.Func<bool> inRoom, System.Func<bool> guideHidden, System.Action onToggleGuide, System.Action onShowControls, Key key = null, System.Action onChanged = null, UpdateController updates = null, CharacterHooks character = null, CreatureGearHooks creatures = null) : base(key: key)
    {
        this.Menu = menu;
        this.OnChoose = onChoose;
        this.Graphics = graphics;
        this.InRoom = inRoom;
        this.GuideHidden = guideHidden;
        this.OnToggleGuide = onToggleGuide;
        this.OnShowControls = onShowControls;
        this.OnChanged = onChanged;
        this.Updates = updates;
        this.Character = character;
        this.Creatures = creatures;
    }

    public override Widget Build(BuildContext context)
    {
        return new ListenableBuilder(listenable: Menu, builder: (BuildContext context2, Widget _1) =>
        {
            var s = Menu.State;
            bool options = s.Screen == PauseScreen.Options;
            bool sheet = s.Screen == PauseScreen.Character;
            bool sub = options || sheet;
            return new UiPaperTheme(child: new UiPanel(open: s.Open, title: options ? "Opciones" : sheet ? "Equipo" : InRoom() ? "Menú" : "En pausa", closeHint: s.Direct ? "Esc cerrar" : sub ? "Esc volver" : "Esc continuar", onClose: sub ? (System.Action)(Menu.Back) : (System.Action)(Menu.Close), maxWidth: sheet ? 860.0 : options ? 760.0 : 460.0, maxHeight: sub ? 720.0 : 760.0, child: new AnimatedSwitcher(duration: UiMotion.Quick, child: (sheet && (Character is not null)) ? (Widget)(new EquipmentView(Menu, Character, Creatures, key: new ValueKey<string>("equipo"))) : (Widget)(options ? (Widget)(new Options(key: new ValueKey<string>("opciones"), menu: Menu, graphics: Graphics, guideHidden: GuideHidden, onToggleGuide: OnToggleGuide, onShowControls: OnShowControls, onChanged: OnChanged)) : (Widget)(new Main(key: new ValueKey<string>("principal"), menu: Menu, onChoose: OnChoose, inRoom: InRoom(), updates: Updates))))));
        });
    }
}

public partial class Main : StatelessWidget
{
    public readonly PauseMenuController Menu;
    public readonly System.Action<PauseEntry> OnChoose;
    public readonly bool InRoom;
    public readonly UpdateController Updates;

    public Main(PauseMenuController menu, System.Action<PauseEntry> onChoose, bool inRoom, Key key = null, UpdateController updates = null) : base(key: key)
    {
        this.Menu = menu;
        this.OnChoose = onChoose;
        this.InRoom = inRoom;
        this.Updates = updates;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        var s = Menu.State;
        return new SingleChildScrollView(child: new Column(crossAxisAlignment: CrossAxisAlignment.Stretch, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l1_ =>
        {
            foreach (var e in PauseEntry.Values)
            {
                l1_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Sm * k), child: new Entry(label: e.Label, selected: s.Open && (s.Selected == e.Index), onTap: () =>
                {
                    var @out = Menu.Choose(e);
                    if (@out is not null)
                    {
                        OnChoose(@out);
                    }
                })));
            }
            l1_.Add(new SizedBox(height: UiSpace.Xs * k));
            l1_.Add(new Text(InRoom ? "Estás en una sala: el mundo sigue mientras miras el menú." : "El mundo está en pausa. Se guarda solo mientras juegas.", style: UiText.Detail(k)));
            if (Updates is var s2_ && s2_ is { } t3_ && t3_ is var u)
            {
                l1_.Add(new UpdateLine(updates: u));
            }
        })));
    }
}

/// <summary>
/// Una entrada de la principal: tarjeta ancha; la marcada (flechas o
/// mouse encima) con borde de oro.
/// </summary>
public partial class Entry : StatefulWidget
{
    public readonly string Label;
    public readonly bool Selected;
    public readonly System.Action OnTap;

    public Entry(string label, bool selected, System.Action onTap)
    {
        this.Label = label;
        this.Selected = selected;
        this.OnTap = onTap;
    }

    public override State<Entry> CreateState()
    {
        return new EntryState();
    }
}

public partial class EntryState : State<Entry>
{
    public bool _hover = false;

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        bool on = ((Entry)(object)Widget).Selected || _hover;
        return new MouseRegion(cursor: SystemMouseCursors.Click, onEnter: (PointerEnterEvent _1) => { SetState(() => { _hover = true; }); }, onExit: (PointerExitEvent _1) => { SetState(() => { _hover = false; }); }, child: new GestureDetector(onTap: ((Entry)(object)Widget).OnTap, child: new AnimatedContainer(duration: UiMotion.Quick, padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Lg * k, vertical: UiSpace.Sm * k), decoration: new BoxDecoration(color: on ? UiColors.Gold.WithValues(alpha: 0.25) : UiColors.PaperSolid, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), border: Border.All(color: on ? UiColors.Gold : UiColors.InkSoft, width: (on ? 2.2 : 1.4) * k)), child: new Text(((Entry)(object)Widget).Label, style: UiText.Subtitle(k)))));
    }
}

/// <summary>
/// Versión y buscar actualización, al pie de la principal
/// (`distribution.md`).
/// </summary>
public partial class UpdateLine : StatelessWidget
{
    public readonly UpdateController Updates;

    public UpdateLine(UpdateController updates)
    {
        this.Updates = updates;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new ListenableBuilder(listenable: Updates, builder: (BuildContext context2, Widget _1) =>
        {
            string status = ((string)(Updates.Phase switch
            {
                var c4_ when c4_ == UpdatePhase.Idle => $"Worldloom {AppVersionLib.AppVersion}",
                var c5_ when c5_ == UpdatePhase.Checking => "Buscando…",
                var c6_ when c6_ == UpdatePhase.UpToDate => Updates.Message ?? $"Tienes la última versión ({AppVersionLib.AppVersion}).",
                var c7_ when c7_ == UpdatePhase.Available => $"Hay una versión nueva: {D.S((Updates.Release is { } t8_ ? t8_.Version : default(SemVer)))}",
                var c9_ when c9_ == UpdatePhase.Downloading => $"Descargando… {D.Round((Updates.Progress * 100L))} %",
                var c10_ when c10_ == UpdatePhase.Installing => "Instalando (el juego se cierra)…",
                var c11_ when c11_ == UpdatePhase.Failed => $"No se pudo: {(Updates.Message ?? "sin conexión")}",
            }));
            return new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Md * k), child: new Wrap(crossAxisAlignment: WrapCrossAlignment.Center, spacing: UiSpace.Md * k, runSpacing: UiSpace.Xs * k, children: D.Build(new DartList<Widget>(), l12_ =>
            {
                l12_.Add(new Text(status, style: UiText.Detail(k)));
                if (Updates.Phase == UpdatePhase.Available)
                {
                    l12_.Add(new UiButton(label: "Actualizar", primary: true, onTap: () => Updates.Update()));
                }
                else
                {
                    l12_.Add(new UiButton(label: "Buscar actualización", enabled: !Updates.Busy, onTap: () => Updates.Check()));
                }
            })));
        });
    }
}

public partial class Options : StatefulWidget
{
    public readonly PauseMenuController Menu;
    public readonly System.Action OnChanged;
    public readonly GraphicsHooks Graphics;
    public readonly System.Func<bool> GuideHidden;
    public readonly System.Action OnToggleGuide;
    public readonly System.Action OnShowControls;

    public Options(PauseMenuController menu, GraphicsHooks graphics, System.Func<bool> guideHidden, System.Action onToggleGuide, System.Action onShowControls, Key key = null, System.Action onChanged = null) : base(key: key)
    {
        this.Menu = menu;
        this.Graphics = graphics;
        this.GuideHidden = guideHidden;
        this.OnToggleGuide = onToggleGuide;
        this.OnShowControls = onShowControls;
        this.OnChanged = onChanged;
    }

    public override State<Options> CreateState()
    {
        return new OptionsState();
    }
}

public partial class OptionsState : State<Options>
{

    public void _changed()
    {
        SetState(() =>
        {
        });
        if (((Options)(object)Widget).OnChanged is { } t13_) t13_();
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        var tab = ((Options)(object)Widget).Menu.State.Tab;
        // Deslizadores e interruptores pintan sobre un Material.
        return new MaterialSheet(type: MaterialType.Transparency, child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new Wrap(spacing: UiSpace.Sm * k, runSpacing: UiSpace.Xs * k, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l14_ =>
            {
                foreach (var t in OptionsTab.Values)
                {
                    l14_.Add(new UiChip(label: t.Label, selected: t == tab, onTap: () => { ((Options)(object)Widget).Menu.PickTab(t); }));
                }
            })),
            new SizedBox(height: UiSpace.Md * k),
            new Flexible(child: new SingleChildScrollView(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: ((DartList<global::Worldloom.Interfaz.Widget>)(tab switch
            {
                var c15_ when c15_ == OptionsTab.Graphics => _graphics(k),
                var c16_ when c16_ == OptionsTab.Display => _display(k),
                var c17_ when c17_ == OptionsTab.Sound => _sound(k),
                var c18_ when c18_ == OptionsTab.Controls => _controls(k),
                var c19_ when c19_ == OptionsTab.Accessibility => _accessibility(k),
                var c20_ when c20_ == OptionsTab.Language => _language(k),
            }))))),
            new SizedBox(height: UiSpace.Sm * k),
            new UiKeyLegend(DartList<(string, string)>.Unmodifiable(new (string, string)[] { ("← →", "pestaña"), ("Esc", "volver") })),
        })));
    }

    public global::Worldloom.Interfaz.Widget _label(double k, string text, string what = null)
    {
        return new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Sm * k), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l21_ =>
        {
            l21_.Add(new Text(text, style: UiText.Body(k)));
            if (what is not null)
            {
                l21_.Add(new Text(what, style: UiText.Detail(k)));
            }
        })));
    }

    public global::Worldloom.Interfaz.Widget _slider(double value, double min, double max, System.Action<double> onChanged, System.Action<double> onEnd = null)
    {
        return new Slider(value: D.Clamp((double)value, min, max), min: min, max: max, onChanged: (double v) =>
        {
            onChanged(v);
            _changed();
        }, onChangeEnd: onEnd);
    }

    // Fila propia y no SwitchListTile: sobre el papel (un DecoratedBox con
    // color) el ListTile se queja de que su fondo no se vería.
    public global::Worldloom.Interfaz.Widget _switch(double k, string label, bool value, System.Action<bool> set)
    {
        return new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Xs * k), child: new Row(children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new Expanded(child: new Text(label, style: UiText.Body(k))),
            new Switch(value: value, onChanged: (bool v) =>
            {
                set(v);
                _changed();
            }),
        })));
    }

    /// <summary>
    /// Pantalla (`ui.md` §13.3): las tres formas, la elegida resaltada.
    /// Alt+Enter cambia entre pantalla completa y la ventana de antes.
    /// </summary>
    public DartList<global::Worldloom.Interfaz.Widget> _display(double k)
    {
        var d = DisplayController.Live;
        return D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l22_ =>
        {
            l22_.Add(new UiSectionTitle("Pantalla"));
            if (d is null)
            {
                l22_.Add(_label(k, "No disponible aquí."));
            }
            else
            {
                l22_.Add(new ValueListenableBuilder<DisplayMode>(valueListenable: d.Mode, builder: (BuildContext context, DisplayMode mode, global::Worldloom.Interfaz.Widget _1) => new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Sm * k), child: new Wrap(spacing: UiSpace.Sm * k, runSpacing: UiSpace.Xs * k, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l23_ =>
                {
                    foreach (var m in DisplayMode.Values)
                    {
                        l23_.Add(new UiChip(label: m.Label, selected: m == mode, onTap: () => { d.Set(m); }));
                    }
                })))));
            }
            l22_.Add(_label(k, "Alt+Enter", "Entra y sale de pantalla completa. Se recuerda entre partidas."));
        });
    }

    public DartList<global::Worldloom.Interfaz.Widget> _graphics(double k)
    {
        var g = ((Options)(object)Widget).Graphics;
        return DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new UiSectionTitle("Gráficos"),
            new ListenableBuilder(listenable: Listenable.Merge(DartList<Listenable>.Of(new Listenable[] { g.Quality, g.RenderScale })), builder: (BuildContext context, global::Worldloom.Interfaz.Widget _1) => new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                _label(k, ($"Calidad · {((QualityMode)(object)g.Quality.Value).Label}" + $" (resolución {D.Round((D.R(g.RenderScale.Value) * 100L))} %)"), (WorldGame.Autopilot && (WorldGame.MeasureQuality is not null)) ? "Fijada por la medición (--medir)." : "Automática baja la resolución si no llega a 60 FPS."),
                new SizedBox(height: UiSpace.Xs * k),
                new QualityPicker(selected: ((QualityMode)(object)g.Quality.Value), onPick: (QualityMode m) =>
                {
                    CameraSettingsStore.SaveQuality(m.EnumName);
                    g.SetQuality(m);
                }),
                new AdvancedGraphics(o =>
                {
                    g.SetOptions?.Invoke(o);
                    CameraSettingsStore.SaveGraphics(o);
                    _changed();
                }),
            }))),
            _label(k, "Buscar lo mejor para esta PC", (g.Search is null) ? "Se hace dentro de un mundo." : "Mide donde estás y baja solo lo que haga falta. Tarda menos de un minuto."),
            new SizedBox(height: UiSpace.Xs * k),
            new Wrap(spacing: UiSpace.Sm * k, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), found =>
            {
                if (g.Search is null) return;
                foreach (var fps in new[] { 60, 120, 144 })
                {
                    found.Add(new UiChip(label: $"A {fps} FPS", selected: false, onTap: () => { g.Search(fps); }));
                }
            })),
            _switch(k, "Sincronía vertical (sin cortes en la imagen; no pasa de los Hz del monitor)", GraphicsOptions.VSync, (bool v) =>
            {
                GraphicsOptions.VSync = v;
                CameraSettingsStore.SaveFlag("sin_sincronia", !v);
            }),
            _label(k, "Límite de FPS"),
            new SizedBox(height: UiSpace.Xs * k),
            new Wrap(spacing: UiSpace.Sm * k, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l24_ =>
            {
                foreach (var it25_ in DartList<(string, double?)>.Of(new (string, double?)[]
                {
                    ("Sin límite", (double?)(null)),
                    ("144", 144.0),
                    ("120", 120.0),
                    ("60", 60.0),
                    ("30", 30.0),
                }))
                {
                    var label = it25_.Item1;
                    double? cap = it25_.Item2;
                    l24_.Add(new UiChip(label: label, selected: WorldGame.FpsLimit == cap, onTap: () =>
                    {
                        WorldGame.FpsLimit = cap;
                        CameraSettingsStore.SaveFpsLimit(cap);
                        _changed();
                    }));
                }
            })),
            _label(k, "Distancia de dibujado", "Más corta, más FPS. Lo lejano aparece y se va con fundido."),
            new SizedBox(height: UiSpace.Xs * k),
            new Wrap(spacing: UiSpace.Sm * k, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l26_ =>
            {
                foreach (var d in DrawDistance.Ordered)
                {
                    l26_.Add(new UiChip(label: d.Label, selected: DrawDistance.Current == d, onTap: () =>
                    {
                        DrawDistance.Current = d;
                        GraphicsOptions.Current = GraphicsOptions.Current with { Distance = (int)d.Index };
                        CameraSettingsStore.SaveDrawDistance(d.EnumName);
                        _changed();
                    }));
                }
            })),
            _label(k, ("Campo de visión en primera persona · " + $"{D.Round(FollowCamera.FirstPersonFov)}°")),
            _slider(value: FollowCamera.FirstPersonFov, min: 40.0, max: 100.0, onChanged: (double v) => { FollowCamera.FirstPersonFov = v; }, onEnd: CameraSettingsStore.SaveFirstPersonFov),
        });
    }

    public DartList<global::Worldloom.Interfaz.Widget> _sound(double k)
    {
        return DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new UiSectionTitle("Sonido"),
            _label(k, $"Música · {D.Round((MusicController.Volume * 100L))} %"),
            _slider(value: MusicController.Volume, min: 0.0, max: 1.0, onChanged: (double v) => { MusicController.Volume = v; }, onEnd: (double _1) => { MusicController.SaveVolume(); }),
            _label(k, $"Ambiente · {D.Round((MusicController.AmbientVolume * 100L))} %", "Viento, hojas y agua."),
            _slider(value: MusicController.AmbientVolume, min: 0.0, max: 1.0, onChanged: (double v) => { MusicController.AmbientVolume = v; }, onEnd: (double _1) => { MusicController.SaveAmbientVolume(); }),
        });
    }

    public DartList<global::Worldloom.Interfaz.Widget> _controls(double k)
    {
        double factor = FollowCamera.Sensitivity / FollowCamera.DefaultSensitivity;
        return DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new UiSectionTitle("Controles"),
            _label(k, $"Sensibilidad de la cámara · ×{D.ToStringAsFixed(factor, 2L)}"),
            _slider(value: factor, min: 0.2, max: 2.5, onChanged: (double v) => { FollowCamera.Sensitivity = FollowCamera.DefaultSensitivity * v; }, onEnd: (double _1) => { CameraSettingsStore.SaveSensitivity(FollowCamera.Sensitivity); }),
            _label(k, "Manejar el ave"),
            new SizedBox(height: UiSpace.Xs * k),
            new Wrap(spacing: UiSpace.Sm * k, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l27_ =>
            {
                foreach (var it28_ in DartList<(string, bool)>.Of(new (string, bool)[] { ("Con teclas", false), ("Con la cámara", true) }))
                {
                    var label = it28_.Item1;
                    bool camera = it28_.Item2;
                    l27_.Add(new UiChip(label: label, selected: FollowCamera.SteerByCamera == camera, onTap: () =>
                    {
                        FollowCamera.SteerByCamera = camera;
                        CameraSettingsStore.SaveFlag("ave_con_camara", camera);
                        _changed();
                    }));
                }
            })),
            _switch(k, "Invertir cámara (mouse arriba mira abajo)", FollowCamera.InvertY, (bool v) =>
            {
                FollowCamera.InvertY = v;
                CameraSettingsStore.SaveFlag("invertir_camara", v);
            }),
            _switch(k, "Invertir vuelo (W baja, S sube)", WorldGame.InvertFlight, (bool v) =>
            {
                WorldGame.InvertFlight = v;
                CameraSettingsStore.SaveFlag("invertir_vuelo", v);
            }),
            _switch(k, "Herramientas de desarrollo (F9)", DevTools.Enabled, (bool v) =>
            {
                DevTools.Enabled = v;
                if (!v)
                {
                    DevTools.Reset();
                }
                CameraSettingsStore.SaveFlag("herramientas_dev", v);
            }),
            new SizedBox(height: UiSpace.Sm * k),
            new Wrap(spacing: UiSpace.Sm * k, runSpacing: UiSpace.Xs * k, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
            {
                new UiButton(label: "Ver todas las teclas (F1)", onTap: ((Options)(object)Widget).OnShowControls),
                new UiButton(label: "Valores por defecto", onTap: () =>
                {
                    FollowCamera.Sensitivity = FollowCamera.DefaultSensitivity;
                    FollowCamera.FirstPersonFov = FollowCamera.DefaultFirstPersonFov;
                    CameraSettingsStore.SaveSensitivity(FollowCamera.Sensitivity);
                    CameraSettingsStore.SaveFirstPersonFov(FollowCamera.FirstPersonFov);
                    _changed();
                }),
            })),
        });
    }

    public DartList<global::Worldloom.Interfaz.Widget> _accessibility(double k)
    {
        return DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new UiSectionTitle("Accesibilidad"),
            _label(k, $"Tamaño de la interfaz · {D.Round((UiScale.User * 100L))} %", "Agranda o achica textos, barras y paneles."),
            _slider(value: UiScale.User, min: UiScale.UserMin, max: UiScale.UserMax, onChanged: (double v) => { UiScale.User = (double)D.Round((v * 20L)) / 20; }, onEnd: (double _1) => { CameraSettingsStore.SaveNumber("tamano_interfaz", UiScale.User); }),
            _switch(k, "Mostrar la tarjeta de primeros pasos (F2)", !((Options)(object)Widget).GuideHidden(), (bool _1) => { ((Options)(object)Widget).OnToggleGuide(); }),
        });
    }

    public DartList<global::Worldloom.Interfaz.Widget> _language(double k)
    {
        return DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
        {
            new UiSectionTitle("Idioma"),
            new SizedBox(height: UiSpace.Xs * k),
            new Wrap(spacing: UiSpace.Sm * k, children: DartList<global::Worldloom.Interfaz.Widget>.Unmodifiable(new global::Worldloom.Interfaz.Widget[]
            {
                new UiChip(label: "Español", selected: true),
            })),
            _label(k, "Por ahora el juego está solo en español.", "Otros idiomas llegarán más adelante."),
        });
    }
}
