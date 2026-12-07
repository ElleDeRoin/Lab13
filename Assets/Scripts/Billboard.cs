using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class Billboard : MonoBehaviour
{
    [SerializeField] private int imageIndex = 0;

    private void Start()
    {
        ImageManager mgr = ImageManager.Instance;
        if (mgr == null)
        {
            Debug.LogError("No ImageManager in the scene. Add one to an empty GameObject.");
            return;
        }
        StartCoroutine(mgr.GetWebImage(ApplyTexture, mgr.GetUrl(imageIndex)));
    }

    private void ApplyTexture(Texture2D texture)
    {
        if (texture == null) return;
        if (this == null) return;
        GetComponent<Renderer>().material.mainTexture = texture;
    }
}