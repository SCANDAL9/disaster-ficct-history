using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Contrato desacoplado para cualquier objeto interactuable.
    /// </summary>
    public interface IInteractable
    {
        string PromptLabel { get; }
        void Interact(FirstPersonController interactor);
    }
}
