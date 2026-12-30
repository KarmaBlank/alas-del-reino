#nullable disable
using System.Linq;
namespace Worldloom.Pruebas;
using Worldloom.Features.Creatures.Data;
using Worldloom.Features.Creatures.Domain;
using Worldloom.Features.Creatures.Domain.Body;
using Worldloom.Features.Wildlife.Domain;

/// <summary>
/// Uniones del cuerpo de esqueleto (`fauna_por_planeta.md` §8.6): la malla se
/// separa en sus partes sueltas, se posa como la posa la placa y se mira si
/// cada una sigue metida en la que tocaba en reposo.
/// </summary>
public sealed class Uniones
{
    /// <summary>Una parte: sus vértices (de a tres, triángulos) en la malla.</summary>
    public sealed class Parte { public int[] V; public string Name; public double[] Lo = new double[3], Hi = new double[3]; }

    /// <summary>Lo que tocaba en reposo: [A] tenía [Rest] de sus vértices dentro de [B].</summary>
    public sealed record Enlace(Parte A, Parte B, int[] Dentro);

    public readonly CreatureMesh Mesh;
    public readonly List<Parte> Partes = [];
    public readonly List<Enlace> Enlaces = [];
    readonly double[] _local, _at;
    readonly long[] _joint;
    readonly (int J, double W, double X, double Y, double Z)[][] _links;

    public Uniones(CreatureGenome genome)
    {
        Mesh = new CreatureMesh(genome);
        var p = Mesh.Main.Positions; _joint = [.. Mesh.Main.JointOfVertex]; var n = _joint.Length;
        _local = new double[n * 3]; _at = new double[n * 3];
        var rest = Mesh.RestFrames;
        double Local(int v, int j, int k)
        {
            var o = j * 12; double dx = p[v * 3] - rest[o], dy = p[v * 3 + 1] - rest[o + 1], dz = p[v * 3 + 2] - rest[o + 2];
            double ax = rest[o + 3 + k * 3], ay = rest[o + 4 + k * 3], az = rest[o + 5 + k * 3];
            return (dx * ax + dy * ay + dz * az) / (ax * ax + ay * ay + az * az);
        }
        // Un punto de la piel sigue hasta a cuatro huesos (`criaturas.md` §4.6.1).
        _links = new (int, double, double, double, double)[n][];
        for (var v = 0; v < n; v++)
        {
            for (var k = 0; k < 3; k++) _local[v * 3 + k] = Local(v, (int)_joint[v], k);
            (int J, float W)[] bones = Mesh.Main.Mixes.TryGetValue(v, out var m) ? [(m.A, m.Wa), (m.B, m.Wb), (m.C, m.Wc), (m.D, m.Wd)] : [((int)_joint[v], 1f)];
            _links[v] = System.Array.ConvertAll(System.Array.FindAll(bones, b => b.W > 0), b => (b.J, (double)b.W, Local(v, b.J, 0), Local(v, b.J, 1), Local(v, b.J, 2)));
        }
        // Partes: triángulos que comparten puntos.
        var id = new Dictionary<(long, long, long), int>(); var up = new List<int>(); var of = new int[n];
        int Find(int x) { while (up[x] != x) x = up[x] = up[up[x]]; return x; }
        for (var v = 0; v < n; v++)
        {
            var key = ((long)System.Math.Round(p[v * 3] * 1e7), (long)System.Math.Round(p[v * 3 + 1] * 1e7), (long)System.Math.Round(p[v * 3 + 2] * 1e7));
            if (!id.TryGetValue(key, out var i)) { i = id[key] = up.Count; up.Add(i); }
            of[v] = i;
            if (v % 3 != 0) up[Find(of[v])] = Find(of[v - 1]);
        }
        foreach (var g in Enumerable.Range(0, n).GroupBy(v => Find(of[v])))
        {
            var vs = g.ToArray(); if (vs.Length < 24) continue; // Pintura plana (boca, vetas, uñas): no es una pieza cerrada.
            var j = Mesh.Body.Joints[_joint[vs.GroupBy(v => _joint[v]).OrderByDescending(x => x.Count()).First().First()]];
// Hojas abiertas (los ojos al ras de la piel): no son piezas cerradas.
            var edges = new Dictionary<(int, int), int>();
            for (var t = 0; t < vs.Length; t += 3)
                for (var e = 0; e < 3; e++) { int a = of[vs[t + e]], b = of[vs[t + (e + 1) % 3]]; var key = a < b ? (a, b) : (b, a); edges[key] = edges.GetValueOrDefault(key) + 1; }
            if (edges.Values.Count(c => c == 1) * 12 > vs.Length) continue;
            Partes.Add(new Parte { V = vs, Name = $"{j.Kind.EnumName}{j.Chain}.{j.Index}/{vs.Length / 3}" });
        }
        Partes.Sort((a, b) => b.V.Length.CompareTo(a.V.Length));
        Pose(rest);
        foreach (var a in Partes) foreach (var b in Partes)
        {
            if (a == b) continue;
            var inside = Inside(a, b);
            if (inside.Length > 0) Enlaces.Add(new Enlace(a, b, inside));
        }
    }

