using KSerialization;
using StorageNetwork.API;
using StorageNetwork.Core;
using StorageNetwork.Services;
using System;
using UnityEngine;
using Loc = StorageNetwork.STRINGS;

namespace StorageNetwork.Components
{
    /// <summary>
    /// 可接入储存网络的建筑标记组件。负责保存接入状态、用户菜单按钮和状态条提示。
    /// </summary>
    public sealed class StorageNetworkEnrollment : KMonoBehaviour, IStorageNetworkEnrollable
    {
        [Serialize]
        public bool IncludedInSceneNetwork;

        [Serialize]
        public bool DirectGeyserOutputToNetwork;

        [Serialize]
        public int GeyserOutputStoreModeValue;

        [Serialize]
        public int GeyserOutputStorageInstanceId = KPrefabID.InvalidInstanceID;

        [MyCmpGet]
        private Storage storage = null;

        [MyCmpGet]
        private Operational operational = null;

        private Guid connectedStatusHandle = Guid.Empty;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            StorageSceneRegistry.Register(gameObject);
            Subscribe((int)GameHashes.RefreshUserMenu, OnRefreshUserMenuDelegate);
            if (operational != null && GetComponent<StorageNetworkSceneMember>() == null)
            {
                Subscribe((int)GameHashes.OperationalChanged, OnOperationalChangedDelegate);
            }

            if (storage != null)
            {
                StorageNetworkFilterBypass.Apply(storage);
            }

            RefreshConnectedStatus();
        }

        protected override void OnCleanUp()
        {
            if (operational != null && GetComponent<StorageNetworkSceneMember>() == null)
            {
                Unsubscribe((int)GameHashes.OperationalChanged, OnOperationalChangedDelegate);
            }

            StorageSceneRegistry.Unregister(gameObject);
            RemoveConnectedStatus();
            base.OnCleanUp();
        }

        private static readonly EventSystem.IntraObjectHandler<StorageNetworkEnrollment> OnRefreshUserMenuDelegate =
            new EventSystem.IntraObjectHandler<StorageNetworkEnrollment>((component, data) => component.OnRefreshUserMenu(data));

        private static readonly EventSystem.IntraObjectHandler<StorageNetworkEnrollment> OnOperationalChangedDelegate =
            new EventSystem.IntraObjectHandler<StorageNetworkEnrollment>((component, data) => component.OnOperationalChanged(data));

        private void OnOperationalChanged(object data)
        {
            if (storage != null)
            {
                StorageNetworkContentIndexService.Invalidate(storage);
                StorageNetworkParticleStorageService.Invalidate(storage);
            }

            StorageSceneRegistry.InvalidateCapabilities(storage);
        }

        private void OnRefreshUserMenu(object data)
        {
            if (!CanShowEnrollmentButton())
            {
                return;
            }

            string name = IncludedInSceneNetwork
                ? Loc.Get(Loc.UI.STORAGE_NETWORK.ENROLL_REMOVE)
                : Loc.Get(Loc.UI.STORAGE_NETWORK.ENROLL_ADD);
            string tooltip = IncludedInSceneNetwork
                ? Loc.Get(Loc.UI.STORAGE_NETWORK.ENROLL_REMOVE_TOOLTIP)
                : Loc.Get(Loc.UI.STORAGE_NETWORK.ENROLL_ADD_TOOLTIP);

            KIconButtonMenu.ButtonInfo button = new KIconButtonMenu.ButtonInfo(
                "action_switch_toggle",
                name,
                ToggleEnrollment,
                global::Action.NumActions,
                null,
                null,
                null,
                tooltip,
                true);

            Game.Instance.userMenu.AddButton(gameObject, button, 1f);
        }

        private void ToggleEnrollment()
        {
            SetIncludedInSceneNetwork(!IncludedInSceneNetwork);
        }

