using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class ImageManager : MonoBehaviour
{
    // 3 different web images: cat meme, SONchez meme, and another cat meme
    private const string webImage1 = "https://upload.wikimedia.org/wikipedia/commons/4/4d/Wikicat-keyboard.jpeg?utm_source=en.wikipedia.org&utm_campaign=imageinfo&utm_content=thumbnail_unscaled";
    private const string webImage2 = "https://media.discordapp.net/attachments/1544819737715019849/1565103420631679006/LSMog.png?ex=6b151fe5&is=6b13ce65&hm=adbc7e69794bd86aef4abb6e4b85df2cb0e1a1a1f8fa3af75fdf763054bf4c0a&format=webp&quality=lossless";
    private const string webImage3 = "https://i.redd.it/3ffbnp7o1j5i1.jpeg";

    private string[] strings = new string[] { webImage1, webImage2, webImage3 };

    private void Start()
    {
        foreach (string imageUrl in strings)
        {
            StartCoroutine(GetWebImage((texture) => OnImageDownloaded(texture, imageUrl), imageUrl));
        }
    }

    public IEnumerator GetWebImage(Action<Texture2D> callback, string imageUrl)
    {
        return DownloadImage(callback, imageUrl);
    }

    public IEnumerator DownloadImage(Action<Texture2D> callback, string imageUrl)
    {

        UnityWebRequest request = UnityWebRequestTexture.GetTexture(imageUrl);
        yield return request.SendWebRequest();
        callback(DownloadHandlerTexture.GetContent(request));

    }

    public void OnImageDownloaded(Texture2D texture, string imageUrl)
    {
        // Handle the downloaded image (apply it to a material or UI element)
        Debug.Log($"Image downloaded from {imageUrl}");
    }
}
