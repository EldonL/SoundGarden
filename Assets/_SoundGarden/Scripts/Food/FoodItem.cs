using UnityEngine;

namespace SoundGarden.Food
{
    public class FoodItem : MonoBehaviour
    {
        private FoodId _foodId;
        private AudioClip _foodAudioClip;

        public AudioClip FoodAudioClip => _foodAudioClip;

        internal void Init(FoodId foodId, AudioClip audioClip)
        {
            _foodId = foodId;
            _foodAudioClip = audioClip;
        }

    }

}