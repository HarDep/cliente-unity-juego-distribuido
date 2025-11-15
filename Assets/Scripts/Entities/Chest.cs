using System;
using System.Collections.Generic;
using UnityEngine;

public class Chest : MonoBehaviour
{
    public Dictionary data;
    
    private AnimationController animController;
    private SpriteRenderer spriteRenderer;
    private SpriteRenderer rewardRenderer;
    
    private bool isOpening = false;
    private bool opened = false;
    
    private float blinkTimer = 0f;
    private bool blinkVisible = true;
    private float showTimer = 0f;
    
    private void Awake()
    {
        spriteRenderer = gameObject.AddComponent();
        spriteRenderer.sortingOrder = 5;
        
        GameObject rewardObj = new GameObject("Reward");
        rewardObj.transform.SetParent(transform);
        rewardRenderer = rewardObj.AddComponent();
        rewardRenderer.sortingOrder = 6;
        
        animController = new AnimationController();
    }
    
    public void Initialize(Dictionary chestData)
    {
        data = chestData;
        LoadAnimations();
        LoadRewardImage();
    }
    
    private void LoadAnimations()
    {
        var frames = LoadSpritesFromFolder("objects/Chest/Open-Chest-Animation");
        var anim = new SpriteAnimation(frames, 0.1f);
        animController.AddAnimation("open", anim);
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
    
    private void LoadRewardImage()
    {
        string chestType = data.GetValueOrDefault("chest_type", "").ToString();
        
        if (chestType == "munition" || chestType == "health")
        {
            string capitalizedType = char.ToUpper(chestType[0]) + chestType.Substring(1);
            Sprite rewardSprite = Resources.Load($"objects/{capitalizedType}/idle");
            if (rewardSprite != null)
            {
                rewardRenderer.sprite = rewardSprite;
                rewardRenderer.enabled = false;
            }
        }
    }
    
    public void TriggerOpen()
    {
        if (!isOpening && !opened)
        {
            animController.Play("open", false);
            isOpening = true;
        }
    }
    
    private void Update()
    {
        if (showTimer >= 0.5f) return;
        
        float deltaTime = Time.deltaTime;
        
        animController.Update(deltaTime);
        
        if (isOpening)
        {
            var openAnim = animController.GetAnimation("open");
            if (openAnim != null && !openAnim.playing)
            {
                opened = true;
                isOpening = false;
                rewardRenderer.enabled = true;
            }
        }
        
        // Actualizar sprite
        Sprite currentFrame = animController.GetCurrentFrame();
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
            spriteRenderer.color = new Color(1, 1, 1, blinkVisible ? 0.6f : 0.4f);
        }
        
        if (opened)
        {
            showTimer += deltaTime;
        }
        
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
}