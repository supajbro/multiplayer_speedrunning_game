using UnityEngine;

namespace Project.Player
{
    // One reusable burst and spatial source per racer, with local-only HUD cues.
    internal sealed class DartFeedback
    {
        readonly LocalPlayerInput controls;
        readonly ParticleSystem scraps;
        readonly AudioSource spatial, local;
        static AudioClip pop, warning, danger, confirm;
        Vector3 incoming;
        GUIStyle banner;
        float warnAfter, impactUntil, confirmUntil;

        public DartFeedback(LocalPlayerInput input)
        {
            controls = input;
            var effect = new GameObject("Balloon burst");
            effect.transform.SetParent(input.transform, false);
            spatial = effect.AddComponent<AudioSource>();
            spatial.spatialBlend = 1;
            spatial.minDistance = 6;
            spatial.dopplerLevel = 0;
            if (input.enabled) local = input.gameObject.AddComponent<AudioSource>();
            scraps = effect.AddComponent<ParticleSystem>();
            scraps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = scraps.main;
            main.loop = main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.22f, .46f);
            main.startSize = new ParticleSystem.MinMaxCurve(.055f, .15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2, 6);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, 6);
            main.gravityModifier = 1.6f;
            var emission = scraps.emission;
            emission.enabled = false;
            var shape = scraps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .12f;
            if (!pop)
            {
                pop = Cue("Rubber snap", .14f, 380, -1250, .64f);
                warning = Cue("Incoming", .09f, 650, 1500);
                danger = Cue("Last balloon", .32f, 510, -570);
                confirm = Cue("Elimination", .21f, 820, 2400);
            }
        }

        static AudioClip Cue(string name, float duration, float hz, float sweep, float noise = 0)
        {
            const int rate = 24000;
            var samples = new float[(int)(duration * rate)];
            var random = new System.Random(42);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float tone = Mathf.Sin(2 * Mathf.PI * t * (hz + .5f * sweep * t));
                float envelope = Mathf.Min(1, t * 1200) * Mathf.Pow(1 - t / duration, noise > 0 ? 5 : 2);
                samples[i] = envelope * Mathf.Lerp(tone, (float)random.NextDouble() * 2 - 1, noise);
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void Reset()
        {
            warnAfter = impactUntil = confirmUntil = 0;
            scraps.Clear();
            spatial.Stop();
            if (local) local.Stop();
        }

        public void Warn(Vector3 from)
        {
            if (Time.time < warnAfter || Time.time < impactUntil) return;
            incoming = from - controls.transform.position;
            warnAfter = Time.time + 1;
            local.PlayOneShot(warning, .18f);
        }

        public void Pop(Vector3 point, Vector3 from, int slot, bool player)
        {
            scraps.transform.position = point;
            scraps.GetComponent<ParticleSystemRenderer>().sharedMaterial = controls.view.balloons[slot].sharedMaterial;
            scraps.Emit(16);
            spatial.PlayOneShot(pop);
            if (!player) return;
            incoming = from - controls.transform.position;
            impactUntil = Time.time + .65f;
            if (controls.motor.balloons.Count == 1) local.PlayOneShot(danger, .35f);
            controls.orbit.HitPulse();
        }

        public void Elimination()
        {
            confirmUntil = Time.time + .65f;
            local.PlayOneShot(confirm, .3f);
        }

        public void Draw(float scale)
        {
            bool hit = Time.time < impactUntil;
            if (hit || Time.time < warnAfter - .65f)
            {
                float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(controls.orbit.lens.transform.forward,
                    Vector3.up), Vector3.ProjectOnPlane(incoming, Vector3.up), Vector3.up);
                var matrix = GUI.matrix;
                var center = new Vector2(Screen.width, Screen.height) * .5f;
                GUIUtility.RotateAroundPivot(angle, center);
                GUI.color = hit ? new Color(1, .22f, .12f) : Color.yellow;
                for (int i = 0; i < 5; i++)
                    GUI.DrawTexture(new Rect(center.x - (3 + 3*i)*scale, center.y - (94 - 2*i)*scale,
                        (6 + 6*i)*scale, 2.1f*scale), Texture2D.whiteTexture);
                GUI.matrix = matrix;
            }
            if (Time.time < confirmUntil || controls.motor.balloons.Count == 1)
            {
                bool outHit = Time.time < confirmUntil;
                GUI.color = outHit ? Color.yellow : new Color(1, .45f, .28f);
                banner ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
                banner.fontSize = Mathf.RoundToInt(14 * scale);
                GUI.Box(new Rect(Screen.width * .5f - 80*scale, Screen.height * .68f, 160*scale, 28*scale),
                    outHit ? "KNOCKOUT" : "LAST BALLOON", banner);
            }
        }
    }
}
