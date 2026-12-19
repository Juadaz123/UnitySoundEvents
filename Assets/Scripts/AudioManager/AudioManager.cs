using System.Collections;
using UnityEngine;

namespace AudioMP
{
    [RequireComponent(typeof(SFXPool))]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance;
        
        private AudioSource _musicSource;
        private SFXPool _sfxPool;

        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject); 
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            InitializeAudioSystem();
        }

        private void InitializeAudioSystem()
        {
            GameObject musicObj = new GameObject("Music_Source");
            musicObj.transform.SetParent(transform);
            _musicSource = musicObj.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;

            _sfxPool = GetComponent<SFXPool>();
            _sfxPool.Initialize();
        }

        public void PlaySFX(AudioEventSO audioEvent)
        {
            // Comprobamos que el evento exista y que contenga al menos un clip
            if (audioEvent == null || audioEvent.audioClips == null || audioEvent.audioClips.Length == 0)
            {
                Debug.LogWarning("Intento de reproducir un AudioEventSO nulo o vacío.");
                return;
            }

            AudioSource source = _sfxPool.GetSource();
            
            // Configuramos la fuente y guardamos cuánto dura el clip escogido al azar
            float duration = audioEvent.SetupSource(source);
            
            // Si la duración es válida, reproducimos y programamos su devolución al Pool
            if (duration > 0f)
            {
                source.Play();
                StartCoroutine(ReturnToPoolAfterDelay(source, duration));
            }
            else
            {
                // Si hubo un error y la duración es 0, lo devolvemos inmediatamente
                _sfxPool.ReleaseSource(source);
            }
        }

        public void PlayMusic(AudioEventSO audioEvent)
        {
            if (audioEvent == null || audioEvent.audioClips == null || audioEvent.audioClips.Length == 0) return;

            audioEvent.SetupSource(_musicSource);
            _musicSource.Play();
        }

        public void StopMusic()
        {
            if (_musicSource.isPlaying)
            {
                _musicSource.Stop(); 
            }
        }

        private IEnumerator ReturnToPoolAfterDelay(AudioSource source, float delay)
        {
            yield return new WaitForSeconds(delay);
            _sfxPool.ReleaseSource(source);
        }
    }
}