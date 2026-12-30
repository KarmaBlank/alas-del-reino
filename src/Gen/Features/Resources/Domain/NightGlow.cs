// Traducido de features/resources/domain/night_glow.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>
/// Las plantas que brillan de noche (`scenery_v2.md` §21): tres especies
/// chicas del suelo, repartidas por semilla en la rejilla de los nodos
/// chicos (`SmallNodeField`). Su especie va en `ResourceNode.species`.
/// </summary>
public sealed partial class GlowSpecies : DartEnum
{
    /// <summary>Hongo de luz: sombrerito cian, en racimos de 3.</summary>
    public static readonly GlowSpecies Mushroom = new("mushroom", 0);
    /// <summary>Flor de luna: corola verde agua, en las orillas y el pantano.</summary>
    public static readonly GlowSpecies Flower = new("flower", 1);
    /// <summary>Helecho de luz: puntas de las hojas verdes.</summary>
    public static readonly GlowSpecies Fern = new("fern", 2);
    /// <summary>
    /// Hongo de cueva (§21.4): como el de luz pero azul y siempre encendido
    /// (en la cueva siempre es de noche).
    /// </summary>
    public static readonly GlowSpecies CaveMushroom = new("caveMushroom", 3);
    /// <summary>
    /// Flor de cueva (`picar.md` §15.3): corola violeta, alrededor de la
    /// poza de las cavernas; siempre encendida.
    /// </summary>
    public static readonly GlowSpecies CaveFlower = new("caveFlower", 4);

    public static readonly DartList<GlowSpecies> Values = DartList<GlowSpecies>.Unmodifiable(new GlowSpecies[] { Mushroom, Flower, Fern, CaveMushroom, CaveFlower });

    private GlowSpecies(string enumName, long enumIndex) : base(enumName, enumIndex) { }

    /// <summary>Brilla también de día.</summary>
    public bool AlwaysOn
    {
        get => (this == GlowSpecies.CaveMushroom) || (this == GlowSpecies.CaveFlower);
    }

    /// <summary>El color del brillo (lineal), a pleno de noche.</summary>
    public Vector3 Glow
    {
        get => ((Vector3)(this switch
        {
            var c1_ when c1_ == GlowSpecies.Mushroom => Vector3.Create(0.25, 0.85, 1.0),
            var c2_ when c2_ == GlowSpecies.Flower => Vector3.Create(0.35, 1.0, 0.8),
            var c3_ when c3_ == GlowSpecies.Fern => Vector3.Create(0.45, 1.0, 0.45),
            var c4_ when c4_ == GlowSpecies.CaveMushroom => Vector3.Create(0.3, 0.6, 1.0),
            var c5_ when c5_ == GlowSpecies.CaveFlower => Vector3.Create(0.78, 0.42, 1.0),
        }));
    }

    /// <summary>
    /// Tamaño del halo y del charco de luz (× el de siempre). La flor de
    /// cueva brilla ella misma y su halo es apenas un resplandor (§15.3).
    /// El hongo de cueva, a la mitad: decenas de halos juntos hacían un velo
    /// lechoso sobre la caverna (`cuevas_v2.md` §7).
    /// </summary>
    public double Halo
    {
        get => ((double)(this switch
        {
            var c6_ when c6_ == GlowSpecies.CaveFlower => 0.3,
            var c7_ when c7_ == GlowSpecies.CaveMushroom => 0.5,
            _ => 1.0,
        }));
    }

    /// <summary>Cuánto brilla la planta misma (× el de siempre).</summary>
    public double Bright
    {
        get => (this == GlowSpecies.CaveFlower) ? 1.6 : 1.0;
    }

    public string Label
    {
        get => ((string)(this switch
        {
            var c9_ when c9_ == GlowSpecies.Mushroom => "Hongo de luz",
            var c10_ when c10_ == GlowSpecies.Flower => "Flor de luna",
            var c11_ when c11_ == GlowSpecies.Fern => "Helecho de luz",
            var c12_ when c12_ == GlowSpecies.CaveMushroom => "Hongo de cueva",
            var c13_ when c13_ == GlowSpecies.CaveFlower => "Flor de cueva",
        }));
    }

    public static GlowSpecies Of(long species)
    {
        return Values[D.Clamp(species, 0L, Values.Length - 1)];
    }
}

/// <summary>Dónde y cuánto brillan.</summary>
public static partial class GlowPlants
{
    /// <summary>
    /// Probabilidad por celda de la rejilla chica (~3,2 u) de cada bioma,
    /// en las celdas donde no salió otra cosa.
    /// </summary>
    public static readonly DartMap<Biome, double> Odds = new DartMap<Biome, double> { { Biome.Forest, 0.035 }, { Biome.ColdForest, 0.02 }, { Biome.Swamp, 0.07 } };
    /// <summary>
    /// En la orilla (tierra a menos de ~0,4 % del relieve sobre el agua):
    /// flores de luna.
    /// </summary>
    public const double ShoreOdds = 0.03;

