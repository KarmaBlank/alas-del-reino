#nullable disable
namespace Worldloom.Features.Creatures.Presentation;

/// <summary>Lo que se le está dando a una criatura (`criaturas.md` §17.10.8).</summary>
public class Feeding
{
    public CreatureControllerLive L;
    public string Item, Name, Line;
    public Node Node;
    public Vector3 From;
    public double T, Before, After, Joy, Scale = 1;
    public int Bites;
    public bool Loved;
}

public partial class CreatureController
{
    /// <summary>Un modelo nuevo de la comida, y las migas y el ruido de un mordisco: los pone la página.</summary>
    public System.Func<string, Node> FoodNode;
    public System.Action<Vector3, Vector3, string, int> OnBite;
    /// <summary>Lo último que se dio, para el aviso; sube <see cref="FeedTick"/> cada cuadro mientras se ve.</summary>
    public Feeding Fed;
    public readonly ValueNotifier<long> FeedTick = new(0);
    readonly System.Collections.Generic.List<Feeding> _feedings = [];

    void _feed(CreatureControllerLive l, string item, string name, double before, double after, bool loved, string line)
    {
        // Le das otra antes de que termine: esta reemplaza a la anterior.
        foreach (var old in _feedings.ToArray()) if (ReferenceEquals(old.L, l)) _endFeeding(old);
        var up = l.Body.Center.Normalized();
        var f = new Feeding
        {
            L = l, Item = item, Name = name, Line = line, Before = before, After = after, Loved = loved,
            Joy = loved ? BodyTalk.JoyLoved : BodyTalk.JoyLiked,
            From = HandAt?.Invoke(0)?.Clone() ?? Game.LocalState.Rider.Position + up * 0.2,
            Node = item is null ? null : FoodNode?.Invoke(item),
        };
        if (Game.FirstPersonAmount > 0.5) f.From = Game.CameraPosition + Game.CameraLook * 0.3 - up * 0.1;
        if (f.Node is not null)
        {
            // En la boca de una grande también se ve.
            f.Scale = System.Math.Clamp(l.Body.HeadRadius / 0.09, 1.2, 3.0);
            Game.Scene.Add(f.Node);
        }
        l.EatUntil = _clock + FeedGesture.End;
        _feedings.Add(f);
        Fed = f;
        OnPet?.Invoke();
        _feedPose(f);
    }

    void _endFeeding(Feeding f)
    {
        if (f.Node is not null) Game.Scene.Remove(f.Node);
        f.Node = null;
        f.L.Body.Chew = 0;
        _feedings.Remove(f);
    }

    /// <summary>Come quieta: baja la cabeza a buscarla, la toma y mastica mirándote.</summary>
    void _feedPose(Feeding f)
    {
        var b = f.L.Body;
        b.DesiredVelocity.SetZero();
        b.FaceTarget = null;
        b.Gesture = FeedGesture.Reaches(f.T) ? BodyGesture.Eat : BodyGesture.Stand;
        b.Chew = FeedGesture.Bite(f.T);
        b.LookTarget = f.T < FeedGesture.Take && f.Node is not null ? f.Node.LocalTransform.GetTranslation() : Game.LocalState.Rider.Position + Game.LocalState.Rider.Position.Normalized() * 0.25;
    }

    public void _feedPose(CreatureControllerLive l)
    {
        foreach (var f in _feedings) if (ReferenceEquals(f.L, l)) _feedPose(f);
    }

    void _stepFeeding(double dt)
    {
        foreach (var f in _feedings.ToArray())
        {
            f.T += dt;
            var b = f.L.Body;
            if (f.L.Leaving || f.T >= FeedGesture.End)
            {
                _endFeeding(f);
                // Tragó: se pone contenta (§17.10.7).
                b.Joy = f.Joy;
                if (f.Loved && f.L.Genome.Size <= BodyTalk.Hopper && !ReferenceEquals(f.L, _companion)) f.L.Hop = HopTime;
                continue;
            }
            var up = b.Center.Normalized();
            var fwd = b.Forward;
            var mouth = b.HeadPosition + fwd * (b.HeadRadius * 1.25) - up * (b.HeadRadius * 0.35);
            var before = b.HeadPosition + fwd * (b.HeadRadius * 1.6);
            var land = before.Normalized() * (Game.FlightWorld.SurfaceRadius(before.Normalized()) + 0.03);
            var (way, arc) = FeedGesture.Flight(f.T);
            var at = f.From + (land - f.From) * way + up * (0.25 * arc);
            at += (mouth - at) * FeedGesture.Held(f.T);
            if (f.Node is not null)
            {
                var m = Matrix4.Compose(at, Quaternion.AxisAngle(up, f.T * 5 * (1 - FeedGesture.Held(f.T))) * Quaternion.FromTwoVectors(Vector3.Create(0, 1, 0), up), Vector3.Create(1, 1, 1) * System.Math.Max(0.001, f.Scale * (0.6 + 0.4 * way) * FeedGesture.Left(f.T)));
                f.Node.LocalTransform = m;
            }
            _feedPose(f);
            for (; f.Bites < FeedGesture.Taken(f.T); f.Bites++) OnBite?.Invoke(mouth, fwd, f.Item, f.Bites);
        }
        if (Fed is not null)
        {
            if (!_feedings.Contains(Fed)) Fed.T += dt;
            if (Fed.T >= FeedGesture.Shown) Fed = null;
            FeedTick.Value++;
        }
    }
}
