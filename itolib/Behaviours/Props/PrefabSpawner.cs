using itolib.Behaviours.Networking;
using itolib.Enums;
using itolib.ScriptableObjects;
using itolib.Structs;
using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace itolib.Behaviours.Props
{
    /// <summary>
    /// 	TODO.
    /// </summary>
    public class PrefabSpawner : NetworkedSpawner<NetworkObject>
    {
        /// <summary>
        ///     TODO.
        /// </summary>
        private static Dictionary<string, NetworkObject> CachedPrefabs { get; } = [];

        /// <summary>
        ///     TODO.
        /// </summary>
        public NetworkList<NetworkObjectReference> SyncedPrefabs { get; private set; } = null!;

        /// <summary>
        ///     TODO.
        /// </summary>
        [Space(5.0f)]
        [Header("Prefab Spawner")]
        [Tooltip("")]
        [SerializeField] private string networkPrefabName = string.Empty;

        /// <summary>
        ///     TODO.
        /// </summary>
        [Tooltip("")]
        [SerializeField] private Transform? parentTransform;

        /// <summary>
        ///     TODO.
        /// </summary>
        [Space(5.0f)]
        [Header("== DEPRECATED ==")]
        [Tooltip("(Deprecated) Replace with the desired (registered) network prefab's file name.")]
        [SerializeField] private NetworkObject? prefabToSpawn;

        /// <summary>
        ///     TODO.
        /// </summary>
        /// <returns></returns>
        public override GameObject? GetPrefabToSpawn()
        {
            if (prefabToSpawn != null)
            {
                return prefabToSpawn.gameObject;
            }

            if (ScriptableNetworkPrefab.TryGetPrefab(out NetworkObject? registeredPrefab, networkPrefabName) && registeredPrefab != null)
            {
                return registeredPrefab.gameObject;
            }

            if (CachedPrefabs.TryGetValue(networkPrefabName, out NetworkObject cachedPrefab) && cachedPrefab != null)
            {
                return cachedPrefab.gameObject;
            }

            IReadOnlyList<NetworkPrefab> networkPrefabs = NetworkManager.Singleton.NetworkConfig.Prefabs.Prefabs;
            int networkPrefabsAmount = networkPrefabs.Count;

            for (int i = 0; i < networkPrefabsAmount; i++)
            {
                if (string.Equals(networkPrefabs[i].Prefab.name, networkPrefabName, StringComparison.Ordinal))
                {
                    NetworkObject foundPrefab = networkPrefabs[i].Prefab.GetComponent<NetworkObject>();
                    CachedPrefabs[networkPrefabName] = foundPrefab;

                    return foundPrefab.gameObject;
                }
            }

            return null;
        }

        /// <summary>
        ///     TODO.
        /// </summary>
        /// <returns></returns>
        protected override Transform? GetParentOverride()
        {
            return (parentTransform != null) ? parentTransform
                : ((RoundManager.Instance != null && RoundManager.Instance.mapPropsContainer != null) ? RoundManager.Instance.mapPropsContainer.transform : null);
        }

        /// <summary>
        ///     TODO.
        /// </summary>
        /// <param name="spawnedPrefab"></param>
        /// <param name="spawnLocation"></param>
        protected override void SpawnPerformed(NetworkObject? spawnedPrefab, TransformInfo spawnLocation)
        {
            if (spawnedPrefab == null || !spawnedPrefab.IsSpawned)
            {
                return;
            }

            if (IsSpawned)
            {
                SyncedPrefabs.Add(spawnedPrefab);
            }
            else
            {
                base.SpawnPerformed(spawnedPrefab, spawnLocation);
            }
        }

        /// <summary>
        ///     TODO.
        /// </summary>
        public override void ClearDestroyed()
        {
            for (int i = PrefabInstances.Count - 1; i >= 0; i--)
            {
                NetworkObject? spawnedPrefab = PrefabInstances[i];

                if (spawnedPrefab == null)
                {
                    PrefabInstances.RemoveAt(i);

                    if (IsSpawned)
                    {
                        SyncedPrefabs.RemoveAt(i);
                    }
                }
            }
        }

        /// <summary>
        ///     TODO.
        /// </summary>
        protected override void Reset()
        {
            base.Reset();

            if (TryGetComponent(out SpawnSyncedObject syncedObject) && syncedObject.spawnPrefab != null)
            {
                networkPrefabName = syncedObject.spawnPrefab.name;

                ActivationTime = ActivationTime.SyncedSpawn;
            }
        }

        /// <summary>
        ///     TODO.
        /// </summary>
        protected override void Awake()
        {
            SyncedPrefabs = new();

            base.Awake();
        }

        /// <summary>
        ///     Perform spawn immediately or subscribe to a specific event upon being enabled, depending on the set <c>ActivationTime</c>.
        /// </summary>
        protected override void OnEnable()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsHost)
            {
                return;
            }

            base.OnEnable();

            ActivationSelf.Initialize();
        }

        /// <summary>
        ///     TODO.
        /// </summary>
        /// <param name="networkManager"></param>
        public override void OnNetworkPreSpawn(ref NetworkManager networkManager)
        {
            base.OnNetworkPreSpawn(ref networkManager);

            SyncedPrefabs.OnListChanged += changeEvent =>
            {
                if (changeEvent.Type is NetworkListEvent<NetworkObjectReference>.EventType.Add)
                {
                    if (changeEvent.Value.TryGet(out NetworkObject spawnedPrefab))
                    {
                        OnSpawnPerformed.Invoke(spawnedPrefab);
                    }
                }
            };
        }

        /// <summary>
        ///     TODO.
        /// </summary>
        /// <param name="prefabName"></param>
        public void SwitchPrefabToSpawn(string prefabName)
        {
            networkPrefabName = prefabName;
        }
    }
}