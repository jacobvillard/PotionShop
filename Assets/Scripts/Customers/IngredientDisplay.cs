using UnityEngine;

/// <summary>Copies only the visible parts of an ingredient prefab, for the rack and for plants in the worlds.</summary>
internal static class IngredientDisplay
{
    internal static GameObject Build(Petal prefab, Transform parent, float scale = 1f)
    {
        var display = new GameObject("Display");
        display.transform.SetParent(parent, false);
        display.transform.localScale = Vector3.one * scale;
        foreach (MeshFilter source in prefab.GetComponentsInChildren<MeshFilter>(true))
        {
            var part = new GameObject(source.name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(display.transform, false);
            Matrix4x4 local = Matrix4x4.TRS(-prefab.transform.position, Quaternion.identity, Vector3.one) * source.transform.localToWorldMatrix;
            part.transform.localPosition = local.GetColumn(3);
            part.transform.localRotation = source.transform.rotation;
            part.transform.localScale = source.transform.lossyScale;
            part.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            part.GetComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
        }
        return display;
    }
}
