// Traducido de features/building/data/obra_mesh.dart.
#nullable disable
namespace Worldloom.Features.Building.Data;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Una pieza que entra en la malla unida de su obra
/// (`construccion_v3.md` §10): su tipo, su máscara (huecos o lo que baja
/// un pilar), su matriz en el marco de la obra (16 números por columnas) y
/// el tinte que se hornea en el color.
/// </summary>
public partial class FusePart
{
    public readonly string Type;
    public readonly long Mask;
    /// <summary>
    /// Las uniones con paredes apiladas (`WallJoints`, §2.4 de v3): otra
    /// malla, sin la viga o la solera que se juntan.
    /// </summary>
    public readonly long Joints;
    public readonly float[] Matrix;
    public readonly double Tint;
    /// <summary>Bajo techo: sin musgo (el piso de una casa salía verde).</summary>
    public readonly bool Covered;

    public FusePart(string type, long mask, float[] matrix, double tint = 1.0, long joints = 0, bool covered = false)
    {
        this.Type = type;
        this.Mask = mask;
        this.Matrix = matrix;
        this.Tint = tint;
        this.Joints = joints;
        this.Covered = covered;
    }

    /// <summary>
    /// Con musgo (`PieceDef.stone`): va en la malla de piedra, que lleva el
    /// musgo de instancia.
    /// </summary>
    public bool Stone
    {
        get => (!Covered) && ((Pieces.Of(Type) is { } t1_ ? ((bool?)t1_.Stone) : default(bool?)) ?? false);
    }
}

/// <summary>
/// Las mallas unidas de una obra: de cerca (completas, con sombra) y de
/// lejos (las simples), partidas en piedra (con musgo) y lo demás, y en
/// trozos de a lo más [ObraMeshes.chunkVertices] vértices: cada trozo se
/// sube a la placa en su propio cuadro (corrida 16: subir 190 piezas de
/// una vez daba un cuadro de 160 ms).
/// </summary>
public partial class FusedObra
{
    public readonly DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)> Near;
    public readonly DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)> Far;

    public FusedObra(DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)> near, DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)> far)
    {
        this.Near = near;
        this.Far = far;
    }

    public MeshArraysOfMeshArrays _first(DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)> l, bool stone)
    {
        foreach ((MeshArraysOfMeshArrays Mesh, bool Stone) c in l)
        {
            if (c.Stone == stone)
            {
                return c.Mesh;
            }
        }
        return null;
    }

    /// <summary>El primer trozo de cada grupo (para las pruebas).</summary>
    public MeshArraysOfMeshArrays StoneNear
    {
        get => _first(Near, true);
    }

    public MeshArraysOfMeshArrays PlainNear
    {
        get => _first(Near, false);
    }

    public MeshArraysOfMeshArrays StoneFar
    {
        get => _first(Far, true);
    }

    public MeshArraysOfMeshArrays PlainFar
    {
        get => _first(Far, false);
    }

    public long Triangles
    {
        get => Near.Fold(0L, (long n, (MeshArraysOfMeshArrays Mesh, bool Stone) c) => n + c.Mesh.TriangleCount);
    }
}

/// <summary>
/// Une las piezas de una obra en pocas mallas (`construccion_v3.md` §10):
/// antes cada tipo de pieza era un dibujo por pase en todo el mundo y cada
/// profundidad de pilar otro; con el kit y muchas obras eso bajaba de 60
/// FPS (corrida 15). Dart puro: corre en un isolate.
/// </summary>
public static partial class ObraMeshes
{
    /// <summary>Vértices por trozo, como mucho (una pieza no se parte).</summary>
    public const long ChunkVertices = 24000;

