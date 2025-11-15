using System;
using System.Collections.Generic;
using UnityEngine;

public class Weapon : MonoBehaviour
{
    public Dictionary data;
    
    private AnimationController attackController;
    private SpriteRenderer spriteRenderer;
    private Dictionary directionSprites = new Dictionary();
    
    private bool isAttacking = false;
    
    private void Awake()
    {
        spriteRenderer = gameObject.AddComponent();
        spriteRenderer.sortingOrder = 11;
        
        attackController = new AnimationController();
    }
    
    public void Initialize(Dictionary weaponData)
    {
        data = weaponData;
        LoadWeaponSprites();
    }
    
    private void LoadWeaponSprites()
    {
        string weaponType = data.GetValueOrDefault("type", "submachine").ToString();
        
        Dictionary weaponFolders = new Dictionary
        {
            { "submachine", "weapon_1-submachine" },
            { "rifle", "weapon_2-rifle" },
            { "shotgun", "weapon_3-shotgun" },
            { "raygun", "weapon_4-raygun" }
        };
        
        string folderName = weaponFolders.GetValueOrDefault(weaponType, "weapon_1-submachine");
        
        // Cargar sprites direccionales
        Dictionary dirMap = new Dictionary
        {
            { "left", "left" },
            { "right", "right" },
            { "up", "backward" },
            { "down", "forward" }
        };
        
        foreach (var kvp in dirMap)
        {
            string dir = kvp.Key;
            string animDir = kvp.Value;
            
            // Cargar sprite estático
            Sprite sprite = Resources.Load($"weapons/{folderName}/{weaponType}-{animDir}_view");
            directionSprites[dir] = sprite;
            
            // Cargar animación de ataque
            var frames = LoadSpritesFromFolder($"weapons/{folderName}/{folderName}-animation-{animDir}_shooting");
            var anim = new SpriteAnimation(frames, 0.1f);
            attackController.AddAnimation(dir, anim);
        }
    }
    
    private List LoadSpritesFromFolder(string path)
    {
        List sprites = new List();
        Sprite[] allSprites = Resources.LoadAll(path);
        
        foreach (var sprite in allSprites)
        {
            if (!sprite.name.Contains("idle"))
            {
                sprites.Add(sprite);
            }
        }
        
        return sprites;
    }
    
    public void TriggerAttack(string direction)
    {
        attackController.Play(direction, false);
        isAttacking = true;
    }
    
    public void UpdateSprite(float deltaTime, string direction)
    {
        if (isAttacking)
        {
            attackController.Update(deltaTime);
            var attackAnim = attackController.GetAnimation(direction);
            if (attackAnim != null && !attackAnim.playing)
            {
                isAttacking = false;
            }
            
            Sprite frame = attackController.GetCurrentFrame();
            if (frame != null)
            {
                spriteRenderer.sprite = frame;
            }
        }
        else
        {
            if (directionSprites.ContainsKey(direction))
            {
                spriteRenderer.sprite = directionSprites[direction];
            }
        }
        
        UpdatePosition();
    }
    
    private void UpdatePosition()
    {
        if (!data.ContainsKey("x") || !data.ContainsKey("y")) return;
        
        float x = Convert.ToSingle(data["x"]);
        float y = Convert.ToSingle(data["y"]);
        
        Vector3 worldPos = GameplayManager.Instance.GameToWorldPosition(x, y);
        transform.localPosition = worldPos - transform.parent.position;
    }
    
    public void UpdateData(Dictionary newData, string direction)
    {
        foreach (var kvp in newData)
        {
            data[kvp.Key] = kvp.Value;
        }
    }
}