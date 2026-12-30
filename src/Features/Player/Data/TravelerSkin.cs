#nullable disable
using V = System.Numerics.Vector3;
using System.Collections.Generic;
using Worldloom.Core.Skin;
namespace Worldloom.Features.Player.Data;

/// <summary>
/// El viajero como cuerpo y ropa de verdad (`personaje.md` §«Una sola piel»):
/// cada prenda es una piel fundida (`criaturas.md` §4.6.1) y sigue a las
/// mismas articulaciones de siempre. Medidas en u del modelo: 0,27 de alto.
/// </summary>
public sealed class TravelerSkin
{
    /// <summary>Tonos, en el orden de la paleta del modelo.</summary>
    public const int Skin = 0, Hair = 1, Tunic = 2, Pants = 3, Boots = 4, Scarf = 5;
    /// <summary>Articulaciones: tronco, cabeza, tres de la coleta y, por lado, hombro, codo, cadera y rodilla.</summary>
    public const int Torso = 0, Head = 1, Tail = 2, Limbs = 5, Joints = 13;
    public static int Shoulder(int side) => Limbs + side * 4;
    public static int Elbow(int side) => Limbs + side * 4 + 1;
    public static int Hip(int side) => Limbs + side * 4 + 2;
    public static int Knee(int side) => Limbs + side * 4 + 3;

    /// <summary>Qué se arma: entero, tronco y piernas (lo que ve su cámara) o un brazo.</summary>
    public enum Part { Whole, Body, ArmA, ArmB }

    static readonly V Trim = new(0.78f, 0.6f, 0.32f);
    readonly V[] _tone;
    readonly List<float> _out = [];
    readonly Part _part;
    TravelerSkin(V[] tone, Part part) { _tone = tone; _part = part; }

    /// <summary>Vértices de `SkinnedGeometry` (26 números), de a tres por cara.</summary>
    public static float[] Build(V[] tone, Part part)
    {
        var s = new TravelerSkin(tone, part);
        if (part is Part.Whole or Part.Body) { s.Legs(); s.Cloth(part == Part.Whole); }
        if (part == Part.Whole) { s.Face(); s.HairCut(); s.Neck(); }
        for (var side = 0; side < 2; side++)
            if (part == Part.Whole || part == Part.ArmA + side) s.Arm(side, part != Part.Whole);
        return [.. s._out];
    }

    // ── Piezas ──────────────────────────────────────────────────────────

    static float Ease(float a, float b, float x)
    {
        x = System.Math.Clamp((x - a) / (b - a), 0, 1);
        return x * x * (3 - 2 * x);
    }

    static ConePart Cone(V a, V b, float ra, float rb, float blend, System.Func<float, BoneMix> bones, System.Func<V, float, V> paint, float wide = 1, int group = -1) =>
        new() { A = a, B = b, Ra = ra, Rb = rb, Blend = blend, Weights = bones, Paint = paint, Axis = V.UnitX, Wide = wide, Group = group };

