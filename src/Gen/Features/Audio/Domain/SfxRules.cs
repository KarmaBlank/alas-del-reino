// Traducido de features/audio/domain/sfx_rules.dart.
#nullable disable
namespace Worldloom.Features.Audio.Domain;


/// <summary>Suelo que se pisa (§10.2).</summary>
public sealed partial class Surface : DartEnum
{
    public static readonly Surface Dirt = new("dirt", 0);
    public static readonly Surface Grass = new("grass", 1);
    public static readonly Surface Rock = new("rock", 2);
    public static readonly Surface Sand = new("sand", 3);
    public static readonly Surface Water = new("water", 4);
    public static readonly Surface Snow = new("snow", 5);

    public static readonly DartList<Surface> Values = DartList<Surface>.Unmodifiable(new Surface[] { Dirt, Grass, Rock, Sand, Water, Snow });

    private Surface(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Tipos de efecto que sabe sintetizar el isolate.</summary>
public sealed partial class SfxKind : DartEnum
{
    public static readonly SfxKind Step = new("step", 0);
    public static readonly SfxKind Brush = new("brush", 1);
    public static readonly SfxKind Whoosh = new("whoosh", 2);
    public static readonly SfxKind Pickup = new("pickup", 3);
    public static readonly SfxKind Colossus = new("colossus", 4);
    // Combate (§10.8.1): al final, los números viejos no cambian.
    public static readonly SfxKind Swish = new("swish", 5);
    public static readonly SfxKind HitFlesh = new("hitFlesh", 6);
    public static readonly SfxKind HitHard = new("hitHard", 7);
    public static readonly SfxKind HitWet = new("hitWet", 8);
    public static readonly SfxKind Clang = new("clang", 9);
    public static readonly SfxKind Parry = new("parry", 10);
    public static readonly SfxKind Cloth = new("cloth", 11);
    public static readonly SfxKind BowString = new("bowString", 12);
    // Hechizos (§10.8.1, `combate.md` §17.6).
    public static readonly SfxKind SpellFire = new("spellFire", 13);
    public static readonly SfxKind SpellIce = new("spellIce", 14);
    public static readonly SfxKind SpellZap = new("spellZap", 15);
    public static readonly SfxKind SpellEarth = new("spellEarth", 16);
    public static readonly SfxKind SpellWater = new("spellWater", 17);
    public static readonly SfxKind SpellHeal = new("spellHeal", 18);
    public static readonly SfxKind SpellWind = new("spellWind", 19);
    // Recibir un golpe (`combate.md` §4.6.1): golpe sordo y resoplido.
    public static readonly SfxKind Hurt = new("hurt", 20);
    // Agotado (`combate.md` §4.1): respiración agitada.
    public static readonly SfxKind Pant = new("pant", 21);
    // La capa grave de cada impacto (`combate.md` §18.11): el peso.
    public static readonly SfxKind Thump = new("thump", 22);
    // El ave (§10.9): un golpe de ala al bajar, el viento en las plumas al
    // planear ([SfxEvent.length] s) y el grito cuando la llamas.
    public static readonly SfxKind Flap = new("flap", 23);
    public static readonly SfxKind Glide = new("glide", 24);
    public static readonly SfxKind BirdCall = new("birdCall", 25);
    // El agua (§10.9): chapuzón; [SfxEvent.bright] es el tamaño (1 caer
    // de alto, ~0,5 entrar nadando, ~0,2 salir a la orilla).
    public static readonly SfxKind Splash = new("splash", 26);
    // La pesca (§10.9): el sedal que zumba al lanzar y el «plop» del
    // corcho.
    public static readonly SfxKind LineCast = new("lineCast", 27);
    public static readonly SfxKind BobberPlop = new("bobberPlop", 28);
    // Los peces a la vista (§10.9.5): un «plop» chico de agua cuando un
    // pez salta o vuelve a caer, o una sombra sube (más finito). [bright]
    // es el tamaño (0,3 la sombra que sube, 1 el pez que cae).
    public static readonly SfxKind FishPlop = new("fishPlop", 29);
    // La doma (`criaturas.md` §17.10.2): sube un corazón, dos notas suaves.
    public static readonly SfxKind HeartUp = new("heartUp", 30);
    // Nadar (§10.11): una brazada, un murmullo grave y lento. El tono
    // baja con el tamaño (una montura grande, más grave; no más fuerte).
    public static readonly SfxKind Swim = new("swim", 31);

    public static readonly DartList<SfxKind> Values = DartList<SfxKind>.Unmodifiable(new SfxKind[] { Step, Brush, Whoosh, Pickup, Colossus, Swish, HitFlesh, HitHard, HitWet, Clang, Parry, Cloth, BowString, SpellFire, SpellIce, SpellZap, SpellEarth, SpellWater, SpellHeal, SpellWind, Hurt, Pant, Thump, Flap, Glide, BirdCall, Splash, LineCast, BobberPlop, FishPlop, HeartUp, Swim });

    private SfxKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Un efecto para el isolate (se manda como lista).</summary>
public partial class SfxEvent
{
    public readonly SfxKind Kind;
    public readonly global::Worldloom.Features.Audio.Domain.Surface Surface;
    /// <summary>Fuerza 0..~1,5.</summary>
    public readonly double Gain;
    /// <summary>0 izquierda, 0,5 centro, 1 derecha.</summary>
    public readonly double Pan;
    /// <summary>Tono relativo (más bajo = más pesado).</summary>
    public readonly double Pitch;
    /// <summary>Duración (s) del soplo de un hilo.</summary>
    public readonly double Length;
    /// <summary>Brillo 0..1 (el coloso lejano se oye apagado).</summary>
    public readonly double Bright;
    /// <summary>Segundos hasta que suena.</summary>
    public readonly double Delay;

    public SfxEvent(SfxKind kind, global::Worldloom.Features.Audio.Domain.Surface surface = null, double gain = 1.0, double pan = 0.5, double pitch = 1.0, double length = 0.0, double bright = 1.0, double delay = 0.0)
    {
        surface ??= global::Worldloom.Features.Audio.Domain.Surface.Dirt;
        this.Kind = kind;
        this.Surface = surface;
        this.Gain = gain;
        this.Pan = pan;
        this.Pitch = pitch;
        this.Length = length;
        this.Bright = bright;
        this.Delay = delay;
    }

    public DartList<double> ToList()
    {
        return DartList<double>.Of(new double[] { Kind.Index, Surface.Index, Gain, Pan, Pitch, Length, Bright, Delay });
    }

    /// <summary>Lee un mensaje; null si no es un efecto.</summary>
    public static SfxEvent FromList(DartList<object> v)
    {
        if (v.Length < 8 || v.Any((object x) => !(D.IsNum(x))))
        {
            return null;
        }
        var n = v.Cast<double>();
        long k = D.ToInt(n[0]);
        long s = D.ToInt(n[1]);
        if (k < 0 || k >= SfxKind.Values.Length)
        {
            return null;
        }
        if (s < 0 || s >= global::Worldloom.Features.Audio.Domain.Surface.Values.Length)
        {
            return null;
        }
        double c(double x, double lo, double hi)
        {
            return double.IsFinite(x) ? D.Clamp((double)x, lo, hi) : lo;
        }
        return new SfxEvent(SfxKind.Values[k], surface: global::Worldloom.Features.Audio.Domain.Surface.Values[s], gain: c(n[2], 0.0, 2.0), pan: c(n[3], 0.0, 1.0), pitch: c(n[4], 0.25, 3.0), length: c(n[5], 0.0, 10.0), bright: c(n[6], 0.0, 1.0), delay: c(n[7], 0.0, 5.0));
    }
}

/// <summary>Reglas de los efectos (`audio.md` §10).</summary>
public static partial class SfxRules
{
    /// <summary>Rapidez mínima para dar pasos (u/s).</summary>
    public const double MinStepSpeed = 0.2;
    /// <summary>Ciclos por segundo del ave en el suelo (`bird_model.dart`: 8 rad/s).</summary>
    public const double BirdCycles = 1.2732395447351628;
    /// <summary>Radio en el que la hierba alta o un arbusto rozan (u).</summary>
    public const double BrushRadius = 0.8;

    /// <summary>
    /// Ciclos de zancada por segundo del viajero a [speed] u/s: la misma
    /// cadencia que lo anima ([Gait.cycles]). Dos pasos por ciclo.
    /// </summary>
    public static double TravelerCycles(double speed)
    {
        return GaitOfGait.Cycles(speed);
    }

    /// <summary>
    /// Suelo bajo los pies (§10.2). [color] es el del terreno (lineal) y
    /// [underSea], si los pies quedan bajo el nivel del mar.
    /// </summary>
    public static global::Worldloom.Features.Audio.Domain.Surface Surface(Biome biome, double r = 0.0, double g = 0.0, double b = 0.0, bool underSea = false)
    {
        if (underSea || (biome == Biome.DeepSea) || (biome == Biome.ShallowSea))
        {
            return global::Worldloom.Features.Audio.Domain.Surface.Water;
        }
        // La nieve tiñe el color hacia (0,87; 0,91; 0,95).
        if (r > 0.72 && g > 0.76 && b > 0.8)
        {
            return global::Worldloom.Features.Audio.Domain.Surface.Snow;
        }
        return ((global::Worldloom.Features.Audio.Domain.Surface)(biome switch
        {
            var c1_ when c1_ == Biome.Beach => global::Worldloom.Features.Audio.Domain.Surface.Sand,
            var c2_ when (((c2_ == Biome.Rock || c2_ == Biome.Cliffs) || c2_ == Biome.Hills) || c2_ == Biome.Snow) => global::Worldloom.Features.Audio.Domain.Surface.Rock,
            var c3_ when ((c3_ == Biome.Meadow || c3_ == Biome.DryGrass) || c3_ == Biome.Tundra) => global::Worldloom.Features.Audio.Domain.Surface.Grass,
            _ => global::Worldloom.Features.Audio.Domain.Surface.Dirt,
        }));
    }

    /// <summary>
    /// Fuerza del roce de hierbas por paso (§10.3): con hierba alta o
    /// arbustos cerca, fuerte; solo en pradera, suave.
    /// </summary>
    public static double Brush(bool tallPlants, global::Worldloom.Features.Audio.Domain.Surface surface)
    {
        return tallPlants ? 0.9 : ((surface == global::Worldloom.Features.Audio.Domain.Surface.Grass) ? 0.35 : 0.0);
    }

    /// <summary>
    /// El ¡pum! de una pisada de coloso a [distance] u, de tamaño relativo
    /// [size] (§10.6); null si está tan lejos que no se oye.
    /// </summary>
    public static SfxEvent ColossusStep(double distance, double size)
    {
        double s = (size <= 0L) ? 1.0 : size;
        double d = System.Math.Abs(distance);
        if (d > 600L * s)
        {
            return null;
        }
        double k = d / (40L * s);
        double gain = System.Math.Min(1.5, s / (1L + k * k));
        if (gain < 0.003)
        {
            return null;
        }
        return new SfxEvent(SfxKind.Colossus, gain: gain, pitch: 1L / D.Pow(s, 0.3), bright: D.Clamp((double)(1L - (d / (300L * s))), 0.0, 1.0), delay: d / 340L);
    }
}

/// <summary>
/// Cuenta pasos con una fase de zancada (§10.2): cada medio ciclo, un
/// pie toca el suelo.
/// </summary>
public partial class StepClock
{
    public double _phase = 0.0;
    public long _foot = 0;

    /// <summary>Pie del último paso (0 izquierdo, 1 derecho).</summary>
    public long Foot
    {
        get => _foot;
    }

    /// <summary>
    /// Avanza [dt] s a [cycles] ciclos/s; devuelve cuántos pasos cayeron.
    /// Si [moving] es falso no cuenta y deja el pie arriba a medio paso,
    /// para que al arrancar el primero llegue pronto.
    /// </summary>
    public long Advance(double dt, double cycles, bool moving)
    {
        if (!moving)
        {
            _phase = 0.35;
            return 0;
        }
        _phase += dt * cycles * 2L;
        long steps = 0;
        while (_phase >= 1L)
        {
            _phase -= 1L;
            _foot ^= 1L;
            steps++;
        }
        return steps;
    }
}
