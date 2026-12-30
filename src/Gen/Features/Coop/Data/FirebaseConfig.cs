// Traducido de features/coop/data/firebase_config.dart.
#nullable disable
namespace Worldloom.Features.Coop.Data;


/// <summary>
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
/// </summary>
public static partial class FirebaseConfig
{
    public const string ProjectId = "echos-del-tiempo";
    public const string ApiKey = "AIzaSyAGLze3NZzAgeK-Ihp3Li9ReLH7wv_04UY";

    public static bool IsConfigured
    {
        get => DartString.IsNotEmpty(ProjectId) && DartString.IsNotEmpty(ApiKey);
    }
}