        /// <summary>
        /// 设置建筑是否接入当前场景储存网络，并刷新状态与主面板。
        /// </summary>
        public void SetIncludedInSceneNetwork(bool included)
        {
            SetIncludedInSceneNetwork(included, true);
        }

        // Batch UI operations refresh the panel and play feedback once after all mutations.
        internal void SetIncludedInSceneNetwork(bool included, bool refreshPanel)
        {
            if (IncludedInSceneNetwork == included)
            {
                return;
            }

            IncludedInSceneNetwork = included;
            StorageSceneRegistry.InvalidateMembership(storage);
            if (storage != null)
            {
                StorageNetworkFilterBypass.Apply(storage);
            }

            RefreshGeyserEmitterRegistration();
            RefreshConnectedStatus();
            if (!refreshPanel) return;
            KMonoBehaviour.PlaySound(GlobalAssets.GetSound("HUD_Click", false));

            if (StorageNetwork.UI.StorageNetworkPanel.IsOpen())
            {
                StorageNetwork.UI.StorageNetworkPanel.Show(storage);
            }
        }

        /// <summary>
        /// 设置泉喷发物是否绕过世界格子，直接存入储存网络。
        /// </summary>
        public void SetDirectGeyserOutputToNetwork(bool enabled)
        {
            if (DirectGeyserOutputToNetwork == enabled)
            {
                return;
            }

            DirectGeyserOutputToNetwork = enabled;
            StorageSceneRegistry.InvalidateCapabilities(storage);
            RefreshGeyserEmitterRegistration();
            KMonoBehaviour.PlaySound(GlobalAssets.GetSound("HUD_Click", false));

            if (StorageNetwork.UI.StorageNetworkPanel.IsOpen())
            {
                StorageNetwork.UI.StorageNetworkPanel.Show(storage);
            }
        }

        /// <summary>
        /// 判断这个建筑是否应该出现在“可接入建筑”列表。
        /// </summary>
        public bool CanShowInEnrollableList()
        {
            return CanShowEnrollmentButton();
        }

        public bool CanShowStorageNetworkEnrollmentButton()
        {
            return CanShowEnrollmentButton();
        }

        public bool IsStorageNetworkIncluded()
        {
            return IncludedInSceneNetwork;
        }

        public void SetStorageNetworkIncluded(bool included)
        {
            SetIncludedInSceneNetwork(included);
        }

        public GameObject GetStorageNetworkEnrollmentTarget()
        {
            return gameObject;
        }

        private bool CanShowEnrollmentButton()
        {
            if (IsAnalyzedGeyser())
            {
                return true;
            }

            return storage != null && (IsStorageLocker() || IsRefrigerator() || IsReservoirStorage() || IsComplexRecipeBuilding() || IsEnergyGeneratorBuilding());
        }

        /// <summary>
        /// 判断建筑是否是原版储物箱。
        /// </summary>
        public bool IsStorageLocker()
        {
            return GetComponent<StorageLocker>() != null;
        }

        /// <summary>
        /// 判断建筑是否是冰箱。
        /// </summary>
        public bool IsRefrigerator()
        {
            return GetComponent<Refrigerator>() != null;
        }

        /// <summary>
        /// 判断建筑是否是液库或气库。
        /// </summary>
        public bool IsReservoirStorage()
        {
            return GetComponent<Reservoir>() != null;
        }

        /// <summary>
        /// 判断建筑是否是复杂配方生产建筑。
        /// </summary>
        public bool IsComplexRecipeBuilding()
        {
            return GetComponent<ComplexFabricator>() != null;
        }

        /// <summary>
        /// 判断建筑是否是带燃料输入配方的发电机。
        /// </summary>
        public bool IsEnergyGeneratorBuilding()
        {
            return StorageNetworkEnergyGeneratorRequester.HasFuelInputs(GetComponent<EnergyGenerator>());
        }

