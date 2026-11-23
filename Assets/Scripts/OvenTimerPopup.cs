
using System.Collections;
using TMPro;
using UnityEngine;

public class OvenTimerPopup : MonoBehaviour
{
    [SerializeField] private TMP_Text textMesh;
    [SerializeField, Min(0.01f)] private float lifetime = 1.6f;
    [SerializeField] private float floatDistance = 0.3f;

    [SerializeField] private AnimationCurve fadeCurve =
        AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

    private Camera targetCamera;
    private Coroutine animationRoutine;

    private void Awake()
    {
        if (textMesh == null)
            textMesh = GetComponentInChildren<TMP_Text>();

        targetCamera = Camera.main;
    }

    public void Play(string message, Color colour, bool boosted = false)
    {
        if (textMesh == null)
        {
            Debug.LogError("OvenTimerPopup has no TMP text assigned.", this);
            Destroy(gameObject);
            return;
        }

        textMesh.text = message;
        textMesh.color = colour;


        if (animationRoutine != null)
            StopCoroutine(animationRoutine);

        animationRoutine = StartCoroutine(Animate(boosted));
    }
    

    private IEnumerator Animate(bool boosted)
    {
        Vector3 startPosition = transform.position;

        float distance = boosted
            ? floatDistance * 1.5f
            : floatDistance;

        Color baseColour = textMesh.color;
        float elapsed = 0f;

        while (elapsed < lifetime)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / lifetime);

            transform.position =
                startPosition + Vector3.up * (distance * t);

            Color colour = baseColour;
            colour.a *= Mathf.Clamp01(fadeCurve.Evaluate(t));

            textMesh.color = colour;

            yield return null;
        }

        Destroy(gameObject);
    }
}
