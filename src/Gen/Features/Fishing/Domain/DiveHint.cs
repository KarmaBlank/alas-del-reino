// Traducido de features/fishing/domain/dive_hint.dart.
#nullable disable
namespace Worldloom.Features.Fishing.Domain;


/// <summary>
/// Que se entienda que se puede bucear montado (`pesca_y_cocina.md`
/// §5.6, TABLERO 3): bucear con una criatura de agua ya funcionaba
/// (`criaturas.md` §18.1, §18.6), pero nada en pantalla lo decía.
///
/// - Flotando montado en una de agua: «Mantén C  Bucear con tu criatura»,
///   hasta que bucees [learnedAfter] veces en la partida.
/// - Buceando montado, los primeros [reminderSeconds] s de esas primeras
///   veces: cómo subir y nadar.
/// - La primera vez que te hundes montado, un aviso: la criatura te da
///   aire.
///
/// Dart puro: lo prueba `dive_hint_test.dart`.
/// </summary>
public partial class DiveHint
{
    /// <summary>Buceos montado tras los que ya no hace falta el aviso.</summary>
    public const long LearnedAfter = 3;
    /// <summary>Segundos que dura el recordatorio al empezar a bucear.</summary>
    public const double ReminderSeconds = 5.0;
    public const string FloatText = "Mantén C  Bucear con tu criatura";
    public const string DiveText = "Suelta C: sube sola  ·  Espacio  Brazada";
    public const string AirText = "Tu criatura te envuelve en una burbuja: respiras bajo el agua";
    public long Dives = 0;
    public bool _wasDiving = false;
    public bool _toldAir = false;
    public double _diveT = 0.0;

    /// <summary>
    /// Avanza [dt] s. [swimMount]: montado en una de agua (que bucea);
    /// [inWater]: en el agua; [diving]: bajo la superficie. Devuelve el
    /// aviso de abajo (null: ninguno) y, una sola vez, el mensaje del aire.
    /// </summary>
    public (string Prompt, string Toast) Update(double dt, bool swimMount, bool inWater, bool diving)
    {
        string toast = default;
        bool under = swimMount && diving;
        if (under && (!_wasDiving))
        {
            Dives++;
            _diveT = 0.0;
            if (!_toldAir)
            {
                _toldAir = true;
                toast = AirText;
            }
        }
        _wasDiving = under;
        if (under)
        {
            _diveT += dt;
        }
        bool learning = Dives <= LearnedAfter;
        string prompt = default;
        if (swimMount && inWater && (!diving) && Dives < LearnedAfter)
        {
            prompt = FloatText;
        }
        else if (under && learning && _diveT < ReminderSeconds)
        {
            prompt = DiveText;
        }
        return (Prompt: prompt, Toast: toast);
    }
}
