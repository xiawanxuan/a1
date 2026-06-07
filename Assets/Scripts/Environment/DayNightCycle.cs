using UnityEngine;
using MarsBase.Core;

namespace MarsBase.Environment
{
    public class DayNightCycle : MonoBehaviour
    {
        [Header("光照")]
        public Light sunLight;
        public Light ambientLight;

        [Header("颜色设置")]
        public Color dayColor = new Color(1f, 0.9f, 0.7f);
        public Color sunsetColor = new Color(1f, 0.5f, 0.3f);
        public Color nightColor = new Color(0.1f, 0.1f, 0.3f);
        public Color dawnColor = new Color(1f, 0.7f, 0.5f);

        [Header("强度设置")]
        public float dayIntensity = 1.5f;
        public float nightIntensity = 0.1f;
        public float sunsetIntensity = 0.6f;

        [Header("天空")]
        public Material skyboxMaterial;
        public Color skyDayColor = new Color(0.8f, 0.5f, 0.3f);
        public Color skyNightColor = new Color(0.05f, 0.05f, 0.15f);

        [Header("雾效")]
        public Color fogDayColor = new Color(0.9f, 0.6f, 0.4f, 0.5f);
        public Color fogNightColor = new Color(0.1f, 0.1f, 0.2f, 0.3f);
        public float fogDayDensity = 0.01f;
        public float fogNightDensity = 0.005f;

        [Header("星星")]
        public ParticleSystem stars;

        private float currentProgress;

        private void Start()
        {
            if (sunLight == null)
            {
                sunLight = RenderSettings.sun;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnDayProgressUpdated += HandleDayProgress;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnDayProgressUpdated -= HandleDayProgress;
            }
        }

        private void HandleDayProgress(float progress)
        {
            currentProgress = progress;
            UpdateLighting();
            UpdateSky();
            UpdateFog();
            UpdateStars();
        }

        private void UpdateLighting()
        {
            if (sunLight == null) return;

            float sunAngle = currentProgress * 360f - 90f;
            sunLight.transform.rotation = Quaternion.Euler(sunAngle, 45f, 0);

            Color lightColor;
            float intensity;

            if (currentProgress < 0.2f)
            {
                float t = currentProgress / 0.2f;
                lightColor = Color.Lerp(nightColor, dawnColor, t);
                intensity = Mathf.Lerp(nightIntensity, sunsetIntensity, t);
            }
            else if (currentProgress < 0.3f)
            {
                float t = (currentProgress - 0.2f) / 0.1f;
                lightColor = Color.Lerp(dawnColor, dayColor, t);
                intensity = Mathf.Lerp(sunsetIntensity, dayIntensity, t);
            }
            else if (currentProgress < 0.7f)
            {
                lightColor = dayColor;
                intensity = dayIntensity;
            }
            else if (currentProgress < 0.8f)
            {
                float t = (currentProgress - 0.7f) / 0.1f;
                lightColor = Color.Lerp(dayColor, sunsetColor, t);
                intensity = Mathf.Lerp(dayIntensity, sunsetIntensity, t);
            }
            else if (currentProgress < 0.9f)
            {
                float t = (currentProgress - 0.8f) / 0.1f;
                lightColor = Color.Lerp(sunsetColor, nightColor, t);
                intensity = Mathf.Lerp(sunsetIntensity, nightIntensity, t);
            }
            else
            {
                lightColor = nightColor;
                intensity = nightIntensity;
            }

            sunLight.color = lightColor;
            sunLight.intensity = intensity;

            if (ambientLight != null)
            {
                ambientLight.color = lightColor * 0.3f;
                ambientLight.intensity = intensity * 0.5f;
            }
        }

        private void UpdateSky()
        {
            if (skyboxMaterial == null) return;

            float dayFactor;

            if (currentProgress < 0.25f)
            {
                dayFactor = 0f;
            }
            else if (currentProgress < 0.35f)
            {
                dayFactor = (currentProgress - 0.25f) / 0.1f;
            }
            else if (currentProgress < 0.65f)
            {
                dayFactor = 1f;
            }
            else if (currentProgress < 0.75f)
            {
                dayFactor = 1f - (currentProgress - 0.65f) / 0.1f;
            }
            else
            {
                dayFactor = 0f;
            }

            Color skyColor = Color.Lerp(skyNightColor, skyDayColor, dayFactor);
            skyboxMaterial.SetColor("_Tint", skyColor);
            RenderSettings.skybox = skyboxMaterial;
        }

        private void UpdateFog()
        {
            if (!RenderSettings.fog) return;

            float dayFactor;

            if (currentProgress < 0.25f)
            {
                dayFactor = 0f;
            }
            else if (currentProgress < 0.35f)
            {
                dayFactor = (currentProgress - 0.25f) / 0.1f;
            }
            else if (currentProgress < 0.65f)
            {
                dayFactor = 1f;
            }
            else if (currentProgress < 0.75f)
            {
                dayFactor = 1f - (currentProgress - 0.65f) / 0.1f;
            }
            else
            {
                dayFactor = 0f;
            }

            RenderSettings.fogColor = Color.Lerp(fogNightColor, fogDayColor, dayFactor);
            RenderSettings.fogDensity = Mathf.Lerp(fogNightDensity, fogDayDensity, dayFactor);
        }

        private void UpdateStars()
        {
            if (stars == null) return;

            float starAlpha;

            if (currentProgress < 0.2f || currentProgress > 0.85f)
            {
                starAlpha = 1f;
            }
            else if (currentProgress < 0.3f)
            {
                starAlpha = 1f - (currentProgress - 0.2f) / 0.1f;
            }
            else if (currentProgress > 0.75f)
            {
                starAlpha = (currentProgress - 0.75f) / 0.1f;
            }
            else
            {
                starAlpha = 0f;
            }

            ParticleSystem.EmissionModule emission = stars.emission;
            emission.rateOverTime = starAlpha * 100f;
        }

        public bool IsDaytime()
        {
            return currentProgress > 0.25f && currentProgress < 0.75f;
        }

        public float GetDayFactor()
        {
            if (currentProgress < 0.25f) return 0f;
            if (currentProgress > 0.75f) return 0f;
            if (currentProgress < 0.35f) return (currentProgress - 0.25f) / 0.1f;
            if (currentProgress > 0.65f) return 1f - (currentProgress - 0.65f) / 0.1f;
            return 1f;
        }
    }
}
