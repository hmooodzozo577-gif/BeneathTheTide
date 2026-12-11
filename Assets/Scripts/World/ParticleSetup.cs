using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// Configures particle systems in code so every bubble / mote emitter shares the same restrained look and
    /// prefabs only need to reference a material.
    /// </summary>
    public static class ParticleSetup
    {
        public static ParticleSystem Create(GameObject host, Material material, int sortingOrder)
        {
            var ps = host.GetComponent<ParticleSystem>();
            if (ps == null) ps = host.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = sortingOrder;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            return ps;
        }

        public static void ConfigureBubbles(ParticleSystem ps, Vector2 area, float ratePerSecond, float rateOverDistance, bool prewarm, Color color, int sheetColumns = 1)
        {
            var main = ps.main;
            main.loop = true;
            main.prewarm = prewarm;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 4.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.55f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.24f);
            main.startColor = color;
            main.gravityModifier = -0.04f;
            main.maxParticles = 300;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = ratePerSecond;
            emission.rateOverDistance = rateOverDistance;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(area.x, area.y, 0.1f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f); // all three axes must share one curve mode

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
            colorOverLife.color = gradient;

            // the package's bubble strip holds several sizes side by side: pick one per particle
            if (sheetColumns > 1)
            {
                var sheet = ps.textureSheetAnimation;
                sheet.enabled = true;
                sheet.mode = ParticleSystemAnimationMode.Grid;
                sheet.numTilesX = sheetColumns;
                sheet.numTilesY = 1;
                sheet.animation = ParticleSystemAnimationType.SingleRow;
                sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
                sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.99f);
            }

            ps.Play();
        }
    }
}