        /// <summary>
        /// 判断目标是否是间歇泉/喷孔。
        /// </summary>
        public bool IsGeyser()
        {
            return GetComponent<Geyser>() != null;
        }

        /// <summary>
        /// 只允许已分析完成的泉显示接入控制，保持和原版地质调谐仪选择列表一致。
        /// </summary>
        public bool IsAnalyzedGeyser()
        {
            Studyable studyable = GetComponent<Studyable>();
            return IsGeyser() && studyable != null && studyable.Studied;
        }

        public bool ShouldDirectGeyserOutputToNetwork()
        {
            return DirectGeyserOutputToNetwork && IncludedInSceneNetwork && IsAnalyzedGeyser();
        }

        public StorageNetworkMaterialRequester.OutputStoreMode CurrentGeyserOutputStoreMode
        {
            get => (StorageNetworkMaterialRequester.OutputStoreMode)Mathf.Clamp(GeyserOutputStoreModeValue, 0, 1);
            set => GeyserOutputStoreModeValue = (int)value;
        }

        public Storage ResolveGeyserOutputStorage()
        {
            if (GeyserOutputStorageInstanceId == KPrefabID.InvalidInstanceID)
            {
                return null;
            }

            int worldId = gameObject != null ? gameObject.GetMyWorldId() : -1;
            if (!StorageSceneRegistry.TryGetReachableStorage(
                    GeyserOutputStorageInstanceId,
                    worldId,
                    out Storage target))
            {
                return null;
            }

            return StorageNetworkStorageRules.IsServerStorage(target) &&
                   !StorageNetworkStorageRules.IsMinionStorage(target)
                ? target
                : null;
        }

        public void SetGeyserOutputStorage(Storage target)
        {
            GeyserOutputStorageInstanceId = GetStorageInstanceId(target);
            CurrentGeyserOutputStoreMode = StorageNetworkMaterialRequester.OutputStoreMode.SpecificStorage;
        }

        public void UseAutomaticGeyserOutputStorage()
        {
            CurrentGeyserOutputStoreMode = StorageNetworkMaterialRequester.OutputStoreMode.AutoNetwork;
            GeyserOutputStorageInstanceId = KPrefabID.InvalidInstanceID;
        }

        private static int GetStorageInstanceId(Storage target)
        {
            KPrefabID prefabId = target != null ? target.GetComponent<KPrefabID>() : null;
            return prefabId != null ? prefabId.InstanceID : KPrefabID.InvalidInstanceID;
        }

        private void RefreshGeyserEmitterRegistration()
        {
            GetComponent<StorageNetworkGeyserOutput>()?.ApplyEmitterState();
        }

        private void RefreshConnectedStatus()
        {
            if (IncludedInSceneNetwork)
            {
                if (connectedStatusHandle == Guid.Empty)
                {
                    KSelectable selectable = GetComponent<KSelectable>();
                    if (selectable != null)
                    {
                        connectedStatusHandle = selectable.AddStatusItem(CreateConnectedStatusItem(), this);
                    }
                }
            }
            else
            {
                RemoveConnectedStatus();
            }
        }

        private void RemoveConnectedStatus()
        {
            if (connectedStatusHandle == Guid.Empty)
            {
                return;
            }

            KSelectable selectable = GetComponent<KSelectable>();
            if (selectable != null)
            {
                selectable.RemoveStatusItem(connectedStatusHandle);
            }

            connectedStatusHandle = Guid.Empty;
        }

        private static StatusItem CreateConnectedStatusItem()
        {
            return new StatusItem(
                "StorageNetworkConnected",
                Loc.Get(Loc.UI.STORAGE_NETWORK.ENROLL_STATUS),
                Loc.Get(Loc.UI.STORAGE_NETWORK.ENROLL_STATUS_TOOLTIP),
                "status_item_check",
                StatusItem.IconType.Info,
                NotificationType.Good,
                false,
                OverlayModes.None.ID,
                129022,
                false);
        }
    }
}
