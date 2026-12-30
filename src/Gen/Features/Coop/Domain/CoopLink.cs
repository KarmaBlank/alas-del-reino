// Traducido de features/coop/domain/coop_link.dart.
#nullable disable
namespace Worldloom.Features.Coop.Domain;


/// <summary>
/// Una conexión con otro jugador (`coop.md` §4), sin importar cómo viaja
/// (WebRTC por internet, UDP local para probar, memoria en las pruebas).
///
/// Dos canales:
/// - **estado**: no confiable y sin orden; si un paquete se pierde, llega
///   otro a los 50 ms. Nunca hace cola.
/// - **eventos**: confiable y ordenado (texto JSON).
/// </summary>
public interface CoopLink
{

    DartStream<byte[]> States { get; }

    DartStream<string> Events { get; }

    /// <summary>Se completa cuando la conexión se cierra (de cualquier lado).</summary>
    Task Closed { get; }

    void SendState(byte[] bytes);

    void SendEvent(string text);

    Task Close();
}

/// <summary>Cómo se arma una sala. El dominio no sabe si es WebRTC o UDP.</summary>
public interface CoopTransport
{

    /// <summary>
    /// Abre una sala y devuelve su código; cada invitado que llega se
    /// entrega por [onPeer] ya con los dos canales abiertos.
    /// </summary>
    Task<string> Host(System.Action<CoopLink> onPeer);

    /// <summary>Se une a la sala [code]; devuelve la conexión con el anfitrión.</summary>
    Task<CoopLink> Join(string code);

    /// <summary>Cierra la sala (anfitrión) y deja de escuchar.</summary>
    Task Close();
}

/// <summary>Error con un mensaje listo para mostrarle al jugador.</summary>
public partial class CoopException : System.Exception
{
    public readonly string Message;

    public CoopException(string message)
    {
        this.Message = message;
    }

    public override string ToString()
    {
        return Message;
    }
}
