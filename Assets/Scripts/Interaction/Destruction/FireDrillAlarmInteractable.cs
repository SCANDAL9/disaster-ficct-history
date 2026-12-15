using FicctModulo236.Destruction;
using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Interactive red fire-alarm station allowing the player to start or reset the
    /// multi-floor Emergency Fire Drill & Rescue scenario with [E].
    /// </summary>
    public sealed class FireDrillAlarmInteractable : MonoBehaviour, IInteractable
    {
        public string PromptLabel
        {
            get
            {
                var mgr = FireDrillManager.Instance ?? FindFirstObjectByType<FireDrillManager>();
                return (mgr != null && mgr.IsDrillActive)
                    ? "<b>[E] Reiniciar Simulacro de Incendio</b>"
                    : "<b>[E] Activar Simulacro de Incendio y Evacuación</b>";
            }
        }

        public void Interact(GameObject interactor)
        {
            var mgr = FireDrillManager.Instance ?? FindFirstObjectByType<FireDrillManager>();
            if (mgr == null)
            {
                var go = new GameObject("Modulo236_FireDrillSystem");
                mgr = go.AddComponent<FireDrillManager>();
            }

            var inv = interactor != null ? interactor.GetComponent<PlayerInventory>() : null;
            if (mgr.IsDrillActive)
            {
                mgr.ResetFireDrill();
                inv?.Notify("Simulacro reiniciado. Edificio y NPCs restaurados.", false);
            }
            else if (mgr.StartFireDrill())
            {
                inv?.Notify("¡SIMULACRO DE INCENDIO ACTIVADO! Rescata al Decano en el 1er piso y apaga los focos.", true);
            }
        }
    }
}
