using UnityEngine;

namespace Emberline
{
    /// <summary>内置渲染管线下的全屏后处理：廉价泛光、对比/饱和度、暗角与胶片颗粒。</summary>
    [RequireComponent(typeof(Camera))]
    public class PostFx : MonoBehaviour
    {
        Material material;
        GameManager gm;

        public void Setup(GameManager manager)
        {
            gm = manager;
            Shader shader = Resources.Load<Shader>("Shaders/NightGrade");
            if (shader != null)
            {
                material = new Material(shader);
                material.hideFlags = HideFlags.HideAndDontSave;
                material.SetFloat("_BloomThreshold", 0.68f);
                material.SetFloat("_BloomIntensity", 0.52f);
                material.SetFloat("_Vignette", 0.34f);
                material.SetFloat("_Saturation", 1.06f);
                material.SetFloat("_Contrast", 1.06f);
                material.SetFloat("_Grain", 0.026f);
                material.SetFloat("_TintR", 1.0f);
                material.SetFloat("_TintG", 0.985f);
                material.SetFloat("_TintB", 0.96f);
            }
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null)
            {
                Graphics.Blit(source, destination);
                return;
            }
            if (gm != null)
            {
                bool menu = gm.State == GameState.Menu;
                bool dead = gm.State == GameState.GameOver;
                material.SetFloat("_Saturation", dead ? 0.55f : menu ? 1.02f : 1.06f);
                material.SetFloat("_Contrast", dead ? 1.12f : 1.06f);
                material.SetFloat("_Vignette", dead ? 0.65f : menu ? 0.44f : 0.34f);
                material.SetFloat("_TintR", dead ? 1.0f : 1.0f);
                material.SetFloat("_TintG", dead ? 0.86f : 0.985f);
                material.SetFloat("_TintB", dead ? 0.82f : 0.96f);
            }
            Graphics.Blit(source, destination, material);
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
