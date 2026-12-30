// Traducido de features/creatures/domain/creature_state_codec.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>Banderas de una salvaje (§9.1).</summary>
public static partial class WildFlags
{
    public const long Asleep = 1;
    public const long Calm = 2;
    public const long Rare = 4;
    public const long Tamed = 8;
}

/// <summary>
/// Estado compacto de una criatura salvaje para la sala (`criaturas.md`
/// §9.1): 16 bytes. Lo manda el anfitrión; el cuerpo procedural no viaja.
/// </summary>
public partial class WildCreatureState
{
    public const long ByteLength = 16;
    /// <summary>Paso de la posición: 1/64 u, relativa al centro de la celda.</summary>
    public const double PosStep = 0.015625;
    /// <summary>Tope de velocidad que se puede mandar (u/s).</summary>
    public const double MaxSpeed = 32.0;
    public readonly long Id;
    /// <summary>Posición relativa al centro de su celda (u).</summary>
    public readonly double X;
    /// <summary>Posición relativa al centro de su celda (u).</summary>
    public readonly double Y;
    /// <summary>Posición relativa al centro de su celda (u).</summary>
    public readonly double Z;
    /// <summary>Rumbo en radianes (−π..π) y velocidad (u/s).</summary>
    public readonly double Heading;
    /// <summary>Rumbo en radianes (−π..π) y velocidad (u/s).</summary>
    public readonly double Speed;
    public readonly long BrainState;
    /// <summary>Objetivo de mirada (12 bits: id local de criatura o de jugador).</summary>
    public readonly long LookTarget;
    public readonly long TopTrust;
    public readonly long Flags;

    public WildCreatureState(long id, double x, double y, double z, double heading, double speed, long brainState, long lookTarget, long topTrust, long flags)
    {
        this.Id = id;
        this.X = x;
        this.Y = y;
        this.Z = z;
        this.Heading = heading;
        this.Speed = speed;
        this.BrainState = brainState;
        this.LookTarget = lookTarget;
        this.TopTrust = topTrust;
        this.Flags = flags;
    }

    public static WildCreatureState Decode(byte[] bytes)
    {
        var b = DartByteData.SublistView(bytes);
        long bl = b.GetUint16(12L, DartEndian.Little);
        return new WildCreatureState(id: b.GetUint32(0L, DartEndian.Little), x: b.GetInt16(4L, DartEndian.Little) * PosStep, y: b.GetInt16(6L, DartEndian.Little) * PosStep, z: b.GetInt16(8L, DartEndian.Little) * PosStep, heading: ((double)b.GetUint8(10L) / 256) * 2L * System.Math.PI - System.Math.PI, speed: ((double)b.GetUint8(11L) / 255) * MaxSpeed, brainState: bl & 0xf, lookTarget: D.Shr(bl, 4), topTrust: b.GetUint8(14L), flags: b.GetUint8(15L));
    }

    public byte[] Encode()
    {
        var b = new DartByteData(ByteLength);
        b.SetUint32(0L, Id & 0xffffffffL, DartEndian.Little);
        b.SetInt16(4L, _q(X), DartEndian.Little);
        b.SetInt16(6L, _q(Y), DartEndian.Little);
        b.SetInt16(8L, _q(Z), DartEndian.Little);
        long h = D.Round((((Heading + System.Math.PI) / (2L * System.Math.PI)) * 256L)) & 255;
        b.SetUint8(10L, h);
        b.SetUint8(11L, D.Round(((D.Clamp((double)Speed, 0L, MaxSpeed) / MaxSpeed) * 255L)));
        b.SetUint16(12L, (BrainState & 0xf) | (D.Shl((LookTarget & 0xfff), 4)), DartEndian.Little);
        b.SetUint8(14L, D.Clamp(TopTrust, 0L, 255L));
        b.SetUint8(15L, Flags & 255);
        return b.Buffer.AsUint8List();
    }

