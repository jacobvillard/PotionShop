using UnityEngine;

/// <summary>A stepping stone that rests at the surface, trembles, then dips under for a moment.</summary>
public sealed class SinkingStone : MonoBehaviour
{
    [SerializeField, Min(1f)] private float period = 7f;
    [SerializeField, Range(.1f, .9f)] private float upShare = .7f;
    [SerializeField] private float depth = 1.1f;
    [SerializeField] private float offset;

    private Vector3 rest;

    /// <summary>How far below its resting place the stone is now.</summary>
    internal float Dip => rest.y - transform.localPosition.y;
    /// <summary>Up, and staying up long enough to cross.</summary>
    internal bool IsSafe => Mathf.Repeat(Time.time + offset, period) / period < upShare - .2f;

    private void Awake() => rest = transform.localPosition;

    private void Update()
    {
        float cycle = Mathf.Repeat(Time.time + offset, period) / period;
        float sunk = cycle < upShare ? 0f : Mathf.Sin((cycle - upShare) / (1f - upShare) * Mathf.PI);
        // The warning comes before the stone moves.
        float shake = cycle > upShare - .15f && cycle < upShare ? Mathf.Sin(Time.time * 45f) * .02f : 0f;
        transform.localPosition = rest + new Vector3(shake, -depth * sunk, 0f);
    }
}
