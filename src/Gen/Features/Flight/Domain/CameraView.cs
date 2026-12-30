// Traducido de features/flight/domain/camera_view.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;


/// <summary>
/// Las vistas que alterna F3 (`primera_persona.md` §3.2), en orden:
/// 1.ª persona → 3.ª detrás → 3.ª de frente → 1.ª. Dart puro.
/// </summary>
public sealed partial class CameraView : DartEnum
{
    public static readonly CameraView First = new("first", 0);
    public static readonly CameraView Behind = new("behind", 1);
    public static readonly CameraView Front = new("front", 2);

    public static readonly DartList<CameraView> Values = DartList<CameraView>.Unmodifiable(new CameraView[] { First, Behind, Front });

    private CameraView(string enumName, long enumIndex) : base(enumName, enumIndex) { }

    /// <summary>La que sigue al apretar F3.</summary>
    public CameraView Next
    {
        get => Values[D.Mod((this.Index + 1), Values.Length)];
    }

    public bool FirstPerson
    {
        get => this == First;
    }

    /// <summary>La cámara delante del viajero, mirándole la cara.</summary>
    public bool Facing
    {
        get => this == Front;
    }

    /// <summary>La vista de ahora, de lo que tiene la cámara.</summary>
    public static CameraView Of(bool firstPerson, bool facing)
    {
        return firstPerson ? First : facing ? Front : Behind;
    }
}
