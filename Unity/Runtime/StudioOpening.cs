using System;
using UnityEngine;
using UnityEngine.Events;

namespace MasaChanStudio
{
    /// <summary>
    /// The opening of Masa-chan Studio: the mark, the name and "Powered by STYLY". It lasts <see cref="Length"/> seconds.
    /// Either let it play by itself, with <see cref="playOnStart"/> or <see cref="Play"/>, or call <see cref="Evaluate"/> every
    /// frame with the time of a clock of your own, for example one that several headsets share. The picture depends on nothing
    /// but that time, so every headset draws the same.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Masa-chan Studio/Studio Opening")]
    public sealed class StudioOpening : MonoBehaviour
    {
        const string Name = "Masa-chan Studio";
        const float NameWidth = 1.16f; // metres

        /// <summary>Seconds.</summary>
        public const double Length = OpeningTiming.Seconds;
        /// <summary>Metres from the eyes for which everything is designed.</summary>
        public const float Distance = 2.4f;

        static readonly int IdTime = Shader.PropertyToID("_OpeningTime"), IdLight = Shader.PropertyToID("_OpeningLight"), IdLogo = Shader.PropertyToID("_LogoState");

        [Tooltip("Plays as soon as the scene starts. Switch it off to call Play() or Evaluate() yourself.")]
        [SerializeField] bool playOnStart = true;
        [Tooltip("Play() puts the opening 2.4 m in front of the main camera. Otherwise it stays where it is.")]
        [SerializeField] bool placeInFrontOfCamera = true;
        [Tooltip("Called when Play() has reached the end.")]
        [SerializeField] UnityEvent finished = new();
        [SerializeField, HideInInspector] AudioClip sound;
        [SerializeField, HideInInspector] Material markCurve, markCircles, type, code, logo;

        MaterialPropertyBlock _block;
        GameObject _content;
        StudioMark _mark;
        TitleCode _code;
        TitleLine _name, _powered;
        MeshRenderer _logo;
        Mesh _logoMesh;
        AudioSource _audio;
        double _start = double.NaN;
        int _framesToSound = -1;

        /// <summary>For a clock of your own: begins together with the picture. Play() plays it by itself.</summary>
        public AudioClip Sound => sound;
        public UnityEvent Finished => finished;
        public bool PlayOnStart { get => playOnStart; set => playOnStart = value; }

        /// <summary>Whether something is to be seen now.</summary>
        public bool Visible => _content != null && _content.activeSelf;

        /// <summary>How dark the surroundings should be, 0..1. The opening does not touch them: darken the room or the passthrough with it.</summary>
        public float Darkness { get; private set; }

        /// <summary>Brightness of everything, 1 as designed.</summary>
        public float Light { get; set; } = 1f;

        void Start()
        {
            if (playOnStart) Play();
        }

        /// <summary>Plays picture and sound once, from the beginning.</summary>
        public void Play()
        {
            var viewer = Camera.main;
            if (placeInFrontOfCamera && viewer != null) PlaceInFrontOf(viewer.transform.position, viewer.transform.forward);
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
                _audio.clip = sound;
            }
            else _audio.Stop();
            Evaluate(0.0);
            _start = double.NaN;
            _framesToSound = 2; // the first picture may take long, and the sound would not wait for it
        }

        /// <summary>Ends what Play() began.</summary>
        public void Stop()
        {
            _start = double.NaN;
            _framesToSound = -1;
            if (_audio != null) _audio.Stop();
            Evaluate(-1.0);
        }

        void LateUpdate()
        {
            double now = Time.unscaledTimeAsDouble;
            if (_framesToSound >= 0 && _framesToSound-- == 0)
            {
                _audio.Play();
                _start = now;
            }
            if (double.IsNaN(_start)) return;
            double seconds = now - _start;
            if (_audio.isPlaying)
            {
                // The clock of the frames is smooth, the one of the sound is right. After a hitch or a pause the picture follows the sound.
                double heard = (double)_audio.timeSamples / sound.frequency;
                if (Math.Abs(heard - seconds) > 0.05) _start = now - (seconds = heard);
            }
            Evaluate(seconds);
            if (seconds < Length) return;
            _start = double.NaN;
            finished.Invoke();
        }

