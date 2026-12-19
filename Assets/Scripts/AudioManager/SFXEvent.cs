using UnityEngine;

namespace AudioMP
{
    [RequireComponent(typeof(AudioSource))]
    public class SFXEvent : MonoBehaviour
    {
        [SerializeField] private AudioEventSO _audioEvent;
        [SerializeField] private bool _playOnStart;

        private AudioSource _audioSource;

        public AudioEventSO AudioEvent
        {
            get => _audioEvent;
            set => _audioEvent = value;
        }

        public AudioSource Source => _audioSource != null ? _audioSource : (_audioSource = GetComponent<AudioSource>());

        private void Start()
        {
            if (_playOnStart) Play();
        }

        // Configures and plays the assigned AudioEventSO on the local AudioSource
        public void Play()
        {
            if (_audioEvent == null) return;

            float duration = _audioEvent.SetupSource(Source);
            if (duration > 0f) Source.Play();
        }

        public void Stop()
        {
            if (Source.isPlaying) Source.Stop();
        }
    }
}