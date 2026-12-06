using System;
using UnityEngine;

public sealed class PotionShelf : MonoBehaviour
{
    private const int BottlesAcross = 4;
    private const int SlotCount = 8;
    private static readonly Vector3 SlotSize = new Vector3(.24f, .37f, .24f);
    private static readonly int GlowIntensity = Shader.PropertyToID("_Intensity");
    private const float ShelfFront = -.35f;
    private const float ShelfBack = .285f;

    [SerializeField] private string category;
    [SerializeField] private string recipeName;
    [SerializeField, Min(.01f)] private float spacing = .25f;
    [SerializeField, Min(.01f)] private float depthSpacing = .27f;

    private readonly ShelfPotion[] bottles = new ShelfPotion[SlotCount];
    private PlayerInteraction player;
    private GameObject guide;
    private Material guideMaterial;
    private void Start() => player = FindAnyObjectByType<PlayerInteraction>();

    private void LateUpdate()
    {
        ShelfPotion potion = player != null ? player.HeldShelfPotion : null;
        if (!Accepts(potion))
        {
            if (guide != null) guide.SetActive(false);
            return;
        }

        bool inside = GuideBounds.Contains(potion.WorldCenter);
        if (potion.WithdrawalShelf == this && !inside)
            potion.WithdrawalShelf = null;

        int index = FirstEmptySlot();
        if (index < 0 || potion.WithdrawalShelf == this)
        {
            if (guide != null) guide.SetActive(false);
            return;
        }

        if (inside && player.TryReleaseForShelf(potion))
        {
            Store(potion, index);
            if (guide != null) guide.SetActive(false);
            return;
        }

        if (guide == null) CreateGuide();
        guide.SetActive(true);
        guideMaterial.SetFloat(GlowIntensity, 1.05f + .45f * Mathf.Sin(Time.time * 3f));
    }

    internal static bool TryStock(PlayerInteraction player, ShelfPotion potion, float range, LayerMask mask)
    {
        Ray aim = new Ray(player.PlayerCamera.transform.position, player.PlayerCamera.transform.forward);
        Vector3 bottleCenter = potion.WorldCenter;
        foreach (PotionShelf shelf in FindObjectsByType<PotionShelf>())
        {
            if (!shelf.Accepts(potion)) continue;
            int index = shelf.FirstEmptySlot();
            if (index < 0) continue;

            Bounds target = shelf.GuideBounds;
            if (!target.Contains(bottleCenter) && !CanAimAtShelf(target, aim, range, mask, player, potion))
                continue;

            if (shelf.guide != null) shelf.guide.SetActive(false);
            shelf.Store(potion, index);
            return true;
        }
        return false;
    }

    private static bool CanAimAtShelf(Bounds target, Ray aim, float range, LayerMask mask,
        PlayerInteraction player, ShelfPotion potion)
    {
        if (!target.IntersectRay(aim, out float distance) || distance > range)
            return false;

        foreach (RaycastHit hit in Physics.RaycastAll(aim, distance, mask, QueryTriggerInteraction.Ignore))
        {
            if (!hit.collider.transform.IsChildOf(potion.transform) &&
                !hit.collider.transform.IsChildOf(player.transform.root))
                return false;
        }

        return true;
    }

    private bool Accepts(ShelfPotion potion) =>
        potion != null && potion.Shelf == null &&
        string.Equals(recipeName, potion.RecipeName, StringComparison.OrdinalIgnoreCase);

    private int FirstEmptySlot() => Array.FindIndex(bottles, bottle => bottle == null);

    private void Store(ShelfPotion potion, int index)
    {
        Rigidbody body = potion.GetComponent<Rigidbody>();
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.isKinematic = true;
        body.transform.SetPositionAndRotation(SlotBase(index), potion.UprightRotation);
        Physics.SyncTransforms();
        if (potion.TryGetComponent<Collider>(out var collider))
        {
            Bounds bounds = collider.bounds;
            Vector3 position = SlotBase(index);
            body.position += new Vector3(position.x - bounds.center.x, position.y - bounds.min.y, position.z - bounds.center.z);
        }
        bottles[index] = potion;
        potion.Shelf = this;
        potion.WithdrawalShelf = null;
    }

    internal void Release(ShelfPotion potion)
    {
        int index = Array.IndexOf(bottles, potion);
        if (index < 0) return;

        bottles[index] = null;
        potion.Shelf = null;
        potion.WithdrawalShelf = this;
        potion.GetComponent<Rigidbody>().isKinematic = false;
    }

    private Vector3 SlotBase(int index) => transform.TransformPoint(new Vector3(
        (index % BottlesAcross - 1.5f) * spacing, 0f, (index < BottlesAcross ? .5f : -.5f) * depthSpacing));

    private Vector3 SlotCenter(int index) => SlotBase(index) + Vector3.up * (SlotSize.y * .5f);

    private Bounds GuideBounds => new Bounds(
        transform.position + new Vector3(0f, SlotSize.y * .5f, (ShelfFront + ShelfBack) * .5f),
        new Vector3(BottlesAcross * spacing, SlotSize.y, ShelfBack - ShelfFront));

    private void CreateGuide()
    {
        guide = new GameObject("Potion placement guide");
        guide.transform.SetParent(transform, false);
        guideMaterial = new Material(Resources.Load<Shader>("PotionShelfGlow"));
        Bounds bounds = GuideBounds;
        Vector3 min = bounds.min - transform.position;
        Vector3 max = bounds.max - transform.position;
        Vector3[] corners =
        {
            new(min.x, min.y, min.z), new(max.x, min.y, min.z),
            new(max.x, max.y, min.z), new(min.x, max.y, min.z),
            new(min.x, min.y, max.z), new(max.x, min.y, max.z),
            new(max.x, max.y, max.z), new(min.x, max.y, max.z)
        };

        for (int corner = 0; corner < 4; corner++)
        {
            int next = (corner + 1) % 4;
            AddGuideEdge(corners[corner], corners[next]);
            AddGuideEdge(corners[corner + 4], corners[next + 4]);
            AddGuideEdge(corners[corner], corners[corner + 4]);
        }
    }

    private void AddGuideEdge(Vector3 from, Vector3 to)
    {
        var edge = new GameObject("Glow edge").AddComponent<LineRenderer>();
        edge.transform.SetParent(guide.transform, false);
        edge.useWorldSpace = false;
        edge.widthMultiplier = .036f;
        edge.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        edge.receiveShadows = false;
        edge.sharedMaterial = guideMaterial;
        edge.positionCount = 2;
        edge.SetPosition(0, from);
        edge.SetPosition(1, to);
    }

    private void OnDestroy()
    {
        if (guideMaterial != null) Destroy(guideMaterial);
    }

    private void OnDrawGizmos()
    {
        if (string.IsNullOrEmpty(recipeName)) return;
        Gizmos.color = new Color(.72f, .46f, 1f, .8f);
        for (int index = 0; index < SlotCount; index++)
        {
            Vector3 center = SlotCenter(index);
            Gizmos.DrawWireCube(center, SlotSize);
#if UNITY_EDITOR
            if (UnityEditor.Selection.Contains(gameObject) || UnityEditor.Selection.Contains(transform.parent?.gameObject))
                UnityEditor.Handles.Label(center, $"{recipeName} {index + 1}");
#endif
        }
#if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + new Vector3(-.45f, .37f, -.28f), $"{category} · {recipeName}");
#endif
    }
}