    public void Pose(double[] f)
    {
        for (var v = 0; v < _joint.Length; v++)
        {
            for (var c = 0; c < 3; c++)
            {
                double at = 0;
                foreach (var b in _links[v]) { var o = b.J * 12; at += b.W * (f[o + c] + f[o + 3 + c] * b.X + f[o + 6 + c] * b.Y + f[o + 9 + c] * b.Z); }
                _at[v * 3 + c] = at;
            }
        }
        foreach (var q in Partes) for (var c = 0; c < 3; c++) { q.Lo[c] = q.V.Min(v => _at[v * 3 + c]); q.Hi[c] = q.V.Max(v => _at[v * 3 + c]); }
    }

    /// <summary>Los puntos de la boca de arriba del muslo, posados.</summary>
    public List<Vector3> Raiz(Parte q) { var top = q.V.Max(v => _local[v * 3 + 1]); return [.. Enumerable.Where(q.V, v => _local[v * 3 + 1] > top - 0.35 * Mesh.Genome.LegRadius).Select(v => Vector3.Create(System.Math.Round(_at[v * 3], 5), System.Math.Round(_at[v * 3 + 1], 5), System.Math.Round(_at[v * 3 + 2], 5))).DistinctBy(p => (p.X, p.Y, p.Z))]; }

    public int[] Inside(Parte a, Parte b) => System.Array.FindAll(a.V, v => In(v, b));

    /// <summary>Lo que queda dentro de lo que tocaba dentro en reposo (0–1).</summary>
    public double Queda(Enlace e) => (double)e.Dentro.Count(v => In(v, e.B)) / e.Dentro.Length;

    /// <summary>Partes que en reposo no tocan a nadie.</summary>
    public IEnumerable<Parte> Sueltas => Partes.FindAll(q => !Enlaces.Exists(e => e.A == q || e.B == q));

    /// <summary>
    /// Partes que ya no llegan al torso (la más grande) por ninguna unión viva:
    /// ahí hay un hueco.
    /// </summary>
    public List<Parte> Huecos()
    {
        var on = new HashSet<Parte> { Partes[0] }; var live = Enlaces.FindAll(e => System.Array.Exists(e.Dentro, v => In(v, e.B)) || Cruza(e.A, e.B) || Cruza(e.B, e.A)); var grew = true;
        while (grew) { grew = false; foreach (var e in live) if (on.Contains(e.A) != on.Contains(e.B)) { on.Add(e.A); on.Add(e.B); grew = true; } }
        var loose = Sueltas.ToHashSet();
        return Partes.FindAll(q => !on.Contains(q) && !loose.Contains(q));
    }

    /// <summary>
    /// Algún punto de las aristas de [a] dentro de [b]. No bastan los
    /// vértices: la boca de un muslo puede ser más ancha que el anca que tapa.
    /// </summary>
    bool Cruza(Parte a, Parte b)
    {
        for (var c = 0; c < 3; c++) if (a.Lo[c] > b.Hi[c] || a.Hi[c] < b.Lo[c]) return false;
        for (var t = 0; t < a.V.Length; t += 3) for (var k = 0; k < 3; k++)
        {
            int i = a.V[t + k] * 3, j = a.V[t + (k + 1) % 3] * 3;
            for (var s = 0; s < 4; s++) { var w = s / 4.0; if (In(_at[i] + (_at[j] - _at[i]) * w, _at[i + 1] + (_at[j + 1] - _at[i + 1]) * w, _at[i + 2] + (_at[j + 2] - _at[i + 2]) * w, b)) return true; }
        }
        return false;
    }

