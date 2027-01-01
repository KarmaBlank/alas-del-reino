// Traducido de features/planet/data/ocean_builder.dart.
#nullable disable
namespace Worldloom.Features.Planet.Data;


/// <summary>La malla del mar. Las olas y su detalle los pone el material del agua.</summary>
public partial class OceanArrays
{
    public readonly float[] Positions;
    public readonly float[] Normals;
    public readonly uint[] Indices;

    public OceanArrays(float[] positions, float[] normals, uint[] indices)
    {
        this.Positions = positions;
        this.Normals = normals;
        this.Indices = indices;
    }
}
public static partial class OceanBuilderLib
{

    /// <summary>
    /// El mar como un "casquete" de la esfera centrado bajo la cámara.
    ///
    /// Los anillos están apretados en el centro (bajo el jugador, donde se ven
    /// las olas de cerca) y se abren hacia el horizonte. La malla viaja con la
    /// cámara, así que con pocos vértices el mar siempre tiene detalle donde
    /// importa, en un planeta de cualquier tamaño.
    ///
    /// Coordenadas locales: el centro del casquete es el origen y +Y apunta
    /// hacia afuera del planeta (el polo del casquete está en (0, 0, 0) y el
    /// centro del planeta en (0, -[radius], 0)).
    ///
    /// [firstStep] es la separación (en unidades del mundo) entre los primeros
    /// anillos; [maxAngle] es hasta qué ángulo desde el polo llega (1,75 rad
    /// cubre todo lo que se ve desde órbita).
    /// </summary>
    public static OceanArrays BuildOceanCap(double radius, long rings = 160, long segments = 128, double firstStep = 0.3, double maxAngle = 1.75)
    {
        // Distancia del anillo i: s(i) = a·(e^(b·i) − 1), con s'(0) = firstStep y
        // s(rings) = el arco total. Se busca b por bisección.
        double arc = maxAngle * radius;
        double lo = 1e-6;
        double hi = 1.0;
        for (long it = 0; it < 80; it++)
        {
            double b2 = (lo + hi) / 2L;
            double total = (firstStep / b2) * (System.Math.Exp(b2 * rings) - 1L);
            if (total > arc)
            {
                hi = b2;
            }
            else
            {
                lo = b2;
            }
        }
        double b = (lo + hi) / 2L;
        double a = firstStep / b;
        long count = (rings + 1) * segments;
        float[] positions = new float[count * 3];
        float[] normals = new float[count * 3];
        for (long i = 0; i <= rings; i++)
        {
            double theta = (a * (System.Math.Exp(b * i) - 1L)) / radius;
            double st = System.Math.Sin(theta);
            double ct = System.Math.Cos(theta);
            for (long j = 0; j < segments; j++)
            {
                double phi = (2L * System.Math.PI * j) / segments;
                double nx = st * System.Math.Cos(phi);
                double ny = ct;
                double nz = st * System.Math.Sin(phi);
                long v = (i * segments + j) * 3;
                positions[v] = (float)(nx * radius);
                positions[v + 1] = (float)(ny * radius - radius);
                positions[v + 2] = (float)(nz * radius);
                normals[v] = (float)(nx);
                normals[v + 1] = (float)(ny);
                normals[v + 2] = (float)(nz);
            }
        }
        uint[] indices = new uint[rings * segments * 6];
        long k = 0;
        // De afuera hacia adentro: el agua es transparente y no escribe
        // profundidad, así que manda el orden. Al revés, el horizonte se pintaba
        // encima de las olas cercanas más altas que el ojo (`water.md` §19).
        for (long i = rings - 1; i >= 0; i--)
        {
            for (long j = 0; j < segments; j++)
            {
                long j1 = D.Mod((j + 1), segments);
                long v00 = i * segments + j;
                long v01 = i * segments + j1;
                long v10 = (i + 1) * segments + j;
                long v11 = (i + 1) * segments + j1;
                indices[k++] = (uint)(v00);
                indices[k++] = (uint)(v01);
                indices[k++] = (uint)(v10);
                indices[k++] = (uint)(v01);
                indices[k++] = (uint)(v11);
                indices[k++] = (uint)(v10);
            }
        }
        return new OceanArrays(positions: positions, normals: normals, indices: indices);
    }

    /// <summary>
    /// Cuánto oleaje lleva cada vértice del casquete del mar puesto en
    /// [frame] (columnas de una Matrix4: el casquete en el mundo). Ver
    /// [TerrainSampler.swell]: 1 en mar abierto, 0 en lagos.
    /// </summary>
    public static float[] OceanSwell(TerrainSampler sampler, float[] positions, DartList<double> frame, double farCut = 1500.0)
    {
        long count = D.DivInt(positions.Length, 3);
        float[] @out = new float[count];
        for (long i = 0; i < count; i++)
        {
            double lx = (double)positions[i * 3];
            double ly = (double)positions[i * 3 + 1];
            double lz = (double)positions[i * 3 + 2];
            // Muy lejos (más de [farCut] del centro) las olas no se distinguen: no
            // vale la pena preguntarle al terreno.
            if (lx * lx + lz * lz > farCut * farCut)
            {
                @out[i] = (float)(1.0);
                continue;
            }
            double wx = frame[0] * lx + frame[4] * ly + frame[8] * lz + frame[12];
            double wy = frame[1] * lx + frame[5] * ly + frame[9] * lz + frame[13];
            double wz = frame[2] * lx + frame[6] * ly + frame[10] * lz + frame[14];
            double len = System.Math.Sqrt(wx * wx + wy * wy + wz * wz);
            @out[i] = (float)(sampler.Swell(wx / len, wy / len, wz / len));
        }
        return @out;
    }