    void Legs()
    {
        for (var side = 0; side < 2; side++)
        {
            float x = side == 0 ? -1 : 1;
            int hip = Hip(side), knee = Knee(side);
            V h = new(x * 0.019f, -0.012f, 0), k = h + new V(0, -0.054f, 0), foot = k + new V(0, -0.054f, 0);
            // Pantalón: holgado arriba, se junta en la bota.
            var pants = new OneSkin { Shade = 0.012f };
            V Cloth(V p, float t) => _tone[Pants] * (1.08f - 0.16f * Ease(0.5f, 1, t));
            pants.Parts.Add(Cone(h + new V(-x * 0.003f, 0.006f, 0), h + new V(0, -0.03f, 0.001f), 0.0165f, 0.0145f, 0.01f, _ => BoneMix.One(hip), Cloth));
            pants.Parts.Add(Cone(h + new V(0, -0.03f, 0.001f), k + new V(0, 0.002f, 0.0015f), 0.0145f, 0.0125f, 0.01f, t => BoneMix.Two(hip, knee, 0.5f * Ease(0.6f, 1, t)), Cloth));
            pants.Parts.Add(Cone(k, k + new V(0, -0.016f, 0), 0.0123f, 0.0125f, 0.008f, t => BoneMix.Two(knee, hip, 0.5f * (1 - Ease(0, 0.5f, t))), Cloth));
            Add(pants, 230, Pants);
            // Bota: caña con vuelta, empeine y punta redonda.
            var boot = new OneSkin { Shade = 0.01f };
            var one = BoneMix.One(knee);
            V Leather(V p, float t) => _tone[Boots] * (p.Y < foot.Y - 0.0045f ? 0.55f : p.Y > k.Y - 0.0205f ? 1.45f : 1);
            boot.Parts.Add(Cone(k + new V(0, -0.0165f, 0), k + new V(0, -0.0195f, 0), 0.0142f, 0.0138f, 0.004f, _ => one, Leather));
            boot.Parts.Add(Cone(k + new V(0, -0.022f, 0), foot + new V(0, 0.006f, -0.002f), 0.0122f, 0.0098f, 0.006f, _ => one, Leather));
            boot.Parts.Add(Cone(foot + new V(0, 0.003f, -0.004f), foot + new V(x * 0.0015f, 0.0015f, 0.017f), 0.0098f, 0.0088f, 0.007f, _ => one, Leather, 1.12f));
            Add(boot, 330, Boots);
        }
    }

    void Cloth(bool sleeves)
    {
        var skin = new OneSkin { Shade = 0.016f };
        var chest = BoneMix.One(Torso);
        V Blue(V p, float t)
        {
            // El pecho, un poco más claro.
            return _tone[Tunic] * (0.94f + 0.14f * Ease(0, 0.075f, p.Y));
        }
        // Pecho, cintura y faldón: el faldón acompaña a los muslos.
        skin.Parts.Add(Cone(new(0, 0.03f, 0), new(0, 0.064f, -0.001f), 0.0215f, 0.0225f, 0.012f, _ => chest, Blue, 1.36f));
        skin.Parts.Add(Cone(new(0, 0.068f, -0.001f), new(0, 0.081f, -0.001f), 0.0185f, 0.011f, 0.012f, _ => chest, Blue, 1.5f));
        skin.Parts.Add(new Skirt { Weights = Hem, Paint = Blue, Blend = 0.008f });
        if (sleeves) for (var side = 0; side < 2; side++) Sleeve(skin, side, Blue);
        Add(skin, sleeves ? 950 : 620, Tunic);
        // Galón del ruedo: una cinta que sigue los pliegues.
        const int n = 54;
        for (var i = 0; i < n; i++)
        {
            V At(int k, float y, float o)
            {
                var a = k * 2 * System.MathF.PI / n;
                var r1 = Skirt.Radius(y, a) + o;
                return new(System.MathF.Cos(a) * r1 * 1.3f, y, System.MathF.Sin(a) * r1);
            }
            V a0 = At(i, -0.0245f, 0.0007f), a1 = At(i + 1, -0.0245f, 0.0007f), b0 = At(i, -0.0314f, 0.0007f), b1 = At(i + 1, -0.0314f, 0.0007f);
            V d0 = V.Normalize(new V(a0.X, 0.004f, a0.Z)), d1 = V.Normalize(new V(a1.X, 0.004f, a1.Z)), gold = Trim;
            Tri(a0, a1, b1, d0, d1, d1, gold, gold, gold, Scarf, Hem(a0), Hem(a1), Hem(b1));
            Tri(a0, b1, b0, d0, d1, d0, gold, gold, gold, Scarf, Hem(a0), Hem(b1), Hem(b0));
        }
        // Cinturón con hebilla y una bolsa al costado.
        Ring(new(0, 0.0165f, 0), 0.0305f, 0.0238f, 0.0034f, 0.0058f, _tone[Boots] * 0.95f, Boots, chest);
        var buckle = new V(0.85f, 0.63f, 0.25f);
        Box(new(0, 0.0165f, 0.0262f), new(0.0062f, 0.0056f, 0.0018f), buckle, Scarf, chest);
        var bag = new OneSkin { Shade = 0.008f };
        V Hide(V p, float t) => _tone[Boots] * (p.Y > 0.0055f ? 1.5f : 1.2f);
        bag.Parts.Add(Cone(new(-0.031f, 0.0065f, 0.007f), new(-0.0315f, -0.002f, 0.007f), 0.0068f, 0.0082f, 0.004f, _ => chest, Hide, 0.8f));
        Add(bag, 90, Boots);
    }

