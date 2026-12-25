using System;
using UnityEngine;

namespace Emberline
{
    /// <summary>
    /// 全程序化音频：枪声、换弹、僵尸低吼、受击、拾取音、波次号角与环境低频氛围，
    /// 全部在运行时用正弦波/噪声合成 AudioClip，不依赖任何外部音频文件。
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        const int SampleRate = 44100;

        AudioSource music;
        AudioSource sfx;
        AudioClip pistol, rifle, shotgun, empty, reloadStart, reloadEnd, pump, magDrop, shellInsert, switchClick, dash;
        AudioClip hitFlesh, zombieDeath, playerHurt, pickup, waveStart, gameOver, uiClick;
        AudioClip groanWalker, groanRunner, groanBrute, ambient;

        public void Init()
        {
            music = MakeSource("AmbientMusic", true);
            sfx = MakeSource("Sfx", false);
            music.volume = 0.24f;
            sfx.volume = 0.82f;

            pistol = GunShot("PistolShot", 0.24f, 170f, 0.85f, 0.75f, 24f, 12);
            rifle = GunShot("RifleShot", 0.2f, 135f, 1.0f, 0.95f, 27f, 27);
            shotgun = GunShot("ShotgunShot", 0.38f, 92f, 1.15f, 1.15f, 15f, 33);
            empty = Click("EmptyClick", 0.07f, 920f, 0.35f, 19);
            reloadStart = Click("ReloadStart", 0.11f, 540f, 0.65f, 4);
            reloadEnd = Click("ReloadEnd", 0.15f, 760f, 0.85f, 7);
            pump = PumpClip();
            magDrop = Click("MagDrop", 0.17f, 190f, 0.75f, 41);
            shellInsert = Click("ShellInsert", 0.1f, 310f, 0.45f, 43);
            switchClick = Click("Switch", 0.09f, 680f, 0.4f, 9);
            dash = DashClip();
            hitFlesh = FleshClip();
            zombieDeath = GroanClip("ZombieDeath", 0.75f, 86f, 7.5f, 0.45f, 0.9f, 51, 1f);
            playerHurt = HurtClip();
            pickup = PickupClip();
            waveStart = WaveHornClip();
            gameOver = GameOverClip();
            uiClick = Click("UiClick", 0.035f, 1250f, 0.15f, 3);
            groanWalker = GroanClip("GroanWalker", 1.25f, 98f, 4.6f, 0.2f, 0.48f, 81, 0.78f);
            groanRunner = GroanClip("GroanRunner", 0.85f, 138f, 7.0f, 0.24f, 0.52f, 97, 0.9f);
            groanBrute = GroanClip("GroanBrute", 1.6f, 62f, 3.0f, 0.3f, 0.6f, 115, 1f);
            ambient = AmbientClip();
            music.clip = ambient;
            music.loop = true;
        }

