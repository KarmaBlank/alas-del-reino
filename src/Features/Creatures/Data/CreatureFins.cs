#nullable disable
using V = System.Numerics.Vector3;
using Worldloom.Core.Skin;
namespace Worldloom.Features.Creatures.Data;

/// <summary>
/// Aletas, velos y alas de una criatura (`criaturas.md` §4.6.3): hojas curvas
/// con nervaduras, no triángulos sueltos.
/// </summary>
public partial class CreatureMesh
{
    /// <summary>
    /// Una hoja de [nu]×[nv] cuadros por las dos caras. [at] da el punto y sus
    /// huesos; [col], el color de arriba y el de abajo.
    /// </summary>
    void _leaf(int nu, int nv, System.Func<float, float, (V P, BoneMix M)> at, System.Func<float, float, (Vector3 Top, Vector3 Under)> col)
    {
        var p = new (V P, BoneMix M)[nu + 1, nv + 1];
        var n = new V[nu + 1, nv + 1];
        for (var i = 0; i <= nu; i++)
            for (var k = 0; k <= nv; k++) p[i, k] = at((float)i / nu, (float)k / nv);
        for (var i = 0; i <= nu; i++)
            for (var k = 0; k <= nv; k++)
            {
                V du = p[System.Math.Min(i + 1, nu), k].P - p[System.Math.Max(i - 1, 0), k].P, dv = p[i, System.Math.Min(k + 1, nv)].P - p[i, System.Math.Max(k - 1, 0)].P;
                var c = V.Cross(du, dv);
                n[i, k] = c.LengthSquared() > 1e-18f ? V.Normalize(c) : V.UnitY;
            }
        for (var i = 0; i < nu; i++)
            for (var k = 0; k < nv; k++)
            {
                // El color va por cuadro: así se leen las nervaduras.
                var (top, under) = col((i + 0.5f) / nu, (k + 0.5f) / nv);
                One(i, k, i + 1, k, i + 1, k + 1, top, under);
                One(i, k, i + 1, k + 1, i, k + 1, top, under);
            }
        void One(int a, int b, int c, int d, int e, int f, Vector3 top, Vector3 under)
        {
            V x = p[a, b].P, y = p[c, d].P, z = p[e, f].P, flat = V.Cross(y - x, z - x);
            if (flat.LengthSquared() < 1e-18f) return;
            flat = V.Normalize(flat);
            V Q(int i, int k) => V.Normalize(flat + (n[i, k] - flat) * Softness);
            V t = N(top), u = N(under);
            Main.Skinned(x, Q(a, b), t, p[a, b].M); Main.Skinned(y, Q(c, d), t, p[c, d].M); Main.Skinned(z, Q(e, f), t, p[e, f].M);
            Main.Skinned(x, -Q(a, b), u, p[a, b].M); Main.Skinned(z, -Q(e, f), u, p[e, f].M); Main.Skinned(y, -Q(c, d), u, p[c, d].M);
        }
    }

    static float _rib(float u, float count) => 0.5f + 0.5f * System.MathF.Cos(u * count * 2 * System.MathF.PI);

