using System.Collections.Generic;
using UnityEngine;

namespace Jodal.PressLab
{
    // 미리 쪼개 둔 시료. 파괴 전에는 한 덩어리로 눌리고, 파괴 순간 조각마다 강체를 붙여 흩어 놓는다.
    public sealed class Specimen : MonoBehaviour
    {
        const float Radius = 0.42f, Height = 1.05f;

        readonly List<MeshFilter> pieces = new List<MeshFilter>();
        readonly List<float> masses = new List<float>();
        float pop;

        public float BaseHeight => Height;
        public float SquashY { get; set; } = 1;
        public bool Popped => pop >= 1;

        // 레미콘 공시체: 높이를 3층으로 나누고, 층마다 중심에서 조금 벗어난 점을 기준으로 5~7조각 쐐기로 자른다.
        public static Specimen BuildConcrete(Transform parent, Vector3 localPos, Material mat, System.Random rng)
        {
            var go = new GameObject("Specimen_Concrete");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * 0.001f;
            var s = go.AddComponent<Specimen>();

            var y = 0f;
            foreach (var layer in Partition(Height, 3, 0.6f, rng))
            {
                var a = (float)(rng.NextDouble() * Mathf.PI * 2);
                var c = new Vector2(R(rng, -0.1f, 0.1f), R(rng, -0.1f, 0.1f));
                foreach (var len in Partition(Mathf.PI * 2, rng.Next(5, 8), 0.7f, rng))
                {
                    var segs = Mathf.Max(3, Mathf.RoundToInt(len / (Mathf.PI * 2) * 30));
                    var poly = new List<Vector2> { c };
                    for (var k = 0; k <= segs; k++)
                    {
                        var t = a + len * k / segs;
                        poly.Add(new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * Radius);
                    }
                    s.AddPiece(Wedge(poly, y, y + layer), mat, 2.4f);
                    a += len;
                }
                y += layer;
            }
            return s;
        }

        void AddPiece(Mesh mesh, Material mat, float density)
        {
            var b = mesh.bounds;
            var verts = mesh.vertices;
            for (var i = 0; i < verts.Length; i++) verts[i] -= b.center;
            mesh.vertices = verts;
            mesh.RecalculateBounds();

            var go = new GameObject("Piece");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = b.center;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            pieces.Add(mf);

            var h = Vector3.Max(b.extents, Vector3.one * 0.02f);
            masses.Add(Mathf.Max(0.05f, h.x * h.y * h.z * 8 * density * 10));
        }

        // 등장(튀어 오르며 커짐)과 가압(세로로 눌리고 옆으로 부풂)을 반영한다.
        public void Animate(float realDt, float compress, float bulge, Vector2 jitter)
        {
            pop = Mathf.Min(1, pop + realDt / 0.32f);
            var p = EaseOutBack(pop);
            var sxz = 1 + bulge * compress;
            transform.localScale = new Vector3(sxz * p, SquashY * p, sxz * p);
            transform.localPosition = new Vector3(jitter.x, PressRig.PlatenTop, jitter.y);
        }

        // 조각을 떼어 강체로 만들고 바깥쪽으로 튀긴다. 만든 조각 목록을 돌려준다.
        public List<Rigidbody> Shatter(float power, PhysicsMaterial physMat, System.Random rng)
        {
            var bodies = new List<Rigidbody>();
            var center = transform.position + Vector3.up * (Height * SquashY * 0.5f);
            var baseY = transform.position.y;
            for (var i = 0; i < pieces.Count; i++)
            {
                var t = pieces[i].transform;
                t.SetParent(null, true);
                t.localScale = Vector3.one;

                var col = t.gameObject.AddComponent<MeshCollider>();
                col.sharedMesh = pieces[i].sharedMesh;
                col.convex = true;
                col.sharedMaterial = physMat;

                var rb = t.gameObject.AddComponent<Rigidbody>();
                rb.mass = masses[i];
                rb.linearDamping = 0.04f;
                rb.angularDamping = 0.12f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

                var p = t.position;
                var outDir = new Vector3(p.x - center.x, 0, p.z - center.z);
                if (outDir.sqrMagnitude < 1e-4f) outDir = new Vector3(R(rng, -1, 1), 0, R(rng, -1, 1));
                outDir.Normalize();
                var hRel = Mathf.Clamp01((p.y - baseY) / Height);
                var side = power * R(rng, 0.55f, 1.3f) * (0.8f + hRel * 0.5f);
                var up = R(rng, 0.6f, 3.0f) * (1 - hRel * 0.6f);
                rb.linearVelocity = new Vector3(outDir.x * side + R(rng, -0.5f, 0.5f), up, outDir.z * side + R(rng, -0.5f, 0.5f));
                rb.angularVelocity = new Vector3(R(rng, -10, 10), R(rng, -10, 10), R(rng, -10, 10));
                bodies.Add(rb);
            }
            pieces.Clear();
            Destroy(gameObject);
            return bodies;
        }

