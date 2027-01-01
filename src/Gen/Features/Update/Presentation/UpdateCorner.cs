// Traducido de features/update/presentation/update_corner.dart.
#nullable disable
namespace Worldloom.Features.Update.Presentation;


/// <summary>
/// Esquina de la pantalla de inicio (`distribution.md` §3, §5, §6): la
/// versión instalada, el aviso de actualización y el botón de las notas
/// del parche (con la marca NUEVO). Nunca bloquea el juego.
/// </summary>
public partial class UpdateCorner : StatefulWidget
{
    /// <summary>
    /// Si viene de afuera (el panel de ajustes también busca), lo comparte
    /// y no lo libera.
    /// </summary>
    public readonly UpdateController Controller;
    /// <summary>Antes de cerrar para instalar: salir de la sala del coop.</summary>
    public readonly System.Func<Task> BeforeExit;
    /// <summary>`null`: GitHub Releases del repo, con [appVersion].</summary>
    public readonly UpdateService Service;
    /// <summary>Buscar al abrir. `null`: solo en el build de release.</summary>
    public readonly bool? AutoCheck;
    /// <summary>Al estrenar versión, las notas se abren solas una vez (§6.3).</summary>
    public readonly bool AutoOpenNotes;
    /// <summary>`null`: el archivo de `%APPDATA%` (las pruebas pasan otro).</summary>
    public readonly PatchNotesStore Store;
    /// <summary>Qué esperar antes de abrirlas solas: el fondo del menú ya a la vista (`menu_principal.md` §1).</summary>
    public readonly System.Func<Task> NotesAfter;
    /// <summary>Se cerraron, o no había nada nuevo que contar.</summary>
    public readonly System.Action OnNotesDone;

    public UpdateCorner(Key key = null, System.Func<Task> beforeExit = null, UpdateService service = null, bool? autoCheck = default, bool autoOpenNotes = true, PatchNotesStore store = null, UpdateController controller = null, System.Func<Task> notesAfter = null, System.Action onNotesDone = null) : base(key: key)
    {
        this.NotesAfter = notesAfter;
        this.OnNotesDone = onNotesDone;
        this.BeforeExit = beforeExit;
        this.Service = service;
        this.AutoCheck = autoCheck;
        this.AutoOpenNotes = autoOpenNotes;
        this.Store = store;
        this.Controller = controller;
    }

    public override State<UpdateCorner> CreateState()
    {
        return new UpdateCornerState();
    }
}

public partial class UpdateCornerState : State<UpdateCorner>
{
    private UpdateController _cLate;
    private bool _cLateSet;
    public UpdateController _c
    {
        get
        {
            if (!_cLateSet) { _cLate = ((UpdateCorner)(object)Widget).Controller ?? new UpdateController(((UpdateCorner)(object)Widget).Service ?? new GitHubUpdateService(currentVersion: AppVersionLib.AppVersion, beforeExit: ((UpdateCorner)(object)Widget).BeforeExit)); _cLateSet = true; }
            return _cLate;
        }
        set { _cLate = value; _cLateSet = true; }
    }
    private PatchNotesStore _storeLate;
    private bool _storeLateSet;
    public PatchNotesStore _store
    {
        get
        {
            if (!_storeLateSet) { _storeLate = ((UpdateCorner)(object)Widget).Store ?? new PatchNotesStore(); _storeLateSet = true; }
            return _storeLate;
        }
        set { _storeLate = value; _storeLateSet = true; }
    }
    public DartList<PatchNoteEntry> _notes = new DartList<PatchNoteEntry>();
    public bool _unseen = false;

    public override void InitState()
    {
        base.InitState();
        if ((((UpdateCorner)(object)Widget).AutoCheck ?? ConstantsLib.KReleaseMode) && (_c.Phase == UpdatePhase.Idle))
        {
            _c.Check();
        }
        _loadNotes();
    }

