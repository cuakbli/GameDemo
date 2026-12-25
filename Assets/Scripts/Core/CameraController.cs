using UnityEngine;

namespace Emberline
{
    /// <summary>
    /// 第三人称俯视角相机：固定朝向、从角色后上方俯视；平滑跟随、轻微朝准星方向前瞻、克制的后坐力与受击抖动。
    /// 主菜单中相机缓慢摆动，展示角色与街区；死亡时自动推近。
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        public enum Mode
        {
            Menu,
            Follow,
            GameOver
        }

        Camera cam;
        PlayerController player;
        GameManager gm;
        Mode mode = Mode.Menu;

        Vector3 smoothVelocity;
        Vector3 smoothLookVelocity;
        Vector3 currentPos;
        Vector3 currentLook;
        float menuTime;
        float shakeTrauma;
        float shakeTime;
        bool initialized;
        float followBlend;

        public static readonly Vector3 FollowOffset = new Vector3(0f, 14.6f, -11.6f);

        // 镜头稳定性参数：准星/移动带来的前瞻位移和震屏都压得很低，避免俯视角下频繁晃动引起眩晕。
        const float AimLookBias = 0.4f;
        const float VelocityLookBias = 0.07f;
        const float MaxLookBias = 0.65f;
        const float ShakeScale = 0.22f;
        const float ShakeDecay = 2.4f;

        public void Setup(Camera camera, PlayerController target, GameManager manager)
        {
            cam = camera;
            player = target;
            gm = manager;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.02f, 0.033f, 0.043f, 1f);
            camera.fieldOfView = 42f;
            camera.nearClipPlane = 0.2f;
            camera.farClipPlane = 160f;
            camera.allowHDR = true;
            camera.allowMSAA = true;
            camera.depth = 0;
            mode = Mode.Menu;
            SnapMenu();
        }

        public void SetMenuMode()
        {
            mode = Mode.Menu;
            initialized = true;
            SnapMenu();
        }

        public void SetFollowMode()
        {
            mode = Mode.Follow;
            smoothVelocity = Vector3.zero;
            smoothLookVelocity = Vector3.zero;
            followBlend = 0f;
            if (!initialized)
            {
                Vector3 p = player != null ? player.transform.position : Vector3.zero;
                currentPos = p + FollowOffset;
                currentLook = p + Vector3.up;
                initialized = true;
            }
        }

        public void SetGameOverMode()
        {
            mode = Mode.GameOver;
            smoothVelocity = Vector3.zero;
            smoothLookVelocity = Vector3.zero;
        }

        public void Shake(float amount)
        {
            if (mode == Mode.Menu) return;
            // 所有震屏调用都从这里进，统一缩放到很轻微的程度；射击不再把镜头晃得难受。
            shakeTrauma = Mathf.Clamp01(shakeTrauma + amount * ShakeScale);
        }

        void SnapMenu()
        {
            if (player == null) return;
            ComputeMenuPose(out Vector3 pos, out Vector3 look);
            currentPos = pos;
            currentLook = look;
            Apply(pos, look, 0f);
        }

        void ComputeMenuPose(out Vector3 pos, out Vector3 look)
        {
            Vector3 origin = player != null ? player.transform.position : Vector3.zero;
            float yaw = 0.34f + Mathf.Sin(menuTime * 0.11f) * 0.3f;
            Vector3 offset = new Vector3(Mathf.Sin(yaw) * 5.8f, 7.5f, -Mathf.Cos(yaw) * 5.8f);
            pos = origin + offset;
            look = origin + new Vector3(-2.05f, 1.05f, 0f);
        }

        void LateUpdate()
        {
            if (cam == null) return;
            float udt = Time.unscaledDeltaTime;
            float dt = Time.deltaTime;
            if (mode == Mode.Menu)
            {
                menuTime += udt;
                ComputeMenuPose(out Vector3 pos, out Vector3 look);
                smoothVelocity = Vector3.zero;
                currentPos = pos;
                currentLook = look;
                Apply(currentPos, currentLook, 0f);
                return;
            }
            if (player == null) return;

            Vector3 anchor = player.transform.position;
            if (mode == Mode.Follow)
            {
                followBlend += dt;
                Vector3 aimBias = player.AimDirection * AimLookBias;
                Vector3 velBias = player.PlanarVelocity * VelocityLookBias;
                Vector3 bias = aimBias + velBias;
                if (bias.sqrMagnitude > MaxLookBias * MaxLookBias) bias = bias.normalized * MaxLookBias;
                Vector3 lookTarget = anchor + Vector3.up * 1.05f + bias;
                // 相机看向点略微收在场地内，避免玩家贴墙时镜头扫出场景
                lookTarget.x = Mathf.Clamp(lookTarget.x, -24.5f, 24.5f);
                lookTarget.z = Mathf.Clamp(lookTarget.z, -24.0f, 24.0f);
                Vector3 desiredPos = anchor + bias + FollowOffset;
                float smooth = followBlend < 0.35f ? 0.20f : 0.13f;
                currentPos = Vector3.SmoothDamp(currentPos, desiredPos, ref smoothVelocity, smooth, 120f, Mathf.Max(dt, 0.0001f));
                currentLook = Vector3.SmoothDamp(currentLook, lookTarget, ref smoothLookVelocity, 0.12f, 120f, Mathf.Max(dt, 0.0001f));
            }
            else
            {
                Vector3 lookTarget = anchor + Vector3.up * 0.9f;
                Vector3 desiredPos = anchor + new Vector3(0f, 7.6f, -6.6f);
                currentPos = Vector3.SmoothDamp(currentPos, desiredPos, ref smoothVelocity, 0.55f, 60f, Mathf.Max(dt, 0.0001f));
                currentLook = Vector3.SmoothDamp(currentLook, lookTarget, ref smoothLookVelocity, 0.45f, 60f, Mathf.Max(dt, 0.0001f));
            }

            shakeTrauma = Mathf.Max(0f, shakeTrauma - dt * ShakeDecay);
            Apply(currentPos, currentLook, dt);
        }

        void Apply(Vector3 pos, Vector3 look, float dt)
        {
            Vector3 finalPos = pos;
            float roll = 0f;
            if (shakeTrauma > 0.001f)
            {
                shakeTime += dt;
                float s = shakeTrauma * shakeTrauma;
                float nx = Mathf.PerlinNoise(shakeTime * 34f, 1.37f) * 2f - 1f;
                float ny = Mathf.PerlinNoise(2.71f, shakeTime * 31f) * 2f - 1f;
                float nz = Mathf.PerlinNoise(shakeTime * 27f, 7.13f) * 2f - 1f;
                finalPos += new Vector3(nx, ny * 0.25f, nz * 0.6f) * s * 0.28f;
                roll = nz * s * 0.35f;
            }
            Vector3 dir = look - finalPos;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            cam.transform.position = finalPos;
            cam.transform.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
        }
    }
}
