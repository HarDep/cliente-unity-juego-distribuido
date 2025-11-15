using System.Collections.Generic;
using UnityEngine;

public class SpriteAnimation
{
    public List frames;
    public float frameDuration;
    public int currentFrame;
    public float elapsedTime;
    public bool playing;
    public bool loop;

    public SpriteAnimation(List frames, float duration)
    {
        this.frames = frames;
        this.frameDuration = duration;
        currentFrame = 0;
        elapsedTime = 0;
        playing = false;
        loop = true;
    }

    public void Update(float deltaTime)
    {
        if (!playing || frames.Count == 0) return;

        elapsedTime += deltaTime;

        if (elapsedTime >= frameDuration)
        {
            elapsedTime = 0;
            currentFrame++;

            if (currentFrame >= frames.Count)
            {
                if (loop)
                {
                    currentFrame = 0;
                }
                else
                {
                    currentFrame = frames.Count - 1;
                    playing = false;
                }
            }
        }
    }

    public void Play(bool shouldLoop = true)
    {
        playing = true;
        loop = shouldLoop;
        currentFrame = 0;
        elapsedTime = 0;
    }

    public void Stop()
    {
        playing = false;
        currentFrame = 0;
    }

    public Sprite GetCurrentFrame()
    {
        if (frames.Count == 0) return null;
        return frames[currentFrame];
    }
}

public class AnimationController
{
    private Dictionary animations = new Dictionary();
    private string currentAnimation;
    private string defaultAnimation;

    public void AddAnimation(string name, SpriteAnimation animation)
    {
        animations[name] = animation;
        if (defaultAnimation == null)
            defaultAnimation = name;
    }

    public void Play(string name, bool loop = true)
    {
        if (animations.ContainsKey(name))
        {
            if (currentAnimation != null && animations.ContainsKey(currentAnimation))
            {
                animations[currentAnimation].Stop();
            }

            currentAnimation = name;
            animations[name].Play(loop);
        }
    }

    public void Update(float deltaTime)
    {
        if (currentAnimation != null && animations.ContainsKey(currentAnimation))
        {
            animations[currentAnimation].Update(deltaTime);
        }
    }

    public Sprite GetCurrentFrame()
    {
        if (currentAnimation != null && animations.ContainsKey(currentAnimation))
        {
            return animations[currentAnimation].GetCurrentFrame();
        }
        else if (defaultAnimation != null && animations.ContainsKey(defaultAnimation))
        {
            return animations[defaultAnimation].GetCurrentFrame();
        }
        return null;
    }

    public SpriteAnimation GetAnimation(string name)
    {
        return animations.GetValueOrDefault(name);
    }
}