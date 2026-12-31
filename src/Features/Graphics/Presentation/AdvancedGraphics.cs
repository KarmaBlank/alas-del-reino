#nullable disable
using Worldloom.Features.Graphics.Domain;

namespace Worldloom.Features.Graphics.Presentation;

/// <summary>Las filas «Avanzadas» de Esc › Opciones › Gráficos (`opciones_graficas.md` §2).</summary>
public sealed class AdvancedGraphics(System.Action<GraphicsOptions> set) : StatefulWidget(null)
{
    readonly System.Action<GraphicsOptions> _set = set;
    /// <summary>Se recuerda mientras el juego esté abierto.</summary>
    static bool _open;

    public override State CreateState() => new S();

    sealed class S : State<AdvancedGraphics>
    {
        static readonly string[] Levels = ["Bajas", "Medias", "Altas"], YesNo = ["No", "Sí"];

        public override Widget Build(BuildContext context)
        {
            var k = UiScale.Of(context);
            var o = GraphicsOptions.Current;
            var rows = new DartList<Widget>();
            rows.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Md * k), child: new UiChip(label: _open ? "Avanzadas ▴" : "Avanzadas ▾", selected: _open, onTap: () => SetState(() => _open = !_open))));
            if (_open)
            {
                Row("Resolución interna", "Más baja, más FPS y más borroso.", ["50 %", "60 %", "70 %", "85 %", "100 %"], System.Array.IndexOf(Scales, o.Scale), i => o with { Scale = Scales[i] });
                Row("Sombras", "Bajas: bordes más duros y menos detalle.", Levels, o.Shadows, i => o with { Shadows = i });
                Row("Rayos de sol", "La luz que se ve entre los árboles.", YesNo, o.SunRays ? 1 : 0, i => o with { SunRays = i == 1 });
                Row("Sombra de contacto", "La sombra suave donde las cosas se tocan.", YesNo, o.Contact ? 1 : 0, i => o with { Contact = i == 1 });
                Row("Bordes", "Rápidos: pueden verse un poco dentados o borrosos.", ["Rápidos", "Finos"], o.FineEdges ? 1 : 0, i => o with { FineEdges = i == 1 });
                Row("Nubes", "Bajas: menos detalle dentro de la nube.", Levels, o.Clouds, i => o with { Clouds = i });
                Row("Reflejos en el agua", "Bajos: más borrosos y sin los árboles de la orilla.", ["No", "Bajos", "Medios", "Altos"], o.Mirrors, i => o with { Mirrors = i });
                Row("Pasto", "Hasta dónde llega el pasto alto.", ["Cerca", "Medio", "Lejos"], o.Grass, i => o with { Grass = i });
                Row("Densidad de la hierba", "Cuánta hierba crece. Más hierba, prado más cerrado y menos FPS.", ["25 %", "50 %", "100 %", "150 %", "200 %"], System.Array.IndexOf(Densities, o.GrassDensity), i => o with { GrassDensity = Densities[i] });
                Row("Luces de noche", "Cuántas antorchas y fogatas alumbran a la vez.", ["Pocas", "Medias", "Muchas"], o.Lights, i => o with { Lights = i });
            }
            return new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: rows);

            void Row(string name, string lost, string[] labels, int now, System.Func<int, GraphicsOptions> change)
            {
                var chips = new DartList<Widget>();
                for (var i = 0; i < labels.Length; i++)
                {
                    var at = i;
                    chips.Add(new UiChip(label: labels[at], selected: at == now, onTap: () => { Widget._set(change(at)); SetState(() => { }); }));
                }
                rows.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: UiSpace.Sm * k), child: new Row(children: DartList<Widget>.Of(new Widget[]
                {
                    new Expanded(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(new Widget[] { new Text(name, style: UiText.Body(k)), new Text(lost, style: UiText.Detail(k)) }))),
                    new Wrap(spacing: UiSpace.Xs * k, children: chips),
                }))));
            }
        }

        static readonly int[] Scales = [50, 60, 70, 85, 100], Densities = [25, 50, 100, 150, 200];
    }
}