    /// <summary>Dentro de una parte cerrada: el rayo cruza su piel un número impar de veces.</summary>
    bool In(int v, Parte b) => In(_at[v * 3], _at[v * 3 + 1], _at[v * 3 + 2], b);

    bool In(double x, double y, double z, Parte b)
    {
        if (x < b.Lo[0] || x > b.Hi[0] || y < b.Lo[1] || y > b.Hi[1] || z < b.Lo[2] || z > b.Hi[2]) return false;
        double w = 0;
        for (var t = 0; t < b.V.Length; t += 3)
        {
            int i = b.V[t] * 3, j = b.V[t + 1] * 3, k = b.V[t + 2] * 3;
            double ax = _at[i] - x, ay = _at[i + 1] - y, az = _at[i + 2] - z, bx = _at[j] - x, by = _at[j + 1] - y, bz = _at[j + 2] - z, cx = _at[k] - x, cy = _at[k + 1] - y, cz = _at[k + 2] - z;
            double la = System.Math.Sqrt(ax * ax + ay * ay + az * az), lb = System.Math.Sqrt(bx * bx + by * by + bz * bz), lc = System.Math.Sqrt(cx * cx + cy * cy + cz * cz);
            double det = ax * (by * cz - bz * cy) + ay * (bz * cx - bx * cz) + az * (bx * cy - by * cx);
            w += 2 * System.Math.Atan2(det, la * lb * lc + (ax * bx + ay * by + az * bz) * lc + (bx * cx + by * cy + bz * cz) * la + (cx * ax + cy * ay + cz * az) * lb);
        }
        return System.Math.Abs(w) > 2 * System.Math.PI; // Ángulo sólido: 4π dentro, 0 fuera.
    }
}

/// <summary>`Pruebas --uniones`: huecos entre partes de cada especie, quieta, andando, corriendo y girando.</summary>
public static class RevisionUniones
{
    const double R = 200;
    static readonly Vector3 Up = Vector3.Create(0.0, 1.0, 0.0);

    /// <summary>Las diez de caza y granja y todas las del códice.</summary>
    public static IEnumerable<(string Name, CreatureGenome G, double Run)> Todas()
    {
        foreach (var d in RevisionAnimales.Todos) yield return (d.Name, CreatureGenome.Create(FaunaSpecies.Of(d.Kind), FaunaSpecies.MeshSeed), d.FleeSpeed);
        foreach (var sp in CreatureFamilyLib.CodexSpecies) yield return ($"{sp.Number} {sp.Name}", CreatureGenome.Create(sp, 1L), 3.0);
    }

    /// <summary>Lo peor de cada movimiento: qué parte se soltó y la unión que más se salió.</summary>
    public static List<(string Move, string Part, int Count)> Mide(CreatureGenome genome, double run, int every = 6)
    {
        var u = new Uniones(genome); var bad = new List<(string, string, int)>();
        foreach (var move in new[] { "quieta", "comiendo", "andando", "corriendo", "girando", "arranque" })
        {
            var body = new CreatureBody(genome, position: Up * R, heading: Vector3.Create(0.0, 0.0, 1.0), ground: new LocalGround(point: Up * R, normal: Up)); var count = new Dictionary<string, int>();
            if (move == "comiendo") body.Gesture = BodyGesture.Eat;
            for (var i = 0; i < 180; i++)
            {
                var v = move is "quieta" or "comiendo" ? 0 : move == "andando" ? run * 0.25 : move == "arranque" && i < 60 ? 0 : run; var a = move == "girando" ? i / 60.0 * 2 : 0;
                body.DesiredVelocity.SetValues(System.Math.Sin(a) * v, 0.0, System.Math.Cos(a) * v); body.Step(1.0 / 60); body.Ground.Point.SetValues(body.Center.X, R, body.Center.Z);
                if (i < 30 || i % every != 0) continue;
                u.Pose(body.Frames); foreach (var q in u.Huecos()) count[q.Name] = count.GetValueOrDefault(q.Name) + 1;
            }
            foreach (var (k, c) in count) bad.Add((move, k, c));
        }
        return bad;
    }