    /// <summary>Aletas del lomo, cola de pez y aletas de los costados.</summary>
    void _fins(long n)
    {
        var sp = Genome.Species;
        var broad = sp.Plan == BodyPlan.Manta || sp.Plan == BodyPlan.Serpent;
        var fish = sp.Plan == BodyPlan.Fish;
        var near = broad ? _mixC(_mixC(_base, _marks, 0.3), _white, 0.2) : _mixC(_marks, _base, 0.25);
        var far = _mixC(near, _white, 0.35);
        (Vector3, Vector3) Paint(float u, float v, float ribs)
        {
            var c = _mixC(near, far, v) * (0.9 + 0.14 * _rib(u, ribs));
            return (c, c * 0.9);
        }
        for (long f = 0; f < sp.FinCount; f++)
        {
            if (fish && f > 0) break;
            var i = fish ? D.DivInt(n, 2) : 1 + D.DivInt(f * (n - 2), sp.FinCount);
            var r = (float)Body.Spine.Radii[i];
            float tall = r * (broad ? 0.75f : 1.35f), half = r * (fish ? 1.25f : 1.0f);
            _leaf(Reduced ? 4 : 10, Reduced ? 1 : 3, (u, v) =>
            {
                // Sube suave adelante, cae atrás y se echa hacia la cola.
                var h = System.MathF.Pow(System.Math.Max(0, System.MathF.Sin(System.MathF.PI * System.MathF.Pow(u, 0.8f))), 0.75f) * tall;
                var root = N(_local(i, 0, r * 0.72, half * (1 - 2 * u)));
                var tip = N(_local(i, 0, r * 0.72 + h, half * (1 - 2 * u) - h * 0.75f));
                return (V.Lerp(root, tip, v), _trunk.BonesAt(root));
            }, (u, v) => Paint(u, v, 5));
        }
        if (!fish) return;
        // Cola: abanico de dos lóbulos redondos.
        var last = n - 1;
        var big = (float)System.Math.Max(Body.Spine.Radii[last] * 3.2, Body.Spine.Radii[D.DivInt(n, 2)] * 1.1);
        _leaf(Reduced ? 6 : 14, Reduced ? 1 : 4, (u, v) =>
        {
            var a = (u * 2 - 1) * 1.15f;
            var len = big * (0.62f + 0.5f * System.MathF.Pow(System.Math.Abs(u * 2 - 1), 1.4f)) * (1 - 0.35f * Smooth(0.85f, 1, System.Math.Abs(u * 2 - 1)));
            return (N(_local(last, 0, System.MathF.Sin(a) * len * v, big * 0.12f - System.MathF.Cos(a) * len * v)), BoneMix.One((int)last));
        }, (u, v) => Paint(u, v, 7));
        // Aletitas del costado, atrás de la cara.
        var body = (float)Body.Spine.Radii[1];
        foreach (var x in new[] { -1, 1 })
            _leaf(Reduced ? 3 : 7, Reduced ? 1 : 3, (u, v) =>
            {
                float a = -0.35f + u * 1.2f, len = body * 0.95f * (0.55f + 0.45f * System.MathF.Sin(System.MathF.PI * (0.15f + 0.75f * u)));
                float outw = System.MathF.Cos(a * 0.6f) * 0.55f;
                return (N(_local(1, x * (body * 0.72f + len * v * outw), -body * 0.25f - System.MathF.Sin(a) * len * v * 0.7f, -System.MathF.Cos(a) * len * v)), BoneMix.One(1));
            }, (u, v) => Paint(u, v, 4));
    }

