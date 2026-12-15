using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Single-use interactive trigger station in the campus plaza to awaken Godzilla
    /// from El Curichi lagoon using the existing [E] IInteractable system.
    /// </summary>
    public sealed class GodzillaTriggerStation : MonoBehaviour, IInteractable
    {
        public string PromptLabel
        {
            get
            {
                var dir = GodzillaFicctDirector.Instance ?? FindFirstObjectByType<GodzillaFicctDirector>();
                return (dir != null && dir.HasTriggered)
                    ? "Evento de Godzilla activado"
                    : "<b>[E] Despertar a Godzilla (El Curichi)</b>";
            }
        }

        public void Interact(GameObject interactor)
        {
            var dir = GodzillaFicctDirector.Instance ?? FindFirstObjectByType<GodzillaFicctDirector>();
            if (dir == null || dir.HasTriggered) return;

            if (dir.TriggerEventOnce())
            {
                var inv = interactor != null ? interactor.GetComponent<PlayerInventory>() : null;
                inv?.Notify("¡ALERTA! Algo gigantesco emerge de la laguna El Curichi...", true);
            }
        }
    }
}
