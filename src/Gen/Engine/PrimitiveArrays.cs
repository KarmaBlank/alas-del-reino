// Traducido de engine/primitive_arrays.dart.
#nullable disable
namespace Worldloom.Engine;

public static partial class PrimitiveArraysLib
{

    /// <summary>
    /// Generates the vertex arrays for a [CuboidGeometry] sized to [extents].
    ///
    /// Each face is emitted as its own four vertices carrying that face's flat
    /// outward normal, so the box shades (and receives shadows) with crisp,
    /// flat faces. When [debugColors] is true each vertex also carries its
    /// corner's distinct debug color; otherwise no vertex colors are emitted.
    /// </summary>
    public static (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords) BuildCuboidArrays(Vector3 extents, bool debugColors = false)
    {
        var e = extents * 0.5;
        var corners = DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(-e.X, -e.Y, -e.Z),
            Vector3.Create(e.X, -e.Y, -e.Z),
            Vector3.Create(e.X, e.Y, -e.Z),
            Vector3.Create(-e.X, e.Y, -e.Z),
            Vector3.Create(-e.X, -e.Y, e.Z),
            Vector3.Create(e.X, -e.Y, e.Z),
            Vector3.Create(e.X, e.Y, e.Z),
            Vector3.Create(-e.X, e.Y, e.Z),
        });
        var cornerColors = DartList<DartList<double>>.Unmodifiable(new DartList<double>[]
        {
            DartList<double>.Unmodifiable(new double[] { 1.0, 0.0, 0.0, 1.0 }),
            DartList<double>.Unmodifiable(new double[] { 0.0, 1.0, 0.0, 1.0 }),
            DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, 1.0, 1.0 }),
            DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, 0.0, 1.0 }),
            DartList<double>.Unmodifiable(new double[] { 0.0, 1.0, 1.0, 1.0 }),
            DartList<double>.Unmodifiable(new double[] { 1.0, 0.0, 1.0, 1.0 }),
            DartList<double>.Unmodifiable(new double[] { 1.0, 1.0, 0.0, 1.0 }),
            DartList<double>.Unmodifiable(new double[] { 1.0, 1.0, 1.0, 1.0 }),
        });
        // Each face: its four corner indices wound (a, b, c, d) so the outward
        // normal follows the engine's front-face convention, plus that normal.
        var faces = DartList<(DartList<long>, DartList<double>)>.Unmodifiable(new (DartList<long>, DartList<double>)[]
        {
            (DartList<long>.Unmodifiable(new long[] { 0L, 1L, 2L, 3L }), DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, -1.0 })),
            (DartList<long>.Unmodifiable(new long[] { 1L, 5L, 6L, 2L }), DartList<double>.Unmodifiable(new double[] { 1.0, 0.0, 0.0 })),
            (DartList<long>.Unmodifiable(new long[] { 5L, 4L, 7L, 6L }), DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, 1.0 })),
            (DartList<long>.Unmodifiable(new long[] { 4L, 0L, 3L, 7L }), DartList<double>.Unmodifiable(new double[] { -1.0, 0.0, 0.0 })),
            (DartList<long>.Unmodifiable(new long[] { 3L, 2L, 6L, 7L }), DartList<double>.Unmodifiable(new double[] { 0.0, 1.0, 0.0 })),
            (DartList<long>.Unmodifiable(new long[] { 4L, 5L, 1L, 0L }), DartList<double>.Unmodifiable(new double[] { 0.0, -1.0, 0.0 })),
        });
        // Texture coordinates follow the glTF convention (v = 0 at the top of the
        // image), matching how image rows are uploaded, so face UVs put v = 1 on
        // the bottom edge of each face.
        var faceUvs = DartList<DartList<double>>.Unmodifiable(new DartList<double>[]
        {
            DartList<double>.Unmodifiable(new double[] { 0.0, 1.0 }),
            DartList<double>.Unmodifiable(new double[] { 1.0, 1.0 }),
            DartList<double>.Unmodifiable(new double[] { 1.0, 0.0 }),
            DartList<double>.Unmodifiable(new double[] { 0.0, 0.0 }),
        });
        float[] positions = new float[24L * 3L];
        float[] normals = new float[24L * 3L];
        float[] texCoords = new float[24L * 2L];
        float[] colors = debugColors ? (float[])(new float[24L * 4L]) : (float[])(null);
        DartList<long> indices = new DartList<long>();
        for (long f = 0; f < faces.Length; f++)
        {
            var (cornerIndices, normal) = faces[f];
            long @base = f * 4;
            for (long i = 0; i < 4; i++)
            {
                long v = @base + i;
                var corner = corners[cornerIndices[i]];
                positions[v * 3] = (float)(corner.X);
                positions[v * 3 + 1] = (float)(corner.Y);
                positions[v * 3 + 2] = (float)(corner.Z);
                normals[v * 3] = (float)(normal[0]);
                normals[v * 3 + 1] = (float)(normal[1]);
                normals[v * 3 + 2] = (float)(normal[2]);
                texCoords[v * 2] = (float)(faceUvs[i][0]);
                texCoords[v * 2 + 1] = (float)(faceUvs[i][1]);
                if (colors is not null)
                {
                    var color = cornerColors[cornerIndices[i]];
                    colors[v * 4] = (float)(color[0]);
                    colors[v * 4 + 1] = (float)(color[1]);
                    colors[v * 4 + 2] = (float)(color[2]);
                    colors[v * 4 + 3] = (float)(color[3]);
                }
            }
            // Two CCW triangles matching the outward face normal:
            // (a, d, b) and (d, c, b).
            indices.AddAll(DartList<long>.Of(new long[] { @base, @base + 3, @base + 1, @base + 3, @base + 2, @base + 1 }));
        }
        return (Colors: colors, Indices: indices, Normals: normals, Positions: positions, TexCoords: texCoords);
    }

    /// <summary>
    /// Generates the vertex arrays for a [PlaneGeometry].
    /// Builds the vertex arrays for a [WedgeGeometry] of `(width, height,
    /// run)` [size]. Flat per-face normals; faces are wound to match the
    /// engine's front-face convention (as [buildCuboidArrays] does).
    /// </summary>
    public static (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords) BuildWedgeArrays(Vector3 size)
    {
        double hx = size.X / 2L;
        double hz = size.Z / 2L;
        double y = size.Y;
        var l0 = Vector3.Create(-hx, 0.0, -hz);
        // low edge (y = 0), -Z
        var l1 = Vector3.Create(hx, 0.0, -hz);
        var b0 = Vector3.Create(-hx, 0.0, hz);
        // back-bottom, +Z
        var b1 = Vector3.Create(hx, 0.0, hz);
        var t0 = Vector3.Create(-hx, y, hz);
        // back-top, +Z
        var t1 = Vector3.Create(hx, y, hz);
        // Slope faces up and toward the low (-Z) edge.
        var slopeN = Vector3.Create(0.0, size.Z, -size.Y).Normalized();
        DartList<double> positions = new DartList<double>();
        DartList<double> normals = new DartList<double>();
        DartList<double> texCoords = new DartList<double>();
        DartList<long> indices = new DartList<long>();
        void addVert(Vector3 p, Vector3 n, double u, double v)
        {
            positions.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z }));
            normals.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z }));
            texCoords.AddAll(DartList<double>.Of(new double[] { u, v }));
        }
        void addQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            long @base = D.DivInt(positions.Length, 3);
            // v = 0 at the top of the image (the glTF convention; see faceUvs in
            // buildCuboidArrays).
            addVert(a, n, 0.0, 1.0);
            addVert(b, n, 1.0, 1.0);
            addVert(c, n, 1.0, 0.0);
            addVert(d, n, 0.0, 0.0);
            indices.AddAll(DartList<long>.Of(new long[] { @base, @base + 3, @base + 1, @base + 3, @base + 2, @base + 1 }));
        }
        void addTri(Vector3 a, Vector3 b, Vector3 c, Vector3 n)
        {
            long @base = D.DivInt(positions.Length, 3);
            addVert(a, n, 0.0, 0.0);
            addVert(b, n, 1.0, 0.0);
            addVert(c, n, 0.0, 1.0);
            indices.AddAll(DartList<long>.Of(new long[] { @base, @base + 1, @base + 2 }));
        }
        addQuad(l0, l1, t1, t0, slopeN);
        // sloped top
        addQuad(l0, b0, b1, l1, Vector3.Create(0.0, -1.0, 0.0));
        // bottom
        addQuad(b0, t0, t1, b1, Vector3.Create(0.0, 0.0, 1.0));
        // vertical back
        addTri(l0, b0, t0, Vector3.Create(-1.0, 0.0, 0.0));
        // left side
        addTri(l1, t1, b1, Vector3.Create(1.0, 0.0, 0.0));
        // right side
        return (Colors: (float[])(null), Indices: indices, Normals: DartTyped.Float32ListFromList(normals), Positions: DartTyped.Float32ListFromList(positions), TexCoords: DartTyped.Float32ListFromList(texCoords));
    }

    public static (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords) BuildPlaneArrays(double width, double depth, long segmentsX, long segmentsZ)
    {
        if (segmentsX < 1 || segmentsZ < 1)
        {
            throw new DartArgumentError("A plane needs at least one segment on each axis");
        }
        long columns = segmentsX + 1;
        long rows = segmentsZ + 1;
        long vertexCount = columns * rows;
        float[] positions = new float[vertexCount * 3];
        float[] normals = new float[vertexCount * 3];
        float[] texCoords = new float[vertexCount * 2];
        for (long r = 0; r < rows; r++)
        {
            double z = ((-depth) / 2L) + ((depth * r) / segmentsZ);
            for (long c = 0; c < columns; c++)
            {
                double x = ((-width) / 2L) + ((width * c) / segmentsX);
                long v = r * columns + c;
                positions[v * 3] = (float)(x);
                positions[v * 3 + 1] = (float)(0.0);
                positions[v * 3 + 2] = (float)(z);
                normals[v * 3 + 1] = (float)(1.0);
                texCoords[v * 2] = (float)((double)c / segmentsX);
                texCoords[v * 2 + 1] = (float)((double)r / segmentsZ);
            }
        }
        DartList<long> indices = new DartList<long>();
        for (long r = 0; r < segmentsZ; r++)
        {
            for (long c = 0; c < segmentsX; c++)
            {
                long v00 = r * columns + c;
                long v10 = v00 + 1;
                long v01 = v00 + columns;
                long v11 = v01 + 1;
                // Wound Counter-Clockwise (CCW) so the lit surface faces +Y.
                indices.AddAll(DartList<long>.Of(new long[] { v00, v01, v10 }));
                indices.AddAll(DartList<long>.Of(new long[] { v10, v01, v11 }));
            }
        }
        return (Colors: (float[])(null), Indices: indices, Normals: normals, Positions: positions, TexCoords: texCoords);
    }

    /// <summary>Generates the vertex arrays for a [SphereGeometry].</summary>
    public static (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords) BuildSphereArrays(double radius, long segments, long rings)
    {
        if (segments < 3)
        {
            throw new DartArgumentError("A sphere needs at least three segments");
        }
        if (rings < 2)
        {
            throw new DartArgumentError("A sphere needs at least two rings");
        }
        long columns = segments + 1;
        long rowCount = rings + 1;
        long vertexCount = columns * rowCount;
        float[] positions = new float[vertexCount * 3];
        float[] normals = new float[vertexCount * 3];
        float[] texCoords = new float[vertexCount * 2];
        for (long r = 0; r < rowCount; r++)
        {
            double latitude = (System.Math.PI * r) / rings;
            double sinLat = System.Math.Sin(latitude);
            double cosLat = System.Math.Cos(latitude);
            for (long s = 0; s < columns; s++)
            {
                double longitude = (2L * System.Math.PI * s) / segments;
                double sinLon = System.Math.Sin(longitude);
                double cosLon = System.Math.Cos(longitude);
                double nx = sinLat * cosLon;
                double ny = cosLat;
                double nz = sinLat * sinLon;
                long v = r * columns + s;
                positions[v * 3] = (float)(radius * nx);
                positions[v * 3 + 1] = (float)(radius * ny);
                positions[v * 3 + 2] = (float)(radius * nz);
                normals[v * 3] = (float)(nx);
                normals[v * 3 + 1] = (float)(ny);
                normals[v * 3 + 2] = (float)(nz);
                texCoords[v * 2] = (float)((double)s / segments);
                texCoords[v * 2 + 1] = (float)((double)r / rings);
            }
        }
        DartList<long> indices = new DartList<long>();
        for (long r = 0; r < rings; r++)
        {
            for (long s = 0; s < segments; s++)
            {
                long a = r * columns + s;
                long b = a + 1;
                long c = a + columns;
                long d = c + 1;
                // Wound counter-clockwise as seen from outside the sphere.
                indices.AddAll(DartList<long>.Of(new long[] { a, b, c }));
                indices.AddAll(DartList<long>.Of(new long[] { b, d, c }));
            }
        }
        return (Colors: (float[])(null), Indices: indices, Normals: normals, Positions: positions, TexCoords: texCoords);
    }

    /// <summary>
    /// Generates the vertex arrays for a [CylinderGeometry].
    ///
    /// The side is a grid of `radialSegments + 1` columns by
    /// `heightSegments + 1` rows whose normals account for the slope when the
    /// radii differ (so a cone shades correctly). End caps are triangle fans
    /// about a center vertex, emitted only when requested and the matching
    /// radius is nonzero. Rows run from the top (`y = +height/2`) down, so the
    /// side winding matches [buildSphereArrays].
    /// </summary>
    public static (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords) BuildCylinderArrays(double bottomRadius, double topRadius, double height, long radialSegments, long heightSegments, bool bottomCap, bool topCap)
    {
        if (radialSegments < 3)
        {
            throw new DartArgumentError("A cylinder needs at least three radial segments");
        }
        if (heightSegments < 1)
        {
            throw new DartArgumentError("A cylinder needs at least one height segment");
        }
        if (bottomRadius < 0L || topRadius < 0L)
        {
            throw new DartArgumentError("Cylinder radii cannot be negative");
        }
        if ((bottomRadius == 0) && (topRadius == 0))
        {
            throw new DartArgumentError("A cylinder needs a nonzero radius on at least one end");
        }
        DartList<double> positions = new DartList<double>();
        DartList<double> normals = new DartList<double>();
        DartList<double> texCoords = new DartList<double>();
        DartList<long> indices = new DartList<long>();
        void addVert(Vector3 p, Vector3 n, double u, double v)
        {
            positions.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z }));
            normals.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z }));
            texCoords.AddAll(DartList<double>.Of(new double[] { u, v }));
        }
        // Side surface. The outward normal tilts by the wall slope: in the
        // (radial, y) plane the wall runs from (bottomRadius, -h/2) to
        // (topRadius, +h/2), so its outward normal is (height, bottomRadius -
        // topRadius) before normalizing.
        double slopeY = bottomRadius - topRadius;
        long columns = radialSegments + 1;
        for (long r = 0; r <= heightSegments; r++)
        {
            double t = (double)r / heightSegments;
            // 0 at the top row, 1 at the bottom
            double y = (height / 2L) - height * t;
            double radius = topRadius + (bottomRadius - topRadius) * t;
            for (long s = 0; s <= radialSegments; s++)
            {
                double theta = (2L * System.Math.PI * s) / radialSegments;
                double cos = System.Math.Cos(theta);
                double sin = System.Math.Sin(theta);
                var normal = Vector3.Create(height * cos, slopeY, height * sin).Normalized();
                addVert(Vector3.Create(radius * cos, y, radius * sin), normal, (double)s / radialSegments, t);
            }
        }
        for (long r = 0; r < heightSegments; r++)
        {
            // A zero-radius end collapses its whole row to a point, so the band
            // next to it is a triangle fan, not quads: the triangle that would use
            // two coincident apex vertices is degenerate and is skipped.
            bool topApex = (r == 0) && (topRadius == 0);
            bool bottomApex = ((r + 1) == heightSegments) && (bottomRadius == 0);
            for (long s = 0; s < radialSegments; s++)
            {
                long a = r * columns + s;
                long b = a + 1;
                long c = a + columns;
                long d = c + 1;
                if (!topApex)
                {
                    indices.AddAll(DartList<long>.Of(new long[] { a, b, c }));
                }
                if (!bottomApex)
                {
                    indices.AddAll(DartList<long>.Of(new long[] { b, d, c }));
                }
            }
        }
        // End cap as a triangle fan. [flip] selects the winding so the cap's
        // front face points away along the cap's outward normal (0, ny, 0).
        void addCap(double y, double radius, double ny, bool flip)
        {
            if (radius <= 0L)
            {
                return;
            }
            long center = D.DivInt(positions.Length, 3);
            addVert(Vector3.Create(0.0, y, 0.0), Vector3.Create(0.0, ny, 0.0), 0.5, 0.5);
            long rimBase = D.DivInt(positions.Length, 3);
            for (long s = 0; s <= radialSegments; s++)
            {
                double theta = (2L * System.Math.PI * s) / radialSegments;
                double cos = System.Math.Cos(theta);
                double sin = System.Math.Sin(theta);
                addVert(Vector3.Create(radius * cos, y, radius * sin), Vector3.Create(0.0, ny, 0.0), 0.5 + 0.5 * cos, 0.5 + 0.5 * sin);
            }
            for (long s = 0; s < radialSegments; s++)
            {
                long r0 = rimBase + s;
                long r1 = rimBase + s + 1;
                indices.AddAll(flip ? DartList<long>.Of(new long[] { center, r0, r1 }) : DartList<long>.Of(new long[] { center, r1, r0 }));
            }
        }
        if (bottomCap)
        {
            addCap((-height) / 2L, bottomRadius, -1.0, flip: true);
        }
        if (topCap)
        {
            addCap(height / 2L, topRadius, 1.0, flip: false);
        }
        return (Colors: (float[])(null), Indices: indices, Normals: DartTyped.Float32ListFromList(normals), Positions: DartTyped.Float32ListFromList(positions), TexCoords: DartTyped.Float32ListFromList(texCoords));
    }

    /// <summary>
    /// Generates the vertex arrays for a [CapsuleGeometry].
    ///
    /// Built as latitude rings from the top pole down to the bottom pole: the
    /// two hemispheres share their equator rings with the cylindrical
    /// mid-section, whose seam carries horizontal normals. Rows run top to
    /// bottom so the winding matches [buildSphereArrays].
    /// </summary>
    public static (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords) BuildCapsuleArrays(double radius, double height, long radialSegments, long capRings)
    {
        if (radialSegments < 3)
        {
            throw new DartArgumentError("A capsule needs at least three radial segments");
        }
        if (capRings < 1)
        {
            throw new DartArgumentError("A capsule needs at least one cap ring");
        }
        if (radius <= 0L)
        {
            throw new DartArgumentError("A capsule needs a positive radius");
        }
        double halfH = height / 2L;
        DartList<(double NormR, double NormY, double PosR, double PosY)> rings = new DartList<(double NormR, double NormY, double PosR, double PosY)>();
        // Top hemisphere: phi 0 (pole) to pi/2 (equator at y = +height/2).
        for (long r = 0; r <= capRings; r++)
        {
            double phi = (System.Math.PI / 2L) * ((double)r / capRings);
            rings.Add((NormR: System.Math.Sin(phi), NormY: System.Math.Cos(phi), PosR: radius * System.Math.Sin(phi), PosY: halfH + radius * System.Math.Cos(phi)));
        }
        // Bottom hemisphere: phi pi/2 (equator at y = -height/2) to pi (pole).
        for (long r = 0; r <= capRings; r++)
        {
            double phi = (System.Math.PI / 2L) + (System.Math.PI / 2L) * ((double)r / capRings);
            rings.Add((NormR: System.Math.Sin(phi), NormY: System.Math.Cos(phi), PosR: radius * System.Math.Sin(phi), PosY: (-halfH) + radius * System.Math.Cos(phi)));
        }
        long columns = radialSegments + 1;
        long rowCount = rings.Length;
        DartList<double> positions = new DartList<double>();
        DartList<double> normals = new DartList<double>();
        DartList<double> texCoords = new DartList<double>();
        for (long r = 0; r < rowCount; r++)
        {
            (double NormR, double NormY, double PosR, double PosY) ring = rings[r];
            for (long s = 0; s <= radialSegments; s++)
            {
                double theta = (2L * System.Math.PI * s) / radialSegments;
                double cos = System.Math.Cos(theta);
                double sin = System.Math.Sin(theta);
                positions.AddAll(DartList<double>.Of(new double[] { ring.PosR * cos, ring.PosY, ring.PosR * sin }));
                normals.AddAll(DartList<double>.Of(new double[] { ring.NormR * cos, ring.NormY, ring.NormR * sin }));
                texCoords.AddAll(DartList<double>.Of(new double[] { (double)s / radialSegments, (double)r / (rowCount - 1) }));
            }
        }
        DartList<long> indices = new DartList<long>();
        for (long r = 0; r < rowCount - 1; r++)
        {
            for (long s = 0; s < radialSegments; s++)
            {
                long a = r * columns + s;
                long b = a + 1;
                long c = a + columns;
                long d = c + 1;
                indices.AddAll(DartList<long>.Of(new long[] { a, b, c }));
                indices.AddAll(DartList<long>.Of(new long[] { b, d, c }));
            }
        }
        return (Colors: (float[])(null), Indices: indices, Normals: DartTyped.Float32ListFromList(normals), Positions: DartTyped.Float32ListFromList(positions), TexCoords: DartTyped.Float32ListFromList(texCoords));
    }

    /// <summary>
    /// Generates the vertex arrays for a [TorusGeometry] lying in the XZ
    /// plane.
    /// </summary>
    public static (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords) BuildTorusArrays(double radius, double tubeRadius, long radialSegments, long tubularSegments)
    {
        if (radialSegments < 3)
        {
            throw new DartArgumentError("A torus needs at least three radial segments");
        }
        if (tubularSegments < 3)
        {
            throw new DartArgumentError("A torus needs at least three tubular segments");
        }
        if (radius <= 0L || tubeRadius <= 0L)
        {
            throw new DartArgumentError("A torus needs positive radii");
        }
        long columns = tubularSegments + 1;
        DartList<double> positions = new DartList<double>();
        DartList<double> normals = new DartList<double>();
        DartList<double> texCoords = new DartList<double>();
        for (long i = 0; i <= radialSegments; i++)
        {
            double u = (2L * System.Math.PI * i) / radialSegments;
            double cosU = System.Math.Cos(u);
            double sinU = System.Math.Sin(u);
            for (long j = 0; j <= tubularSegments; j++)
            {
                double v = (2L * System.Math.PI * j) / tubularSegments;
                double cosV = System.Math.Cos(v);
                double sinV = System.Math.Sin(v);
                double ringRadius = radius + tubeRadius * cosV;
                positions.AddAll(DartList<double>.Of(new double[] { ringRadius * cosU, tubeRadius * sinV, ringRadius * sinU }));
                normals.AddAll(DartList<double>.Of(new double[] { cosV * cosU, sinV, cosV * sinU }));
                texCoords.AddAll(DartList<double>.Of(new double[] { (double)j / tubularSegments, (double)i / radialSegments }));
            }
        }
        DartList<long> indices = new DartList<long>();
        for (long i = 0; i < radialSegments; i++)
        {
            for (long j = 0; j < tubularSegments; j++)
            {
                long a = i * columns + j;
                long b = a + 1;
                long c = a + columns;
                long d = c + 1;
                indices.AddAll(DartList<long>.Of(new long[] { a, b, c }));
                indices.AddAll(DartList<long>.Of(new long[] { b, d, c }));
            }
        }
        return (Colors: (float[])(null), Indices: indices, Normals: DartTyped.Float32ListFromList(normals), Positions: DartTyped.Float32ListFromList(positions), TexCoords: DartTyped.Float32ListFromList(texCoords));
    }

    /// <summary>
    /// Generates the vertex arrays for a [DiscGeometry], a filled disc in the
    /// XZ plane facing +Y.
    /// </summary>
    public static (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords) BuildDiscArrays(double radius, long segments)
    {
        if (segments < 3)
        {
            throw new DartArgumentError("A disc needs at least three segments");
        }
        if (radius <= 0L)
        {
            throw new DartArgumentError("A disc needs a positive radius");
        }
        var positions = DartList<double>.Of(new double[] { 0.0, 0.0, 0.0 });
        var normals = DartList<double>.Of(new double[] { 0.0, 1.0, 0.0 });
        var texCoords = DartList<double>.Of(new double[] { 0.5, 0.5 });
        for (long s = 0; s <= segments; s++)
        {
            double theta = (2L * System.Math.PI * s) / segments;
            double cos = System.Math.Cos(theta);
            double sin = System.Math.Sin(theta);
            positions.AddAll(DartList<double>.Of(new double[] { radius * cos, 0.0, radius * sin }));
            normals.AddAll(DartList<double>.Of(new double[] { 0.0, 1.0, 0.0 }));
            texCoords.AddAll(DartList<double>.Of(new double[] { 0.5 + 0.5 * cos, 0.5 + 0.5 * sin }));
        }
        DartList<long> indices = new DartList<long>();
        for (long s = 0; s < segments; s++)
        {
            // Wound so the lit surface faces +Y.
            indices.AddAll(DartList<long>.Of(new long[] { 0L, 1 + s + 1, 1 + s }));
        }
        return (Colors: (float[])(null), Indices: indices, Normals: DartTyped.Float32ListFromList(normals), Positions: DartTyped.Float32ListFromList(positions), TexCoords: DartTyped.Float32ListFromList(texCoords));
    }

    /// <summary>
    /// Generates the vertex arrays for a [RingGeometry], a flat annulus in the
    /// XZ plane facing +Y.
    /// </summary>
    public static (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords) BuildRingArrays(double innerRadius, double outerRadius, long segments)
    {
        if (segments < 3)
        {
            throw new DartArgumentError("A ring needs at least three segments");
        }
        if (innerRadius < 0L || outerRadius <= 0L)
        {
            throw new DartArgumentError("A ring needs a positive outer radius");
        }
        if (innerRadius >= outerRadius)
        {
            throw new DartArgumentError("A ring needs innerRadius < outerRadius");
        }
        DartList<double> positions = new DartList<double>();
        DartList<double> normals = new DartList<double>();
        DartList<double> texCoords = new DartList<double>();
        // Outer rim first (indices 0..segments), then inner rim.
        for (long s = 0; s <= segments; s++)
        {
            double theta = (2L * System.Math.PI * s) / segments;
            positions.AddAll(DartList<double>.Of(new double[]
            {
                outerRadius * System.Math.Cos(theta),
                0.0,
                outerRadius * System.Math.Sin(theta),
            }));
            normals.AddAll(DartList<double>.Of(new double[] { 0.0, 1.0, 0.0 }));
            texCoords.AddAll(DartList<double>.Of(new double[] { (double)s / segments, 1.0 }));
        }
        long innerBase = segments + 1;
        for (long s = 0; s <= segments; s++)
        {
            double theta = (2L * System.Math.PI * s) / segments;
            positions.AddAll(DartList<double>.Of(new double[]
            {
                innerRadius * System.Math.Cos(theta),
                0.0,
                innerRadius * System.Math.Sin(theta),
            }));
            normals.AddAll(DartList<double>.Of(new double[] { 0.0, 1.0, 0.0 }));
            texCoords.AddAll(DartList<double>.Of(new double[] { (double)s / segments, 0.0 }));
        }
        DartList<long> indices = new DartList<long>();
        for (long s = 0; s < segments; s++)
        {
            long o0 = s;
            long o1 = s + 1;
            long i0 = innerBase + s;
            long i1 = innerBase + s + 1;
            // Wound so the lit surface faces +Y.
            indices.AddAll(DartList<long>.Of(new long[] { o0, i1, o1 }));
            indices.AddAll(DartList<long>.Of(new long[] { o0, i0, i1 }));
        }
        return (Colors: (float[])(null), Indices: indices, Normals: DartTyped.Float32ListFromList(normals), Positions: DartTyped.Float32ListFromList(positions), TexCoords: DartTyped.Float32ListFromList(texCoords));
    }

    /// <summary>
    /// Generates the vertex arrays for an [IcosphereGeometry] by subdividing
    /// an icosahedron [subdivisions] times and projecting onto the sphere.
    /// </summary>
    public static (float[] Colors, DartList<long> Indices, float[] Normals, float[] Positions, float[] TexCoords) BuildIcosphereArrays(double radius, long subdivisions)
    {
        if (subdivisions < 0)
        {
            throw new DartArgumentError("Icosphere subdivisions cannot be negative");
        }
        if (radius <= 0L)
        {
            throw new DartArgumentError("An icosphere needs a positive radius");
        }
        double t = (1L + System.Math.Sqrt(5L)) / 2L;
        var verts = DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(-1.0, t, 0.0),
            Vector3.Create(1.0, t, 0.0),
            Vector3.Create(-1.0, -t, 0.0),
            Vector3.Create(1.0, -t, 0.0),
            Vector3.Create(0.0, -1.0, t),
            Vector3.Create(0.0, 1.0, t),
            Vector3.Create(0.0, -1.0, -t),
            Vector3.Create(0.0, 1.0, -t),
            Vector3.Create(t, 0.0, -1.0),
            Vector3.Create(t, 0.0, 1.0),
            Vector3.Create(-t, 0.0, -1.0),
            Vector3.Create(-t, 0.0, 1.0),
        });
        // Faces wound Counter-Clockwise (CCW) so the outward normal points radially
        // outward from the sphere center.
        var faces = DartList<DartList<long>>.Of(new DartList<long>[]
        {
            DartList<long>.Of(new long[] { 0L, 11L, 5L }),
            DartList<long>.Of(new long[] { 0L, 5L, 1L }),
            DartList<long>.Of(new long[] { 0L, 1L, 7L }),
            DartList<long>.Of(new long[] { 0L, 7L, 10L }),
            DartList<long>.Of(new long[] { 0L, 10L, 11L }),
            DartList<long>.Of(new long[] { 1L, 5L, 9L }),
            DartList<long>.Of(new long[] { 5L, 11L, 4L }),
            DartList<long>.Of(new long[] { 11L, 10L, 2L }),
            DartList<long>.Of(new long[] { 10L, 7L, 6L }),
            DartList<long>.Of(new long[] { 7L, 1L, 8L }),
            DartList<long>.Of(new long[] { 3L, 9L, 4L }),
            DartList<long>.Of(new long[] { 3L, 4L, 2L }),
            DartList<long>.Of(new long[] { 3L, 2L, 6L }),
            DartList<long>.Of(new long[] { 3L, 6L, 8L }),
            DartList<long>.Of(new long[] { 3L, 8L, 9L }),
            DartList<long>.Of(new long[] { 4L, 9L, 5L }),
            DartList<long>.Of(new long[] { 2L, 4L, 11L }),
            DartList<long>.Of(new long[] { 6L, 2L, 10L }),
            DartList<long>.Of(new long[] { 8L, 6L, 7L }),
            DartList<long>.Of(new long[] { 9L, 8L, 1L }),
        });
        // Midpoint cache: each subdivided edge contributes one shared vertex.
        // The key is the edge's endpoint pair (low, high) so an edge shared by
        // two faces yields a single welded midpoint.
        var midpointCache = new DartMap<(long High, long Low), long>();
        long midpoint(long a, long b)
        {
            (long High, long Low) key = (High: System.Math.Max(a, b), Low: System.Math.Min(a, b));
            long? cached = midpointCache.Get(key);
            if (cached is not null)
            {
                return cached.Value;
            }
            long index = verts.Length;
            verts.Add((verts[a] + verts[b]) * 0.5);
            midpointCache[key] = index;
            return index;
        }
        for (long i = 0; i < subdivisions; i++)
        {
            DartList<DartList<long>> next = new DartList<DartList<long>>();
            foreach (var f in faces)
            {
                long a = f[0];
                long b = f[1];
                long c = f[2];
                long ab = midpoint(a, b);
                long bc = midpoint(b, c);
                long ca = midpoint(c, a);
                next.Add(DartList<long>.Of(new long[] { a, ab, ca }));
                next.Add(DartList<long>.Of(new long[] { b, bc, ab }));
                next.Add(DartList<long>.Of(new long[] { c, ca, bc }));
                next.Add(DartList<long>.Of(new long[] { ab, bc, ca }));
            }
            faces = next;
        }
        float[] positions = new float[verts.Length * 3];
        float[] normals = new float[verts.Length * 3];
        float[] texCoords = new float[verts.Length * 2];
        for (long i = 0; i < verts.Length; i++)
        {
            var n = verts[i].Normalized();
            positions[i * 3] = (float)(radius * n.X);
            positions[i * 3 + 1] = (float)(radius * n.Y);
            positions[i * 3 + 2] = (float)(radius * n.Z);
            normals[i * 3] = (float)(n.X);
            normals[i * 3 + 1] = (float)(n.Y);
            normals[i * 3 + 2] = (float)(n.Z);
            // TODO(icosphere-uv): spherical mapping leaves a seam where longitude
            // wraps and distorts near the poles; emit per-face UVs to remove it.
            texCoords[i * 2] = (float)(0.5 + (System.Math.Atan2(n.Z, n.X) / (2L * System.Math.PI)));
            texCoords[i * 2 + 1] = (float)(0.5 - (System.Math.Asin(n.Y) / System.Math.PI));
        }
        DartList<long> indices = new DartList<long>();
        foreach (var f in faces)
        {
            indices.AddAll(f);
        }
        return (Colors: (float[])(null), Indices: indices, Normals: normals, Positions: positions, TexCoords: texCoords);
    }
}
