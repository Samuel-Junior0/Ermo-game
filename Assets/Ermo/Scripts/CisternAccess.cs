using System.Collections.Generic;
using UnityEngine;

namespace Ermo
{
    // A ground-level concrete cistern replaces the old elevated water boxes.
    // The authored "tampa" mesh keeps its own pivot: the lid turns -180° on
    // local X and ends up open above and behind the hatch.
    public sealed class CisternAccess : MonoBehaviour
    {
        public const float LidOpenAngle = -180f;
        public const float OpenDuration = 1.7f;
        public static readonly List<CisternAccess> Live = new List<CisternAccess>();

        public bool IsOpen => openAmount >= .999f;
        public bool IsOpening => opening;
        public Vector3 OpeningCenter { get; private set; }
        public Vector3 EntryPoint => OpeningCenter+Vector3.up*.18f;
        // The pose moves the feet, but only the camera is seen: aim the eye just
        // under the authored water surface so the scene cut happens in water.
        public Vector3 DeepPoint
        {
            get
            {
                float eye = wet ? Mathf.Max(waterSurfaceY-.05f,waterBottomY+.05f) : OpeningCenter.y-1.2f;
                return new Vector3(OpeningCenter.x,eye-1.65f,OpeningCenter.z);
            }
        }
        // Treading pose for ordinary water: the camera stays just above the
        // surface while the player decides when to climb back out.
        public Vector3 TreadPoint
        {
            get
            {
                float feet = wet ? waterSurfaceY-1.52f : OpeningCenter.y-1.2f;
                return new Vector3(OpeningCenter.x,feet,OpeningCenter.z);
            }
        }
        public bool HasWater => wet;
        public bool Special { get; private set; }
        public float WaterSurfaceY => waterSurfaceY;

        private Transform lid;
        private Quaternion lidBaseRotation;
        private Vector3 lidBasePosition;
        private bool wet;
        private float waterSurfaceY, waterBottomY;
        private Light glow;
        private AudioSource water;
        private AudioSource creak;
        private AudioSource music;
        private AudioClip creakClip, thudClip;
        private float openAmount, openElapsed;
        private bool opening;
        private float closeness, volume = .7f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => Live.Clear();

        private void OnEnable() { if (Application.isPlaying && !Live.Contains(this)) Live.Add(this); }
        private void OnDisable() => Live.Remove(this);

        public void Bind(Transform lidTransform, Vector3 openingCenter, bool hasWater, float waterSurface,
            float waterBottom, bool special, WorldSettings settings, Transform parent)
        {
            lid = lidTransform;
            lidBaseRotation = lid.localRotation;
            lidBasePosition = lid.localPosition;
            OpeningCenter = openingCenter;
            wet = hasWater;
            Special = special;
            waterSurfaceY = waterSurface;
            waterBottomY = waterBottom;
            volume = settings != null ? settings.audioVolume : .7f;

            if (settings != null && settings.waterfallClip != null)
            {
                var source = new GameObject("Water far below the hatch");
                source.transform.SetParent(parent,false);
                source.transform.position = wet
                    ? new Vector3(openingCenter.x,waterSurfaceY,openingCenter.z)
                    : openingCenter+Vector3.down*2.5f;
                water = source.AddComponent<AudioSource>();
                water.playOnAwake = false; water.loop = true; water.spatialBlend = 1;
                water.rolloffMode = AudioRolloffMode.Logarithmic;
                water.minDistance = 1.4f; water.maxDistance = 26f;
                water.dopplerLevel = 0; water.clip = settings.waterfallClip;
                water.volume = 0;
                var filter = source.AddComponent<AudioLowPassFilter>();
                // Only the passage keeps the hollow, heavily muffled water. An
                // ordinary cistern sounds like water in a concrete tank.
                filter.cutoffFrequency = special ? 620f : 2400f;
                if (Application.isPlaying) water.Play();
            }

            if (special)
            {
                // The Balneário leaks through the closed hatch: heavily
                // muffled, spatial, only audible in the last few metres.
                var musicObject = new GameObject("Balneário beyond the hatch");
                musicObject.transform.SetParent(parent,false);
                musicObject.transform.position = openingCenter;
                music = musicObject.AddComponent<AudioSource>();
                music.playOnAwake = false; music.loop = true; music.spatialBlend = 1;
                music.rolloffMode = AudioRolloffMode.Logarithmic;
                music.minDistance = .8f; music.maxDistance = 17f;
                music.dopplerLevel = 0;
                music.clip = Resources.Load<AudioClip>("Ermo/Audio/balneario");
                music.volume = 0;
                var filter = musicObject.AddComponent<AudioLowPassFilter>();
                filter.cutoffFrequency = 190f;
                filter.lowpassResonanceQ = .7f;
                if (Application.isPlaying && music.clip != null)
                {
                    music.time = music.clip.length*.37f;
                    music.Play();
                }
            }

            creak = gameObject.AddComponent<AudioSource>();
            creak.playOnAwake = false; creak.spatialBlend = .35f;
            creak.minDistance = 2f; creak.maxDistance = 18f;
            creakClip = Resources.Load<AudioClip>("Ermo/Audio/door_open");
            thudClip = Resources.Load<AudioClip>("Ermo/Audio/door_close");

            var lightObject = new GameObject("Sunlight from the cistern");
            lightObject.transform.SetParent(parent,false);
            lightObject.transform.position = openingCenter+Vector3.down*.25f;
            glow = lightObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = special ? new Color(.34f,.78f,1f) : new Color(1f,.93f,.78f);
            glow.range = special ? 9f : 7f; glow.intensity = 0; glow.shadows = LightShadows.None;
            glow.renderMode = LightRenderMode.ForcePixel;

            ApplyLidPose(0f, 0f, 0f);
        }