    // El ruedo se reparte entre el tronco y el muslo de su lado.
    static BoneMix Hem(V p)
    {
        var low = 0.62f * Ease(0.004f, -0.028f, p.Y);
        var right = Ease(-0.014f, 0.014f, p.X);
        var m = new BoneMix();
        m.Add(Torso, 1 - low);
        m.Add(Hip(0), low * (1 - right));
        m.Add(Hip(1), low * right);
        return m.Normalized();
    }

    /// <summary>El faldón: una campana que se abre hacia el ruedo y termina recta.</summary>
    sealed class Skirt : SkinPart
    {
        const float Top = 0.034f, Low = -0.031f;
        public System.Func<V, BoneMix> Weights;
        public System.Func<V, float, V> Paint;
        /// <summary>Radio a esa altura y vuelta: pliegues que crecen hacia abajo.</summary>
        public static float Radius(float y, float a)
        {
            var t = System.Math.Clamp((Top - y) / (Top - Low), 0, 1);
            return 0.022f + 0.0118f * System.MathF.Pow(t, 1.5f) + 0.0011f * t * System.MathF.Sin(a * 9);
        }
        public override float Distance(V p, out float t)
        {
            t = System.Math.Clamp((Top - p.Y) / (Top - Low), 0, 1);
            var a = System.MathF.Atan2(p.Z, p.X / 1.3f);
            var d = new V(p.X / 1.3f, 0, p.Z).Length() - Radius(p.Y, a);
            var cap = System.Math.Max(Low - p.Y, p.Y - Top);
            return System.Math.Max(d, cap);
        }
        public override BoneMix Bones(V p, float t) => Weights(p);
        public override V Color(V p, float t) => Paint(p, t);
        public override void Bounds(ref V min, ref V max)
        {
            min = V.Min(min, new(-0.046f, Low, -0.035f));
            max = V.Max(max, new(0.046f, Top, 0.035f));
        }
        public override float Area => 0.011f;
    }

    void Sleeve(OneSkin skin, int side, System.Func<V, float, V> paint)
    {
        float x = side == 0 ? -1 : 1;
        int sh = Shoulder(side), el = Elbow(side);
        V s = new(x * 0.04f, 0.072f, 0), e = s + new V(0, -0.044f, 0);
        skin.Parts.Add(Cone(s + new V(-x * 0.006f, 0.001f, 0), s + new V(0, -0.02f, 0), 0.0118f, 0.0112f, 0.011f,
            t => BoneMix.Two(sh, Torso, 0.45f * (1 - Ease(0, 0.5f, t))), paint, 1, side));
        skin.Parts.Add(Cone(s + new V(0, -0.02f, 0), e + new V(0, 0.002f, 0), 0.0112f, 0.0108f, 0.006f, t => BoneMix.Two(sh, el, 0.5f * Ease(0.55f, 1, t)), paint, 1, side));
        skin.Parts.Add(Cone(e, e + new V(0, -0.007f, 0.0005f), 0.0108f, 0.0122f, 0.005f, t => BoneMix.Two(el, sh, 0.5f * (1 - Ease(0, 1, t))),
            paint, 1, side));
    }

