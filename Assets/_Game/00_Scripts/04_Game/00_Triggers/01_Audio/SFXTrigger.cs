using Slafurry.Systems.Audio;
using UnityEngine;

public class SFXTrigger : BaseTrigger
{
    [Header("SFX Source")]
    [SerializeField] private GameObject sfxSource;

    [Header("Audio Data")]
    [SerializeField] private SFXReference sfx;

    private GameObject Source => sfxSource != null ? sfxSource : gameObject;
    public void PlaySfx()
    {
        if (!CanTrigger()) return;
        Audio.PlaySFX3D(sfx, Source.transform.position);
        AddTriggerCount();
    }

    public void StopSFX()
    {
        if (!CanTrigger()) return;
        Audio.StopSFX(sfx);
        AddTriggerCount();
    }

    public void StopAllSFX()
    {
        if (!CanTrigger()) return;
        Audio.StopSFX();
        AddTriggerCount();
    }
}