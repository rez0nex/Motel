using UnityEngine;

namespace Motel
{
    // One moving local frame contains the front, handle, colliders and everything in the tray.
    [DisallowMultipleComponent]
    public sealed class ReceptionCompartment : MonoBehaviour
    {
        [SerializeField] private float travel;
        [SerializeField] private Vector3 rest;
        [SerializeField] private BoxCollider front;
        private float fraction;
        private bool opening;
        private CharacterController[] characters;
        private BoxCollider[] solids;
        private void Awake() => solids = GetComponents<BoxCollider>();
        public bool IsDoor => travel == 0;
        public bool IsFullyOpen => fraction >= 1;
        public bool IsClosed => fraction <= 0;
        public string Prompt => (opening ? "E — закрыть " : "E — открыть ") + (IsDoor ? "дверцу" : "ящик");
        public void Configure(BoxCollider panel, float extension)
        {
            front = panel;
            rest = transform.localPosition;
            travel = extension;
        }

        public void Toggle()
        {
            characters ??= FindObjectsByType<CharacterController>(FindObjectsInactive.Include);
            opening = !opening;
        }

        private void Update()
        {
            float next = Mathf.MoveTowards(fraction, opening ? 1 : 0, Time.deltaTime / (IsDoor ? .56f : .38f));
            if (next == fraction) return;
            float start = Mathf.SmoothStep(0, 1, fraction);
            float end = Mathf.SmoothStep(0, 1, next);
            // Limit the distance swept by the leading edge, even on a frame hitch.
            float length = IsDoor ? front.size.x * 89 * Mathf.Deg2Rad : travel;
            int samples = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(end-start)*length/.02f));
            var parent = transform.parent;
            var oldRotation = transform.rotation;
            var oldPosition = transform.position;
            for (int step=1; step<=samples; step++)
            {
                float t = Mathf.Lerp(start, end, (float)step/samples);
                var position = rest + Vector3.back * (travel * t);
                var rotation = IsDoor ? Quaternion.Euler(0, 89f * t, 0) : Quaternion.identity;
                var world = parent.TransformPoint(position);
                var orientation = parent.rotation * rotation;
                // The player ignores aiming rays. Compare with the actual upright capsules,
                // including their skin, before moving the colliders into their next pose.
                foreach (var actor in characters)
                {
                    if (actor == null || !actor.enabled || !actor.gameObject.activeInHierarchy ||
                        actor.gameObject.scene != gameObject.scene) continue;
                    Vector3 middle = actor.transform.TransformPoint(actor.center);
                    float radius = actor.radius + actor.skinWidth + .01f;
                    float axis = Mathf.Max(0, actor.height * .5f - actor.radius);
                    foreach (var solid in solids)
                    {
                        Vector3 center = world + orientation * solid.center;
                        var half = solid.size * .5f;
                        Vector3 point = middle;
                        point.y = Mathf.Clamp(center.y, middle.y - axis, middle.y + axis);
                        float after = DistanceSquared(point, center, orientation, half);
                        if (after >= radius * radius) continue;
                        // A touching handle must still be able to reverse away from the capsule.
                        float before = DistanceSquared(point, oldPosition + oldRotation * solid.center, oldRotation, half);
                        if (after < before - 1e-7f) return;
                    }
                }
                oldPosition = world;
                oldRotation = orientation;
                if (step == samples) transform.SetLocalPositionAndRotation(position, rotation);
            }
            fraction = next;
        }

        private static float DistanceSquared(Vector3 point, Vector3 center, Quaternion rotation, Vector3 half)
        {
            Vector3 local = Quaternion.Inverse(rotation) * (point-center);
            return (local - Vector3.Max(-half,Vector3.Min(half,local))).sqrMagnitude;
        }
    }
}
