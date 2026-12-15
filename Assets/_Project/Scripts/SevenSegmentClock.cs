using UnityEngine;

namespace Motel
{
    // Digits are shared meshes. The loop supplies the same HH:MM:SS string as for the original clock.
    [DisallowMultipleComponent]
    public sealed class SevenSegmentClock : MonoBehaviour
    {
        [SerializeField] private MeshFilter[] slots;
        [SerializeField] private Mesh[] glyphs;
        public string DisplayedTime { get; private set; }

        public void Configure(MeshFilter[] positions, Mesh[] digits)
        {
            slots = positions;
            glyphs = digits;
            DisplayedTime = null;
            Show("20:16:00");
        }

        public void Show(string time)
        {
            if (time == DisplayedTime) return;
            for (int i = 0; i < slots.Length; ++i)
                slots[i].sharedMesh = glyphs[time[i + i / 2] - '0'];
            DisplayedTime = time;
        }
    }
}
