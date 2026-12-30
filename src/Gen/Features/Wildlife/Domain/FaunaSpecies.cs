// Traducido de features/wildlife/domain/fauna_species.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Domain;


/// <summary>
/// El perfil de fauna (`fauna_por_planeta.md` §6, F3a): cada animal de
/// caza o de granja se arma con el mismo generador de cuerpos que las
/// criaturas del Códice (`CreatureBody` + `CreatureMesh`), con sus propios
/// parámetros de plan, largo, cuello, patas, cola, cabeza y cobertura. Su
/// tamaño sale de la altura a la cruz real, junto al viajero.
///
/// No entran al Códice: su número va desde [firstNumber]. Por ahora son
/// fijos; F3b los genera por semilla con estos mismos parámetros.
/// </summary>
public static partial class FaunaSpecies
{
    /// <summary>Números fuera del Códice (1–151).</summary>
    public const long FirstNumber = 900;
    /// <summary>
    /// La semilla del cuerpo y de la malla: una malla por especie (el
    /// cuerpo tiene que ser el mismo genoma que la malla).
    /// </summary>
    public const long MeshSeed = 1;
    [System.ThreadStatic] static DartMap<AnimalKind, SpeciesDef> _cacheOwn; [System.ThreadStatic] static bool _cacheHas;
    public static DartMap<AnimalKind, SpeciesDef> _cache
    {
        get { if (!_cacheHas) { _cacheOwn = new DartMap<AnimalKind, SpeciesDef>(); _cacheHas = true; } return _cacheOwn; }
        set { _cacheOwn = value; _cacheHas = true; }
    }
    [System.ThreadStatic] static DartMap<AnimalKind, SpeciesDef> _shornOwn; [System.ThreadStatic] static bool _shornHas;
    public static DartMap<AnimalKind, SpeciesDef> _shorn
    {
        get { if (!_shornHas) { _shornOwn = new DartMap<AnimalKind, SpeciesDef>(); _shornHas = true; } return _shornOwn; }
        set { _shornOwn = value; _shornHas = true; }
    }

    /// <summary>
    /// La especie del cuerpo de [kind], o null si ese animal sigue con el
    /// dibujo simple (cangrejo).
    /// </summary>
    public static SpeciesDef Of(AnimalKind kind)
    {
        return (_cache[kind] ??= _make(kind));
    }

    /// <summary>
    /// La oveja esquilada: el mismo cuerpo (tamaño y esqueleto) sin el
    /// volumen de lana. Para los demás, la de siempre.
    /// </summary>
    public static SpeciesDef ShornOf(AnimalKind kind)
    {
        var s = Of(kind);
        if ((s is null) || (s.Coat != CoatStyle.Wool))
        {
            return s;
        }
        return (_shorn[kind] ??= _shape(kind, size: s.MinSize, shorn: true));
    }

    /// <summary>
    /// Altura a la cruz (u): el viajero mide 0,486 u. Más grandes que los
    /// reales, y más cuanto más chicos: a escala exacta se perdían en el pasto
    /// (`fauna_por_planeta.md` §8.7).
    /// </summary>
    public static double Withers(AnimalKind kind)
    {
        return ((double)(kind switch
        {
            var c1_ when c1_ == AnimalKind.Deer => 0.4,
            var c2_ when c2_ == AnimalKind.Aurochs => 0.54,
            var c3_ when c3_ == AnimalKind.Sheep => 0.265,
            var c4_ when c4_ == AnimalKind.Goat => 0.25,
            var c5_ when c5_ == AnimalKind.Pig => 0.26,
            var c6_ when c6_ == AnimalKind.Boar => 0.31,
            var c7_ when c7_ == AnimalKind.Hen => 0.125,
            var c8_ when c8_ == AnimalKind.Pheasant => 0.115,
            var c9_ when c9_ == AnimalKind.Fox => 0.15,
            var c10_ when c10_ == AnimalKind.Rabbit => 0.092,
            _ => 0.0,
        }));
    }

