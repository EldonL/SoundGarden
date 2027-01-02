using System;
using SoundGarden.Managers;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SoundGarden.Controllers
{
    public class CornerStoneController : MonoBehaviour
    {
        public static event Action DrainThePotEvent;

        private void Update()
        {
            if (Keyboard.current?.aKey.wasPressedThisFrame == true)
                DrainThePot();
        }

        public void DrainThePot() => DrainThePotEvent?.Invoke();

        [SerializeField] private Transform _tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint;
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            GameManager.Instance.SpawnFoodItem(FoodId.Carrot,_tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint.position, _tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint.rotation);
            GameManager.Instance.SpawnFoodItem(FoodId.Pepper,_tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint.position, _tempSpawnPointShouldBeMovedToAShelfInsteadAtSomePoint.rotation);
        }

    }

}