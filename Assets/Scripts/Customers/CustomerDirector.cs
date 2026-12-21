using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>What one visitor wants and gives, whether it comes from a story or from a regular.</summary>
public sealed class CustomerRequest
{
    public string StoryId, Name, Potion, Gift, Keepsake;
    public int Step, Amount;
    public string Greeting, Ask, Wrong, Thanks;
}

/// <summary>
/// Sends customers into the shop one at a time. Story visits wait until their potion's formula is open. Every
/// ingredient of an open formula can be had in the shop or through the portal, so nobody asks for the impossible.
/// </summary>
public sealed class CustomerDirector : MonoBehaviour
{
    [SerializeField] private Customer[] storyCustomers;
    [SerializeField] private Customer regularCustomer;
    [Tooltip("From outside the front door to the spot in front of the counter. The customer faces along the last point's forward axis.")]
    [SerializeField] private Transform[] path;

    [Header("Front door")]
    [SerializeField] private Transform door;
    [SerializeField] private float doorOpenAngle = -95f;
    [SerializeField] private AudioClip doorOpenSfx;
    [SerializeField] private AudioClip doorCloseSfx;
    [SerializeField] private AudioClip rewardSfx;

    [Header("Pacing in seconds")]
    [SerializeField, Min(0f)] private float firstVisitDelay = 45f;
    [SerializeField, Min(0f)] private float betweenVisits = 75f;

    private static readonly Color[] RegularTints =
    {
        new Color(.45f, .32f, .2f), new Color(.5f, .2f, .28f), new Color(.2f, .32f, .46f)
    };

    private float nextVisit;
    private Customer current;
    private bool lucky, asked;
    private int regularIndex = -1;
    private readonly Dictionary<string, string> lastOrders = new Dictionary<string, string>();
    private Quaternion doorClosed;
    private Coroutine doorRoutine;

    public static CustomerDirector Instance { get; private set; }
    public Customer Current => current;
    /// <summary>The waiting customer's request once the player has heard it.</summary>
    public CustomerRequest KnownRequest => current != null && asked ? current.Request : null;

    internal int PathLength => path.Length;
    internal Vector3 PathPoint(int index) => path[index].position;
    internal Quaternion CounterFacing => path[path.Length - 1].rotation;

    private void Awake()
    {
        Instance = this;
        if (door != null) doorClosed = door.localRotation;
        nextVisit = Time.time + firstVisitDelay;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        // Nobody calls in while the player is out gathering.
        if (PortalGate.IsAway) nextVisit += Time.deltaTime;
        if (current != null || PortalGate.IsAway || Time.time < nextVisit) return;
        // The will is the opening beat. Nobody walks in over it.
        if (!ShopProgress.Has(ShopProgress.Will)) return;

        CustomerRequest request = NextStory() ?? NextRegular();
        if (request == null)
        {
            nextVisit = Time.time + 10f;
            return;
        }

        Customer prefab = storyCustomers.FirstOrDefault(customer => customer != null && customer.StoryId == request.StoryId);
        Color? tint = null;
        if (prefab == null)
        {
            prefab = regularCustomer;
            tint = RegularTints[Mathf.Max(0, regularIndex) % RegularTints.Length];
        }
        if (prefab == null) return;

        asked = false;
        current = Instantiate(prefab, path[0].position, path[0].rotation);
        current.Begin(this, request, tint);
        PlaytestLog.Event("Customer", $"{request.Name} came for {request.Potion}");
    }

    /// <summary>The open story visit that is furthest behind, so the three stories move along together.</summary>
    public static CustomerRequest NextStory()
    {
        CustomerStory next = CustomerStories.Load().customers
            .Where(story => ShopProgress.StoryStep(story.id) < story.visits.Length)
            .Where(story => IsDue(story.visits[ShopProgress.StoryStep(story.id)]))
            .OrderBy(story => ShopProgress.StoryStep(story.id))
            .FirstOrDefault();
        if (next == null) return null;

        int step = ShopProgress.StoryStep(next.id);
        StoryVisit visit = next.visits[step];
        return new CustomerRequest
        {
            StoryId = next.id, Name = next.name, Step = step, Potion = visit.potion, Gift = visit.gift, Amount = visit.amount, Keepsake = visit.keepsake,
            Greeting = visit.greeting, Ask = visit.request, Wrong = visit.wrong, Thanks = visit.thanks
        };
    }

    /// <summary>A story visit comes once its potion can be brewed. The last visits wait for the whole Potiondex.</summary>
    public static bool IsDue(StoryVisit visit) => CanBrew(visit.potion) && (!visit.afterAll || UncleEnding.BrewedEverything);