        public void Open()
        {
            if (opening || IsOpen) return;
            opening = true; openElapsed = 0f;
            if (creak != null && creakClip != null)
            {
                creak.pitch = .58f;
                creak.PlayOneShot(creakClip,.55f*volume);
            }
        }

        public float Closeness(Vector3 position)
        {
            float distance = Vector3.Distance(position,OpeningCenter);
            return Mathf.Clamp01(1f-Mathf.InverseLerp(2.2f,12f,distance));
        }

        public bool NearHatch(Vector3 position)
        {
            float horizontal = new Vector2(position.x-OpeningCenter.x,position.z-OpeningCenter.z).magnitude;
            return horizontal <= 2.8f && position.y >= transform.position.y-1.2f && position.y <= OpeningCenter.y+2.2f;
        }

        public void Tick(float dt, FirstPersonWalker player)
        {
            closeness = player != null ? Closeness(player.View.transform.position) : 0f;
            // No interaction prompt: the hatch yields on approach and the way
            // down is simply jumping through the opening.
            if (!opening && !IsOpen && closeness > .9f) Open();
            if (opening)
            {
                openElapsed += dt;
                float t = Mathf.Clamp01(openElapsed/OpenDuration);
                openAmount = t*t*(3-2*t);
                if (t >= 1f)
                {
                    opening = false;
                    if (creak != null && thudClip != null)
                    {
                        creak.pitch = .52f;
                        creak.PlayOneShot(thudClip,.35f*volume);
                    }
                }
            }

            float vibration = IsOpen || opening ? 0f : closeness;
            float shakeX = (Mathf.PerlinNoise(Time.time*5.1f,.37f)-.5f)*.42f*vibration;
            float shakeZ = (Mathf.PerlinNoise(1.73f,Time.time*4.3f)-.5f)*.26f*vibration;
            float shakeY = (Mathf.PerlinNoise(Time.time*6.7f,4.1f)-.5f)*.006f*vibration;
            ApplyLidPose(LidOpenAngle*openAmount,shakeX,shakeZ);
            if (lid != null) lid.localPosition = lidBasePosition+Vector3.up*shakeY;

            if (water != null)
            {
                if (closeness <= .001f)
                {
                    if (water.isPlaying) water.Pause();
                }
                else if (!water.isPlaying) water.Play();
                float target = Mathf.Lerp(.14f,.62f,closeness)*volume;
                if (Special) target = Mathf.Lerp(.18f,.85f,closeness)*volume;
                if (IsOpen) target *= 1.25f;
                water.volume = Mathf.MoveTowards(water.volume,target,dt*.9f);
                water.pitch = Mathf.MoveTowards(water.pitch,IsOpen?.88f:.94f,dt*.2f);
            }
            if (music != null)
            {
                if (closeness <= .001f)
                {
                    if (music.isPlaying) music.Pause();
                }
                else if (!music.isPlaying) music.Play();
                float target = closeness*closeness*.62f*volume;
                if (IsOpen) target *= 1.2f;
                music.volume = Mathf.MoveTowards(music.volume,target,dt*.55f);
            }
            if (glow != null)
            {
                // Muffled blue light leaks through the closed gaps before the
                // hatch opens; once open the shaft itself glows.
                float target = openAmount*(Special ? 3.1f : 2.1f);
                if (Special && !IsOpen) target += closeness*closeness*.55f;
                glow.intensity = Mathf.MoveTowards(glow.intensity,target,dt*2.2f);
            }
        }

        private void ApplyLidPose(float angle, float shakeX, float shakeZ)
        {
            if (lid == null) return;
            lid.localRotation = lidBaseRotation*Quaternion.Euler(angle+shakeX,0f,shakeZ);
        }
    }
}
