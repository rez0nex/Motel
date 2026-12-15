using UnityEngine;

namespace Motel
{
    // One instance per shift. Knowledge and the family duplicates are independent.
    [DisallowMultipleComponent]
    public sealed class ReceptionKey : MonoBehaviour
    {
        [SerializeField] private VadimEvacuee guest;
        [SerializeField] private GuestRegister book;
        [SerializeField] private GameObject[] hooks;
        [SerializeField] private BoxCollider pickup;
        [SerializeField] private Renderer ledger, terminal;
        [SerializeField] private Material updatedLedger, updatedTerminal;
        private bool held, issued;

        public bool Available => guest.CanCollectKey;
        public string Prompt => "E — взять ключ №2 для Вадима";

        public void Configure(VadimEvacuee actor, GuestRegister register, GameObject[] keys,
            BoxCollider hit, Renderer page, Material written, Renderer crt, Material checkedIn)
        {
            guest = actor; book = register; hooks = keys; pickup = hit;
            ledger = page; updatedLedger = written; terminal = crt; updatedTerminal = checkedIn;
            guest.BindKey(this);
            Sync();
        }

        private void Start() => Sync();
        private void LateUpdate()
        {
            if (held != guest.CarryingKey || issued != book.VadimCheckedIn || pickup.enabled != Available) Sync();
        }

        public void Interact()
        {
            if (!Available) return;
            guest.TakeRoomKey();
            Sync();
        }

        private void Sync()
        {
            held = guest.CarryingKey;
            issued = book.VadimCheckedIn;
            for (int i = 0; i < hooks.Length; i++)
                hooks[i].SetActive(!book.RoomInUse(i + 1) && !(i == 1 && held));
            pickup.enabled = Available;
            if (issued)
            {
                ledger.sharedMaterial = updatedLedger;
                terminal.sharedMaterial = updatedTerminal;
            }
        }
    }
}
