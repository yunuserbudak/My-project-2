using System.Collections.Generic;
using UnityEngine;

namespace EkibenStation
{
    public static class EkibenMeshGenerator
    {
        // Chamfered/rounded box with analytic smooth normals and clean per-face UVs
        public static Mesh CreateRoundedBoxMesh(Vector3 size, float radius, int bevelSegs = 2)
        {
            Mesh mesh = new Mesh();
            mesh.name = "RoundedBox";

            Vector3 half = size * 0.5f;
            float r = Mathf.Clamp(radius, 0.0005f, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.92f);
            Vector3 inner = new Vector3(
                Mathf.Max(0f, half.x - r),
                Mathf.Max(0f, half.y - r),
                Mathf.Max(0f, half.z - r)
            );

            List<Vector3> verts = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            float[] BuildAxisSamples(float h, float ix)
            {
                int count = (bevelSegs + 1) * 2;
                float[] s = new float[count];
                for (int i = 0; i <= bevelSegs; i++)
                {
                    float t = (float)i / bevelSegs;
                    s[i] = Mathf.Lerp(-h, -ix, t);
                    s[bevelSegs + 1 + i] = Mathf.Lerp(ix, h, t);
                }
                return s;
            }

            float[] sx = BuildAxisSamples(half.x, inner.x);
            float[] sy = BuildAxisSamples(half.y, inner.y);
            float[] sz = BuildAxisSamples(half.z, inner.z);
            int n = (bevelSegs + 1) * 2;

            void AddFace(Vector3 faceNormal, Vector3 rightAxis, Vector3 upAxis, float[] uSamples, float[] vSamples, float wHalf, float uScale, float vScale)
            {
                int baseVert = verts.Count;
                for (int j = 0; j < n; j++)
                {
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 p = rightAxis * uSamples[i] + upAxis * vSamples[j] + faceNormal * wHalf;
                        Vector3 clamped = new Vector3(
                            Mathf.Clamp(p.x, -inner.x, inner.x),
                            Mathf.Clamp(p.y, -inner.y, inner.y),
                            Mathf.Clamp(p.z, -inner.z, inner.z)
                        );
                        Vector3 delta = p - clamped;
                        Vector3 norm = delta.sqrMagnitude > 1e-8f ? delta.normalized : faceNormal;
                        Vector3 pos = clamped + norm * r;

                        verts.Add(pos);
                        normals.Add(norm);
                        uvs.Add(new Vector2((uSamples[i] / (uScale * 2f) + 0.5f), (vSamples[j] / (vScale * 2f) + 0.5f)));
                    }
                }

                for (int j = 0; j < n - 1; j++)
                {
                    for (int i = 0; i < n - 1; i++)
                    {
                        int v0 = baseVert + j * n + i;
                        int v1 = v0 + 1;
                        int v2 = v0 + n;
                        int v3 = v2 + 1;

                        tris.Add(v0); tris.Add(v2); tris.Add(v1);
                        tris.Add(v1); tris.Add(v2); tris.Add(v3);
                    }
                }
            }