    public async Task _loadNotes()
    {
        var done = ((UpdateCorner)(object)Widget).OnNotesDone;
        try
        {
            await _showNews();
        }
        finally
        {
            // Pase lo que pase, el menú no se queda sin opciones.
            done?.Invoke();
        }
    }

    async Task _showNews()
    {
        var notes = await UpdateCornerLib.LoadPatchNotes();
        if (!Mounted)
        {
            return;
        }
        SetState(() =>
        {
            _notes = notes;
            _unseen = PatchNotesLib.HasUnseenPatchNotes(notes, _store.LoadSeen());
        });
        // En las pruebas (`--prueba`, fotos) no se abren solas: taparían las
        // fotos, y no se marcan como vistas para el jugador.
        if (_unseen && ((UpdateCorner)(object)Widget).AutoOpenNotes && (!TestMode.On))
        {
            if (((UpdateCorner)(object)Widget).NotesAfter is { } after) await after();
            if (!Mounted) return;
            await _openNotes();
        }
    }

    public async Task _openNotes()
    {
        SetState(() => { _unseen = false; });
        await UpdateCornerLib.ShowPatchNotes(Context, entries: _notes, store: _store);
    }

    public override void Dispose()
    {
        if (((UpdateCorner)(object)Widget).Controller is null)
        {
            _c.Dispose();
        }
        base.Dispose();
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        // Tarjeta de papel abajo a la derecha de la pantalla de inicio
        // (`ui.md`), con el tema de papel para los botones.
        double k = UiScale.Of(context);
        return new UiPaperTheme(child: new ConstrainedBox(constraints: new BoxConstraints(maxWidth: 380L * k), child: new UiCard(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Md * k), child: new ListenableBuilder(listenable: _c, builder: (BuildContext context2, global::Worldloom.Interfaz.Widget _1) => new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.End, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l1_ =>
        {
            l1_.AddAll(_update(context2));
            l1_.Add(new SizedBox(height: 6.0));
            l1_.Add(new Row(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l2_ =>
            {
                l2_.Add(new TextButton(key: new ValueKey<string>("patch-notes"), onPressed: () => (_notes.IsEmpty ? (System.Func<Task>)(null) : (System.Func<Task>)(_openNotes))(), child: new Text("Notas del parche")));
                if (_unseen)
                {
                    l2_.Add(new NewBadge());
                }
            })));
        }))))));
    }

    public TextStyle _dim
    {
        get => UiText.Detail(UiScale.Of(Context));
    }

    public DartList<global::Worldloom.Interfaz.Widget> _update(BuildContext context)
    {
        var current = $"v{AppVersionLib.AppVersion}";
        var rel = _c.Release;
        global::Worldloom.Interfaz.Widget line(string text, string button = null, System.Action onPressed = null)
        {
            return new Row(key: new ValueKey<string>("update-line"), mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l3_ =>
            {
                l3_.Add(new Flexible(child: new Text(text, style: _dim)));
                if (button is not null)
                {
                    l3_.AddAll(DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                    {
                        new SizedBox(width: 6.0),
                        new TextButton(onPressed: onPressed, child: new Text(button)),
                    }));
                }
            }));
        }
        switch (_c.Phase)
        {
            case var c4_ when c4_ == UpdatePhase.Idle:
                return DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    line(current, button: "Buscar actualización", onPressed: () => _c.Check()),
                });
            case var c5_ when c5_ == UpdatePhase.Checking:
                return DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    line($"{current} · buscando actualización…"),
                });
            case var c6_ when c6_ == UpdatePhase.UpToDate:
                return DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    line($"{current} · {(_c.Message ?? "al día")}"),
                });
            case var c7_ when c7_ == UpdatePhase.Failed && (rel is null):
                return DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    line($"{current} · {(_c.Message ?? "No se pudo buscar.")}", button: "Reintentar", onPressed: () => _c.Check()),
                });
            case var c8_ when c8_ == UpdatePhase.Available:
            case var c9_ when c9_ == UpdatePhase.Downloading:
            case var c10_ when c10_ == UpdatePhase.Installing:
            case var c11_ when c11_ == UpdatePhase.Failed:
                return _available(context, rel, current);
            default: throw new DartStateError("switch");
        }
    }

    public DartList<global::Worldloom.Interfaz.Widget> _available(BuildContext context, ReleaseInfo rel, string current)
    {
        var blocks = PatchNotesLib.ParsePatchNotes(rel.Notes).Where((NoteBlock b) => !((b.Kind == NoteBlockKind.Heading) && (b.Level == 1))).ToList();
        return D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l12_ =>
        {
            l12_.Add(new Text($"Hay una versión nueva: {D.S(rel.Version)}", key: new ValueKey<string>("update-available"), style: UiText.Body(UiScale.Of(context), color: UiColors.GoldInk).CopyWith(fontWeight: FontWeight.W700)));
            l12_.Add(new Text($"Tienes la {current}", style: _dim));
            if (blocks.IsNotEmpty)
            {
                l12_.AddAll(DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new SizedBox(height: 6.0),
                    new ConstrainedBox(constraints: new BoxConstraints(maxHeight: 140.0), child: new SingleChildScrollView(child: new NoteBlocks(blocks: blocks))),
                }));
            }
            l12_.Add(new SizedBox(height: 8.0));
            l12_.AddAll(((DartList<global::Worldloom.Interfaz.Widget>)(_c.Phase switch
            {
                var c13_ when c13_ == UpdatePhase.Downloading => DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new Text($"Descargando… {D.Floor((_c.Progress * 100L))} %", key: new ValueKey<string>("update-progress"), style: _dim),
                    new SizedBox(height: 4.0),
                    new SizedBox(width: 220.0, child: new LinearProgressIndicator(value: _c.Progress)),
                }),
                var c14_ when c14_ == UpdatePhase.Installing => DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new Text("Instalando: el juego se cierra y se vuelve a abrir solo.", key: new ValueKey<string>("update-installing"), style: new TextStyle(color: UiColors.Moss, fontSize: UiFontSize.Detail)),
                }),
                var c15_ when c15_ == UpdatePhase.Failed => DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new Text(_c.Message ?? "No se pudo actualizar.", style: _dim.CopyWith(color: UiColors.Ember)),
                    new SizedBox(height: 6.0),
                    _applyButton("Reintentar"),
                }),
                _ => DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    _applyButton("Actualizar"),
                }),
            })));
        });
    }

    public global::Worldloom.Interfaz.Widget _applyButton(string label)
    {
        return new FilledButton(key: new ValueKey<string>("update-apply"), onPressed: () => (_c.Service.CanInstall ? (System.Func<Task>)(_c.Update) : (System.Func<Task>)(null))(), child: new Text(label));
    }
}

