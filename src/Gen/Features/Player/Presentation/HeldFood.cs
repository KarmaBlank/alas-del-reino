// Traducido de features/player/presentation/held_food.dart.
#nullable disable
namespace Worldloom.Features.Player.Presentation;


/// <summary>
/// Bayas o un pez en la mano del cuerpo en 3.ª persona
/// (`primera_persona.md` §12.2): en la mano derecha, con el antebrazo un
/// poco al frente, como quien ofrece algo a una criatura.
/// </summary>
public partial class HeldFood
{
    /// <summary>La mano está a esto bajo el codo (`TravelerModel`).</summary>
    public static readonly Vector3 _handAt = Vector3.Create(0.0, -0.044, 0.0);
    /// <summary>
    /// Cuánto sube el brazo al frente (rad, hombro) y cuánto se dobla el
    /// codo (rad): la mano queda adelante, a la altura de la cintura.
    /// </summary>
    public const double ShoulderUp = 0.45;
    /// <summary>
    /// Cuánto sube el brazo al frente (rad, hombro) y cuánto se dobla el
    /// codo (rad): la mano queda adelante, a la altura de la cintura.
    /// </summary>
    public const double ElbowBend = 0.75;
    /// <summary>Con la mano en la boca (rad).</summary>
    public const double EatShoulder = 1.15, EatElbow = 2.0;
    /// <summary>Cuánto sube la comida sobre la línea del antebrazo (rad).</summary>
    public const double OfferTilt = 0.4;
    /// <summary>El modelo de lo que se empuña en el cuerpo (`CampView.bodyItem`).</summary>
    public readonly System.Func<string, Node> ItemFor;
    public Node _node;
    /// <summary>Comiendo: cuánto está la mano en la boca y cuánto queda (§13).</summary>
    public double Lift = 0, Left = 1;
    Vector3 _scale;
    public Node _parent;

    public HeldFood(System.Func<string, Node> itemFor)
    {
        this.ItemFor = itemFor;
    }

    /// <summary>
    /// Si [id] se le puede dar a una criatura y se ve en la mano.
    /// También una semilla de árbol (`recursos.md` §5.16): se lleva igual.
    /// </summary>
    public static bool Shows(string id)
    {
        return (FoodClick.Of(id) is not null) || (TreeSeeds.SpeciesOf(id) is not null);
    }

    /// <summary>
    /// Con comida [id] en la mano (y [show]), la pone en la mano derecha de
    /// [t] y adelanta el brazo; si no, la quita.
    /// </summary>
    public void Body(TravelerModel t, string id, bool show)
    {
        Node want = (show && (Lift > 0 || Shows(id))) ? (Node)(ItemFor(id)) : (Node)(null);
        if ((!D.Identical(want, _node)) || (!D.Identical(_parent, t.Elbows[0])))
        {
            Hide();
            _node = want;
            _scale = want?.Scale.Clone();
            if (want is not null)
            {
                t.Elbows[0].Add(want);
                _parent = t.Elbows[0];
            }
        }
        var n = _node;
        if (n is null)
        {
            return;
        }
        n.Visible = true;
        // En el modelo, −X lleva el brazo al frente.
        t.Shoulders[0].Rotation = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), -(ShoulderUp + (EatShoulder - ShoulderUp) * Lift)) * t.Shoulders[0].Rotation;
        t.Elbows[0].Rotation = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), -(ElbowBend + (EatElbow - ElbowBend) * Lift)) * t.Elbows[0].Rotation;
        // Lo empuñado sigue al antebrazo (−Y del codo), que con el brazo así
        // ya apunta al frente; un poco más arriba, para que se vea ofrecido, y
        // girado ¼ de vuelta sobre su largo: el pez muestra el costado.
        n.Position = _handAt.Clone();
        n.Scale = _scale * System.Math.Max(0.001, Left);
        n.Rotation = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), -OfferTilt) * Quaternion.AxisAngle(Vector3.Create(0.0, 1.0, 0.0), System.Math.PI / 2L);
    }

    /// <summary>Lo quita del cuerpo.</summary>
    public void Hide()
    {
        if (_node is not null)
        {
            _node.Scale = _scale;
            if (_parent is { } t1_) t1_.Remove(_node);
        }
        _node = null;
        _parent = null;
    }
}
