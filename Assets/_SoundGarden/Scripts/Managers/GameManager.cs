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

        internal FoodItem SpawnFoodItem(FoodId foodId, Vector3 spawnPosition, Quaternion spawnRotation)
        {
            var foodItem = GetFoodItemObject(foodId);
            var foodAudioClip = GetFoodItemAudioClip(foodId);
            var pool = ObjectPoolManager.Instance;
            var spawnedFoodItem = pool.RemoveFromPool(foodItem.gameObject, spawnPosition, spawnRotation).GetComponent<FoodItem>();
            spawnedFoodItem.Init(foodId, foodAudioClip);
            return spawnedFoodItem;
        }

        private FoodItem GetFoodItemObject(FoodId foodId)
        {
            var result = _foodItemManagerSO.FoodItems.Find(foodItem => foodItem._FoodIdEnum == foodId);
            return result.FoodPrefab;
        }

        private AudioClip GetFoodItemAudioClip(FoodId foodId)
        {
            var result = _foodItemManagerSO.FoodItems.Find(foodItem => foodItem._FoodIdEnum == foodId);
            return result.FoodAudioClip;
        }


    }

}