#nullable disable
using System.Diagnostics;
using System.Linq;
using Worldloom.Features.Coop.Data;
using Worldloom.Features.Coop.Domain;
using Worldloom.Features.Mount.Domain;
namespace Worldloom.Pruebas;

/// <summary>
/// Un segundo jugador sin ventana para probar el coop dentro del juego (solo
/// se abre un juego a la vez), siempre por internet, como la gente:
/// `Pruebas --sala crear [semilla] [segundos]` abre una sala y escribe su
/// código; `Pruebas --sala CÓDIGO [segundos]` entra a la del juego. Se para
/// al lado del otro, da vueltas y cuenta lo que llega.
/// </summary>
public static class Sala
{
    public static async Task<int> Run(string[] a)
    {
        WebrtcNative.Folders.Add(System.IO.Path.GetFullPath(System.Environment.GetEnvironmentVariable("WL_NATIVO") ?? "nativo/webrtc"));
        WebrtcNative.Install();
        var make = a[1] == "crear";
        var seconds = int.Parse(a[^1]);
        var link = new WebRtcTransport(new FirestoreRestSignaling(projectId: FirebaseConfig.ProjectId, apiKey: FirebaseConfig.ApiKey));
        var clock = Stopwatch.StartNew();
        var s = make
            ? await CoopSession.Host(link, name: "Prueba", birdSeed: 1365, planetSeed: long.Parse(a[2]), worldTime: () => 300 + clock.Elapsed.TotalSeconds, worldId: Worldloom.Features.Worlds.Domain.WorldIdentity.New())
            : await CoopSession.Join(link, a[1], name: "Prueba", birdSeed: 1365);
        System.Console.WriteLine($"SALA {s.Code} semilla {s.PlanetSeed} mundo {s.WorldId} yo {s.LocalId}");
        var kinds = new SortedDictionary<string, int>();
        s.OnGame = (from, d) => { var k = $"{d["t"] ?? d["k"] ?? string.Join("+", d.Keys)}"; kinds[k] = kinds.GetValueOrDefault(k) + 1; };
        string closed = null; s.OnClosed = r => closed = r;
        RideState me = null; var seen = 0; double last = 0, moved = 0; Worldloom.Engine.VectorMath.Vector3 was = null;
        while (clock.Elapsed.TotalSeconds < seconds && closed == null)
        {
            var now = clock.Elapsed.TotalSeconds;
            var other = s.Players.Values.FirstOrDefault(p => p.HasState);
            if (other != null)
            {
                seen++;
                var r = other.View.Rider;
                if (was != null) moved += r.Position.DistanceTo(was);
                was = r.Position.Clone();
                me ??= new RideState(rider: r.Copy(), bird: new BirdState(genome: BirdGenome.FromSeed(1365), body: other.View.Bird.Body.Copy()));
                // Enfrente, a 1,2 u, yendo y viniendo.
                var up = r.Position.Normalized();
                var side = up.Cross(r.Forward); side.Normalize();
                me.Rider.Position = r.Position + r.Forward * 1.2 + side * (0.6 * System.Math.Sin(now));
                me.Rider.Forward = side * System.Math.Sign(System.Math.Cos(now));
                me.Rider.Speed = 0.6 * System.Math.Abs(System.Math.Cos(now));
                me.Rider.Mode = r.Mode;
                me.Bird.Body.Position = r.Position + r.Forward * 3 + side * 1.5 + up * 0.8;
            }
            if (me != null) s.Update(now, now - last, me);
            last = now;
            await Task.Delay(16);
        }
        System.Console.WriteLine($"vi al otro {seen} cuadros, se movió {moved:0.0} u, ping {string.Join(",", s.Players.Keys.Select(k => s.PingTo(k)?.ToString("0") ?? "?"))} ms, cierre «{closed}»");
        System.Console.WriteLine("mensajes: " + string.Join(", ", kinds.Select(k => $"{k.Key}×{k.Value}")));
        await s.Leave();
        await Task.Run(WebrtcNative.Stop);
        return seen > 0 ? 0 : 1;
    }
}
