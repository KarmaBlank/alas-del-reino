#nullable disable
using V = System.Numerics.Vector3;
using Worldloom.Core.Skin;
namespace Worldloom.Features.Colossi.Data;

/// <summary>
/// Lo que los años le dejaron a cada titán (`colosales.md` §12.6.7): melena,
/// barba, musgo que cuelga de los flancos, cuernos de raíz y colmillos.
/// </summary>
public partial class ColossusMesh
{
    /// <summary>
    /// Un mechón: una hoja doblada por el medio que nace en [at], sale hacia
    /// [dir] y cae por su peso hasta la punta.
    /// </summary>
    void _lock(V at, V dir, V normal, float len, float wide, V root, V tip, in BoneMix m, bool blunt = false)
    {
        const int steps = 3;
        V side = V.Cross(dir, normal);
        side = side.LengthSquared() > 1e-4f ? V.Normalize(side) : V.UnitX;
        V p = at, d = V.Normalize(dir);
        V l0 = p - side * wide, r0 = p + side * wide, m0 = p + normal * (wide * 0.5f);
        var n = Reduced ? 1 : steps;
        for (var i = 1; i <= n; i++)
        {
            var t = (float)i / n;
            d = V.Normalize(d - V.UnitY * (1.1f / n));
            p += d * (len / n);
            // Nada se arrastra: lo que llega al suelo se recuesta.
            if (Kind.Realm == TitanRealm.Tierra) p.Y = System.Math.Max(p.Y, System.Math.Min(at.Y, 5));
            var w = wide * (blunt ? 1.15f - 0.95f * t * t : (1 - t) * (1 + 0.5f * t));
            V l1 = p - side * w, r1 = p + side * w, m1 = p + normal * (w * 0.5f);
            V ca = V.Lerp(root, tip, (float)(i - 1) / n), cb = V.Lerp(root, tip, t), nl = V.Normalize(normal - side * 0.6f), nr = V.Normalize(normal + side * 0.6f);
            _face3(l0, m0, l1, nl, nl, nl, ca, ca, cb, m, false); _face3(m0, m1, l1, nl, nl, nl, ca, cb, cb, m, false);
            _face3(m0, r0, r1, nr, nr, nr, ca, ca, cb, m, false); _face3(m0, r1, m1, nr, nr, nr, ca, cb, cb, m, false);
            // Por atrás también se ve.
            _face3(l0, r0, l1, -normal, -normal, -normal, ca * 0.6f, ca * 0.6f, cb * 0.6f, m, false); _face3(r0, r1, l1, -normal, -normal, -normal, ca * 0.6f, cb * 0.6f, cb * 0.6f, m, false);
            (l0, r0, m0) = (l1, r1, m1);
        }
    }

    /// <summary>Un cuerno de raíz: tramos que se curvan hacia [bend] y se afinan.</summary>
    void _horn(V at, V dir, V bend, float len, float r, V root, V tip, in BoneMix m)
    {
        var n = Reduced ? 2 : 6;
        for (var i = 0; i < n; i++)
        {
            float t0 = (float)i / n, t1 = (float)(i + 1) / n;
            dir = V.Normalize(dir + bend * (1.6f / n));
            var next = at + dir * (len / n);
            _twig(at, next, r * (1 - 0.88f * t0) * (i % 2 == 0 ? 1.06f : 1), r * (1 - 0.88f * t1), V.Lerp(root, tip, t0), V.Lerp(root, tip, t1), m);
            at = next;
        }
    }

    /// <summary>
    /// Un color gastado por los siglos: cuanto más rojizo o rosado, más se
    /// acerca a la corteza; y nada queda chillón.
    /// </summary>
    static Vector3 Aged(Vector3 raw)
    {
        V c = N(raw), bark = new(0.38f, 0.32f, 0.25f);
        var red = Ease(0.03f, 0.2f, c.X - (c.Y + c.Z) / 2) * Ease(-0.16f, 0.02f, c.Z - c.Y);
        var light = (c.X + c.Y + c.Z) / 3;
        c = V.Lerp(c, bark * (0.55f + 1.35f * light), 0.4f + 0.45f * red);
        return G(V.Lerp(new V((c.X + c.Y + c.Z) / 3), c, 0.92f));
    }

