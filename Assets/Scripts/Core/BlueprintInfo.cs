using System;

namespace RocketToTheMoon.Core
{
    // A short summary of one saved blueprint, shown as a row in the blueprints list.
    public struct BlueprintInfo
    {
        public string name;
        public int partCount;
        public int price;
        public bool allUnlocked;
        public DateTime savedAt;
    }
}
