using UnityEngine;

namespace UIGame
{
    /// <summary>
    /// Particle effects in pencil, all built in code: graphite crumbs when stepping, pencil sparkles,
    /// scribbled scraps when a door breaks, the graphite dust that drifts through each world and the
    /// sparkles around the exit door.
    /// </summary>
    public class Vfx : MonoBehaviour
    {
        public Material dotMaterial;
        public Material sparkleMaterial;
        public Material shardMaterial;

        private ParticleSystem _dust, _sparkles, _shards, _motes;

        private void Awake()
        {
            _dust = MakeBurstSystem("Dust", dotMaterial, 19, 0f);
            _sparkles = MakeBurstSystem("Sparkles", sparkleMaterial, 30, -0.4f);
            _shards = MakeBurstSystem("Shards", shardMaterial, 31, 2.2f);
            _motes = MakeMotes();
        }

        // ------------------------------------------------------------------ bursts

        public void Dust(Vector3 position, Color color, Vector2 direction)
        {
            for (int i = 0; i < 6; i++)
            {
                var v = new Vector3(-direction.x * Random.Range(0.4f, 1.2f) + Random.Range(-0.6f, 0.6f), Random.Range(0.2f, 0.9f), 0f);
                Emit(_dust, position + new Vector3(Random.Range(-0.3f, 0.3f), 0f, 0f), v,
                    Random.Range(0.2f, 0.36f), Random.Range(0.3f, 0.5f), color, Random.Range(-90f, 90f));
            }
        }

        public void Sparkle(Vector3 position, Color color, int count, float speed = 3f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                var v = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Random.Range(speed * 0.3f, speed);
                Emit(_sparkles, position, v, Random.Range(0.5f, 0.95f), Random.Range(0.45f, 0.9f), color, Random.Range(-180f, 180f));
            }
        }

        public void Shards(Vector3 position, Color color, int count, float speed = 6f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                var v = new Vector3(Mathf.Cos(a), Mathf.Sin(a) + 0.6f, 0f) * Random.Range(speed * 0.35f, speed);
                Emit(_shards, position + Random.insideUnitSphere * 0.3f, v, Random.Range(0.35f, 0.65f),
                    Random.Range(0.6f, 1.1f), color, Random.Range(-720f, 720f));
            }
        }

        public void SetMotes(Color color)
        {
            var main = _motes.main;
            main.startColor = color;
            var particles = new ParticleSystem.Particle[_motes.particleCount];
            int n = _motes.GetParticles(particles);
            for (int i = 0; i < n; i++) particles[i].startColor = color;
            _motes.SetParticles(particles, n);
        }

        // ------------------------------------------------------------------ setup

        private static void Emit(ParticleSystem ps, Vector3 position, Vector3 velocity, float size, float life, Color color, float angularVelocity)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startLifetime = life,
                startColor = color,
                rotation = Random.Range(0f, 360f),
                angularVelocity = angularVelocity,
                applyShapeToPosition = false,
            };
            ps.Emit(p, 1);
        }

        private ParticleSystem MakeBurstSystem(string name, Material material, int order, float gravity)
        {
            var ps = NewSystem(name, transform, material, order);
            var main = ps.main;
            main.loop = false;
            main.maxParticles = 600;
            main.gravityModifier = gravity;
            var emission = ps.emission;
            emission.enabled = false;
            var drag = ps.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 2.5f;
            drag.multiplyDragByParticleSize = false;
            FadeAndShrink(ps);
            ps.Play();
            return ps;
        }

        private ParticleSystem MakeMotes()
        {
            var ps = NewSystem("Ambient Motes", transform, dotMaterial, -40);
            ps.transform.position = new Vector3(GameGrid.Width * 0.5f, -GameGrid.Height * 0.5f, 0f);
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
            main.startColor = Palette.RealMotes;
            main.maxParticles = 120;
            var emission = ps.emission;
            emission.rateOverTime = 9f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(GameGrid.Width, GameGrid.Height, 0.1f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.2f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeInOut();
            ps.Play();
            return ps;
        }

        public ParticleSystem CreateExitSparkles(Transform parent, RectInt rect)
        {
            var ps = NewSystem("Exit Sparkles", parent, sparkleMaterial, 6);
            ps.transform.localPosition = Vector3.zero;
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            main.startColor = Palette.ExitGlow;
            main.gravityModifier = -0.05f;
            var emission = ps.emission;
            emission.rateOverTime = 7f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(rect.width, rect.height, 0.1f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeInOut();
            ps.Play();
            return ps;
        }

        private static ParticleSystem NewSystem(string name, Transform parent, Material material, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var shape = ps.shape;
            shape.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.sortingOrder = order;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            return ps;
        }

        private static void FadeAndShrink(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.2f));
        }

        private static Gradient FadeInOut()
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            return g;
        }
    }
}
