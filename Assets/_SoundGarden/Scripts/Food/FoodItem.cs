using UnityEngine;

namespace SoundGarden.Food
{
    public class FoodItem : MonoBehaviour
    {
        private FoodId _foodId;
       
        internal void Init(FoodId foodId)
        {
            _foodId = foodId; 
        }
    }

}