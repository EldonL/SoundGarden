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
            Instantiate(GameManager.Instance.GetFoodItemObject(FoodId.Carrot),_tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint.transform.position,_tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint.transform.rotation);
            Instantiate(GameManager.Instance.GetFoodItemObject(FoodId.Pepper),_tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint.transform.position,_tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint.transform.rotation);
        }

    }

}