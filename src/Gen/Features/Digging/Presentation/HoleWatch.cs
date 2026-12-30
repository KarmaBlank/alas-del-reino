// Traducido de features/digging/presentation/hole_watch.dart.
#nullable disable
namespace Worldloom.Features.Digging.Presentation;


/// <summary>
/// Con `--foto-cueva`: cuenta, cuadro por cuadro, los trozos con el terreno
/// abierto y sin una malla entera encima (`cuevas_v2.md` §13.12). Tiene que
/// dar 0. `ALAS_RELEVO_VIEJO=1` vuelve a soltar la malla sin esperar al
/// terreno, para comparar.
/// </summary>
public partial class HoleWatch
{
    public static readonly bool Old = DartPlatform.Environment["ALAS_RELEVO_VIEJO"] == "1";
    /// <summary>
    /// `ALAS_FOTO_HUECOS=1` (con `ALAS_FOTO_BOCAS=1`): solo esta medida, un
    /// minuto volando ida y vuelta frente a una boca.
    /// </summary>
    public static readonly bool Wanted = DartPlatform.Environment["ALAS_FOTO_HUECOS"] == "1";
    public readonly DigController C;
    /// <summary>Los trozos con el terreno abierto y sus secciones.</summary>
    public readonly DartMap<long, DartSet<long>> _open = new DartMap<long, DartSet<long>>();
    public long ChunkFrames = 0;
    public long Frames = 0;
    public long Seen = 0;
    public long Worst = 0;
    public double Seconds = 0.0;

    public HoleWatch(DigController c)
    {
        this.C = c;
    }

    public void Tick(double dt)
    {
        var terrain = C.Game.Terrain;
        if (terrain is null)
        {
            return;
        }
        Frames++;
        foreach (long k in terrain.Sinks)
        {
            // Abierto recién cuando el parche ya se rehízo.
            if ((!_open.ContainsKey(k)) && (!terrain.SinkApplied(k)))
            {
                continue;
            }
            var secs = ((C._chunks[k] ?? C._closing[k]) is { } t1_ ? t1_.Secs : default(DartSet<long>));
            if (secs is null)
            {
                continue;
            }
            if (!_open.ContainsKey(k))
            {
                Seen++;
            }
            _open[k] = secs;
        }
        _open.RemoveWhere((long k, DartSet<long> _1) => (!terrain.Sinks.Contains(k)) && terrain.SinkApplied(k));
        long bad = 0;
        foreach (var secs in _open.Values)
        {
            if (secs.Any((long k) =>
            {
                var s = C._secs[k];
                return (s is null) || (!s.Built) || C._fadingIn.ContainsKey(s.Node);
            }))
            {
                bad++;
            }
        }
        if (bad > 0)
        {
            Seconds += dt;
        }
        ChunkFrames += bad;
        Worst = System.Math.Max(Worst, bad);
    }

    public string Report
    {
        get => ($"Huecos del relevo{(Old ? " (sin el arreglo)" : "")}: " + $"{ChunkFrames} trozos-cuadro en {D.ToStringAsFixed(Seconds, 1L)} s con " + $"alguno, a lo sumo {Worst} a la vez; {Seen} trozos abiertos, {Frames} " + "cuadros");
    }
}
