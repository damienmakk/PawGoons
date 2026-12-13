using System;
using UnityEngine;
using Pawgoons.Core;

namespace Pawgoons.Pet
{
    [RequireComponent(typeof(PetAnimationController))]
    public class PetController : MonoBehaviour
    {
        public static event Action<CareTask> CareSucceeded;

        PetAnimationController _anim;

        void Awake()
        {
            _anim = GetComponent<PetAnimationController>();
        }

        public CareResult Feed()
        {
            var stats = GetStats();
            if (stats == null) return CareResult.OnCooldown;
            var result = stats.TryFeed();
            if (result == CareResult.Success)
            {
                _anim.PlayEat();
                CareSucceeded?.Invoke(CareTask.Feed);
            }
            return result;
        }

        public CareResult Pet()
        {
            var stats = GetStats();
            if (stats == null) return CareResult.OnCooldown;
            var result = stats.TryPet();
            if (result == CareResult.Success)
            {
                _anim.PlayHappy();
                CareSucceeded?.Invoke(CareTask.Pet);
            }
            return result;
        }

        public CareResult Play()
        {
            var stats = GetStats();
            if (stats == null) return CareResult.OnCooldown;
            var result = stats.TryPlay();
            if (result == CareResult.Success)
            {
                _anim.PlayHappy();
                CareSucceeded?.Invoke(CareTask.Play);
            }
            return result;
        }

        PetStats GetStats()
        {
            var gm = GameManager.Instance;
            if (gm == null)
            {
                Debug.LogError("PetController: no GameManager in the scene.");
                return null;
            }
            return gm.Stats;
        }
    }
}
