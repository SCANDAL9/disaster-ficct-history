using UnityEngine;

namespace FicctModulo236.Interaction.NPC
{
    /// <summary>
    /// Interactive hinged gate component for the alligator enclosure.
    /// Allows the player to open or close the cage at any time with [E].
    /// </summary>
    public sealed class AlligatorCageGate : MonoBehaviour, IInteractable
    {
        [SerializeField] private AlligatorCageController cage;

        public string PromptLabel =>
            cage != null && cage.IsGateOpen
                ? "<b>[E] Cerrar reja de la jaula</b>"
                : "<b>[E] Abrir reja de la jaula</b>";

        public void Bind(AlligatorCageController controller)
        {
            cage = controller;
        }

        public void Interact(GameObject interactor)
        {
            if (cage == null) cage = GetComponentInParent<AlligatorCageController>();
            if (cage == null) return;

            cage.ToggleGate();
            var inv = interactor != null ? interactor.GetComponent<PlayerInventory>() : null;
            inv?.Notify(
                cage.IsGateOpen
                    ? "Reja abierta: ¡cuidado, el caimán puede salir!"
                    : "Reja cerrada.",
                cage.IsGateOpen);
        }
    }
}
