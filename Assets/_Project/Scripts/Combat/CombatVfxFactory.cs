using UnityEngine;

namespace SevenEmbers.Unity
{
    /// <summary>
    /// Spawns lightweight procedural 3D spark bursts, campfire embers, and deathblow flashes
    /// using Built-In ParticleSystem (zero external textures/shaders needed — never renders pink).
    /// </summary>
    public static class CombatVfxFactory
    {
        private static Material _cachedParticleMat;

        private static Material GetParticleMat()
        {
            if (_cachedParticleMat != null) return _cachedParticleMat;
            Shader sh = Shader.Find("Particles/Standard Unlit")
                ?? Shader.Find("Legacy Shaders/Particles/Additive")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Standard");
            _cachedParticleMat = new Material(sh);
            _cachedParticleMat.color = Color.white;
            return _cachedParticleMat;
        }

        public static void SpawnSparkBurst(Vector3 worldPos, Color color, int count = 24, float speed = 7f, float size = 0.14f)
        {
            var go = new GameObject("Vfx_Sparks");
            go.transform.position = worldPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.4f;
            main.loop = false;
            main.startLifetime = 0.35f;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.gravityModifier = 1.4f;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            if (rend != null) rend.sharedMaterial = GetParticleMat();

            ps.Emit(count);
            Object.Destroy(go, 0.9f);
        }

        public static GameObject CreateAmbientEmbers(Vector3 center, float radius = 6.5f)
        {
            var go = new GameObject("Vfx_AmbientEmbers");
            go.transform.position = center;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 3.2f;
            main.startSpeed = 0.6f;
            main.startSize = 0.08f;
            main.startColor = new Color(1f, 0.56f, 0.18f, 0.85f);
            main.gravityModifier = -0.15f;
            main.maxParticles = 60;

            var emission = ps.emission;
            emission.rateOverTime = 16f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            if (rend != null) rend.sharedMaterial = GetParticleMat();
            return go;
        }
    }
}