    /// <summary>
    /// Qué especie sale en [biome] con la tirada [roll] (0..1); [shore]:
    /// en la orilla.
    /// </summary>
    public static GlowSpecies SpeciesFor(Biome biome, double roll, bool shore = false)
    {
        if (shore)
        {
            return GlowSpecies.Flower;
        }
        return ((GlowSpecies)(biome switch
        {
            var c14_ when c14_ == Biome.Swamp => DartList<GlowSpecies>.Unmodifiable(new GlowSpecies[]
            {
                GlowSpecies.Mushroom,
                GlowSpecies.Flower,
                GlowSpecies.Fern,
            })[D.Clamp(D.Floor((roll * 3L)), 0L, 2L)],
            var c15_ when c15_ == Biome.ColdForest => GlowSpecies.Fern,
            _ => (roll < 0.6) ? GlowSpecies.Mushroom : GlowSpecies.Fern,
        }));
    }

    /// <summary>
    /// Cuánto brillan con la noche [night] (0 día, 1 noche; ya viene con
    /// el fundido del atardecer): nada de día, suave al caer el sol, a
    /// pleno de noche.
    /// </summary>
    public static double Strength(double night)
    {
        double k = D.Clamp((double)((night - 0.15) / 0.7), 0.0, 1.0);
        return k * k * (3L - 2L * k);
    }

    /// <summary>
    /// Un poco de pulso (lento, distinto en cada especie) para que se vean
    /// vivas: 0,85..1.
    /// </summary>
    public static double Pulse(GlowSpecies s, double time)
    {
        return 0.925 + 0.075 * System.Math.Sin(time * (0.6 + 0.17 * s.Index) + s.Index * 2.1);
    }
}

/// <summary>
/// Un enjambre de luciérnagas (`scenery_v2.md` §21.3): vagan alrededor
/// de su [anchor] a 0,08–0,6 u del suelo, se prenden y se apagan cada
/// una a su ritmo y se apartan del viajero. Puro Dart, paso fijo.
/// </summary>
public partial class FireflySwarm
{
    /// <summary>
    /// Radio del enjambre en el suelo y su franja de alto. Pocas y por un
    /// área amplia (pedido del dueño, 2026-12-13: «menos luciérnagas, que
    /// se muevan por un área más amplia»; antes 1,3 u y 6–15 por enjambre).
    /// </summary>
    public const double Radius = 3.6;
    /// <summary>
    /// Radio del enjambre en el suelo y su franja de alto. Pocas y por un
    /// área amplia (pedido del dueño, 2026-12-13: «menos luciérnagas, que
    /// se muevan por un área más amplia»; antes 1,3 u y 6–15 por enjambre).
    /// </summary>
    public const double Low = 0.1;
    /// <summary>
    /// Radio del enjambre en el suelo y su franja de alto. Pocas y por un
    /// área amplia (pedido del dueño, 2026-12-13: «menos luciérnagas, que
    /// se muevan por un área más amplia»; antes 1,3 u y 6–15 por enjambre).
    /// </summary>
    public const double High = 0.9;
    /// <summary>A menos de esto del viajero, se apartan.</summary>
    public const double Shy = 0.5;
    public const double Step = 0.016666666666666666;
    public readonly Vector3 Anchor;
    public readonly Vector3 Up;
    public readonly long Count;
    public readonly DartRandom _rng;
    public Vector3 _e1;
    public Vector3 _e2;
    public readonly DartList<Firefly> Flies = new DartList<Firefly>();
    public double _acc = 0.0;
    public double _time = 0.0;
    public readonly Vector3 _d = new Vector3(default(Vector3.CtorZero));

