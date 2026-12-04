using UnityEngine;

namespace Audio.Systems
{
    public class BackgroundMusicSystem : Singleton<BackgroundMusicSystem>
    {
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _backgroundMusic;
        [SerializeField] private bool _playOnStart = true;

        public bool IsPlaying => _audioSource != null && _audioSource.isPlaying;
        public AudioClip CurrentClip => _audioSource != null ? _audioSource.clip : null;

        protected override void Awake()
        {
            base.Awake(); 

            if (Instance != this) return; 

            if (_audioSource == null)
                _audioSource = GetComponent<AudioSource>();

            _audioSource.loop = true;
            _audioSource.playOnAwake = false;
            _audioSource.ignoreListenerPause = true;
        }

        private void Start()
        {
            if (Instance != this) return;

            if (_playOnStart && _audioSource.clip == null)
                Switch(_backgroundMusic);
        }

       
        public void Switch(AudioClip clip)
        {
            if (clip == null) return;
            if (_audioSource.clip == clip && _audioSource.isPlaying) return;

            _audioSource.Stop();
            _audioSource.clip = clip;
            _audioSource.Play();
        }

     
        public void SwitchToDefault() => Switch(_backgroundMusic);

        public void Restart()
        {
            if (_audioSource.clip == null)
                _audioSource.clip = _backgroundMusic;

            _audioSource.Stop();
            _audioSource.time = 0f;
            _audioSource.Play();
        }

        public void Play()
        {
            if (_audioSource.clip == null)
                _audioSource.clip = _backgroundMusic;

            if (!_audioSource.isPlaying)
                _audioSource.Play();
        }

        public void Stop() => _audioSource.Stop();

        public void Pause() => _audioSource.Pause();

        public void Resume() => _audioSource.UnPause();

        public void SetVolume(float volume) => _audioSource.volume = Mathf.Clamp01(volume);
    }
}