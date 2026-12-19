using System.Linq;
using UnityEngine;

/// <summary>
/// Moves the sunbeam or the wisp slowly between its stops, resting at each one. It takes turns among the stops where
/// something still waits for the light, so nothing is left in the dark for long.
/// </summary>
public sealed class WanderingLight : MonoBehaviour
{
    [SerializeField] private Transform[] stops;
    [SerializeField, Min(.1f)] private float speed = 2f;
    [SerializeField, Min(0f)] private float rest = 5f;
    [SerializeField, Min(0f)] private float bob = .15f;

    private int target;
    private float[] lastVisit;
    private float waitUntil;
    private Vector3 ground;

    private void Start()
    {
        ground = transform.position;
        target = Random.Range(0, stops.Length);
        lastVisit = stops.Select(_ => Random.value * -1f).ToArray();
    }

    private void Update()
    {
        if (stops.Length == 0) return;
        if (Time.time >= waitUntil)
        {
            ground = Vector3.MoveTowards(ground, stops[target].position, speed * Time.deltaTime);
            if ((ground - stops[target].position).sqrMagnitude < .01f)
            {
                waitUntil = Time.time + rest;
                lastVisit[target] = Time.time;
                target = Enumerable.Range(0, stops.Length).Where(index => index != target || stops.Length == 1)
                    .OrderByDescending(IsWaitedFor).ThenBy(index => lastVisit[index]).First();
            }
        }
        transform.position = ground + Vector3.up * (Mathf.Sin(Time.time * 1.4f) * bob);
    }

    private bool IsWaitedFor(int index) => transform.parent.GetComponentsInChildren<WildIngredient>()
        .Any(wild => (wild.transform.position - stops[index].position).sqrMagnitude < 1f);
}
