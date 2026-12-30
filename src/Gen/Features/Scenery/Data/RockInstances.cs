// Traducido de features/scenery/data/rock_instances.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;

public static partial class RockInstancesLib
{
    /// <summary>Los biomas con pasto, donde algunas piedras lo llevan encima.</summary>
    public static readonly DartSet<Biome> GrassyBiomes = DartSet<Biome>.Of(new Biome[] { Biome.Meadow, Biome.Forest, Biome.Hills, Biome.ColdForest });
    /// <summary>Qué parte de las piedras de un bioma con pasto lo lleva encima.</summary>
    public const double GrassTopShare = 0.3;
    /// <summary>
    /// La marca del pasto en el canal del musgo: 1 + cuánto (0,2). El
    /// material pinta solo un parche irregular de la cara de arriba (casi
    /// plana), no la tapa entera (pedido: «poquito»).
    /// </summary>
    public const double GrassCapAmount = 1.2;
    public static readonly (double Amount, Vector3 Color) _noMoss = (Amount: 0.0, Color: Vector3.Create(0.4, 0.38, 0.3));
    /// <summary>
    /// Musgo verde donde es húmedo, liquen ocre donde es seco, casi nada en
    /// el frío (`scenery_v2.md` §2).
    /// </summary>
    public static readonly DartMap<Biome, (double Amount, Vector3 Color)> _moss = new DartMap<Biome, (double Amount, Vector3 Color)>
    {
        { Biome.Forest, (Amount: 0.85, Color: Vector3.Create(0.16, 0.32, 0.07)) },
        { Biome.Swamp, (Amount: 0.9, Color: Vector3.Create(0.18, 0.3, 0.08)) },
        { Biome.ColdForest, (Amount: 0.6, Color: Vector3.Create(0.18, 0.3, 0.12)) },
        { Biome.Meadow, (Amount: 0.45, Color: Vector3.Create(0.2, 0.36, 0.08)) },
        { Biome.Hills, (Amount: 0.4, Color: Vector3.Create(0.22, 0.36, 0.1)) },
        { Biome.DryGrass, (Amount: 0.35, Color: Vector3.Create(0.45, 0.4, 0.2)) },
        { Biome.Plateau, (Amount: 0.3, Color: Vector3.Create(0.48, 0.42, 0.22)) },
        { Biome.Rock, (Amount: 0.25, Color: Vector3.Create(0.45, 0.42, 0.28)) },
        { Biome.Cliffs, (Amount: 0.2, Color: Vector3.Create(0.45, 0.42, 0.28)) },
        { Biome.Tundra, (Amount: 0.12, Color: Vector3.Create(0.4, 0.42, 0.3)) },
    };

    /// <summary>
    /// Arma el registro de una piedra de [width] de ancho en [ground] (sobre
    /// el suelo, con "arriba" [up]) y lo agrega a [out]. Todo lo demás sale
    /// de [seed]: la misma piedra en el mismo lugar para todos. Devuelve su
    /// "arriba" (ya inclinado), su variante y su base, para armar su forma
    /// sólida.
    ///
    /// [footDrop]: cuánto baja el suelo en su huella (a 0,9 del ancho) bajo
    /// [ground]. Si su forma no alcanza a enterrarse ahí, la piedra se hunde
    /// lo que falta más 0,1 del ancho (lo que baja entre las muestras): en
    /// una ladera el borde de abajo flotaba (hasta 0,37 u en una roca de 3,2).
    /// </summary>
    public static (Vector3 Base, Vector3 Up, long Variant) AddRock(DartList<double> @out, Vector3 ground, Vector3 up, double yaw, double width, Biome biome, long seed, long worldSeed, double footDrop = 0.0, Vector3 grass = null)
    {
        long seed0 = worldSeed;
        var rng = new DartRandom(seed);
        bool big = width >= SceneryFade.BigRockWidth;
        long variant = RockInstancesLib._pickVariant(rng, biome, big: big);
        // Algo inclinada, como caída ahí (las losas, menos). Poco: la base se
        // hunde un 40 % del alto y con más inclinación un borde quedaba en el
        // aire (§20).
        double tilt = (rng.NextDouble() - 0.5) * (RockVariantsLib.SlabVariants.Contains(variant) ? 0.16 : 0.34);
        double tiltYaw = rng.NextDouble() * 2L * System.Math.PI;
        var t1 = RockInstancesLib._tangent(up);
        var t2 = up.Cross(t1);
        var lean = (t1 * System.Math.Cos(tiltYaw)) + (t2 * System.Math.Sin(tiltYaw));
        var rockUp = ((up * System.Math.Cos(tilt)) + (lean * System.Math.Sin(tilt)));
        rockUp.Normalize();
        var r1 = RockInstancesLib._tangent(rockUp);
        var r2 = rockUp.Cross(r1);
        var x = (r1 * System.Math.Cos(yaw)) + (r2 * System.Math.Sin(yaw));
        // (x, arriba, z) de mano derecha: si no, la piedra sale espejada y sus
        // caras miran hacia adentro.
        var z = x.Cross(rockUp);
        double sink = System.Math.Max(0.0, footDrop + 0.1 * width + RockVariantsLib.RockVariantBottom(seed0, variant) * width);
        var @base = ground - (up * sink);
        double tone = 0.88 + rng.NextDouble() * 0.24;
        var stone = RockInstancesLib.RockStoneColor(biome, rng.NextDouble()) * tone;
        (double Amount, Vector3 Color) moss = RockInstancesLib._moss.Get(biome) ?? RockInstancesLib._noMoss;
        double mossAmount = moss.Amount * (0.6 + 0.6 * rng.NextDouble());
        // Pasto encima (pedido del dueño, `scenery_v2.md` §20.7): algunas, al
        // azar por su semilla, donde el bioma tiene pasto. Va en el mismo
        // musgo (las caras que miran arriba): del color del pasto del suelo y
        // solo en la cara de arriba. Su propia tirada: lo demás no cambia.
        if ((grass is not null) && RockInstancesLib.HasGrassOnTop(biome, seed))
        {
            moss = (Amount: 0.0, Color: RockInstancesLib.GrassCapColor(grass));
            mossAmount = RockInstancesLib.GrassCapAmount;
        }
        var o1_ = @out;
        o1_.AddAll(DartList<double>.Of(new double[] { x.X * width, x.Y * width, x.Z * width, 0.0 }));
        o1_.AddAll(DartList<double>.Of(new double[] { rockUp.X * width, rockUp.Y * width, rockUp.Z * width, 0.0 }));
        o1_.AddAll(DartList<double>.Of(new double[] { z.X * width, z.Y * width, z.Z * width, 0.0 }));
        o1_.AddAll(DartList<double>.Of(new double[] { @base.X, @base.Y, @base.Z, 1.0 }));
        o1_.AddAll(DartList<double>.Of(new double[]
        {
            0.0,
            big ? SceneryFade.BigRockOutStart : SceneryFade.SmallRockOutStart,
            big ? SceneryFade.BigRockOutEnd : SceneryFade.SmallRockOutEnd,
            0.0,
        }));
        // Color de piedra cálido (§20): gris tibio a ocre según el bioma.
        o1_.AddAll(DartList<double>.Of(new double[] { stone.X, stone.Y, stone.Z, mossAmount }));
        // Las piedras no se mecen con el viento: w = −alto de la piedra (u),
        // para el gorro de musgo (§3.15 de vegetacion_matematica.md).
        o1_.AddAll(DartList<double>.Of(new double[]
        {
            moss.Color.X,
            moss.Color.Y,
            moss.Color.Z,
            (-RockVariantsLib.RockVariantHeight(seed0, variant)) * width,
        }));
        o1_.AddAll(DartList<double>.Of(new double[]
        {
            (double)variant,
            RockVariantsLib.RockVariantHeight(seed0, variant) * width,
            0.0,
            0.0,
        }));
        return (Base: @base, Up: rockUp, Variant: variant);
    }

