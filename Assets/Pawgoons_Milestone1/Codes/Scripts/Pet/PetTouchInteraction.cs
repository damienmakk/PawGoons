// AI-assisted (Claude, Anthropic) - Pawgoons Milestone 3b
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Pawgoons.Pet
{
    /// <summary>
    /// Lets the player tap the 3D pet on the phone screen (or click it in the Editor) to pet it.
    /// Add to the Pet prefab root. A tap-sized BoxCollider is generated automatically from the
    /// model's renderers if the prefab has no collider.
    /// </summary>
    public class PetTouchInteraction : MonoBehaviour
    {
        /// <summary>Raised when the player taps this pet.</summary>
        public static event Action<PetTouchInteraction> Tapped;

        [Tooltip("Makes the tap area bigger than the model so a small pet is easy to hit.")]
        [SerializeField] float colliderPadding = 1.4f;
        [SerializeField] float maxRayDistance = 10f;

        Camera _cam;

        void Start()
        {
            EnsureCollider();
        }

        void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return;

            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            // Ignore taps that land on a UI button.
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            var screenPos = pointer.position.ReadValue();
            var ray = _cam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out var hit, maxRayDistance) &&
                hit.collider.GetComponentInParent<PetTouchInteraction>() == this)
            {
                Tapped?.Invoke(this);
            }
        }

        void EnsureCollider()
        {
            if (GetComponentInChildren<Collider>() != null) return;

            var renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;

            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

            var box = gameObject.AddComponent<BoxCollider>();
            var s = transform.lossyScale;
            box.center = transform.InverseTransformPoint(b.center);
            box.size = new Vector3(
                b.size.x / Mathf.Max(0.0001f, Mathf.Abs(s.x)),
                b.size.y / Mathf.Max(0.0001f, Mathf.Abs(s.y)),
                b.size.z / Mathf.Max(0.0001f, Mathf.Abs(s.z))) * colliderPadding;
        }
    }
}