    private CustomerRequest NextRegular()
    {
        // Someone who only exists in one destiny comes in only after it is chosen.
        RegularCustomer[] regulars = CustomerStories.Load().regulars
            .Where(regular => string.IsNullOrEmpty(regular.fate) || regular.fate == UncleEnding.Fate).ToArray();
        // A regular orders something the player has already brewed at least once.
        List<string> potions = PotionCatalog.All.Select(look => look.Recipe)
            .Where(recipe => PotiondexProgress.HasBrewed(recipe) && CanBrew(recipe)).ToList();
        if (regulars.Length == 0 || potions.Count == 0) return null;

        regularIndex = (regularIndex + 1) % regulars.Length;
        RegularCustomer regular = regulars[regularIndex];
        // Half the time a regular wants their favourite, once it exists. The same order twice in a row is "the usual".
        string potion = !string.IsNullOrEmpty(regular.favourite) && potions.Contains(regular.favourite) && UnityEngine.Random.value < .5f
            ? regular.favourite : potions[UnityEngine.Random.Range(0, potions.Count)];
        bool usual = lastOrders.TryGetValue(regular.name, out string last) && last == potion;
        lastOrders[regular.name] = potion;
        // They replace something their own potion used up, or bring whatever the rack is lowest on.
        string gift = RareIngredients.All.Where(species => WorldCatalog.RecipesUsing(species).Contains(potion))
            .Concat(RareIngredients.All.Where(ShopProgress.KnowsRare)).OrderBy(species => WorldCatalog.RecipesUsing(species).Contains(potion) ? 0 : 1)
            .ThenBy(ShopProgress.RareStock).FirstOrDefault();
        return new CustomerRequest
        {
            StoryId = string.Empty, Name = regular.name, Potion = potion, Gift = gift, Amount = gift == null ? 0 : usual ? 3 : 2,
            Greeting = Pick(regular.greeting, regular.greetings),
            Ask = usual ? $"The usual, please. Another {potion}, if you have one." : $"I'm after {Article(potion)} {potion} potion, if you have one.",
            Wrong = regular.wrong, Thanks = gift == null ? "Just the thing. I'll tell everyone about this place." : Pick(regular.thanks, regular.thanksMore)
        };
    }

    private static string Pick(string first, string[] more)
    {
        int count = 1 + (more?.Length ?? 0);
        int index = UnityEngine.Random.Range(0, count);
        return index == 0 ? first : more[index - 1];
    }

    /// <summary>True when the formula is open in the Potiondex.</summary>
    public static bool CanBrew(string recipeName) =>
        PotiondexGraph.IsAvailable(PotiondexGraph.FindByRecipe(recipeName));

    internal void Served(CustomerRequest request)
    {
        PlaytestLog.Event("Customer", $"{request.Name} was served {request.Potion}");
        // Keeping the shop's luck with Liquid Fate makes every reward a lucky one.
        bool doubled = lucky || UncleEnding.Fate == "luck";
        int amount = request.Amount * (doubled ? 2 : 1);
        if (!string.IsNullOrEmpty(request.Gift) && amount > 0)
        {
            lucky = false;
            ShopProgress.ChangeRareStock(request.Gift, amount);
            ShopHud.Toast($"{request.Name} left {amount} {RareIngredients.DisplayName(request.Gift)} on your rare ingredient rack.");
        }

        int ready = EnchantmentCatalog.All.Count(enchantment => enchantment.CanApply);
        ShopProgress.AddRenown();
        if (request.StoryId.Length > 0) ShopProgress.AdvanceStory(request.StoryId);
        if (!string.IsNullOrEmpty(request.Keepsake))
        {
            UncleEnding.Give(request.Keepsake);
            ShopHud.Toast($"{request.Name} gave you {UncleEnding.FindKeepsake(request.Keepsake)?.Name}. It belongs on the cauldron in the hidden study.");
        }
        if (EnchantmentCatalog.All.Count(enchantment => enchantment.CanApply) > ready)
            ShopHud.Toast("Your renown has grown. A new enchantment is ready (L).");
        SfxAudio.PlayAt(rewardSfx, PathPoint(path.Length - 1), .8f);
    }

    internal void Finished(Customer customer)
    {
        if (current == customer) current = null;
        nextVisit = Time.time + betweenVisits;
    }

    internal void MarkAsked() => asked = true;
    internal void MakeNextRewardLucky() => lucky = true;
    internal void SkipWait() => nextVisit = Mathf.Min(nextVisit, Time.time + 3f);

    internal IEnumerator OpenDoor()
    {
        MoveDoor(true);
        yield return new WaitForSeconds(.6f);
    }

    internal void CloseDoor() => MoveDoor(false);

    private void MoveDoor(bool open)
    {
        if (door == null) return;
        if (doorRoutine != null) StopCoroutine(doorRoutine);
        doorRoutine = StartCoroutine(SwingDoor(open));
    }

    private IEnumerator SwingDoor(bool open)
    {
        if (open) SfxAudio.PlayAt(doorOpenSfx, door.position);
        // The door model stands along its local Z axis.
        Quaternion target = open ? doorClosed * Quaternion.Euler(0f, 0f, doorOpenAngle) : doorClosed;
        while (Quaternion.Angle(door.localRotation, target) > .5f)
        {
            door.localRotation = Quaternion.RotateTowards(door.localRotation, target, 170f * Time.deltaTime);
            yield return null;
        }
        door.localRotation = target;
        if (!open) SfxAudio.PlayAt(doorCloseSfx, door.position);
    }

    private static string Article(string word) => "AEIOU".IndexOf(char.ToUpperInvariant(word[0])) >= 0 ? "an" : "a";

    private void OnDrawGizmosSelected()
    {
        if (path == null) return;
        Gizmos.color = new Color(1f, .8f, .3f);
        for (int i = 1; i < path.Length; i++)
            if (path[i] != null && path[i - 1] != null) Gizmos.DrawLine(path[i - 1].position, path[i].position);
    }
}
