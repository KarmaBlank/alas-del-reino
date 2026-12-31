// Traducido de features/audio/data/music_engine.dart.
#nullable disable
namespace Worldloom.Features.Audio.Data;

public static partial class MusicEngineLib
{

    /// <summary>
    /// El isolate de la música (`audio.md` §8.5): sintetiza, mezcla y llena
    /// los búferes de `waveOut`. El hilo del juego solo le manda mensajes:
    ///
    /// - `{'play': tema o null, 'in': s, 'out': s}`: cambio de tema;
    /// - `{'volume': 0..1}`;
    /// - `{'ambient': [viento, ráfagas, hojas, nube]}`: niveles buscados del
    ///   ambiente (`audio.md` §9), cada uno 0..1;
    /// - `{'ambientVolume': 0..1}`: también el de los efectos (§10.8);
    /// - `{'sfx': [...]}`: un efecto (`SfxEvent.toList`);
    /// - `{'titan': [...]}` (`TitanNote.ToList`), `{'titanNear': 0..1}` y `{'menu': bool}` (§13);
    /// - `{'stop': true}`: cierra la salida y termina.
    ///
    /// Con [capture] (el video por cuadros, `trailer.md` §6) no suena: la
    /// mezcla avanza con el tiempo simulado y se graba en un `.wav`:
    ///
    /// - `{'render': s}`: avanza s segundos (un cuadro, 1/60);
    /// - `{'record': true}`: desde ahora se graba (false: deja de grabar);
    /// - `{'save': ruta, 'reply': SendPort}`: escribe el `.wav` y contesta
    ///   true (o false si no pudo).
    ///
    /// Devuelve su puerto, o null si no hay salida (otra plataforma).
    /// </summary>
    public static async Task<DartSendPort> SpawnMusicEngine(bool capture = false)
    {
        if ((!DartPlatform.IsWindows) && (!capture))
        {
            return null;
        }
        var rx = new DartReceivePort();
        try
        {
            await DartIsolate.Spawn(capture ? (System.Action<DartSendPort>)(MusicEngineLib._captureMain) : (System.Action<DartSendPort>)(MusicEngineLib._engineMain), rx.SendPort, debugName: "musica");
            var first = await rx.First.Timeout(new DartDuration(seconds: 10L));
            return (first is DartSendPort) ? (DartSendPort)(((DartSendPort)first)) : (DartSendPort)(null);
        }
        catch (System.Exception _)
        {
            rx.Close();
            return null;
        }
    }

    /// <summary>El tema de ese nombre (null: silencio).</summary>
    static MusicTheme ThemeOf(string name)
    {
        foreach (var t in MusicTheme.Values) if (t.EnumName == name) return t;
        return null;
    }

    /// <summary>
    /// Los mensajes comunes a las dos salidas (volumen, ambiente, efectos,
    /// tema).
    /// </summary>
    public static void _apply(MusicMixer mixer, DartMap<object, object> m)
    {
        var v = m["volume"];
        if (D.IsNum(v))
        {
            mixer.Volume = D.Num(v);
        }
        var av = m["ambientVolume"];
        if (D.IsNum(av))
        {
            mixer.Ambient.Volume = D.Num(av);
            mixer.Sfx.Volume = D.Num(av);
            mixer.Titans.Volume = D.Num(av);
            mixer.Storm.Volume = D.Num(av);
        }
        var fx = m["sfx"];
        if (D.IsList(fx))
        {
            var e = SfxEvent.FromList(D.AsList<object>(fx));
            if (e is not null)
            {
                mixer.Sfx.Play(e);
            }
        }
        if (D.IsList(m["titan"]) && TitanNote.FromList(D.AsList<object>(m["titan"])) is { } note) mixer.Titans.Play(note);
        if (D.IsList(m["storm"]) && StormLevels.FromList(D.AsList<object>(m["storm"])) is { } storm) mixer.Storm.Target = storm;
        if (D.IsList(m["thunder"]) && D.AsList<object>(m["thunder"]) is { Length: 2 } th && D.IsNum(th[0]) && D.IsNum(th[1])) mixer.Storm.Strike(D.Num(th[0]), D.Num(th[1]));
        if (m["menu"] is bool menu) mixer.Music.Eager = menu;
        if (D.IsNum(m["titanNear"])) mixer.Titans.Presence = System.Math.Clamp(D.Num(m["titanNear"]), 0, 1);
        var amb = m["ambient"];
        if (D.IsList(amb))
        {
            mixer.Ambient.Target = AmbientLevels.FromList(D.AsList<object>(amb));
        }
        if (m.ContainsKey("play"))
        {
            mixer.Play(ThemeOf(m["play"] as string), fadeIn: ((D.NumOrNull(m["in"])) is { } t1_ ? t1_ : default(double?)) ?? 3.0, fadeOut: ((D.NumOrNull(m["out"])) is { } t2_ ? t2_ : default(double?)) ?? 3.0);
        }
    }

