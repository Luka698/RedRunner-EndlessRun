using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class SortLayerFix : MonoBehaviour
{
    void Awake()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        sr.sortingLayerName = "Gameplay";  // phải tồn tại trong Project
        sr.sortingOrder = 0;
    }
}
