using UnityEngine;

namespace NU36
{
    /// <summary>
    /// Lab 11 (Kokpit): the music of the level, with its own volume in the settings (<see cref="OyunAyarlari.MuzikSesi"/>),
    /// apart from the effects. It goes on while the game is paused, so the volume can be judged in the settings page.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class Muzik : MonoBehaviour
    {
        [SerializeField] AudioClip parca;
        [Tooltip("Volume at 100 % music: below the effects, the engine and the guns stay audible.")]
        [SerializeField, Range(0f, 1f)] float taban = 0.3f;
        [SerializeField, Min(0f)] float acilisSuresi = 3f;

        AudioSource kaynak;
        float gecen;

        public AudioSource Kaynak => kaynak;
        public AudioClip Parca => parca;
        public float Taban => taban;

        void Awake()
        {
            kaynak = GetComponent<AudioSource>();
            kaynak.clip = parca;
            kaynak.loop = true;
            kaynak.playOnAwake = false;
            kaynak.spatialBlend = 0f;
            kaynak.priority = 0;
            kaynak.ignoreListenerPause = true;
            kaynak.volume = 0f;
            // The stored master volume; otherwise only applied by the main menu (the level can be started directly).
            AudioListener.volume = OyunAyarlari.Ses;
        }

        void Start()
        {
            if (parca != null) kaynak.Play();
        }

        void Update()
        {
            gecen += Time.unscaledDeltaTime;
            float acilis = acilisSuresi > 0f ? Mathf.Clamp01(gecen / acilisSuresi) : 1f;
            kaynak.volume = taban * OyunAyarlari.MuzikSesi * acilis;
        }
    }
}