    /// <summary>El ala de la manta: una sola hoja con grosor, de la cara a la grupa.</summary>
    void _mantaWing(int side, DartList<long> ids)
    {
        var count = (int)ids.Length;
        V front = N(_framePos(0)), mid = N(_framePos(1)), back = N(_framePos(2));
        var line = new V[count + 1];
        var bone = new int[count + 1];
        line[0] = mid; bone[0] = 1;
        for (var k = 0; k < count; k++) { line[k + 1] = N(_framePos(ids[k])); bone[k + 1] = (int)ids[k]; }
        var thick = (float)Body.Spine.Radii[1] * 0.42f;
        foreach (var face in new[] { 1f, -1f })
        {
            _leaf(Reduced ? 6 : 14, Reduced ? 3 : 8, (u, v) =>
            {
                var s = u * count;
                var i = System.Math.Min((int)s, count - 1);
                var f = s - i;
                V a = line[System.Math.Max(i - 1, 0)], b = line[i], c = line[i + 1], d = line[System.Math.Min(i + 2, count)];
                var p = 0.5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f);
                // La cuerda: larga en el cuerpo; se cierra en punta curva.
                var close = System.MathF.Pow(1 - u, 0.75f);
                V lead = (front - mid) * (0.85f * close), trail = (back - mid) * (1.05f * close * (1 - 0.35f * System.MathF.Sin(System.MathF.PI * u)));
                var sweep = (back - mid) * (0.28f * u * u);
                var at = p + sweep + V.Lerp(lead, trail, v) + V.UnitY * (face * thick * close * System.MathF.Sin(System.MathF.PI * System.Math.Clamp(v, 0.02f, 0.98f)) * 0.55f);
                return (at, BoneMix.Two(bone[i], bone[i + 1], f));
            }, (u, v) =>
            {
                var top = _mixC(_base, _marks, 0.15 + 0.6 * u * u + (v < 0.14 ? 0.15 : 0)) * (0.95 + 0.07 * _rib(v, 3));
                // Lunares claros sobre el lomo, por semilla.
                if (_dice(new V((int)(u * 9), (int)(v * 6), side * 0), (int)(Genome.Species.Number % 97)) > 0.86f && u is > 0.12f and < 0.8f) top = _mixC(top, _white, 0.45);
                var under = _mixC(_belly, _base, u * 0.35);
                return face > 0 ? (top, top) : (under, under);
            });
        }
    }

    /// <summary>
    /// Escamas: placas que se apoyan en la piel, montadas como tejas, con el
    /// borde de atrás más claro.
    /// </summary>
    void _scale(V at, V outward, V toTail, float size, Vector3 col, long joint)
    {
        V Down(V p, float lift)
        {
            for (var k = 0; k < 3; k++) p -= outward * _trunk.Distance(p, out _);
            return p + outward * (size * lift);
        }
        var side = V.Normalize(V.Cross(outward, toTail));
        V tip = Down(at + toTail * size, 0.13f), head = Down(at - toTail * (size * 0.7f), 0.015f);
        V l = Down(at + side * (size * 0.72f), 0.05f), r = Down(at - side * (size * 0.72f), 0.05f);
        V l2 = Down(at + side * (size * 0.45f) + toTail * (size * 0.72f), 0.11f), r2 = Down(at - side * (size * 0.45f) + toTail * (size * 0.72f), 0.11f);
        Vector3 edge = _mixC(col, _white, 0.16), deep = col * 0.94, o = G(outward);
        _triFacing(G(head), G(l), G(r), deep, col, col, joint, o);
        _triFacing(G(l), G(l2), G(r2), col, edge, edge, joint, o);
        _triFacing(G(l), G(r2), G(r), col, edge, col, joint, o);
        _triFacing(G(l2), G(tip), G(r2), edge, edge, edge, joint, o);
    }

    /// <summary>Alas de plumas: dos capas en el brazo y las largas en abanico desde el codo.</summary>
    void _plumedWing(int side, long root, long elbow)
    {
        var span = Body.WingSpan;
        double chord = span * 0.42;
        V o = N(_framePos(root)), e = N(_framePos(elbow));
        Vector3 Dir(long j, double z, double x) { var v = _local(j, x * side, 0, z) - _framePos(j); v.Normalize(); return v; }
        Vector3 up(long j) { var v = _local(j, 0, 1, 0) - _framePos(j); return v; }
        Vector3 light = _mixC(_base, _white, 0.4), feather = _mixC(_base, _white, 0.2), end = _mixC(_marks, _white, 0.1);
        // Las de vuelo.
        var arm = Reduced ? 3 : 5;
        for (var k = 0; k < arm; k++)
        {
            var t = (k + 0.3) / arm;
            _plume(G(V.Lerp(o, e, (float)t)), Dir(root, 0.12 + 0.2 * t, 1), up(root), chord * (0.95 + 0.15 * t), chord * 0.2, 0.08, feather, _mixC(feather, end, 0.6), root);
        }
        var fan = Reduced ? 4 : 7;
        for (var k = 0; k < fan; k++)
        {
            var t = (double)k / (fan - 1);
            var a = (1 - t) * 1.35;
            _plume(G(e) + Dir(elbow, 1, 0) * (span * 0.05 * t), Dir(elbow, System.Math.Cos(a), System.Math.Sin(a)), up(elbow), span * (0.38 + 0.24 * t), chord * 0.17, 0.1, feather, _mixC(end, _dark, 0.15 * t), elbow);
        }
        if (Reduced) return;
        // La capa corta de encima, que tapa los nacimientos.
        for (var k = 0; k < 6; k++)
        {
            var t = k / 5.0;
            var j = t < 0.7 ? root : elbow;
            var lift = up(j) * (chord * 0.05);
            _plume(G(V.Lerp(o, e, (float)System.Math.Min(1, t / 0.8))) + lift, Dir(j, t < 0.7 ? 0.25 : 0.75, 1), up(j), chord * 0.55, chord * 0.17, 0.15, light, feather, j);
        }
    }
}
