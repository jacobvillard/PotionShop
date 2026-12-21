using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>
/// Three ghosts who have played Bones at the round table for longer than anyone remembers. Only Spirit Sight shows
/// them. The empty chair lets the player join a round. Each win takes one ingredient from a ghost's pouch, which never
/// refills, and the first wins loosen their tongues about Alderwick's last potion and the door behind the honey cupboard.
/// </summary>
public sealed class GhostTable : MonoBehaviour
{
    internal sealed class Ghost
    {
        internal string Id, Name, Species;
        internal int StandsAt, Pouch;
        internal Color Colour;
        internal string[] Throws, Breaks, Wins, Stands;
        internal Transform Body;
        internal Material Look;
        internal TextMeshPro Speech;
        internal float SpeechUntil;
    }

    private const string WinsKey = "Ghosts.Wins", GreetedKey = "Ghosts.Greeted", PaidPrefix = "Ghosts.Paid.";
    private const float RevealSpeed = .8f, GhostScale = .9f;

    [Tooltip("The chairs the three ghosts sit on, in the order Maud, Pike, Crane.")]
    [SerializeField] private Transform[] seats = new Transform[3];
    [Tooltip("The empty chair. Interacting with it starts a round.")]
    [SerializeField] private Transform playerSeat;

    private static readonly int RevealId = Shader.PropertyToID("_Reveal"), ColorId = Shader.PropertyToID("_Color"), RimId = Shader.PropertyToID("_Rim");

    /// <summary>What a ghost says after each win, in order. The last ones point at the ending.</summary>
    private static readonly (int Ghost, string Line)[] Secrets =
    {
        (1, "He played every Thursday, your uncle. Lost every Thursday too. Said it kept him humble."),
        (2, "He stopped coming the week he started on the new one. The forty-third, he called it."),
        (0, "Liquid Fate. A drop of it and you choose which way a life goes, he said. Silly man. Lovely man."),
        (1, "He'd get up mid-round and walk into the brewing room, and he'd not come back through the door. Not that door, anyway."),
        (2, "Behind the honey cupboard, child. There's a door he didn't want found until his work was done."),
        (0, "Brew everything he knew, and see the folk who loved him through to the end of their troubles. The cupboard will move. He made sure of that.")
    };

    private static readonly string[] Idle =
    {
        "Pike, you've had four bones. Nobody needs four bones.",
        "I was thirteen once. For a whole evening.",
        "Your turn, Maud. It's been your turn since Tuesday.",
        "The living always look so warm.",
        "Alderwick used to bring biscuits. We couldn't eat them. It was the thought."
    };

    public static GhostTable Instance { get; private set; }

    private readonly List<Ghost> ghosts = new List<Ghost>();
    private Collider seatShape;
    private float reveal, nextIdle;
    private int idleIndex;

    internal IReadOnlyList<Ghost> Ghosts => ghosts;
    internal static bool IsSeen => Instance != null && Instance.reveal > .5f;
    internal static int Wins => PlayerPrefs.GetInt(WinsKey);
    internal static IEnumerable<string> SaveKeys => new[] { WinsKey, GreetedKey }.Concat(new[] { "maud", "pike", "crane" }.Select(id => PaidPrefix + id));
    internal int PouchesLeft => ghosts.Sum(ghost => Left(ghost));
    internal Vector3 SeatPosition => playerSeat.position;

