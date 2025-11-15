using System;
using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    public Dictionary data;
    private SpriteRenderer spriteRenderer;
    
    private void Awake()
    {
        spriteRenderer = gameObject.AddComponent();
        spriteRenderer.sortingOrder = 9;
    }
    
    public void Initialize(Dictionary bulletData)
    {
        data = bulletData;
        LoadSprite();
    }
    
    private void LoadSprite()
    {
        string attackType = data.GetValueOrDefault("type", "submachine").ToString();
        
        Sprite bulletSprite = null;
        
        if (attackType.Contains("enemy"))
        {
            Dictionary enemyShootPaths = new Dictionary
            {
                { "enemy_3_shoot", "enemies/enemy_type_3/ray_shadow" },
                { "final_enemy_shoot", "enemies/enemy_type_4/ray_light" }
            };
            
            if (enemyShootPaths.ContainsKey(attackType))
            {
                bulletSprite = Resources.Load(enemyShootPaths[attackType]);
            }
        }
        else
        {
            Dictionary weaponNums = new Dictionary
            {
                { "submachine", 1 },
                { "rifle", 2 },
                { "shotgun", 3 },
                { "raygun", 4 }
            };
            
            if (weaponNums.ContainsKey(attackType))
            {
                int num = weaponNums[attackType];
                bulletSprite = Resources.Load($"weapons/weapon_{num}-{attackType}/bullet");
            }
        }
        
        if (bulletSprite != null)
        {
            spriteRenderer.sprite = bulletSprite;
        }
    }
    
    public void UpdateData(Dictionary newData)
    {
        foreach (var kvp in newData)
        {
            data[kvp.Key] = kvp.Value;
        }
    }
    
    private void Update()
    {
        if (!IsAlive()) return;
        
        UpdatePosition();
        CheckBounds();
    }
    
    private void UpdatePosition()
    {
        if (!data.ContainsKey("x") || !data.ContainsKey("y")) return;
        
        float x = Convert.ToSingle(data["x"]);
        float y = Convert.ToSingle(data["y"]);
        
        Vector3 worldPos = GameplayManager.Instance.GameToWorldPosition(x, y);
        transform.position = worldPos;
    }
    
    private void CheckBounds()
    {
        float x = Convert.ToSingle(data.GetValueOrDefault("x", 0));
        float y = Convert.ToSingle(data.GetValueOrDefault("y", 0));
        
        float gameWidth = GameplayManager.Instance.gameWidth;
        float gameHeight = GameplayManager.Instance.gameHeight;
        
        if (x < 0 || x > gameWidth || y < 0 || y > gameHeight)
        {
            data["alive"] = false;
        }
    }
    
    private bool IsAlive()
    {
        return Convert.ToBoolean(data.GetValueOrDefault("alive", true));
    }
}