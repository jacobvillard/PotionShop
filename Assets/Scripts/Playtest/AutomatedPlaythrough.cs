#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Plays a new game from the first potion to the last with the real stations, customers and portal, and lets
/// PlaytestLog write down what happened. Walking and handling take as long as they would for a person who knows
/// what to do, so the times are a lower bound. In the worlds it really walks, which finds places nobody can reach.
/// Started from Tools/Potion Shop/Run Automated Playtest. Editor only.
/// </summary>
internal sealed class AutomatedPlaythrough : MonoBehaviour
{
    private const float WalkSpeed = 3.6f, GrabSeconds = .7f, PlaceSeconds = .9f, ReadSeconds = 14f, NeedleSeconds = 7f;
    private const float GiveUpAfter = 120f;
    private static readonly Vector3 Workspot = new Vector3(-6.4f, 1.0f, 4.05f);
    private static readonly Vector3 TripodSeat = new Vector3(-5.52f, 1.2f, 3.39f);
    private static readonly Vector3 CounterSide = new Vector3(3.6f, 0f, 4.9f);

    internal static float Speed = 8f;
    internal static float StopAfterSeconds = float.PositiveInfinity;
    /// <summary>Opens every formula and only visits the worlds, twice each.</summary>
    internal static bool WorldsOnly;
    internal static bool IsDone { get; set; }

