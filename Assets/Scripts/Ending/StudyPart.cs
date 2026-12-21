using UnityEngine;

/// <summary>Something to touch in the hidden study: one of the uncle's notes, his cauldron, or the way out.</summary>
public sealed class StudyPart : MonoBehaviour, IInteractable
{
    public enum Kind { Note, Cauldron, Exit }

    [SerializeField] private Kind kind;
    [Tooltip("For a note: its index in UncleEnding.Notes.")]
    [SerializeField] private int note;

    public Kind Part => kind;
    public int NoteIndex => note;

    public void Interact()
    {
        UncleStudy study = GetComponentInParent<UncleStudy>();
        if (study == null) return;
        switch (kind)
        {
            case Kind.Note:
                study.ReadNote(note);
                break;
            case Kind.Cauldron:
                study.UseCauldron();
                break;
            case Kind.Exit:
                study.Home?.Leave();
                break;
        }
    }
}
