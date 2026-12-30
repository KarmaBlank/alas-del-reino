// Traducido de features/flight/presentation/wind_lines.dart.
#nullable disable
namespace Worldloom.Features.Flight.Presentation;


/// <summary>
/// Rayitas de viento que pasan junto a la cámara a toda velocidad
/// (`flight.md`). Las mueve `assets/materials/wind_lines.fmat`; aquí solo
/// se arma la malla una vez y se le pasa cada cuadro qué tan rápido vas.
/// </summary>
public partial class WindLines
{
    public const long _count = 48;
    public readonly PreprocessedMaterial _material;
    /// <summary>Va pegada a la cámara.</summary>
    public readonly Node Root;

    public struct CtorPrivate { }
    public WindLines(CtorPrivate _, PreprocessedMaterial _material, Node root)
    {
        this._material = _material;
        this.Root = root;
    }

    public static async Task<WindLines> Create()
    {
        var material = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/wind_lines.fmat");
        var rng = new DartRandom(11L);
        float[] positions = new float[_count * 4 * 3];
        float[] normals = new float[_count * 4 * 3];
        float[] colors = new float[_count * 4 * 4];
        DartList<long> indices = new DartList<long>();
        for (long i = 0; i < _count; i++)
        {
            // En un anillo alrededor de la mirada (el centro queda libre para
            // ver al viajero), empezando delante de la cámara.
            double angle = rng.NextDouble() * 2L * System.Math.PI;
            double radius = 0.9 + rng.NextDouble() * 2.6;
            double x = System.Math.Cos(angle) * radius;
            double y = System.Math.Sin(angle) * radius * 0.7;
            const double z = 16.0;
            double seed = rng.NextDouble();
            for (long k = 0; k < 4; k++)
            {
                long v = i * 4 + k;
                positions[v * 3] = (float)(x);
                positions[v * 3 + 1] = (float)(y);
                positions[v * 3 + 2] = (float)(z);
                normals[v * 3 + 2] = (float)(-1.0);
                colors[v * 4] = (float)(seed);
                colors[v * 4 + 1] = (float)((k < 2) ? 0.0 : 1.0);
                // punta / cola
                colors[v * 4 + 2] = (float)(D.IsEven(k) ? -1.0 : 1.0);
                // lado
                colors[v * 4 + 3] = (float)(1.0);
            }
            long b = i * 4;
            indices.AddAll(DartList<long>.Of(new long[] { b, b + 1, b + 2, b + 1, b + 3, b + 2 }));
        }
        var data = MeshData.Build(positions: positions, normals: normals, colors: colors, indices: D.Wide(DartTyped.Uint32ListFromList(indices)));
        var node = new Node(name: "wind-lines", mesh: new Mesh(MeshGeometry.FromMeshData(data), material));
        node.ShadowCastingMode = ShadowCastingMode.Off;
        // Fuera del espejo del agua, como las nubes.
        node.Layers = RenderLayers.Clouds;
        return new WindLines(default(WindLines.CtorPrivate), material, node);
    }

    /// <summary>
    /// [camera] es la transformación de la cámara en el mundo (mira a +Z);
    /// [speed01] 0 a rapidez de crucero, 1 a la máxima.
    /// </summary>
    public void Update(Matrix4 camera, double time, double speed01)
    {
        Root.LocalTransform = camera;
        var forward = camera.Transform3(Vector3.Create(0.0, 0.0, 1.0)) - camera.GetTranslation();
        var right = camera.Transform3(Vector3.Create(1.0, 0.0, 0.0)) - camera.GetTranslation();
        // Solo se notan pasando cierta rapidez (y nunca de golpe).
        double strength = D.Clamp((double)((speed01 - 0.3) / 0.7), 0.0, 1.0);
        Root.Visible = strength > 0.001;
        var o1_ = _material.Parameters;
        o1_.SetFloat("time", time);
        o1_.SetFloat("strength", strength);
        o1_.SetVec3("flow", -forward.Normalized());
        o1_.SetVec3("side", right.Normalized());
    }
}