    public static FusedObra Fuse(DartList<FusePart> parts)
    {
        var cache = new DartMap<(string, long, bool, long), MeshArraysOfMeshArrays>();
        MeshArraysOfMeshArrays meshOf(FusePart p, bool near)
        {
            bool variant = PieceMasks.Variant(p.Type, p.Mask);
            long joints = WallJoints.Trimmed.Contains(p.Type) ? p.Joints : 0L;
            bool own = variant || (joints != 0);
            (string, long, bool, long) key = (p.Type, variant ? p.Mask : 0L, near || own, joints);
            return (cache[key] ??= own ? WallHoleMeshes.Build(p.Type, variant ? p.Mask : 0L, joints: joints) : near ? PieceMeshes.Build(p.Type) : PieceMeshes.Lod(p.Type));
        }
        DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)> group(bool near)
        {
            DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)> @out = new DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)>();
            foreach (bool stone in DartList<bool>.Of(new bool[] { true, false }))
            {
                DartList<(FusePart, MeshArraysOfMeshArrays)> chunk = new DartList<(FusePart, MeshArraysOfMeshArrays)>();
                long n = 0;
                foreach (var p in parts)
                {
                    if (p.Stone != stone)
                    {
                        continue;
                    }
                    var m = meshOf(p, near: near);
                    if (n > 0 && n + m.VertexCount > ChunkVertices)
                    {
                        @out.Add((Mesh: Join(chunk), Stone: stone));
                        chunk = new DartList<(FusePart, MeshArraysOfMeshArrays)>();
                        n = 0L;
                    }
                    chunk.Add((p, m));
                    n += m.VertexCount;
                }
                if (chunk.IsNotEmpty)
                {
                    @out.Add((Mesh: Join(chunk), Stone: stone));
                }
            }
            return @out;
        }
        return new FusedObra(group(true), group(false));
    }

    /// <summary>
    /// Una aldea lejana en pocas mallas (`rendimiento.md` §10.8): los trozos
    /// de lejos de cada casa, llevados por su matriz [toTown] (casa → aldea,
    /// 16 números por columnas). La UV de lejos no se usa en las casas: su x
    /// guarda la altura sobre el pie de la casa, que el shader oscurece.
    /// </summary>
    public static DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)> JoinTown(DartList<(DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)> Far, float[] ToTown)> houses)
    {
        DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)> @out = new DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)>();
        foreach (bool stone in DartList<bool>.Of(new bool[] { true, false }))
        {
            DartList<(FusePart, MeshArraysOfMeshArrays)> chunk = new DartList<(FusePart, MeshArraysOfMeshArrays)>();
            long n = 0;
            void close()
            {
                if (chunk.IsEmpty)
                {
                    return;
                }
                var mesh = Join(chunk);
                long v = 0;
                foreach (var it2_ in chunk)
                {
                    var m = it2_.Item2;
                    for (long k = 0; k < m.VertexCount; k++, v++)
                    {
                        mesh.Uvs[v * 2] = (float)(System.Math.Max(0.0, (double)m.Positions[k * 3 + 1]));
                    }
                }
                @out.Add((Mesh: mesh, Stone: stone));
                chunk = new DartList<(FusePart, MeshArraysOfMeshArrays)>();
                n = 0L;
            }
            foreach ((DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)> Far, float[] ToTown) h in houses)
            {
                foreach ((MeshArraysOfMeshArrays Mesh, bool Stone) c in h.Far)
                {
                    if (c.Stone != stone)
                    {
                        continue;
                    }
                    if (n + c.Mesh.VertexCount > ChunkVertices)
                    {
                        close();
                    }
                    chunk.Add((new FusePart("", 0L, h.ToTown), c.Mesh));
                    n += c.Mesh.VertexCount;
                }
            }
            close();
        }
        return @out;
    }

    /// <summary>
    /// Junta las mallas [parts], cada una llevada por la matriz de su
    /// pieza y con su tinte horneado en el color.
    /// </summary>
    public static MeshArraysOfMeshArrays Join(DartList<(FusePart, MeshArraysOfMeshArrays)> parts)
    {
        long nv = 0;
        long ni = 0;
        foreach (var it3_ in parts)
        {
            var m = it3_.Item2;
            nv += m.VertexCount;
            ni += m.Indices.Length;
        }
        float[] pos = new float[nv * 3];
        float[] nor = new float[nv * 3];
        float[] col = new float[nv * 4];
        float[] uv = new float[nv * 2];
        uint[] idx = new uint[ni];
        long v = 0;
        long i = 0;
        foreach (var it4_ in parts)
        {
            var p = it4_.Item1;
            var m = it4_.Item2;
            float[] a = p.Matrix;
            long count = m.VertexCount;
            for (long k = 0; k < count; k++)
            {
                double x = (double)m.Positions[k * 3];
                double y = (double)m.Positions[k * 3 + 1];
                double z = (double)m.Positions[k * 3 + 2];
                long o = (v + k) * 3;
                pos[o] = (float)((double)a[0] * x + (double)a[4] * y + (double)a[8] * z + (double)a[12]);
                pos[o + 1] = (float)((double)a[1] * x + (double)a[5] * y + (double)a[9] * z + (double)a[13]);
                pos[o + 2] = (float)((double)a[2] * x + (double)a[6] * y + (double)a[10] * z + (double)a[14]);
                double nx = (double)m.Normals[k * 3];
                double ny = (double)m.Normals[k * 3 + 1];
                double nz = (double)m.Normals[k * 3 + 2];
                double tx = (double)a[0] * nx + (double)a[4] * ny + (double)a[8] * nz;
                double ty = (double)a[1] * nx + (double)a[5] * ny + (double)a[9] * nz;
                double tz = (double)a[2] * nx + (double)a[6] * ny + (double)a[10] * nz;
                double len = System.Math.Sqrt(tx * tx + ty * ty + tz * tz);
                double inv = (len > 1e-9) ? 1L / len : 0.0;
                nor[o] = (float)(tx * inv);
                nor[o + 1] = (float)(ty * inv);
                nor[o + 2] = (float)(tz * inv);
                long c = (v + k) * 4;
                col[c] = (float)((double)m.Colors[k * 4] * p.Tint);
                col[c + 1] = (float)((double)m.Colors[k * 4 + 1] * p.Tint);
                col[c + 2] = (float)((double)m.Colors[k * 4 + 2] * p.Tint);
                col[c + 3] = (float)((double)m.Colors[k * 4 + 3]);
                uv[(v + k) * 2] = (float)((double)m.Uvs[k * 2]);
                uv[(v + k) * 2 + 1] = (float)((double)m.Uvs[k * 2 + 1]);
            }
            for (long k = 0; k < m.Indices.Length; k++)
            {
                idx[i + k] = (uint)((long)m.Indices[k] + v);
            }
            v += count;
            i += m.Indices.Length;
        }
        return new MeshArraysOfMeshArrays(pos, nor, col, uv, idx);
    }
}
