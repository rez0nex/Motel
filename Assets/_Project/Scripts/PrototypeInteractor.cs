using System;
using System.Collections.Generic;
using UnityEngine;

namespace Motel
{
    [DisallowMultipleComponent, DefaultExecutionOrder(10)]
    public sealed class PrototypeInteractor : MonoBehaviour
    {
        [SerializeField] private FirstPersonController player;
        [SerializeField] private Camera viewCamera;
        [SerializeField, Range(.1f, 2.5f)] private float interactionDistance = 2.5f;

        // E, prompt and outline all resolve the same first solid collider.
        private sealed class Target
        {
            public MonoBehaviour owner;
            public Action use;
            public Func<string> prompt;
            public Func<bool> available;
            public Renderer[] parts;
            public bool Active => owner != null && owner.isActiveAndEnabled;
        }
        private readonly Dictionary<Collider, Target> actions = new();
        private readonly List<Target> targets = new();
        private InteractionOutline outlines;
        private MotelLoopController loop;
        private LeonidEvacuee episode;
        private LeonidBelongings belongings;
        private FamilyEpisode family;
        private VadimEvacuee guest;
        private Target aimed;
        private GUIStyle labelStyle;

        private void Start()
        {
            loop = FindAnyObjectByType<MotelLoopController>();
            episode = FindAnyObjectByType<LeonidEvacuee>();
            family = FindAnyObjectByType<FamilyEpisode>();
            belongings = FindAnyObjectByType<LeonidBelongings>();
            guest = FindAnyObjectByType<VadimEvacuee>();
            outlines = new InteractionOutline(viewCamera);
            // Cache inactive pickups too, including the cane that only appears after opening the trunk.
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true)) Register(component);
            // An interactive child owns its own silhouette (cabinet note, button guard).
            foreach (var item in targets)
            {
                if (item.owner is not TechnicalHatch && item.owner is not EmergencyCutoff && item.owner is not ReceptionCompartment) continue;
                foreach (var nested in targets)
                    if (nested != item && nested.owner.transform.IsChildOf(item.owner.transform))
                    {
                        item.parts = Array.FindAll(item.parts, r => !r.transform.IsChildOf(nested.owner.transform));
                    }
            }
        }

        private void Register(MonoBehaviour component)
        {
            switch (component)
            {
                case PrototypeDoor d: Add(d, d.Toggle, () => d.Prompt, () => d.CanToggle); break;
                case ReceptionDeskControl control:
                    Add(control, control.Interact, () => control.Prompt, () => control.Available);
                    break;
                case GuestRegister book: Add(book, book.Interact, () => book.Prompt); break;
                case ReceptionKey key: Add(key, key.Interact, () => key.Prompt, () => key.Available); break;
                case RoomKeysPickup keys: Add(keys, keys.Interact, () => keys.Prompt, () => keys.Available); break;
                case MotelFloorPlan map: Add(map, map.Interact, () => map.Prompt, () => map.Available, map.Fragment); break;
                case ReceptionCompartment part: Add(part, part.Toggle, () => part.Prompt); break;
                case LeonidWorldItem item:
                    var lid = item.Kind == LeonidWorldItem.ItemKind.Trunk ? item.MovingLid : null;
                    Add(item, item.Interact, () => item.Prompt, () => item.CanHighlight, lid);
                    break;
                case CanePickup cane: Add(cane, cane.Interact, () => cane.Prompt, () => belongings == null || belongings.CanTakeSpare); break;
                case LeonidEvacuee leonid: Add(leonid, leonid.Interact, () => leonid.Prompt); break;
                case VadimEvacuee v: Add(v, v.Interact, () => v.Prompt,
                    () => v.CurrentStage != VadimEvacuee.Stage.AwaitingArrival && v.CurrentStage != VadimEvacuee.Stage.Arriving); break;
                case LeraEvacuee daughter: Add(daughter, daughter.Interact, () => daughter.Prompt); break;
                case MarinaEvacuee mother: Add(mother, mother.Interact, () => mother.Prompt); break;
                case EquipmentInspection inspection: Add(inspection, inspection.Interact, () => inspection.Prompt); break;
                case TechnicalHatch hatch:
                    var cutoff = hatch.GetComponentInParent<EmergencyCutoff>();
                    if (cutoff != null && cutoff.Cover == hatch)
                        Add(hatch, () => { if (hatch.IsFullyOpen) hatch.Interact(); else cutoff.Interact(); },
                            () => hatch.IsFullyOpen ? hatch.Prompt : cutoff.Prompt,
                            () => !hatch.IsOpen || hatch.IsFullyOpen);
                    else Add(hatch, hatch.Interact, () => hatch.Prompt);
                    break;
                case GeneratorButton button: Add(button, button.Interact, () => button.Prompt, () => button.CanPress); break;
                case EmergencyCutoff red: Add(red, red.Interact, () => red.Prompt, () => red.Cover == null || red.Cover.IsFullyOpen); break;
                case ModuleBypassPanel panel: Add(panel, panel.Interact, () => panel.Prompt,
                    () => !panel.HasLaunched && (panel.CabinetDoor == null || panel.CabinetDoor.IsFullyOpen)); break;
                case ModuleBypassNote note: Add(note, note.Interact, () => note.Prompt); break;
                case SlidingWardrobe cabinet: Add(cabinet, cabinet.Interact, () => cabinet.Prompt, () => cabinet.CanMove); break;
            }
        }

        private void Add(MonoBehaviour component, Action use, Func<string> prompt, Func<bool> available = null, Transform visual = null)
        {
            var colliders = new List<Collider>(component.GetComponentsInChildren<Collider>(true));
            if (visual != null) colliders.AddRange(visual.GetComponentsInChildren<Collider>(true));
            var parts = component is LeonidEvacuee or VadimEvacuee or MarinaEvacuee or LeraEvacuee
                ? Array.Empty<Renderer>() : (visual != null ? visual : component.transform).GetComponentsInChildren<Renderer>(true);
            var entry = new Target {owner=component, use=use, prompt=prompt, available=available, parts=parts};
            targets.Add(entry);
            foreach (var c in colliders)
            {
                // A cabinet note or a hinged guard owns its own hits, independent of registration order.
                if (!actions.TryGetValue(c, out var previous) || component.transform.IsChildOf(previous.owner.transform))
                    actions[c] = entry;
            }
        }

        private void OnDestroy() => outlines?.Dispose();
        private void OnDisable() => outlines?.Clear();
        private bool InWorld => player != null && viewCamera != null && player.HasControl &&
            (loop == null || !loop.SuppressInteractionUI);

        private Target Trace(Vector3 direction)
        {
            if (Physics.Raycast(viewCamera.transform.position, direction, out var hit, interactionDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                actions.TryGetValue(hit.collider, out var target) && target.Active)
            {
                if (target.owner is RoomKeysPickup keys && !keys.Available) return null;
                if (target.owner is ReceptionDeskControl control && !control.Available) return null;
                return target;
            }
            return null;
        }

        private void Update()
        {
            aimed = InWorld ? Trace(viewCamera.transform.forward) : null;
            if (aimed != null && player.InteractionPressed)
            {
                aimed.use();
                if (!aimed.Active || !InWorld || aimed.owner is MotelFloorPlan or ReceptionKey or ReceptionDeskControl) aimed = null;
            }
        }

        private void LateUpdate()
        {
            outlines.Clear();
            if (InWorld) CollectVisible();
        }

        private void CollectVisible()
        {
            // The one centre ray drives the command, prompt and mask. Recheck availability after E.
            if (aimed != null && aimed.Active && (aimed.available == null || aimed.available()))
                outlines.Add(aimed.parts);
        }

        private void OnGUI()
        {
            if (player == null || loop != null && loop.SuppressInteractionUI) return;
            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 20, wordWrap = true };
                labelStyle.normal.textColor = Color.white;
            }
            if (player.HasControl)
            {
                GUI.DrawTexture(new Rect(Screen.width * .5f - 2, Screen.height * .5f - 2, 4, 4), Texture2D.whiteTexture);
                if (aimed != null && aimed.Active) DrawLabel(aimed.prompt(), Screen.height * .5f + 24);
            }
            else DrawLabel("Щёлкните в игровом окне, чтобы управлять", Screen.height * .5f + 24);
            float row = Screen.height - 72;
            if (guest != null && guest.CarryingKey)
            {
                DrawLabel("Ключ №2 у вас · передайте Вадиму у стойки", row);
                row -= 64;
            }
            if (episode != null && episode.CarryingCane)
            {
                DrawLabel("Вы несёте трость · поговорите с Леонидом, чтобы передать её", row);
                row -= 64;
            }
            if (family != null && family.HasKeys) { DrawLabel("Ключи 7/8 у вас", row); row -= 64; }
            if (belongings != null && belongings.HasCarKeys) DrawLabel("Ключи от синей машины у вас", row);
        }

        private void DrawLabel(string text, float y)
        {
            float width = Mathf.Min(620f, Screen.width - 16f);
            var rect = new Rect((Screen.width - width) * .5f, y, width, 60f);
            Color previous = GUI.color;
            GUI.color = new Color(0,0,0,.75f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(rect, text, labelStyle);
        }
    }
}
