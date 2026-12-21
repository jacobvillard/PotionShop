#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Films a short clip and a still of every station at work, for the first-use window and the journal.
/// Each clip is the real station doing the real thing, so record again after moving or changing one.
/// Started from Tools/Potion Shop/Record Station Clips. Editor only.
/// </summary>
internal sealed class StationFilm : MonoBehaviour
{
    private const int Width = 640, Height = 400, Rate = 24;
    internal const string Folder = "Assets/Resources/Stations";
    private const string Stills = "Library/StationFilmStills";

    internal static bool IsDone { get; set; }
    /// <summary>Empty films everything.</summary>
    internal static string Only = string.Empty;

    private Camera lens;
    private Light fill;
    private RenderTexture view;
    private Texture2D frame;
    private MediaEncoder encoder;
    private PlayerInteraction hands;
    private int frames;
    private string clip;

    internal static void Begin()
    {
        IsDone = false;
        new GameObject("Station film").AddComponent<StationFilm>();
    }

    private IEnumerator Start()
    {
        Application.runInBackground = true;
        ShopProgress.Record(ShopProgress.Will);
        hands = PlayerEffects.Instance.Interaction;
        // The player waits in the shop front, out of every picture.
        PlayerEffects.Instance.MoveTo(new Vector3(6f, 1f, 1f));
        foreach (StationInfo station in StationGuide.All) StationGuide.Learn(station.Id);
        CustomerDirector.Instance.enabled = false;

        view = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
        frame = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        lens = new GameObject("Lens").AddComponent<Camera>();
        lens.CopyFrom(hands.PlayerCamera);
        lens.targetTexture = view;
        lens.fieldOfView = 46f;
        lens.nearClipPlane = .05f;
        lens.enabled = false;
        lens.useOcclusionCulling = false;
        lens.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        fill = new GameObject("Fill light").AddComponent<Light>();
        fill.transform.SetParent(lens.transform, false);
        fill.color = new Color(1f, .86f, .68f);
        fill.range = 4f;
        fill.intensity = 0f;
        Time.captureDeltaTime = 1f / Rate;
        yield return new WaitForSeconds(1.5f);
        foreach (StationMarker marker in FindObjectsByType<StationMarker>()) marker.gameObject.SetActive(false);

        (string id, Func<IEnumerator> act)[] scenes =
        {
            ("sink", Sink), ("garden", Garden), ("drying", Drying), ("mortar", Mortar), ("oven", Oven), ("dispenser", Dispenser),
            ("extractor", Extractor), ("tripod", Tripod), ("detector", Detector), ("staff", Blast), ("rack", Rack), ("portal", Portal), ("disposal", Disposal)
        };
        foreach ((string id, Func<IEnumerator> act) in scenes)
        {
            if (Only.Length > 0 && !Only.Split(',').Contains(id)) continue;
            clip = id;
            yield return act();
            Cut();
            yield return new WaitForSeconds(.5f);
        }
        Time.captureDeltaTime = 0f;
        IsDone = true;
    }

    private void OnDestroy()
    {
        Time.captureDeltaTime = 0f;
        encoder?.Dispose();
    }

    // ---------------------------------------------------------------- filming

    private void Roll(Vector3 eye, Vector3 look, float extraLight = 0f)
    {
        fill.intensity = extraLight;
        lens.transform.position = eye;
        lens.transform.rotation = Quaternion.LookRotation(look - eye);
        var video = new VideoTrackAttributes
        {
            frameRate = new MediaRational(Rate), width = Width, height = Height, includeAlpha = false, bitRateMode = VideoBitrateMode.Medium
        };
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory(Stills);
        encoder = new MediaEncoder($"{Folder}/{clip}.mp4", video);
        frames = 0;
        StartCoroutine(Film());
    }

    private IEnumerator Film()
    {
        while (encoder != null)
        {
            yield return new WaitForEndOfFrame();
            if (encoder == null) yield break;
            lens.Render();
            RenderTexture.active = view;
            frame.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
            frame.Apply();
            encoder.AddFrame(frame);
            // A few stills to look the clips over without playing them.
            if (frames % (Rate * 2) == Rate) File.WriteAllBytes($"{Stills}/{clip}-{frames / Rate:00}.png", frame.EncodeToPNG());
            frames++;
        }
    }

