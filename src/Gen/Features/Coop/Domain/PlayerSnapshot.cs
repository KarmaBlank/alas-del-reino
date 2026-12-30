// Traducido de features/coop/domain/player_snapshot.dart.
#nullable disable
namespace Worldloom.Features.Coop.Domain;


/// <summary>
/// El estado de un jugador tal como viaja por el canal de estado
/// (`coop.md` §4): binario, ~150 bytes, 20 veces por segundo.
///
/// Lleva lo que hace falta para dibujarlo (viajero, ave, si va montado),
/// no lo que solo usa la física local (anclas del ave, temporizadores).
/// Las posiciones van en 64 bits: a 12 500 u del centro, 32 bits dejan
/// saltitos de un milímetro.
/// </summary>
public static partial class PlayerSnapshot
{
    /// <summary>Versión del formato; cambia junto con [wireVersion] del saludo.</summary>
    public const long Kind = 1;
    public const long _flightSize = 70;
    /// <summary>Tamaño exacto de un estado codificado.</summary>
    public const long Size = 160;

    /// <summary>
    /// Codifica [s] del jugador [playerId] en el envío número [seq], con la
    /// hora de su reloj [time] (segundos).
    /// </summary>
    public static byte[] Encode(long playerId, long seq, double time, RideState s)
    {
        var data = new DartByteData(Size);
        long o = 0;
        data.SetUint8(o, Kind);
        o += 1L;
        data.SetUint8(o, playerId);
        o += 1L;
        data.SetUint32(o, seq & 0xffffffffL);
        o += 4L;
        data.SetFloat64(o, time);
        o += 8L;
        // Bit 3: el ave descansa y ya no se ve (una versión vieja no lo mira).
        bool gone = (s.Bird is not null) && (s.Status == BirdStatus.Resting) && Ride.Fade(s) < 1.0;
        data.SetUint8(o, (s.Mounted ? 1L : 0L) | (s.Mounting ? 2L : 0L) | (gone ? 4L : 0L));
        o += 1L;
        data.SetFloat32(o, s.MountT);
        o += 4L;
        o = _writeFlight(data, o, s.Rider);
        o = _writeFlight(data, o, s.Bird.Body);
        data.SetUint8(o, s.Bird.Mode.Index);
        return data.Buffer.AsUint8List();
    }

    /// <summary>Quién lo mandó (sin decodificar el resto). `null` si no es un estado.</summary>
    public static long? PlayerOf(byte[] bytes)
    {
        return ((bytes.Length == Size) && ((long)bytes[0] == Kind)) ? (long?)((long)bytes[1]) : (long?)(null);
    }

    /// <summary>
    /// Cambia el jugador de un estado ya codificado: el anfitrión lo pone
    /// según la conexión por la que llegó, nunca confía en el que trae.
    /// </summary>
    public static void SetPlayer(byte[] bytes, long playerId)
    {
        bytes[1] = (byte)(playerId);
    }

    /// <summary>
    /// Decodifica en [into] (sin crear estados nuevos). Devuelve el número
    /// de envío y la hora del remitente, o `null` si no es un estado válido.
    /// </summary>
    public static (long Seq, double Time)? Decode(byte[] bytes, RideState into)
    {
        if ((bytes.Length != Size) || ((long)bytes[0] != Kind))
        {
            return null;
        }
        var data = DartByteData.SublistView(bytes);
        long o = 2;
        long seq = data.GetUint32(o);
        o += 4L;
        double time = data.GetFloat64(o);
        o += 8L;
        long flags = data.GetUint8(o);
        o += 1L;
        into.Mounted = (flags & 1) != 0;
        into.Status = ((flags & 4) != 0) ? BirdStatus.Resting : BirdStatus.Tame;
        into.MountT = data.GetFloat32(o);
        o += 4L;
        if ((flags & 2) == 0)
        {
            into.MountT = -1.0;
        }
        o = _readFlight(data, o, into.Rider);
        o = _readFlight(data, o, into.Bird.Body);
        long mode = data.GetUint8(o);
        into.Bird.Mode = (mode < BirdMode.Values.Length) ? BirdMode.Values[mode] : BirdMode.Waiting;
        if ((!_finite(into.Rider)) || (!_finite(into.Bird.Body)))
        {
            return null;
        }
        return (Seq: seq, Time: time);
    }

    public static long _writeFlight(DartByteData d, long o, FlightState f)
    {
        foreach (double v in DartList<double>.Of(new double[] { f.Position.X, f.Position.Y, f.Position.Z }))
        {
            d.SetFloat64(o, v);
            o += 8L;
        }
        foreach (double v in DartList<double>.Of(new double[] { f.Forward.X, f.Forward.Y, f.Forward.Z }))
        {
            d.SetFloat32(o, v);
            o += 4L;
        }
        d.SetUint8(o, f.Mode.Index);
        o += 1L;
        foreach (double v in DartList<double>.Of(new double[]
        {
            f.Speed,
            f.PitchAngle,
            f.Bank,
            f.Climb,
            f.WingPhase,
            f.Tumble,
            f.Lift,
            f.FlapPower,
        }))
        {
            d.SetFloat32(o, v);
            o += 4L;
        }
        // Bit 1: en el agua; bit 2: flotando (`pesca_y_cocina.md` §5.4);
        // bits 3 y 4: planea o cuelga del gancho (una versión vieja no los
        // mira).
        d.SetUint8(o, (((f.InWater ? 1L : 0L) | (f.Afloat ? 2L : 0L)) | (f.Gliding ? 4L : 0L)) | (f.Hooked ? 8L : 0L));
        return o + 1;
    }

    public static long _readFlight(DartByteData d, long o, FlightState f)
    {
        f.Position.SetValues(d.GetFloat64(o), d.GetFloat64(o + 8), d.GetFloat64(o + 16));
        o += 24L;
        f.Forward.SetValues(d.GetFloat32(o), d.GetFloat32(o + 4), d.GetFloat32(o + 8));
        o += 12L;
        long mode = d.GetUint8(o);
        f.Mode = (mode < MotionMode.Values.Length) ? MotionMode.Values[mode] : MotionMode.Grounded;
        o += 1L;
        double next()
        {
            double v = d.GetFloat32(o);
            o += 4L;
            return v;
        }
        var o1_ = f;
        o1_.Speed = next();
        o1_.PitchAngle = next();
        o1_.Bank = next();
        o1_.Climb = next();
        o1_.WingPhase = next();
        o1_.Tumble = next();
        o1_.Lift = next();
        o1_.FlapPower = next();
        o1_.InWater = (d.GetUint8(o) & 1) != 0;
        o1_.Afloat = (d.GetUint8(o) & 2) != 0;
        o1_.Gliding = (d.GetUint8(o) & 4) != 0;
        o1_.Hooked = (d.GetUint8(o) & 8) != 0;
        return o + 1;
    }

    public static bool _finite(FlightState f)
    {
        bool ok(Vector3 v)
        {
            return double.IsFinite(v.X) && double.IsFinite(v.Y) && double.IsFinite(v.Z);
        }
        return ok(f.Position) && ok(f.Forward) && f.Forward.Length2 > 0.25 && double.IsFinite(f.Speed) && double.IsFinite(f.Climb) && double.IsFinite(f.WingPhase);
    }
}
