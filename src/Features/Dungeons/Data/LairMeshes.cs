#nullable disable
using System.Collections.Generic;
using Worldloom.Features.Digging.Data;
using Worldloom.Features.Digging.Domain;
using Worldloom.Features.Dungeons.Domain;
using Worldloom.Features.Mount.Data;
using M = System.Math;
namespace Worldloom.Features.Dungeons.Data;

/// <summary>Lo que se ve de una guarida (`mazmorras_v2.md` §12), cada malla desde su origen.</summary>
public sealed class LairLook
{
    /// <summary>Huellas, lo tirado en el valle, lo de adentro, hongos que alumbran, el botín.</summary>
    public MeshArrays Tracks, Trail, Inside, Glow, Hoard;
    public Vector3 Out, In;
    /// <summary>La senda, de la boca hacia afuera.</summary>
    public Vector3[] Path;
    public Vector3[] Lamps;
}

/// <summary>
/// Nido, huesos, huellas, cerca rota y árboles tumbados: todo con fórmulas, en
/// el color de luz que piden las mallas. Corre en otro hilo.
/// </summary>
public static class LairMeshes
{
    static readonly Vector3 Bone = Vector3.Create(0.62, 0.55, 0.42), Wood = Vector3.Create(0.17, 0.105, 0.06), Flesh = Vector3.Create(0.52, 0.34, 0.17),
        Plank = Vector3.Create(0.30, 0.19, 0.10), Straw = Vector3.Create(0.42, 0.32, 0.13), Cloth = Vector3.Create(0.36, 0.26, 0.15), Glowing = Vector3.Create(0.16, 0.75, 0.62), Mud = Vector3.Create(0.075, 0.05, 0.032);

    sealed class Rand(long seed)
    {
        ulong _s = (ulong)seed * 0x9E3779B97F4A7C15UL + 77;
        public double Next() { _s += 0x9E3779B97F4A7C15UL; var z = _s; z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL; z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL; return ((z ^ (z >> 31)) >> 11) * (1.0 / (1UL << 53)); }
        public double In(double a, double b) => a + (b - a) * Next();
    }

    /// <summary>Un marco pegado al suelo: dónde, hacia arriba y dos lados.</summary>
    readonly struct Spot(Vector3 at, Vector3 up, Vector3 along)
    {
        public readonly Vector3 P = at, U = up, F = (along - up * along.Dot(up)).Normalized(), R = up.Cross((along - up * along.Dot(up)).Normalized());
        public Vector3 At(double f, double r, double u) => P + F * f + R * r + U * u;
    }

    static void Face(MeshArrays m, Vector3 inside, Vector3 a, Vector3 b, Vector3 c, Vector3 col)
    {
        if ((b - a).Cross(c - a).Dot((a + b + c) * (1 / 3.0) - inside) >= 0) m.Tri(a, b, c, col, col, col);
        else m.Tri(a, c, b, col, col, col);
    }