    /// <summary>
    /// Profundidad del fondo bajo cada vértice del casquete (en u, como mucho
    /// [maxDepth]; negativa en tierra, hasta −[maxDepth]: el agua no se dibuja
    /// bajo tierra, `water.md` §16). El agua toma de aquí su color (turquesa en lo
    /// bajo, azul hondo en lo hondo): leída del búfer de profundidad, cambiaba
    /// de golpe cuando el terreno sumergido cambiaba de detalle y se veían
    /// manchas oscuras que se prendían y apagaban.
    /// </summary>
    public static float[] OceanFloorDepth(TerrainSampler sampler, float[] positions, DartList<double> frame, double maxDepth = 60.0)
    {
        long count = D.DivInt(positions.Length, 3);
        float[] @out = new float[count];
        for (long i = 0; i < count; i++)
        {
            double lx = (double)positions[i * 3];
            double ly = (double)positions[i * 3 + 1];
            double lz = (double)positions[i * 3 + 2];
            double wx = frame[0] * lx + frame[4] * ly + frame[8] * lz + frame[12];
            double wy = frame[1] * lx + frame[5] * ly + frame[9] * lz + frame[13];
            double wz = frame[2] * lx + frame[6] * ly + frame[10] * lz + frame[14];
            double len = System.Math.Sqrt(wx * wx + wy * wy + wz * wz);
            double e = sampler.Elevation(wx / len, wy / len, wz / len);
            @out[i] = (float)(D.Clamp((double)((-e) * sampler.Config.MaxElevation), -maxDepth, maxDepth));
        }
        return @out;
    }

    /// <summary>
    /// Lo que la malla mostraba en [was] donde ahora cae cada vértice (`water.md` §25): al
    /// recentrarse, el fondo y el oleaje entre vértices cambian, y la orilla saltaba de
    /// golpe. Con esto el cambio se funde. [segments] es la cuenta de [BuildOceanCap].
    /// </summary>
    public static float[] Carried(float[] positions, float[] values, DartList<double> was, DartList<double> now, long segments = 128)
    {
        int count = positions.Length / 3, per = (int)segments, rings = count / per;
        var reach = new double[rings];
        for (int i = 0; i < rings; i++)
        {
            double x = positions[i * per * 3], z = positions[i * per * 3 + 2];
            reach[i] = System.Math.Sqrt(x * x + z * z);
            // Pasado el cuarto de vuelta los anillos vuelven a cerrarse: hasta ahí.
            if (i > 0 && reach[i] <= reach[i - 1]) { rings = i; break; }
        }
        var f = new double[16]; var g = new double[16];
        for (int i = 0; i < 16; i++) (f[i], g[i]) = (now[i], was[i]);
        var @out = new float[count];
        for (int i = 0; i < count; i++)
        {
            double lx = positions[i * 3], ly = positions[i * 3 + 1], lz = positions[i * 3 + 2];
            double wx = f[0] * lx + f[4] * ly + f[8] * lz + f[12] - g[12], wy = f[1] * lx + f[5] * ly + f[9] * lz + f[13] - g[13], wz = f[2] * lx + f[6] * ly + f[10] * lz + f[14] - g[14];
            double x = wx * g[0] + wy * g[1] + wz * g[2], z = wx * g[8] + wy * g[9] + wz * g[10], d = System.Math.Sqrt(x * x + z * z);
            int at = System.Array.BinarySearch(reach, 0, rings, d);
            if (at < 0) at = ~at - 1;
            // Muy lejos no se distingue, y los anillos se doblan: lo de ese vértice.
            if (at < 0 || at >= rings - 1 || d > 2000) { @out[i] = values[i]; continue; }
            double k = (d - reach[at]) / (reach[at + 1] - reach[at]), turn = System.Math.Atan2(z, x) / (2 * System.Math.PI) * per;
            if (turn < 0) turn += per;
            int a = (int)turn % per, b = (a + 1) % per;
            double q = turn - System.Math.Floor(turn);
            double near = values[at * per + a] * (1 - q) + values[at * per + b] * q, far = values[(at + 1) * per + a] * (1 - q) + values[(at + 1) * per + b] * q;
            @out[i] = (float)(near * (1 - k) + far * k);
        }
        return @out;
    }

    /// <summary>
    /// Distancia sobre la superficie (arco) desde el centro del casquete hasta
    /// el vértice con agua ([seabed] &gt; 0) más cercano; infinito si no hay
    /// agua. Sirve para no capturar el reflejo tierra adentro.
    /// </summary>
    public static double NearestWaterArc(float[] positions, float[] seabed, double radius)
    {
        double best = DartDouble.Infinity;
        for (long i = 0; i < seabed.Length; i++)
        {
            if ((double)seabed[i] <= 0L)
            {
                continue;
            }
            // Local: y = R·cos(θ) − R.
            double ny = D.Clamp((double)(((double)positions[i * 3 + 1] + radius) / radius), -1.0, 1.0);
            double arc = System.Math.Acos(ny) * radius;
            if (arc < best)
            {
                best = arc;
            }
        }
        return best;
    }
}
