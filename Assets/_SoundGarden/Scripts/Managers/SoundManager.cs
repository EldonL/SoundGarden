using System.Collections.Generic;
using SoundGarden.Food;
using SoundGarden.Managers;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SoundManager : MonoBehaviour
{
    private readonly Dictionary<AudioClip, AudioSource> _foodLoops = new();
    private const double ScheduleLeadSeconds = 0.1;
    [SerializeField] private Transform _spawnLocation;
    private AudioSource _audioSource;
    private double _loopStartDspTime;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        if (_spawnLocation == null)
            return;

        var waterFoodItem = GameManager.Instance.GetFoodItemObject(FoodId.Water);
        var waterAudioClip = GameManager.Instance.GetFoodItemAudioClip(FoodId.Water);
        var spawnedWater = Instantiate(waterFoodItem, _spawnLocation.position, _spawnLocation.rotation, _spawnLocation);
        spawnedWater.Init(FoodId.Water, waterAudioClip);
    }

    internal void PlayFoodClip(FoodItem foodItem)
    {
        var clip = foodItem.FoodAudioClip;
        if (clip == null || clip.samples == 0 || _foodLoops.ContainsKey(clip))
            return;

        if (clip.loadState == AudioDataLoadState.Unloaded && !clip.LoadAudioData())
            return;

        var source = _foodLoops.Count == 0 ? _audioSource : AddLoopSource();
        source.clip = clip;
        source.loop = true;
        // Calculate the layer's phase at the scheduled start, rather than at the trigger time.
        double startDspTime = AudioSettings.dspTime + ScheduleLeadSeconds;
        if (_foodLoops.Count == 0)
            _loopStartDspTime = startDspTime;

        double elapsed = startDspTime - _loopStartDspTime;
        source.timeSamples = (int)(elapsed * source.pitch * clip.frequency % clip.samples);
        source.PlayScheduled(startDspTime);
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
