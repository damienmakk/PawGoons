using System.Collections;
using UnityEngine;

namespace Pawgoons.Pet
{
    public class PetAnimationController : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [Tooltip("Transform to squash/bounce in fallback mode. Defaults to this object.")]
        [SerializeField] Transform visualRoot;
        [SerializeField] string eatTrigger = "Eat";
        [SerializeField] string happyTrigger = "Happy";

        Vector3 _baseScale;
        Coroutine _bounce;

        void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (visualRoot == null) visualRoot = transform;
            _baseScale = visualRoot.localScale;
        }

        void OnDisable()
        {
            _bounce = null;
            if (visualRoot != null) visualRoot.localScale = _baseScale;
        }

        public void PlayEat()
        {
            if (!TryTrigger(eatTrigger)) Bounce();
        }

        public void PlayHappy()
        {
            if (!TryTrigger(happyTrigger)) Bounce();
        }

        bool TryTrigger(string triggerName)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return false;
            if (string.IsNullOrEmpty(triggerName)) return false;

            foreach (var p in animator.parameters)
            {
                if (p.type == AnimatorControllerParameterType.Trigger && p.name == triggerName)
                {
                    animator.SetTrigger(triggerName);
                    return true;
                }
            }
            return false;
        }

        void Bounce()
        {
            if (!isActiveAndEnabled) return;
            if (_bounce != null) StopCoroutine(_bounce);
            _bounce = StartCoroutine(BounceRoutine());
        }

        IEnumerator BounceRoutine()
        {
            const float duration = 0.5f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                float s = 1f + 0.12f * Mathf.Sin(k * Mathf.PI * 3f) * (1f - k);
                visualRoot.localScale = _baseScale * s;
                yield return null;
            }
            visualRoot.localScale = _baseScale;
            _bounce = null;
        }
    }
}
