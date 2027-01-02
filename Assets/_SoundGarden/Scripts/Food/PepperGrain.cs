using SoundGarden.Managers;
using UnityEngine;

namespace SoundGarden.Food
{
    public sealed class PepperGrain : FoodItem
    {
        [SerializeField, Min(0.1f)] private float _lifetime = 4f;

        private void OnEnable() => Invoke(nameof(ReturnToPool), _lifetime);

        private void OnDisable() => CancelInvoke(nameof(ReturnToPool));

        private void ReturnToPool() => ObjectPoolManager.Instance.AddToPool(gameObject);
    }
}