    /// <summary>El video por cuadros (`trailer.md` §6): sin placa, al paso del juego.</summary>
    public static void _captureMain(DartSendPort reply)
    {
        var rx = new DartReceivePort();
        // En un video corto la música empieza enseguida, siempre la misma.
        var mixer = new MusicMixer();
        mixer.Music.Rest(1);
        reply.Send(rx.SendPort);
        var rec = new WavRecorder(inRate: SynthLib.MusicRate);
        bool recording = false;
        double acc = 0.0;
        short[] block = new short[0L];
        rx.Listen((object m) =>
        {
            if (!(D.IsMap(m)))
            {
                return;
            }
            MusicEngineLib._apply(mixer, D.AsMap<object, object>(m));
            var dt = D.AsMap<object, object>(m)["render"];
            if (D.IsNum(dt))
            {
                acc += D.Num(dt) * SynthLib.MusicRate;
                long n = D.Floor(acc);
                acc -= n;
                if (n > 0)
                {
                    if (block.Length < n * 2)
                    {
                        block = new short[n * 2];
                    }
                    mixer.Render(block, n);
                    if (recording)
                    {
                        rec.Add(block, n);
                    }
                }
            }
            var record = D.AsMap<object, object>(m)["record"];
            if (record is bool)
            {
                recording = ((bool)record);
            }
            var path = D.AsMap<object, object>(m)["save"];
            if (path is string)
            {
                bool ok = true;
                try
                {
                    new DartFile(((string)path)).WriteAsBytesSync(rec.ToWav());
                }
                catch (DartFileSystemException)
                {
                    ok = false;
                }
                if (((DartSendPort)D.AsMap<object, object>(m)["reply"]) is { } t3_) t3_.Send(ok);
            }
            if (D.Eq(D.AsMap<object, object>(m)["stop"], true))
            {
                rx.Close();
            }
        });
    }

    public static void _engineMain(DartSendPort reply)
    {
        // 6 × 1 024 (≈ 0,14 s): que el paso caiga con el pie (§10.8).
        var @out = WaveOut.Open(rate: SynthLib.MusicRate, frames: 1024L, buffers: 6L);
        if (@out is null)
        {
            reply.Send(null);
            return;
        }
        var rx = new DartReceivePort();
        reply.Send(rx.SendPort);
        // Sin tema de pelea (§8.8.4): en la pelea el director manda silencio.
        // Cada vez que se abre el juego, otra música (§12).
        var mixer = new MusicMixer(System.Environment.TickCount & 0xffffff);
        DartTimer timer = default;
        rx.Listen((object m) =>
        {
            if (!(D.IsMap(m)))
            {
                return;
            }
            MusicEngineLib._apply(mixer, D.AsMap<object, object>(m));
            if (D.Eq(D.AsMap<object, object>(m)["stop"], true))
            {
                if (timer is { } t4_) t4_.Cancel();
                @out.Close();
                rx.Close();
            }
        });
        // Llena cada búfer libre; con 6 de ~23 ms hay ~0,14 s de colchón.
        void pump()
        {
            for (short[] b = @out.FreeBuffer(); b is not null; b = @out.FreeBuffer())
            {
                mixer.Render(b, @out.Frames);
                @out.Submit();
            }
        }
        timer = DartTimer.Periodic(new DartDuration(milliseconds: 10L), (DartTimer _1) => { pump(); });
    }
}
