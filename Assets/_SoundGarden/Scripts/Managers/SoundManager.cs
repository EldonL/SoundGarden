using System.Collections.Generic;
using SoundGarden.Controllers;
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
    private FoodItem _spawnedWater;
    private double _loopStartDspTime;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
    }

    private void OnEnable() => CornerStoneController.DrainThePotEvent += OnDrainThePot;

    private void OnDisable() => CornerStoneController.DrainThePotEvent -= OnDrainThePot;

    private void Start()
    {
        if (_spawnLocation == null)
            return;
        _spawnedWater = GameManager.Instance.SpawnFoodItem(FoodId.Water, _spawnLocation.position, _spawnLocation.rotation);
    }

    private void OnDrainThePot()
    {
        _audioSource.Stop();
        _audioSource.clip = null;
        _audioSource.loop = false;

        foreach (var source in _foodLoops.Values)
        {
            if (source == null || source == _audioSource)
                continue;

            source.Stop();
            Destroy(source);
        }

        _foodLoops.Clear();
        _loopStartDspTime = 0;

        if (_spawnedWater != null && ObjectPoolManager.Instance.AddToPool(_spawnedWater.gameObject))
            _spawnedWater = null;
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