    public static long _q(double v)
    {
        return D.Clamp(D.Round((v / PosStep)), -32768L, 32767L);
    }
}

/// <summary>La compañera fuera, dentro del estado del jugador (§9.2): 12 bytes.</summary>
public partial class CompanionSnapshot
{
    public const long ByteLength = 12;
    public const double PosStep = 0.0625;
    /// <summary>
    /// Tamaño de cría (0,4–1, en pasos de 5 %) y si salió de un huevo
    /// (`criaturas.md` §16.5): los demás la ven de su tamaño y color.
    /// </summary>
    public readonly double Growth;
    public readonly bool Hatched;
    /// <summary>Número del Códice (0 = ninguna fuera) y semilla del individuo.</summary>
    public readonly long Species;
    /// <summary>Número del Códice (0 = ninguna fuera) y semilla del individuo.</summary>
    public readonly long Seed;
    /// <summary>0 guardada, 1 siguiendo, 2 montada, 3 llamada.</summary>
    public readonly long Mode;
    /// <summary>
    /// Posición relativa al jugador (u): a ±8 con pasos de 0,06; más lejos (viene o
    /// se quedó atrás), pasos dobles, hasta ±60. El byte del modo dice cuántas
    /// veces se dobló.
    /// </summary>
    public readonly double Dx, Dy, Dz;
    public readonly double Heading;

    public CompanionSnapshot(long species, long seed, long mode, double dx, double dy, double dz, double heading, double growth = 1.0, bool hatched = false)
    {
        this.Species = species;
        this.Seed = seed;
        this.Mode = mode;
        this.Dx = dx;
        this.Dy = dy;
        this.Dz = dz;
        this.Heading = heading;
        this.Growth = growth;
        this.Hatched = hatched;
    }

    public static CompanionSnapshot Decode(byte[] bytes)
    {
        var b = DartByteData.SublistView(bytes);
        long mode = b.GetUint8(6L);
        double step = PosStep * (1L << (int)((mode >> 4) & 3));
        return new CompanionSnapshot(species: b.GetUint16(0L, DartEndian.Little), seed: b.GetUint32(2L, DartEndian.Little), mode: mode & 15, dx: b.GetInt8(7L) * step, dy: b.GetInt8(8L) * step, dz: b.GetInt8(9L) * step, heading: ((double)b.GetUint8(10L) / 256) * 2L * System.Math.PI - System.Math.PI, growth: ((double)((b.GetUint8(11L) & 0x1f) switch
        {
            0 => 1.0,
            var g => (double)g / 20,
        })), hatched: (b.GetUint8(11L) & 0x80) != 0);
    }

    public byte[] Encode()
    {
        var b = new DartByteData(ByteLength);
        b.SetUint16(0L, Species, DartEndian.Little);
        b.SetUint32(2L, Seed & 0xffffffffL, DartEndian.Little);
        double reach = System.Math.Max(System.Math.Abs(Dx), System.Math.Max(System.Math.Abs(Dy), System.Math.Abs(Dz)));
        long doubled = 0;
        while (doubled < 3 && reach > 127L * PosStep * (1L << (int)doubled))
        {
            doubled++;
        }
        double step = PosStep * (1L << (int)doubled);
        b.SetUint8(6L, Mode | (doubled << 4));
        b.SetInt8(7L, _q(Dx, step));
        b.SetInt8(8L, _q(Dy, step));
        b.SetInt8(9L, _q(Dz, step));
        b.SetUint8(10L, D.Round((((Heading + System.Math.PI) / (2L * System.Math.PI)) * 256L)) & 255);
        // Byte 11: 0 = adulta salvaje (lo que mandaban las versiones viejas).
        b.SetUint8(11L, (Hatched ? 0x80L : 0L) | ((Growth < 1L) ? D.Round((Growth * 20L)) & 0x1f : 0L));
        return b.Buffer.AsUint8List();
    }

    public static long _q(double v, double step)
    {
        return D.Clamp(D.Round((v / step)), -128L, 127L);
    }
}
