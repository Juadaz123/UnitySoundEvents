using UnityEngine;
using UnityEngine.Pool;

namespace AudioMP
{
    public class SFXPool : MonoBehaviour
    {
        [SerializeField]  private ObjectPool<AudioSource> _pool;

        public void Initialize()
        {
            _pool = new ObjectPool<AudioSource>(
                createFunc: CreateAudioSource,
                actionOnGet: OnTakeFromPool,
                actionOnRelease: OnReturnedToPool,
                actionOnDestroy: OnDestroyPoolObject,
                collectionCheck: false,
                defaultCapacity: 10,
                maxSize: 30
            );
        }

        private AudioSource CreateAudioSource()
        {
            GameObject sfxObj = new GameObject("SFX_Source");
            sfxObj.transform.SetParent(transform);
            AudioSource source = sfxObj.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        private void OnTakeFromPool(AudioSource source) => source.gameObject.SetActive(true);
        private void OnReturnedToPool(AudioSource source) => source.gameObject.SetActive(false);
        private void OnDestroyPoolObject(AudioSource source) => Destroy(source.gameObject);

        public AudioSource GetSource() => _pool.Get();
        public void ReleaseSource(AudioSource source) => _pool.Release(source);
    }
}