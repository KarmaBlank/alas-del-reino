// Traducido de features/loop/domain/feather_field.dart.
#nullable disable
namespace Worldloom.Features.Loop.Domain;


/// <summary>Dónde sale una pluma de luz (`coop_loop.md` §2).</summary>
public sealed partial class FeatherKind : DartEnum
{
    /// <summary>Flotando sobre el suelo o el agua.</summary>
    public static readonly FeatherKind Ground = new("ground", 0);
    /// <summary>Sobre una loma o cima alta.</summary>
    public static readonly FeatherKind Peak = new("peak", 1);
    /// <summary>Dentro de la capa de nubes.</summary>
    public static readonly FeatherKind Cloud = new("cloud", 2);

    public static readonly DartList<FeatherKind> Values = DartList<FeatherKind>.Unmodifiable(new FeatherKind[] { Ground, Peak, Cloud });

    private FeatherKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Las plumas de luz del planeta: salen de la semilla, así todos los
/// jugadores ven las mismas. El mundo se parte en cubos de [cell] u; en
/// cada cubo que corta la superficie hay una pluma con probabilidad
/// [chance]. Cada pluma pertenece a un solo cubo (su número), así no se
/// repiten.
/// </summary>
public partial class FeatherField
{
    public readonly long Seed;
    public readonly double SeaRadius;
    /// <summary>Radio del suelo o del agua en una dirección (de `FlightWorld`).</summary>
    public readonly System.Func<Vector3, double> SurfaceRadius;
    /// <summary>Radios de la capa de nubes (null: sin plumas en las nubes).</summary>
    public readonly double? CloudBottom;
    /// <summary>Radios de la capa de nubes (null: sin plumas en las nubes).</summary>
    public readonly double? CloudTop;
    public readonly double Cell;
    public readonly double Chance;

    public FeatherField(long seed, double seaRadius, System.Func<Vector3, double> surfaceRadius, double? cloudBottom = default, double? cloudTop = default, double cell = 170.0, double chance = 0.45)
    {
        this.Seed = seed;
        this.SeaRadius = seaRadius;
        this.SurfaceRadius = surfaceRadius;
        this.CloudBottom = cloudBottom;
        this.CloudTop = cloudTop;
        this.Cell = cell;
        this.Chance = chance;
    }

    /// <summary>Número de la pluma de un cubo (cada eje de −127 a 127).</summary>
    public static long IdOf(long x, long y, long z)
    {
        return ((D.Shl((x + 128), 16)) | (D.Shl((y + 128), 8))) | (z + 128);
    }

    /// <summary>Las plumas a menos de [radius] de [p].</summary>
    public DartList<(long Id, FeatherKind Kind, Vector3 Position)> Near(Vector3 p, double radius)
    {
        DartList<(long Id, FeatherKind Kind, Vector3 Position)> @out = new DartList<(long Id, FeatherKind Kind, Vector3 Position)>();
        long lo = D.Floor(((p.X - radius) / Cell));
        long hi = D.Floor(((p.X + radius) / Cell));
        long loY = D.Floor(((p.Y - radius) / Cell));
        long hiY = D.Floor(((p.Y + radius) / Cell));
        long loZ = D.Floor(((p.Z - radius) / Cell));
        long hiZ = D.Floor(((p.Z + radius) / Cell));
        double r2 = radius * radius;
        for (long x = lo; x <= hi; x++)
        {
            for (long y = loY; y <= hiY; y++)
            {
                for (long z = loZ; z <= hiZ; z++)
                {
                    (long Id, FeatherKind Kind, Vector3 Position)? f = At(x, y, z);
                    if ((f is not null) && f.Value.Position.DistanceToSquared(p) <= r2)
                    {
                        @out.Add(f.Value);
                    }
                }
            }
        }
        return @out;
    }

    /// <summary>La pluma del cubo (x, y, z), si tiene.</summary>
    public (long Id, FeatherKind Kind, Vector3 Position)? At(long x, long y, long z)
    {
        var c = Vector3.Create((x + 0.5) * Cell, (y + 0.5) * Cell, (z + 0.5) * Cell);
        double r = c.Length;
        // Lejos de la superficie no hay nada (barato: sin consultar el suelo).
        if (r < SeaRadius - 400L || r > SeaRadius + 600L)
        {
            return null;
        }
        long h = _hash(x, y, z);
        if (_unit(h) > Chance)
        {
            return null;
        }
        var jitter = Vector3.Create(_unit(h * 7 + 1) - 0.5, _unit(h * 7 + 2) - 0.5, _unit(h * 7 + 3) - 0.5) * (Cell * 0.8);
        var dir = (c + jitter).Normalized();
        double ground = SurfaceRadius(dir);
        double roll = _unit(h * 7 + 4);
        FeatherKind kind = default;
        double radius = default;
        double? bottom = CloudBottom;
        double? top = CloudTop;
        if ((bottom is not null) && (top is not null) && roll < 0.22 && ground < bottom.Value - 8L)
        {
            kind = FeatherKind.Cloud;
            radius = bottom.Value + (top.Value - bottom.Value) * (0.15 + 0.35 * _unit(h * 7 + 5));
        }
        else if (ground > SeaRadius + 25L)
        {
            kind = FeatherKind.Peak;
            radius = ground + 3.5;
        }
        else
        {
            kind = FeatherKind.Ground;
            radius = System.Math.Max(ground, SeaRadius) + 2.5;
        }
        var pos = dir * radius;
        // Cada pluma es de un solo cubo: el que contiene su posición.
        if ((D.Floor((pos.X / Cell)) != x) || (D.Floor((pos.Y / Cell)) != y) || (D.Floor((pos.Z / Cell)) != z))
        {
            return null;
        }
        return (Id: IdOf(x, y, z), Kind: kind, Position: pos);
    }

    public long _hash(long x, long y, long z)
    {
        long h = Seed * 374761393 + x * 668265263 + y * 2147483647 + z * 1274126177;
        h = (h ^ (D.Shr(h, 13))) * 1274126177;
        return (h ^ (D.Shr(h, 16))) & 0x7fffffff;
    }

    public static double _unit(long h)
    {
        long v = (h * 1103515245 + 12345) & 0x7fffffff;
        v = ((v ^ (D.Shr(v, 15))) * 2246822519L) & 0x7fffffff;
        return (double)(D.Mod(v, 100000)) / 100000;
    }
}
