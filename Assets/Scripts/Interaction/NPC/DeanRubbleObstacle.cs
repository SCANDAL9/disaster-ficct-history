using FicctModulo236.Destruction;
using UnityEngine;

namespace FicctModulo236.Interaction.NPC
{
    /// <summary>
    /// Interactive rubble pile spawned over the Dean during the Fire Drill in Floor 1 Office.
    /// Pressing [E] clears the rubble and rescues the Dean (+1000 pts).
    /// </summary>
    public sealed class DeanRubbleObstacle : MonoBehaviour, IInteractable
    {
        [SerializeField] private HumanNpcController deanNpc;

        public string PromptLabel =>
            deanNpc != null && deanNpc.IsTrappedUnderRubble
                ? $"<b>[E] Retirar escombros y salvar al Decano</b> (+{deanNpc.Config.rescuePoints} pts)"
                : "<b>[E] Retirar escombros</b>";

        public void BindDean(HumanNpcController dean)
        {
            deanNpc = dean;
        }

        public void Interact(GameObject interactor)
        {
            var drill = FireDrillManager.Instance ?? FindFirstObjectByType<FireDrillManager>();
            drill?.ClearDeanRubble();

            if (deanNpc == null)
            {
                foreach (var npc in FindObjectsByType<HumanNpcController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (npc != null && npc.Config.role == NpcRole.Dean)
                    {
                        deanNpc = npc;
                        break;
                    }
                }
            }

            if (deanNpc != null && deanNpc.IsTrappedUnderRubble)
                deanNpc.RescueFromAlertOrRubble(interactor);
        }
    }
}
