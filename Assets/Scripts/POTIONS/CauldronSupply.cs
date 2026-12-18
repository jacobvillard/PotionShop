using System.Collections;
using UnityEngine;

/// <summary>
/// Brewing turns a cauldron into a bottle. This puts an empty one back where that cauldron first stood,
/// so the shop never runs out however many customers are served.
/// </summary>
public sealed class CauldronSupply : MonoBehaviour
{
    [SerializeField] private Cauldron cauldronPrefab;
    [SerializeField, Min(0f)] private float returnDelay = 20f;
    [SerializeField, Min(.01f)] private float clearRadius = .07f;

    public static CauldronSupply Instance { get; private set; }

    private void Awake() => Instance = this;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    internal void ReturnLater(Vector3 position, Quaternion rotation, Vector3 scale, Transform parent) =>
        StartCoroutine(Return(position, rotation, scale, parent));

    private IEnumerator Return(Vector3 position, Quaternion rotation, Vector3 scale, Transform parent)
    {
        yield return new WaitForSeconds(returnDelay);
        while (Physics.CheckSphere(position, clearRadius, ~0, QueryTriggerInteraction.Ignore))
            yield return new WaitForSeconds(2f);

        Cauldron cauldron = Instantiate(cauldronPrefab, position, rotation);
        cauldron.transform.localScale = scale;
        if (parent != null) cauldron.transform.SetParent(parent, true);
        cauldron.name = cauldronPrefab.name;
    }
}