        AudioSource MakeSource(string name, bool loop)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.dopplerLevel = 0f;
            s.reverbZoneMix = 0f;
            return s;
        }

        public void StartAmbient()
        {
            if (music != null && music.clip != null && !music.isPlaying) music.Play();
        }

        public void PlayGun(WeaponId id, float volume = 0.62f)
        {
            if (sfx == null) return;
            AudioClip clip = id == WeaponId.Pistol ? pistol : id == WeaponId.Rifle ? rifle : shotgun;
            float v = id == WeaponId.Rifle ? volume * 0.82f : volume;
            sfx.PlayOneShot(clip, v);
        }

        public void PlayEmpty() { if (sfx != null) sfx.PlayOneShot(empty, 0.45f); }
        public void PlayReloadStart(WeaponId id) { if (sfx != null) sfx.PlayOneShot(reloadStart, 0.55f); }
        public void PlayShellInsert() { if (sfx != null) sfx.PlayOneShot(shellInsert, 0.48f); }
        public void PlayMagDrop() { if (sfx != null) sfx.PlayOneShot(magDrop, 0.42f); }
        public void PlayReloadEnd(WeaponId id) { if (sfx != null) sfx.PlayOneShot(id == WeaponId.Shotgun ? pump : reloadEnd, 0.55f); }
        public void PlaySwitch() { if (sfx != null) sfx.PlayOneShot(switchClick, 0.5f); }
        public void PlayDash() { if (sfx != null) sfx.PlayOneShot(dash, 0.55f); }
        public void PlayHit() { if (sfx != null) sfx.PlayOneShot(hitFlesh, 0.32f); }
        public void PlayDeath() { if (sfx != null) sfx.PlayOneShot(zombieDeath, 0.42f); }
        public void PlayHurt() { if (sfx != null) sfx.PlayOneShot(playerHurt, 0.7f); }
        public void PlayPickup() { if (sfx != null) sfx.PlayOneShot(pickup, 0.55f); }
        public void PlayWaveStart() { if (sfx != null) sfx.PlayOneShot(waveStart, 0.55f); }
        public void PlayGameOver() { if (sfx != null) sfx.PlayOneShot(gameOver, 0.7f); }
        public void PlayUiClick() { if (sfx != null) sfx.PlayOneShot(uiClick, 0.35f); }

        public void PlayGroan(ZombieKind kind, float distance)
        {
            if (sfx == null) return;
            float v = Mathf.Clamp01(1f - distance / 30f);
            if (v <= 0.03f) return;
            AudioClip clip = kind == ZombieKind.Brute ? groanBrute : kind == ZombieKind.Runner ? groanRunner : groanWalker;
            sfx.PlayOneShot(clip, v * 0.45f);
        }

        // ---------------------------------------------------------------------
        // 合成工具
        // ---------------------------------------------------------------------
        AudioClip MakeClip(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void Normalize(float[] data, float peak)
        {
            float max = 0.0001f;
            for (int i = 0; i < data.Length; i++) max = Mathf.Max(max, Mathf.Abs(data[i]));
            float k = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= k;
        }

        static void FadeEdges(float[] data, int fadeSamples)
        {
            int n = Mathf.Min(fadeSamples, data.Length / 2);
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                data[i] *= k;
                data[data.Length - 1 - i] *= k;
            }
        }

        AudioClip GunShot(string name, float duration, float thumpFreq, float noiseAmount, float bodyAmount, float decay, int seed)
        {
            float[] data = new float[Mathf.CeilToInt(duration * SampleRate)];
            System.Random rand = new System.Random(seed);
            float lp = 0f;
            float lp2 = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float n = (float)(rand.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.58f;
                lp2 += (lp - lp2) * 0.2f;
                float crack = Mathf.Exp(-t * decay * 3.4f) * n * 0.55f;
                float body = Mathf.Exp(-t * decay * 0.65f) * lp2 * noiseAmount;
                float freq = thumpFreq * (1f + 0.8f * Mathf.Exp(-t * 42f));
                float thump = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * decay * 0.9f) * bodyAmount;
                float tail = Mathf.Exp(-t * decay) * lp * 0.28f;
                data[i] = crack + body + thump + tail;
            }
            // 轻微的软削波，让枪声更有冲击力
            for (int i = 0; i < data.Length; i++) data[i] = (float)Math.Tanh(data[i] * 2.6f);
            Normalize(data, 0.9f);
            FadeEdges(data, 256);
            return MakeClip(name, data);
        }

        AudioClip Click(string name, float duration, float freq, float noiseMix, int seed)
        {
            float[] data = new float[Mathf.CeilToInt(duration * SampleRate)];
            System.Random rand = new System.Random(seed);
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * (duration > 0.08f ? 45f : 95f));
                float n = (float)(rand.NextDouble() * 2.0 - 1.0);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * freq * 1.9f * t);
                data[i] = (tone * 0.65f + n * noiseMix) * env;
            }
            Normalize(data, 0.65f);
            FadeEdges(data, 128);
            return MakeClip(name, data);
        }

        AudioClip PumpClip()
        {
            float[] a = new float[Mathf.CeilToInt(0.11f * SampleRate)];
            float[] b = new float[Mathf.CeilToInt(0.16f * SampleRate)];
            float[] data = new float[Mathf.CeilToInt(0.42f * SampleRate)];
            FillClick(a, 380f, 0.55f, 31);
            FillClick(b, 260f, 0.8f, 37);
            Array.Copy(a, 0, data, 0, a.Length);
            Array.Copy(b, 0, data, Mathf.CeilToInt(0.19f * SampleRate), b.Length);
            Normalize(data, 0.7f);
            return MakeClip("ShotgunPump", data);
        }

        void FillClick(float[] data, float freq, float noiseMix, int seed)
        {
            System.Random rand = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 48f);
                float n = (float)(rand.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.3f;
                data[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.5f + lp * noiseMix) * env;
            }
        }

        AudioClip DashClip()
        {
            float[] data = new float[Mathf.CeilToInt(0.28f * SampleRate)];
            System.Random rand = new System.Random(53);
            float lp = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float k = t / 0.28f;
                float env = Mathf.Sin(Mathf.Clamp01(k * 3f) * Mathf.PI * 0.5f) * Mathf.Exp(-k * 3.2f);
                float n = (float)(rand.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * Mathf.Lerp(0.6f, 0.12f, k);
                float sweep = Mathf.Sin(2f * Mathf.PI * (260f * t + 420f * t * (1f - k))) * 0.15f;
                data[i] = (lp * 0.8f + sweep) * env;
            }
            Normalize(data, 0.55f);
            FadeEdges(data, 128);
            return MakeClip("Dash", data);
        }

        AudioClip FleshClip()
        {
            float[] data = new float[Mathf.CeilToInt(0.17f * SampleRate)];
            System.Random rand = new System.Random(61);
            float lp = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float n = (float)(rand.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.16f;
                float env = Mathf.Exp(-t * 32f);
                data[i] = (lp * 0.9f + Mathf.Sin(2f * Mathf.PI * 92f * t) * 0.5f) * env;
            }
            Normalize(data, 0.65f);
            FadeEdges(data, 120);
            return MakeClip("HitFlesh", data);
        }

        AudioClip HurtClip()
        {
            float[] data = new float[Mathf.CeilToInt(0.3f * SampleRate)];
            System.Random rand = new System.Random(67);
            float lp = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float n = (float)(rand.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.1f;
                float env = Mathf.Exp(-t * 16f);
                float thump = Mathf.Sin(2f * Mathf.PI * 72f * t * (1f + 0.4f * Mathf.Exp(-t * 30f))) * 0.85f;
                data[i] = (thump + lp * 0.8f) * env;
            }
            Normalize(data, 0.8f);
            FadeEdges(data, 200);
            return MakeClip("PlayerHurt", data);
        }

        AudioClip PickupClip()
        {
            float[] data = new float[Mathf.CeilToInt(0.3f * SampleRate)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float tone = 0f;
                if (t < 0.1f) tone = Mathf.Sin(2f * Mathf.PI * 880f * t) * Mathf.Exp(-t * 12f);
                else
                {
                    float t2 = t - 0.1f;
                    tone = (Mathf.Sin(2f * Mathf.PI * 1320f * t2) + 0.35f * Mathf.Sin(2f * Mathf.PI * 1980f * t2)) * Mathf.Exp(-t2 * 14f);
                }
                data[i] = tone * 0.6f;
            }
            Normalize(data, 0.55f);
            FadeEdges(data, 200);
            return MakeClip("Pickup", data);
        }

        AudioClip WaveHornClip()
        {
            float[] data = new float[Mathf.CeilToInt(1.35f * SampleRate)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float attack = Mathf.Clamp01(t / 0.12f);
                float release = Mathf.Clamp01((1.35f - t) / 0.55f);
                float env = attack * release;
                float vib = 1f + 0.004f * Mathf.Sin(2f * Mathf.PI * 5f * t);
                float tone = Mathf.Sin(2f * Mathf.PI * 55f * vib * t) * 0.7f
                           + Mathf.Sin(2f * Mathf.PI * 82.5f * vib * t) * 0.42f
                           + Mathf.Sin(2f * Mathf.PI * 110f * vib * t) * 0.26f
                           + Mathf.Sin(2f * Mathf.PI * 165f * vib * t) * 0.12f;
                data[i] = (float)Math.Tanh(tone * 1.8f) * env * 0.5f;
            }
            Normalize(data, 0.72f);
            FadeEdges(data, 600);
            return MakeClip("WaveHorn", data);
        }

        AudioClip GameOverClip()
        {
            float[] data = new float[Mathf.CeilToInt(1.6f * SampleRate)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 2f) * Mathf.Clamp01(t / 0.03f);
                float freq = Mathf.Lerp(196f, 73.4f, Mathf.Clamp01(t / 1.3f));
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.45f * Mathf.Sin(2f * Mathf.PI * freq * 1.5f * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t);
                data[i] = (float)Math.Tanh(tone) * env * 0.5f;
            }
            Normalize(data, 0.75f);
            FadeEdges(data, 800);
            return MakeClip("GameOver", data);
        }

        AudioClip GroanClip(string name, float duration, float baseFreq, float wobbleFreq, float noiseAmount, float growth, int seed, float urgency)
        {
            float[] data = new float[Mathf.CeilToInt(duration * SampleRate)];
            System.Random rand = new System.Random(seed);
            float phase = 0f;
            float phase2 = 0f;
            float lp = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float k = t / duration;
                float attack = Mathf.Clamp01(t / 0.09f);
                float release = Mathf.Clamp01((duration - t) / (duration * 0.34f));
                float envelope = attack * release;
                float wobble = 1f + 0.075f * Mathf.Sin(2f * Mathf.PI * wobbleFreq * t + 0.6f) + 0.03f * Mathf.Sin(2f * Mathf.PI * wobbleFreq * 2.3f * t);
                float f = baseFreq * Mathf.Lerp(1.18f, 0.72f, k) * wobble * urgency;
                phase += 2f * Mathf.PI * f / SampleRate;
                phase2 += 2f * Mathf.PI * f * 1.5f / SampleRate;
                float saw = 0f;
                for (int h = 1; h <= 5; h++) saw += Mathf.Sin(phase * h) / (h * 1.15f);
                saw += Mathf.Sin(phase2) * 0.35f;
                float n = (float)(rand.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.08f;
                float breath = lp * noiseAmount * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 3.3f * t + seed));
                float tremolo = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 5.5f * t + 0.2f);
                data[i] = (saw * 0.36f + breath) * envelope * tremolo * growth;
            }
            Normalize(data, 0.75f);
            FadeEdges(data, 400);
            return MakeClip(name, data);
        }

        AudioClip AmbientClip()
        {
            float seconds = 20f;
            int length = Mathf.CeilToInt(seconds * SampleRate);
            float[] data = new float[length];
            System.Random rand = new System.Random(103);
            float wind = 0f;
            float wind2 = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float lfo = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 0.05f * t);
                float drone = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.34f
                            + Mathf.Sin(2f * Mathf.PI * 55.25f * t + 0.7f) * 0.22f
                            + Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.14f
                            + Mathf.Sin(2f * Mathf.PI * 110.4f * t + 1.4f) * 0.07f;
                float n = (float)(rand.NextDouble() * 2.0 - 1.0);
                wind += (n - wind) * 0.014f;
                wind2 += (wind - wind2) * 0.05f;
                float windEnv = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.07f * t + 0.8f);
                // 远处偶尔传来金属敲击声
                float clang = 0f;
                for (int c = 0; c < 2; c++)
                {
                    float ct = t - (c == 0 ? 6.4f : 14.3f);
                    if (ct > 0f && ct < 1.2f)
                    {
                        float ce = Mathf.Exp(-ct * 5.5f) * Mathf.Clamp01(ct / 0.01f);
                        clang += (Mathf.Sin(2f * Mathf.PI * 233f * ct) * 0.16f + Mathf.Sin(2f * Mathf.PI * 347f * ct) * 0.1f + Mathf.Sin(2f * Mathf.PI * 519f * ct) * 0.06f) * ce * 0.55f;
                    }
                }
                data[i] = drone * 0.36f * lfo + wind2 * windEnv * 0.95f + clang;
            }
            // 首尾淡入淡出，保证循环时不炸耳
            int fade = SampleRate;
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                data[i] *= k;
                data[length - 1 - i] *= k;
            }
            Normalize(data, 0.48f);
            return MakeClip("AmbientDrone", data);
        }
    }
}
