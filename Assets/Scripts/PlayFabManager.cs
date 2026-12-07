using System;
using System.Collections.Generic;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine;

public class PlayFabManager : MonoBehaviour
{
    public static PlayFabManager Instance { get; private set; }

    public bool IsLoggedIn { get; private set; }


    public bool LoginAttemptFinished { get; private set; }

    private const string LastCityKey = "LastCity";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        var request = new LoginWithCustomIDRequest
        {
            CustomId = SystemInfo.deviceUniqueIdentifier,
            CreateAccount = true
        };
        PlayFabClientAPI.LoginWithCustomID(request, OnLoginSuccess, OnLoginFailure);
    }

    private void OnLoginSuccess(LoginResult result)
    {
        IsLoggedIn = true;
        LoginAttemptFinished = true;
        Debug.Log($"PlayFab login successful. PlayFabId: {result.PlayFabId}");
    }

    private void OnLoginFailure(PlayFabError error)
    {
        IsLoggedIn = false;
        LoginAttemptFinished = true;
        Debug.LogError($"PlayFab login failed: {error.GenerateErrorReport()}");
    }

    public void LoadLastCity(Action<string> onLoaded)
    {
        if (!IsLoggedIn)
        {
            onLoaded(null);
            return;
        }

        PlayFabClientAPI.GetUserData(new GetUserDataRequest(),
            result =>
            {
                string city = null;
                if (result.Data != null && result.Data.TryGetValue(LastCityKey, out UserDataRecord rec))
                    city = rec.Value;
                onLoaded(city);
            },
            error =>
            {
                Debug.LogError($"Failed to load player data: {error.GenerateErrorReport()}");
                onLoaded(null);
            });
    }
    public void SaveLastCity(string cityName)
    {
        if (!IsLoggedIn) return;

        var request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string> { { LastCityKey, cityName } }
        };
        PlayFabClientAPI.UpdateUserData(request,
            _ => Debug.Log($"Saved last city: {cityName}"),
            error => Debug.LogError($"Failed to save city: {error.GenerateErrorReport()}"));
    }

    public void LogCityViewed(string cityName, string iconCode)
    {
        if (!IsLoggedIn) return;

        var request = new WriteClientPlayerEventRequest
        {
            EventName = "city_viewed",
            Body = new Dictionary<string, object>
            {
                { "city", cityName },
                { "weather_icon", iconCode }
            }
        };
        PlayFabClientAPI.WritePlayerEvent(request,
            _ => Debug.Log("city_viewed event logged"),
            error => Debug.LogError($"Event failed: {error.GenerateErrorReport()}"));
    }
}