    /// <summary>Lo mismo en el dibujo simple: cada pieza sigue tocando a las demás.</summary>
    public static List<string> Simple(AnimalDef def)
    {
        var parts = AnimalRig.Parts[def.Kind]; var pose = new DartList<PartPose>(); for (var i = 0; i < parts.Length; i++) pose.Add(new PartPose());
        HashSet<int> Loose(double speed, double gait, double head, double sleep, double t)
        {
            AnimalRig.Pose(def, len: def.Length, speed: speed, gait: gait, headDown: head, alertness: 0.0, t: t, @out: pose, sleep: sleep);
            var on = new HashSet<int> { Enumerable.Range(0, (int)parts.Length).First(i => parts[i].Role == PartRole.Body) }; var grew = true;
            while (grew) { grew = false; for (var i = 0; i < parts.Length; i++) if (!on.Contains(i) && Enumerable.Any(on, j => Touch(pose[i], pose[j]) || Touch(pose[j], pose[i]))) { on.Add(i); grew = true; } }
            return [.. Enumerable.Where(Enumerable.Range(0, (int)parts.Length), i => !on.Contains(i))];
        }
        var rest = Loose(0, 0, 0, 0, 0); var bad = new HashSet<string>();
        if (rest.Count > 0) bad.Add($"en reposo {string.Join(",", rest.Select(i => parts[i].Role.EnumName))}");
        foreach (var (name, v, head, sleep) in new[] { ("quieto", 0.0, 0.0, 0.0), ("comiendo", 0.0, 1.0, 0.0), ("andando", def.WalkSpeed, 0.0, 0.0), ("huyendo", def.FleeSpeed, 0.0, 0.0), ("dormido", 0.0, 0.0, 1.0) })
            for (var i = 0; i < 24; i++) foreach (var q in Loose(v, i / 24.0, head, sleep, i * 0.4)) if (!rest.Contains(q)) bad.Add($"{name} {parts[q].Role.EnumName}{q}");
        return [.. bad];
    }

    /// <summary>Si algún punto de la piel de [a] cae dentro de [b].</summary>
    static bool Touch(PartPose a, PartPose b)
    {
        for (var i = 0; i < 26; i++) for (var k = 0; k < 16; k++)
        {
            double la = System.Math.PI * i / 25, lo = System.Math.PI * k / 8, x = System.Math.Sin(la) * System.Math.Cos(lo) * a.Sx, y = System.Math.Cos(la) * a.Sy, z = System.Math.Sin(la) * System.Math.Sin(lo) * a.Sz;
            (x, y) = (x * System.Math.Cos(a.Roll) - y * System.Math.Sin(a.Roll), x * System.Math.Sin(a.Roll) + y * System.Math.Cos(a.Roll));
            (y, z) = (y * System.Math.Cos(a.Pitch) - z * System.Math.Sin(a.Pitch), y * System.Math.Sin(a.Pitch) + z * System.Math.Cos(a.Pitch));
            (x, z) = (x * System.Math.Cos(a.Yaw) + z * System.Math.Sin(a.Yaw), -x * System.Math.Sin(a.Yaw) + z * System.Math.Cos(a.Yaw));
            x += a.X - b.X; y += a.Y - b.Y; z += a.Z - b.Z;
            (x, z) = (x * System.Math.Cos(b.Yaw) - z * System.Math.Sin(b.Yaw), x * System.Math.Sin(b.Yaw) + z * System.Math.Cos(b.Yaw));
            (y, z) = (y * System.Math.Cos(b.Pitch) + z * System.Math.Sin(b.Pitch), -y * System.Math.Sin(b.Pitch) + z * System.Math.Cos(b.Pitch));
            (x, y) = (x * System.Math.Cos(b.Roll) + y * System.Math.Sin(b.Roll), -x * System.Math.Sin(b.Roll) + y * System.Math.Cos(b.Roll));
            if (x * x / (b.Sx * b.Sx) + y * y / (b.Sy * b.Sy) + z * z / (b.Sz * b.Sz) <= 1) return true;
        }
        return false;
    }

