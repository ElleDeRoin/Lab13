using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class ImageManager : MonoBehaviour
{
    private const string webImage1 = "https://upload.wikimedia.org/wikipedia/commons/4/4d/Wikicat-keyboard.jpeg?utm_source=en.wikipedia.org&utm_campaign=imageinfo&utm_content=thumbnail_unscaled";
    private const string webImage2 = "https://i.pinimg.com/1200x/28/47/18/284718620071a9945a493ff9bb7cef58.jpg";
    private const string webImage3 = "https://i.redd.it/3ffbnp7o1j5i1.jpeg";

    private string[] strings = new string[] { webImage1, webImage2, webImage3 };

    public static ImageManager Instance { get; private set; }

    private readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

    private readonly Dictionary<string, List<Action<Texture2D>>> pending = new Dictionary<string, List<Action<Texture2D>>>();

    private void Awake()
    {
        Instance = this;
    }

    public string GetUrl(int index)
    {
        return strings[index % strings.Length];
    }

    private void Start()
    {
        foreach (string imageUrl in strings)
        {
            string url = imageUrl;
            StartCoroutine(GetWebImage((texture) => OnImageDownloaded(texture, url), url));
        }
    }

    public IEnumerator GetWebImage(Action<Texture2D> callback, string imageUrl)
    {
        if (cache.TryGetValue(imageUrl, out Texture2D cached))
        {
            callback(cached);
            yield break;
        }

        if (pending.TryGetValue(imageUrl, out List<Action<Texture2D>> waiting))
        {
            waiting.Add(callback);
            yield break;
        }

        pending[imageUrl] = new List<Action<Texture2D>> { callback };

        Texture2D result = null;
        yield return DownloadImage((texture) => result = texture, imageUrl);

        if (result != null)
        {
            cache[imageUrl] = result;
        }

        List<Action<Texture2D>> callbacks = pending[imageUrl];
        pending.Remove(imageUrl);
        foreach (Action<Texture2D> cb in callbacks)
        {
            cb(result);
        }
    }

    public IEnumerator DownloadImage(Action<Texture2D> callback, string imageUrl)
    {
        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(imageUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Image download failed ({imageUrl}): {request.error}");
                callback(null);
            }
            else
            {
                callback(DownloadHandlerTexture.GetContent(request));
            }
        }
    }

    public void OnImageDownloaded(Texture2D texture, string imageUrl)
    {
        if (texture != null)
            Debug.Log($"Image downloaded from {imageUrl}");
    }
}