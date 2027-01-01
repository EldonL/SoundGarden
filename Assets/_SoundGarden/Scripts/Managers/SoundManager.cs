using System.Collections.Generic;
using SoundGarden.Food;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SoundManager : MonoBehaviour
{
    private readonly Dictionary<AudioClip, AudioSource> _foodLoops = new();
    private AudioSource _audioSource;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
    }

    internal void PlayFoodClip(FoodItem foodItem)
    {
        var clip = foodItem.FoodAudioClip;
        if (clip == null || _foodLoops.ContainsKey(clip))
            return;

        var source = _foodLoops.Count == 0 ? _audioSource : AddLoopSource();
        source.clip = clip;
        source.loop = true;
        source.Play();
        _foodLoops.Add(clip, source);
    }

    private AudioSource AddLoopSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.outputAudioMixerGroup = _audioSource.outputAudioMixerGroup;
        source.volume = _audioSource.volume;
        source.pitch = _audioSource.pitch;
        source.mute = _audioSource.mute;
        source.priority = _audioSource.priority;
        source.panStereo = _audioSource.panStereo;
        source.spatialBlend = _audioSource.spatialBlend;
        source.spatialize = _audioSource.spatialize;
        source.spatializePostEffects = _audioSource.spatializePostEffects;
        source.dopplerLevel = _audioSource.dopplerLevel;
        source.spread = _audioSource.spread;
        source.minDistance = _audioSource.minDistance;
        source.maxDistance = _audioSource.maxDistance;
        source.rolloffMode = _audioSource.rolloffMode;
        if (source.rolloffMode == AudioRolloffMode.Custom)
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, _audioSource.GetCustomCurve(AudioSourceCurveType.CustomRolloff));
        source.reverbZoneMix = _audioSource.reverbZoneMix;
        source.bypassEffects = _audioSource.bypassEffects;
        source.bypassListenerEffects = _audioSource.bypassListenerEffects;
        source.bypassReverbZones = _audioSource.bypassReverbZones;
        return source;
    }
}