    void Arm(int side, bool alone)
    {
        float x = side == 0 ? -1 : 1;
        int el = Elbow(side);
        if (alone)
        {
            var sleeve = new OneSkin { Shade = 0.01f };
            Sleeve(sleeve, side, (_, _) => _tone[Tunic]);
            foreach (var p in sleeve.Parts) p.Group = -1;
            Add(sleeve, 260, Tunic);
        }
        V e = new(x * 0.04f, 0.028f, 0), hand = e + new V(0, -0.044f, 0);
        var bone = BoneMix.One(el);
        Ring(e + new V(0, -0.0125f, 0.0005f), 0.0129f, 0.0129f, 0.004f, 0.0022f, Trim, Scarf, bone);
        var arm = new OneSkin { Shade = 0.007f };
        // El antebrazo con muñequera de cuero, y la mano entrecerrada.
        V Tan(V p, float t) => _tone[Skin];
        arm.Parts.Add(Cone(e + new V(0, -0.006f, 0), e + new V(0, -0.034f, 0.001f), 0.0088f, 0.0064f, 0.004f, _ => bone, Tan));
        arm.Parts.Add(Cone(hand + new V(0, 0.005f, 0.0005f), hand + new V(0, -0.0035f, 0.001f), 0.0066f, 0.0074f, 0.004f, _ => bone, Tan, 0.74f));
        for (var f = 0; f < 4; f++)
        {
            var z = 0.0063f - f * 0.0040f;
            var knuckle = hand + new V(0, -0.0085f, z);
            arm.Parts.Add(Cone(knuckle, knuckle + new V(-x * 0.0022f, -0.0062f + 0.0007f * System.Math.Abs(f - 1.3f), -0.0002f), 0.0023f, 0.0018f, 0.0016f, _ => bone, Tan));
        }
        arm.Parts.Add(Cone(hand + new V(-x * 0.001f, 0.0015f, 0.0065f), hand + new V(-x * 0.0035f, -0.0065f, 0.0102f), 0.0027f, 0.002f, 0.003f, _ => bone, Tan));
        Add(arm, 420, Skin);
        var cuff = new OneSkin { Shade = 0.006f };
        V Hide(V p, float t) => _tone[Boots] * (System.Math.Abs(p.Y - e.Y + 0.0245f) < 0.0022f ? 1.5f : 1.05f);
        cuff.Parts.Add(Cone(e + new V(0, -0.0205f, 0.0006f), e + new V(0, -0.0295f, 0.001f), 0.0091f, 0.0081f, 0.002f, _ => bone, Hide));
        Add(cuff, 90, Boots);
    }

    static readonly V HeadAt = new(0, 0.098f, 0);
    OneSkin _face;

