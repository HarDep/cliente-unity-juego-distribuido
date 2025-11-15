using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

public class NetworkManager : MonoBehaviour
{
    public static NetworkManager Instance { get; private set; }

    private string token;
    private string username;
    private int userId;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // ===== AUTHENTICATION =====
    
    public IEnumerator Login(string user, string pass, Action callback)
    {
        var form = new WWWForm();
        form.AddField("username", user);
        form.AddField("password", pass);

        using (UnityWebRequest www = UnityWebRequest.Post($"{GameConfig.Instance.usersApiUrl}/auth/login", form))
        {
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                var response = JsonConvert.DeserializeObject<Dictionary>(www.downloadHandler.text);
                token = response["access_token"].ToString();
                username = user;
                callback?.Invoke(true, "Login exitoso");
            }
            else
            {
                callback?.Invoke(false, $"Error: {www.error}");
            }
        }
    }

    public IEnumerator Register(string user, string email, string pass, Action callback)
    {
        var jsonData = JsonConvert.SerializeObject(new
        {
            username = user,
            email = email,
            password = pass
        });

        using (UnityWebRequest www = UnityWebRequest.Post($"{GameConfig.Instance.usersApiUrl}/users/register", jsonData, "application/json"))
        {
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                callback?.Invoke(true, "Registro exitoso");
            }
            else
            {
                callback?.Invoke(false, $"Error: {www.error}");
            }
        }
    }

    public IEnumerator GetUserInfo(Action<Dictionary> callback)
    {
        if (string.IsNullOrEmpty(token))
        {
            callback?.Invoke(null);
            yield break;
        }

        using (UnityWebRequest www = UnityWebRequest.Get($"{GameConfig.Instance.usersApiUrl}/users/me"))
        {
            www.SetRequestHeader("Authorization", $"Bearer {token}");
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                var data = JsonConvert.DeserializeObject<Dictionary>(www.downloadHandler.text);
                userId = Convert.ToInt32(data["id"]);
                callback?.Invoke(data);
            }
            else
            {
                callback?.Invoke(null);
            }
        }
    }

    // ===== PROFILES =====
    
    public IEnumerator GetProfiles(Action<List<Dictionary>> callback)
    {
        using (UnityWebRequest www = UnityWebRequest.Get($"{GameConfig.Instance.usersApiUrl}/users/profiles"))
        {
            www.SetRequestHeader("Authorization", $"Bearer {token}");
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                var profiles = JsonConvert.DeserializeObject<List<Dictionary>>(www.downloadHandler.text);
                callback?.Invoke(profiles);
            }
            else
            {
                callback?.Invoke(new List<Dictionary>());
            }
        }
    }

    public IEnumerator CreateProfile(string displayName, Action callback)
    {
        string avatarUrl = $"https://avatar.iran.liara.run/username?username={displayName}";
        
        var jsonData = JsonConvert.SerializeObject(new
        {
            display_name = displayName,
            avatar_url = avatarUrl
        });

        using (UnityWebRequest www = UnityWebRequest.Post($"{GameConfig.Instance.usersApiUrl}/users/profiles/register", jsonData, "application/json"))
        {
            www.SetRequestHeader("Authorization", $"Bearer {token}");
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                callback?.Invoke(true, "Perfil creado");
            }
            else
            {
                callback?.Invoke(false, www.error);
            }
        }
    }

    // ===== GAMES =====
    
    public IEnumerator CreateGame(int profileId, Action callback)
    {
        using (UnityWebRequest www = UnityWebRequest.Post($"{GameConfig.Instance.gamesApiUrl}/games/register?profile_id={profileId}", ""))
        {
            www.SetRequestHeader("Authorization", $"Bearer {token}");
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                var gameData = JsonConvert.DeserializeObject<Dictionary>(www.downloadHandler.text);
                callback?.Invoke(true, "Juego creado", gameData);
            }
            else
            {
                callback?.Invoke(false, www.error, null);
            }
        }
    }

    public IEnumerator JoinGame(string invitationCode, int profileId, Action callback)
    {
        using (UnityWebRequest www = UnityWebRequest.Post($"{GameConfig.Instance.gamesApiUrl}/games/{invitationCode}/join?profile_id={profileId}", ""))
        {
            www.SetRequestHeader("Authorization", $"Bearer {token}");
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                callback?.Invoke(true, "Unido al juego");
            }
            else
            {
                callback?.Invoke(false, www.error);
            }
        }
    }

    // Getters
    public string GetToken() => token;
    public int GetUserId() => userId;
    public string GetUsername() => username;
}