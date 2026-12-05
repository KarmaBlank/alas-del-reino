/// Proyecto de Firebase del coop (`coop.md` §3, §8): el mismo de Ecos del
/// Tiempo (decisión del dueño), solo para que los jugadores se encuentren
/// (señalización WebRTC por Firestore, colección `rooms` con sus reglas).
///
/// La clave web de Firebase no es secreta (va dentro de cualquier app
/// web o ejecutable): lo que protege los datos son las reglas
/// (`firestore.rules`) y que todo vence a las 6 h.
///
/// Mientras esté vacío, el juego solo ofrece la sala local (`--sala-local`,
/// para probar con dos copias en la misma PC).
abstract final class FirebaseConfig {
  static const projectId = 'echos-del-tiempo';
  static const apiKey = 'AIzaSyAGLze3NZzAgeK-Ihp3Li9ReLH7wv_04UY';

  static bool get isConfigured => projectId.isNotEmpty && apiKey.isNotEmpty;
}
