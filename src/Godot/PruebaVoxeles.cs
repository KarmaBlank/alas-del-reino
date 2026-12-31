using System.Linq;
using Godot;
using FastNoiseLite = Worldloom.Engine.Noise.FastNoiseLite;
using Worldloom.Engine.Noise;
using Worldloom.Features.Digging.Data;
using Worldloom.Features.Digging.Domain;
using Worldloom.Features.Planet.Domain;
using V3 = Worldloom.Engine.VectorMath.Vector3;

namespace Worldloom;

/// <summary>
/// `--prueba-voxeles` (`cuevas_v2.md` §15.8): arma de verdad las secciones de
/// una cueva con boca, dice en qué se va el tiempo del procesador y calcula el
/// mismo ruido en la tarjeta gráfica, para comparar tiempo y resultado. No toca
/// el juego: imprime líneas VOXELES y termina.
/// </summary>
public static class PruebaVoxeles
{
    static double Ms(long from) => System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds;
    static long Now => System.Diagnostics.Stopwatch.GetTimestamp();

    public static void Run()
    {
        var config = new PlanetConfig(seed: 42L);
        var land = DigBase.Of(config);
        var field = CaveV3SwitchLib.CaveFieldOf(config, land);
        double sea = config.Radius;
        var start = PracticeSite.StartOf(new TerrainSampler(config));
        var on = start * (sea / start.Length);
        Grotto cave = null!;
        long ci = (long)System.Math.Floor(on.X / 90), cj = (long)System.Math.Floor(on.Y / 90), ck = (long)System.Math.Floor(on.Z / 90);
        for (int far = 0; cave is null && far <= 12; far++)
            for (int a = -far; a <= far; a++) for (int b = -far; b <= far; b++) for (int d = -far; d <= far; d++)
                if (System.Math.Max(System.Math.Abs(a), System.Math.Max(System.Math.Abs(b), System.Math.Abs(d))) == far && field.EntranceSite(ci + a, cj + b, ck + d) is { } site && field.GrottoOf(site) is { Wet: true } g) cave ??= g;
        var keys = new System.Collections.Generic.HashSet<long>();
        void add(V3 p)
        {
            var (face, u, v) = VoxelGrid.FaceUv(p.Normalized());
            keys.Add(VoxelGrid.SectionKey(VoxelGrid.ChunkAtUv(face, u, v), (long)System.Math.Floor((p.Length - sea) / (VoxelGrid.Layer * VoxelGrid.SectionLayers))));
        }
        foreach (var p in cave.Path) add(p);
        var up = cave.Cavern.Normalized();
        var (e, n) = CavernDecor.Axes(up);
        for (double x = -24; x <= 24; x += 3) for (double y = -24; y <= 24; y += 3) for (double h = -1; h <= 14; h += 5) add(cave.Cavern + (e * x) + (n * y) + (up * h));
        var all = keys.ToArray();
        var none = new Worldloom.Dart.DartList<DigOp>();
        for (int i = 0; i < 80; i++) DigChunkMesherLib.BuildDigSection(land, field, all[i % all.Length], none, 15L);
        var parts = new double[5];
        int many = 0;
        foreach (long k in all)
        {
            var m = DigChunkMesherLib.BuildDigSection(land, field, k, none, 15L);
            if (m.Indices.Length == 0) continue;
            many++;
            for (int i = 0; i < 5; i++) parts[i] += DigChunkMesherLib.Stages[i];
        }
        GD.Print($"VOXELES procesador, por sección con pared ({many} de {all.Length}): suelo {parts[0] / many:0.00} ms, ruido de cuevas {parts[1] / many:0.00}, densidad {parts[2] / many:0.00}, malla {parts[3] / many:0.00}, luz horneada {parts[4] / many:0.00}, total {parts.Sum() / many:0.00}");

        // El mismo ruido, en la gráfica: secciones de 7 × 7 × 19 puntos.
        const int Ni = 7, Nj = 7, Nk = 19, Points = Ni * Nj * Nk;
        var rd = RenderingServer.CreateLocalRenderingDevice();
        long t0 = Now;
        using var source = new RDShaderSource { Language = RenderingDevice.ShaderLanguage.Glsl, SourceCompute = Code(field, sea) };
        var spirv = rd.ShaderCompileSpirVFromSource(source);
        if (spirv.CompileErrorCompute != "") { GD.Print("VOXELES error " + spirv.CompileErrorCompute); return; }
        var shader = rd.ShaderCreateFromSpirV(spirv);
        var pipe = rd.ComputePipelineCreate(shader);
        GD.Print($"VOXELES compilar el cálculo: {Ms(t0):0} ms");
        var grads = FastNoiseLiteLib._gradients3D.Select(x => (float)x).ToArray();
        foreach (int batch in new[] { 1, 8, 32, 128 })
        {
            var at = new int[batch * 4];
            for (int s = 0; s < batch; s++)
            {
                long key = all[s % all.Length], chunk = VoxelGrid.ChunkOfSection(key);
                var d = VoxelGrid.Direction(VoxelGrid.FaceOfChunk(chunk), VoxelGrid.Edge(VoxelGrid.CiOf(chunk) * 16), VoxelGrid.Edge(VoxelGrid.CjOf(chunk) * 16)) * (sea + VoxelGrid.SectionIndex(key) * 64 * VoxelGrid.Layer);
                (at[s * 4], at[s * 4 + 1], at[s * 4 + 2]) = ((int)(d.X / CaveField.Step), (int)(d.Y / CaveField.Step), (int)(d.Z / CaveField.Step));
            }
            Rid buffer(System.Array a, int bytes) { var b = new byte[bytes]; System.Buffer.BlockCopy(a, 0, b, 0, bytes); return rd.StorageBufferCreate((uint)bytes, b); }
            int size = batch * Points * 12 * 4;
            var o = buffer(at, at.Length * 4); var g = buffer(grads, grads.Length * 4); var outs = rd.StorageBufferCreate((uint)size);
            RDUniform u(int b, Rid id) { var x = new RDUniform { Binding = b, UniformType = RenderingDevice.UniformType.StorageBuffer }; x.AddId(id); return x; }
            var set = rd.UniformSetCreate(new Godot.Collections.Array<RDUniform> { u(0, o), u(1, g), u(2, outs) }, shader, 0);
            var times = new System.Collections.Generic.List<(double, double)>();
            byte[] back = null!;
            for (int turn = 0; turn < 30; turn++)
            {
                t0 = Now;
                long list = rd.ComputeListBegin();
                rd.ComputeListBindComputePipeline(list, pipe);
                rd.ComputeListBindUniformSet(list, set, 0);
                rd.ComputeListDispatch(list, (Points + 63) / 64, (uint)batch, 1);
                rd.ComputeListEnd();
                rd.Submit(); rd.Sync();
                double ran = Ms(t0);
                back = rd.BufferGetData(outs);
                times.Add((ran, Ms(t0)));
            }
            times.Sort();
            var gpu = new float[size / 4]; System.Buffer.BlockCopy(back, 0, gpu, 0, size);
            var cpu = new double[batch * Points * 12];
            t0 = Now;
            for (int s = 0; s < batch; s++) for (int k = 0; k < Nk; k++) for (int j = 0; j < Nj; j++) for (int i = 0; i < Ni; i++)
                field.Sample((at[s * 4] + i) * CaveField.Step, (at[s * 4 + 1] + j) * CaveField.Step, (at[s * 4 + 2] + k) * CaveField.Step, cpu, (((s * Nk + k) * Nj + j) * Ni + i) * 12);
            double slow = Ms(t0), worst = 0, sum = 0;
            for (int i = 0; i < cpu.Length; i++) { double q = System.Math.Abs(cpu[i] - gpu[i]); worst = System.Math.Max(worst, q); sum += q; }
            GD.Print($"VOXELES ruido de {batch} secciones: procesador (un hilo) {slow:0.00} ms; gráfica {times[15].Item1:0.00} ms y con la vuelta a memoria {times[15].Item2:0.00} ms; diferencia media {sum / cpu.Length:0.0000000}, peor {worst:0.000000}");
        }
    }

