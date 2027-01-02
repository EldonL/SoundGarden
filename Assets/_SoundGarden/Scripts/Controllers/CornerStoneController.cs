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
            GameManager.Instance.SpawnFoodItem(FoodId.Carrot,_tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint.position, _tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint.rotation);
            GameManager.Instance.SpawnFoodItem(FoodId.Pepper,_tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint.position, _tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint.rotation);
        }

    }

}