namespace Worldloom.Motor;

// Las formas de siempre. Las cuentas están en `PrimitiveArrays.cs`.

public class CuboidGeometry(Vector3 extents, bool debugColors = false)
    : MeshGeometry(PrimitiveArraysLib.BuildCuboidArrays(extents, debugColors));

public class SphereGeometry(double radius = 0.5, long segments = 32, long rings = 16)
    : MeshGeometry(PrimitiveArraysLib.BuildSphereArrays(radius, segments, rings));

public class CylinderGeometry(
    double bottomRadius = 0.5, double topRadius = 0.5, double height = 1.0, long radialSegments = 32,
    long heightSegments = 1, bool bottomCap = true, bool topCap = true)
    : MeshGeometry(PrimitiveArraysLib.BuildCylinderArrays(bottomRadius, topRadius, height, radialSegments, heightSegments, bottomCap, topCap));

public class CapsuleGeometry(double radius = 0.5, double height = 1.0, long radialSegments = 32, long capRings = 8)
    : MeshGeometry(PrimitiveArraysLib.BuildCapsuleArrays(radius, height, radialSegments, capRings));

public class TorusGeometry(double radius = 0.5, double tubeRadius = 0.2, long radialSegments = 32, long tubularSegments = 16)
    : MeshGeometry(PrimitiveArraysLib.BuildTorusArrays(radius, tubeRadius, radialSegments, tubularSegments));
