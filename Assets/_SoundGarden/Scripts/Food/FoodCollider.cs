using SoundGarden.Managers;
using UnityEngine;

namespace SoundGarden.Food
{
    [RequireComponent(typeof(SphereCollider))]
    public sealed class FoodCollider : MonoBehaviour
    {
        [SerializeField] private SoundManager _soundManager;

        private void OnTriggerEnter(Collider other)
        {
            if (isActiveAndEnabled && _soundManager != null && other.GetComponentInParent<FoodItem>() is FoodItem foodItem)
            {
                _soundManager.PlayFoodClip(foodItem);
                if (foodItem.FoodIdType != FoodId.Water)
                {
                    ObjectPoolManager.Instance.AddToPool(foodItem.gameObject);
                }
            }
        }
    }
}