    void Face()
    {
        var bone = BoneMix.One(Head);
        var skin = _face = new OneSkin { Shade = 0.012f };
        V Tan(V p, float t)
        {
            // Mejillas y nariz con un poco de color.
            var q = p - HeadAt;
            var cheek = System.MathF.Exp(-((System.Math.Abs(q.X) - 0.0165f) * (System.Math.Abs(q.X) - 0.0165f) + (q.Y - 0.0165f) * (q.Y - 0.0165f)) / 0.000035f) * Ease(0.008f, 0.018f, q.Z);
            return _tone[Skin] * (V.One - new V(0.02f, 0.26f, 0.24f) * cheek);
        }
        skin.Parts.Add(Cone(HeadAt + new V(0, 0.0305f, -0.002f), HeadAt + new V(0, 0.0245f, 0.0005f), 0.0278f, 0.0272f, 0.01f, _ => bone, Tan, 0.98f));
        // Mandíbula y mentón.
        skin.Parts.Add(Cone(HeadAt + new V(0, 0.017f, 0.004f), HeadAt + new V(0, 0.0075f, 0.0115f), 0.0205f, 0.0095f, 0.012f, _ => bone, Tan, 1.08f));
        skin.Parts.Add(Cone(HeadAt + new V(0, 0.012f, -0.004f), new(0, 0.082f, -0.003f), 0.0105f, 0.0112f, 0.008f, t => BoneMix.Two(Head, Torso, Ease(0.3f, 1, t)), Tan));
        skin.Parts.Add(Cone(HeadAt + new V(0, 0.0225f, 0.0265f), HeadAt + new V(0, 0.0178f, 0.0292f), 0.0014f, 0.0021f, 0.0045f, _ => bone, Tan));
        foreach (var x in new[] { -1f, 1f })
            skin.Parts.Add(Cone(HeadAt + new V(x * 0.0268f, 0.018f, -0.002f), HeadAt + new V(x * 0.0292f, 0.0265f, -0.0045f), 0.0032f, 0.0046f, 0.002f, _ => bone, Tan, 0.55f));
        Add(skin, 780, Skin, 0.8f);
        // Ojos serenos, de tamaño humano, cejas y una boca chica.
        V white = new(0.97f, 0.96f, 0.93f), iris = new(0.2f, 0.36f, 0.4f), dark = new(0.035f, 0.025f, 0.03f);
        foreach (var x in new[] { -1f, 1f })
        {
            float ex = x * 0.0112f, ey = 0.0212f;
            Lens(ex, ey, 0.0044f, 0.0044f, 0.0002f, white, Skin);
            Lens(ex - x * 0.0005f, ey - 0.0002f, 0.0028f, 0.0041f, 0.0005f, iris, Skin);
            Lens(ex - x * 0.0005f, ey + 0.0003f, 0.0018f, 0.0026f, 0.0008f, dark, Skin);
            Lens(ex + 0.0006f, ey + 0.0016f, 0.0006f, 0.0007f, 0.0011f, V.One * 0.85f, Skin);
            // Pestaña de arriba y ceja.
            Stroke([(ex - x * 0.0048f, ey + 0.0022f, 0.0004f), (ex - x * 0.002f, ey + 0.0043f, 0.0008f), (ex + x * 0.0022f, ey + 0.0044f, 0.0010f), (ex + x * 0.0056f, ey + 0.0024f, 0.0006f)], 0.0008f, dark, Skin);
            Stroke([(ex - x * 0.005f, ey + 0.0098f, 0.0007f), (ex, ey + 0.0113f, 0.0012f), (ex + x * 0.0062f, ey + 0.0094f, 0.0005f)], 0.0008f, _tone[Hair] * 0.7f, Hair);
        }
        Stroke([(-0.0042f, 0.0098f, 0.0002f), (-0.0014f, 0.0089f, 0.0005f), (0.0016f, 0.0089f, 0.0005f), (0.0046f, 0.0102f, 0.0002f)], 0.0004f, _tone[Skin] * new V(0.5f, 0.3f, 0.28f), Skin);
    }

