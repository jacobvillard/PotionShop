using UnityEngine;

/// <summary>
/// Alderwick's hidden study. Built by Tools > Potion Shop > Rebuild Hidden Study and loaded by HiddenStudy only
/// while the player is inside. Everything in it reads its state from UncleEnding, so nothing here is saved.
/// </summary>
public sealed class UncleStudy : MonoBehaviour
{
    [SerializeField] private Transform arrival;
    [SerializeField] private Color ambient = new Color(.2f, .15f, .12f);
    [Tooltip("One per UncleEnding keepsake, in the same order. Shown on the cauldron rim once that keepsake is back.")]
    [SerializeField] private GameObject[] keepsakes;
    [SerializeField] private Transform potionSpot;
    [SerializeField] private GameObject fatePotion;
    [SerializeField] private Light fateLight;
    [SerializeField] private ParticleSystem fateSwirl;
    [SerializeField] private AudioClip brewSfx;

    internal HiddenStudy Home;
    public Transform Arrival => arrival;
    public Color Ambient => ambient;
    internal Vector3 CauldronPosition => potionSpot.position;

    private void Start() => Refresh();

    /// <summary>Shows the keepsakes that are back, and lights the cauldron once all three are.</summary>
    internal void Refresh()
    {
        for (int i = 0; i < keepsakes.Length && i < UncleEnding.Keepsakes.Length; i++)
            if (keepsakes[i] != null) keepsakes[i].SetActive(UncleEnding.Has(UncleEnding.Keepsakes[i].Id));
        bool ready = UncleEnding.HasAllKeepsakes;
        if (fateLight != null) fateLight.enabled = ready;
        if (fateSwirl == null) return;
        if (ready && !fateSwirl.isPlaying) fateSwirl.Play();
        else if (!ready) fateSwirl.Stop();
    }

    /// <summary>Alderwick's cauldron. It only works with all three keepsakes on the rim.</summary>
    internal void UseCauldron()
    {
        var text = new System.Text.StringBuilder();
        text.AppendLine("A small black cauldron with three dents worn into its rim, each the size of something kept.\n");
        foreach (UncleEnding.Keepsake keepsake in UncleEnding.Keepsakes)
            text.AppendLine(UncleEnding.Has(keepsake.Id)
                ? $"<color=#FFC85A>On the rim:</color> {keepsake.Name}."
                : $"<color=#A89BBB>An empty dent. {keepsake.From} might know what goes here.</color>");
        text.AppendLine();
        foreach ((string species, int amount) in UncleEnding.Ingredients)
        {
            int stock = ShopProgress.RareStock(species);
            string colour = stock >= amount ? "#FFC85A" : "#A89BBB";
            text.AppendLine($"<color={colour}>{amount} {RareIngredients.DisplayName(species)}</color>  <color=#A89BBB>({stock} on your rack)</color>");
        }

        if (!UncleEnding.HasAllKeepsakes)
            text.Append("\nHis notes say the cauldron won't take without all three things on the rim. The last visits of your friends will bring them.");
        else if (!UncleEnding.CanBrew)
            text.Append("\nThe rim is full and the cauldron is warm. The rare ingredient rack is short of what his notes ask for.");
        else
            text.Append("\nThe rim is full and the cauldron is humming. The rare ingredients will come straight off your rack.");

        if (UncleEnding.CanBrew)
            ShopMenus.ShowStory("ALDERWICK'S CAULDRON", text.ToString(), null, ("Brew Liquid Fate", Brew), ("Step back", ShopMenus.Close));
        else
            ShopMenus.ShowStory("ALDERWICK'S CAULDRON", text.ToString(), null, ("Step back", ShopMenus.Close));
    }

    private void Brew()
    {
        ShopMenus.Close();
        if (!UncleEnding.Brew()) return;
        SfxAudio.PlayAt(brewSfx, potionSpot.position, 1f);
        WorldFx.Burst(potionSpot.position, new Color(1f, .83f, .42f), 90, 2.5f);
        Instantiate(fatePotion, potionSpot.position, potionSpot.rotation);
        ShopHud.Toast(UncleEnding.TimesBrewed == 1
            ? "The cauldron sighs, and there is a bottle on the rim that wasn't there before. It's warm. Drink it when you're ready."
            : "Another bottle of Liquid Fate. A fate can be rewritten, it seems.");
    }

    internal void ReadNote(int index)
    {
        (string title, string body) = UncleEnding.Notes[Mathf.Clamp(index, 0, UncleEnding.Notes.Length - 1)];
        ShopMenus.ShowStory(title, body, null, ("Put it down", ShopMenus.Close));
        if (index == UncleEnding.Notes.Length - 1 && !UncleEnding.HasReadNotes)
        {
            UncleEnding.MarkNotesRead();
            PlaytestLog.Event("Ending", "Read the uncle's letter");
        }
    }
}
