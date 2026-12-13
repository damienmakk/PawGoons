namespace Pawgoons.Core
{
    public static class PetBalance
    {
        public const float MinNeed = 0f;
        public const float MaxNeed = 100f;

        public const float StartFullness = 45f;
        public const float StartHappiness = 55f;
        public const float StartEnergy = 70f;
        public const float StartCleanliness = 60f;

        public const float FeedFullness = 20f;
        public const int FeedXp = 5;
        public const float FeedCooldownSeconds = 2f;
        public const float FullThreshold = 90f;

        public const float PetHappiness = 15f;
        public const int PetXp = 5;
        public const float PetCooldownSeconds = 2f;
        public const float HappyThreshold = 95f;

        public const float PlayHappiness = 15f;
        public const float PlayEnergyCost = 20f;
        public const float PlayFullnessCost = 10f;
        public const int PlayXp = 10;
        public const float PlayCooldownSeconds = 3f;
        public const float PlayMinEnergy = 25f;

        public const int SessionTaskCount = 3;
        public const int SessionBonusXp = 30;

        public const float RestFullnessDrop = 45f;
        public const float RestHappinessDrop = 35f;
        public const float RestEnergyGain = 40f;
    }
}
