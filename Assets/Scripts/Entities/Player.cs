using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class Player : MonoBehaviour
{
    public Dictionary data;
    public bool isLocalPlayer;
    
    private AnimationController animController;
    private AnimationController beatenController;
    private SpriteRenderer spriteRenderer;
    
    public List weapons = new List();
    private bool isBeaten = false;
    
    // UI Elements
    private GameObject healthBar;
    private GameObject avatarImage;
    private GameObject localIndicator;
    
    private void Awake()
    {
        spriteRenderer = gameObject.AddComponent();
        spriteRenderer.sortingOrder = 10;
        
        animController = new AnimationController();
        beatenController = new AnimationController();
    }
    
    public void Initialize(Dictionary playerData, bool isLocal)
    {
        data = playerData;
        isLocalPlayer = isLocal;
        
        LoadAnimations();
        CreateUIElements();
        LoadAvatar();
        
        // Inicializar armas
        if (data.ContainsKey("weapons"))
        {
            var weaponsData = data["weapons"] as List;
            foreach (var wpData in weaponsData)
            {
                var weaponDict = wpData as Dictionary;
                var weapon = CreateWeapon(weaponDict);
                weapons.Add(weapon);
            }
        }
    }
    
    private void LoadAnimations()
    {
        // Direcciones de movimiento
        string[] directions = { "up", "down", "left", "right" };
        string[] animDirs = { "backward", "forward", "left", "right" };
        
        for (int i = 0; i < directions.Length; i++)
        {
            string direction = directions[i];
            string animDir = animDirs[i];
            
            // Walking animations
            var walkFrames = LoadAnimationFrames($"character - Chester/Chester-animation-walking_{animDir}");
            var walkAnim = new SpriteAnimation(walkFrames, 0.1f);
            animController.AddAnimation($"walk_{direction}", walkAnim);
            
            // Beaten animations
            var beatenFrames = LoadAnimationFrames($"character - Chester/Chester-animation-beaten_{animDir}");
            var beatenAnim = new SpriteAnimation(beatenFrames, 0.1f);
            beatenController.AddAnimation($"beaten_{direction}", beatenAnim);
        }
        
        // Iniciar animación por defecto
        string dir = data.GetValueOrDefault("direction", "right").ToString();
        animController.Play($"walk_{dir}", true);
    }
    
    private List LoadAnimationFrames(string path)
    {
        List frames = new List();
        Sprite[] allSprites = Resources.LoadAll(path);
        
        // Ordenar y filtrar sprites (excluir idle.png)
        foreach (var sprite in allSprites)
        {
            if (!sprite.name.Contains("idle"))
            {
                frames.Add(sprite);
            }
        }
        
        return frames;
    }
    
    private void CreateUIElements()
    {
        // Crear barra de vida
        healthBar = new GameObject("HealthBar");
        healthBar.transform.SetParent(transform);
        
        // Crear avatar
        avatarImage = new GameObject("Avatar");
        avatarImage.transform.SetParent(transform);
        var avatarRenderer = avatarImage.AddComponent();
        avatarRenderer.sortingOrder = 15;
        
        // Indicador de jugador local
        if (isLocalPlayer)
        {
            localIndicator = new GameObject("LocalIndicator");
            localIndicator.transform.SetParent(transform);
        }
    }
    
    private void LoadAvatar()
    {
        if (data.ContainsKey("avatar_url"))
        {
            string url = data["avatar_url"].ToString();
            StartCoroutine(DownloadAvatar(url));
        }
    }
    
    private IEnumerator DownloadAvatar(string url)
    {
        using (UnityWebRequest www = UnityWebRequestTexture.GetTexture(url))
        {
            yield return www.SendWebRequest();
            
            if (www.result == UnityWebRequest.Result.Success)
            {
                Texture2D texture = DownloadHandlerTexture.GetContent(www);
                Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                avatarImage.GetComponent().sprite = sprite;
            }
        }
    }
    
    public void TriggerBeaten()
    {
        if (GetLife() <= 0) return;
        
        string direction = data.GetValueOrDefault("direction", "right").ToString();
        beatenController.Play($"beaten_{direction}", false);
        isBeaten = true;
        
        int weaponIndex = Convert.ToInt32(data.GetValueOrDefault("weapon_index", 0));
        if (weaponIndex < weapons.Count)
        {
            weapons[weaponIndex].TriggerAttack(direction);
        }
    }
    
    public void UpdateData(Dictionary newData)
    {
        if (GetLife() <= 0) return;
        
        foreach (var kvp in newData)
        {
            data[kvp.Key] = kvp.Value;
        }
    }
    
    private void Update()
    {
        if (GetLife() <= 0) return;
        
        float deltaTime = Time.deltaTime;
        string direction = data.GetValueOrDefault("direction", "right").ToString();
        
        if (isBeaten)
        {
            beatenController.Update(deltaTime);
            var beatenAnim = beatenController.GetAnimation($"beaten_{direction}");
            if (beatenAnim != null && !beatenAnim.playing)
            {
                isBeaten = false;
            }
        }
        else
        {
            animController.Play($"walk_{direction}", true);
            animController.Update(deltaTime);
        }
        
        // Actualizar sprite
        Sprite currentFrame = isBeaten ? beatenController.GetCurrentFrame() : animController.GetCurrentFrame();
        if (currentFrame != null)
        {
            spriteRenderer.sprite = currentFrame;
        }
        
        // Actualizar posición
        UpdatePosition();
        
        // Actualizar arma
        int weaponIndex = Convert.ToInt32(data.GetValueOrDefault("weapon_index", 0));
        if (weaponIndex < weapons.Count)
        {
            weapons[weaponIndex].UpdateSprite(deltaTime, direction);
        }
    }
    
    private void UpdatePosition()
    {
        if (!data.ContainsKey("x") || !data.ContainsKey("y")) return;
        
        float x = Convert.ToSingle(data["x"]);
        float y = Convert.ToSingle(data["y"]);
        
        // Convertir coordenadas del servidor a Unity
        float gameWidth = GameplayManager.Instance.gameWidth;
        float gameHeight = GameplayManager.Instance.gameHeight;
        
        Vector3 worldPos = GameplayManager.Instance.GameToWorldPosition(x, y);
        transform.position = worldPos;
    }
    
    private Weapon CreateWeapon(Dictionary weaponData)
    {
        GameObject weaponObj = new GameObject("Weapon");
        weaponObj.transform.SetParent(transform);
        Weapon weapon = weaponObj.AddComponent();
        weapon.Initialize(weaponData);
        return weapon;
    }
    
    private int GetLife()
    {
        return Convert.ToInt32(data.GetValueOrDefault("life", 0));
    }
    
    private void OnDrawGizmos()
    {
        if (isLocalPlayer)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, 0.5f);
        }
    }
}