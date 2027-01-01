using SoundGarden.Managers;
using UnityEngine;

namespace SoundGarden.Controllers
{
    public class CornerStoneController : MonoBehaviour
    {
        [SerializeField] private Transform _tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint;
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            var carrotFoodItem = GameManager.Instance.GetFoodItemObject(FoodId.Carrot);
            var carrotAudioClip = GameManager.Instance.GetFoodItemAudioClip(FoodId.Carrot);
            var spawnedCarrot = Instantiate(carrotFoodItem, _tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint.position, _tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint.rotation);
            spawnedCarrot.Init(FoodId.Carrot, carrotAudioClip);

            var pepperFoodItem = GameManager.Instance.GetFoodItemObject(FoodId.Pepper);
            var pepperAudioClip = GameManager.Instance.GetFoodItemAudioClip(FoodId.Pepper);
            var spawnedPepper = Instantiate(pepperFoodItem, _tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint.position, _tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint.rotation);
            spawnedPepper.Init(FoodId.Pepper, pepperAudioClip);
        }

    }

}