using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[CreateAssetMenu(menuName = "SoundGarden/FoodItemManagerSO", fileName = "FoodItemManagerSO")]
public class FoodItemManagerSO : ScriptableObject
{
    [SerializeField] private List<FoodItemSO> _foodItems;
    public List<FoodItemSO> FoodItems { get => _foodItems; }

}