public partial class NewBadge : StatelessWidget
{

    public NewBadge()
    {
    }

    public override Widget Build(BuildContext context)
    {
        return new Container(key: new ValueKey<string>("patch-notes-new"), padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: 6.0, vertical: 2.0), decoration: new BoxDecoration(color: UiColors.Gold, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Sm), border: Border.All(color: UiColors.Ink, width: 1.2)), child: new Text("Nuevo", style: new TextStyle(color: UiColors.Ink, fontSize: UiFontSize.Tiny, fontWeight: FontWeight.W800)));
    }
}

/// <summary>Bloques de markdown simple (encabezados, viñetas, párrafos).</summary>
public partial class NoteBlocks : StatelessWidget
{
    public readonly DartList<NoteBlock> Blocks;

    public NoteBlocks(DartList<NoteBlock> blocks)
    {
        this.Blocks = blocks;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        var body = UiText.Detail(k, color: UiColors.Ink);
        return new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l17_ =>
        {
            foreach (var b in Blocks)
            {
                l17_.Add(((Padding)(b.Kind switch
                {
                    var c18_ when c18_ == NoteBlockKind.Heading => new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: 8.0, bottom: 2.0), child: new Text(b.Text, style: (b.Level == 1) ? UiText.Subtitle(k, color: UiColors.GoldInk) : UiText.Body(k, color: UiColors.GoldInk).CopyWith(fontWeight: FontWeight.W700))),
                    var c19_ when c19_ == NoteBlockKind.Bullet => new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), left: 12.0 * b.Level, top: 2.0), child: new Row(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(new Widget[]
                    {
                        new Text("•  ", style: body),
                        new Expanded(child: new Text(b.Text, style: body)),
                    }))),
                    var c20_ when c20_ == NoteBlockKind.Paragraph => new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: 4.0), child: new Text(b.Text, style: body)),
                })));
            }
        }));
    }
}

