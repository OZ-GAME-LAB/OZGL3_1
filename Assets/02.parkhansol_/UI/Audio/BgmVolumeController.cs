using OZ.UI.Contracts;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class BgmVolumeController : MonoBehaviour
{
    [SerializeField] private AudioClip titleClip;
    [SerializeField] private AudioClip gameClip;
    private AudioSource _source;
    public static BgmVolumeController Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
        _source = GetComponent<AudioSource>();
        if (titleClip == null) titleClip = _source.clip;
        _source.loop = true;
    }

    private void OnEnable()
    {
        UISettings.Changed += ApplyVolume;
        ApplyVolume();
    }

    private void OnDisable()
    {
        UISettings.Changed -= ApplyVolume;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void PlayTitle() => PlayClip(titleClip);

    public void PlayGame() => PlayClip(gameClip);

    private void PlayClip(AudioClip clip)
    {
        if (clip == null)
        {
            Debug.LogWarning("BGM AudioClip이 연결되지 않았습니다.", this);
            return;
        }
        if (_source.clip == clip && _source.isPlaying) return;
        _source.Stop();
        _source.clip = clip;
        _source.loop = true;
        _source.Play();
    }

    private void ApplyVolume()
    {
        _source.volume = UISettings.BgmVolume;
    }
}
