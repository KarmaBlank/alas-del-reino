// Traducido de core/perf/young_heap.dart.
#nullable disable
namespace Worldloom.Core.Perf;


/// <summary>
/// La memoria nueva de Dart, donde nace todo objeto (`rendimiento.md` §10.21).
///
/// Todos los isolates la comparten: cada vez que se llena, Dart frena a
/// **todos** los hilos para limpiarla (~2 ms), también al que dibuja. Ya
/// corre en su tope: lo único que baja las pausas es dejar menos basura.
/// </summary>
public static partial class YoungHeap
{
    public static DartWeakReference<object> _witness;

    /// <summary>
    /// Solo pruebas: si hubo una limpieza desde la última pregunta. Nadie más
    /// guarda al testigo, así que la primera se lo lleva.
    /// </summary>
    public static bool Swept()
    {
        bool gone = (_witness is not null) && (_witness.Target is null);
        if (gone || (_witness is null))
        {
            _witness = new DartWeakReference<object>(new object());
        }
        return gone;
    }
}
