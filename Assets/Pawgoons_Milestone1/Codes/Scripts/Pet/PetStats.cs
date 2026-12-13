using System;
using UnityEngine;
using Pawgoons.Core;

namespace Pawgoons.Pet
{
    public enum CareResult { Success, TooFull, TooTired, AlreadyHappy, OnCooldown }

    [Serializable]
    public class PetStats
    {
        public float fullness = PetBalance.StartFullness;
        public float happiness = PetBalance.StartHappiness;
        public float energy = PetBalance.StartEnergy;
        public float cleanliness = PetBalance.StartCleanliness;
        public int friendshipXp;

        public event Action Changed;

        float _nextFeedTime;
        float _nextPetTime;
        float _nextPlayTime;

        public CareResult TryFeed()
        {
            if (Time.time < _nextFeedTime) return CareResult.OnCooldown;
            if (fullness >= PetBalance.FullThreshold) return CareResult.TooFull;

            fullness = ClampNeed(fullness + PetBalance.FeedFullness);
            friendshipXp += PetBalance.FeedXp;
            _nextFeedTime = Time.time + PetBalance.FeedCooldownSeconds;
            Changed?.Invoke();
            return CareResult.Success;
        }

        public CareResult TryPet()
        {
            if (Time.time < _nextPetTime) return CareResult.OnCooldown;
            if (happiness >= PetBalance.HappyThreshold) return CareResult.AlreadyHappy;

            happiness = ClampNeed(happiness + PetBalance.PetHappiness);
            friendshipXp += PetBalance.PetXp;
            _nextPetTime = Time.time + PetBalance.PetCooldownSeconds;
            Changed?.Invoke();
            return CareResult.Success;
        }

        public CareResult TryPlay()
        {
            if (Time.time < _nextPlayTime) return CareResult.OnCooldown;
            if (energy < PetBalance.PlayMinEnergy) return CareResult.TooTired;

            happiness = ClampNeed(happiness + PetBalance.PlayHappiness);
            energy = ClampNeed(energy - PetBalance.PlayEnergyCost);
            fullness = ClampNeed(fullness - PetBalance.PlayFullnessCost);
            friendshipXp += PetBalance.PlayXp;
            _nextPlayTime = Time.time + PetBalance.PlayCooldownSeconds;
            Changed?.Invoke();
            return CareResult.Success;
        }

        public void AddXp(int amount)
        {
            friendshipXp = Mathf.Max(0, friendshipXp + amount);
            Changed?.Invoke();
        }

        public void ApplyRestBetweenSessions()
        {
            fullness = ClampNeed(fullness - PetBalance.RestFullnessDrop);
            happiness = ClampNeed(happiness - PetBalance.RestHappinessDrop);
            energy = ClampNeed(energy + PetBalance.RestEnergyGain);
            Changed?.Invoke();
        }

        public void Load(float fullness, float happiness, float energy, float cleanliness, int xp)
        {
            this.fullness = ClampNeed(fullness);
            this.happiness = ClampNeed(happiness);
            this.energy = ClampNeed(energy);
            this.cleanliness = ClampNeed(cleanliness);
            friendshipXp = Mathf.Max(0, xp);
            Changed?.Invoke();
        }

        public static float ClampNeed(float v) => Mathf.Clamp(v, PetBalance.MinNeed, PetBalance.MaxNeed);
    }
}