    private void Cut()
    {
        if (encoder == null) return;
        encoder.Dispose();
        encoder = null;
        // The last frame shows the finished work. It is the station's picture on the enchantment squares.
        File.WriteAllBytes($"{Folder}/{clip}.jpg", frame.EncodeToJPG(85));
        Debug.Log($"Filmed {clip}: {frames / (float)Rate:0.0} s");
    }

    // ---------------------------------------------------------------- scenes

    private IEnumerator Sink()
    {
        Cauldron pot = EmptyCauldron();
        var sink = FindAnyObjectByType<Sink>();
        Vector3 lockAt = sink.GetComponent<Collider>().bounds.center;
        Roll(new Vector3(-7.25f, 1.55f, 4.75f), new Vector3(-8.35f, .85f, 5.35f));
        yield return Move(pot.transform, lockAt + Vector3.up * .12f, 1.5f, .45f);
        yield return Until(() => sink.HasLockedObject, 2f);
        yield return new WaitForSeconds(.5f);
        FindAnyObjectByType<SinkTap>().Interact();
        yield return Until(() => !sink.IsFilling, 14f);
        sink.TryRemoveObject();
        yield return Move(pot.transform, lockAt + new Vector3(.5f, .5f, -.2f), 1.2f, .1f);
        Hide(pot);
    }

    private IEnumerator Garden()
    {
        Roll(new Vector3(-4.35f, 1.5f, 4.75f), new Vector3(-4.43f, .98f, 5.8f), 2.5f);
        yield return new WaitForSeconds(1f);
        foreach (PlantPetal plant in FindObjectsByType<PlantPetal>().OrderByDescending(plant => plant.transform.position.x))
        {
            plant.Interact();
            yield return new WaitForSeconds(1.2f);
        }
        yield return new WaitForSeconds(1.5f);
    }

    private IEnumerator Drying()
    {
        Vector3 box = FindAnyObjectByType<PetalDryingBox>().GetComponent<Collider>().bounds.center;
        Petal[] petals = LoosePetals(PetalType.Rose, 2).Concat(LoosePetals(PetalType.PinkDaisy, 1)).ToArray();
        Roll(new Vector3(-6.55f, 1.55f, 5.05f), box);
        for (int i = 0; i < petals.Length; i++) yield return Move(petals[i].transform, box + new Vector3((i - 1) * .15f, 0f, -.04f), .8f, .3f);
        yield return Until(() => petals.All(petal => petal.State != PetalState.Fresh), 14f);
        yield return new WaitForSeconds(1.2f);
        foreach (Petal petal in petals) Destroy(petal.gameObject);
    }

    private IEnumerator Mortar()
    {
        var mortar = FindAnyObjectByType<MortarStation>();
        Petal[] petals = LoosePetals(PetalType.WhiteDaisy, 3);
        Roll(mortar.transform.position + new Vector3(.12f, .62f, .62f), mortar.transform.position + new Vector3(.02f, .04f, 0f));
        foreach (Petal petal in petals)
        {
            yield return Move(petal.transform, mortar.StagingSpot, .6f, .2f);
            petal.GetComponent<Rigidbody>().isKinematic = false;
            MortarStation.TryStageDroppedIngredient(petal.GetComponent<Rigidbody>());
        }
        yield return new WaitForSeconds(.7f);
        mortar.LoadStaged();
        yield return new WaitForSeconds(.4f);
        float until = Time.time + 12f;
        while (mortar.IsReadyToCrush && Time.time < until)
        {
            mortar.GrindByItself(Time.deltaTime);
            yield return null;
        }
        yield return Until(() => !mortar.IsCrushComplete, 6f);
        yield return new WaitForSeconds(1.2f);
        Cut();
        foreach (MortarDust bowl in FindObjectsByType<MortarDust>())
        {
            mortar.TryCollectOutput(bowl.GetComponent<Rigidbody>(), hands);
            if (hands.IsHoldingObject) hands.Drop();
            Destroy(bowl.gameObject);
        }
    }