        /// <summary>Stands upright at the height of the eyes, straight ahead.</summary>
        public void PlaceInFrontOf(Vector3 eye, Vector3 forward)
        {
            forward = Vector3.ProjectOnPlane(forward, Vector3.up);
            forward = forward.sqrMagnitude < 1e-6f ? Vector3.forward : forward.normalized;
            transform.SetPositionAndRotation(eye + forward * Distance + Vector3.down * 0.02f, Quaternion.LookRotation(forward));
        }

        /// <summary>Creates everything that is drawn. Evaluate does it when needed; call it earlier to avoid a hitch.</summary>
        public void Prepare()
        {
            if (_content != null) return;
            _block = new MaterialPropertyBlock();
            _content = new GameObject("Content") { hideFlags = HideFlags.DontSave, layer = gameObject.layer };
            _content.transform.SetParent(transform, false);
            var parent = _content.transform;
            _mark = new StudioMark();
            _mark.Show(parent, markCurve, markCircles);
            _code = new TitleCode(parent, StudioMark.Code, code, new Vector3(0f, -0.33f, 0f), 0.032f);
            _name = new TitleLine(parent, "Name", Name, type, new Vector3(0f, -0.38f, 0f), NameWidth);
            _powered = new TitleLine(parent, "Powered by", "Powered by", type, new Vector3(0f, 0.13f, 0f), 0.42f);
            _logoMesh = OpeningMesh.Quads(1);
            _logo = OpeningMesh.CreateRenderer(parent, "STYLY", _logoMesh, logo);
            _logo.sortingOrder = 20;
            _content.SetActive(false);
        }

        /// <summary>Draws one moment.</summary>
        /// <param name="seconds">Since the opening began. Before 0 and from <see cref="Length"/> on there is nothing to be seen.</param>
        public void Evaluate(double seconds)
        {
            bool visible = seconds >= 0.0 && seconds < Length;
            if (visible) Prepare();
            if (visible != Visible) _content.SetActive(visible);
            if (!visible)
            {
                Darkness = 0f;
                return;
            }

            float bar = (float)(seconds / OpeningTiming.SecondsPerBar);
            Shader.SetGlobalVector(IdTime, new Vector4((float)seconds, bar * OpeningTiming.BeatsPerBar, bar, 0f));
            Shader.SetGlobalFloat(IdLight, Light);
            Darkness = OpeningTiming.Ramp(bar, 0f, OpeningTiming.LightsDown) * (1f - OpeningTiming.Ramp(bar, OpeningTiming.LightsUp, OpeningTiming.Bars - 0.05f));

            _mark.Evaluate(bar);
            _code.Draw(Mathf.Clamp01((bar - 0.5f) / 0.75f), 1f - Mathf.Clamp01((bar - OpeningTiming.Name + 0.25f) / 0.2f)); // makes room for the name
            _name.Draw(bar, OpeningTiming.LetterStart, OpeningTiming.Leave);
            _powered.Draw(bar, i => OpeningTiming.Powered + i / 40f, OpeningTiming.PoweredLeaves, 0.8f, 0.2f);

            float seen = Mathf.Clamp01((bar - OpeningTiming.Logo) / 0.35f), gone = Mathf.Clamp01((bar - OpeningTiming.PoweredLeaves - 0.1f) / 0.35f);
            _logo.enabled = seen > gone;
            _block.SetVector(IdLogo, new Vector4(gone, seen, StylyLogo.Width, StylyLogo.Height));
            _logo.SetPropertyBlock(_block);
        }

        /// <summary>Frees everything that was created. Evaluate creates it again.</summary>
        public void Release()
        {
            if (_content == null) return;
            _mark.Release();
            _code.Release();
            _name.Release();
            _powered.Release();
            OpeningMesh.Release(_logoMesh);
            OpeningMesh.Release(_content);
            _content = null;
        }

        void OnDestroy() => Release();
    }
}
