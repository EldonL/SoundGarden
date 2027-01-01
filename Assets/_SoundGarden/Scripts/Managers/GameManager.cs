using SoundGarden.Food;
using UnityEngine;


namespace SoundGarden.Managers
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance; 
        [SerializeField] private FoodItemManagerSO _foodItemManagerSO; 

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this.gameObject);
            }
            else
            {
                Instance = this;
            }
        }

        internal FoodItem GetFoodItemObject(FoodId foodId)
        {
            var result = _foodItemManagerSO.FoodItems.Find(foodItem => foodItem._FoodIdEnum == foodId);
            return result.FoodPrefab;
        }

        internal AudioClip GetFoodItemAudioClip(FoodId foodId)
        {
            var result = _foodItemManagerSO.FoodItems.Find(foodItem => foodItem._FoodIdEnum == foodId);
            return result.FoodAudioClip;
        }
    }

}