    private IEnumerator Oven()
    {
        Tray tray = FindObjectsByType<Tray>().OrderBy(found => Vector3.Distance(found.transform.position, new Vector3(-5.3f, .83f, 4.46f))).First();
        Vector3 home = tray.transform.position;
        Petal[] petals = LoosePetals(PetalType.Rose, 2);
        for (int i = 0; i < petals.Length; i++)
        {
            yield return Move(petals[i].transform, home + new Vector3((i - .5f) * .06f, .04f, 0f), .1f, .1f);
            petals[i].GetComponent<Rigidbody>().isKinematic = false;
        }
        yield return new WaitForSeconds(.6f);
        var oven = FindAnyObjectByType<TempOven>();
        Vector3 mouth = oven.GetComponentInParent<BoxCollider>().bounds.center;
        Roll(new Vector3(-3.35f, 1.35f, 3.15f), new Vector3(-4.75f, .72f, 3.9f));
        tray.transform.position = mouth + new Vector3(.9f, .25f, 0f);
        yield return Move(tray.transform, mouth, 1.6f, .1f);
        yield return Until(() => petals.All(petal => petal.State == PetalState.Cooked), 11f);
        yield return new WaitForSeconds(1.5f);
        Cut();
        yield return Until(() => petals.All(petal => petal.State == PetalState.Cooked), 30f);
        oven.Interact();
        if (hands.IsHoldingObject) hands.Drop();
        foreach (Petal petal in petals) Destroy(petal.gameObject);
        tray.transform.position = home;
    }

    private IEnumerator Dispenser()
    {
        DripDispenser dispenser = FindObjectsByType<DripDispenser>().OrderBy(found => found.transform.position.x).First();
        DripJarSlot slot = FindObjectsByType<DripJarSlot>().OrderBy(found => Vector3.Distance(found.transform.position, dispenser.transform.position)).First();
        IngredientJar jar = Jar(LiquidIngredient.Honey);
        Cauldron pot = EmptyCauldron();
        Vector3 under = dispenser.transform.position;
        Physics.Raycast(under + Vector3.down * .12f, Vector3.down, out RaycastHit floor, 1f, ~0, QueryTriggerInteraction.Ignore);
        under.y = floor.point.y + .09f;
        jar.transform.position = slot.transform.position + new Vector3(.4f, .3f, .7f);
        pot.transform.position = under + new Vector3(.3f, .3f, .7f);
        Roll(dispenser.transform.position + new Vector3(.35f, .28f, 1.35f), dispenser.transform.position + new Vector3(0f, -.02f, 0f));
        yield return Move(jar.transform, slot.GetComponent<Collider>().bounds.center, 1.3f, .1f);
        yield return Move(pot.transform, under, 1.1f, .05f);
        yield return new WaitForSeconds(.4f);
        dispenser.Interact();
        yield return null;
        yield return Until(() => !dispenser.IsDispensing, 10f);
        yield return new WaitForSeconds(.8f);
        Cut();
        yield return Until(() => !dispenser.IsDispensing, 10f);
        slot.TryRemoveJar();
        Destroy(jar.gameObject);
        Hide(pot);
    }

    private IEnumerator Extractor()
    {
        var place = FindAnyObjectByType<EssenceCauldronSlot>();
        DripJarSlot slot = FindObjectsByType<DripJarSlot>().OrderBy(found => Vector3.Distance(found.transform.position, place.transform.position)).First();
        IngredientJar jar = Jar(LiquidIngredient.Honey);
        Cauldron pot = EmptyCauldron();
        pot.AddLiquid(LiquidIngredient.Water, 1f);
        jar.transform.position = slot.transform.position + new Vector3(.7f, .3f, .3f);
        pot.transform.position = place.transform.position + new Vector3(.7f, .3f, .2f);
        Roll(new Vector3(-7.05f, 1.6f, 3.15f), new Vector3(-8.15f, .98f, 2.65f));
        yield return Move(jar.transform, slot.GetComponent<Collider>().bounds.center, 1.2f, .1f);
        yield return Move(pot.transform, place.GetComponent<Collider>().bounds.center, 1.1f, .1f);
        yield return new WaitForSeconds(.4f);
        var needle = FindAnyObjectByType<EssenceNeedleController>();
        float until = Time.time + 16f;
        while (pot.GetAdditionalIngredientAmount("essence_honey") == 0 && Time.time < until)
        {
            if (!needle.IsAligned && !pot.IsBeingFilled) needle.SeekTarget(Time.deltaTime);
            yield return null;
        }
        yield return new WaitForSeconds(.8f);
        Cut();
        yield return Until(() => !pot.IsBeingFilled, 10f);
        place.TryRemoveCauldron();
        slot.TryRemoveJar();
        Destroy(jar.gameObject);
        Hide(pot);
    }

