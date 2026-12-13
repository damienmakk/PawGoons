using UnityEngine;
using Pawgoons.Pet;

namespace Pawgoons.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] string petName = "Buddy";

        public string PetName => petName;
        public PetStats Stats { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Stats = new PetStats();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