    public static SpeciesDef _make(AnimalKind kind)
    {
        var @base = _shape(kind);
        if (@base is null)
        {
            return null;
        }
        // La cruz crece lineal con el tamaño: se mide a tamaño 1 y se escala.
        var probe = CreatureGenome.Create(@base, 1L);
        double chest = 0.0;
        foreach (double r in probe.SpineRadii())
        {
            chest = System.Math.Max(chest, r);
        }
        double stand = (@base.Foot == FootStyle.Paw) ? 0.85 : CreatureBody.HoofStand;
        double at1 = probe.LegLength * stand + chest;
        double size = Withers(kind) / at1;
        var first = _shape(kind, size: size);
        if ((first is null) || (first.Foot != FootStyle.Talon))
        {
            return first;
        }
        // Ave: el pecho sube con el cuello y la cadera queda al centro; la
        // estimación no alcanza. Se mide el cuerpo asentado y se corrige.
        var b = new CreatureBody(CreatureGenome.Create(first, MeshSeed), position: new Vector3(default(Vector3.CtorZero)));
        for (long i = 0; i < 60; i++)
        {
            b.Step((double)1L / 60L);
        }
        long at = D.Round(D.R(b.LegAnchors.First));
        double top = b.Spine.Point(at).Y + b.Spine.Radii[at];
        if (top <= 0L)
        {
            return first;
        }
        return _shape(kind, size: (size * Withers(kind)) / top);
    }