    static string F(double x) => x.ToString("R", System.Globalization.CultureInfo.InvariantCulture) is var s && s.Contains('.') || s.Contains('E') ? s : s + ".0";

    static string Code(CaveField f, double sea)
    {
        string N(FastNoiseLite q, string p) => $"one({q.Seed}, turn(({p}) * {F(q.Frequency)}))";
        return $$"""
        #version 450
        layout(local_size_x = 64) in;
        layout(set = 0, binding = 0, std430) readonly buffer A { ivec4 at[]; };
        layout(set = 0, binding = 1, std430) readonly buffer B { float grad[]; };
        layout(set = 0, binding = 2, std430) writeonly buffer C { float result[]; };
        const ivec3 P = ivec3(501125321, 1136930381, 1720413743);
        vec3 turn(vec3 p) { return (p.x + p.y + p.z) * (2.0 / 3.0) - p; }
        float side(int seed, ivec3 c, vec3 d) {
            int h = (seed ^ c.x ^ c.y ^ c.z) * 0x27d4eb2d;
            h ^= h >> 15; h &= 252;
            return dot(d, vec3(grad[h], grad[h | 1], grad[h | 2]));
        }
        float one(int seed, vec3 p) {
            vec3 w = sign(p) * floor(abs(p) + 0.5);
            ivec3 c = ivec3(w); vec3 d = p - w;
            ivec3 s = ivec3(-1.0 - d) | 1;
            vec3 a0 = vec3(s) * -d;
            c *= P;
            float v = 0.0, a = 0.6 - dot(d, d);
            for (int l = 0; ; l++) {
                if (a > 0.0) v += a * a * a * a * side(seed, c, d);
                ivec3 e = (a0.x >= a0.y && a0.x >= a0.z) ? ivec3(1, 0, 0) : (a0.y > a0.x && a0.y >= a0.z) ? ivec3(0, 1, 0) : ivec3(0, 0, 1);
                float b = a + 2.0 * dot(a0, vec3(e));
                if (b > 1.0) { b -= 1.0; v += b * b * b * b * side(seed, c - s * e * P, d + vec3(s * e)); }
                if (l == 1) break;
                a0 = 0.5 - a0; d = vec3(s) * a0;
                a += 0.75 - a0.x - a0.y - a0.z;
                c += (s >> 1) & P; s = -s; seed = ~seed;
            }
            return v * 32.69428253173828125;
        }
        void main() {
            int i = int(gl_GlobalInvocationID.x), s = int(gl_GlobalInvocationID.y);
            if (i >= 931) return;
            vec3 p = vec3(at[s].xyz + ivec3(i % 7, (i / 7) % 7, i / 49)) * {{F(CaveField.Step)}};
            const float sea = {{F(sea)}};
            float len = length(p); vec3 u = p / len; float h = len - sea;
            vec3 w = p + {{F(CaveField.WarpAmp)}} * vec3({{N(f._warpX, "p")}}, {{N(f._warpY, "p")}}, {{N(f._warpZ, "p")}});
            float wl = length(w); vec3 v = w / wl; float wh = wl - sea;
            vec3 c = turn(v * (sea + wh * {{F(CaveField.CheeseSquash)}}) * {{F(f._cheese.Frequency)}}), sp = v * (sea + wh * {{F(CaveField.SpaghettiSquash)}});
            int o = (s * 931 + i) * 12;
            result[o] = {{F(f._cheese._fractalBounding)}} * (one({{f._cheese.Seed}}, c) + {{F(f._cheese._gain)}} * one({{f._cheese.Seed + 1}}, c * 2.0));
            result[o + 1] = {{N(f._region, "p")}};
            result[o + 2] = {{N(f._spA, "sp")}};
            result[o + 3] = {{N(f._spB, "sp")}};
            result[o + 4] = {{N(f._spW, "p")}};
            result[o + 5] = {{N(f._noA, "p")}};
            result[o + 6] = {{N(f._noB, "p")}};
            result[o + 7] = {{N(f._noGate, "p")}};
            result[o + 8] = {{N(f._rough, "p")}};
            result[o + 9] = {{N(f._layer, $"u * (sea + h * {F(CaveField.LayerSquash)})")}};
            result[o + 10] = {{N(f._pillar, $"u * (sea + h * {F(CaveField.PillarSquash)})")}};
            result[o + 11] = {{N(f._pillarGate, "p")}};
        }
        """;
    }
}
