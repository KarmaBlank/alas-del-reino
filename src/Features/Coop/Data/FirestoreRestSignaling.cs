#nullable disable
using System.Net.Http;
namespace Worldloom.Features.Coop.Data;

/// <summary>
/// Las salas en Firestore, por su API web: el que crea la sala deja un
/// documento y los que entran dejan su oferta; de ahí en más la conexión es
/// directa entre las PC.
/// </summary>
public sealed class FirestoreRestSignaling(
    string projectId, string apiKey, DartUri baseUri = null, HttpClient httpClient = null,
    DartDuration pollInterval = null, DartDuration offerPollInterval = null, DartDuration requestTimeout = null,
    long maxPollFailures = 10, System.Func<DartDateTime> now = null) : SignalingService
{
    readonly HttpClient _http = httpClient ?? new HttpClient();
    readonly string _root = $"{(baseUri?.ToString() ?? "https://firestore.googleapis.com").TrimEnd('/')}/v1/projects/{projectId}/databases/(default)/documents";
    readonly DartDuration _poll = pollInterval ?? new(milliseconds: 500), _offerPoll = offerPollInterval ?? new(seconds: 1);
    readonly System.TimeSpan _timeout = (requestTimeout ?? new(seconds: 10)).Span;
    readonly System.Func<DartDateTime> _now = now ?? DartDateTime.Now;

    public void Close() => _http.Dispose();

    readonly record struct Response(int Status, object Json) { public bool Ok => Status is >= 200 and < 300; }

    sealed record Doc(string Name, DartMap<string, object> Fields)
    {
        public string Id => Name[(Name.LastIndexOf('/') + 1)..];
        public static Doc Parse(object json)
        {
            var m = json as DartMap<string, object> ?? new();
            return new($"{m["name"]}", FirestoreRestCodec.DecodeFields(m["fields"]));
        }
    }

    // ── El que crea la sala ──
    public async Task<bool> CreateRoom(string code, long version = 1)
    {
        var fields = Stamps();
        fields["v"] = version;
        var r = await Request("POST", Uri(["rooms"], ("documentId", code)), fields);
        if (r.Ok) return true;
        if (r.Status == 409) return false;
        // Sin permiso para pisar una sala que ya está.
        if (r.Status == 403 && await RoomExists(code)) return false;
        throw Failure(r, $"crear la sala {code}");
    }

    public async Task<bool> RoomExists(string code) => await GetDoc(["rooms", code], $"buscar la sala {code}") != null;

    public DartStream<PeerOffer> WatchOffers(string code)
    {
        var seen = new HashSet<string>();
        return Poll(_offerPoll, async () =>
        {
            var found = new List<PeerOffer>();
            foreach (var d in await List(["rooms", code, "peers"], "leer ofertas"))
                if (seen.Add(d.Name) && Sdp(d.Fields["offer"]) is { } o) found.Add(new(d.Id, o.Sdp, o.Type));
            return found;
        });
    }

    static (string Sdp, string Type)? Sdp(object o) =>
        o is DartMap<string, object> m && m["sdp"] is string sdp && m["type"] is string type ? (sdp, type) : null;
    static DartMap<string, object> Sdp(string sdp, string type) => new() { ["sdp"] = sdp, ["type"] = type };

    public async Task PublishAnswer(string code, string peerId, string sdp, string type)
    {
        var r = await Request("PATCH", Uri(["rooms", code, "peers", peerId], ("updateMask.fieldPaths", "answer"), ("currentDocument.exists", "true")),
            new() { ["answer"] = Sdp(sdp, type) });
        if (!r.Ok) throw Failure(r, "publicar la respuesta");
    }

    public async Task CloseRoom(string code)
    {
        foreach (var p in await List(["rooms", code, "peers"], "cerrar la sala")) await DeletePeer(code, p.Id);
        await Delete(["rooms", code], "borrar la sala");
    }

    // ── El que entra ──
    public async Task<string> CreatePeer(string code, string sdp, string type)
    {
        var fields = Stamps();
        fields["offer"] = Sdp(sdp, type);
        var r = await Request("POST", Uri(["rooms", code, "peers"]), fields);
        if (r.Ok) return Doc.Parse(r.Json).Id;
        if (r.Status == 403 && !await RoomExists(code))
            throw new SignalingException($"La sala {code} ya no existe. ¿El host sigue con el juego abierto?");
        throw Failure(r, "enviar la oferta");
    }

    public DartStream<(string Sdp, string Type)> WatchAnswer(string code, string peerId) => Poll(_poll, async () =>
    {
        var d = await GetDoc(["rooms", code, "peers", peerId], "leer la respuesta");
        return Sdp(d?.Fields["answer"]) is { } a ? new List<(string, string)> { a } : [];
    }, once: true);

    // ── Los dos ──
    static string Side(bool fromHost) => fromHost ? SignalingService.HostCandidates : SignalingService.ClientCandidates;

    public async Task AddCandidate(string code, string peerId, bool fromHost, DartMap<string, object> candidate)
    {
        var fields = new DartMap<string, object>();
        foreach (var (k, v) in candidate) fields[k] = v;
        fields["expiresAt"] = _now().Add(SignalingService.Ttl);
        var r = await Request("POST", Uri(["rooms", code, "peers", peerId, Side(fromHost)]), fields);
        if (!r.Ok) throw Failure(r, "enviar un candidato ICE");
    }

    public DartStream<DartMap<string, object>> WatchCandidates(string code, string peerId, bool fromHost)
    {
        var seen = new HashSet<string>();
        return Poll(_poll, async () =>
        {
            var found = new List<DartMap<string, object>>();
            foreach (var d in await List(["rooms", code, "peers", peerId, Side(fromHost)], "leer candidatos ICE"))
                if (seen.Add(d.Name)) found.Add(d.Fields);
            return found;
        });
    }

    public async Task DeletePeer(string code, string peerId)
    {
        foreach (var host in (bool[])[false, true])
            foreach (var c in await List(["rooms", code, "peers", peerId, Side(host)], "limpiar candidatos"))
                await Delete(["rooms", code, "peers", peerId, Side(host), c.Id], "borrar un candidato");
        await Delete(["rooms", code, "peers", peerId], "borrar la oferta");
    }

    // ── La API ──
    DartMap<string, object> Stamps()
    {
        var at = _now();
        return new() { ["createdAt"] = at, ["expiresAt"] = at.Add(SignalingService.Ttl) };
    }

    string Uri(string[] path, params (string, string)[] query)
    {
        var s = new System.Text.StringBuilder(_root);
        foreach (var p in path) s.Append('/').Append(System.Uri.EscapeDataString(p));
        s.Append("?key=").Append(System.Uri.EscapeDataString(apiKey));
        foreach (var (k, v) in query) s.Append('&').Append(k).Append('=').Append(System.Uri.EscapeDataString(v));
        return s.ToString();
    }

    async Task<Doc> GetDoc(string[] path, string what)
    {
        var r = await Request("GET", Uri(path));
        if (r.Status == 404) return null;
        return r.Ok ? Doc.Parse(r.Json) : throw Failure(r, what);
    }

    async Task<List<Doc>> List(string[] path, string what)
    {
        var all = new List<Doc>();
        string token = null;
        do
        {
            var r = await Request("GET", token == null ? Uri(path, ("pageSize", "100")) : Uri(path, ("pageSize", "100"), ("pageToken", token)));
            if (!r.Ok) throw Failure(r, what);
            var json = r.Json as DartMap<string, object>;
            if (json?["documents"] is System.Collections.IEnumerable docs)
                foreach (var d in docs) all.Add(Doc.Parse(d));
            token = json?["nextPageToken"] is string { Length: > 0 } next ? next : null;
        } while (token != null);
        return all;
    }

    async Task Delete(string[] path, string what)
    {
        var r = await Request("DELETE", Uri(path));
        if (!r.Ok && r.Status != 404) throw Failure(r, what);
    }

    async Task<Response> Request(string method, string uri, DartMap<string, object> fields = null)
    {
        using var q = new HttpRequestMessage(new HttpMethod(method), uri);
        if (fields != null)
        {
            var any = new DartMap<object, object>();
            foreach (var (k, v) in fields) any[k] = v;
            q.Content = new StringContent(DartJson.Encode(new DartMap<string, object> { ["fields"] = FirestoreRestCodec.EncodeFields(any) }),
                System.Text.Encoding.UTF8, "application/json");
        }
        using var limit = new System.Threading.CancellationTokenSource(_timeout);
        try
        {
            using var r = await _http.SendAsync(q, limit.Token);
            var text = await r.Content.ReadAsStringAsync(limit.Token);
            object json = null;
            if (text.Length > 0)
            {
                try { json = DartJson.Decode(text); } catch (DartFormatException) { }
            }
            return new((int)r.StatusCode, json);
        }
        catch (System.OperationCanceledException)
        {
            throw new SignalingException("El servidor de salas (Firestore) no respondió a tiempo. ¿Tienes internet?");
        }
        catch (HttpRequestException e) when (e.HttpRequestError == HttpRequestError.SecureConnectionError)
        {
            throw new SignalingException("Falló la conexión segura con Firestore (¿hora del sistema o proxy?).");
        }
        catch (HttpRequestException e) when (e.InnerException is System.Net.Sockets.SocketException)
        {
            throw new SignalingException("No hay conexión con el servidor de salas (Firestore). ¿Tienes internet?");
        }
        catch (HttpRequestException e)
        {
            throw new SignalingException($"Error HTTP con Firestore: {e.Message}");
        }
    }

    static SignalingException Failure(Response r, string what)
    {
        var err = (r.Json as DartMap<string, object>)?["error"] as DartMap<string, object>;
        string status = $"{err?["status"]}", msg = $"{err?["message"]}";
        var detail = msg == "" ? "" : $" ({msg})";
        return new(r.Status switch
        {
            400 when msg.Contains("api key", System.StringComparison.OrdinalIgnoreCase) =>
                $"Firestore rechazó la clave de la app al {what}{detail}. Revisa FirebaseConfig.",
            400 => $"Firestore rechazó el pedido al {what}{detail}.",
            401 or 403 => $"Firestore denegó el permiso al {what}{detail}. ¿Están publicadas las reglas (firestore.rules)?",
            404 => $"No se encontró lo pedido al {what}.",
            409 => $"Ya existía al {what}.",
            429 => $"Firestore: cuota agotada al {what}. Prueba más tarde.",
            >= 500 => $"El servidor de salas falló al {what} (HTTP {r.Status}{(status == "" ? "" : $" {status}")}). Prueba de nuevo.",
            _ => $"Respuesta inesperada de Firestore al {what} (HTTP {r.Status}){detail}.",
        });
    }

    /// <summary>Pregunta cada tanto mientras alguien escuche. Aguanta unos cortes seguidos.</summary>
    DartStream<T> Poll<T>(DartDuration every, System.Func<Task<List<T>>> tick, bool once = false)
    {
        DartStreamController<T> c = null;
        var active = false;
        async Task Loop()
        {
            var failures = 0;
            while (active)
            {
                try
                {
                    var items = await tick();
                    failures = 0;
                    foreach (var i in items)
                    {
                        if (!active) return;
                        c.Add(i);
                    }
                    if (once && items.Count > 0) break;
                }
                catch (System.Exception e)
                {
                    if (++failures >= maxPollFailures)
                    {
                        if (active) c.AddError(e);
                        break;
                    }
                }
                if (!active) return;
                await Task.Delay(every.Span);
            }
            active = false;
            if (!c.IsClosed) _ = c.Close();
        }
        c = new(onListen: () => { active = true; _ = Loop(); }, onCancel: () => active = false);
        return c.Stream;
    }
}
