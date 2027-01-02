using SoundGarden.Managers;
using UnityEngine;

namespace SoundGarden.Food
{
    [DisallowMultipleComponent]
    public sealed class PepperShaker : MonoBehaviour
    {
        [SerializeField] private Vector3 _spoutOffset = new(0f, 0.118f, 0f);
        [SerializeField, Range(0f, 90f)] private float _maximumTiltFromDown = 40f;
        [SerializeField, Min(0.01f)] private float _shakeSpeed = 0.35f;
        [SerializeField, Min(0f)] private float _dispenseInterval = 0.18f;

        private Vector3 _lastSpoutPosition;
        private int _lastStrokeDirection;
        private float _nextDispenseTime;

        private void OnEnable()
        {
            _lastSpoutPosition = transform.TransformPoint(_spoutOffset);
            _lastStrokeDirection = 0;
            _nextDispenseTime = 0f;
        }

        private void LateUpdate()
        {
            Vector3 spout = transform.TransformPoint(_spoutOffset);
            Vector3 displacement = spout - _lastSpoutPosition;
            _lastSpoutPosition = spout;

            Vector3 direction = transform.up;
            if (Vector3.Dot(direction, Vector3.down) < Mathf.Cos(_maximumTiltFromDown * Mathf.Deg2Rad))
            {
                _lastStrokeDirection = 0;
                return;
            }

            float stroke = Vector3.Dot(displacement, direction);
            if (Time.deltaTime <= 0f || Mathf.Abs(stroke) < _shakeSpeed * Time.deltaTime)
                return;

            int strokeDirection = stroke > 0f ? 1 : -1;
            bool reversed = _lastStrokeDirection == -strokeDirection;
            _lastStrokeDirection = strokeDirection;
            if (!reversed || Time.time < _nextDispenseTime)
                return;

            _nextDispenseTime = Time.time + _dispenseInterval;
            for (int grain = -1; grain <= 1; grain++)
            {
                Vector3 position = spout + transform.right * (grain * 0.014f);
                var pepper = GameManager.Instance.SpawnFoodItem(FoodId.Pepper, position, Quaternion.identity);
                if (pepper.TryGetComponent(out Rigidbody body))
                    body.linearVelocity = direction * 0.45f + transform.right * (grain * 0.08f);
            }
        }
    }
}
