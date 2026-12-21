using UnityEngine;

/// <summary>The door the honey cupboard hid. Added at runtime by HiddenStudy.</summary>
public sealed class StudyDoor : MonoBehaviour, IInteractable
{
    internal HiddenStudy Study;

    public void Interact()
    {
        if (Study == null) return;
        if (!UncleEnding.HasOpenedStudy)
        {
            ShopHud.Toast(UncleEnding.IsRevealed ? "There is a cupboard in the way. For now." : "A plain door in the wall. It doesn't budge.");
            return;
        }
        Study.Enter();
    }
}
