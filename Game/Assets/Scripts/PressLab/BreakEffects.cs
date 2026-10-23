using UnityEngine;

namespace Jodal.PressLab
{
    // 파괴 순간의 입자: 먼지, 불꽃, 돌 부스러기. 웹 빌드 제약 때문에 Shuriken(ParticleSystem)만 쓴다.
    public sealed class BreakEffects : MonoBehaviour
    {
        [SerializeField] Material dustMaterial;     // 알파 블렌드
        [SerializeField] Material sparkMaterial;    // 가산 블렌드

        ParticleSystem dust, sparks, chips;

        struct Burst
        {
            public int Count;
            public Color Color;
            public float Size, SpeedMin, SpeedMax, UpMin, UpMax, Life, Spread, SpreadY;
        }

        void Awake()
        {
            dust = Make("Dust", dustMaterial, gravity: -0.5f, drag: 2.2f, grow: 2.1f, collide: false);
            sparks = Make("Sparks", sparkMaterial, gravity: 18f, drag: 0.5f, grow: 1f, collide: true);
            chips = Make("Chips", dustMaterial, gravity: 18f, drag: 0.3f, grow: 1f, collide: true);
        }

        public void Play(Vector3 center, float height)
        {
            Emit(dust, center, new Burst
            {
                Count = 110, Color = Hex(0xd0ccc4, 0.6f), Size = 0.32f, SpeedMin = 0.6f, SpeedMax = 3.4f,
                UpMin = 0.2f, UpMax = 1.4f, Life = 2.0f, Spread = 0.6f, SpreadY = height * 0.4f,
            });
            Emit(sparks, center, new Burst
            {
                Count = 80, Color = Hex(0xffb54a, 1), Size = 0.06f, SpeedMin = 4, SpeedMax = 10,
                UpMin = 1, UpMax = 6, Life = 0.6f, Spread = 0.3f, SpreadY = height * 0.3f,
            });
            Emit(chips, center, new Burst
            {
                Count = 60, Color = Hex(0x9d9a94, 1), Size = 0.06f, SpeedMin = 2, SpeedMax = 7,
                UpMin = 1, UpMax = 5, Life = 1.5f, Spread = 0.4f, SpreadY = height * 0.4f,
            });
        }

        ParticleSystem Make(string name, Material mat, float gravity, float drag, float grow, bool collide)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity / PressLabGame.Gravity;

            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 100;
            limit.drag = drag;

            var size = ps.sizeOverLifetime;
            size.enabled = grow != 1f;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, grow));

            // 투명도는 1 - t^1.6 꼴로 줄인다
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.82f, 0.4f), new GradientAlphaKey(0.33f, 0.75f), new GradientAlphaKey(0, 1) });
            col.color = g;

            if (collide)
            {
                var c = ps.collision;
                c.enabled = true;
                c.type = ParticleSystemCollisionType.Planes;
                var plane = new GameObject("Floor").transform;
                plane.SetParent(go.transform, false);
                plane.position = new Vector3(0, 0.02f, 0);
                c.AddPlane(plane);
                c.dampen = 0.6f;
                c.bounce = 0.3f;
            }

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 origin, Burst b)
        {
            ps.Play();
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (var i = 0; i < b.Count; i++)
            {
                var a = Random.value * Mathf.PI * 2;
                var s = Random.Range(b.SpeedMin, b.SpeedMax);
                var r = Random.value * b.Spread;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                p.position = origin + dir * r + Vector3.up * Random.Range(-b.SpreadY, b.SpreadY);
                p.velocity = dir * s + Vector3.up * Random.Range(b.UpMin, b.UpMax);
                p.startLifetime = b.Life;
                p.startSize = b.Size * Random.Range(0.7f, 1.3f);
                p.startColor = b.Color;
                ps.Emit(p, 1);
            }
        }

        static Color Hex(int rgb, float a) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
    }
}
