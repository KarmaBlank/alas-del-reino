import 'dart:async';
import 'dart:typed_data';

/// Una conexión con otro jugador (`coop.md` §4), sin importar cómo viaja
/// (WebRTC por internet, UDP local para probar, memoria en las pruebas).
///
/// Dos canales:
/// - **estado**: no confiable y sin orden; si un paquete se pierde, llega
///   otro a los 50 ms. Nunca hace cola.
/// - **eventos**: confiable y ordenado (texto JSON).
abstract interface class CoopLink {
  Stream<Uint8List> get states;
  Stream<String> get events;

  /// Se completa cuando la conexión se cierra (de cualquier lado).
  Future<void> get closed;

  void sendState(Uint8List bytes);
  void sendEvent(String text);
  Future<void> close();
}

/// Cómo se arma una sala. El dominio no sabe si es WebRTC o UDP.
abstract interface class CoopTransport {
  /// Abre una sala y devuelve su código; cada invitado que llega se
  /// entrega por [onPeer] ya con los dos canales abiertos.
  Future<String> host(void Function(CoopLink link) onPeer);

  /// Se une a la sala [code]; devuelve la conexión con el anfitrión.
  Future<CoopLink> join(String code);

  /// Cierra la sala (anfitrión) y deja de escuchar.
  Future<void> close();
}

/// Error con un mensaje listo para mostrarle al jugador.
class CoopException implements Exception {
  const CoopException(this.message);
  final String message;

  @override
  String toString() => message;
}
