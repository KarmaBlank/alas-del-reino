#nullable disable
using System.Collections.Generic;
using Worldloom.Engine.VectorMath;
using Worldloom.Features.Combat.Domain;
using Worldloom.Motor;
namespace Worldloom.Features.Combat.Presentation;

/// <summary>
/// Las cúpulas de las Barreras alzadas (`forja_y_hechizos.md` §2.7): miden lo
/// que cubren de verdad. Se abren desde la mano y se apagan; nunca de golpe.
/// </summary>
public sealed class WardView(WorldGame game)
{
    sealed class One { public Node Node; public PreprocessedMaterial Mat; public double Open, Hit; public bool Up; public readonly Vector3 At = Vector3.Create(0, 0, 0), Aim = Vector3.Create(0, 0, 0); }
    const int Most = 4;
    readonly Dictionary<string, One> _all = [];
    double _time;

    /// <summary>Este cuadro, la de [who] está alzada en [at] (los pies) hacia [aim].</summary>
    public void Show(string who, Vector3 at, Vector3 aim)
    {
        if (!_all.TryGetValue(who, out var w))
        {
            if (_all.Count >= Most) return;
            var mat = new PreprocessedMaterial("barrera");
            w = new One { Mat = mat, Node = new Node(name: "barrera", mesh: new Mesh(new SphereGeometry(radius: 1.0, segments: 40L, rings: 24L), mat)) };
            w.Node.ShadowCastingMode = ShadowCastingMode.Off;
            w.Node.Layers = RenderLayers.Clouds;
            game.Scene.Add(w.Node);
            _all[who] = w;
        }
        w.Up = true;
        w.At.SetFrom(at);
        w.Aim.SetFrom(aim);
    }

    public void Hit(string who) { if (_all.TryGetValue(who, out var w)) w.Hit = 1; }

    public void Update(double dt)
    {
        _time += dt;
        foreach (var w in _all.Values)
        {
            w.Open += ((w.Up ? 1 : 0) - w.Open) * (1 - System.Math.Exp(-(w.Up ? 14 : 9) * dt));
            w.Hit = System.Math.Max(0, w.Hit - dt * 2.5);
            w.Up = false;
            w.Node.Visible = w.Open > 0.01;
            if (!w.Node.Visible) continue;
            w.Node.Position = w.At.Clone();
            w.Node.Rotation = Quaternion.FromTwoVectors(Vector3.Create(0, 1, 0), w.At.Normalized());
            w.Node.Scale = Vector3.All(ActionFight.WardRadius * (0.3 + 0.7 * w.Open));
            w.Mat.Parameters.SetFloat("time", _time);
            w.Mat.Parameters.SetFloat("fade", w.Open);
            w.Mat.Parameters.SetFloat("hit", w.Hit);
            w.Mat.Parameters.SetVec3("camera", game.CameraPosition);
            w.Mat.Parameters.SetVec3("aim", w.Aim);
        }
    }
}
