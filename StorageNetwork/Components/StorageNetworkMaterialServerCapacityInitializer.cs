using StorageNetwork.Buildings;

namespace StorageNetwork.Components
{
    internal sealed class StorageNetworkMaterialServerCapacityInitializer : KMonoBehaviour
    {
        protected override void OnSpawn()
        {
            base.OnSpawn();
            Storage storage = GetComponent<Storage>();
            Building building = GetComponent<Building>();
            IUserControlledCapacity limit = GetComponent<IUserControlledCapacity>();
            if (storage == null || building?.Def == null || limit == null)
            {
                return;
            }

            limit.UserMaxCapacity = StorageNetworkMaterialServerCapacity.MigrateDefaultLimit(
                building.Def.PrefabID, limit.UserMaxCapacity, storage.capacityKg);
        }
    }
}
