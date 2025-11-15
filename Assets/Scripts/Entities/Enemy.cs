using System;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    public Dictionary data;
    
    private AnimationController animController;
    private AnimationController attackController;
    private SpriteRenderer spriteRenderer;
    
    private bool isAttacking = false;
    private float blinkTimer = 0f;
    private bool blinkVisible = true;
    
    private void Awake()
    {
        spriteRenderer = gameObject.AddComponent();
        spriteRenderer.sortingOrder = 8;
        
        animController = new AnimationController();
        attackController = new AnimationController();
    }
    
    public void Initialize(Dictionary enemyData)
    {
        data = enemyData;
        LoadAnimations();
    }
    
    private void LoadAnimations()
    {
        string enemyType = data.GetValueOrDefault("type", "type1").ToString();
        
        Dictionary enemyFolders = new Dictionary
        {
            { "type1", "enemy_type_1" },
            { "type2", "enemy_type_2" },
            { "type3", "enemy_type_3" },
            { "final", "enemy_type_4" }
        };
        
        Dictionary enemyNames = new Dictionary
        {
            { "type1", "shadow_knight" },
            { "type2", "shadow_jester" },
            { "type3", "shadow_wizard" },
            { "final", "shadow_king" }
        };
        
        string folderName = enemyFolders.GetValueOrDefault(enemyType, "enemy_type_1");
        string enemyName = enemyNames.GetValueOrDefault(enemyType, "shadow_knight");
        
        // Animaciones de movimiento
        foreach (string direction in new[] { "left", "right" })
        {
            var frames = LoadSpritesFromFolder($"enemies/{folderName}/{direction}");
            var anim = new SpriteAnimation(frames, 0.15f);
            animController.AddAnimation(direction, anim);
        }
        
        // Animaciones de ataque
        foreach (string direction in new[] { "left", "right" })
        {
            var frames = LoadSpritesFromFolder($"enemies/{folderName}/{enemyName}-animation-{direction}_attacking");
            var anim = new SpriteAnimation(frames, 0.1f);
            attackController.AddAnimation(direction, anim);
        }
        
        // Iniciar animación
        string frameDir = data.GetValueOrDefault("frame_direction", "right").ToString();
        animController.Play(frameDir, true);
    }
    
    private List LoadSpritesFromFolder(string path)
    {
        List sprites = new List();
        Sprite[] allSprites = Resources.LoadAll(path);
        
        foreach (var sprite in allSprites)
        {
            sprites.Add(sprite);
        }
        
        return sprites;
    }
    
    public void TriggerAttack()
    {
        if (GetLife() <= 0) return;
        
        string frameDir = data.GetValueOrDefault("frame_direction", "right").ToString();
        attackController.Play(frameDir, false);
        isAttacking = true;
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
        string frameDir = data.GetValueOrDefault("frame_direction", "right").ToString();
        
        if (isAttacking)
        {
            attackController.Update(deltaTime);
            var attackAnim = attackController.GetAnimation(frameDir);
            if (attackAnim != null && !attackAnim.playing)
            {
                isAttacking = false;
            }
        }
        else
        {
            animController.Play(frameDir, true);
            animController.Update(deltaTime);
        }
        
        // Actualizar sprite
        Sprite currentFrame = isAttacking ? attackController.GetCurrentFrame() : animController.GetCurrentFrame();
        if (currentFrame != null)
        {
            spriteRenderer.sprite = currentFrame;
        }
        
        // Efecto de parpadeo
        blinkTimer += deltaTime;
        if (blinkTimer >= 0.2f)
        {
            blinkTimer = 0f;
            blinkVisible = !blinkVisible;
            spriteRenderer.color = new Color(1, 1, 1, blinkVisible ? 0.7f : 0.5f);
        }
        
        // Actualizar posición
        UpdatePosition();
    }
    
    private void UpdatePosition()
    {
        if (!data.ContainsKey("x") || !data.ContainsKey("y")) return;
        
        float x = Convert.ToSingle(data["x"]);
        float y = Convert.ToSingle(data["y"]);
        
        Vector3 worldPos = GameplayManager.Instance.GameToWorldPosition(x, y);
        transform.position = worldPos;
    }
    
    private int GetLife()
    {
        return Convert.ToInt32(data.GetValueOrDefault("life", 0));
    }
}