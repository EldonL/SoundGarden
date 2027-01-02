using UnityEngine;
using SoundGarden.Interface;
namespace SoundGarden.Food
{
    public class FoodItem : MonoBehaviour, IObjectPool
    {
        private FoodId _foodIdType;
        public FoodId FoodIdType => _foodIdType; 
        private AudioClip _foodAudioClip;

        public AudioClip FoodAudioClip => _foodAudioClip;

        internal void Init(FoodId foodId, AudioClip audioClip)
        {
            _foodIdType = foodId;
            _foodAudioClip = audioClip;
        }

        public void AddToPool()
        {
            //logic to reset the food when added back to food
        }

    }

}