    private PlayerController player;
    private PlayerInteraction hands;
    private PotionRecipeBook book;
    private readonly Dictionary<string, PotionBottle> shelf = new Dictionary<string, PotionBottle>(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> failed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly List<Rigidbody> tools = new List<Rigidbody>();
    private Cauldron cauldron;
    private bool ok;
    private float speed;

    internal static void Begin()
    {
        IsDone = false;
        new GameObject("Automated playthrough").AddComponent<AutomatedPlaythrough>();
    }

    private void Awake() => Application.runInBackground = true;

    private void OnDestroy() => Time.timeScale = 1f;

    private IEnumerator Start()
    {
        player = PlayerController.Instance;
        hands = PlayerEffects.Instance.Interaction;
        book = Resources.Load<PotionRecipeBook>("PotionRecipeBook");
        speed = Speed;
        ShopProgress.Record(ShopProgress.Will);
        yield return null;
        Time.timeScale = speed;

        if (WorldsOnly)
        {
            foreach (PotionLook look in PotionCatalog.All) PotiondexProgress.MarkBrewed(look.Recipe);
            for (int trip = 0; trip < 2; trip++)
                foreach (WorldInfo world in WorldCatalog.All) yield return Gather(world.Species[0]);
            Time.timeScale = 1f;
            IsDone = true;
            yield break;
        }

        int idle = 0;
        while (Time.timeSinceLevelLoad < StopAfterSeconds)
        {
            yield return ApplyEnchantments();
            Customer waiting = CustomerDirector.Instance.Current;
            if (waiting != null && waiting.Request != null && !failed.Contains(waiting.Request.Potion))
            {
                string wanted = waiting.Request.Potion;
                if (!shelf.ContainsKey(wanted)) yield return Brew(wanted);
                if (shelf.ContainsKey(wanted)) yield return Serve(waiting, wanted);
                idle = 0;
                continue;
            }

            string next = PotiondexGraph.All.Where(PotiondexGraph.IsAvailable).Select(entry => entry.Recipe)
                .Where(recipe => !PotiondexProgress.HasBrewed(recipe) && !failed.Contains(recipe))
                .OrderBy(recipe => Missing(recipe).Sum(need => need.Value)).FirstOrDefault();
            if (next != null)
            {
                yield return Brew(next);
                idle = 0;
                continue;
            }

            if (CustomerDirector.NextStory() == null || ++idle > 40) break;
            CustomerDirector.Instance.SkipWait();
            yield return new WaitForSeconds(5f);
        }

        int brewed = PotiondexGraph.All.Count(entry => PotiondexProgress.HasBrewed(entry.Recipe));
        PlaytestLog.Event("Note", $"Finished: {brewed} of {PotiondexGraph.All.Count()} formulas, renown {ShopProgress.Renown}, " +
            $"stories left {CustomerStories.Load().customers.Sum(story => story.visits.Length - ShopProgress.StoryStep(story.id))}, " +
            $"could not brew: {(failed.Count == 0 ? "nothing" : string.Join(", ", failed))}");
        Time.timeScale = 1f;
        IsDone = true;
    }

    // ---------------------------------------------------------------- brewing

    private IEnumerator Brew(string recipeName)
    {
        float started = Time.time;
        PotionRecipe recipe = book.FindByName(recipeName);
        for (int trip = 0; trip < 6 && Missing(recipeName).Count > 0; trip++)
            yield return Gather(Missing(recipeName).Keys.First());
        if (Missing(recipeName).Count > 0)
        {
            Fail(recipeName, $"missing {string.Join(", ", Missing(recipeName).Select(need => $"{need.Value} {need.Key}"))}");
            yield break;
        }

        yield return TakeCauldron();
        if (cauldron == null) { Fail(recipeName, "no empty cauldron"); yield break; }

        foreach (LiquidRequirement liquid in recipe.liquids.OrderBy(entry => entry.ingredient))
        {
            if (liquid.ingredient == LiquidIngredient.Water) yield return FillWithWater();
            else yield return Dispense(liquid.ingredient);
            if (!ok) { Fail(recipeName, $"{liquid.ingredient} did not pour"); yield break; }
        }

        foreach (string essence in recipe.additionalIngredients.Select(entry => entry.ingredientId).Where(id => id.StartsWith("essence_")))
        {
            yield return Distil(essence == "essence_honey" ? LiquidIngredient.Honey : LiquidIngredient.Milk);
            if (!ok) { Fail(recipeName, $"{essence} was not distilled"); yield break; }
        }

        yield return Carry(cauldron.transform, Workspot, true);
        var ids = new List<string>();
        foreach (PetalRequirement petal in recipe.petals)
            for (int i = 0; i < petal.amount; i++) ids.Add($"petal:{petal.type}:{petal.state}");
        foreach (AdditionalIngredientRequirement extra in recipe.additionalIngredients.Where(entry => !entry.ingredientId.StartsWith("essence_")))
            for (int i = 0; i < extra.amount; i++) ids.Add(extra.ingredientId);

        // A person dries or cooks a batch together instead of one piece at a time.
        foreach (IGrouping<string, string> kind in ids.GroupBy(id => id))
        {
            yield return Prepare(kind.Key, kind.Count());
            if (!ok) { Fail(recipeName, $"could not prepare {kind.Key}"); yield break; }
        }

        if (recipe.requiresBoiled)
        {
            yield return Learn("tripod");
            yield return Carry(cauldron.transform, TripodSeat, true);
            yield return Until(() => cauldron.IsBoiled, 40f);
            if (!cauldron.IsBoiled) { Fail(recipeName, "did not boil"); yield break; }
        }

        yield return Learn("staff");
        yield return new WaitForSeconds(4f);
        Vector3 place = cauldron.transform.position;
        cauldron.GetStaffedBiatch();
        yield return null;
        PotionBottle bottle = FindObjectsByType<PotionBottle>().Where(found => found.RecipeName == recipeName)
            .OrderBy(found => (found.transform.position - place).sqrMagnitude).FirstOrDefault();
        if (!PotiondexProgress.HasBrewed(recipeName) || bottle == null) { Fail(recipeName, "the staff made nothing"); yield break; }
        cauldron = null;
        shelf[recipeName] = bottle;
        // On the shop counter, out of the way of the tripods.
        yield return Carry(bottle.transform, CounterSide + new Vector3(shelf.Count % 8 * .25f, 1.15f, -.9f), true);
        PlaytestLog.Event("Note", $"{recipeName} took {PlaytestLog.Clock(Time.time - started)} from start to bottle");
    }

    private void Fail(string recipe, string reason)
    {
        failed.Add(recipe);
        if (cauldron != null) Destroy(cauldron.gameObject);
        cauldron = null;
        PlaytestLog.Event("Problem", $"{recipe}: {reason}");
    }

    /// <summary>Rare units the recipe needs beyond the rack's stock.</summary>
    private Dictionary<string, int> Missing(string recipeName)
    {
        return book.FindByName(recipeName).additionalIngredients
            .Select(entry => (species: entry.ingredientId.Split(':').ElementAtOrDefault(1), entry.amount))
            .Where(entry => entry.species != null && RareIngredients.All.Contains(entry.species))
            .GroupBy(entry => entry.species)
            .Select(group => (group.Key, need: group.Sum(entry => entry.amount) - ShopProgress.RareStock(group.Key)))
            .Where(entry => entry.need > 0).ToDictionary(entry => entry.Key, entry => entry.need);
    }

    private IEnumerator TakeCauldron()
    {
        cauldron = FreeCauldron();
        if (cauldron == null)
        {
            RegenCupboard cupboard = Cupboard("TableSink");
            yield return WalkTo(cupboard.transform.position);
            yield return new WaitForSeconds(3f);
            PlaytestLog.Event("Station", "Sink cupboard: refilled with cauldrons");
            cupboard.GetStaffedBiatch();
            yield return new WaitForSeconds(6f);
            cauldron = FreeCauldron();
        }
    }

    private static Cauldron FreeCauldron() => FindObjectsByType<Cauldron>()
        .Where(found => found.IsEmpty && !found.IsBeingFilled && !found.IsLockedInEssenceSlot && !found.IsBoiling && found.CanLockInSink)
        .OrderBy(found => Vector3.Distance(found.transform.position, new Vector3(-8.3f, .5f, 5f))).FirstOrDefault();

    private IEnumerator FillWithWater()
    {
        yield return Learn("sink");
        var sink = FindAnyObjectByType<Sink>();
        yield return Carry(cauldron.transform, sink.GetComponent<Collider>().bounds.center, false);
        yield return Until(() => sink.HasLockedObject, 5f);
        FindAnyObjectByType<SinkTap>().Interact();
        yield return Until(() => cauldron.GetRemainingCapacity(LiquidIngredient.Water) <= .001f && !sink.IsFilling, 30f);
        ok = cauldron.GetRemainingCapacity(LiquidIngredient.Water) <= .001f && sink.TryRemoveObject();
    }

    private IEnumerator Dispense(LiquidIngredient liquid)
    {
        yield return Learn("dispenser");
        DripDispenser dispenser = FindObjectsByType<DripDispenser>().OrderBy(found => found.transform.position.x)
            .ElementAt(liquid == LiquidIngredient.Honey ? 0 : 1);
        DripJarSlot slot = FindObjectsByType<DripJarSlot>().OrderBy(found => Vector3.Distance(found.transform.position, dispenser.transform.position)).First();
        yield return FitJar(slot, liquid);
        if (!ok) yield break;
        Vector3 under = dispenser.transform.position;
        Physics.Raycast(under + Vector3.down * .12f, Vector3.down, out RaycastHit floor, 1f, ~0, QueryTriggerInteraction.Ignore);
        under.y = floor.point.y + .09f;
        yield return Carry(cauldron.transform, under, true);
        dispenser.Interact();
        yield return Until(() => cauldron.GetRemainingCapacity(liquid) <= .001f && !dispenser.IsDispensing, 30f);
        ok = cauldron.GetRemainingCapacity(liquid) <= .001f;
    }

    private IEnumerator Distil(LiquidIngredient liquid)
    {
        yield return Learn("extractor");
        var place = FindAnyObjectByType<EssenceCauldronSlot>();
        DripJarSlot slot = FindObjectsByType<DripJarSlot>().OrderBy(found => Vector3.Distance(found.transform.position, place.transform.position)).First();
        yield return FitJar(slot, liquid);
        if (!ok) yield break;
        yield return Carry(cauldron.transform, place.GetComponent<Collider>().bounds.center, false);
        yield return Until(() => place.LockedCauldron == cauldron, 5f);
        if (place.LockedCauldron != cauldron) { ok = false; yield break; }
        string id = $"essence_{liquid.ToString().ToLowerInvariant()}";
        var needle = FindAnyObjectByType<EssenceNeedleController>();
        // Finding the marker by hand takes a few tries. The Seeking Needle enchantment does it alone.
        if (!ShopProgress.Has(EnchantmentCatalog.AutoNeedle)) yield return new WaitForSeconds(NeedleSeconds);
        float until = Time.time + 60f;
        while (cauldron.GetAdditionalIngredientAmount(id) == 0 && Time.time < until)
        {
            if (!needle.IsAligned && !cauldron.IsBeingFilled) needle.SeekTarget(Time.deltaTime);
            yield return null;
        }
        ok = cauldron.GetAdditionalIngredientAmount(id) > 0;
        yield return null;
        place.TryRemoveCauldron();
        yield return Carry(cauldron.transform, Workspot, true);
    }

    private IEnumerator FitJar(DripJarSlot slot, LiquidIngredient liquid)
    {
        ok = false;
        IngredientJar current = slot.LockedJar;
        if (current != null && current.Ingredient == liquid && current.RemainingAmount >= .5f) { ok = true; yield break; }
        if (current != null)
        {
            if (!slot.TryRemoveJar()) yield break;
            yield return new WaitForSeconds(GrabSeconds);
            if (current.RemainingAmount < .5f) Destroy(current.gameObject);
            else yield return Carry(current.transform, new Vector3(-7.3f, 1.1f, 2f), true);
        }

        for (int attempt = 0; attempt < 2; attempt++)
        {
            IngredientJar jar = FindObjectsByType<IngredientJar>()
                .Where(found => found.Ingredient == liquid && !found.IsLocked && found.RemainingAmount >= .5f)
                .OrderBy(found => Vector3.Distance(found.transform.position, slot.transform.position)).FirstOrDefault();
            if (jar != null)
            {
                yield return Carry(jar.transform, slot.GetComponent<Collider>().bounds.center, false);
                yield return Until(() => slot.LockedJar == jar, 5f);
                ok = slot.LockedJar == jar;
                yield break;
            }
            RegenCupboard cupboard = Cupboard(liquid == LiquidIngredient.Honey ? "HoneyCupboard" : "WoodCupboard03");
            yield return WalkTo(cupboard.transform.position);
            yield return new WaitForSeconds(3f);
            PlaytestLog.Event("Station", $"{liquid} cupboard: refilled with jars");
            cupboard.GetStaffedBiatch();
            yield return new WaitForSeconds(6f);
        }
    }

    private static RegenCupboard Cupboard(string objectName) => FindObjectsByType<RegenCupboard>().First(found => found.name == objectName);

    // ---------------------------------------------------------------- ingredients

    /// <summary>Makes this many of one ingredient and puts them all in the cauldron.</summary>
    private IEnumerator Prepare(string id, int amount)
    {
        string[] parts = id.Split(':');
        bool flower = parts[0] == "petal" || !RareIngredients.All.Contains(parts[1]);
        string state = parts[2].ToLowerInvariant();
        bool dust = state == "dust";
        int batch = dust ? flower ? 3 : 1 : Mathf.Min(amount, 4);

        for (int made = 0; made < amount; made += dust ? 1 : batch)
        {
            if (!dust) batch = Mathf.Min(batch, amount - made);
            var pieces = new List<Petal>();
            while (pieces.Count < batch)
            {
                Petal piece = null;
                if (flower) yield return Pick(parts[1], pieces, found => piece = found);
                else yield return TakeFromRack(parts[1], found => piece = found);
                if (piece == null) { ok = false; yield break; }
                pieces.Add(piece);
            }

            if (state == "dried") yield return Dry(pieces);
            else if (state == "cooked") yield return Cook(pieces);
            else ok = true;
            if (!ok) yield break;

            if (dust)
            {
                yield return Grind(pieces);
                if (!ok) yield break;
                MortarDust bowl = FindObjectsByType<MortarDust>().FirstOrDefault(found => found.CauldronIngredientId == id);
                if (bowl == null) { ok = false; yield break; }
                yield return Deposit(bowl);
            }
            else foreach (Petal piece in pieces) yield return Deposit(piece);
            if (!ok) yield break;
        }
        ok = cauldron.GetAdditionalIngredientAmount(id) == amount;
    }

    private IEnumerator Pick(string flower, List<Petal> taken, Action<Petal> found)
    {
        yield return Learn("garden");
        string type = flower.Replace("-", "");
        float until = Time.time + GiveUpAfter * 2f;
        bool waited = false;
        while (Time.time < until)
        {
            Petal loose = FindObjectsByType<Petal>().FirstOrDefault(petal => !petal.IsRare && petal.State == PetalState.Fresh &&
                !taken.Contains(petal) && petal.name.Contains("(Clone)") && string.Equals(petal.Type.ToString(), type, StringComparison.OrdinalIgnoreCase));
            if (loose != null)
            {
                found(loose);
                yield return new WaitForSeconds(GrabSeconds);
                yield break;
            }
            string plantName = type.Equals("rose", StringComparison.OrdinalIgnoreCase) ? "Red Roses 2" : type.StartsWith("pink", StringComparison.OrdinalIgnoreCase) ? "Daisy 1 Pink" : "Daisy 1 White";
            PlantPetal plant = FindObjectsByType<PlantPetal>().First(candidate => candidate.name == plantName);
            yield return WalkTo(plant.transform.position);
            int before = FindObjectsByType<Petal>().Length;
            plant.Interact();
            yield return null;
            if (FindObjectsByType<Petal>().Length > before) continue;
            if (!waited) PlaytestLog.Event("Note", $"Waiting for {plantName} to regrow");
            waited = true;
            yield return new WaitForSeconds(3f);
        }
    }

    private IEnumerator TakeFromRack(string species, Action<Petal> found)
    {
        yield return Learn("rack");
        IngredientRackSlot slot = FindObjectsByType<IngredientRackSlot>().First(candidate => candidate.name == species);
        yield return WalkTo(slot.transform.position);
        if (hands.IsHoldingObject) hands.Drop();
        slot.Interact();
        yield return null;
        Petal petal = FindObjectsByType<Petal>().FirstOrDefault(candidate => candidate.RareSpecies == species && hands.IsHolding(candidate.GetComponent<Rigidbody>()));
        if (hands.IsHoldingObject) hands.Drop();
        if (petal != null) yield return Carry(petal.transform, Workspot + new Vector3(.3f, .1f, .25f), true);
        found(petal);
    }

    private IEnumerator Dry(List<Petal> pieces)
    {
        yield return Learn("drying");
        Vector3 box = FindAnyObjectByType<PetalDryingBox>().GetComponent<Collider>().bounds.center;
        for (int i = 0; i < pieces.Count; i++)
            yield return Carry(pieces[i].transform, box + new Vector3((i - 1.5f) * .12f, 0f, 0f), true);
        yield return Until(() => pieces.All(piece => piece.State == PetalState.Dried), 60f);
        ok = pieces.All(piece => piece.State == PetalState.Dried);
    }

    private IEnumerator Cook(List<Petal> pieces)
    {
        yield return Learn("oven");
        Tray tray = FindObjectsByType<Tray>().OrderBy(found => Vector3.Distance(found.transform.position, new Vector3(-5.3f, .83f, 4.46f))).First();
        Vector3 home = tray.transform.position;
        for (int i = 0; i < pieces.Count; i++)
        {
            yield return Carry(pieces[i].transform, home + new Vector3((i % 2 - .5f) * .05f, .03f, (i / 2 - .5f) * .05f), false);
            yield return Until(() => pieces[i].GetComponent<Cookable>().IsOnTray, 3f);
            if (!pieces[i].GetComponent<Cookable>().IsOnTray) { PlaytestLog.Event("Problem", "A petal did not stay on the tray"); ok = false; yield break; }
        }
        var oven = FindAnyObjectByType<TempOven>();
        BoxCollider mouth = oven.GetComponentInParent<BoxCollider>();
        yield return Carry(tray.transform, mouth.bounds.center, true);
        yield return Until(() => pieces.All(piece => piece.State == PetalState.Cooked), 90f);
        ok = pieces.All(piece => piece.State == PetalState.Cooked);
        yield return new WaitForSeconds(GrabSeconds);
        oven.Interact();
        if (hands.IsHoldingObject) hands.Drop();
        foreach (Petal piece in pieces) piece.GetComponent<Cookable>().RemoveFromTray();
        tray.transform.rotation = tray.GetConfiguredWorldRotation();
        yield return Carry(tray.transform, home, true);
        tray.GetComponent<Rigidbody>().isKinematic = false;
    }

    private IEnumerator Grind(List<Petal> pieces)
    {
        yield return Learn("mortar");
        var mortar = FindAnyObjectByType<MortarStation>();
        foreach (Petal piece in pieces)
        {
            yield return Carry(piece.transform, mortar.StagingSpot, false);
            MortarStation.TryStageDroppedIngredient(piece.GetComponent<Rigidbody>());
        }
        yield return new WaitForSeconds(1f + pieces.Count * 1.1f);
        mortar.LoadStaged();
        float until = Time.time + 40f;
        while (mortar.IsReadyToCrush && Time.time < until)
        {
            if (!ShopProgress.Has(EnchantmentCatalog.AutoMortar)) mortar.GrindByItself(Time.deltaTime);
            yield return null;
        }
        yield return Until(() => !mortar.IsCrushComplete, 10f);
        Rigidbody bowl = FindObjectsByType<MortarDust>().Select(found => found.GetComponent<Rigidbody>())
            .FirstOrDefault(found => mortar.TryCollectOutput(found, hands));
        ok = bowl != null;
        if (hands.IsHoldingObject) hands.Drop();
    }

    private IEnumerator Deposit(MonoBehaviour ingredient)
    {
        Collider mouth = cauldron.GetComponentInChildren<CauldronIngredientDeposit>().GetComponent<Collider>();
        string id = ((ICauldronIngredient)ingredient).CauldronIngredientId;
        int before = cauldron.GetAdditionalIngredientAmount(id);
        yield return Carry(ingredient.transform, mouth.bounds.center, false);
        yield return Until(() => ingredient == null, 4f);
        ok = cauldron.GetAdditionalIngredientAmount(id) == before + 1;
        if (!ok) PlaytestLog.Event("Problem", $"{id} did not go into the cauldron");
    }

    // ---------------------------------------------------------------- customers and enchantments

    private IEnumerator Serve(Customer customer, string potion)
    {
        yield return WalkTo(CounterSide);
        yield return Until(() => customer == null || customer.CanTalk, 40f);
        if (customer == null) yield break;
        customer.Interact();
        yield return new WaitForSeconds(5f);
        customer.Offer(shelf[potion], hands);
        shelf.Remove(potion);
        yield return Until(() => customer == null, 40f);
    }

    private IEnumerator ApplyEnchantments()
    {
        foreach (Enchantment item in EnchantmentCatalog.All.Where(item => item.CanApply).ToArray())
        {
            yield return new WaitForSeconds(3f);
            ShopProgress.Record(item.Key);
            PlaytestLog.Event("Enchantment", item.Name);
        }
    }

    /// <summary>Reads the first-use window the way a new player would meet it.</summary>
    private IEnumerator Learn(string station)
    {
        if (StationGuide.IsLearned(station)) yield break;
        StationMarker marker = FindObjectsByType<StationMarker>().FirstOrDefault(found => found.StationId == station);
        if (marker == null) { PlaytestLog.Event("Problem", $"No marker for {station}"); StationGuide.Learn(station); yield break; }
        yield return WalkTo(marker.transform.position);
        marker.Interact();
        yield return new WaitForSecondsRealtime(.15f);
        if (!ShopMenus.IsOpen) PlaytestLog.Event("Problem", $"The window for {station} did not open");
        ShopMenus.Close();
        yield return null;
        Time.timeScale = speed;
        yield return new WaitForSeconds(ReadSeconds);
    }

    // ---------------------------------------------------------------- worlds

    private IEnumerator Gather(string species)
    {
        yield return Learn("portal");
        PortalGate gate = PortalGate.Instance;
        WorldInfo target = WorldCatalog.WorldOf(species);
        yield return WalkTo(gate.transform.position + gate.transform.forward * 1.5f);
        for (int turn = 0; turn < 5 && gate.Selected != target; turn++)
        {
            gate.GetStaffedBiatch();
            yield return new WaitForSeconds(2f);
        }
        if (gate.Selected != target) { PlaytestLog.Event("Problem", $"The portal would not turn to {target.Name}"); yield break; }
        PlayerEffects.Instance.MoveTo(gate.GetComponentInChildren<PortalDoor>().transform.position);
        yield return Until(() => PortalGate.IsAway && player.enabled, 10f);
        if (!PortalGate.IsAway) { PlaytestLog.Event("Problem", "Walking into the portal did nothing"); yield break; }

        speed = Mathf.Min(Speed, 4f);
        Time.timeScale = speed;
        yield return new WaitForSeconds(2f);
        var map = new WalkMap(gate.World.transform, gate.World.GetComponentInChildren<PortalDoor>().transform.position);
        var left = new List<WildIngredient>(gate.World.GetComponentsInChildren<WildIngredient>());
        while (left.Count > 0)
        {
            WildIngredient wild = left.OrderBy(found => Vector3.Distance(found.transform.position, player.transform.position)).First();
            left.Remove(wild);
            yield return Catch(wild, map);
        }

        Vector3 home = gate.World.GetComponentInChildren<PortalDoor>().transform.position;
        // The doorway is only a hand deep, so walk right into it as a person would.
        yield return WalkInWorld(map, () => home, .08f, 60f);
        yield return Until(() => !PortalGate.IsAway, 3f);
        if (PortalGate.IsAway)
        {
            PlaytestLog.Event("Problem", $"Could not walk back to the portal in {target.Name} from {player.transform.position - gate.World.transform.position}, {(map.Find(player.transform.position, home) == null ? "no path" : "there is a path")}");
            gate.Leave();
        }
        yield return Until(() => !PortalGate.IsAway && player.enabled, 10f);
        speed = Speed;
        Time.timeScale = speed;
    }

    private IEnumerator Catch(WildIngredient wild, WalkMap map)
    {
        float started = Time.time;
        string species = wild.Species, name = RareIngredients.DisplayName(species);
        int before = ShopProgress.RareStock(species);
        bool everNear = false;
        var shape = wild.GetComponent<SphereCollider>();
        while (wild != null && Time.time - started < GiveUpAfter)
        {
            yield return WalkInWorld(map, () => wild != null ? wild.transform.position : player.transform.position, 1.5f, 40f);
            if (wild == null) break;
            Vector3 eyes = hands.PlayerCamera.transform.position;
            Vector3 point = wild.transform.TransformPoint(shape.center);
            bool near = Vector3.Distance(eyes, point) < 2.9f;
            everNear |= Vector3.ProjectOnPlane(eyes - point, Vector3.up).magnitude < 2.5f;
            if (near && shape.enabled) wild.Interact();
            yield return new WaitForSeconds(.5f);
        }
        if (ShopProgress.RareStock(species) > before)
            PlaytestLog.Event("Note", $"{name} took {Mathf.RoundToInt(Time.time - started)} s");
        else
            PlaytestLog.Event("Problem", $"{name} at {wild.transform.localPosition + wild.transform.parent.localPosition} was not caught in {GiveUpAfter:0} s. {(everNear ? "It was close enough but never ready." : "It could not be reached.")}");
    }

    /// <summary>Walks with the player's own collider. Nothing here jumps, because the player cannot.</summary>
    private IEnumerator WalkInWorld(WalkMap map, Func<Vector3> goal, float within, float giveUp)
    {
        var body = player.GetComponent<CharacterController>();
        float until = Time.time + giveUp, replan = 0f;
        List<Vector3> path = null;
        while (Time.time < until && PortalGate.IsAway && player.enabled)
        {
            Vector3 target = goal();
            if (Vector3.ProjectOnPlane(target - player.transform.position, Vector3.up).magnitude <= within) yield break;
            if (path == null || path.Count == 0 || Time.time > replan)
            {
                path = map.Find(player.transform.position, target);
                replan = Time.time + 2f;
                if (path == null) { yield return new WaitForSeconds(.5f); continue; }
            }
            Vector3 step = path.Count > 0 ? path[0] : target;
            Vector3 offset = Vector3.ProjectOnPlane(step - player.transform.position, Vector3.up);
            // Always gives the frame back. Without that, a step already underfoot is found again forever and freezes the Editor.
            if (offset.magnitude < .3f && path.Count > 0) { path.RemoveAt(0); yield return null; continue; }
            player.transform.rotation = Quaternion.LookRotation(offset);
            // Waits for the next stone to come up, as a person would.
            SinkingStone next = map.StoneAt(step);
            if (next != null && next != map.StoneAt(player.transform.position) && !next.IsSafe) { yield return null; continue; }
            body.Move(Vector3.ClampMagnitude(offset, WalkSpeed * 1.25f * Time.deltaTime));
            yield return null;
        }
    }

    /// <summary>Half-metre grid over a world. Two cells join when a person could step from one to the other.</summary>
    private sealed class WalkMap
    {
        private const float Cell = .5f, StepHeight = .5f;
        private const int Reach = 70;
        private readonly Dictionary<Vector2Int, float> heights = new Dictionary<Vector2Int, float>();
        private readonly Dictionary<Vector2Int, SinkingStone> stones = new Dictionary<Vector2Int, SinkingStone>();
        private readonly Vector3 origin;

        /// <summary>Maps the ground that can be walked to from where the player stands.</summary>
        internal WalkMap(Transform world, Vector3 portal)
        {
            origin = world.position;
            for (int x = -Reach; x <= Reach; x++)
                for (int z = -Reach; z <= Reach; z++)
                {
                    Vector3 top = origin + new Vector3(x * Cell, 12f, z * Cell);
                    // Under the arch, not over it.
                    if (Vector3.ProjectOnPlane(top - portal, Vector3.up).magnitude < 1.3f) top.y = PlayerController.Instance.transform.position.y + .3f;
                    foreach (RaycastHit hit in Physics.RaycastAll(top, Vector3.down, 15f, ~0, QueryTriggerInteraction.Ignore).OrderBy(hit => hit.distance))
                    {
                        if (hit.collider.GetComponentInParent<PlayerController>() != null || hit.normal.y < .7f) continue;
                        // Room for a person to stand.
                        if (Physics.CheckCapsule(hit.point + Vector3.up * .75f, hit.point + Vector3.up * 1.5f, .28f, ~0, QueryTriggerInteraction.Ignore) &&
                            Vector3.Distance(hit.point, PlayerController.Instance.transform.position) > 1.6f) continue;
                        var cell = new Vector2Int(x, z);
                        var stone = hit.collider.GetComponentInParent<SinkingStone>();
                        if (stone != null) stones[cell] = stone;
                        heights[cell] = hit.point.y + (stone != null ? stone.Dip : 0f);
                        break;
                    }
                }
            // Leaves out places nobody can walk to, such as the tops of rocks.
            Vector2Int first = Nearest(PlayerController.Instance.transform.position);
            var reached = new HashSet<Vector2Int> { first };
            var waiting = new Queue<Vector2Int>(reached);
            while (waiting.Count > 0)
            {
                Vector2Int here = waiting.Dequeue();
                for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        var next = new Vector2Int(here.x + dx, here.y + dz);
                        if (heights.TryGetValue(next, out float height) && Mathf.Abs(height - heights[here]) <= StepHeight && reached.Add(next)) waiting.Enqueue(next);
                    }
            }
            foreach (Vector2Int cell in heights.Keys.Where(cell => !reached.Contains(cell)).ToArray()) heights.Remove(cell);
        }

        /// <summary>The sinking stone at a point of a path, or null on firm ground.</summary>
        internal SinkingStone StoneAt(Vector3 point)
        {
            Vector3 local = (point - origin) / Cell;
            return stones.TryGetValue(new Vector2Int(Mathf.RoundToInt(local.x), Mathf.RoundToInt(local.z)), out SinkingStone stone) ? stone : null;
        }

        internal List<Vector3> Find(Vector3 from, Vector3 to)
        {
            Vector2Int start = Nearest(from), goal = Nearest(to);
            var cost = new Dictionary<Vector2Int, float> { [start] = 0f };
            var previous = new Dictionary<Vector2Int, Vector2Int>();
            var open = new SortedSet<(float, int, int)> { (0f, start.x, start.y) };
            while (open.Count > 0)
            {
                (float _, int x, int z) = open.Min;
                open.Remove(open.Min);
                var here = new Vector2Int(x, z);
                if (here == goal) break;
                for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        var next = new Vector2Int(x + dx, z + dz);
                        if (next == here || !heights.TryGetValue(next, out float height) || Mathf.Abs(height - heights[here]) > StepHeight) continue;
                        float spent = cost[here] + Mathf.Sqrt(dx * dx + dz * dz) + Crowding(next);
                        if (cost.TryGetValue(next, out float known) && known <= spent) continue;
                        cost[next] = spent;
                        previous[next] = here;
                        open.Add((spent + Vector2Int.Distance(next, goal), next.x, next.y));
                    }
            }
            if (start != goal && !previous.ContainsKey(goal)) return null;
            var path = new List<Vector3>();
            for (Vector2Int at = goal; at != start; at = previous[at]) path.Add(origin + new Vector3(at.x * Cell, 0f, at.y * Cell));
            path.Reverse();
            return path;
        }

