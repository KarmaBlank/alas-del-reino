#nullable disable
using System.Diagnostics;
using Worldloom.Features.Coop.Data;
using Worldloom.Features.Coop.Domain;
namespace Worldloom.Pruebas;

/// <summary>
/// `Pruebas --rtc [firestore]`: una sala y un invitado de verdad con libwebrtc
/// (`coop.md` §3), presentados en memoria o por Firestore.
/// </summary>
public static class Conexion
{
    /// <summary>Las presentaciones, en memoria.</summary>
    sealed class Memory : SignalingService
    {
        readonly DartStreamController<PeerOffer> _offers = new();
        readonly DartStreamController<(string, string)> _answers = new();
        readonly DartStreamController<DartMap<string, object>> _host = new(), _client = new();
        public Task<bool> CreateRoom(string code, long version = 1) => Task.FromResult(true);
        public Task<bool> RoomExists(string code) => Task.FromResult(true);
        public DartStream<PeerOffer> WatchOffers(string code) => _offers.Stream;
        public Task PublishAnswer(string code, string peerId, string sdp, string type) { _answers.Add((sdp, type)); return Task.CompletedTask; }
        public Task CloseRoom(string code) => Task.CompletedTask;
        public Task<string> CreatePeer(string code, string sdp, string type) { _offers.Add(new("p1", sdp, type)); return Task.FromResult("p1"); }
        public DartStream<(string Sdp, string Type)> WatchAnswer(string code, string peerId) => _answers.Stream;
        public Task AddCandidate(string code, string peerId, bool fromHost, DartMap<string, object> c) { (fromHost ? _host : _client).Add(c); return Task.CompletedTask; }
        public DartStream<DartMap<string, object>> WatchCandidates(string code, string peerId, bool fromHost) => (fromHost ? _host : _client).Stream;
        public Task DeletePeer(string code, string peerId) => Task.CompletedTask;
    }

    static SignalingService Cloud() => new FirestoreRestSignaling(projectId: FirebaseConfig.ProjectId, apiKey: FirebaseConfig.ApiKey);

    public static async Task<int> Run(bool cloud)
    {
        WebrtcNative.Folders.Add(System.IO.Path.GetFullPath(System.Environment.GetEnvironmentVariable("WL_NATIVO") ?? "nativo/webrtc"));
        WebrtcNative.Install();
        if (System.Environment.GetEnvironmentVariable("WL_RTC") == "1")
            System.AppDomain.CurrentDomain.FirstChanceException += (_, e) => System.Console.WriteLine($"  excepción {e.Exception.GetType().Name}: {e.Exception.Message} {e.Exception.StackTrace?.Split('\n')[0]}");
        var shared = new Memory();
        WebRtcTransport host = new(cloud ? Cloud() : shared), guest = new(cloud ? Cloud() : shared);
        var t = Stopwatch.StartNew();
        CoopLink inHost = null;
        var arrived = new TaskCompletionSource();
        var code = await host.Host(l => { inHost = l; arrived.TrySetResult(); });
        System.Console.WriteLine($"sala lista a los {t.ElapsedMilliseconds} ms");
        var link = await guest.Join(code);
        await arrived.Task.WaitAsync(System.TimeSpan.FromSeconds(10));
        System.Console.WriteLine($"conectados a los {t.ElapsedMilliseconds} ms");

        int states = 0, events = 0, wrong = 0;
        inHost.States.Listen(b => { states++; if (b.Length != 700 || b[699] != (byte)(b[0] ^ 0x5a)) wrong++; });
        inHost.Events.Listen(s => { if (s != $"evento ñ {events}") wrong++; events++; });
        var big = new string('ñ', 60000); string back = null;
        link.Events.Listen(s => back = s);
        inHost.SendEvent(big);
        for (var i = 0; i < 200; i++)
        {
            var b = new byte[700]; b[0] = (byte)i; b[699] = (byte)(i ^ 0x5a);
            link.SendState(b); link.SendEvent($"evento ñ {i}");
            await Task.Delay(5);
        }
        await Task.Delay(500);
        System.Console.WriteLine($"{states} de 200 estados, {events} de 200 eventos, {wrong} mal, mensaje largo {(back == big ? "bien" : "MAL")}");
        t.Restart();
        await guest.Close();
        await inHost.Closed.WaitAsync(System.TimeSpan.FromSeconds(30));
        System.Console.WriteLine($"el anfitrión se entera del cierre a los {t.ElapsedMilliseconds} ms");
        await host.Close();
        await Task.Run(WebrtcNative.Stop);
        System.Console.WriteLine("apagado");
        return states > 190 && events == 200 && wrong == 0 && back == big ? 0 : 1;
    }
}
