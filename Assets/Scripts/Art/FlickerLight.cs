using UnityEngine;

namespace Emberline
{
    /// <summary>
    /// 让点光源带有不稳定的闪烁，营造末日街区的破败感。
    /// 闪烁由低频亮度起伏 + 偶尔的短暂掉电组成；坏路灯的掉电间隔以秒计，不再高频狂闪。
    /// </summary>
    public class FlickerLight : MonoBehaviour
    {
        public Light target;
        public float baseIntensity = 2f;
        public float amount = 0.25f;
        public float speed = 8f;
        /// <summary>每次判定周期里发生一次明显掉电的概率。</summary>
        public float hardFlickerChance = 0.035f;
        public float holdMin = 0.4f;
        public float holdMax = 1.5f;
        public float hardMin = 0.35f;
        public float hardMax = 0.7f;
        public float seed;

        float hold;
        float holdValue = 1f;

        void Update()
        {
            if (target == null) return;
            float t = Time.time * speed + seed;
            float noise = Mathf.PerlinNoise(t, seed * 0.37f) * 2f - 1f;
            float value = 1f + noise * amount;
            hold -= Time.deltaTime;
            if (hold <= 0f)
            {
                // 以前每 0.04~0.18 秒判定一次、坏路灯 9% 概率掉电，看起来像高频频闪；
                // 现在把判定周期拉长到 0.4~1.5 秒，掉电也变成偶尔一次的短暂变暗。
                hold = Random.Range(holdMin, holdMax);
                holdValue = Random.value < hardFlickerChance ? Random.Range(hardMin, hardMax) : 1f;
            }
            target.intensity = Mathf.Max(0f, baseIntensity * value * holdValue);
        }
    }
}
