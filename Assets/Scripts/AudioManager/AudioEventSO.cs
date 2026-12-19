using UnityEngine;
using UnityEngine.Audio;

namespace AudioMP
{
    [CreateAssetMenu(fileName = "new Audio", menuName = "AudioController/Audio Event", order = 0)]
    public class AudioEventSO : ScriptableObject
    {
        [Header("Audio Settings")]
        public AudioClip[] audioClips;

        [Header("Volume Settings")]
        public bool randomizeVolume = false;
        [HideInInspector] [Range(0f, 1f)] public float volumen = 1f;
        [HideInInspector] [Range(0f, 1f)] public float minVolume = 0.8f;
        [HideInInspector] [Range(0f, 1f)] public float maxVolume = 1f;

        [Header("Pitch Settings")]
        public bool randomizePitch = false;
        [HideInInspector] [Range(0.1f, 3f)] public float pitch = 1f;
        [HideInInspector] [Range(0.1f, 3f)] public float minPitch = 0.8f;
        [HideInInspector] [Range(0.1f, 3f)] public float maxPitch = 1.2f;

        [Header("Mixer Settings")]
        public AudioMixerGroup mixerGroup;

        // Configures the target AudioSource with a random clip, volume, and pitch
        public float SetupSource(AudioSource source)
        {
            if (audioClips == null || audioClips.Length == 0)
            {
                Debug.LogWarning($"AudioEventSO '{name}' has no AudioClips assigned.");
                return 0f;
            }

            AudioClip selectedClip = audioClips[Random.Range(0, audioClips.Length)];
            if (selectedClip == null)
            {
                Debug.LogWarning($"AudioEventSO '{name}' selected a null AudioClip.");
                return 0f;
            }

            source.clip = selectedClip;
            source.volume = randomizeVolume ? Random.Range(minVolume, maxVolume) : volumen;
            source.pitch = randomizePitch ? Random.Range(minPitch, maxPitch) : pitch;
            source.outputAudioMixerGroup = mixerGroup;

            return selectedClip.length;
        }
    }
}