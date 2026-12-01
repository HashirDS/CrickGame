// Lighting and camera finish: a low sun with soft shadows, sky-coloured ambient light, anti-aliasing
// and a broadcast-style grade (filmic tone mapping, light bloom, contrast, saturation, vignette).
// Everything is set up in code so it overrides whatever the open scene had.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Crease.Game.Presentation
{
    public static class Atmosphere
    {
        public static void Apply(Transform parent, Camera cam, StadiumBuilder.Look look)
        {
            // Sun: one shadow-casting directional light, low enough to give long shadows.
            Light sun = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null) sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Color.Lerp(Color.white, look.Light, 0.6f);
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.transform.rotation = Quaternion.Euler(42f, -38f, 0f);

            // Ambient from three directions, tinted by the sky and the grass.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(look.SkyTop, Color.white, 0.35f) * 0.9f;
            RenderSettings.ambientEquatorColor = Color.Lerp(look.SkyHorizon, look.GrassA, 0.3f) * 0.8f;
            RenderSettings.ambientGroundColor = look.GrassB * 0.5f;

            // Camera: post-processing on, cheap anti-aliasing suited to phones.
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            data.renderShadows = true;

            // Grade: a global volume that outranks any volume already in the scene.
            var go = new GameObject("Broadcast grade", typeof(Volume));
            go.transform.SetParent(parent, false);
            var volume = go.GetComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var colour = profile.Add<ColorAdjustments>(true);
            colour.postExposure.Override(0.2f);
            colour.contrast.Override(14f);
            colour.saturation.Override(-4f);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.6f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.2f);
            vignette.smoothness.Override(0.45f);
            volume.sharedProfile = profile;
        }
    }
}
