// Traducido de features/world/presentation/node_census.dart.
#nullable disable
namespace Worldloom.Features.World.Presentation;


/// <summary>
/// Cuántos nodos recorre el motor en cada cuadro y cuántos cambiaron de
/// verdad (`rendimiento.md` §10, etapa 0). Se llama en dos cuadros
/// seguidos: el primero anota, el segundo compara.
/// </summary>
public partial class NodeCensus
{
    public readonly DartMap<Node, long> _versions = new DartMap<Node, long>();
    public bool _armed = false;

    /// <summary>
    /// Por rama: `nodos`, `ocultos` (ellos o un padre), `con-malla`,
    /// `movidos` desde el cuadro anterior. Null en la primera llamada.
    /// </summary>
    public DartMap<string, DartMap<string, long>> Step(Scene scene)
    {
        var @out = new DartMap<string, DartMap<string, long>>();
        void walk(Node n, bool shown, DartMap<string, long> into)
        {
            bool see = shown && n.Visible;
            void add(string k)
            {
                into[k] = (into.Get(k) ?? 0) + 1;
            }
            long v = n.WorldTransformVersion;
            if (_armed)
            {
                add("nodos");
                if (!see)
                {
                    add("ocultos");
                }
                if ((n.Mesh is not null) || (n.GetComponent<InstancedMeshComponent>() is not null))
                {
                    add("con-malla");
                }
                if (_versions.Get(n) != v)
                {
                    add(see ? "movidos" : "movidos-ocultos");
                }
            }
            else
            {
                _versions[n] = v;
            }
            foreach (var c in n.Children)
            {
                walk(c, see, into);
            }
        }
        foreach (var top in scene.Root.Children)
        {
            walk(top, true, (@out[DartString.IsEmpty(top.Name) ? "(sin nombre)" : top.Name] ??= new DartMap<string, long>()));
        }
        _armed = !_armed;
        if (_armed)
        {
            return null;
        }
        _versions.Clear();
        return @out;
    }
}
