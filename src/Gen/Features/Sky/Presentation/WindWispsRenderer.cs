// Traducido de features/sky/presentation/wind_wisps_renderer.dart.
#nullable disable
namespace Worldloom.Features.Sky.Presentation;


/// <summary>
/// Dibuja los hilos de viento de [WindWisps] (`clouds.md` §9). La malla es
/// fija (una tira por hilo) y la mueve `wind_wisps.fmat`.
/// </summary>
public partial class WindWispsRenderer
{
    public const long _segments = 28;
    /// <summary>
    /// Solo `--foto-vuelo` (`criaturas.md` §20.9.6): la misma foto sin los
    /// hilos, para saber si una raya es un hilo o parte de la montura.
    /// </summary>
    public static bool DebugHidden = false;
    public readonly PreprocessedMaterial _material;
    public readonly WindWisps _wisps = new WindWisps();
    /// <summary>Se pone sobre el viajero (el shader calcula cada punto en el mundo).</summary>
    public readonly Node Root;
    /// <summary>Fuerza con la que se ven ahora (0..1).</summary>
    public double Strength = 0.0;

    public struct CtorPrivate { }
    public WindWispsRenderer(CtorPrivate _, PreprocessedMaterial _material, Node root)
    {
        this._material = _material;
        this.Root = root;
    }

    public static async Task<WindWispsRenderer> Create()
    {
        var material = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/wind_wisps.fmat");
        material.Parameters.SetVec3("wind", CloudField.Wind);
        const long count = 8;
        const long perWisp = 58;
        float[] positions = new float[count * perWisp * 3];
        float[] normals = new float[count * perWisp * 3];
        float[] colors = new float[count * perWisp * 4];
        DartList<long> indices = new DartList<long>();
        for (long i = 0; i < count; i++)
        {
            for (long k = 0; k <= _segments; k++)
            {
                for (long side = 0; side < 2; side++)
                {
                    long v = i * perWisp + k * 2 + side;
                    normals[v * 3 + 1] = (float)(1.0);
                    colors[v * 4] = (float)((double)i);
                    colors[v * 4 + 1] = (float)((double)k / _segments);
                    colors[v * 4 + 2] = (float)((side == 0) ? -1.0 : 1.0);
                    colors[v * 4 + 3] = (float)(1.0);
                }
                if (k < _segments)
                {
                    long b = i * perWisp + k * 2;
                    indices.AddAll(DartList<long>.Of(new long[] { b, b + 1, b + 2, b + 1, b + 3, b + 2 }));
                }
            }
        }
        var data = MeshData.Build(positions: positions, normals: normals, colors: colors, indices: D.Wide(DartTyped.Uint32ListFromList(indices)));
        var node = new Node(name: "wind-wisps", mesh: new Mesh(MeshGeometry.FromMeshData(data), material));
        node.ShadowCastingMode = ShadowCastingMode.Off;
        node.Layers = RenderLayers.Clouds;
        // Los puntos los pone la placa: por su caja (vacía, a los pies) se
        // descartaba siempre que los pies no se vieran, o sea en 1.ª persona.
        node.FrustumCulled = false;
        return new WindWispsRenderer(default(WindWispsRenderer.CtorPrivate), material, node);
    }

    /// <summary>Vida (s) de los hilos que empezaron a verse (`audio.md` §10.4).</summary>
    public DartList<double> TakeBirths()
    {
        return _wisps.TakeBirths();
    }

    /// <summary>
    /// [strength]: 0..1 (de noche y muy arriba se apagan). [breeze]: la
    /// ráfaga del clima (0..1); null, el reloj de `Breeze` (`audio.md` §9.5).
    /// </summary>
    public void Update(double time, Vector3 player, Vector3 camera, double strength, double? breeze = default, Vector3 look = null)
    {
        Root.LocalTransform = Matrix4.Translation(player);
        Root.Visible = strength > 0.01 && (!DebugHidden);
        this.Strength = strength;
        _wisps.Update(time, player, CloudField.Wind, breeze: breeze, look: look);
        var active = _wisps.Active(time);
        var o1_ = _material.Parameters;
        o1_.SetVec3("camera", camera);
        o1_.SetFloat("strength", strength);
        for (long i = 0; i < active.Length; i++)
        {
            _material.Parameters.SetVec4($"wisp{i}", active[i]);
        }
    }
}
