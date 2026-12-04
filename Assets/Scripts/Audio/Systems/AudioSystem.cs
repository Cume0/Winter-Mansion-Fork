using UnityEngine;

/// <summary>
/// Точка входа для проигрывания звуков: AudioSystem.Instance.PlaySound("id").
/// Раньше получался через Zenject [Inject], теперь — Singleton.
/// </summary>
public class AudioSystem : Singleton<AudioSystem>
{
    [SerializeField] private SoundSystem _soundSystem;

    protected override void Awake()
    {
        base.Awake();

        if (_soundSystem == null)
            _soundSystem = GetComponentInChildren<SoundSystem>();

        if (_soundSystem == null)
            Debug.LogError("AudioSystem: SoundSystem is not assigned.", this);
    }

    public void PlaySound(string id)
    {
        if (_soundSystem == null) return;

        _soundSystem.Play(id);
    }
}
