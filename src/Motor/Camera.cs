namespace Worldloom.Motor;

public abstract class CameraProjection
{
    public abstract Matrix4 GetProjectionMatrix(double aspectRatio);
}

public class PerspectiveProjection(
    double fovRadiansY = 45 * System.Math.PI / 180, double near = 0.1, double far = 1000.0) : CameraProjection
{
    public double FovRadiansY = fovRadiansY, Near = near, Far = far;

    /// <summary>Profundidad de 0 (cerca) a 1 (lejos), mirando hacia +Z.</summary>
    public override Matrix4 GetProjectionMatrix(double aspectRatio)
    {
        var h = System.Math.Tan(FovRadiansY * 0.5);
        return Matrix4.Create(
            1 / (h * aspectRatio), 0, 0, 0,
            0, 1 / h, 0, 0,
            0, 0, Far / (Far - Near), 1,
            0, 0, -(Far * Near) / (Far - Near), 0);
    }
}

/// <summary>Desde dónde se mira. La derecha es arriba × frente.</summary>
public abstract class Camera
{
    public abstract Vector3 Position { get; }
    public abstract Vector3 Forward { get; }
    public abstract Vector3 Up { get; }
    public Vector3 Right => Up.Cross(Forward).Normalized();
    public abstract CameraProjection Projection { get; }

    public Matrix4 GetViewMatrix()
    {
        Vector3 f = Forward, r = Right, p = Position;
        var u = f.Cross(r).Normalized();
        return Matrix4.Create(
            r.X, u.X, f.X, 0,
            r.Y, u.Y, f.Y, 0,
            r.Z, u.Z, f.Z, 0,
            -r.Dot(p), -u.Dot(p), -f.Dot(p), 1);
    }

    public Matrix4 GetViewTransform(Size dimensions)
    {
        var m = Projection.GetProjectionMatrix(dimensions.Width / dimensions.Height);
        m.Multiply(GetViewMatrix());
        return m;
    }

    public Frustum GetFrustum(Size dimensions) => Frustum.Matrix(GetViewTransform(dimensions));
}

/// <summary>La cámara que va en un nodo: mira hacia su +Z.</summary>
public class NodeCamera(CameraComponent owner) : Camera
{
    static Vector3 Axis(Matrix4 m, int c) =>
        Vector3.Create(m.Storage[c], m.Storage[c + 1], m.Storage[c + 2]).Normalized();
    public override Vector3 Position => owner.Node.GlobalTransform.GetTranslation();
    public override Vector3 Forward => Axis(owner.Node.GlobalTransform, 8);
    public override Vector3 Up => Axis(owner.Node.GlobalTransform, 4);
    public override CameraProjection Projection => owner.Projection;
}
