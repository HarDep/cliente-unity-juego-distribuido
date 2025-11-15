using System;
using System.Collections.Generic;
using UnityEngine;

public class Torch : MonoBehaviour
{
    public Dictionary data;
    
    private AnimationController animController;
    private SpriteRenderer spriteRenderer;
    
    private void Awake()
    {
        spriteRenderer = gameObject.AddComponent();
        spriteRenderer.sortingOrder = 4;
        
        animController = new AnimationController();
    }
    
    public void Initialize(Dictionary torchData)
    {
        data = torchData;
        LoadAnimations();
        animController.Play("burn", true);
    }
    
    private void LoadAnimations()
    {
        var frames = LoadSpritesFromFolder("objects/Torch/Torch-Light-Animation");
        var anim = new SpriteAnimation(frames, 0.1f);
        animController.AddAnimation("burn", anim);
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
    
    private void Update()
    {
        float deltaTime = Time.deltaTime;
        
        animController.Update(deltaTime);
        
        Sprite currentFrame = animController.GetCurrentFrame();
        if (currentFrame != null)
        {
            spriteRenderer.sprite = currentFrame;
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