public partial class PatchNotesDialog : StatelessWidget
{
    public readonly DartList<PatchNoteEntry> Entries;
    public readonly DartMap<string, string> Texts;

    public PatchNotesDialog(DartList<PatchNoteEntry> entries, DartMap<string, string> texts)
    {
        this.Entries = entries;
        this.Texts = texts;
    }

    public override Widget Build(BuildContext context)
    {
        // Papel sólido (`ui.md` R10).
        return new UiPaperTheme(child: new Dialog(backgroundColor: UiColors.PaperSolid, shape: new RoundedRectangleBorder(borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Lg), side: new BorderSide(color: UiColors.InkSoft, width: 1.6)), child: new ConstrainedBox(constraints: new BoxConstraints(maxWidth: 520.0, maxHeight: 560.0), child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorFromLTRB), 20.0, 16.0, 20.0, 8.0), child: new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Stretch, children: DartList<Widget>.Of(new Widget[]
        {
            new Text("Notas del parche", style: UiText.Title(UiScale.Of(context))),
            new SizedBox(height: 8.0),
            new Flexible(child: new SingleChildScrollView(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<Widget>(), l21_ =>
            {
                foreach (var e in Entries)
                {
                    l21_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: 16.0), child: new NoteBlocks(blocks: PatchNotesLib.ParsePatchNotes(Texts[e.Version] ?? $"# v{e.Version}"))));
                }
            })))),
            new Align(alignment: Alignment.CenterRight, child: new TextButton(key: new ValueKey<string>("patch-notes-close"), onPressed: () => { Navigator.Of(context).Pop<object>(); }, child: new Text("Cerrar"))),
        }))))));
    }
}
public static partial class UpdateCornerLib
{

    /// <summary>Las notas del parche que trae el juego (assets), la más nueva primero.</summary>
    public static async Task<DartList<PatchNoteEntry>> LoadPatchNotes()
    {
        try
        {
            var manifest = await AssetManifest.LoadFromAssetBundle(AssetBundleLib.RootBundle);
            return PatchNotesLib.PatchNotesFrom(manifest.ListAssets());
        }
        catch (System.Exception _)
        {
            return new DartList<PatchNoteEntry>();
        }
    }

    /// <summary>
    /// Muestra las notas del parche (todas las versiones, la más nueva
    /// arriba) y las marca como vistas.
    /// </summary>
    public static async Task ShowPatchNotes(BuildContext context, DartList<PatchNoteEntry> entries = null, PatchNotesStore store = null)
    {
        var list = entries ?? (await UpdateCornerLib.LoadPatchNotes());
        if (list.IsNotEmpty)
        {
            (store ?? new PatchNotesStore()).SaveSeen(((PatchNoteEntry)(object)list.First).Version);
        }
        var texts = new DartMap<string, string>();
        foreach (var e in list)
        {
            try
            {
                texts[e.Version] = await AssetBundleLib.RootBundle.LoadString(e.Asset);
            }
            catch (System.Exception _)
            {
            }
        }
        if (!context.Mounted)
        {
            return;
        }
        await DialogLib.ShowDialog<object>(context: context, builder: (BuildContext context2) => new PatchNotesDialog(entries: list, texts: texts));
    }
}
