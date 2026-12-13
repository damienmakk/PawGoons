using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace Pawgoons.AR
{
    [RequireComponent(typeof(ARTrackedImageManager))]
    public class ARImageTracker : MonoBehaviour
    {
        [Serializable]
        
        public class CardBinding
        {
            [Tooltip("Must match the image name in the XR Reference Image Library exactly.")]
            public string imageName;
            public GameObject prefab;
        }

        [SerializeField] List<CardBinding> cards = new List<CardBinding>();
        [SerializeField] bool hideWhenNotTracking = true;

        [Header("Editor testing (Play mode without a camera marker)")]
        [SerializeField] bool spawnTestCardInEditor = true;
        [SerializeField] string editorTestCardName = "adoption_card";
        [Tooltip("Optional. If empty, spawns 0.6 m in front of the main camera.")]
        [SerializeField] Transform editorSpawnPoint;


        public event Action<string, GameObject> CardSpawned;
    
        public event Action<string, GameObject, bool> CardTrackingChanged;

        ARTrackedImageManager _manager;
        readonly Dictionary<string, GameObject> _spawned = new Dictionary<string, GameObject>();
        readonly Dictionary<string, bool> _lastTracked = new Dictionary<string, bool>();
        readonly Dictionary<TrackableId, string> _idToName = new Dictionary<TrackableId, string>();

        void Awake()
        {
            _manager = GetComponent<ARTrackedImageManager>();
        }

        void OnEnable()
        {
            _manager.trackablesChanged.AddListener(OnTrackablesChanged);
        }

        void OnDisable()
        {
            _manager.trackablesChanged.RemoveListener(OnTrackablesChanged);
        }

        IEnumerator Start()
        {
            yield return null;
            if (Application.isEditor && spawnTestCardInEditor) SpawnEditorTestCard();
        }

        void OnTrackablesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args)
        {
            foreach (var image in args.added) HandleImage(image);
            foreach (var image in args.updated) HandleImage(image);
            foreach (var pair in args.removed) HandleRemoved(pair.Key);
        }

        void HandleImage(ARTrackedImage image)
        
        {
            string key = image.referenceImage.name;
            var binding = FindBinding(key);
            if (binding == null || binding.prefab == null) return;

            _idToName[image.trackableId] = key;

            bool tracked = image.trackingState == TrackingState.Tracking;
            var go = GetOrSpawn(key, binding.prefab);

            if (tracked)
                go.transform.SetPositionAndRotation(image.transform.position, image.transform.rotation);

            ApplyTracking(key, go, tracked);
        }

        

        void HandleRemoved(TrackableId id)
        {
            if (!_idToName.TryGetValue(id, out var key)) return;
            _idToName.Remove(id);

            if (_spawned.TryGetValue(key, out var go) && go != null)
                ApplyTracking(key, go, false);
        }

        GameObject GetOrSpawn(string key, GameObject prefab)
        {
            if (_spawned.TryGetValue(key, out var existing) && existing != null) return existing;

            var go = Instantiate(prefab);
            go.name = $"{prefab.name} [{key}]";
            _spawned[key] = go;
            CardSpawned?.Invoke(key, go);
            return go;
        }

        void ApplyTracking(string key, GameObject go, bool tracked)
        {
            bool show = tracked || !hideWhenNotTracking;
            if (go.activeSelf != show) go.SetActive(show);

            if (_lastTracked.TryGetValue(key, out var prev) && prev == tracked) return;
            _lastTracked[key] = tracked;
            CardTrackingChanged?.Invoke(key, go, tracked);
        }

        CardBinding FindBinding(string imageName)
        {
            foreach (var c in cards)
                if (c != null && c.imageName == imageName) return c;
            return null;
        }


        void SpawnEditorTestCard()
        {
            var binding = FindBinding(editorTestCardName);
            if (binding == null || binding.prefab == null)
            {
                Debug.LogWarning($"ARImageTracker: no card binding named '{editorTestCardName}' for editor test spawn.");
                return;
            }

            var go = GetOrSpawn(editorTestCardName, binding.prefab);
            if (editorSpawnPoint != null)
            {
                go.transform.SetPositionAndRotation(editorSpawnPoint.position, editorSpawnPoint.rotation);
            }
            else if (Camera.main != null)
            {
                var cam = Camera.main.transform;
                var pos = cam.position + cam.forward * 0.6f + Vector3.down * 0.15f;
                var look = Quaternion.LookRotation(Vector3.ProjectOnPlane(-cam.forward, Vector3.up), Vector3.up);
                go.transform.SetPositionAndRotation(pos, look);
            }
            ApplyTracking(editorTestCardName, go, true);
        }
    }
}