    void _old(Face f, BoneMix bone)
    {
        float R = f.R;
        bool stag = _st == TitanArchetype.ForestBearer, serpent = _st == TitanArchetype.MountainSerpent, mole = _st == TitanArchetype.Digger, whale = _st == TitanArchetype.CloudWhale, ray = _st == TitanArchetype.SkyRay;
        bool land = !whale && !ray && !_crab && !_snail;
        V moss = N(_grass) * 0.62f, hair = V.Lerp(Coat, Cream, stag || serpent ? 0.75f : 0.3f) * (mole ? 0.7f : 0.92f), pale = V.Lerp(Cream, V.One, 0.15f), ivory = Cream * 1.08f;
        float Roll(int k) { var q = System.MathF.Sin(k * 12.9898f + _gene(14, 0, 40)) * 43758.547f; return q - System.MathF.Floor(q); }

        if (land)
        {
            // Melena: filas de mechones de la nuca al pecho, cada vez más largos.
            const int nj = (int)ColossusShape.NeckJ;
            V a = N(_on(nj, 0, -4, -14)), b = f.At - f.Out * (R * 0.55f) - f.Up * (R * 0.1f), go = V.Normalize(b - a);
            V side = V.Normalize(N(_axis(nj, 0))), top = V.Normalize(V.Cross(go, side));
            if (top.Y < 0) top = -top;
            int rows = Reduced ? 3 : 7, n = Reduced ? 6 : 12;
            for (var row = 0; row < rows; row++)
                for (var i = 0; i < n; i++)
                {
                    var k = row * 31 + i;
                    float w = (i + 0.5f * (row % 2) + 0.5f * Roll(k)) * 2 * System.MathF.PI / n, t = (float)row / (rows - 1);
                    V o = V.Lerp(b, a, t), d = side * System.MathF.Sin(w) + top * System.MathF.Cos(w);
                    V at = _slide(o + d * (R * 2.4f), o), nn = V.Normalize(d + go * 0.2f);
                    var under = Ease(0.3f, -0.8f, System.MathF.Cos(w));
                    var green = Roll(k + 500) < 0.22f;
                    V c = (green ? moss : hair) * (0.78f + 0.34f * Roll(k + 900));
                    _lock(at - d * 2, V.Normalize(-go * 0.8f + d * 0.35f), nn, R * (0.75f + 0.75f * under * (0.5f + t) + 0.35f * Roll(k + 77)), R * (0.19f + 0.08f * Roll(k + 11)), c * 0.62f, V.Lerp(c, pale, green ? 0.05f : 0.35f), _mixAt(at));
                }
            // Barba: un haz que nace del mentón, el del medio más largo.
            var hairs = Reduced ? 3 : mole ? 9 : 16;
            for (var i = 0; i < hairs; i++)
            {
                float u = (i + 0.5f) / hairs * 2 - 1, back = Roll(i + 40), grow = 1 - 0.75f * u * u;
                V o = f.At + f.Out * (R * (_snoutTip - 0.42f - 0.32f * back)) - f.Up * (R * 0.55f) + f.Side * (u * R * _snoutR * 0.7f);
                V at = _slide(o - f.Up * (R * 1.6f), o);
                _lock(at + f.Up * 3, V.Normalize(-f.Up - f.Out * (0.15f + 0.5f * back) + f.Side * (u * 0.12f)), V.Normalize(f.Out * 0.8f + f.Side * u), R * (0.3f + 0.85f * grow) * (0.8f + 0.4f * Roll(i + 5)), R * (0.1f + 0.05f * Roll(i + 15)), hair * 0.5f, V.Lerp(hair, pale, 0.5f), bone);
            }
        }

        // Cuernos y colmillos.
        V bark = V.Lerp(N(_plate), Cream, 0.25f) * 0.8f;
        foreach (var x in new[] { -1f, 1f })
        {
            if (land && _shellBack)
            {
                V at = f.At + f.Side * (x * R * 0.42f) + f.Up * (R * 0.5f) - f.Out * (R * 0.2f);
                _horn(at, V.Normalize(f.Side * (x * 0.7f) + f.Up * 0.6f - f.Out * 0.5f), V.Normalize(f.Up * 0.7f - f.Side * (x * 0.2f) - f.Out * 0.25f), R * 1.7f, R * 0.17f, bark, ivory, bone);
                _horn(at - f.Out * (R * 0.25f) - f.Up * (R * 0.12f), V.Normalize(f.Side * x + f.Up * 0.2f - f.Out * 0.6f), V.Normalize(f.Up * 0.6f - f.Out * 0.5f), R * 0.95f, R * 0.11f, bark, ivory, bone);
            }
            if (serpent)
            {
                V at = f.At + f.Side * (x * R * 0.36f) + f.Up * (R * 0.52f) - f.Out * (R * 0.3f);
                _horn(at, V.Normalize(f.Side * (x * 0.4f) + f.Up * 0.7f - f.Out * 0.7f), V.Normalize(f.Up * 0.3f - f.Out * 0.6f), R * 2.3f, R * 0.14f, bark, ivory, bone);
                _horn(at + V.Normalize(f.Up - f.Out) * (R * 0.7f) + f.Side * (x * R * 0.2f), V.Normalize(f.Side * (x * 0.8f) + f.Up * 0.8f), f.Up * 0.6f, R * 0.9f, R * 0.075f, bark, ivory, bone);
                // Bigotes largos.
                V lip = f.At + f.Out * (R * (_snoutTip - 0.1f)) - f.Up * (R * 0.45f) + f.Side * (x * R * _snoutR * 0.9f);
                _lock(lip, V.Normalize(f.Side * x + f.Up * 0.5f - f.Out * 0.2f), V.Normalize(f.Up + f.Side * x), R * 2.2f, R * 0.06f, hair, pale, bone);
            }
            if (mole)
                for (var i = 0; i < 2; i++)
                {
                    // Dos pares de colmillos, el de adelante más grande.
                    V at = f.At + f.Out * (R * (_snoutTip - 0.28f - 0.36f * i)) - f.Up * (R * 0.62f) + f.Side * (x * R * _snoutR * 0.75f);
                    _horn(at, V.Normalize(f.Side * (x * 0.9f) + f.Out * 0.35f - f.Up * 0.1f), V.Normalize(f.Up * 0.95f - f.Side * (x * 0.15f)), R * (1.05f - 0.35f * i), R * (0.13f - 0.03f * i), ivory * 0.75f, ivory, bone);
                }
        }
        if (_crab)
            // Corona de púas en la frente del caparazón.
            for (var i = 0; i < (Reduced ? 3 : 7); i++)
            {
                float u = Reduced ? i - 1 : (i - 3) / 3f, tall = 1.05f - 0.55f * u * u;
                V at = _onFace(u * 0.95f, 0.85f, 0.15f);
                _horn(at - V.UnitY * 3, V.Normalize(new V(u * 0.7f, 1, 0.1f)), new V(u * 0.25f, 0.1f, 0.3f), R * tall, R * 0.13f, bark, ivory, bone);
            }

        // Barba de musgo y algas en los que no tienen pelo.
        if (!land)
            for (var i = 0; i < (Reduced ? 5 : whale || ray ? 0 : 26); i++)
            {
                float a = ((i + Roll(i)) / (Reduced ? 5f : 26f) * 2 - 1) * 1.25f;
                V d = V.Normalize(f.Side * System.MathF.Sin(a) + f.Out * System.MathF.Cos(a) - f.Up * (whale ? 0.75f : 0.62f)), at = _slide(f.At + d * (R * 3.2f), f.At);
                V c = moss * (0.8f + 0.5f * Roll(i + 9));
                _lock(at - d * 2, V.Normalize(d - V.UnitY), d, R * (0.25f + 0.7f * Roll(i + 3) * Roll(i + 31)), R * 0.085f, c * 0.7f, c, _mixAt(at), true);
            }

        // Musgo que cuelga de los flancos: a matas, cada una con sus tiras de
        // largo distinto y raíces finas en medio, nunca una fila pareja.
        V body = N(_torso.C);
        float tw = (float)_torso.X, tl = (float)_torso.Z, down = (float)_torso.Down;
        int tufts = Reduced ? 6 : whale || ray ? 5 : 11, strands = Reduced ? 2 : 7;
        for (var g = 0; g < tufts; g++)
        {
            float middle = (g + 0.8f * Roll(g + 200)) / tufts * 2 * System.MathF.PI, high = 0.1f - 0.4f * Roll(g + 230), big = 0.6f + 0.8f * Roll(g + 215);
            for (var j = 0; j < strands; j++)
            {
                var i = g * 16 + j;
                float u = (j + 0.5f) / strands * 2 - 1, w = middle + u * 0.16f * big;
                V d = new(System.MathF.Sin(w), 0, System.MathF.Cos(w)), o = body + V.UnitY * ((high - 0.1f * Roll(i + 240)) * down);
                if (System.Math.Abs(d.Z) > 0.93f) continue;
                V at = _slide(o + new V(d.X * tw * 2.4f, 0, d.Z * tl * 1.6f), o), nn = V.Normalize(new V(d.X, 0.15f, d.Z));
                var vine = Roll(i + 260) < 0.3f;
                V c = vine ? V.Lerp(N(_plate), moss, 0.4f) * 0.6f : moss * (0.6f + 0.4f * Roll(i + 290));
                var len = (whale || ray ? 16 : 30) * big * (1.25f - 0.7f * u * u) * (0.75f + 0.6f * Roll(i + 320)) * (vine ? 1.5f : 1);
                _lock(at - nn * 2, V.Normalize(nn * 0.35f - V.UnitY), nn, len, vine ? 1.6f : 6 + 3.5f * Roll(i + 350), c * 0.75f, c, _mixAt(at), !vine);
            }
        }
    }
}