    void HairCut()
    {
        var bone = BoneMix.One(Head);
        var skin = new OneSkin { Shade = 0.012f };
        V Brown(V p, float t) => _tone[Hair] * (0.82f + 0.42f * Ease(0.012f, 0.056f, p.Y - HeadAt.Y) + 0.08f * System.MathF.Sin(System.MathF.Atan2(p.X, p.Z + 0.01f) * 16));
        V H(float x, float y, float z) => HeadAt + new V(x, y, z);
        void Lock(V a, V b, V c, float r)
        {
            skin.Parts.Add(Cone(a, b, r, r * 0.86f, 0.0045f, _ => bone, Brown));
            skin.Parts.Add(Cone(b, c, r * 0.86f, 0.0007f, 0.0025f, _ => bone, Brown));
        }
        skin.Parts.Add(Cone(H(0, 0.0355f, -0.0055f), H(0, 0.029f, -0.0085f), 0.0292f, 0.0285f, 0.006f, _ => bone, Brown, 1.03f));
        skin.Parts.Add(Cone(H(0, 0.02f, -0.012f), H(0, 0.006f, -0.0135f), 0.0225f, 0.011f, 0.008f, _ => bone, Brown, 1.1f));
        // Flequillo peinado a un lado, patillas y remolino.
        Lock(H(0.006f, 0.059f, 0.004f), H(-0.008f, 0.0515f, 0.0205f), H(-0.0195f, 0.034f, 0.0215f), 0.0068f);
        Lock(H(0.007f, 0.059f, 0.005f), H(0.0015f, 0.0505f, 0.0235f), H(-0.0065f, 0.0355f, 0.0282f), 0.0066f);
        Lock(H(0.008f, 0.059f, 0.004f), H(0.0125f, 0.051f, 0.0205f), H(0.0125f, 0.0365f, 0.0265f), 0.0064f);
        Lock(H(0.01f, 0.057f, 0), H(0.0215f, 0.048f, 0.0135f), H(0.0245f, 0.0325f, 0.0165f), 0.0066f);
        Lock(H(-0.02f, 0.045f, 0.006f), H(-0.0275f, 0.034f, 0.0085f), H(-0.0268f, 0.0105f, 0.0095f), 0.0062f);
        Lock(H(0.02f, 0.045f, 0.006f), H(0.0275f, 0.034f, 0.0085f), H(0.0268f, 0.0105f, 0.0095f), 0.0062f);
        Lock(H(0.002f, 0.06f, -0.012f), H(0.005f, 0.0675f, -0.016f), H(0.011f, 0.071f, -0.022f), 0.0045f);
        Lock(H(-0.016f, 0.018f, -0.02f), H(-0.02f, 0.008f, -0.02f), H(-0.024f, -0.001f, -0.022f), 0.007f);
        Lock(H(0.016f, 0.018f, -0.02f), H(0.02f, 0.008f, -0.02f), H(0.024f, -0.001f, -0.022f), 0.007f);
        Add(skin, 900, Hair, 0.45f);
        // La coleta: un tubo que se dobla en sus tres articulaciones.
        V at = H(0, 0.045f, -0.028f);
        var band = BoneMix.One(Tail);
        List<(V, float, V, BoneMix)> tube = [];
        for (var i = 0; i <= 12; i++)
        {
            var t = i / 12f;
            var link = t * 3;
            var k = System.Math.Min((int)link, 2);
            var f = link - k;
            var r = 0.0055f + 0.0085f * System.MathF.Sin(System.MathF.PI * System.MathF.Pow(t, 0.75f)) * (1 - 0.25f * t);
            if (i == 12) r = 0.0004f;
            var mix = k == 0 || f >= 0.5f ? BoneMix.One(Tail + k) : BoneMix.Two(Tail + k, Tail + k - 1, 0.5f - f);
            tube.Add((at + new V(0, 0.004f - 0.104f * t, -0.004f * System.MathF.Sin(System.MathF.PI * t)), r, _tone[Hair] * (1.12f - 0.4f * t), mix));
        }
        Tube(tube, 9, Hair, 0.5f);
        Tube([(at + new V(0, 0.006f, 0.0015f), 0.0066f, _tone[Scarf], band), (at + new V(0, -0.002f, 0), 0.0072f, _tone[Scarf], band)], 9, Scarf, 0.7f);
    }

    /// <summary>La bufanda: una vuelta gruesa y una punta que cae por la espalda.</summary>
    void Neck()
    {
        var bone = BoneMix.One(Torso);
        var skin = new OneSkin { Shade = 0.008f };
        V Red(V p, float t) => _tone[Scarf] * (0.86f + 0.2f * Ease(0.076f, 0.094f, p.Y) + 0.06f * System.MathF.Sin(System.MathF.Atan2(p.X, p.Z) * 7 + p.Y * 500));
        const int n = 10;
        V On(int i)
        {
            var a = i * 2 * System.MathF.PI / n;
            return new V(System.MathF.Sin(a) * 0.0195f, 0.0858f - 0.0035f * System.MathF.Cos(a), System.MathF.Cos(a) * 0.0165f - 0.0005f);
        }
        for (var i = 0; i < n; i++) skin.Parts.Add(Cone(On(i), On(i + 1), 0.0074f, 0.0074f, 0.003f, _ => bone, Red));
        skin.Parts.Add(Cone(new(0.009f, 0.082f, -0.0195f), new(0.0135f, 0.052f, -0.0275f), 0.0062f, 0.0078f, 0.004f, _ => bone, Red, 1.25f));
        Add(skin, 420, Scarf, 0.6f);
    }

