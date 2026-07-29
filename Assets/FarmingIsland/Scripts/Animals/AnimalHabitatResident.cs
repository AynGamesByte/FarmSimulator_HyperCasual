using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class AnimalHabitatResident : MonoBehaviour
    {
        public AnimalDefinition Definition { get; private set; }
        public AnimalHabitat Habitat { get; private set; }

        public void Initialize(
            AnimalDefinition definition,
            AnimalHabitat habitat)
        {
            Definition = definition;
            Habitat = habitat;
        }

        public float CalculateProductionTime()
        {
            if (Definition == null)
                return 60f;

            int level = Habitat != null
                ? Habitat.GetAnimalLevel(Definition)
                : 1;

            return Definition.CalculateProductionTime(level);
        }
    }
}