    /// <summary>`TRAZA=nombre`: girando, dónde queda la cadera de cada pata respecto de su tramo de lomo (en radios).</summary>
    static void Traza((string Name, CreatureGenome G, double Run) x)
    {
        var u = new Uniones(x.G); var body = new CreatureBody(x.G, position: Up * R, heading: Vector3.Create(0.0, 0.0, 1.0), ground: new LocalGround(point: Up * R, normal: Up)); var rad = body.Spine.Radii;
        for (var i = 0; i < 180; i++)
        {
            var a = i / 60.0 * 2; body.DesiredVelocity.SetValues(System.Math.Sin(a) * x.Run, 0.0, System.Math.Cos(a) * x.Run); body.Step(1.0 / 60); body.Ground.Point.SetValues(body.Center.X, R, body.Center.Z);
            if (i < 30 || i % 12 != 0) continue;
            u.Pose(body.Frames); var bad = u.Huecos(); var t = "";
            for (var l = 0; l < body.Feet.Length; l++)
            {
                var at = body.LegAnchors[l]; var k = (int)System.Math.Floor(at); var j = (int)body.Joints.IndexWhere(q => q.Kind == JointKind.Thigh && q.Chain == l) * 12; var f = body.Frames;
                var c = body.Spine.Point(k); c.AddScaled(body.Spine.Point(System.Math.Min(k + 1, body.Spine.Count - 1)) - c, at - k); var h = Vector3.Create(f[j] - c.X, f[j + 1] - c.Y, f[j + 2] - c.Z);
                t += $" p{l}: cadera {h.Length / rad[k]:0.00}r (alto {h.Y / rad[k]:0.00}) muslo-y ({f[j + 6]:0.00},{f[j + 7]:0.00},{f[j + 8]:0.00})";
            }
System.Console.WriteLine($"{i} huecos {bad.Count} [{string.Join(" ", bad.Select(q => q.Name).Take(3))}] inclina {body._bank:0.00}{t}");
            for (var l = 2; l < 4; l++)
            {
                var th = u.Partes.First(q => q.Name.StartsWith($"thigh{l}.")); var k = (int)System.Math.Round(body.LegAnchors[l]); var f = body.Frames;
                foreach (var m in new[] { k - 1, k, k + 1 }) if (m >= 0 && m < body.Spine.Count)
                    System.Console.WriteLine($"    muslo {l} en eslabón {m}: {string.Join(" ", u.Raiz(th).Select(p => { var d = new[] { p.X - f[m * 12], p.Y - f[m * 12 + 1], p.Z - f[m * 12 + 2] }; return string.Join(",", Enumerable.Range(1, 3).Select(c => (Enumerable.Range(0, 3).Sum(e => d[e] * f[m * 12 + c * 3 + e]) / rad[m]).ToString("0.0"))); }))}");
            }
        }
    }

    public static int Run()
    {
        System.Console.OutputEncoding = System.Text.Encoding.UTF8;
        if (System.Environment.GetEnvironmentVariable("TRAZA") is { } w) { Traza(Todas().First(x => x.Name.Contains(w))); return 0; }
        foreach (var d in RevisionAnimales.Todos.Append(Animals.Crab)) { var b = Simple(d); System.Console.WriteLine($"simple {d.Name,-17} {(b.Count == 0 ? "sin huecos" : string.Join("; ", b))}"); }
        int all = 0, open = 0;
        foreach (var (name, g, run) in Todas())
        {
            all++; var u = new Uniones(g); var loose = u.Sueltas.Select(q => q.Name).ToList(); var bad = Mide(g, run);
            if (bad.Count > 0) open++;
            if (bad.Count > 0 || loose.Count > 0 || all <= 10) System.Console.WriteLine($"{name,-22} {u.Partes.Count} partes; sueltas en reposo [{string.Join(" ", loose)}]; {(bad.Count == 0 ? "sin huecos" : string.Join("; ", bad.GroupBy(b => b.Move).Select(m => $"{m.Key}: {string.Join(" ", m.Select(b => $"{b.Part}×{b.Count}"))}")))}");
        }
        System.Console.WriteLine($"{open} de {all} especies con algún hueco");
        return 0;
    }
}
