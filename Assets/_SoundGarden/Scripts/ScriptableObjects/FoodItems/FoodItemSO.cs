using UnityEngine;
using SoundGarden.Food;

[CreateAssetMenu(menuName = "SoundGarden/FoodItemSO", fileName = "FoodItemSO")]
public class FoodItemSO : ScriptableObject
{
    [SerializeField] private FoodId _foodIdEnum;
    public FoodId _FoodIdEnum { get => _foodIdEnum; }
    [SerializeField] private FoodItem _foodPrefab;
    public FoodItem FoodPrefab { get => _foodPrefab; }
    [SerializeField] private AudioClip _foodAudioClip; 
    public AudioClip FoodAudioClip { get => _foodAudioClip; }

}