    // ── Mallas ──────────────────────────────────────────────────────────

    void Add(OneSkin skin, int quads, int tone, float soft = 0.7f)
    {
        skin.Build(quads);
        foreach (var (a, b, c) in skin.Triangles)
        {
            V pa = skin.Points[a], pb = skin.Points[b], pc = skin.Points[c];
            var flat = V.Cross(pb - pa, pc - pa);
            if (flat.LengthSquared() < 1e-20f) continue;
            flat = V.Normalize(flat);
            V N(int i) => V.Normalize(flat + (skin.Normals[i] - flat) * soft);
            Put(pa, N(a), skin.Colors[a], tone, skin.Mixes[a]);
            Put(pb, N(b), skin.Colors[b], tone, skin.Mixes[b]);
            Put(pc, N(c), skin.Colors[c], tone, skin.Mixes[c]);
        }
    }

    void Put(V p, V n, V c, int tone, BoneMix m)
    {
        System.ReadOnlySpan<float> v = [p.X, p.Y, p.Z, n.X, n.Y, n.Z, (tone + 0.5f) / 8, 0.5f, 0, 0, c.X, c.Y, c.Z, 1, 1, 0, 0, 1,
            m.A, m.B, m.C, m.D, m.Wa, m.Wb, m.Wc, m.Wd];
        _out.AddRange(v);
    }

    void Tri(V a, V b, V c, V na, V nb, V nc, V ca, V cb, V cc, int tone, BoneMix ma, BoneMix mb, BoneMix mc)
    {
        // La cara mira hacia donde miran sus normales.
        if (V.Dot(V.Cross(b - a, c - a), na + nb + nc) < 0) (b, c, nb, nc, cb, cc, mb, mc) = (c, b, nc, nb, cc, cb, mc, mb);
        Put(a, na, ca, tone, ma); Put(b, nb, cb, tone, mb); Put(c, nc, cc, tone, mc);
    }

    void Tube(List<(V At, float R, V Col, BoneMix Mix)> rings, int sides, int tone, float soft)
    {
        for (var q = 0; q + 1 < rings.Count; q++)
            for (var k = 0; k < sides; k++)
            {
                V D(int i) { var a = i * 2 * System.MathF.PI / sides; return new(System.MathF.Sin(a), 0, System.MathF.Cos(a)); }
                var (r0, r1) = (rings[q], rings[q + 1]);
                V d0 = D(k), d1 = D(k + 1), mid = V.Normalize(d0 + d1);
                var slope = new V(0, (r1.R - r0.R) / System.Math.Max((r0.At - r1.At).Length(), 1e-5f), 0);
                V n0 = V.Normalize(V.Lerp(mid, d0, soft) + slope), n1 = V.Normalize(V.Lerp(mid, d1, soft) + slope);
                V a = r0.At + d0 * r0.R, b = r0.At + d1 * r0.R, c = r1.At + d1 * r1.R, d = r1.At + d0 * r1.R;
                Tri(a, b, c, n0, n1, n1, r0.Col, r0.Col, r1.Col, tone, r0.Mix, r0.Mix, r1.Mix);
                Tri(a, c, d, n0, n1, n0, r0.Col, r1.Col, r1.Col, tone, r0.Mix, r1.Mix, r1.Mix);
            }
    }

