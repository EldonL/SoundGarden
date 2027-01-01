using UnityEngine;


namespace SoundGarden.Managers
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance; 
        [SerializeField] private FoodItemManagerSO _foodItemManagerSO; 
        public FoodItemManagerSO FoodItemManagerSO { get => _foodItemManagerSO; }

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
    }

}