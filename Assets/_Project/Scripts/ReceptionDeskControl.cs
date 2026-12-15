using UnityEngine;

namespace Motel
{
    // One target per physical control. Every instance belongs to this scene and this shift.
    [DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
    public sealed class ReceptionDeskControl : MonoBehaviour
    {
        public enum Device { Bell, Lamp, Fan, Computer }
        [SerializeField] private Device device;
        [SerializeField] private Transform button, blades;
        [SerializeField] private Light lamp;
        [SerializeField] private Renderer display, indicator;
        [UnityEngine.Serialization.FormerlySerializedAs("towerIndicator")]
        [SerializeField] private Renderer secondaryIndicator;
        private Material secondaryLit;
        [SerializeField] private Material lit, dark;
        private AudioSource sound;
        private AudioClip clip;
        private Vector3 rest;
        private float cooldown;
        private bool suspended;
        public Device Kind => device;
        public bool On { get; private set; }
        public bool Available => cooldown <= 0;
        public float Speed { get; private set; }
        public string Prompt => device switch
        {
            Device.Bell => "E – Позвонить",
            Device.Lamp => On ? "E – Выключить лампу" : "E – Включить лампу",
            Device.Fan => On ? "E – Выключить вентилятор" : "E – Включить вентилятор",
            _ => On ? "E – Выключить компьютер" : "E – Включить компьютер"
        };

        public void Configure(Device kind, Transform press, Transform rotor = null, Light spot = null,
            Renderer bulb = null, Material unlit = null, Renderer crt = null, Renderer secondary = null)
        {
            device = kind;
            button = press;
            blades = rotor;
            lamp = spot;
            display = crt;
            indicator = bulb;
            secondaryIndicator = secondary;
            lit = bulb == null ? null : bulb.sharedMaterial;
            dark = unlit;
            var source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.loop = device == Device.Fan;
            source.minDistance = .7f;
            source.maxDistance = device == Device.Bell ? 7f : 4.5f;
        }

        private void Awake()
        {
            rest = button.localPosition;
            sound = GetComponent<AudioSource>();
            if (secondaryIndicator != null) secondaryLit = secondaryIndicator.sharedMaterial;
            SetPower(device == Device.Lamp || device == Device.Computer);
        }

        private void SetPower(bool on)
        {
            On = on;
            if (indicator != null) indicator.sharedMaterial = on ? lit : dark;
            if (secondaryIndicator != null) secondaryIndicator.sharedMaterial = on ? secondaryLit : dark;
            if (display != null) display.enabled = on; // Key pickup still updates the hidden CRT material.
            if (lamp != null) lamp.enabled = on;
            if (device == Device.Lamp) button.localRotation = Quaternion.Euler(on ? 13 : -13,0,0);
            if (device == Device.Fan) button.localPosition = rest - (on ? Vector3.up*.005f : Vector3.zero);
        }

        public void Interact()
        {
            if (!Available || Time.timeScale == 0) return;
            if (device != Device.Bell) SetPower(!On);
            cooldown = device == Device.Bell ? .24f : .12f;
            if (clip == null) sound.clip = clip = MakeSound(device);
            if (device == Device.Fan)
            {
                if (On && !sound.isPlaying) { sound.volume = 0; sound.Play(); }
                return;
            }
            sound.volume = device == Device.Bell ? .58f : .25f;
            sound.Play();
        }

        private void Update()
        {
            if (suspended != (Time.timeScale == 0))
            {
                suspended = !suspended;
                if (suspended) sound.Pause(); else sound.UnPause();
            }
            if (suspended) return;
            if (cooldown > 0)
            {
                cooldown = Mathf.Max(0, cooldown-Time.deltaTime);
                if (device == Device.Bell || device == Device.Computer)
                {
                    float t = cooldown / (device == Device.Bell ? .24f : .12f);
                    var stroke = device == Device.Bell ? Vector3.down*.011f : Vector3.forward*.005f;
                    button.localPosition = rest + stroke * Mathf.Sin(Mathf.PI * t*t);
                }
            }
            if (device != Device.Fan || (!On && Speed == 0)) return;
            Speed = Mathf.MoveTowards(Speed, On ? 1 : 0, Time.deltaTime * (On ? 1.15f : .63f));
            blades.Rotate(0,0,-Speed*900*Time.deltaTime,Space.Self);
            sound.volume = Speed * .2f;
            sound.pitch = .63f + Speed*.37f;
            if (Speed == 0) sound.Stop();
        }

        // A struck bell, a switch click and a periodic motor loop. No external samples.
        private static AudioClip MakeSound(Device kind)
        {
            const int rate = 22050;
            bool fan = kind == Device.Fan, bell = kind == Device.Bell;
            var samples = new float[fan ? rate : bell ? rate*3/2 : rate/14];
            var random = new System.Random(153);
            float breeze = 0;
            for (int i=0; i<samples.Length; ++i)
            {
                float t = (float)i/rate, a = 2*Mathf.PI*t;
                float noise = (float)random.NextDouble()*2-1;
                if (fan)
                {
                    breeze = .88f*breeze + .12f*noise;
                    float air = Mathf.Min(1, Mathf.Min(t,1-t)*80);
                    samples[i] = .25f*Mathf.Sin(71*a)+.11f*Mathf.Sin(142*a)+.06f*Mathf.Sin(247*a)+.55f*breeze*air;
                }
                else if (bell)
                {
                    samples[i] = .46f*Mathf.Sin(1468*a)*Mathf.Exp(-3.9f*t)
                        + .23f*Mathf.Sin(1473*a)*Mathf.Exp(-5*t) + .21f*Mathf.Sin(3271*a)*Mathf.Exp(-7*t)
                        + .09f*noise*Mathf.Exp(-210*t);
                }
                else samples[i] = (.51f*noise+.34f*Mathf.Sin(886*a))*Mathf.Exp(-118*t)
                                    + .29f*noise*Mathf.Exp(-230*Mathf.Abs(t-.019f));
            }
            var result = AudioClip.Create("Reception "+kind, samples.Length, 1, rate, false);
            result.SetData(samples,0);
            return result;
        }

        private void OnDestroy() { if (clip != null) Destroy(clip); }
    }
}