    private void Awake()
    {
        Instance = this;
        ghosts.Add(new Ghost
        {
            Id = "maud", Name = "Old Maud", Species = "moonflower", Pouch = 3, StandsAt = 10, Colour = new Color(.55f, 1f, .75f),
            Throws = new[] { "Gently now.", "One more, for luck.", "Oh, I shouldn't." },
            Breaks = new[] { "Oh, bother.", "That one bit me." },
            Wins = new[] { "Well! Don't tell Pike.", "Thirteen, near enough." },
            Stands = new[] { "I'll keep these, thank you.", "That will do me." }
        });
        ghosts.Add(new Ghost
        {
            Id = "pike", Name = "Captain Pike", Species = "emberroot", Pouch = 3, StandsAt = 12, Colour = new Color(.5f, .7f, 1f),
            Throws = new[] { "Again!", "Never stand on a twelve, that's my rule.", "Throw, you coward. Me. I meant me." },
            Breaks = new[] { "Mutiny!", "The bones hate me." },
            Wins = new[] { "Ha! Pay up, the lot of you.", "Fortune favours the dead." },
            Stands = new[] { "Fine. I stand. Under protest." }
        });
        ghosts.Add(new Ghost
        {
            Id = "crane", Name = "The Widow Crane", Species = "starbloom", Pouch = 3, StandsAt = 11, Colour = new Color(.85f, .7f, 1f),
            Throws = new[] { "Hm.", "If I must.", "The bones are honest. It's the rest of you." },
            Breaks = new[] { "How vulgar.", "I meant to do that." },
            Wins = new[] { "As expected.", "Do sit up straight when you lose." },
            Stands = new[] { "Enough.", "I'll stand. Someone here should." }
        });

        Material shared = Resources.Load<Material>("Ghost");
        for (int i = 0; i < ghosts.Count; i++) Build(ghosts[i], seats[i], shared);

        var seat = new GameObject("Empty chair");
        seat.transform.SetParent(playerSeat, false);
        seat.transform.position = playerSeat.position + Vector3.up * .7f;
        var box = seat.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(.8f, 1f, .8f);
        seat.AddComponent<GhostSeat>().Table = this;
        seatShape = box;
        SetReveal(0f);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        foreach (Ghost ghost in ghosts)
            if (ghost.Look != null) Destroy(ghost.Look);
    }

    private void Update()
    {
        // Once laid to rest with Liquid Fate, the chairs are only chairs.
        bool sight = PlayerEffects.Instance != null && PlayerEffects.Instance.Has(PotionEffect.SpiritSight) && UncleEnding.Fate != "rest";
        float target = sight ? 1f : 0f;
        if (!Mathf.Approximately(reveal, target)) SetReveal(Mathf.MoveTowards(reveal, target, Time.unscaledDeltaTime * RevealSpeed));

        if (reveal <= 0f) return;
        for (int i = 0; i < ghosts.Count; i++)
        {
            Ghost ghost = ghosts[i];
            // A slow bob, out of step with the others.
            ghost.Body.localPosition = Vector3.up * (.03f * Mathf.Sin(Time.time * 1.1f + i * 2.1f));
            ghost.Speech.alpha = Time.unscaledTime < ghost.SpeechUntil ? reveal : 0f;
            ghost.Speech.transform.rotation = Camera.main != null ? Quaternion.LookRotation(ghost.Speech.transform.position - Camera.main.transform.position) * Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
        }

        if (!ShopMenus.IsOpen && Time.unscaledTime > nextIdle)
        {
            nextIdle = Time.unscaledTime + 7f;
            if (Wins == 0 && !ShopProgress.Has(GreetedKey))
            {
                ShopProgress.Record(GreetedKey);
                Say(0, "Oh! The new one can see us. Alderwick's family, I'd wager. Sit, sit. We're one short since he went.", 7f);
            }
            else Say(idleIndex % 3, Idle[idleIndex++ % Idle.Length], 5f);
        }
    }

    private void SetReveal(float value)
    {
        reveal = value;
        foreach (Ghost ghost in ghosts)
        {
            ghost.Look.SetFloat(RevealId, value);
            ghost.Body.gameObject.SetActive(value > 0f);
        }
        if (seatShape != null) seatShape.enabled = value > .5f;
    }

    /// <summary>The ghosts' last game: they leave their pouches on the table and go.</summary>
    internal void LayToRest()
    {
        foreach (Ghost ghost in ghosts)
        {
            int left = Left(ghost);
            if (left <= 0) continue;
            ShopProgress.ChangeRareStock(ghost.Species, left);
            PlayerPrefs.SetInt(PaidPrefix + ghost.Id, ghost.Pouch);
        }
        PlayerPrefs.Save();
        PlaytestLog.Event("Ghosts", "Laid to rest");
    }

    /// <summary>Opens a round of Bones. Only possible while the ghosts can be seen.</summary>
    internal void Sit()
    {
        if (!IsSeen) return;
        PlaytestLog.Event("Station", "Ghost table: sat down");
        ShopMenus.OpenBones(this);
    }

