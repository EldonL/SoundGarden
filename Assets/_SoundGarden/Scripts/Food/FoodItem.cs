using UnityEngine;

namespace SoundGarden.Food
{
    public class FoodItem : MonoBehaviour
    {
        private FoodId _foodId;
        private AudioClip _audioClip;

        public AudioClip AudioClip => _audioClip;

        internal void Init(FoodId foodId, AudioClip audioClip)
        {
            _foodId = foodId;
            _audioClip = audioClip;
        }

    }

}