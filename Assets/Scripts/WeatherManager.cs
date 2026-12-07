using System;
using System.Collections;
using System.Globalization;
using System.Xml.Linq;
using UnityEngine;
using UnityEngine.Networking;

public class WeatherManager : MonoBehaviour
{
    [Header("Skyboxes")]
    [SerializeField] private Material clearDay;
    [SerializeField] private Material clearNight;
    [SerializeField] private Material cloudyDay;
    [SerializeField] private Material cloudyNight;
    [SerializeField] private Material rainyDay;
    [SerializeField] private Material rainyNight;
    [SerializeField] private Material snowyDay;
    [SerializeField] private Material snowyNight;

    [Header("Lighting")]
    [Tooltip("Your Directional Light. If empty, RenderSettings.sun is used.")]
    [SerializeField] private Light sun;

    [Header("OpenWeatherMap")]
    [Tooltip("Paste your (regenerated) API key here in the Inspector. Keeps it out of source code.")]
    [SerializeField] private string apiKey = "";

    public enum CityName {
        Toronto,
        Paris,
        Bangkok,
        Singapore,
        LosAngeles
    }

    [Header("City")]
    [Tooltip("Change this during Play mode and the scene updates.")]
    [SerializeField] private CityName selectedCityName;
    private int selectedCity = -1;
    private bool initialized;
    private int requestId;

    [Serializable]
    public struct City {
        public string name;
        public float lat;
        public float lon;
    }

    private const string baseURL = "https://api.openweathermap.org/data/2.5/weather";

    public City[] cities = new City[] {
        new City { name = "Toronto",     lat = 43.6532f, lon = -79.3832f },
        new City { name = "Paris",       lat = 48.8566f, lon = 2.3522f },
        new City { name = "Bangkok",     lat = 13.7563f, lon = 100.5018f },
        new City { name = "Singapore",   lat = 1.3521f,  lon = 103.8198f },
        new City { name = "Los Angeles", lat = 34.0522f, lon = -118.2437f },
    };

    private string BuildURL(City city, bool xml) {
        string mode = xml ? "&mode=xml" : "";
        string lat = city.lat.ToString(CultureInfo.InvariantCulture);
        string lon = city.lon.ToString(CultureInfo.InvariantCulture);
        return $"{baseURL}?lat={lat}&lon={lon}{mode}&appid={apiKey}";
    }

    private IEnumerator CallAPI(string url, Action<string> callback) {
        using (UnityWebRequest request = UnityWebRequest.Get(url)) {
            yield return request.SendWebRequest();
            if (request.result == UnityWebRequest.Result.ConnectionError) {
                Debug.LogError($"network problem: {request.error}");
            }
            else if (request.result == UnityWebRequest.Result.ProtocolError) {
                Debug.LogError($"response error: {request.responseCode}");
            }
            else if (request.result != UnityWebRequest.Result.Success) {
                Debug.LogError($"request failed: {request.error}");
            }
            else {
                callback(request.downloadHandler.text);
            }
        }
    }

    public IEnumerator GetWeatherXML(Action<string> callback) {
        return CallAPI(BuildURL(cities[selectedCity], true), callback);
    }

    public IEnumerator GetWeatherJSON(Action<string> callback) {
        return CallAPI(BuildURL(cities[selectedCity], false), callback);
    }

    private void Start() {
        StartCoroutine(InitWithPlayFab());
    }

    private void Update() {
        if (initialized && (int)selectedCityName != selectedCity) {
            SetCity((int)selectedCityName);
        }
    }

    private IEnumerator InitWithPlayFab() {
        float timeout = 5f;
        while (timeout > 0f &&
               (PlayFabManager.Instance == null || !PlayFabManager.Instance.LoginAttemptFinished)) {
            timeout -= Time.deltaTime;
            yield return null;
        }

        int startCity = (int)selectedCityName;

        if (PlayFabManager.Instance != null && PlayFabManager.Instance.IsLoggedIn) {
            bool done = false;
            PlayFabManager.Instance.LoadLastCity(saved => {
                if (!string.IsNullOrEmpty(saved) &&
                    Enum.TryParse(saved, out CityName parsed) &&
                    Enum.IsDefined(typeof(CityName), parsed)) {
                    startCity = (int)parsed;
                }
                done = true;
            });
            while (!done) yield return null;
        }

        initialized = true;
        SetCity(startCity);
    }

    public void SetCity(int cityIndex) {
        if (cityIndex < 0 || cityIndex >= cities.Length) {
            Debug.LogError($"Invalid city index: {cityIndex}");
            return;
        }

        selectedCity = cityIndex;
        selectedCityName = (CityName)cityIndex;

        if (string.IsNullOrEmpty(apiKey)) {
            Debug.LogError("OpenWeatherMap API key is empty. Paste it into WeatherManager in the Inspector.");
            return;
        }

        requestId++;
        int thisRequest = requestId;
        StartCoroutine(GetWeatherXML(data => {
            if (thisRequest == requestId) OnXMLDataLoaded(data);
        }));
    }

    public void OnXMLDataLoaded(string data) {
        Debug.Log(data);

        XDocument doc;
        try {
            doc = XDocument.Parse(data);
        } catch (Exception e) {
            Debug.LogError($"Could not parse weather XML: {e.Message}");
            return;
        }

        string weatherIconCode = doc.Root?.Element("weather")?.Attribute("icon")?.Value;

        if (string.IsNullOrEmpty(weatherIconCode)) {
            Debug.LogError("Weather icon code not found in XML data.");
            return;
        }

        ChangeSkybox(weatherIconCode);


        if (PlayFabManager.Instance != null) {
            string displayName = cities[selectedCity].name;
            PlayFabManager.Instance.SaveLastCity(((CityName)selectedCity).ToString());
            PlayFabManager.Instance.LogCityViewed(displayName, weatherIconCode);
        }
    }

    public void ChangeSkybox(string iconCode) {
        Material targetSkybox = iconCode switch {
            "01d" => clearDay,
            "01n" => clearNight,
            "02d" or "03d" or "04d" => cloudyDay,
            "02n" or "03n" or "04n" => cloudyNight,
            "09d" or "10d" or "11d" or "50d" => rainyDay,
            "09n" or "10n" or "11n" or "50n" => rainyNight,
            "13d" => snowyDay,
            "13n" => snowyNight,
            _ => null
        };

        bool isDay = iconCode.EndsWith("d");

        if (isDay) {
            UpdateSun(Color.yellow, 1.0f);
        } else {
            UpdateSun(Color.blue, 0.2f);
            Debug.Log("It's nighttime.");
        }

        if (targetSkybox != null) {
            RenderSettings.skybox = targetSkybox;
            DynamicGI.UpdateEnvironment();
            Debug.Log($"Skybox changed to: {targetSkybox.name}");
        } else {
            Debug.LogError($"No matching skybox found for icon code: {iconCode}");
        }
    }

    public void UpdateSun(Color newColor, float newIntensity) {
        Light target = sun != null ? sun : RenderSettings.sun;
        if (target != null) {
            target.color = newColor;
            target.intensity = newIntensity;
            Debug.Log($"Sun updated: Color={newColor}, Intensity={newIntensity}");
        } else {
            Debug.LogError("No sun light found. Assign your Directional Light to the 'Sun' field.");
        }
    }
}