    internal BonesGame NewRound() => new BonesGame(ghosts.Select(ghost => (ghost.Name, ghost.StandsAt)), () => Random.Range(1, BonesGame.Sides + 1));

    internal string RulesLine => "Bones. Two each to start, then throw another or stand. Over thirteen and your hand breaks. We throw first, you throw last, and the living win ties.";

    internal string LineFor(int ghost, string[] lines) => lines[Random.Range(0, lines.Length)];

    /// <summary>Records a finished round. Returns what the player is told, with any winnings and secrets.</summary>
    internal string Settle(BonesGame game)
    {
        BonesGame.Player winner = game.Winner;
        if (winner == null) return "Nobody wins this one. The bones go back in the cup.";
        if (!winner.IsPerson)
        {
            Ghost ghost = ghosts.First(candidate => candidate.Name == winner.Name);
            PlaytestLog.Event("Ghosts", $"{ghost.Name} won with {winner.Total}");
            return $"{ghost.Name} wins with {winner.Total}. \"{LineFor(0, ghost.Wins)}\"";
        }

        PlayerPrefs.SetInt(WinsKey, Wins + 1);
        string reward = string.Empty;
        Ghost payer = Enumerable.Range(0, ghosts.Count).Select(i => ghosts[(Wins - 1 + i) % ghosts.Count]).FirstOrDefault(ghost => Left(ghost) > 0);
        if (payer != null)
        {
            PlayerPrefs.SetInt(PaidPrefix + payer.Id, PlayerPrefs.GetInt(PaidPrefix + payer.Id) + 1);
            ShopProgress.ChangeRareStock(payer.Species, 1);
            reward = $"\n{payer.Name} pushes over a {RareIngredients.DisplayName(payer.Species)}. It is on your rack.";
        }
        PlayerPrefs.Save();
        string secret = Wins <= Secrets.Length ? $"\n\n{ghosts[Secrets[Wins - 1].Ghost].Name}: \"{Secrets[Wins - 1].Line}\"" : string.Empty;
        PlaytestLog.Event("Ghosts", $"Won a round with {winner.Total}, win {Wins}{(payer != null ? $", paid {payer.Species}" : string.Empty)}");
        return $"You win with {winner.Total}.{reward}{secret}";
    }

    /// <summary>Shows a line above a ghost's head.</summary>
    internal void Say(int ghost, string line, float seconds = 4f)
    {
        Ghost speaker = ghosts[ghost];
        speaker.Speech.text = line;
        speaker.SpeechUntil = Time.unscaledTime + seconds;
    }

    private static int Left(Ghost ghost) => ghost.Pouch - PlayerPrefs.GetInt(PaidPrefix + ghost.Id);

    // ---------------------------------------------------------------- looks

