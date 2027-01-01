using UnityEngine;

namespace SoundGarden.Food
{
    public class FoodItem : MonoBehaviour
    {
        private FoodId _foodId;
        [SerializeField] private AudioSource _audioSource; 
        
        internal void Init(FoodId foodId)
        {
            _foodId = foodId; 
        }
    }

}