using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Emberline
{
    public enum PickupType
    {
        Medkit,
        Ammo
    }

    /// <summary>僵尸掉落的补给：急救包恢复生命，弹药箱补充步枪与霰弹枪备弹。</summary>
    public class Pickup : MonoBehaviour
    {
        public static readonly List<Pickup> All = new List<Pickup>();
        const float Lifetime = 30f;

        public PickupType Type { get; private set; }

        Transform visual;
        GameObject halo;
        GameManager gm;
        PlayerController player;
        float age;
        float seed;
        bool collected;

        public void Init(PickupType type, GameManager manager, PlayerController target)
        {
            Type = type;
            gm = manager;
            player = target;
            seed = Random.Range(0f, 10f);
            gameObject.layer = GameLayers.Pickup;
            BuildVisual();
            All.Add(this);
        }

        void BuildVisual()
        {
            visual = Art.Empty("Visual", transform).transform;
            Color glowColor = Type == PickupType.Medkit ? new Color(0.35f, 1f, 0.55f) : new Color(1f, 0.65f, 0.22f);
            Material glowMat = Art.SharedUnlit("pickup_glow_" + Type, Color.white, Art.GlowCircle, 1.2f, true);
            Material beamMat = Art.SharedUnlit("pickup_beam_" + Type, new Color(glowColor.r, glowColor.g, glowColor.b, 0.18f), Art.SoftCircle, 1.3f, true);

            // 地面光圈
            GameObject ring = Art.Prim(PrimitiveType.Quad, "Ring", transform, new Vector3(0f, 0.035f, 0f), Vector3.one, glowMat);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            MeshRenderer rr = ring.GetComponent<MeshRenderer>();
            rr.shadowCastingMode = ShadowCastingMode.Off;
            rr.receiveShadows = false;
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor("_Color", new Color(glowColor.r, glowColor.g, glowColor.b, 0.55f));
            rr.SetPropertyBlock(block);
            halo = ring;

            // 光柱
            GameObject beam = Art.Prim(PrimitiveType.Cylinder, "Beam", transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.06f, 0.85f, 0.06f), beamMat);
            MeshRenderer br = beam.GetComponent<MeshRenderer>();
            br.shadowCastingMode = ShadowCastingMode.Off;
            br.receiveShadows = false;

            if (Type == PickupType.Medkit)
            {
                Material box = Art.SharedLit("pickup_med_box", new Color(0.72f, 0.74f, 0.68f), 0.05f, 0.32f, new Color(0.05f, 0.08f, 0.06f), Art.Hdr(new Color(0.45f, 0.95f, 0.6f), 0.35f));
                Material red = Art.SharedLit("pickup_med_red", new Color(0.75f, 0.08f, 0.06f), 0.05f, 0.35f, null, Art.Hdr(new Color(1f, 0.15f, 0.1f), 0.7f));
                Art.Prim(PrimitiveType.Cube, "MedBox", visual, new Vector3(0f, 0.18f, 0f), new Vector3(0.62f, 0.34f, 0.46f), box);
                Art.Prim(PrimitiveType.Cube, "CrossA", visual, new Vector3(0f, 0.36f, 0f), new Vector3(0.34f, 0.03f, 0.11f), red);
                Art.Prim(PrimitiveType.Cube, "CrossB", visual, new Vector3(0f, 0.36f, 0f), new Vector3(0.11f, 0.03f, 0.34f), red);
                Art.Prim(PrimitiveType.Cube, "CrossFrontA", visual, new Vector3(0f, 0.18f, 0.236f), new Vector3(0.3f, 0.1f, 0.02f), red);
                Art.Prim(PrimitiveType.Cube, "CrossFrontB", visual, new Vector3(0f, 0.18f, 0.236f), new Vector3(0.1f, 0.28f, 0.02f), red);
                Art.Prim(PrimitiveType.Cube, "Handle", visual, new Vector3(0f, 0.42f, 0f), new Vector3(0.26f, 0.07f, 0.07f), box);
                Art.Prim(PrimitiveType.Cube, "HandleInner", visual, new Vector3(0f, 0.42f, 0f), new Vector3(0.17f, 0.04f, 0.09f), Art.SharedLit("pickup_med_dark", new Color(0.05f, 0.06f, 0.055f), 0.1f, 0.3f));
            }
            else
            {
                Material box = Art.SharedLit("pickup_ammo_box", new Color(0.19f, 0.22f, 0.15f), 0.25f, 0.35f, new Color(0.04f, 0.05f, 0.03f), Art.Hdr(new Color(0.8f, 0.45f, 0.1f), 0.25f));
                Material lid = Art.SharedLit("pickup_ammo_lid", new Color(0.62f, 0.38f, 0.12f), 0.35f, 0.42f);
                Material brass = Art.SharedLit("pickup_ammo_brass", new Color(0.78f, 0.55f, 0.2f), 0.85f, 0.55f, null, Art.Hdr(Art.Amber, 0.2f));
                Art.Prim(PrimitiveType.Cube, "AmmoBox", visual, new Vector3(0f, 0.17f, 0f), new Vector3(0.64f, 0.32f, 0.42f), box);
                Art.Prim(PrimitiveType.Cube, "AmmoLid", visual, new Vector3(0f, 0.35f, 0f), new Vector3(0.68f, 0.07f, 0.46f), lid);
                Art.Prim(PrimitiveType.Cube, "Strap", visual, new Vector3(0f, 0.17f, 0.215f), new Vector3(0.12f, 0.34f, 0.025f), lid);
                for (int i = 0; i < 4; i++)
                {
                    Art.Prim(PrimitiveType.Cylinder, "Bullet" + i, visual, new Vector3(-0.21f + i * 0.14f, 0.44f, 0.02f),
                        new Vector3(0.065f, 0.1f, 0.065f), brass);
                }
                Art.Prim(PrimitiveType.Cube, "AmmoStripe", visual, new Vector3(0f, 0.17f, -0.215f), new Vector3(0.4f, 0.09f, 0.025f),
                    Art.SharedLit("pickup_ammo_stripe", new Color(0.45f, 0.3f, 0.07f), 0.1f, 0.4f, null, Art.Hdr(Art.Amber, 1.2f)));
            }
        }

        void Update()
        {
            if (gm == null || player == null) return;
            float dt = Time.deltaTime;
            if (gm.State == GameState.Playing)
            {
                age += dt;
                if (age >= Lifetime)
                {
                    Destroy(gameObject);
                    return;
                }
                // 到期前 5 秒闪烁提醒
                if (age > Lifetime - 5f && visual != null)
                {
                    bool show = Mathf.FloorToInt(age * 7f) % 2 == 0;
                    if (visual.gameObject.activeSelf != show) visual.gameObject.SetActive(show);
                }
            }
            if (visual == null) return;
            float t = Time.time;
            visual.localPosition = new Vector3(0f, 0.42f + Mathf.Sin(t * 2.6f + seed) * 0.09f, 0f);
            if (Type == PickupType.Medkit)
                visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.8f + seed) * 5f);
            else
                visual.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 1.4f + seed) * 18f, 0f);
            if (halo != null)
            {
                float s = 1.5f + Mathf.Sin(t * 3f + seed) * 0.12f;
                halo.transform.localScale = new Vector3(s, s, 1f);
            }

            if (!collected && gm.State == GameState.Playing && player.Alive)
            {
                Vector3 d = player.transform.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude <= 1.55f * 1.55f) TryCollect();
            }
        }

        void TryCollect()
        {
            if (collected) return;
            Vector3 pos = transform.position;
            if (Type == PickupType.Medkit)
            {
                if (player.Health >= PlayerController.MaxHealth - 0.5f) return;
                player.Heal(35f);
                if (gm.Fx != null)
                {
                    gm.Fx.WorldText(pos + Vector3.up * 1.8f, "+35 生命", new Color(0.42f, 1f, 0.62f), 28f, 1.2f);
                    gm.Fx.SpawnBurst(pos + Vector3.up * 0.2f, new Color(0.35f, 0.95f, 0.55f));
                }
                if (gm.Audio != null) gm.Audio.PlayPickup();
                gm.Toast("拾取急救包  +35 生命", new Color(0.45f, 1f, 0.62f));
            }
            else
            {
                if (!player.Weapons.CanCollectAmmo) return;
                int r, s;
                player.Weapons.AddAmmoPickup(out r, out s);
                string msg = "弹药补给";
                if (r > 0) msg += "  +" + r + " 步枪弹";
                if (s > 0) msg += "  +" + s + " 霰弹";
                if (gm.Fx != null)
                {
                    gm.Fx.WorldText(pos + Vector3.up * 1.8f, msg.Replace("弹药补给  ", ""), new Color(1f, 0.72f, 0.3f), 27f, 1.3f);
                    gm.Fx.SpawnBurst(pos + Vector3.up * 0.2f, new Color(1f, 0.62f, 0.2f));
                }
                if (gm.Audio != null) gm.Audio.PlayPickup();
                gm.Toast(msg, new Color(1f, 0.72f, 0.3f));
            }
            collected = true;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            All.Remove(this);
        }

        public static void ClearAll()
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                if (All[i] != null) Destroy(All[i].gameObject);
            }
            All.Clear();
        }
    }
}