    public static SpeciesDef _shape(AnimalKind kind, double size = 1.0, bool shorn = false)
    {
        long i = kind.Index;
        SpeciesDef hoof(string name, DartList<double> profile, double legs, double neck, double snout, (long, long, long) colors, double thickness = 0.1, double tail = 0.3, TailTip tip = null, EarStyle ears = null, HornStyle horns = null, double bodyLength = 1.0, CoatStyle coat = null, SnoutTip snoutTip = null, bool tusks = false, double? hump = default, ManeStyle mane = null, bool bird = false, bool comb = false, FootStyle foot = null, bool bounds = false, double earSize = 1.0)
        {
            tip ??= TailTip.Plain;
            ears ??= EarStyle.Pointed;
            horns ??= HornStyle.None;
            coat ??= CoatStyle.Short;
            snoutTip ??= SnoutTip.Plain;
            mane ??= ManeStyle.None;
            return new SpeciesDef(number: FirstNumber + i, name: name, family: CreatureFamilyId.Moss, plan: bird ? BodyPlan.Biped : BodyPlan.Quadruped, elements: DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Earth }), minSize: size, maxSize: size, spineProfile: profile, bodyLength: bodyLength, legLength: legs, legThickness: thickness, tailSegments: 4L, tailLength: tail, tailStiffness: tip == TailTip.Tuft ? 0.1 : 0.6, tailTip: tip, neckLength: neck, snout: snout, ears: ears, horns: horns, foot: foot ?? (bird ? FootStyle.Talon : FootStyle.Hoof), bounds: bounds, earSize: earSize, comb: comb, coat: coat, snoutTip: snoutTip, tusks: tusks, hump: hump, mane: mane, palette: new CreaturePalette(@base: colors.Item1, belly: colors.Item2, marks: colors.Item3, eye: 0x1a1410L));
        }
        return ((SpeciesDef)(kind switch
        {
            var c12_ when c12_ == AnimalKind.Deer => hoof("Ciervo", profile: DartList<double>.Unmodifiable(new double[] { 0.4, 0.72, 0.68, 0.3 }), legs: 0.95, neck: 0.45, snout: 0.4, horns: HornStyle.Antlers, tail: 0.2, colors: (0xa8703eL, 0xe9d3b0L, 0x4a3524L)),
            var c13_ when c13_ == AnimalKind.Aurochs => hoof("Uro", profile: DartList<double>.Unmodifiable(new double[] { 0.6, 0.9, 0.78, 0.52 }), bodyLength: 1.1, legs: 0.8, neck: 0.22, snout: 0.35, thickness: 0.11, tail: 1.15, tip: TailTip.Tuft, ears: EarStyle.Droopy, horns: HornStyle.Curved, colors: (0x6b4a33L, 0xcdb59aL, 0x3a2a1eL)),
            var c14_ when c14_ == AnimalKind.Sheep => hoof("Oveja", profile: DartList<double>.Unmodifiable(new double[] { 0.42, 0.8, 0.82, 0.55 }), bodyLength: 0.9, legs: 0.58, neck: 0.18, snout: 0.3, tail: 0.15, ears: EarStyle.Droopy, coat: shorn ? CoatStyle.Short : CoatStyle.Wool, hump: 0.0, colors: (0xefe8d6L, 0xf6f1e4L, 0x3b3330L)),
            var c15_ when c15_ == AnimalKind.Goat => hoof("Cabra", profile: DartList<double>.Unmodifiable(new double[] { 0.4, 0.75, 0.7, 0.35 }), legs: 0.75, neck: 0.32, snout: 0.35, tail: 0.15, horns: HornStyle.Straight, colors: (0xd8cbb2L, 0xeee4d0L, 0x4a3f36L)),
            var c16_ when c16_ == AnimalKind.Pig => hoof("Cerdo", profile: DartList<double>.Unmodifiable(new double[] { 0.52, 0.74, 0.76, 0.6 }), bodyLength: 0.98, legs: 0.56, neck: 0.05, snout: 0.25, thickness: 0.12, tail: 0.2, ears: EarStyle.Flop, snoutTip: SnoutTip.Disc, hump: 0.0, colors: (0xc98a76L, 0xe8a898L, 0x6e4a3aL)),
            var c17_ when c17_ == AnimalKind.Boar => hoof("Jabalí", profile: DartList<double>.Unmodifiable(new double[] { 0.5, 0.74, 0.6, 0.42 }), bodyLength: 1.05, legs: 0.66, neck: 0.08, snout: 0.45, thickness: 0.1, tail: 0.2, ears: EarStyle.Round, snoutTip: SnoutTip.Disc, tusks: true, hump: 0.45, colors: (0x5b4636L, 0x7a6352L, 0x2e241cL)),
            var c18_ when c18_ == AnimalKind.Hen => hoof("Gallina", bird: true, comb: true, profile: DartList<double>.Unmodifiable(new double[] { 0.36, 0.9, 0.85, 0.5 }), bodyLength: 1.25, legs: 0.9, neck: 0.35, snout: 0.0, thickness: 0.06, tail: 0.55, tip: TailTip.Fan, ears: EarStyle.None, colors: (0xf2ece0L, 0xfaf6eeL, 0xc9893aL)),
            var c19_ when c19_ == AnimalKind.Pheasant => hoof("Faisán", bird: true, profile: DartList<double>.Unmodifiable(new double[] { 0.34, 0.85, 0.75, 0.4 }), bodyLength: 1.3, legs: 0.85, neck: 0.38, snout: 0.0, thickness: 0.05, tail: 2.0, tip: TailTip.Fan, ears: EarStyle.None, colors: (0xb4552fL, 0xd9a070L, 0x2f6b55L)),
            var c20_ when c20_ == AnimalKind.Fox => hoof("Zorro", foot: FootStyle.Paw, profile: DartList<double>.Unmodifiable(new double[] { 0.4, 0.6, 0.55, 0.42 }), bodyLength: 1.1, legs: 0.62, neck: 0.22, snout: 0.5, thickness: 0.08, tail: 0.95, colors: (0xc8642aL, 0xf2e8d8L, 0x2e2420L)),
            var c21_ when c21_ == AnimalKind.Rabbit => hoof("Conejo", foot: FootStyle.Paw, bounds: true, profile: DartList<double>.Unmodifiable(new double[] { 0.5, 0.75, 0.95, 0.6 }), bodyLength: 0.85, legs: 0.5, neck: 0.08, snout: 0.15, thickness: 0.1, tail: 0.12, earSize: 1.8, colors: (0x9c8268L, 0xe8dccbL, 0x5a4636L)),
            _ => null,
        }));
    }
}