        void OnDestroy()
        {
            foreach (var mf in pieces) if (mf) Destroy(mf.sharedMesh);
        }

        // 쐐기 하나: 바닥 다각형(poly[0] 은 안쪽 꼭짓점, 나머지는 바깥 호)을 y0~y1 로 밀어 올린 기둥.
        static Mesh Wedge(List<Vector2> poly, float y0, float y1)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();

            void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Vector3 outward, Vector2 ua, Vector2 ub, Vector2 uc)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0)
                {
                    (b, c) = (c, b); (nb, nc) = (nc, nb); (ub, uc) = (uc, ub);
                }
                var i = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                n.Add(na); n.Add(nb); n.Add(nc);
                uv.Add(ua); uv.Add(ub); uv.Add(uc);
                tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
            }
            Vector3 P(Vector2 p, float y) => new Vector3(p.x, y, p.y);
            Vector2 Cap(Vector2 p) => p / (Radius * 2) + Vector2.one * 0.5f;

            var c0 = poly[0];
            for (var k = 1; k < poly.Count - 1; k++)
            {
                var a = poly[k]; var b = poly[k + 1];
                Tri(P(c0, y1), P(a, y1), P(b, y1), Vector3.up, Vector3.up, Vector3.up, Vector3.up, Cap(c0), Cap(a), Cap(b));
                Tri(P(c0, y0), P(a, y0), P(b, y0), Vector3.down, Vector3.down, Vector3.down, Vector3.down, Cap(c0), Cap(a), Cap(b));

                // 바깥 호: 원기둥처럼 부드럽게 보이도록 반지름 방향 법선
                var na = P(a.normalized, 0); var nb = P(b.normalized, 0);
                var ua = Mathf.Atan2(a.y, a.x) * Radius; var ub = ua + Vector2.Distance(a, b);
                var o = na + nb;
                Tri(P(a, y0), P(b, y0), P(b, y1), na, nb, nb, o, new Vector2(ua, y0), new Vector2(ub, y0), new Vector2(ub, y1));
                Tri(P(a, y0), P(b, y1), P(a, y1), na, nb, na, o, new Vector2(ua, y0), new Vector2(ub, y1), new Vector2(ua, y1));
            }

            // 안쪽 두 단면
            var mid = Vector2.zero;
            foreach (var p in poly) mid += p;
            mid /= poly.Count;
            foreach (var edge in new[] { poly[1], poly[poly.Count - 1] })
            {
                var d = edge - c0;
                var fn = P(new Vector2(-d.y, d.x).normalized, 0);
                var toward = P((c0 + edge) / 2 - mid, 0);
                if (Vector3.Dot(fn, toward) < 0) fn = -fn;
                var l = d.magnitude;
                Tri(P(c0, y0), P(edge, y0), P(edge, y1), fn, fn, fn, fn, new Vector2(0, y0), new Vector2(l, y0), new Vector2(l, y1));
                Tri(P(c0, y0), P(edge, y1), P(c0, y1), fn, fn, fn, fn, new Vector2(0, y0), new Vector2(l, y1), new Vector2(0, y1));
            }

            var mesh = new Mesh { name = "Wedge" };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static List<float> Partition(float total, int count, float jitter, System.Random rng)
        {
            var w = new List<float>();
            var sum = 0f;
            for (var i = 0; i < count; i++)
            {
                var x = 1 - jitter / 2 + (float)rng.NextDouble() * jitter;
                w.Add(x); sum += x;
            }
            for (var i = 0; i < count; i++) w[i] = w[i] / sum * total;
            return w;
        }

        static float R(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1;
            return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2);
        }
    }
}