    private void Build(Ghost ghost, Transform seat, Material shared)
    {
        var root = new GameObject(ghost.Name).transform;
        root.SetParent(transform, false);
        // Sat on the chair, facing the middle of the table.
        Vector3 inward = Vector3.ProjectOnPlane(transform.position - seat.position, Vector3.up);
        // A little forward of the chair, so the sheet does not pass through its back.
        root.position = seat.position + inward.normalized * .12f + Vector3.up * .42f;
        root.rotation = Quaternion.LookRotation(inward.sqrMagnitude > .001f ? inward : Vector3.forward);
        root.localScale = Vector3.one * GhostScale;

        ghost.Body = new GameObject("Body").transform;
        ghost.Body.SetParent(root, false);
        ghost.Look = new Material(shared);
        ghost.Look.SetColor(ColorId, ghost.Colour * .8f);
        ghost.Look.SetColor(RimId, Color.Lerp(ghost.Colour, Color.white, .6f));

        Part(ghost, "Sheet", Lathe(new[]
        {
            new Vector2(.30f, 0f), new Vector2(.27f, .2f), new Vector2(.22f, .45f), new Vector2(.21f, .62f),
            new Vector2(.16f, .74f), new Vector2(.17f, .84f), new Vector2(.15f, .96f), new Vector2(.09f, 1.04f), new Vector2(0f, 1.07f)
        }, 14, .035f), Vector3.zero, Quaternion.identity);
        // Arms reach for the bones on the table.
        Mesh arm = Lathe(new[] { new Vector2(.05f, 0f), new Vector2(.045f, .2f), new Vector2(.035f, .34f), new Vector2(0f, .37f) }, 6, 0f);
        Part(ghost, "Arm", arm, new Vector3(-.17f, .62f, .04f), Quaternion.Euler(60f, 0f, 12f));
        Part(ghost, "Arm", arm, new Vector3(.17f, .62f, .04f), Quaternion.Euler(60f, 0f, -12f));
        Mesh eye = Lathe(new[] { new Vector2(.022f, -.03f), new Vector2(.028f, 0f), new Vector2(.022f, .03f), new Vector2(0f, .033f) }, 6, 0f);
        Part(ghost, "Eye", eye, new Vector3(-.055f, .9f, .14f), Quaternion.identity, 3f);
        Part(ghost, "Eye", eye, new Vector3(.055f, .9f, .14f), Quaternion.identity, 3f);

        switch (ghost.Id)
        {
            case "maud":
                Part(ghost, "Bun", Lathe(new[] { new Vector2(.06f, -.05f), new Vector2(.08f, 0f), new Vector2(.06f, .05f), new Vector2(0f, .06f) }, 8, 0f),
                    new Vector3(0f, .98f, -.1f), Quaternion.identity);
                break;
            case "pike":
                Part(ghost, "Hat", Lathe(new[] { new Vector2(.3f, 0f), new Vector2(.12f, .02f), new Vector2(.11f, .14f), new Vector2(0f, .16f) }, 10, 0f),
                    new Vector3(0f, 1.0f, 0f), Quaternion.Euler(-6f, 0f, 0f));
                break;
            case "crane":
                Part(ghost, "Veil", Lathe(new[] { new Vector2(.2f, -.3f), new Vector2(.17f, 0f), new Vector2(.08f, .26f), new Vector2(0f, .32f) }, 10, .02f),
                    new Vector3(0f, .9f, -.03f), Quaternion.identity);
                break;
        }

        var speech = new GameObject("Speech").AddComponent<TextMeshPro>();
        speech.transform.SetParent(root, false);
        speech.transform.localPosition = Vector3.up * 1.45f;
        speech.fontSize = 1.1f;
        speech.rectTransform.sizeDelta = new Vector2(1.6f, 1f);
        speech.alignment = TextAlignmentOptions.Bottom;
        speech.color = Color.Lerp(ghost.Colour, Color.white, .5f);
        speech.alpha = 0f;
        ghost.Speech = speech;
    }

    private static void Part(Ghost ghost, string name, Mesh mesh, Vector3 position, Quaternion rotation, float brightness = 1f)
    {
        var part = new GameObject(name);
        part.transform.SetParent(ghost.Body, false);
        part.transform.localPosition = position;
        part.transform.localRotation = rotation;
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = part.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        if (brightness == 1f) renderer.sharedMaterial = ghost.Look;
        else
        {
            // The eyes glow brighter than the sheet.
            var eyes = new MaterialPropertyBlock();
            renderer.sharedMaterial = ghost.Look;
            eyes.SetColor(ColorId, Color.white * brightness);
            eyes.SetColor(RimId, Color.white * brightness);
            renderer.SetPropertyBlock(eyes);
        }
    }

    /// <summary>Spins a side profile (radius, height) around the up axis. Wave ripples the bottom ring into a hem.</summary>
    private static Mesh Lathe(Vector2[] profile, int sides, float wave)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (int ring = 0; ring < profile.Length; ring++)
            for (int side = 0; side <= sides; side++)
            {
                float angle = side * Mathf.PI * 2f / sides;
                float radius = profile[ring].x * (ring == 0 ? 1f + Mathf.Sin(angle * 5f) * wave * 4f : 1f);
                float y = profile[ring].y + (ring == 0 ? Mathf.Sin(angle * 5f) * wave : 0f);
                vertices.Add(new Vector3(Mathf.Sin(angle) * radius, y, Mathf.Cos(angle) * radius));
            }
        for (int ring = 0; ring < profile.Length - 1; ring++)
            for (int side = 0; side < sides; side++)
            {
                int a = ring * (sides + 1) + side, b = a + sides + 1;
                triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
            }
        var mesh = new Mesh { name = "Ghost part" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}

