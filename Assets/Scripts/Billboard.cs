using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class Billboard : MonoBehaviour
{
    [SerializeField] private int imageIndex = 0;

    private void Start() {
        ImageManager mgr = ImageManager.Instance;
        StartCoroutine(mgr.GetWebImage(ApplyTexture, mgr.GetUrl(imageIndex)));
    }

    private void ApplyTexture(Texture2D texture) {
        if (texture == null) return;
        GetComponent<Renderer>().material.mainTexture = texture;
    }
}
