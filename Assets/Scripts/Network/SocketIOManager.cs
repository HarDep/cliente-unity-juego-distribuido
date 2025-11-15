using System;
using System.Collections.Generic;
using UnityEngine;
using SocketIOClient;
using Newtonsoft.Json.Linq;

public class SocketIOManager : MonoBehaviour
{
    public static SocketIOManager Instance { get; private set; }

    private SocketIOUnity socket;
    public Dictionary gameState = new Dictionary();
    public Action OnPlayerBeaten;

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

    public void Connect()
    {
        var uri = new Uri(GameConfig.Instance.gameLogicWsUrl);
        socket = new SocketIOUnity(uri);

        RegisterEvents();

        socket.Connect();
    }

    private void RegisterEvents()
    {
        socket.OnConnected += (sender, e) =>
        {
            Debug.Log("Conectado al servidor WebSocket");
        };

        socket.OnDisconnected += (sender, e) =>
        {
            Debug.Log("Desconectado del servidor WebSocket");
        };

        socket.On("error", (response) =>
        {
            Debug.Log($"Error: {response}");
            gameState["error"] = response.GetValue().ToString();
        });

        socket.On("game_state_update", (response) =>
        {
            var data = response.GetValue().ToObject<Dictionary>();
            Debug.Log($"Estado actualizado: {data.GetValueOrDefault("message")}");
            
            foreach (var kvp in data)
            {
                gameState[kvp.Key] = kvp.Value;
            }
        });

        socket.On("player_join", (response) =>
        {
            var data = response.GetValue().ToObject<Dictionary>();
            Debug.Log("Jugador se unió");
            gameState["players_info"] = data.GetValueOrDefault("players_info");
        });

        socket.On("wave_start", (response) =>
        {
            var data = response.GetValue().ToObject<Dictionary>();
            Debug.Log($"Nueva ola: {data.GetValueOrDefault("wave")}");
            gameState["wave_info"] = data;
        });

        socket.On("enemy_spawn", (response) =>
        {
            var data = response.GetValue().ToObject<Dictionary>();
            if (!gameState.ContainsKey("enemies"))
                gameState["enemies"] = new List<Dictionary>();
            
            ((List<Dictionary>)gameState["enemies"]).Add(data);
        });

        socket.On("enemy_attack", (response) =>
        {
            var data = response.GetValue().ToObject<Dictionary>();
            if (!gameState.ContainsKey("enemy_attacks"))
                gameState["enemy_attacks"] = new List<Dictionary>();
            
            ((List<Dictionary>)gameState["enemy_attacks"]).Add(data);
        });

        socket.On("player_shoot", (response) =>
        {
            var data = response.GetValue().ToObject<Dictionary>();
            if (!gameState.ContainsKey("player_attacks"))
                gameState["player_attacks"] = new List<Dictionary>();
            
            var attackInfo = data.GetValueOrDefault("attack_info") as Dictionary;
            if (attackInfo != null)
                ((List<Dictionary>)gameState["player_attacks"]).Add(attackInfo);
        });

        socket.On("player_damage", (response) =>
        {
            var data = response.GetValue().ToObject<Dictionary>();
            var prefabInfo = data.GetValueOrDefault("prefab_info") as Dictionary;
            if (prefabInfo != null)
            {
                int playerId = Convert.ToInt32(prefabInfo["id"]);
                OnPlayerBeaten?.Invoke(playerId);
            }
        });

        socket.On("shoots_move", (response) =>
        {
            var data = response.GetValue().ToObject<Dictionary>();
            gameState["shoots_move"] = data;
        });

        socket.On("chest_generated", (response) =>
        {
            var data = response.GetValue().ToObject<Dictionary>();
            if (!gameState.ContainsKey("chests"))
                gameState["chests"] = new List<Dictionary>();
            
            ((List<Dictionary>)gameState["chests"]).Add(data);
        });

        socket.On("chest_open", (response) =>
        {
            var data = response.GetValue().ToObject<Dictionary>();
            gameState["chest_reward"] = data;
        });

        socket.On("weapon_action", (response) =>
        {
            var data = response.GetValue().ToObject<Dictionary>();
            gameState["weapon_action"] = data;
        });
    }

    // ===== EMIT EVENTS =====
    
    public void RegisterGame(int gameId, int userId)
    {
        socket.Emit("register_game", new { id = gameId, user_id = userId });
    }

    public void StartGame(int gameId, int userId)
    {
        socket.Emit("start_game", new { id = gameId, user_id = userId });
    }

    public void JoinGame(int gameId, int userId)
    {
        socket.Emit("player_join", new { id = gameId, user_id = userId });
    }

    public void MovePlayer(int gameId, string direction)
    {
        socket.Emit("player_move", new { game_id = gameId, direction = direction });
    }

    public void PlayerShoot(int gameId)
    {
        socket.Emit("player_shoot", new { game_id = gameId });
    }

    public void OpenChest(int gameId)
    {
        socket.Emit("chest_selection", new { game_id = gameId });
    }

    public void WeaponAction(int gameId, string action)
    {
        socket.Emit("weapon_action", new { game_id = gameId, weapon_action = action });
    }

    public void Disconnect()
    {
        socket?.Disconnect();
    }

    private void OnDestroy()
    {
        Disconnect();
    }
}