    private IEnumerator Tripod()
    {
        Cauldron pot = EmptyCauldron();
        pot.AddLiquid(LiquidIngredient.Water, 1f);
        var seat = new Vector3(-5.52f, 1.2f, 3.39f);
        foreach (Cauldron other in FindObjectsByType<Cauldron>().Where(other => Vector3.Distance(other.transform.position, seat) < .2f)) Hide(other);
        pot.transform.position = seat + new Vector3(.5f, .4f, -.4f);
        Roll(seat + new Vector3(.75f, .42f, -.95f), seat + new Vector3(0f, -.08f, 0f));
        yield return Move(pot.transform, seat, 1.4f, .1f);
        yield return Until(() => pot.IsBoiled, 12f);
        yield return new WaitForSeconds(1f);
        Hide(pot);
    }

    private IEnumerator Detector()
    {
        var board = FindAnyObjectByType<IngredientDetector>();
        Vector3 spot = board.GetComponentInChildren<Collider>().bounds.center;
        Cauldron pot = EmptyCauldron();
        pot.AddLiquid(LiquidIngredient.Water, 1f);
        pot.AddLiquid(LiquidIngredient.Honey, 1f);
        pot.TryAddPetal(LoosePetals(PetalType.Rose, 1)[0]);
        pot.transform.position = spot + new Vector3(-1.2f, -.3f, -.6f);
        Roll(new Vector3(-3.6f, 1.75f, spot.z + .35f), new Vector3(-1.3f, 1.45f, spot.z + .1f), .8f);
        yield return new WaitForSeconds(1f);
        yield return Move(pot.transform, spot, 1.5f, .1f);
        yield return new WaitForSeconds(2.6f);
        yield return Move(pot.transform, spot + new Vector3(-1.2f, -.3f, -.6f), 1.2f, .1f);
        yield return new WaitForSeconds(1f);
        Hide(pot);
    }

    private IEnumerator Blast()
    {
        Cauldron pot = EmptyCauldron();
        PotionRecipe health = Resources.Load<PotionRecipeBook>("PotionRecipeBook").FindByName("Health");
        foreach (LiquidRequirement liquid in health.liquids) pot.AddLiquid(liquid.ingredient, liquid.amount);
        foreach (Petal petal in LoosePetals(PetalType.Rose, 2))
        {
            petal.BeginDrying(this, 0f);
            pot.TryAddPetal(petal);
            Destroy(petal.gameObject);
        }
        pot.BeginBoiling();
        pot.FinishBoiling();
        var spot = new Vector3(-3.3f, .12f, 4.3f);
        pot.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        pot.transform.position = pot.GetComponent<Rigidbody>().position = spot;
        pot.GetComponent<Rigidbody>().isKinematic = true;

        var staff = FindAnyObjectByType<Staff>();
        var body = staff.GetComponent<Rigidbody>();
        Vector3 from = staff.transform.position;
        Quaternion lay = staff.transform.rotation;
        body.isKinematic = true;
        staff.transform.position = spot + new Vector3(-1.15f, .85f, -.6f);
        staff.transform.rotation = Quaternion.LookRotation(spot + Vector3.up * .02f - staff.transform.position);
        Roll(spot + new Vector3(.9f, .95f, -1.35f), spot + new Vector3(-.3f, .25f, 0f), 1f);
        yield return new WaitForSeconds(.8f);
        staff.Use();
        yield return Until(() => pot == null, 8f);
        yield return new WaitForSeconds(2.6f);
        Cut();
        foreach (PotionBottle bottle in FindObjectsByType<PotionBottle>().Where(bottle => Vector3.Distance(bottle.transform.position, spot) < 2f)) Destroy(bottle.gameObject);
        staff.transform.SetPositionAndRotation(from, lay);
        body.isKinematic = false;
    }

    private IEnumerator Rack()
    {
        foreach (string species in RareIngredients.All) ShopProgress.ChangeRareStock(species, 3);
        Transform rack = IngredientRack.Instance.transform;
        Roll(rack.position + rack.forward * 1.15f + Vector3.up * .75f, rack.position + Vector3.up * .08f, 2f);
        yield return new WaitForSeconds(1.4f);
        for (int i = 0; i < 2; i++)
        {
            IngredientRackSlot slot = FindObjectsByType<IngredientRackSlot>().OrderBy(found => found.name).ElementAt(i * 4);
            ShopProgress.ChangeRareStock(slot.name, -1);
            Petal taken = Instantiate(IngredientRack.Instance.PrefabOf(slot.name), slot.transform.position + Vector3.up * .1f, Quaternion.identity);
            yield return Move(taken.transform, lens.transform.position + lens.transform.forward * .5f + Vector3.down * .12f, 1.1f, .1f);
            yield return new WaitForSeconds(.5f);
            Destroy(taken.gameObject);
            yield return new WaitForSeconds(.4f);
        }
        yield return new WaitForSeconds(.5f);
    }