            // 6 faces with Cross(up, right) == faceNormal
            AddFace(Vector3.up, Vector3.right, Vector3.forward, sx, sz, half.y, half.x, half.z);
            AddFace(Vector3.down, Vector3.right, Vector3.back, sx, sz, half.y, half.x, half.z);
            AddFace(Vector3.back, Vector3.right, Vector3.up, sx, sy, half.z, half.x, half.y);
            AddFace(Vector3.forward, Vector3.left, Vector3.up, sx, sy, half.z, half.x, half.y);
            AddFace(Vector3.right, Vector3.forward, Vector3.up, sz, sy, half.x, half.z, half.y);
            AddFace(Vector3.left, Vector3.back, Vector3.up, sz, sy, half.x, half.z, half.y);

            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Surface of revolution (lathe) around Y axis from bottom (profile[0]) to top (profile[last])
        public static Mesh CreateLatheMesh(Vector2[] profile, int radialSegments = 20, bool closeCaps = true)
        {
            Mesh mesh = new Mesh();
            mesh.name = "LatheMesh";

            int rows = profile.Length;
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            float minY = profile[0].y;
            float maxY = profile[rows - 1].y;
            float spanY = Mathf.Max(0.001f, maxY - minY);

            for (int r = 0; r < rows; r++)
            {
                float rad = Mathf.Max(0f, profile[r].x);
                float py = profile[r].y;
                float tv = (py - minY) / spanY;

                for (int s = 0; s <= radialSegments; s++)
                {
                    float tu = (float)s / radialSegments;
                    float ang = tu * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * rad, py, Mathf.Sin(ang) * rad));
                    uvs.Add(new Vector2(tu, tv));
                }
            }

            int stride = radialSegments + 1;
            for (int r = 0; r < rows - 1; r++)
            {
                for (int s = 0; s < radialSegments; s++)
                {
                    int v0 = r * stride + s;
                    int v1 = v0 + 1;
                    int v2 = v0 + stride;
                    int v3 = v2 + 1;

                    tris.Add(v0); tris.Add(v2); tris.Add(v1);
                    tris.Add(v1); tris.Add(v2); tris.Add(v3);
                }
            }

