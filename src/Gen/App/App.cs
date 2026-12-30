// Traducido de app/app.dart.
#nullable disable
namespace Worldloom.App;
using Worlds = global::Worldloom.Features.Worlds.Presentation.Worlds;


public partial class AlasDelReinoApp : StatelessWidget
{
    public readonly bool VoxelLab;

    public AlasDelReinoApp(Key key = null, bool voxelLab = false) : base(key: key)
    {
        this.VoxelLab = voxelLab;
    }

    public override Widget Build(BuildContext context)
    {
        return new MaterialApp(title: "Worldloom", debugShowCheckedModeBanner: false, theme: new ThemeData(colorSchemeSeed: new Color(0xFF4C8C4AL), brightness: Brightness.Dark), home: new Scaffold(body: VoxelLab ? (Widget)(new VoxelLabPage()) : (Widget)(new GameShell(page: (long page) => new WorldPage(key: new ValueKey<long>(page))))));
    }
}

/// <summary>
/// La página del juego, que se vuelve a montar en cada cambio de mundo,
/// con la carga de Flutter encima (`mundos.md` §8).
/// </summary>
public partial class GameShell : StatelessWidget
{
    /// <summary>La página de la partida número [page] (`Worlds.page`).</summary>
    public readonly System.Func<long, Widget> Page;

    public GameShell(System.Func<long, Widget> page, Key key = null) : base(key: key)
    {
        this.Page = page;
    }

    public override Widget Build(BuildContext context)
    {
        // `expand`: el único hijo sin posición es la carga, que oculta mide
        // 0×0; con el ajuste suelto el Stack medía eso y el juego no se veía.
        return new Stack(fit: StackFit.Expand, children: DartList<Widget>.Of(new Widget[]
        {
            new ValueListenableBuilder<long?>(valueListenable: Worlds.Page, builder: (BuildContext context2, long? n, Widget _1) => (n is null) ? (Widget)(new ColoredBox(color: new Color(0xFF0D1828L))) : (Widget)(Page(n.Value))),
            new LoadingScreen(),
        }));
    }
}
