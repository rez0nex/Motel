using UnityEngine;

namespace Motel
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PrototypeDoor : MonoBehaviour
    {
        [SerializeField, Range(-170f, 170f)] private float openAngle = -95f;
        [SerializeField, Min(1f)] private float degreesPerSecond = 110f;

        private Rigidbody body;
        private Quaternion closedLocalRotation;
        private float currentAngle;
        private bool wantsOpen;
        private CharacterController[] closingBlockers;
        private float panelLength, panelClearance;
        private RoomEightLock access;
        [SerializeField] private SlidingWardrobe obstruction;

        public void ConfigureObstruction(SlidingWardrobe wardrobe) => obstruction = wardrobe;

        public string Prompt => wantsOpen ? "E — закрыть" : obstruction != null && !obstruction.IsMoved
            ? "Сначала сдвиньте шкаф со стороны №7" : access != null && !access.CanOpen
            ? "E — заперто · нужны ключи № 8" : "E — открыть";
        // NPCs wait outside the swing until the existing door has finished opening.
        public bool CanToggle => wantsOpen || ((obstruction == null || obstruction.IsMoved) && (access == null || access.CanOpen));
        public bool IsFullyOpen => wantsOpen && Mathf.Abs(currentAngle - openAngle) < 0.5f;
        public bool IsOpenRequested => wantsOpen;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            access = GetComponent<RoomEightLock>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            closedLocalRotation = transform.localRotation;
        }

        public void Toggle()
        {
            if (!CanToggle) return;
            closingBlockers = null; // Manual control cancels a pending automatic close.
            wantsOpen = !wantsOpen;
        }

        public void CloseBehindGuest()
        {
            if (!IsFullyOpen || closingBlockers != null) return;
            var panel = GetComponentInChildren<BoxCollider>();
            if (panel == null) return;
            // The entrance extends from the hinge along local +X, slightly offset from the pivot.
            Vector3 center = transform.InverseTransformPoint(panel.transform.TransformPoint(panel.center));
            Vector3 half = Vector3.Scale(panel.size, panel.transform.localScale) * .5f;
            panelLength = center.x + half.x;
            panelClearance = Mathf.Abs(center.z) + half.z;
            closingBlockers = FindObjectsByType<CharacterController>();
        }

        private bool OccupiedSweep(Quaternion closed)
        {
            // Closest point in the remaining swing sector, including the closed threshold.
            foreach (var actor in closingBlockers)
            {
                if (actor == null || !actor.enabled || !actor.gameObject.activeInHierarchy) continue;
                Vector3 p = Quaternion.Inverse(closed) * (actor.bounds.center - body.position);
                float angle = Mathf.Atan2(-p.z, p.x) * Mathf.Rad2Deg;
                float yaw = Mathf.Clamp(angle, Mathf.Min(0, currentAngle), Mathf.Max(0, currentAngle));
                var local = Quaternion.Euler(0, -yaw, 0) * p;
                float dx = local.x - Mathf.Clamp(local.x, 0, panelLength);
                float radius = actor.radius + actor.skinWidth + panelClearance;
                if (dx * dx + local.z * local.z <= radius * radius) return true;
            }
            return false;
        }

        private void FixedUpdate()
        {
            Quaternion parentRotation = transform.parent != null ? transform.parent.rotation : Quaternion.identity;
            if (closingBlockers != null)
            {
                if (OccupiedSweep(parentRotation * closedLocalRotation)) return;
                wantsOpen = false;
            }
            currentAngle = Mathf.MoveTowards(currentAngle, wantsOpen ? openAngle : 0f,
                degreesPerSecond * Time.fixedDeltaTime);
            if (currentAngle == 0) closingBlockers = null;
            Quaternion localRotation = closedLocalRotation * Quaternion.Euler(0f, currentAngle, 0f);
            // The rigidbody sits at the hinge; the solid panel is an offset child collider.
            body.MoveRotation(parentRotation * localRotation);
        }
    }
}
