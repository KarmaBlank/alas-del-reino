// Traducido de features/wildlife/domain/animal_rig.dart.
#nullable disable
using System.Linq;
namespace Worldloom.Features.Wildlife.Domain;


/// <summary>
/// Papel de una pieza en la animación (`pesca_y_cocina.md` §3.3).
/// [ear]: cuelga de la cabeza y se mueve sola (alerta, huida, temblor).
/// [detail]: pieza chica que se deja de dibujar lejos (§13.6).
/// </summary>
public sealed partial class PartRole : DartEnum
{
    public static readonly PartRole Body = new("body", 0);
    public static readonly PartRole Head = new("head", 1);
    public static readonly PartRole Ear = new("ear", 2);
    public static readonly PartRole Leg = new("leg", 3);
    public static readonly PartRole LegSide = new("legSide", 4);
    public static readonly PartRole Tail = new("tail", 5);
    public static readonly PartRole Wing = new("wing", 6);

    public static readonly DartList<PartRole> Values = DartList<PartRole>.Unmodifiable(new PartRole[] { Body, Head, Ear, Leg, LegSide, Tail, Wing });

    private PartRole(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Una pieza de un animal: un elipsoide (radios en múltiplos del largo)
/// colgado de un pivote. Unidades del animal: x derecha, y arriba, z
/// adelante; todo × largo.
/// </summary>
public partial class PartDef
{
    public readonly PartRole Role;
    /// <summary>Pivote (cadera, cuello) y centro del elipsoide desde el pivote.</summary>
    public readonly double Px;
    /// <summary>Pivote (cadera, cuello) y centro del elipsoide desde el pivote.</summary>
    public readonly double Py;
    /// <summary>Pivote (cadera, cuello) y centro del elipsoide desde el pivote.</summary>
    public readonly double Pz;
    /// <summary>Pivote (cadera, cuello) y centro del elipsoide desde el pivote.</summary>
    public readonly double Ox;
    /// <summary>Pivote (cadera, cuello) y centro del elipsoide desde el pivote.</summary>
    public readonly double Oy;
    /// <summary>Pivote (cadera, cuello) y centro del elipsoide desde el pivote.</summary>
    public readonly double Oz;
    public readonly double Rx;
    public readonly double Ry;
    public readonly double Rz;
    /// <summary>Color: 0 base, 1 segundo, 2 acento.</summary>
    public readonly long Slot;
    /// <summary>Fase del paso (0–1) para las patas.</summary>
    public readonly double Phase;
    /// <summary>Giro fijo (rad) en X y en Z.</summary>
    public readonly double Pitch;
    /// <summary>Giro fijo (rad) en X y en Z.</summary>
    public readonly double Roll;

    public PartDef(PartRole role, double py, double rx, double ry, double rz, double px = 0.0, double pz = 0.0, double ox = 0.0, double oy = 0.0, double oz = 0.0, long slot = 0, double phase = 0.0, double pitch = 0.0, double roll = 0.0)
    {
        this.Role = role;
        this.Px = px;
        this.Py = py;
        this.Pz = pz;
        this.Ox = ox;
        this.Oy = oy;
        this.Oz = oz;
        this.Rx = rx;
        this.Ry = ry;
        this.Rz = rz;
        this.Slot = slot;
        this.Phase = phase;
        this.Pitch = pitch;
        this.Roll = roll;
    }

    public PartDef Mirror()
    {
        return new PartDef(Role, px: -Px, py: Py, pz: Pz, ox: -Ox, oy: Oy, oz: Oz, rx: Rx, ry: Ry, rz: Rz, slot: Slot, phase: Phase, pitch: Pitch, roll: -Roll);
    }
}

/// <summary>
/// La pose de una pieza en un cuadro (en u, en el marco del animal).
/// Orientación: Y(yaw) · X(pitch) · Z(roll), escalada por (sx, sy, sz).
/// </summary>
public partial class PartPose
{
    public double X = 0.0;
    public double Y = 0.0;
    public double Z = 0.0;
    public double Yaw = 0.0;
    public double Pitch = 0.0;
    public double Roll = 0.0;
    public double Sx = 1.0;
    public double Sy = 1.0;
    public double Sz = 1.0;
    public long Slot = 0;
}

/// <summary>Las piezas de cada especie y su animación por fórmula (§3.3).</summary>
public static partial class AnimalRig
{
    public static readonly DartMap<AnimalKind, DartList<PartDef>> Parts = new DartMap<AnimalKind, DartList<PartDef>>
    {
        { AnimalKind.Rabbit, D.Build(new DartList<PartDef>(), l1_ =>
        {
            l1_.Add(new PartDef(PartRole.Body, py: 0.3, rx: 0.2, ry: 0.2, rz: 0.3));
            l1_.Add(new PartDef(PartRole.Head, py: 0.4, pz: 0.2, oy: 0.1, oz: 0.12, rx: 0.13, ry: 0.13, rz: 0.16));
            l1_.AddAll(_pair(new PartDef(PartRole.Ear, px: 0.0, py: 0.4, pz: 0.2, ox: 0.055, oy: 0.28, oz: 0.07, rx: 0.035, ry: 0.17, rz: 0.025, pitch: -0.3)));
            l1_.Add(new PartDef(PartRole.Tail, py: 0.35, pz: -0.3, rx: 0.07, ry: 0.07, rz: 0.07, slot: 1L));
            l1_.AddAll(_pair(new PartDef(PartRole.Leg, px: 0.12, py: 0.25, pz: -0.12, oy: -0.12, oz: 0.04, rx: 0.06, ry: 0.11, rz: 0.14)));
            l1_.AddAll(_pair(new PartDef(PartRole.Leg, px: 0.08, py: 0.2, pz: 0.16, oy: -0.1, rx: 0.04, ry: 0.1, rz: 0.04, phase: 0.5)));
        }) },
        { AnimalKind.Deer, D.Build(new DartList<PartDef>(), l2_ =>
        {
            l2_.Add(new PartDef(PartRole.Body, py: 0.62, rx: 0.16, ry: 0.17, rz: 0.4));
            l2_.Add(new PartDef(PartRole.Body, py: 0.56, rx: 0.13, ry: 0.12, rz: 0.32, slot: 1L));
            l2_.Add(new PartDef(PartRole.Head, py: 0.72, pz: 0.32, oy: 0.13, oz: 0.05, rx: 0.07, ry: 0.18, rz: 0.07, pitch: 0.35));
            l2_.Add(new PartDef(PartRole.Head, py: 0.72, pz: 0.32, oy: 0.3, oz: 0.14, rx: 0.07, ry: 0.08, rz: 0.15));
            l2_.AddAll(_pair(new PartDef(PartRole.Ear, px: 0.0, py: 0.72, pz: 0.32, ox: 0.07, oy: 0.365, oz: 0.09, rx: 0.07, ry: 0.03, rz: 0.03)));
            l2_.AddAll(_pair(new PartDef(PartRole.Head, px: 0.0, py: 0.72, pz: 0.32, ox: 0.04, oy: 0.46, oz: 0.07, rx: 0.015, ry: 0.12, rz: 0.015, slot: 2L, roll: -0.4)));
            l2_.Add(new PartDef(PartRole.Tail, py: 0.68, pz: -0.4, oy: 0.02, rx: 0.04, ry: 0.06, rz: 0.04, slot: 1L));
            l2_.AddAll(_pair(new PartDef(PartRole.Leg, px: 0.1, py: 0.55, pz: 0.3, oy: -0.27, rx: 0.04, ry: 0.28, rz: 0.04)));
            l2_.AddAll(_pair(new PartDef(PartRole.Leg, px: 0.1, py: 0.55, pz: -0.3, oy: -0.27, rx: 0.04, ry: 0.28, rz: 0.04, phase: 0.5)));
        }) },
        { AnimalKind.Boar, D.Build(new DartList<PartDef>(), l3_ =>
        {
            l3_.Add(new PartDef(PartRole.Body, py: 0.36, rx: 0.2, ry: 0.23, rz: 0.42));
            l3_.Add(new PartDef(PartRole.Body, py: 0.52, pz: 0.05, rx: 0.05, ry: 0.1, rz: 0.3, slot: 1L));
            l3_.Add(new PartDef(PartRole.Head, py: 0.36, pz: 0.36, oy: -0.02, oz: 0.14, rx: 0.13, ry: 0.13, rz: 0.18));
            l3_.Add(new PartDef(PartRole.Head, py: 0.36, pz: 0.36, oy: -0.06, oz: 0.32, rx: 0.06, ry: 0.055, rz: 0.05, slot: 1L));
            l3_.AddAll(_pair(new PartDef(PartRole.Head, px: 0.0, py: 0.36, pz: 0.36, ox: 0.05, oy: -0.08, oz: 0.28, rx: 0.012, ry: 0.03, rz: 0.012, slot: 2L, pitch: -0.6)));
            l3_.AddAll(_pair(new PartDef(PartRole.Ear, px: 0.0, py: 0.36, pz: 0.36, ox: 0.08, oy: 0.1, oz: 0.06, rx: 0.04, ry: 0.06, rz: 0.02)));
            l3_.Add(new PartDef(PartRole.Tail, py: 0.4, pz: -0.42, oy: -0.04, rx: 0.015, ry: 0.05, rz: 0.015));
            l3_.AddAll(_pair(new PartDef(PartRole.Leg, px: 0.11, py: 0.26, pz: 0.27, oy: -0.14, rx: 0.05, ry: 0.15, rz: 0.05)));
            l3_.AddAll(_pair(new PartDef(PartRole.Leg, px: 0.11, py: 0.26, pz: -0.27, oy: -0.14, rx: 0.05, ry: 0.15, rz: 0.05, phase: 0.5)));
        }) },
        { AnimalKind.Pheasant, D.Build(new DartList<PartDef>(), l4_ =>
        {
            l4_.Add(new PartDef(PartRole.Body, py: 0.42, rx: 0.19, ry: 0.19, rz: 0.3));
            l4_.AddAll(_pair(new PartDef(PartRole.Wing, px: 0.15, py: 0.45, rx: 0.05, ry: 0.13, rz: 0.24, slot: 2L)));
            l4_.Add(new PartDef(PartRole.Head, py: 0.55, pz: 0.2, oy: 0.2, oz: 0.06, rx: 0.09, ry: 0.12, rz: 0.09, slot: 1L));
            l4_.Add(new PartDef(PartRole.Head, py: 0.55, pz: 0.2, oy: 0.2, oz: 0.16, rx: 0.025, ry: 0.025, rz: 0.05, slot: 2L));
            l4_.Add(new PartDef(PartRole.Tail, py: 0.5, pz: -0.25, oy: 0.04, oz: -0.32, rx: 0.035, ry: 0.03, rz: 0.38, pitch: -0.35));
            l4_.Add(new PartDef(PartRole.Leg, px: 0.06, py: 0.26, pz: 0.02, oy: -0.13, rx: 0.02, ry: 0.13, rz: 0.02, slot: 2L));
            l4_.Add(new PartDef(PartRole.Leg, px: -0.06, py: 0.26, pz: 0.02, oy: -0.13, rx: 0.02, ry: 0.13, rz: 0.02, slot: 2L, phase: 0.5));
        }) },
        { AnimalKind.Crab, D.Build(new DartList<PartDef>(), l5_ =>
        {
            l5_.Add(new PartDef(PartRole.Body, py: 0.28, rx: 0.5, ry: 0.18, rz: 0.35));
            l5_.AddAll(_pair(new PartDef(PartRole.Head, px: 0.12, py: 0.45, pz: 0.25, rx: 0.04, ry: 0.08, rz: 0.04, slot: 2L)));
            l5_.AddAll(_pair(new PartDef(PartRole.Head, px: 0.4, py: 0.3, pz: 0.35, oz: 0.12, rx: 0.16, ry: 0.1, rz: 0.14, slot: 1L)));
            foreach (var it6_ in DartList<(double, double)>.Unmodifiable(new (double, double)[] { (-0.2, 0.0), (0.0, 0.5), (0.2, 0.0) }))
            {
                double z = it6_.Item1;
                double ph = it6_.Item2;
                l5_.AddAll(_pair(new PartDef(PartRole.LegSide, px: 0.4, py: 0.25, pz: z, ox: 0.25, oy: -0.1, rx: 0.25, ry: 0.035, rz: 0.035, roll: -0.4, phase: ph)));
            }
        }) },
        { AnimalKind.Aurochs, D.Build(new DartList<PartDef>(), l7_ =>
        {
            l7_.Add(new PartDef(PartRole.Body, py: 0.55, rx: 0.2, ry: 0.22, rz: 0.42));
            l7_.Add(new PartDef(PartRole.Body, py: 0.68, pz: 0.16, rx: 0.15, ry: 0.14, rz: 0.22));
            l7_.Add(new PartDef(PartRole.Body, py: 0.48, pz: 0.02, rx: 0.15, ry: 0.13, rz: 0.3, slot: 1L));
            l7_.Add(new PartDef(PartRole.Head, py: 0.62, pz: 0.38, oy: -0.04, oz: 0.12, rx: 0.1, ry: 0.11, rz: 0.16, pitch: 0.2));
            l7_.Add(new PartDef(PartRole.Head, py: 0.62, pz: 0.38, oy: -0.09, oz: 0.25, rx: 0.07, ry: 0.06, rz: 0.06, slot: 1L));
            l7_.AddAll(_pair(new PartDef(PartRole.Head, px: 0.0, py: 0.62, pz: 0.38, ox: 0.11, oy: 0.06, oz: 0.08, rx: 0.1, ry: 0.022, rz: 0.022, slot: 2L, roll: 0.5)));
            l7_.AddAll(_pair(new PartDef(PartRole.Ear, px: 0.0, py: 0.62, pz: 0.38, ox: 0.11, oy: -0.01, oz: 0.04, rx: 0.05, ry: 0.02, rz: 0.03)));
            l7_.Add(new PartDef(PartRole.Tail, py: 0.62, pz: -0.39, oy: -0.12, rx: 0.015, ry: 0.14, rz: 0.015));
            l7_.Add(new PartDef(PartRole.Tail, py: 0.62, pz: -0.39, oy: -0.27, rx: 0.03, ry: 0.04, rz: 0.03, slot: 2L));
            l7_.AddAll(_pair(new PartDef(PartRole.Leg, px: 0.12, py: 0.42, pz: 0.27, oy: -0.2, rx: 0.05, ry: 0.21, rz: 0.05)));
            l7_.AddAll(_pair(new PartDef(PartRole.Leg, px: 0.12, py: 0.42, pz: -0.27, oy: -0.2, rx: 0.055, ry: 0.21, rz: 0.055, phase: 0.5)));
        }) },
        { AnimalKind.Fox, D.Build(new DartList<PartDef>(), l8_ =>
        {
            l8_.Add(new PartDef(PartRole.Body, py: 0.3, rx: 0.12, ry: 0.12, rz: 0.34));
            l8_.Add(new PartDef(PartRole.Body, py: 0.27, pz: 0.17, rx: 0.1, ry: 0.1, rz: 0.12, slot: 1L));
            l8_.Add(new PartDef(PartRole.Head, py: 0.36, pz: 0.3, oy: 0.05, oz: 0.06, rx: 0.11, ry: 0.1, rz: 0.12));
            l8_.Add(new PartDef(PartRole.Head, py: 0.36, pz: 0.3, oy: 0.02, oz: 0.19, rx: 0.045, ry: 0.04, rz: 0.1, slot: 1L));
            l8_.Add(new PartDef(PartRole.Head, py: 0.36, pz: 0.3, oy: 0.03, oz: 0.29, rx: 0.018, ry: 0.016, rz: 0.016, slot: 2L));
            l8_.AddAll(_pair(new PartDef(PartRole.Ear, px: 0.0, py: 0.36, pz: 0.3, ox: 0.06, oy: 0.15, oz: 0.03, rx: 0.04, ry: 0.08, rz: 0.02)));
            l8_.Add(new PartDef(PartRole.Tail, py: 0.34, pz: -0.32, oy: -0.06, oz: -0.22, rx: 0.08, ry: 0.08, rz: 0.25, pitch: -0.35));
            l8_.Add(new PartDef(PartRole.Tail, py: 0.34, pz: -0.32, oy: -0.2, oz: -0.44, rx: 0.05, ry: 0.05, rz: 0.08, slot: 1L, pitch: -0.35));
            l8_.AddAll(_pair(new PartDef(PartRole.Leg, px: 0.07, py: 0.2, pz: 0.2, oy: -0.1, rx: 0.03, ry: 0.11, rz: 0.03, slot: 2L)));
            l8_.AddAll(_pair(new PartDef(PartRole.Leg, px: 0.07, py: 0.2, pz: -0.2, oy: -0.1, rx: 0.035, ry: 0.11, rz: 0.035, slot: 2L, phase: 0.5)));
        }) },
        { AnimalKind.Hen, D.Build(new DartList<PartDef>(), l9_ =>
        {
            l9_.Add(new PartDef(PartRole.Body, py: 0.4, rx: 0.2, ry: 0.2, rz: 0.26));
            l9_.AddAll(_pair(new PartDef(PartRole.Wing, px: 0.15, py: 0.42, rx: 0.05, ry: 0.12, rz: 0.2, slot: 1L)));
            l9_.Add(new PartDef(PartRole.Head, py: 0.52, pz: 0.16, oy: 0.18, oz: 0.05, rx: 0.09, ry: 0.1, rz: 0.09));
            l9_.Add(new PartDef(PartRole.Head, py: 0.52, pz: 0.16, oy: 0.3, oz: 0.05, rx: 0.02, ry: 0.06, rz: 0.07, slot: 2L));
            l9_.Add(new PartDef(PartRole.Head, py: 0.52, pz: 0.16, oy: 0.1, oz: 0.12, rx: 0.025, ry: 0.04, rz: 0.02, slot: 2L));
            l9_.Add(new PartDef(PartRole.Head, py: 0.52, pz: 0.16, oy: 0.17, oz: 0.15, rx: 0.025, ry: 0.02, rz: 0.04, slot: 1L));
            l9_.Add(new PartDef(PartRole.Tail, py: 0.48, pz: -0.22, oy: 0.1, oz: -0.04, rx: 0.03, ry: 0.13, rz: 0.08, pitch: -0.5, slot: 1L));
            l9_.Add(new PartDef(PartRole.Leg, px: 0.06, py: 0.24, pz: 0.02, oy: -0.12, rx: 0.02, ry: 0.12, rz: 0.02, slot: 1L));
            l9_.Add(new PartDef(PartRole.Leg, px: -0.06, py: 0.24, pz: 0.02, oy: -0.12, rx: 0.02, ry: 0.12, rz: 0.02, slot: 1L, phase: 0.5));
        }) },
        { AnimalKind.Sheep, D.Build(new DartList<PartDef>(), l10_ =>
        {
            l10_.Add(new PartDef(PartRole.Body, py: 0.5, rx: 0.24, ry: 0.24, rz: 0.4));
            l10_.Add(new PartDef(PartRole.Body, py: 0.62, pz: 0.04, rx: 0.19, ry: 0.15, rz: 0.3));
            l10_.Add(new PartDef(PartRole.Head, py: 0.58, pz: 0.36, oy: 0.02, oz: 0.1, rx: 0.09, ry: 0.11, rz: 0.14, pitch: 0.3, slot: 1L));
            l10_.Add(new PartDef(PartRole.Head, py: 0.58, pz: 0.36, oy: 0.11, oz: 0.05, rx: 0.09, ry: 0.07, rz: 0.09));
            l10_.AddAll(_pair(new PartDef(PartRole.Ear, px: 0.0, py: 0.58, pz: 0.36, ox: 0.1, oy: 0.04, oz: 0.06, rx: 0.07, ry: 0.02, rz: 0.03, slot: 1L)));
            l10_.Add(new PartDef(PartRole.Tail, py: 0.52, pz: -0.4, oy: -0.04, rx: 0.05, ry: 0.07, rz: 0.05));
            l10_.AddAll(_pair(new PartDef(PartRole.Leg, px: 0.11, py: 0.32, pz: 0.24, oy: -0.17, rx: 0.035, ry: 0.17, rz: 0.035, slot: 1L)));
            l10_.AddAll(_pair(new PartDef(PartRole.Leg, px: 0.11, py: 0.32, pz: -0.24, oy: -0.17, rx: 0.035, ry: 0.17, rz: 0.035, slot: 1L, phase: 0.5)));
        }) },
        { AnimalKind.Goat, D.Build(new DartList<PartDef>(), l11_ =>
        {
            l11_.Add(new PartDef(PartRole.Body, py: 0.52, rx: 0.15, ry: 0.17, rz: 0.36));
            l11_.Add(new PartDef(PartRole.Body, py: 0.46, rx: 0.12, ry: 0.11, rz: 0.28, slot: 1L));
            l11_.Add(new PartDef(PartRole.Head, py: 0.64, pz: 0.32, oy: 0.06, oz: 0.08, rx: 0.07, ry: 0.09, rz: 0.13, pitch: 0.2));
            l11_.Add(new PartDef(PartRole.Head, py: 0.64, pz: 0.32, oy: -0.06, oz: 0.14, rx: 0.02, ry: 0.06, rz: 0.02, slot: 1L));
            l11_.AddAll(_pair(new PartDef(PartRole.Head, px: 0.0, py: 0.64, pz: 0.32, ox: 0.04, oy: 0.16, oz: -0.02, rx: 0.015, ry: 0.1, rz: 0.015, slot: 2L, pitch: -0.7, roll: -0.2)));
            l11_.AddAll(_pair(new PartDef(PartRole.Ear, px: 0.0, py: 0.64, pz: 0.32, ox: 0.09, oy: 0.07, oz: 0.05, rx: 0.06, ry: 0.015, rz: 0.025)));
            l11_.Add(new PartDef(PartRole.Tail, py: 0.6, pz: -0.36, oy: 0.05, rx: 0.02, ry: 0.06, rz: 0.02, pitch: -0.6));
            l11_.AddAll(_pair(new PartDef(PartRole.Leg, px: 0.09, py: 0.38, pz: 0.24, oy: -0.2, rx: 0.03, ry: 0.2, rz: 0.03, slot: 1L)));
            l11_.AddAll(_pair(new PartDef(PartRole.Leg, px: 0.09, py: 0.38, pz: -0.24, oy: -0.2, rx: 0.03, ry: 0.2, rz: 0.03, slot: 1L, phase: 0.5)));
        }) },
        { AnimalKind.Pig, D.Build(new DartList<PartDef>(), l12_ =>
        {
            l12_.Add(new PartDef(PartRole.Body, py: 0.34, rx: 0.22, ry: 0.22, rz: 0.42));
            l12_.Add(new PartDef(PartRole.Head, py: 0.36, pz: 0.36, oy: 0.0, oz: 0.12, rx: 0.14, ry: 0.13, rz: 0.15));
            l12_.Add(new PartDef(PartRole.Head, py: 0.36, pz: 0.36, oy: -0.03, oz: 0.27, rx: 0.06, ry: 0.05, rz: 0.04, slot: 2L));
            l12_.AddAll(_pair(new PartDef(PartRole.Ear, px: 0.0, py: 0.36, pz: 0.36, ox: 0.08, oy: 0.11, oz: 0.07, rx: 0.05, ry: 0.015, rz: 0.05, pitch: 0.5)));
            l12_.Add(new PartDef(PartRole.Tail, py: 0.4, pz: -0.42, oy: 0.03, oz: -0.03, rx: 0.03, ry: 0.03, rz: 0.03, slot: 2L));
            l12_.AddAll(_pair(new PartDef(PartRole.Leg, px: 0.11, py: 0.2, pz: 0.24, oy: -0.1, rx: 0.045, ry: 0.11, rz: 0.045, slot: 1L)));
            l12_.AddAll(_pair(new PartDef(PartRole.Leg, px: 0.11, py: 0.2, pz: -0.24, oy: -0.1, rx: 0.045, ry: 0.11, rz: 0.045, slot: 1L, phase: 0.5)));
        }) },
    };
    /// <summary>
    /// Un pez de tres piezas (cabeza, cuerpo, cola) que ondula a lo largo
    /// (§5.1). [len] en u; [swim] 0–1 (más rápido, más ondulación).
    /// Piezas del pez sacado que se muestra delante de la cámara
    /// (`pesca_y_cocina.md` §4.2.8): de perfil, alto y delgado, con cola
    /// en horqueta, aletas, ojos y panza clara. Ranuras: 0 cuerpo, 1 panza,
    /// 2 aletas, 3 ojo, 4 pupila.
    /// </summary>
    public const long TrophyParts = 13;

    public static DartList<PartDef> _pair(PartDef d)
    {
        return DartList<PartDef>.Of(new PartDef[] { d, d.Mirror() });
    }

    /// <summary>Cuántas piezas tiene la especie.</summary>
    public static long Count(AnimalKind k)
    {
        return Parts[k].Length;
    }

    /// <summary>Cuadrúpedos con paso de 4 tiempos al caminar y galope al huir.</summary>
    public static bool _quadruped(AnimalKind k)
    {
        return (k == AnimalKind.Deer) || (k == AnimalKind.Boar) || (k == AnimalKind.Aurochs) || (k == AnimalKind.Fox) || (k == AnimalKind.Sheep) || (k == AnimalKind.Goat) || (k == AnimalKind.Pig);
    }

    /// <summary>
    /// Fase (0–1) de una pata de cuadrúpedo: al caminar, secuencia lateral
    /// (atrás izq., delante izq., atrás der., delante der.); al galopar, las
    /// de delante casi juntas y las de atrás casi juntas (§13.5).
    /// </summary>
    public static double _legPhase(PartDef d, double runK)
    {
        bool front = d.Pz > 0L;
        bool left = d.Px < 0L;
        double walk = front ? (left ? 0.25 : 0.75) : (left ? 0.0 : 0.5);
        double gallop = (front ? 0.0 : 0.5) + (left ? 0.0 : 0.1);
        // Mezcla por el camino corto del círculo.
        double delta = gallop - walk;
        delta -= D.RoundToDouble(delta);
        return walk + delta * runK;
    }

    /// <summary>Desde esta parte de su paso las patas andan del todo; más lento, se juntan.</summary>
    public const double FullGaitFrom = 0.2;
    static readonly double[] _legs = AnimalKind.Values.Select(LegOf).ToArray();

    /// <summary>
    /// Largo de la pata más corta (× largo del animal): de ella salen la
    /// zancada y el ritmo (`fauna_por_planeta.md` §8.6).
    /// </summary>
    public static double Leg(AnimalKind k) => _legs[k.Index];

    static double LegOf(AnimalKind k)
    {
        double least = 0.15; // El cangrejo: lo que puede correr el pie de costado.
        bool any = false;
        foreach (var d in Parts[k])
        {
            if (d.Role == PartRole.Leg)
            {
                least = any ? System.Math.Min(least, d.Ry - d.Oy) : d.Ry - d.Oy;
                any = true;
            }
        }
        return least;
    }

    /// <summary>Lo que avanza en un ciclo de patas (u) un animal de largo [len].</summary>
    public static double Stride(AnimalDef def, double len, double speed) => StepPlanner.StrideAt(speed, Leg(def.Kind) * len);

    /// <summary>
    /// El pie en el ciclo [u] (0 pisa, [duty] despega): cuánto está delante
    /// de su lugar y qué parte del vuelo lleva (0 apoyado). Apoyado retrocede
    /// justo lo que avanza el animal: no resbala.
    /// </summary>
    static (double Ahead, double Lift) FootAt(double u, double stride, double duty)
    {
        u -= System.Math.Floor(u);
        if (u < duty)
        {
            return (stride * (duty * 0.5 - u), 0.0);
        }
        double s = (u - duty) / (1.0 - duty);
        // Despega y pisa ya yendo hacia atrás, casi con el suelo.
        return (stride * duty * (s * (s * (7.5 - 5.0 * s) - 1.5) - 0.5), System.Math.Sin(System.Math.PI * s));
    }

    /// <summary>El cabeceo del galope (+ nariz abajo), que el pie apoyado descuenta.</summary>
    static double Rock(AnimalDef def, double runK, double gait) => (_quadruped(def.Kind) || (def.Kind == AnimalKind.Rabbit)) ? System.Math.Cos(2.0 * System.Math.PI * gait) * 0.12 * runK : 0.0;

    /// <summary>Fase del paso de la pata [d] (0–1).</summary>
    static double PhaseOf(AnimalKind kind, PartDef d, double runK)
    {
        if (_quadruped(kind))
        {
            return _legPhase(d, runK);
        }
        if (kind == AnimalKind.Rabbit)
        {
            // Un salto por ciclo: pisan las de delante y enseguida las de atrás,
            // que empujan.
            return (d.Pz > 0L) ? 0.15 : 0.0;
        }
        // El cangrejo, tres y tres.
        return d.Phase + (((kind == AnimalKind.Crab) && d.Px < 0L) ? 0.5 : 0.0);
    }

    /// <summary>
    /// Escribe la pose de cada pieza en [out] (tantas como [count]).
    /// [len] es el largo del animal (u), [gait] su paso y [t] el reloj (s).
    /// [lookYaw]: giro de la cabeza (+ a la derecha); [sleep]: echado (0–1);
    /// [crouch]: agachado antes de huir (0–1) (§13.5).
    /// </summary>
    public static void Pose(AnimalDef def, double len, double speed, double gait, double headDown, double alertness, double t, DartList<PartPose> @out, double lookYaw = 0.0, double sleep = 0.0, double crouch = 0.0)
    {
        var list = Parts[def.Kind];
        double walkK = D.Clamp((double)(speed / def.WalkSpeed), 0.0, 1.0);
        double runK = D.Clamp((double)((speed - def.WalkSpeed) / System.Math.Max(0.01, def.FleeSpeed - def.WalkSpeed)), 0.0, 1.0);
        bool quad = _quadruped(def.Kind);
        bool heavy = def.Kind == AnimalKind.Aurochs;
        double cyc = 2L * System.Math.PI * gait;
        // Peso: el cuerpo sube y baja con cada paso (dos veces por ciclo al
        // caminar, una al galopar); el conejo y el zorro saltan al huir.
        bool hop = (def.Kind == AnimalKind.Rabbit) || ((def.Kind == AnimalKind.Fox) && runK > 0L);
        double bounce = (def.Kind == AnimalKind.Rabbit) ? System.Math.Abs((System.Math.Sin(cyc / 2L))) * 0.35 * walkK : System.Math.Abs((System.Math.Sin(cyc * 2L))) * (heavy ? 0.04 : 0.03) * walkK * (1L - runK) + (hop ? System.Math.Abs((System.Math.Sin(cyc))) * 0.12 : System.Math.Abs(System.Math.Sin(cyc)) * 0.06) * runK;
        // Respira: el torso se ensancha un 2 % (más lento dormido).
        double breath = 1L + 0.02 * System.Math.Sin(t * ((sleep > 0.5) ? 1.6 : 2.6 + 2L * runK));
        // Echado: el cuerpo baja hasta casi apoyar el vientre.
        double drop = sleep * 0.55 + crouch * 0.06;
        // Las patas (`fauna_por_planeta.md` §8.6), en largos del animal.
        double legLen = Leg(def.Kind);
        double stride = Stride(def, len, speed) / len;
        double duty = StepPlanner.DutyAt(speed, legLen * len);
        double go = D.Clamp((double)(speed / (def.WalkSpeed * FullGaitFrom)), 0.0, 1.0) * (1L - sleep);
        double arc = System.Math.Min(legLen * 0.2, legLen * 0.12 + stride * 0.1);
        double rock = Rock(def, runK, gait);
        double cr = System.Math.Cos(rock);
        double sr = System.Math.Sin(rock);
        double folded = 1L - 0.45 * sleep - 0.08 * crouch;
        if (go > 0L)
        {
            // El cuerpo sube lo que lo dejan las patas: ninguna se estira.
            double free = bounce * 1.6 + legLen * 0.15;
            for (long i = 0; i < list.Length; i++)
            {
                var d = list[i];
                if (d.Role != PartRole.Leg)
                {
                    continue;
                }
                var (ahead, up) = FootAt(gait + PhaseOf(def.Kind, d, runK) + duty * 0.5, stride, duty);
                double down = (d.Ry - d.Oy) * folded;
                double reach2 = down * down + d.Oz * d.Oz;
                double dz = d.Oz + ahead * go - (d.Py * sr + d.Pz * (cr - 1L));
                double room = (System.Math.Sqrt(System.Math.Max(0.0, reach2 - dz * dz)) - down + d.Py * (1L - cr) + d.Pz * sr) / cr;
                bounce = System.Math.Min(bounce, room + free * up);
            }
        }
        double headPitch = headDown * 0.9 - alertness * 0.25 + sleep * 0.35;
        double bob = ((def.Kind == AnimalKind.Pheasant) || (def.Kind == AnimalKind.Hen)) ? System.Math.Sin(cyc) * 0.05 * walkK : 0.0;
        // Cabeceo al caminar (cuadrúpedos) y temblor de orejas a ratos.
        double nod = quad ? System.Math.Sin(cyc * 2L) * 0.06 * walkK : 0.0;
        double twitch = D.Pow(System.Math.Max(0.0, System.Math.Sin(t * 0.7)), 40L) * System.Math.Sin(t * 40L);
        double earBack = System.Math.Max(runK, sleep);
        double cy = System.Math.Cos(lookYaw);
        double sy = System.Math.Sin(lookYaw);
        for (long i = 0; i < list.Length; i++)
        {
            var d = list[i];
            var o = @out[i];
            double pitch = d.Pitch;
            double roll = d.Roll;
            double yaw = 0.0;
            double ox = d.Ox;
            double oy = d.Oy;
            double oz = d.Oz;
            double py = d.Py + bounce;
            double sx = d.Rx;
            double syk = d.Ry;
            double sz = d.Rz;
            double pivotPitch = 0.0;
            bool turnsWithHead = false;
            switch (d.Role)
            {
                case var c13_ when c13_ == PartRole.Head:
                    pitch += headPitch + nod;
                    pivotPitch = headPitch + nod;
                    oz += bob;
                    py -= drop * d.Py * 0.7;
                    turnsWithHead = true;
                    break;
                case var c14_ when c14_ == PartRole.Ear:
                    pivotPitch = headPitch + nod;
                    // Paradas en alerta, hacia atrás al huir y al dormir.
                    pitch += headPitch + nod + alertness * 0.15 - earBack * 0.9;
                    roll += ((d.Px + d.Ox >= 0L) ? -1L : 1L) * (twitch * 0.3 * (1L - sleep) + earBack * 0.25);
                    py -= drop * d.Py * 0.7;
                    turnsWithHead = true;
                    break;
                case var c15_ when c15_ == PartRole.Leg:
                    // La cadera va con el cuerpo; el pie, donde le toca del paso.
                    py -= drop * d.Py * 0.6;
                    var (ahead, up) = FootAt(gait + PhaseOf(def.Kind, d, runK) + duty * 0.5, stride, duty);
                    double down = (d.Ry - d.Oy) * folded;
                    double footY = d.Py - drop * d.Py * 0.6 - down + up * arc * go;
                    double footZ = d.Pz + d.Oz + ahead * go;
                    // El cuerpo se dibuja inclinado; el pie no.
                    double ty = footY * cr + footZ * sr - py;
                    double tz = footZ * cr - footY * sr - d.Pz;
                    double far = System.Math.Sqrt(ty * ty + tz * tz);
                    double most = System.Math.Sqrt(down * down + d.Oz * d.Oz);
                    // Nunca más larga que la pata: en el aire, el pie sube con ella.
                    double tall = System.Math.Sqrt(System.Math.Max(0.0, System.Math.Min(far, most) * System.Math.Min(far, most) - d.Oz * d.Oz));
                    double q = tall / (d.Ry - d.Oy);
                    syk *= q;
                    oy *= q;
                    pitch += System.Math.Atan2(d.Oz, tall) - System.Math.Atan2(tz, -ty) + sleep * ((d.Pz > 0L) ? 1.3 : -1.3);
                    pivotPitch = pitch - d.Pitch;
                    break;
                case var c16_ when c16_ == PartRole.LegSide:
                    // El cangrejo va hacia su −x: el pie apoyado queda atrás (+x).
                    py -= bounce;
                    double side = (d.Px >= 0L) ? 1.0 : -1.0;
                    var (along, off) = FootAt(gait + PhaseOf(def.Kind, d, runK) + duty * 0.5, stride, duty);
                    double tipX = ox + side * sx;
                    double fx = tipX * System.Math.Cos(roll) - oy * System.Math.Sin(roll);
                    double fy = tipX * System.Math.Sin(roll) + oy * System.Math.Cos(roll);
                    double nxf = fx - (along + side * stride * duty * 0.5) * go;
                    double nyf = fy + off * legLen * 0.5 * go;
                    double k = System.Math.Min(1.0, System.Math.Sqrt((nxf * nxf + nyf * nyf) / (fx * fx + fy * fy)));
                    roll += System.Math.Atan2(nyf * fx - nxf * fy, nxf * fx + nyf * fy);
                    ox *= k;
                    oy *= k;
                    sx *= k;
                    break;
                case var c17_ when c17_ == PartRole.Tail:
                    // Se mueve sola, se alza al huir y se recoge al dormir (+ alza la
                    // punta: atrás si cuelga, arriba si va hacia atrás).
                    pitch += alertness * 0.5 + runK * 0.7 - sleep * 0.5 + System.Math.Sin(t * 3L + d.Pz) * 0.08 + twitch * 0.2;
                    yaw = System.Math.Sin(t * 1.7 + d.Pz * 3L) * 0.15 * (1L - runK);
                    pivotPitch = pitch - d.Pitch;
                    py -= drop * d.Py;
                    break;
                case var c18_ when c18_ == PartRole.Wing:
                    roll += runK * System.Math.Sin(t * 30L) * 0.5 * ((d.Px >= 0L) ? -1L : 1L);
                    py -= drop * d.Py;
                    break;
                case var c19_ when c19_ == PartRole.Body:
                    sx *= breath;
                    syk *= breath;
                    py -= drop * d.Py;
                    break;
                default: throw new DartStateError("switch");
            }
            if (d.Role == PartRole.LegSide)
            {
                // Patas de costado: giran en Z alrededor de su cadera.
                double c2 = System.Math.Cos(roll);
                double s2 = System.Math.Sin(roll);
                double rx = ox * c2 - oy * s2;
                oy = ox * s2 + oy * c2;
                ox = rx;
            }
            // Centro = pivote + Y(yaw)·X(pitch del pivote)·desplazamiento.
            double c = System.Math.Cos(pivotPitch);
            double s = System.Math.Sin(pivotPitch);
            double ry = oy * c - oz * s;
            double rz = oy * s + oz * c;
            if (yaw != 0)
            {
                double cyw = System.Math.Cos(yaw);
                double syw = System.Math.Sin(yaw);
                double nx = ox * cyw + rz * syw;
                rz = (-ox) * syw + rz * cyw;
                ox = nx;
            }
            if (turnsWithHead && (lookYaw != 0))
            {
                double nx = ox * cy + rz * sy;
                rz = (-ox) * sy + rz * cy;
                ox = nx;
                yaw += lookYaw;
            }
            o.X = (d.Px + ox) * len;
            o.Y = (py + ry) * len;
            o.Z = (d.Pz + rz) * len;
            o.Yaw = yaw;
            o.Pitch = pitch;
            o.Roll = roll;
            o.Sx = sx * len;
            o.Sy = syk * len;
            o.Sz = sz * len;
            o.Slot = d.Slot;
        }
    }

    /// <summary>
    /// Inclinación de todo el cuerpo (rad): [roll] hacia adentro de la curva
    /// y [pitch] (+ nariz abajo) que cabecea al galopar (§13.5).
    /// </summary>
    public static (double Pitch, double Roll) BodyTilt(AnimalDef def, double speed, double gait, double turnRate)
    {
        double runK = D.Clamp((double)((speed - def.WalkSpeed) / System.Math.Max(0.01, def.FleeSpeed - def.WalkSpeed)), 0.0, 1.0);
        double lean = D.Clamp((double)(((turnRate * speed) / def.FleeSpeed) * 0.18), -0.35, 0.35);
        return (Pitch: Rock(def, runK, gait), Roll: lean);
    }

    public static void TrophyFishPose(double len, double t, DartList<PartPose> @out)
    {
        long i = 0;
        void put(double x, double y, double z, double sx, double sy, double sz, long slot, double yaw = 0.0, double pitch = 0.0)
        {
            var o20_ = @out[i++];
            o20_.X = x * len;
            o20_.Y = y * len;
            o20_.Z = z * len;
            o20_.Yaw = yaw;
            o20_.Pitch = pitch;
            o20_.Roll = 0.0;
            o20_.Sx = sx * len;
            o20_.Sy = sy * len;
            o20_.Sz = sz * len;
            o20_.Slot = slot;
        }
        // Coleteo: la cola va de lado.
        double wag = System.Math.Sin(t * 12L) * 0.35;
        double tx = System.Math.Sin(wag) * 0.1;
        put(0.0, 0.0, 0.02, 0.09, 0.19, 0.42, 0L);
        // cuerpo
        put(0.0, -0.06, 0.05, 0.085, 0.12, 0.32, 1L);
        // panza
        put(0.0, 0.0, 0.32, 0.085, 0.15, 0.16, 0L);
        // cabeza
        put(tx * 0.5, 0.0, -0.36, 0.05, 0.08, 0.1, 0L, yaw: wag * 0.5);
        // pedúnculo
        put(tx, 0.08, -0.47, 0.015, 0.13, 0.07, 2L, yaw: wag, pitch: -0.6);
        put(tx, -0.08, -0.47, 0.015, 0.13, 0.07, 2L, yaw: wag, pitch: 0.6);
        put(0.0, 0.19, 0.0, 0.015, 0.08, 0.18, 2L, pitch: -0.25);
        // dorsal
        foreach (double sd in DartList<double>.Unmodifiable(new double[] { -1.0, 1.0 }))
        {
            put(sd * 0.09, -0.04, 0.18, 0.01, 0.05, 0.08, 2L, pitch: 0.4);
            put(sd * 0.072, 0.04, 0.38, 0.035, 0.035, 0.035, 3L);
            put(sd * 0.095, 0.04, 0.39, 0.02, 0.02, 0.02, 4L);
        }
    }

    public static void FishPose(double len, double t, double swim, DartList<PartPose> @out)
    {
        var zs = DartList<double>.Unmodifiable(new double[] { 0.32, 0.0, -0.36 });
        var rs = DartList<(double, double, double)>.Unmodifiable(new (double, double, double)[]
        {
            (0.12, 0.16, 0.2),
            (0.14, 0.2, 0.3),
            (0.03, 0.17, 0.14),
        });
        double freq = 6L + 8L * swim;
        for (long i = 0; i < 3; i++)
        {
            double along = (double)i / 2;
            // 0 cabeza, 1 cola
            double a = (0.05 + 0.3 * along) * (0.4 + swim);
            double ph = t * freq - along * 2.2;
            var o = @out[i];
            var (rx, ry, rz) = rs[i];
            o.X = System.Math.Sin(ph) * a * 0.3 * len;
            o.Y = 0.0;
            o.Z = zs[i] * len;
            o.Yaw = System.Math.Cos(ph) * a;
            o.Pitch = 0.0;
            o.Roll = 0.0;
            o.Sx = rx * len;
            o.Sy = ry * len;
            o.Sz = rz * len;
            o.Slot = (i == 2) ? 1L : 0L;
        }
    }
}