    // Una banda plana alrededor del tronco.
    void Ring(V at, float rx, float rz, float thick, float half, V col, int tone, BoneMix m)
    {
        const int n = 20;
        V D(int i) { var a = i * 2 * System.MathF.PI / n; return new(System.MathF.Sin(a), 0, System.MathF.Cos(a)); }
        for (var i = 0; i < n; i++)
        {
            V d0 = D(i), d1 = D(i + 1), out0 = at + new V(d0.X * rx, 0, d0.Z * rz), out1 = at + new V(d1.X * rx, 0, d1.Z * rz);
            V up = new(0, half, 0), in0 = out0 - d0 * thick, in1 = out1 - d1 * thick;
            Tri(out0 - up, out1 - up, out1 + up, d0, d1, d1, col, col, col, tone, m, m, m);
            Tri(out0 - up, out1 + up, out0 + up, d0, d1, d0, col, col, col, tone, m, m, m);
            foreach (var y in new[] { -1f, 1f })
            {
                Tri(out0 + up * y, out1 + up * y, in1 + up * y, V.UnitY * y, V.UnitY * y, V.UnitY * y, col, col, col, tone, m, m, m);
                Tri(out0 + up * y, in1 + up * y, in0 + up * y, V.UnitY * y, V.UnitY * y, V.UnitY * y, col, col, col, tone, m, m, m);
            }
        }
    }

    void Box(V at, V half, V col, int tone, BoneMix m)
    {
        foreach (var n in new[] { V.UnitX, -V.UnitX, V.UnitY, -V.UnitY, V.UnitZ, -V.UnitZ })
        {
            V u = System.Math.Abs(n.Y) > 0.5f ? V.UnitX : V.UnitY, w = V.Cross(n, u), c = at + n * half;
            V a = c + (u + w) * half, b = c + (u - w) * half, d = c - (u + w) * half, e = c - (u - w) * half;
            Tri(a, b, d, n, n, n, col, col, col, tone, m, m, m);
            Tri(a, d, e, n, n, n, col, col, col, tone, m, m, m);
        }
    }

    // Un punto de la cara: baja en línea recta hasta la piel.
    V OnFace(float x, float y, float lift)
    {
        var p = HeadAt + new V(x, y, 0.05f);
        for (var i = 0; i < 12; i++) p.Z -= _face.Distance(p) * 0.9f;
        return p + new V(0, 0, lift);
    }

    void Lens(float x, float y, float rx, float ry, float lift, V col, int tone)
    {
        var m = BoneMix.One(Head);
        const int n = 14;
        V n0 = V.Normalize(new(x * 14, 0, 1));
        V P(int i) { var a = i * 2 * System.MathF.PI / n; return OnFace(x + rx * System.MathF.Cos(a), y + ry * System.MathF.Sin(a), lift); }
        var mid = OnFace(x, y, lift + 0.0002f);
        for (var i = 0; i < n; i++) Tri(mid, P(i), P(i + 1), n0, n0, n0, col, col, col, tone, m, m, m);
    }

    // Un trazo sobre la cara: puntos (x, y, medio ancho).
    void Stroke((float X, float Y, float W)[] at, float lift, V col, int tone)
    {
        var m = BoneMix.One(Head);
        for (var i = 0; i + 1 < at.Length; i++)
        {
            var (p, q) = (at[i], at[i + 1]);
            for (var s = 0; s < 3; s++)
            {
                (float X, float Y, float W) L(float f) => (p.X + (q.X - p.X) * f, p.Y + (q.Y - p.Y) * f, p.W + (q.W - p.W) * f);
                var (u, v) = (L(s / 3f), L((s + 1) / 3f));
                V a = OnFace(u.X, u.Y - u.W, lift), b = OnFace(v.X, v.Y - v.W, lift), c = OnFace(v.X, v.Y + v.W, lift), d = OnFace(u.X, u.Y + u.W, lift);
                Tri(a, b, c, V.UnitZ, V.UnitZ, V.UnitZ, col, col, col, tone, m, m, m);
                Tri(a, c, d, V.UnitZ, V.UnitZ, V.UnitZ, col, col, col, tone, m, m, m);
            }
        }
    }
}