    private IEnumerator Portal()
    {
        PotiondexProgress.MarkBrewed("Health");
        PotiondexProgress.MarkBrewed("Regeneration");
        PotiondexProgress.MarkBrewed("Antidote");
        PortalGate gate = PortalGate.Instance;
        Vector3 at = gate.transform.position;
        Roll(at + new Vector3(.55f, 1.65f, 3.1f), at + new Vector3(0f, 1.25f, 0f));
        yield return new WaitForSeconds(1f);
        gate.GetStaffedBiatch();
        yield return new WaitForSeconds(2.2f);
        gate.GetStaffedBiatch();
        yield return new WaitForSeconds(1.8f);
        for (float walked = 0f; walked < 1f; walked += Time.deltaTime / 1.5f)
        {
            lens.transform.position = Vector3.Lerp(at + new Vector3(.55f, 1.65f, 3.1f), at + new Vector3(0f, 1.5f, .5f), Mathf.SmoothStep(0f, 1f, walked));
            lens.transform.LookAt(at + Vector3.up * 1.25f);
            yield return null;
        }
    }

    private IEnumerator Disposal()
    {
        Vector3 mouth = FindAnyObjectByType<CauldronPortalDisposer>().GetComponent<Collider>().bounds.center;
        Cauldron pot = EmptyCauldron();
        pot.AddLiquid(LiquidIngredient.Milk, 1f);
        pot.transform.position = mouth + new Vector3(-.8f, .7f, -.7f);
        Roll(mouth + new Vector3(-1.25f, 1.1f, -1.35f), mouth + new Vector3(0f, .12f, 0f));
        yield return new WaitForSeconds(.8f);
        yield return Move(pot.transform, mouth + Vector3.up * .75f, 1.2f, .1f);
        if (pot != null) pot.GetComponent<Rigidbody>().isKinematic = false;
        yield return new WaitForSeconds(3f);
    }

    // ---------------------------------------------------------------- props

    private static Cauldron EmptyCauldron() => FindObjectsByType<Cauldron>()
        .Where(found => found.IsEmpty && !found.IsBeingFilled && found.CanLockInSink && found.transform.position.y < .7f)
        .OrderBy(found => found.transform.position.y * -1f).First();

    private static IngredientJar Jar(LiquidIngredient liquid) => FindObjectsByType<IngredientJar>().First(found => found.Ingredient == liquid && !found.IsLocked);

    private static Petal[] LoosePetals(PetalType type, int count)
    {
        var made = new Petal[count];
        string path = type switch { PetalType.Rose => "RosePetal", PetalType.PinkDaisy => "DaisyPinkPetal", _ => "DaisyWhitePetal" };
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefab/Petals/{path}.prefab");
        for (int i = 0; i < count; i++)
        {
            made[i] = Instantiate(prefab, new Vector3(-6.3f + i * .2f, 1.5f, 4.7f), prefab.transform.rotation).GetComponent<Petal>();
            made[i].GetComponent<Rigidbody>().isKinematic = true;
        }
        return made;
    }

    private static void Hide(Component thing)
    {
        if (thing != null) thing.gameObject.SetActive(false);
    }

    /// <summary>Carries something along an arc, as if in an unseen hand.</summary>
    private static IEnumerator Move(Transform thing, Vector3 to, float seconds, float lift)
    {
        var body = thing.GetComponent<Rigidbody>();
        body.isKinematic = true;
        if (thing.GetComponent<Cauldron>() != null) thing.rotation = Quaternion.Euler(-90f, 0f, 0f);
        Vector3 from = thing.position;
        Transform parent = thing.parent;
        for (float done = 0f; done < 1f; done += Time.deltaTime / seconds)
        {
            float eased = Mathf.SmoothStep(0f, 1f, done);
            // A station that takes hold of it on the way moves it from then on, and the disposal cauldron eats it.
            if (thing == null || thing.parent != parent) yield break;
            body.position = thing.position = Vector3.Lerp(from, to, eased) + Vector3.up * (Mathf.Sin(eased * Mathf.PI) * lift);
            yield return null;
        }
        if (thing != null && thing.parent == parent) body.position = thing.position = to;
        yield return new WaitForFixedUpdate();
    }

    private static IEnumerator Until(Func<bool> ready, float seconds)
    {
        float until = Time.time + seconds;
        while (!ready() && Time.time < until) yield return null;
    }
}
#endif
