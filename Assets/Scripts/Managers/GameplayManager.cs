using System;
using System.Collections.Generic;
using UnityEngine;

public class GameplayManager : MonoBehaviour
{
    public static GameplayManager Instance { get; private set; }
    
    public float gameWidth = 1360f;
    public float gameHeight = 765f;
    
    // Referencias a cámara
    private Camera mainCamera;
    
    // Contenedores de entidades
    private Dictionary players = new Dictionary();
    private Dictionary enemies = new Dictionary();
    private Dictionary bullets = new Dictionary();
    private Dictionary chests = new Dictionary();
    private Dictionary torches = new Dictionary();
    private Dictionary leavedWeapons = new Dictionary();
    
    // Prefabs
    public GameObject playerPrefab;
    public GameObject enemyPrefab;
    public GameObject bulletPrefab;
    public GameObject chestPrefab;
    public GameObject torchPrefab;
    public GameObject weaponPrefab;
    
    // UI
    public GameObject messageUI;
    private float messageTimer = 0f;
    
    // Estado del juego
    private int currentProfileId;
    private int currentGameId;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        
        mainCamera = Camera.main;
    }
    
    private void Start()
    {
        SocketIOManager.Instance.OnPlayerBeaten += HandlePlayerBeaten;
    }
    
    public void InitializeGame(int profileId, int gameId)
    {
        currentProfileId = profileId;
        currentGameId = gameId;
        
        // Obtener dimensiones del juego del servidor
        var gameState = SocketIOManager.Instance.gameState;
        if (gameState.ContainsKey("game_width"))
            gameWidth = Convert.ToSingle(gameState["game_width"]);
        if (gameState.ContainsKey("game_height"))
            gameHeight = Convert.ToSingle(gameState["game_height"]);
        
        SetupCamera();
    }
    
    private void SetupCamera()
    {
        // Configurar cámara ortográfica para juego 2D
        mainCamera.orthographic = true;
        mainCamera.orthographicSize = 10f;
    }
    
    public Vector3 GameToWorldPosition(float gameX, float gameY)
    {
        // Convertir coordenadas del servidor (0,0 = top-left) a Unity (0,0 = center)
        float worldX = (gameX / gameWidth) * 20f - 10f; // Ajustar al tamaño de cámara
        float worldY = -((gameY / gameHeight) * 20f - 10f); // Invertir Y
        
        return new Vector3(worldX, worldY, 0);
    }
    
    private void Update()
    {
        ProcessServerEvents();
        UpdateMessageTimer();
    }
    
    private void ProcessServerEvents()
    {
        var gameState = SocketIOManager.Instance.gameState;
        
        // Actualizar dimensiones
        if (gameState.ContainsKey("game_width"))
            gameWidth = Convert.ToSingle(gameState["game_width"]);
        if (gameState.ContainsKey("game_height"))
            gameHeight = Convert.ToSingle(gameState["game_height"]);
        
        // Procesar nueva ola
        if (gameState.ContainsKey("wave_info"))
        {
            HandleWaveStart(gameState["wave_info"] as Dictionary);
            gameState.Remove("wave_info");
        }
        
        // Procesar enemigos
        ProcessEnemies(gameState);
        
        // Procesar jugadores
        ProcessPlayers(gameState);
        
        // Procesar ataques
        ProcessAttacks(gameState);
        
        // Procesar cofres
        ProcessChests(gameState);
        
        // Procesar recompensas
        if (gameState.ContainsKey("chest_reward"))
        {
            ProcessChestReward(gameState["chest_reward"] as Dictionary);
            gameState.Remove("chest_reward");
        }
        
        // Procesar armas
        if (gameState.ContainsKey("weapon_action"))
        {
            ProcessWeaponAction(gameState["weapon_action"] as Dictionary);
            gameState.Remove("weapon_action");
        }
    }
    
    private void ProcessEnemies(Dictionary gameState)
    {
        if (!gameState.ContainsKey("enemies")) return;
        
        var enemiesData = gameState["enemies"] as List;
        if (enemiesData == null) return;
        
        // Crear nuevos enemigos
        foreach (var enemyObj in enemiesData)
        {
            var enemyData = enemyObj as Dictionary;
            if (enemyData == null) continue;
            
            int enemyId = Convert.ToInt32(enemyData["id"]);
            
            if (!enemies.ContainsKey(enemyId))
            {
                GameObject enemyGO = Instantiate(enemyPrefab);
                Enemy enemy = enemyGO.GetComponent();
                enemy.Initialize(enemyData);
                enemies[enemyId] = enemy;
            }
            else
            {
                enemies[enemyId].UpdateData(enemyData);
            }
        }
        
        // Eliminar enemigos muertos
        List toRemove = new List();
        foreach (var kvp in enemies)
        {
            int life = Convert.ToInt32(kvp.Value.data.GetValueOrDefault("life", 0));
            if (life <= 0)
            {
                toRemove.Add(kvp.Key);
                Destroy(kvp.Value.gameObject);
            }
        }
        
        foreach (int id in toRemove)
        {
            enemies.Remove(id);
        }
    }
    
    private void ProcessPlayers(Dictionary gameState)
    {
        if (!gameState.ContainsKey("players")) return;
        
        var playersData = gameState["players"] as List;
        if (playersData == null) return;
        
        foreach (var playerObj in playersData)
        {
            var playerData = playerObj as Dictionary;
            if (playerData == null) continue;
            
            int playerId = Convert.ToInt32(playerData["id"]);
            
            if (!players.ContainsKey(playerId))
            {
                bool isLocal = (playerId == currentProfileId);
                GameObject playerGO = Instantiate(playerPrefab);
                Player player = playerGO.GetComponent();
                player.Initialize(playerData, isLocal);
                players[playerId] = player;
            }
            else
            {
                players[playerId].UpdateData(playerData);
            }
        }
    }
    
    private void ProcessAttacks(Dictionary gameState)
    {
        // Ataques de enemigos
        if (gameState.ContainsKey("enemy_attacks"))
        {
            var attacks = gameState["enemy_attacks"] as List;
            if (attacks != null)
            {
                List toRemove = new List();
                
                foreach (var attackObj in attacks)
                {
                    var attackData = attackObj as Dictionary;
                    if (attackData == null) continue;
                    
                    int attackId = Convert.ToInt32(attackData["id"]);
                    
                    if (!bullets.ContainsKey(attackId))
                    {
                        int attackerId = Convert.ToInt32(attackData["attacker_id"]);
                        if (enemies.ContainsKey(attackerId))
                        {
                            enemies[attackerId].TriggerAttack();
                            
                            // Crear bala si no es melee
                            string attackType = attackData.GetValueOrDefault("type", "").ToString();
                            if (attackType != "melee")
                            {
                                GameObject bulletGO = Instantiate(bulletPrefab);
                                Bullet bullet = bulletGO.GetComponent();
                                bullet.Initialize(attackData);
                                bullets[attackId] = bullet;
                            }
                            else
                            {
                                toRemove.Add(attackObj);
                            }
                        }
                    }
                    else
                    {
                        bullets[attackId].UpdateData(attackData);
                    }
                }
                
                // Remover ataques melee
                foreach (var obj in toRemove)
                {
                    attacks.Remove(obj);
                }
            }
        }
        
        // Ataques de jugadores
        if (gameState.ContainsKey("player_attacks"))
        {
            var attacks = gameState["player_attacks"] as List;
            if (attacks != null)
            {
                foreach (var attackObj in attacks)
                {
                    var attackData = attackObj as Dictionary;
                    if (attackData == null) continue;
                    
                    int attackId = Convert.ToInt32(attackData["id"]);
                    
                    if (!bullets.ContainsKey(attackId))
                    {
                        GameObject bulletGO = Instantiate(bulletPrefab);
                        Bullet bullet = bulletGO.GetComponent();
                        bullet.Initialize(attackData);
                        bullets[attackId] = bullet;
                    }
                    else
                    {
                        bullets[attackId].UpdateData(attackData);
                    }
                }
            }
        }
    }
    
    private void ProcessChests(Dictionary gameState)
    {
        if (!gameState.ContainsKey("chests")) return;
        
        var chestsData = gameState["chests"] as List;
        if (chestsData == null) return;
        
        foreach (var chestObj in chestsData)
        {
            var chestData = chestObj as Dictionary;
            if (chestData == null) continue;
            
            int chestId = Convert.ToInt32(chestData["id"]);
            
            if (!chests.ContainsKey(chestId))
            {
                GameObject chestGO = Instantiate(chestPrefab);
                Chest chest = chestGO.GetComponent();
                chest.Initialize(chestData);
                chests[chestId] = chest;
            }
        }
    }
    
    private void ProcessChestReward(Dictionary rewardData)
    {
        int chestId = Convert.ToInt32(rewardData["id"]);
        
        if (chests.ContainsKey(chestId))
        {
            chests[chestId].TriggerOpen();
            
            string rewardType = rewardData.GetValueOrDefault("type", "unknown").ToString();
            ShowMessage($"¡Recompensa obtenida: {rewardType}!");
            
            // Si es arma, crear weapon dejada
            if (rewardType != "health" && rewardType != "munition")
            {
                var weaponInfo = rewardData["weapon_info"] as Dictionary;
                if (weaponInfo != null)
                {
                    int weaponId = Convert.ToInt32(weaponInfo["id"]);
                    GameObject weaponGO = Instantiate(weaponPrefab);
                    Weapon weapon = weaponGO.GetComponent();
                    weapon.Initialize(weaponInfo);
                    leavedWeapons[weaponId] = weapon;
                }
            }
        }
    }
    
    private void ProcessWeaponAction(Dictionary actionData)
    {
        string action = actionData.GetValueOrDefault("action", "").ToString();
        var weaponInfo = actionData["weapon_info"] as Dictionary;
        
        if (weaponInfo == null) return;
        
        int weaponId = Convert.ToInt32(weaponInfo["id"]);
        
        if (action == "change")
        {
            ShowMessage("Arma cambiada");
        }
        else if (action == "select")
        {
            ShowMessage("Arma seleccionada");
            if (leavedWeapons.ContainsKey(weaponId))
            {
                Destroy(leavedWeapons[weaponId].gameObject);
                leavedWeapons.Remove(weaponId);
            }
        }
        else if (action == "leave")
        {
            ShowMessage("Arma dejada");
        }
    }
    
    private void HandleWaveStart(Dictionary waveInfo)
    {
        string wave = waveInfo.GetValueOrDefault("wave", "1").ToString();
        bool wait = Convert.ToBoolean(waveInfo.GetValueOrDefault("wait_to_next", false));
        
        if (wait)
        {
            ShowMessage("¡Preparándote para la ola final!", 5f);
        }
        else
        {
            ShowMessage($"¡Ola {wave} iniciada!");
        }
        
        // Actualizar objetos estáticos
        if (waveInfo.ContainsKey("static_objects"))
        {
            // Limpiar objetos anteriores
            foreach (var chest in chests.Values)
            {
                Destroy(chest.gameObject);
            }
            chests.Clear();
            
            foreach (var torch in torches.Values)
            {
                Destroy(torch.gameObject);
            }
            torches.Clear();
            
            var staticObjects = waveInfo["static_objects"] as List;
            if (staticObjects != null)
            {
                foreach (var objData in staticObjects)
                {
                    var obj = objData as Dictionary;
                    if (obj == null) continue;
                    
                    int objId = Convert.ToInt32(obj["id"]);
                    
                    if (obj.ContainsKey("chest_type"))
                    {
                        GameObject chestGO = Instantiate(chestPrefab);
                        Chest chest = chestGO.GetComponent();
                        chest.Initialize(obj);
                        chests[objId] = chest;
                    }
                    else
                    {
                        GameObject torchGO = Instantiate(torchPrefab);
                        Torch torch = torchGO.GetComponent();
                        torch.Initialize(obj);
                        torches[objId] = torch;
                    }
                }
            }
        }
    }
    
    private void HandlePlayerBeaten(int playerId)
    {
        if (players.ContainsKey(playerId))
        {
            players[playerId].TriggerBeaten();
        }
    }
    
    public void ShowMessage(string message, float duration = 3f)
    {
        if (messageUI != null)
        {
            messageUI.SetActive(true);
            var text = messageUI.GetComponentInChildren();
            if (text != null)
            {
                text.text = message;
            }
            messageTimer = duration;
        }
    }
    
    private void UpdateMessageTimer()
    {
        if (messageTimer > 0)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0 && messageUI != null)
            {
                messageUI.SetActive(false);
            }
        }
    }
    
    public void SendPlayerMove(string direction)
    {
        SocketIOManager.Instance.MovePlayer(currentGameId, direction);
    }
    
    public void SendPlayerShoot()
    {
        SocketIOManager.Instance.PlayerShoot(currentGameId);
    }
    
    public void SendOpenChest()
    {
        SocketIOManager.Instance.OpenChest(currentGameId);
    }
    
    public void SendWeaponAction(string action)
    {
        SocketIOManager.Instance.WeaponAction(currentGameId, action);
    }
    
    private void OnDestroy()
    {
        // Limpiar todas las entidades
        foreach (var player in players.Values)
        {
            if (player != null) Destroy(player.gameObject);
        }
        players.Clear();
        
        foreach (var enemy in enemies.Values)
        {
            if (enemy != null) Destroy(enemy.gameObject);
        }
        enemies.Clear();
        
        foreach (var bullet in bullets.Values)
        {
            if (bullet != null) Destroy(bullet.gameObject);
        }
        bullets.Clear();
        
        foreach (var chest in chests.Values)
        {
            if (chest != null) Destroy(chest.gameObject);
        }
        chests.Clear();
        
        foreach (var torch in torches.Values)
        {
            if (torch != null) Destroy(torch.gameObject);
        }
        torches.Clear();
    }
}