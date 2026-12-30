// Traducido de features/coop/data/signaling_service.dart.
#nullable disable
namespace Worldloom.Features.Coop.Data;


/// <summary>Una oferta de un cliente que quiere entrar a la sala.</summary>
public partial class PeerOffer
{
    public readonly string PeerId;
    public readonly string Sdp;
    public readonly string Type;

    public PeerOffer(string peerId, string sdp, string type)
    {
        this.PeerId = peerId;
        this.Sdp = sdp;
        this.Type = type;
    }
}

/// <summary>
/// Falla de la señalización con un mensaje en castellano listo para
/// mostrar (la sesión WebRTC lo envuelve en una `NetException`).
/// </summary>
public partial class SignalingException : System.Exception
{
    public readonly string Message;

    public SignalingException(string message)
    {
        this.Message = message;
    }

    public override string ToString()
    {
        return Message;
    }
}

/// <summary>
/// Operaciones de señalización que necesita `WebRtcTransport` para
/// armar las conexiones (SDP offer/answer + ICE). **No** transporta el
/// juego: una vez abierto el `RTCDataChannel`, todo viaja P2P. Ver
/// docs/specs/coop.md §3 (documentos y reglas).
///
/// ```
/// rooms/{code}                                   {v, createdAt, expiresAt}
/// rooms/{code}/peers/{peerId}                    {offer, answer?, createdAt, expiresAt}
/// rooms/{code}/peers/{peerId}/clientCandidates/* ICE del cliente
/// rooms/{code}/peers/{peerId}/hostCandidates/*   ICE del host
/// ```
///
/// Implementaciones: `FirestoreSignalingService` (SDK `cloud_firestore`,
/// web/Android/iOS) y `FirestoreRestSignaling` (API REST, escritorio).
/// Los `watch*` son streams: cancelar la suscripción deja de escuchar
/// (en REST, deja de consultar).
///
/// Este archivo es Dart puro (sin Flutter) a propósito: lo usa también
/// `tool/coop_signaling_smoke.dart`.
/// </summary>
public interface SignalingService
{
    /// <summary>Cuánto vive un documento si nadie lo borra (política TTL).</summary>
    public static readonly DartDuration Ttl = new DartDuration(hours: 6L);
    public const string ClientCandidates = "clientCandidates";
    public const string HostCandidates = "hostCandidates";

    /// <summary>Crea `rooms/{code}` si no existe. `false` si el código ya está usado.</summary>
    Task<bool> CreateRoom(string code, long version = 1);

    Task<bool> RoomExists(string code);

    /// <summary>Ofertas nuevas de clientes (cada `peers/*` se emite una sola vez).</summary>
    DartStream<PeerOffer> WatchOffers(string code);

    Task PublishAnswer(string code, string peerId, string sdp, string type);

    /// <summary>Borra la sala y todo lo que cuelga de ella.</summary>
    Task CloseRoom(string code);

    /// <summary>Crea `peers/{auto}` con la oferta; devuelve el id.</summary>
    Task<string> CreatePeer(string code, string sdp, string type);

    /// <summary>La respuesta del host, cuando llega.</summary>
    DartStream<(string Sdp, string Type)> WatchAnswer(string code, string peerId);

    // --- ICE (ambos) ---
    Task AddCandidate(string code, string peerId, bool fromHost, DartMap<string, object> candidate);

    /// <summary>Candidatos nuevos de un lado ([fromHost]: los del host).</summary>
    DartStream<DartMap<string, object>> WatchCandidates(string code, string peerId, bool fromHost);

    /// <summary>Borra el documento de un cliente y sus candidatos.</summary>
    Task DeletePeer(string code, string peerId);
}