    public FireflySwarm(Vector3 anchor, Vector3 up, long seed, long count = 6)
    {
        this.Anchor = anchor;
        this.Up = up;
        this.Count = count;
        this._rng = new DartRandom(seed);
        Up.Normalize();
        Vector3 helper = (System.Math.Abs(Up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var o17_ = Up.Cross(helper);
        o17_.Normalize();
        _e1 = o17_;
        var o18_ = Up.Cross(_e1);
        o18_.Normalize();
        _e2 = o18_;
        for (long i = 0; i < Count; i++)
        {
            double a = _rng.NextDouble() * 2L * System.Math.PI;
            double r = Radius * System.Math.Sqrt(_rng.NextDouble());
            Flies.Add(new Firefly(Anchor + (_e1 * (System.Math.Cos(a) * r)) + (_e2 * (System.Math.Sin(a) * r)) + (Up * (Low + 0.1 + (High - Low - 0.2) * _rng.NextDouble())), phase: _rng.NextDouble() * 10L, period: 2.2 + 2.4 * _rng.NextDouble(), seed: _rng.NextInt(D.Shl(1L, 30))));
        }
    }

    /// <summary>Cuántas tiene un enjambre según la tirada [roll] (0..1): 3 a 6.</summary>
    public static long CountFor(double roll)
    {
        return 3 + D.Clamp(D.Floor((roll * 4L)), 0L, 3L);
    }

    /// <summary>
    /// El centro de lo que alumbra ahora y cuánto (suma de los brillos):
    /// para su luz de verdad (`lighting.md`, «Luz de verdad»).
    /// </summary>
    public double GlowCenter(Vector3 @out)
    {
        @out.SetZero();
        double sum = 0.0;
        foreach (var f in Flies)
        {
            double b = Brightness(f);
            @out.AddScaled(f.Position, b);
            sum += b;
        }
        if (sum > 1e-6)
        {
            @out.Scale(1L / sum);
        }
        else
        {
            @out.SetFrom(Anchor);
        }
        return sum;
    }

    /// <summary>Avanza [dt] s con el viajero en [traveler].</summary>
    public void Advance(double dt, Vector3 traveler)
    {
        _acc = System.Math.Min(_acc + dt, 0.25);
        while (_acc >= Step)
        {
            _acc -= Step;
            _time += Step;
            foreach (var f in Flies)
            {
                _move(f, traveler);
            }
        }
    }

    public void _move(Firefly f, Vector3 traveler)
    {
        // Deriva suave: un rumbo que gira despacio (ruido de dos senos).
        double t = _time * 0.7 + f.Phase;
        double wx = System.Math.Sin(t * 1.3 + (D.Mod(f.Seed, 7))) + 0.5 * System.Math.Sin(t * 2.9);
        double wz = System.Math.Cos(t * 1.1 + (D.Mod(f.Seed, 5))) + 0.5 * System.Math.Cos(t * 2.3);
        double wy = System.Math.Sin(t * 0.9 + (D.Mod(f.Seed, 3))) * 0.5;
        var o19_ = f.Velocity;
        o19_.AddScaled(_e1, wx * 0.45 * Step);
        o19_.AddScaled(_e2, wz * 0.45 * Step);
        o19_.AddScaled(Up, wy * 0.25 * Step);
        // Vuelve hacia el enjambre si se aleja.
        var o20_ = _d;
        o20_.SetFrom(f.Position);
        o20_.Sub(Anchor);
        double h = _d.Dot(Up);
        var flat = _d - (Up * h);
        double @out = flat.Length;
        if (@out > Radius)
        {
            f.Velocity.AddScaled(flat, ((-(@out - Radius)) * 1.2 * Step) / @out);
        }
        if (h < Low)
        {
            f.Velocity.AddScaled(Up, (Low - h) * 5L * Step);
        }
        if (h > High)
        {
            f.Velocity.AddScaled(Up, (-(h - High)) * 5L * Step);
        }
        // Se apartan del viajero.
        var o21_ = _d;
        o21_.SetFrom(f.Position);
        o21_.Sub(traveler);
        double dt = _d.Length;
        if (dt < Shy && dt > 1e-6)
        {
            f.Velocity.AddScaled(_d, ((Shy - dt) * 6L * Step) / dt);
        }
        // Tranquilas: hasta 0,8 u/s, para recorrer el área (más, solo al
        // huir).
        f.Velocity.Scale(0.99);
        double sp = f.Velocity.Length;
        double top = (dt < Shy) ? 1.4 : 0.8;
        if (sp > top)
        {
            f.Velocity.Scale(top / sp);
        }
        f.Position.AddScaled(f.Velocity, Step);
    }

    /// <summary>
    /// Cuánto alumbra la luciérnaga [f] ahora (0 apagada..1): destellos de
    /// ~0,7 s cada 2–5 s.
    /// </summary>
    public double Brightness(Firefly f)
    {
        double x = (D.Mod((_time + f.Phase), f.Period)) / f.Period;
        double on = 0.7 / f.Period;
        if (x > on)
        {
            return 0.08;
        }
        double k = System.Math.Sin((x / on) * System.Math.PI);
        return 0.08 + 0.92 * k * k;
    }
}

public partial class Firefly
{
    public readonly Vector3 Position;
    public readonly Vector3 Velocity = new Vector3(default(Vector3.CtorZero));
    public readonly double Phase;
    public readonly double Period;
    public readonly long Seed;

    public Firefly(Vector3 position, double phase, double period, long seed)
    {
        this.Position = position;
        this.Phase = phase;
        this.Period = period;
        this.Seed = seed;
    }
}