            if (closeCaps)
            {
                if (profile[0].x > 0.0005f)
                {
                    int cBot = verts.Count;
                    verts.Add(new Vector3(0f, profile[0].y, 0f));
                    uvs.Add(new Vector2(0.5f, 0f));
                    int ringStart = verts.Count;
                    for (int s = 0; s <= radialSegments; s++)
                    {
                        float ang = (float)s / radialSegments * Mathf.PI * 2f;
                        verts.Add(new Vector3(Mathf.Cos(ang) * profile[0].x, profile[0].y, Mathf.Sin(ang) * profile[0].x));
                        uvs.Add(new Vector2(0.5f, 0f));
                    }
                    for (int s = 0; s < radialSegments; s++)
                    {
                        tris.Add(cBot); tris.Add(ringStart + s); tris.Add(ringStart + s + 1);
                    }
                }

                if (profile[rows - 1].x > 0.0005f)
                {
                    int cTop = verts.Count;
                    verts.Add(new Vector3(0f, profile[rows - 1].y, 0f));
                    uvs.Add(new Vector2(0.5f, 1f));
                    int ringStart = verts.Count;
                    for (int s = 0; s <= radialSegments; s++)
                    {
                        float ang = (float)s / radialSegments * Mathf.PI * 2f;
                        verts.Add(new Vector3(Mathf.Cos(ang) * profile[rows - 1].x, profile[rows - 1].y, Mathf.Sin(ang) * profile[rows - 1].x));
                        uvs.Add(new Vector2(0.5f, 1f));
                    }
                    for (int s = 0; s < radialSegments; s++)
                    {
                        tris.Add(cTop); tris.Add(ringStart + s + 1); tris.Add(ringStart + s);
                    }
                }
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Torus mesh in XZ plane
        public static Mesh CreateTorusMesh(float majorR, float minorR, int majorSegs = 18, int minorSegs = 10)
        {
            Mesh mesh = new Mesh();
            mesh.name = "TorusMesh";

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            for (int v = 0; v <= minorSegs; v++)
            {
                float tv = (float)v / minorSegs;
                float phi = tv * Mathf.PI * 2f;
                float cosPhi = Mathf.Cos(phi);
                float sinPhi = Mathf.Sin(phi);

                for (int u = 0; u <= majorSegs; u++)
                {
                    float tu = (float)u / majorSegs;
                    float theta = tu * Mathf.PI * 2f;
                    float cosT = Mathf.Cos(theta);
                    float sinT = Mathf.Sin(theta);

                    float r = majorR + minorR * cosPhi;
                    verts.Add(new Vector3(r * cosT, minorR * sinPhi, r * sinT));
                    uvs.Add(new Vector2(tu, tv));
                }
            }

            int stride = majorSegs + 1;
            for (int v = 0; v < minorSegs; v++)
            {
                for (int u = 0; u < majorSegs; u++)
                {
                    int v0 = v * stride + u;
                    int v1 = v0 + 1;
                    int v2 = v0 + stride;
                    int v3 = v2 + 1;

                    tris.Add(v0); tris.Add(v2); tris.Add(v1);
                    tris.Add(v1); tris.Add(v2); tris.Add(v3);
                }
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Mounded organic rice pillow with closed vertical side skirts down to y = 0
        public static Mesh CreateMoundedRiceMesh(float width, float height, float depth, int subdivX = 14, int subdivZ = 18)
        {
            Mesh mesh = new Mesh();
            mesh.name = "MoundedRice";

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            for (int z = 0; z <= subdivZ; z++)
            {
                float tz = (float)z / subdivZ;
                float pz = Mathf.Lerp(-depth * 0.5f, depth * 0.5f, tz);

                for (int x = 0; x <= subdivX; x++)
                {
                    float tx = (float)x / subdivX;
                    float px = Mathf.Lerp(-width * 0.5f, width * 0.5f, tx);

                    float edgeBlend = Mathf.Max(0f, Mathf.Sin(tx * Mathf.PI) * Mathf.Sin(tz * Mathf.PI));
                    float mound = Mathf.Pow(edgeBlend, 0.55f) * height * 0.65f + height * 0.25f;
                    float noise = Mathf.PerlinNoise(tx * 9f, tz * 11f) * height * 0.22f * edgeBlend;
                    float py = mound + noise;

                    verts.Add(new Vector3(px, py, pz));
                    uvs.Add(new Vector2(tx * 2.5f, tz * 3.5f));
                }
            }

            int stride = subdivX + 1;
            for (int z = 0; z < subdivZ; z++)
            {
                for (int x = 0; x < subdivX; x++)
                {
                    int v0 = z * stride + x;
                    int v1 = v0 + 1;
                    int v2 = v0 + stride;
                    int v3 = v2 + 1;

                    tris.Add(v0); tris.Add(v2); tris.Add(v1);
                    tris.Add(v1); tris.Add(v2); tris.Add(v3);
                }
            }

            // Build 4 vertical side skirts with clean orthogonal (sU, sV) UVs so tangents are never collinear
            void AddSkirt(List<int> topEdgeIndices)
            {
                int baseStart = verts.Count;
                float denom = Mathf.Max(1, topEdgeIndices.Count - 1);
                for (int i = 0; i < topEdgeIndices.Count; i++)
                {
                    Vector3 top = verts[topEdgeIndices[i]];
                    float sU = (i / denom) * 2.5f;
                    verts.Add(top);
                    uvs.Add(new Vector2(sU, 0.25f));
                    verts.Add(new Vector3(top.x, 0f, top.z));
                    uvs.Add(new Vector2(sU, 0f));
                }
                for (int i = 0; i < topEdgeIndices.Count - 1; i++)
                {
                    int t0 = baseStart + i * 2;
                    int b0 = t0 + 1;
                    int t1 = t0 + 2;
                    int b1 = t0 + 3;
                    tris.Add(b0); tris.Add(t0); tris.Add(b1);
                    tris.Add(b1); tris.Add(t0); tris.Add(t1);
                }
            }

            // Front (-Z): x from 0..subdivX at z=0
            var front = new List<int>();
            for (int x = 0; x <= subdivX; x++) front.Add(x);
            AddSkirt(front);

            // Right (+X): z from 0..subdivZ at x=subdivX
            var right = new List<int>();
            for (int z = 0; z <= subdivZ; z++) right.Add(z * stride + subdivX);
            AddSkirt(right);

            // Back (+Z): x from subdivX..0 at z=subdivZ
            var back = new List<int>();
            for (int x = subdivX; x >= 0; x--) back.Add(subdivZ * stride + x);
            AddSkirt(back);

            // Left (-X): z from subdivZ..0 at x=0
            var left = new List<int>();
            for (int z = subdivZ; z >= 0; z--) left.Add(z * stride);
            AddSkirt(left);

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Tapered wedge salmon cutlet with curved dorsal ridge
        public static Mesh CreateSalmonFilletMesh(float length = 0.24f, float width = 0.10f, float height = 0.045f)
        {
            Mesh mesh = new Mesh();
            mesh.name = "SalmonFillet";

            Vector3[] verts = new Vector3[]
            {
                new Vector3(-length * 0.5f, 0f, -width * 0.48f), // 0: front-left
                new Vector3(length * 0.5f, 0f, -width * 0.44f),  // 1: front-right
                new Vector3(length * 0.45f, 0f, width * 0.42f),  // 2: back-right
                new Vector3(-length * 0.45f, 0f, width * 0.45f), // 3: back-left

                new Vector3(-length * 0.47f, height * 0.42f, -width * 0.44f), // 4: top-front-left
                new Vector3(length * 0.47f, height * 0.38f, -width * 0.40f),  // 5: top-front-right
                new Vector3(length * 0.42f, height, width * 0.35f),           // 6: top-back-right
                new Vector3(-length * 0.42f, height, width * 0.38f),          // 7: top-back-left

                new Vector3(0f, height * 0.92f, -width * 0.08f) // 8: center ridge
            };

            int[] tris = new int[]
            {
                // Top flesh
                4, 7, 8,   7, 6, 8,   6, 5, 8,   5, 4, 8,
                // Front belly
                0, 4, 1,   1, 4, 5,
                // Back dorsal skin
                2, 6, 3,   3, 6, 7,
                // Left side
                3, 7, 0,   0, 7, 4,
                // Right side
                1, 5, 2,   2, 5, 6,
                // Bottom
                0, 1, 2,   0, 2, 3
            };

            Vector2[] uvs = new Vector2[verts.Length];
            for (int i = 0; i < verts.Length; i++)
                uvs[i] = new Vector2(verts[i].x / length + 0.5f, verts[i].z / width + 0.5f);

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Dome shiitake mushroom cap
        public static Mesh CreateShiitakeCapMesh(float radius = 0.055f, float height = 0.036f, int segments = 16)
        {
            Mesh mesh = new Mesh();
            mesh.name = "ShiitakeCap";

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            verts.Add(new Vector3(0f, height, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));

            int rings = 5;
            for (int r = 1; r <= rings; r++)
            {
                float tr = (float)r / rings;
                float phi = tr * Mathf.PI * 0.5f;
                float y = Mathf.Cos(phi) * height;
                float rad = Mathf.Sin(phi) * radius;

                for (int s = 0; s < segments; s++)
                {
                    float theta = (float)s / segments * Mathf.PI * 2f;
                    float x = Mathf.Cos(theta) * rad;
                    float z = Mathf.Sin(theta) * rad;
                    if (r == rings) y += Mathf.Sin(theta * 6f) * 0.0025f;

                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(Mathf.Cos(theta) * 0.5f * tr + 0.5f, Mathf.Sin(theta) * 0.5f * tr + 0.5f));
                }
            }

            // Outward CW winding: theta increases +X->+Z, r increases apex->rim
            for (int s = 0; s < segments; s++)
            {
                int next = (s + 1) % segments;
                tris.Add(0); tris.Add(1 + next); tris.Add(1 + s);
            }

            for (int r = 0; r < rings - 1; r++)
            {
                int rStart = 1 + r * segments;
                int nextRStart = 1 + (r + 1) * segments;
                for (int s = 0; s < segments; s++)
                {
                    int next = (s + 1) % segments;
                    int v0 = rStart + s;
                    int v1 = rStart + next;
                    int v2 = nextRStart + s;
                    int v3 = nextRStart + next;

                    tris.Add(v0); tris.Add(v1); tris.Add(v2);
                    tris.Add(v1); tris.Add(v3); tris.Add(v2);
                }
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Scalloped Lotus Root (Renkon) disk with verified upward normals & clean UV projection
        public static Mesh CreateLotusRootMesh(float radius = 0.046f, float thickness = 0.015f, int segments = 24)
        {
            Mesh mesh = new Mesh();
            mesh.name = "LotusRoot";

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            int centerTop = 0;
            verts.Add(new Vector3(0f, thickness * 0.5f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));

            int centerBot = 1;
            verts.Add(new Vector3(0f, -thickness * 0.5f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));

            for (int i = 0; i < segments; i++)
            {
                float angle = (float)i / segments * Mathf.PI * 2f;
                float r = radius * (1f + 0.08f * Mathf.Cos(angle * 7f));
                float x = Mathf.Cos(angle) * r;
                float z = Mathf.Sin(angle) * r;
                Vector2 uv = new Vector2(Mathf.Cos(angle) * 0.48f + 0.5f, Mathf.Sin(angle) * 0.48f + 0.5f);

                verts.Add(new Vector3(x, thickness * 0.5f, z));
                uvs.Add(uv);

                verts.Add(new Vector3(x, -thickness * 0.5f, z));
                uvs.Add(uv);
            }

            int topStart = 2;
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int vt0 = topStart + i * 2;
                int vt1 = topStart + next * 2;
                int vb0 = vt0 + 1;
                int vb1 = vt1 + 1;

                // Top (+Y): CW from above -> centerTop, vt1, vt0
                tris.Add(centerTop); tris.Add(vt1); tris.Add(vt0);

                // Bottom (-Y): CW from below -> centerBot, vb0, vb1
                tris.Add(centerBot); tris.Add(vb0); tris.Add(vb1);

                // Side rim: outward normal
                tris.Add(vb0); tris.Add(vt0); tris.Add(vb1);
                tris.Add(vb1); tris.Add(vt0); tris.Add(vt1);
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Half-moon slice mesh for Takuan pickled daikon
        public static Mesh CreateHalfMoonSliceMesh(float radius = 0.036f, float thickness = 0.011f, int segments = 12)
        {
            Mesh mesh = new Mesh();
            mesh.name = "HalfMoonSlice";

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            int centerTop = 0;
            verts.Add(new Vector3(0f, thickness * 0.5f, 0f));
            uvs.Add(new Vector2(0.5f, 0.1f));

            int centerBot = 1;
            verts.Add(new Vector3(0f, -thickness * 0.5f, 0f));
            uvs.Add(new Vector2(0.5f, 0.1f));

            for (int i = 0; i <= segments; i++)
            {
                float angle = (float)i / segments * Mathf.PI;
                float x = Mathf.Cos(angle) * radius;
                float z = Mathf.Sin(angle) * radius;
                Vector2 uv = new Vector2(x / (radius * 2f) + 0.5f, z / radius);

                verts.Add(new Vector3(x, thickness * 0.5f, z));
                uvs.Add(uv);

                verts.Add(new Vector3(x, -thickness * 0.5f, z));
                uvs.Add(uv);
            }

            int start = 2;
            for (int i = 0; i < segments; i++)
            {
                int vt0 = start + i * 2;
                int vb0 = vt0 + 1;
                int vt1 = vt0 + 2;
                int vb1 = vt0 + 3;

                tris.Add(centerTop); tris.Add(vt1); tris.Add(vt0);
                tris.Add(centerBot); tris.Add(vb0); tris.Add(vb1);
                tris.Add(vb0); tris.Add(vt0); tris.Add(vb1);
                tris.Add(vb1); tris.Add(vt0); tris.Add(vt1);
            }

            // Close straight cut diameter from last back to first
            int vtLast = start + segments * 2;
            int vbLast = vtLast + 1;
            int vtFirst = start;
            int vbFirst = start + 1;
            tris.Add(vbLast); tris.Add(vtLast); tris.Add(vbFirst);
            tris.Add(vbFirst); tris.Add(vtLast); tris.Add(vtFirst);

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Curved ribbon strip for shredded ginger or green baran separator
        public static Mesh CreateCurvedRibbonMesh(float length = 0.065f, float width = 0.012f, float arch = 0.014f, int segs = 8)
        {
            Mesh mesh = new Mesh();
            mesh.name = "CurvedRibbon";

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            float thick = 0.003f;
            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                float x = (t - 0.5f) * length;
                float y = Mathf.Sin(t * Mathf.PI) * arch;

                verts.Add(new Vector3(x, y + thick, -width * 0.5f));
                uvs.Add(new Vector2(t, 0f));
                verts.Add(new Vector3(x, y + thick, width * 0.5f));
                uvs.Add(new Vector2(t, 1f));
                verts.Add(new Vector3(x, y, -width * 0.5f));
                uvs.Add(new Vector2(t, 0f));
                verts.Add(new Vector3(x, y, width * 0.5f));
                uvs.Add(new Vector2(t, 1f));
            }

            for (int i = 0; i < segs; i++)
            {
                int b = i * 4;
                int n = b + 4;
                // Top
                tris.Add(b + 0); tris.Add(b + 1); tris.Add(n + 0);
                tris.Add(n + 0); tris.Add(b + 1); tris.Add(n + 1);
                // Bottom
                tris.Add(b + 2); tris.Add(n + 2); tris.Add(b + 3);
                tris.Add(n + 2); tris.Add(n + 3); tris.Add(b + 3);
                // Front side
                tris.Add(b + 2); tris.Add(b + 0); tris.Add(n + 2);
                tris.Add(n + 2); tris.Add(b + 0); tris.Add(n + 0);
                // Back side
                tris.Add(b + 1); tris.Add(b + 3); tris.Add(n + 1);
                tris.Add(n + 1); tris.Add(b + 3); tris.Add(n + 3);
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Ribbed Japanese Cho-chin paper lantern mesh
        public static Mesh CreateRibbedLanternMesh(float radius = 0.22f, float height = 0.44f, int radialSegments = 20, int heightRings = 12)
        {
            Mesh mesh = new Mesh();
            mesh.name = "RibbedLantern";

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            for (int y = 0; y <= heightRings; y++)
            {
                float ty = (float)y / heightRings;
                float py = Mathf.Lerp(-height * 0.5f, height * 0.5f, ty);

                float bulge = Mathf.Sin(ty * Mathf.PI);
                float rad = radius * (0.55f + 0.55f * bulge);

                for (int x = 0; x <= radialSegments; x++)
                {
                    float tx = (float)x / radialSegments;
                    float angle = tx * Mathf.PI * 2f;
                    float ribCrease = 1f + 0.035f * Mathf.Sin(ty * heightRings * Mathf.PI * 2f);

                    verts.Add(new Vector3(Mathf.Cos(angle) * rad * ribCrease, py, Mathf.Sin(angle) * rad * ribCrease));
                    uvs.Add(new Vector2(tx, ty));
                }
            }

            for (int y = 0; y < heightRings; y++)
            {
                for (int x = 0; x < radialSegments; x++)
                {
                    int v0 = y * (radialSegments + 1) + x;
                    int v1 = v0 + 1;
                    int v2 = (y + 1) * (radialSegments + 1) + x;
                    int v3 = v2 + 1;

                    tris.Add(v0); tris.Add(v2); tris.Add(v1);
                    tris.Add(v1); tris.Add(v2); tris.Add(v3);
                }
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
