using UnityEngine;

namespace Motel
{
    [DisallowMultipleComponent]
    public sealed class RoomKeysPickup : MonoBehaviour
    {
        [SerializeField] private FamilyEpisode family;
        [SerializeField] private ReceptionCompartment drawer;
        public ReceptionCompartment Drawer => drawer;
        public bool Available => family != null && !family.HasKeys && (drawer == null || drawer.IsFullyOpen);
        public void PlaceInside(ReceptionCompartment owner) => drawer = owner;
        public string Prompt => "E — взять дубликат ключей 7/8";
        public void Configure(FamilyEpisode episode) => family = episode;
        public void Interact() { if (Available && family.CanInteract) family.GiveKeys(); }
    }
}