        /// <summary>Prefers the middle of a path over its edge.</summary>
        private float Crowding(Vector2Int cell)
        {
            int open = 0;
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                    if (heights.ContainsKey(new Vector2Int(cell.x + dx, cell.y + dz))) open++;
            return (9 - open) * .25f;
        }

        private Vector2Int Nearest(Vector3 point)
        {
            Vector3 local = (point - origin) / Cell;
            return heights.Keys.OrderBy(cell => (cell - new Vector2(local.x, local.z)).sqrMagnitude).First();
        }
    }

    // ---------------------------------------------------------------- moving about

    /// <summary>Takes as long as the walk would, then stands beside the place.</summary>
    private IEnumerator WalkTo(Vector3 place)
    {
        float distance = Vector3.ProjectOnPlane(place - player.transform.position, Vector3.up).magnitude;
        if (distance < 1.6f) yield break;
        yield return new WaitForSeconds((distance - 1f) / WalkSpeed + .4f);
        var body = player.GetComponent<CharacterController>();
        float half = body.height * player.transform.localScale.y * .5f, radius = body.radius * player.transform.localScale.x;
        foreach (float reach in new[] { .9f, 1.2f, 1.6f })
            for (int i = 0; i < 16; i++)
            {
                Vector3 spot = place + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * reach;
                spot.y = half + .06f;
                Vector3 bend = Vector3.up * (half - radius);
                if (Physics.CheckCapsule(spot - bend, spot + bend, radius, ~0, QueryTriggerInteraction.Ignore)) continue;
                // Standing in the open portal would carry the player off to a world mid-brew.
                if (Physics.OverlapCapsule(spot - bend, spot + bend, radius + .3f, ~0, QueryTriggerInteraction.Collide).Any(hit => hit.GetComponent<PortalDoor>() != null)) continue;
                PlayerEffects.Instance.MoveTo(spot);
                player.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(place - spot, Vector3.up));
                yield break;
            }
    }

    private IEnumerator Carry(Transform thing, Vector3 to, bool hold)
    {
        yield return WalkTo(thing.position);
        yield return new WaitForSeconds(GrabSeconds);
        yield return WalkTo(to);
        yield return new WaitForSeconds(PlaceSeconds);
        if (thing == null) yield break;
        var body = thing.GetComponent<Rigidbody>();
        if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
        body.isKinematic = hold;
        if (thing.GetComponent<Cauldron>() != null) thing.rotation = Quaternion.Euler(-90f, 0f, 0f);
        thing.position = body.position = to;
        Physics.SyncTransforms();
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
    }

    private static IEnumerator Until(Func<bool> ready, float seconds)
    {
        float until = Time.time + seconds;
        while (!ready() && Time.time < until) yield return null;
    }
}
#endif
