using UnityEngine;

namespace Motel
{
    [DisallowMultipleComponent]
    public sealed class MotelFloorPlan : MonoBehaviour
    {
        // Old preview copies still have the original flat, readable plan.
        [SerializeField] private DialogueController dialogue;
        [SerializeField] private MotelLoopController loop;
        [SerializeField] private MeshFilter fragment;
        [SerializeField] private MeshCollider hit;
        private Mesh animatedPaper;
        private Vector3[] vertices;
        private float progress;
        private bool opening;
        public Transform Fragment => fragment == null ? null : fragment.transform;
        public bool Available => !opening;
        public bool Revealed => progress >= 1;
        public string Prompt => fragment != null ? "E — развернуть угол плана" : "E — осмотреть план";
        public void Configure(DialogueController window) => dialogue = window;
        public void BindPaper(MotelLoopController controller, MeshFilter flap, MeshCollider collider)
        {
            loop = controller; fragment = flap; hit = collider;
        }

        // Two faces of a developable strip. Arc length stays constant through the turn.
        public const int Columns = 12, Strips = 48;
        public const float Width = .508f, Length = .276f;
        public static Vector3 Point(float u, float v, float t, bool back)
        {
            float s = v * Length, roll = 1 - t;
            float shoulder = .005f + .007f*u;
            float bend = .086f + .018f*u;
            float arc = Mathf.Clamp(s - shoulder, 0, bend);
            float a = roll * (3.02f - .29f*u*u), angle = arc * a / bend;
            float r = a < .0001f ? 0 : bend / a;
            float tail = Mathf.Max(s - shoulder - bend, 0);
            float down = a < .0001f ? s : Mathf.Min(s,shoulder) + r * Mathf.Sin(angle) + tail * Mathf.Cos(angle);
            float outwards = r * (1 - Mathf.Cos(angle)) + tail * Mathf.Sin(angle);
            float thickness = back ? -.0006f : .0006f;
            float curl = Mathf.Pow(v,6) * (.017f - .041f * u*u) * roll;
            return new Vector3(.174f + Width*u, -.234f - down + .008f*Mathf.Sin(3.14f*u)*v*roll + thickness*Mathf.Sin(angle),
                -.016f - outwards - thickness*Mathf.Cos(angle) + curl);
        }
        public void Interact()
        {
            if (!Available) return;
            if (fragment == null)
            {
                if (dialogue != null) dialogue.ShowFor(this,"План мотеля","Между номерами 7 и 8 отмечена соединительная дверь.",
                    new DialogueController.Choice("Отойти от плана.", dialogue.Close));
                return;
            }
            opening = true;
            hit.enabled = false;
            animatedPaper = fragment.mesh;
            vertices = animatedPaper.vertices;
        }

        private void Update()
        {
            if (!opening || Revealed || loop.Transitioning) return;
            progress = Mathf.MoveTowards(progress, 1, Time.deltaTime / .78f);
            float t = Mathf.SmoothStep(0, 1, progress);
            int index = 0;
            for (int side = 0; side < 2; side++)
                for (int j = 0; j <= Strips; j++)
                    for (int i = 0; i <= Columns; i++)
                        vertices[index++] = Point((side == 0 ? i : Columns-i)/(float)Columns, j/(float)Strips, t, side != 0);
            for (int edge=0; edge<2; ++edge)
                for (int j=0; j<=Strips; ++j)
                    for (int side=0; side<2; ++side)
                        vertices[index++]=Point(edge,j/(float)Strips,t,side!=0);
            for (int side=0; side<2; ++side)
                for (int i=0; i<=Columns; ++i)
                    vertices[index++]=Point(i/(float)Columns,1,t,side!=0);
            animatedPaper.vertices = vertices;
            animatedPaper.RecalculateNormals();
            animatedPaper.RecalculateBounds();
            if (Revealed) loop.RememberPassage();
        }

        private void OnDestroy() { if (animatedPaper != null) Destroy(animatedPaper); }
    }
}