    /// <summary>Un tronco de [n] caras de [a] a [b], con tapas del color [end].</summary>
    static void Rod(MeshArrays m, Vector3 a, Vector3 b, double ra, double rb, Vector3 col, int n = 5, Vector3 end = null)
    {
        var d = (b - a).Normalized();
        var x = d.Cross(M.Abs(d.Y) < 0.8 ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0)).Normalized();
        var y = d.Cross(x);
        var mid = (a + b) * 0.5;
        end ??= col;
        Vector3 P(Vector3 c, double r, int k) => c + x * (r * M.Cos(k * M.Tau / n)) + y * (r * M.Sin(k * M.Tau / n));
        for (int k = 0; k < n; k++)
        {
            Vector3 p = P(a, ra, k), q = P(a, ra, k + 1), r = P(b, rb, k), s = P(b, rb, k + 1);
            var shade = col * (k % 2 == 0 ? 1.0 : 0.84);
            Face(m, mid, p, q, r, shade); Face(m, mid, q, s, r, shade);
            Face(m, mid, a, p, q, end); Face(m, mid, b, r, s, end);
        }
    }

    /// <summary>Un hueso largo: caña fina y dos cabezas.</summary>
    static void LongBone(MeshArrays m, Vector3 a, Vector3 b, double r)
    {
        var d = (b - a).Normalized();
        Rod(m, a, b, r * 0.62, r * 0.62, Bone);
        Rod(m, a - d * r, a + d * r * 1.3, r * 0.8, r * 1.35, Bone * 1.05);
        Rod(m, b - d * r * 1.3, b + d * r, r * 1.35, r * 0.8, Bone * 1.05);
    }

    /// <summary>Una costilla: un arco que se afina.</summary>
    static void Rib(MeshArrays m, Spot s, double f, double side, double tall, double r)
    {
        const int n = 6;
        Vector3 At(int k) { double t = k / (double)n * 2.2; return s.At(f + 0.1 * tall * t, side * tall * (0.15 + 0.62 * M.Sin(t)), tall * (0.52 - 0.62 * M.Cos(t))); }
        for (int k = 0; k < n; k++) Rod(m, At(k), At(k + 1), r * (1 - k * 0.12), r * (1 - (k + 1) * 0.12), Bone * (1 - 0.04 * k));
    }

    static void Skull(MeshArrays m, Spot s, double k)
    {
        Rod(m, s.At(-0.5 * k, 0, 0.42 * k), s.At(0.25 * k, 0, 0.4 * k), 0.34 * k, 0.4 * k, Bone, 7);
        Rod(m, s.At(0.25 * k, 0, 0.36 * k), s.At(1.05 * k, 0, 0.2 * k), 0.34 * k, 0.15 * k, Bone * 0.96, 6);
        for (int e = -1; e <= 1; e += 2)
        {
            Rod(m, s.At(0.22 * k, e * 0.27 * k, 0.5 * k), s.At(0.34 * k, e * 0.37 * k, 0.53 * k), 0.12 * k, 0.1 * k, Mud, 6);
            Rod(m, s.At(-0.3 * k, e * 0.24 * k, 0.62 * k), s.At(-0.75 * k, e * 0.62 * k, 1.0 * k), 0.09 * k, 0.015 * k, Bone * 0.85);
        }
    }

    public static LairLook Build(LairSite site, double size, Vector3 toward, System.Func<Vector3, double> ground, System.Func<Vector3, double> density, System.Func<Vector3, bool> wet)
    {
        var r = new Rand(site.Id);
        var look = new LairLook { Out = site.Mouth, In = site.Floor, Tracks = new(), Trail = new(), Inside = new(), Glow = new(), Hoard = new() };
        Outside(look, site, size, toward, ground, wet, r);
        Den(look, site, size, density, r);
        return look;
    }

    // ── El valle ───────────────────────────────────────────────────────
    static void Outside(LairLook look, LairSite site, double size, Vector3 toward, System.Func<Vector3, double> ground, System.Func<Vector3, bool> wet, Rand r)
    {
        Vector3 On(Vector3 p, double over = 0) { var d = p.Normalized(); return d * (ground(d) + over); }
        var up = site.Mouth.Normalized();
        var outward = site.Way[0] - site.Way[M.Min(4, site.Way.Length - 1)];
        outward = (outward - up * outward.Dot(up)).Normalized();
        // La senda, doblando hacia [toward].
        // Se prueban 16 salidas y queda la más larga y pareja.
        List<Vector3> path = null;
        double least = 1e18;
        var across = up.Cross(outward);
        for (int way = 0; way < 16; way++)
        {
            double turn = (way % 2 == 0 ? 1 : -1) * ((way + 1) / 2) * (M.Tau / 16);
            var first = outward * M.Cos(turn) + across * M.Sin(turn);
            var (p, cost) = Walk(On(site.Mouth + first * 2.5), first);
            cost += (51 - p.Count) * 60 + M.Abs(turn) * 4;
            if (cost < least) (least, path) = (cost, p);
        }

        // Pasos de 2 u por lo más parejo y seco, con la cuesta de lado contada:
        // una senda no cruza un despeñadero.
        (List<Vector3>, double) Walk(Vector3 from, Vector3 dir)
        {
            var path = new List<Vector3> { from };
            double sum = 0;
            for (int n = 0; n < 50; n++)
            {
                var at = path[^1];
                var u = at.Normalized();
                var want = (dir - u * dir.Dot(u)).Normalized();
                if (toward is not null && n > 4) { var t = toward - at; t = (t - u * t.Dot(u)).Normalized(); want = (want + t * 0.15).Normalized(); }
                double best = 1e9; Vector3 pick = null, next = null;
                var side = u.Cross(want);
                for (int k = -5; k <= 5; k++)
                {
                    double a = k * 0.2 + 0.1 * M.Sin(n * 0.4 + site.Id % 7);
                    var d = (want * M.Cos(a) + side * M.Sin(a)).Normalized();
                    var p = On(at + d * 2);
                    if (wet(p.Normalized())) continue;
                    double climb = M.Abs(p.Length - at.Length);
                    if (climb > 1.7) continue;
                    var e = u.Cross(d) * 0.9;
                    double tilt = M.Abs(On(p + e).Length - On(p - e).Length);
                    double c = climb * climb * 2 + tilt * tilt * 2.5 + M.Abs(a) * 0.3;
                    if (c < best) (best, pick, next) = (c, d, p);
                }
                if (next is null) break;
                sum += best;
                path.Add(next);
                dir = pick;
            }
            return (path, sum);
        }
        look.Path = path.ToArray();
        var o = look.Out;
        Spot Along(double u, double off, double over = 0)
        {
            int i = (int)M.Clamp(M.Floor(u / 2), 0, path.Count - 2);
            var f = path[i + 1] - path[i];
            var p = path[i] + f * (u / 2 - i);
            p = On(p + p.Normalized().Cross(f.Normalized()) * off, over);
            return new(p - o, p.Normalized(), f);
        }
        double len = (path.Count - 1) * 2.0;
        // Huellas de ida y vuelta: almohadilla y cuatro dedos, hundidas en el color.
        double foot = 0.13 * size + 0.05, stride = 0.62 * size;
        for (double u = 0.3; u < len - 1; u += stride / 2)
        {
            int k = (int)M.Round(u / (stride / 2));
            bool back = k % 5 == 0;
            Print(Along(u, (k % 2 == 0 ? 1 : -1) * 0.24 * size + r.In(-0.05, 0.05)), back ? -1 : 1);
        }
        void Print(Spot s, int way)
        {
            Disc(0, 0, foot * 0.62, foot * 0.55);
            for (int t = 0; t < 4; t++)
            {
                double a = (t - 1.5) * 0.48;
                Disc(way * foot * 1.02 * M.Cos(a), foot * 1.02 * M.Sin(a), foot * 0.3, foot * 0.2);
            }
            void Disc(double f, double g, double a, double b)
            {
                Vector3 P(double x, double y) => On(s.At(x, y, 0) + o, 0.022) - o;
                var c = P(f, g);
                for (int k = 0; k < 8; k++)
                {
                    Vector3 p = P(f + a * M.Cos(k * M.Tau / 8), g + b * M.Sin(k * M.Tau / 8)), q = P(f + a * M.Cos((k + 1) * M.Tau / 8), g + b * M.Sin((k + 1) * M.Tau / 8));
                    Face(look.Tracks, c - s.U, c, p, q, Mud);
                }
            }
        }
        var m = look.Trail;
        // Costillas grandes plantadas a los lados de la boca: llaman de lejos.
        var gate = new Spot(On(site.Mouth + outward * 1.8 + up.Cross(outward) * 2.7) - o, up, outward);
        for (int k = 0; k < 4; k++) for (int e = -1; e <= 1; e += 2) Rib(m, gate, k * 0.42 - 0.6, e, 1.0 + 0.25 * M.Sin(k * 1.3), 0.055);
        Rod(m, gate.At(-1.1, 0, 0.02), gate.At(1.2, 0, 0.03), 0.06, 0.05, Bone * 0.9);
        Skull(m, new Spot(On(site.Mouth + outward * 2.6 - up.Cross(outward) * 2.2) - o, up, outward + up.Cross(outward) * 0.5), 0.55);
        // Huesos sueltos.
        for (double u = 5; u < len; u += r.In(6, 11))
        {
            var s = Along(u, r.In(-1, 1) > 0 ? r.In(0.5, 1.1) : -r.In(0.5, 1.1), 0.03);
            double a = r.In(0, M.Tau), l = r.In(0.14, 0.3);
            LongBone(m, s.At(-l * M.Cos(a), -l * M.Sin(a), 0), s.At(l * M.Cos(a), l * M.Sin(a), 0), r.In(0.022, 0.038));
        }
        // Dos árboles tumbados, con zarpazos que muestran la madera.
        foreach (var at in new[] { 0.24, 0.72 })
        {
            if (len < 30) break;
            var s = Along(len * at, (at < 0.5 ? 1 : -1) * 2.0);
            Rod(m, s.At(0, 0, -0.2), s.At(0, 0, 0.5), 0.2, 0.17, Wood, 8, Flesh);
            for (int k = 0; k < 5; k++) Rod(m, s.At(0.08 * M.Cos(k * 1.3), 0.08 * M.Sin(k * 1.3), 0.45), s.At(0.12 * M.Cos(k * 1.3), 0.12 * M.Sin(k * 1.3), r.In(0.6, 0.8)), 0.05, 0.005, Flesh, 4);
            Vector3 L(double t, double g = 0, double h = 0) => On(s.At(0.5 + t * 3.4, 0.35 + t * 0.5 + g, 0) + o, 0.14 * (1 - t * 0.5) + h) - o;
            for (int k = 0; k < 4; k++) Rod(m, L(k / 4.0), L((k + 1) / 4.0), 0.17 * (1 - k * 0.15), 0.17 * (1 - (k + 1) * 0.15), Wood, 8, Flesh);
            for (int k = 0; k < 4; k++) Rod(m, L(0.16 + k * 0.045, -0.13, 0.12), L(0.2 + k * 0.045, 0.1, 0.16), 0.018, 0.012, Flesh, 4);
            for (int k = 0; k < 7; k++) { double t = r.In(0.4, 1), g = r.In(-0.7, 0.7); Rod(m, L(t), L(M.Min(1, t + 0.18), g, r.In(0.05, 0.45)), 0.035, 0.008, Wood * 1.15, 4); }
        }
        // La cerca que no aguantó.
        if (len > 50)
            for (int k = -3; k <= 3; k++)
            {
                var s = Along(len * 0.5, k * 0.95);
                bool broken = M.Abs(k) < 2;
                double lean = broken ? r.In(0.35, 0.9) : r.In(-0.06, 0.06), h = broken ? r.In(0.28, 0.5) : 0.8;
                Rod(m, s.At(0, 0, -0.1), s.At(lean * h, 0, h * M.Cos(lean)), 0.055, 0.05, Plank, 5, Flesh);
                if (k == 3) continue;
                var n = Along(len * 0.5, (k + 1) * 0.95);
                foreach (var y in new[] { 0.3, 0.6 })
                {
                    if (!broken && M.Abs(k + 1) >= 2) Rod(m, s.At(0.06, 0, y), n.At(0.06, 0, y), 0.035, 0.035, Plank * 1.1, 4);
                    else { double f = r.In(0.3, 1.4), g = r.In(-0.3, 0.3); Rod(m, On(s.At(f, g, 0) + o, 0.04) - o, On(s.At(f + r.In(-0.5, 0.5), g + 0.75, 0) + o, 0.05) - o, 0.035, 0.03, Plank * 1.1, 4, Flesh); }
                }
            }
    }

    // ── Adentro ────────────────────────────────────────────────────────
    static void Den(LairLook look, LairSite site, double size, System.Func<Vector3, double> density, Rand r)
    {
        var o = look.In;
        var up = site.Up;
        var inward = site.Nest - site.Door;
        // El piso de verdad bajo un punto de la cámara (null: ahí hay pared).
        Vector3 On(Vector3 p, double over = 0)
        {
            var d = p.Normalized();
            double h = o.Length + 0.9;
            if (density(d * h) > 0) return null;
            for (int k = 0; k < 40 && density(d * (h - 0.05)) <= 0; k++) h -= 0.05;
            return d * (h + over);
        }
        var nest = new Spot((On(site.Nest) ?? site.Nest) - o, up, inward);
        var m = look.Inside;
        // El nido: ramas en corona, cruzadas, y paja adentro.
        double big = 0.95 * size + 0.35;
        for (int k = 0; k < 90; k++)
        {
            double a = r.In(0, M.Tau), q = big * r.In(0.82, 1.18), turn = a + M.PI / 2 + r.In(-0.5, 0.5), l = r.In(0.3, 0.75), h = r.In(0.03, 0.34) * (1.1 - M.Abs(q / big - 1) * 2);
            double x = q * M.Cos(a), y = q * M.Sin(a), lift = r.In(-0.08, 0.16);
            Rod(m, nest.At(x - l * M.Cos(turn), y - l * M.Sin(turn), h), nest.At(x + l * M.Cos(turn), y + l * M.Sin(turn), h + lift), r.In(0.018, 0.045), 0.012, Wood * r.In(0.85, 1.5), 4, Flesh);
        }
        for (int k = 0; k < 110; k++)
        {
            double a = r.In(0, M.Tau), q = big * M.Sqrt(r.Next()) * 0.95, t = r.In(0, M.Tau), l = r.In(0.1, 0.26);
            var c = nest.At(q * M.Cos(a), q * M.Sin(a), r.In(0.015, 0.05));
            var d = nest.F * M.Cos(t) + nest.R * M.Sin(t); var w = up.Cross(d) * 0.02;
            m.Tri(c - d * l - w, c + d * l, c - d * l + w, Straw, Straw * 1.1, Straw); m.Tri(c - d * l - w, c - d * l + w, c + d * l, Straw, Straw, Straw * 1.1);
        }
        // Huesos por el piso, más junto a las paredes; una osamenta entera.
        var flat = new Spot(Vector3.Create(0.0, 0.0, 0.0), up, inward);
        for (int k = 0; k < 34; k++)
        {
            double a = r.In(0, M.Tau), q = site.Radius * r.In(0.3, 0.9);
            if (On(flat.At(q * M.Cos(a), q * M.Sin(a), 0) + o, 0.03) is not { } p) continue;
            var s = new Spot(p - o, up, flat.F * M.Cos(a * 3) + flat.R * M.Sin(a * 3));
            if (k % 11 == 4) Skull(m, s, r.In(0.28, 0.45));
            else { double l = r.In(0.1, 0.3); LongBone(m, s.At(-l, 0, 0), s.At(l, 0, r.In(0, 0.05)), r.In(0.02, 0.04)); }
        }
        double wing = site.Id % 2 == 0 ? 1 : -1;
        if (On(flat.At(-0.35 * site.Radius, wing * 0.55 * site.Radius, 0) + o) is { } carcass)
        {
            var s = new Spot(carcass - o, up, flat.F + flat.R * 0.4);
            for (int k = 0; k < 5; k++) for (int e = -1; e <= 1; e += 2) Rib(m, s, k * 0.24 - 0.5, e, 0.55 - 0.05 * M.Abs(k - 2), 0.03);
            Rod(m, s.At(-0.8, 0, 0.03), s.At(0.7, 0, 0.05), 0.04, 0.035, Bone * 0.92);
            Skull(m, new Spot(s.At(1.0, 0.1, 0), up, s.F + s.R * 0.3), 0.36);
        }
        // Zarpazos en el piso de la entrada.
        for (int g = 0; g < 3; g++)
            for (int k = 0; k < 4; k++)
            {
                var at = flat.At(-0.62 * site.Radius + g * 0.9, (g - 1) * 1.1 + k * 0.1, 0) + o;
                if (On(at, 0.012) is not { } p || On(at + flat.F * 0.55 + flat.R * 0.12, 0.012) is not { } q) continue;
                var w = flat.R * 0.022;
                Face(m, p - up - o, p - o, q - w - o, q + w - o, Mud); Face(m, p - up - o, p - o, (p + q) * 0.5 + w - o, q + w - o, Mud);
            }
        // Hongos que alumbran apenas, al pie de la pared.
        var lamps = new List<Vector3>();
        for (int k = 0; k < 5; k++)
        {
            double a = 0.7 + k * M.Tau / 5 + r.In(-0.25, 0.25);
            Vector3 foot = null;
            for (double q = site.Radius * 0.55; q < site.Radius + 1.5; q += 0.25) { if (On(flat.At(q * M.Cos(a), q * M.Sin(a), 0) + o) is not { } p) break; foot = p; }
            if (foot is null) continue;
            var s = new Spot(foot - o, up, flat.F);
            for (int n = 0; n < 7; n++)
            {
                double x = r.In(-0.35, 0.35), y = r.In(-0.35, 0.35), h = r.In(0.08, 0.3), c = h * 0.42;
                Rod(m, s.At(x, y, -0.05), s.At(x, y, h), 0.014, 0.011, Bone * 0.8, 4);
                Rod(look.Glow, s.At(x, y, h - c * 0.2), s.At(x, y, h + c * 0.5), c, c * 0.25, Glowing * r.In(0.7, 1.1), 7);
            }
            lamps.Add(foot + up * 0.7);
        }
        look.Lamps = lamps.ToArray();
        // Lo que se llevó: sacos, un cajón roto, una rueda de carro.
        var h0 = look.Hoard;
        var store = new Spot((On(site.Store) ?? site.Store) - o, up, site.Store - site.Floor);
        for (int k = 0; k < 4; k++)
        {
            double x = 0.5 + 0.25 * (k % 2), y = (k - 1.5) * 0.48, s = r.In(0.2, 0.27);
            Rod(h0, store.At(x, y, -0.02), store.At(x, y, s * 0.8), s * 0.95, s * 1.1, Cloth * r.In(0.8, 1.15), 8);
            Rod(h0, store.At(x, y, s * 0.8), store.At(x + 0.03, y, s * 1.55), s * 1.1, s * 0.3, Cloth, 8);
            Rod(h0, store.At(x + 0.03, y, s * 1.5), store.At(x + 0.05, y, s * 1.9), s * 0.22, s * 0.38, Cloth * 1.1, 7);
        }
        for (int k = 0; k < 9; k++)
        {
            double a = r.In(-0.5, 0.5), x = -0.25 + r.In(-0.3, 0.3), y = r.In(-0.9, -0.3);
            Rod(h0, store.At(x - 0.3 * M.Cos(a), y - 0.3 * M.Sin(a), 0.03 + k * 0.03), store.At(x + 0.3 * M.Cos(a), y + 0.3 * M.Sin(a), 0.05 + k * 0.035), 0.04, 0.035, Plank, 4, Flesh);
        }
        Vector3 W(double a, double q) => store.At(0.05 + 0.28 * M.Sin(a) * q / 0.42 * 0.35, 0.75 + M.Cos(a) * q, 0.42 + M.Sin(a) * q * 0.94);
        for (int k = 0; k < 12; k++) Rod(h0, W(k * M.Tau / 12, 0.42), W((k + 1) * M.Tau / 12, 0.42), 0.035, 0.035, Plank * 0.9, 4);
        for (int k = 0; k < 6; k++) Rod(h0, W(k * M.Tau / 6, 0.03), W(k * M.Tau / 6, 0.42), 0.022, 0.018, Plank * 1.1, 4);
    }

    /// <summary>La lanza clavada, de la herida (origen) hacia arriba (+Y).</summary>
    public static MeshArrays Spear()
    {
        var m = new MeshArrays();
        Vector3 Y(double y, double x = 0) => Vector3.Create(x, y, 0.0);
        Rod(m, Y(-0.12), Y(1.0, 0.03), 0.02, 0.018, Plank * 1.2, 5, Flesh);
        Rod(m, Y(0.02), Y(0.12), 0.03, 0.028, Vector3.Create(0.35, 0.05, 0.03), 6);
        return m;
    }
}
