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
        public Vector3 DeepPoint => OpeningCenter+Vector3.down*13f;

        private Transform lid;
        private Quaternion lidBaseRotation;
        private Vector3 lidBasePosition;
        private GameObject portal;
        private Material portalMaterial;
        private Light glow;
        private AudioSource water;
        private AudioSource creak;
        private AudioClip creakClip, thudClip;
        private float openAmount, openElapsed;
        private bool opening;
        private float closeness, volume = .7f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => Live.Clear();

        private void OnEnable() { if (Application.isPlaying && !Live.Contains(this)) Live.Add(this); }
        private void OnDisable() => Live.Remove(this);
        private void OnDestroy()
        {
            if (portalMaterial == null) return;
            if (Application.isPlaying) Destroy(portalMaterial); else DestroyImmediate(portalMaterial);
        }

        public void Bind(Transform lidTransform, GameObject portalSurface, Material depthMaterial,
            Vector3 openingCenter, WorldSettings settings, Transform parent)
        {
            lid = lidTransform;
            lidBaseRotation = lid.localRotation;
            lidBasePosition = lid.localPosition;
            portal = portalSurface;
            portalMaterial = depthMaterial;
            OpeningCenter = openingCenter;
            volume = settings != null ? settings.audioVolume : .7f;
            if (portal != null) portal.SetActive(false);

            if (settings != null && settings.waterfallClip != null)
            {
                var source = new GameObject("Water far below the hatch");
                source.transform.SetParent(parent,false);
                source.transform.position = openingCenter+Vector3.down*2.5f;
                water = source.AddComponent<AudioSource>();
                water.playOnAwake = false; water.loop = true; water.spatialBlend = 1;
                water.rolloffMode = AudioRolloffMode.Logarithmic;
                water.minDistance = 1.4f; water.maxDistance = 26f;
                water.dopplerLevel = 0; water.clip = settings.waterfallClip;
                water.volume = 0;
                var filter = source.AddComponent<AudioLowPassFilter>();
                filter.cutoffFrequency = 620f;
                if (Application.isPlaying) water.Play();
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
            glow.type = LightType.Point; glow.color = new Color(1f,.93f,.78f);
            glow.range = 7f; glow.intensity = 0; glow.shadows = LightShadows.None;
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

            // The closed lid and the portal share the same authored geometry;
            // show the shaft only once the lid has visibly lifted away.
            if (portal != null)
            {
                bool visible = openAmount > .12f;
                if (portal.activeSelf != visible) portal.SetActive(visible);
            }

            if (water != null)
            {
                if (closeness <= .001f)
                {
                    if (water.isPlaying) water.Pause();
                }
                else if (!water.isPlaying) water.Play();
                float target = Mathf.Lerp(.18f,.85f,closeness)*volume;
                if (IsOpen) target *= 1.25f;
                water.volume = Mathf.MoveTowards(water.volume,target,dt*.9f);
                water.pitch = Mathf.MoveTowards(water.pitch,IsOpen?.88f:.94f,dt*.2f);
            }
            if (glow != null) glow.intensity = Mathf.MoveTowards(glow.intensity,openAmount*2.1f,dt*2.2f);
        }

        private void ApplyLidPose(float angle, float shakeX, float shakeZ)
        {
            if (lid == null) return;
            lid.localRotation = lidBaseRotation*Quaternion.Euler(angle+shakeX,0f,shakeZ);
        }
    }
}
