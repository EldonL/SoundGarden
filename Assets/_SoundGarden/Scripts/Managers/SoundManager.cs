using SoundGarden.Food;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SoundManager : MonoBehaviour
{
    private AudioSource _audioSource;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
    }

    internal void PlayFoodClip(FoodItem foodItem)
    {
        _audioSource.PlayOneShot(foodItem.FoodAudioClip);
    }
}