    /// <summary>La piedra de [seed] lleva pasto encima (en un bioma que lo tiene).</summary>
    public static bool HasGrassOnTop(Biome biome, long seed)
    {
        return RockInstancesLib.GrassyBiomes.Contains(biome) && new DartRandom(seed ^ 0x5A17).NextDouble() < RockInstancesLib.GrassTopShare;
    }

    /// <summary>
    /// El pasto de arriba: el color del suelo, apenas más claro (como
    /// la punta del pasto al sol).
    /// </summary>
    public static Vector3 GrassCapColor(Vector3 ground)
    {
        return Vector3.Create(ground.X * 0.95 + 0.03, ground.Y * 0.95 + 0.03, ground.Z * 1.1 + 0.015);
    }

    /// <summary>
    /// Color propio de una piedra (§20): entre gris tibio y ocre, con [t]
    /// (0..1) al azar. En lo seco tira a ocre; en el frío, a gris parejo.
    /// Nunca el gris azulado de antes (se leía azul marino en sombra).
    /// </summary>
    public static Vector3 RockStoneColor(Biome biome, double t)
    {
        var grey = Vector3.Create(0.44, 0.41, 0.36);
        var ochre = Vector3.Create(0.52, 0.43, 0.3);
        var cold = Vector3.Create(0.43, 0.42, 0.4);
        double ochreShare = ((double)(biome switch
        {
            var c2_ when (((c2_ == Biome.DryGrass || c2_ == Biome.Plateau) || c2_ == Biome.Rock) || c2_ == Biome.Cliffs) => 0.35 + 0.65 * t,
            var c3_ when (c3_ == Biome.Tundra || c3_ == Biome.ColdForest) => 0.0,
            _ => 0.6 * t * t,
        }));
        Vector3 @base = ((biome == Biome.Tundra) || (biome == Biome.ColdForest)) ? grey + ((cold - grey) * t) : grey;
        return @base + ((ochre - @base) * ochreShare);
    }

    public static long _pickVariant(DartRandom rng, Biome biome, bool big)
    {
        bool flatLand = (biome == Biome.Plateau) || (biome == Biome.Cliffs) || (biome == Biome.Rock);
        double r = rng.NextDouble();
        DartList<long> pool = default;
        if (flatLand && r < 0.55)
        {
            pool = RockVariantsLib.SlabVariants;
        }
        else if (big)
        {
            pool = RockVariantsLib.BoulderVariants;
        }
        else
        {
            pool = RockVariantsLib.RoundRockVariants;
        }
        return pool[rng.NextInt(pool.Length)];
    }

    // El mismo eje que usa el choque exacto (`RockHull`, §20.6).
    public static Vector3 _tangent(Vector3 up)
    {
        return RockHull.Tangent(up);
    }
}
