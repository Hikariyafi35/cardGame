using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lightweight pixel-art sprite sheet animator for 100x100 grid monster sheets.
/// Caches generated Sprites per Texture2D so spawning enemies allocates zero duplicate sprites.
/// </summary>
public class SpriteSheetEnemyAnimator : MonoBehaviour
{
    private enum AnimState { Idle, Attack, Hurt, Die }

    private static readonly Dictionary<string, Sprite[]> FrameCache = new Dictionary<string, Sprite[]>();

    private SpriteRenderer spriteRenderer;
    private Sprite[] idleFrames;
    private Sprite[] attackFrames;
    private Sprite[] hurtFrames;
    private Sprite[] dieFrames;

    private AnimState state = AnimState.Idle;
    private int frameIndex;
    private float frameTimer;
    private float idleFps = 8f;
    private float actionFps = 12f;
    private bool initialized;

    public void Initialize(SpriteRenderer targetRenderer, EnemyArchetype archetype)
    {
        spriteRenderer = targetRenderer;
        if (spriteRenderer == null || archetype == null || archetype.spriteSheet == null) return;

        Texture2D tex = archetype.spriteSheet;
        int cell = Mathf.Max(16, archetype.cellSize);
        float ppu = archetype.pixelsPerUnit > 0f ? archetype.pixelsPerUnit : 20f;

        idleFrames   = GetOrSliceRow(tex, archetype.idleRow,   archetype.idleFrames,   cell, ppu);
        attackFrames = GetOrSliceRow(tex, archetype.attackRow, archetype.attackFrames, cell, ppu);
        hurtFrames   = GetOrSliceRow(tex, archetype.hurtRow,   archetype.hurtFrames,   cell, ppu);
        dieFrames    = GetOrSliceRow(tex, archetype.dieRow,    archetype.dieFrames,    cell, ppu);

        state = AnimState.Idle;
        frameIndex = Random.Range(0, idleFrames.Length); // Desync idle breathing across pack
        frameTimer = 0f;
        initialized = true;

        if (idleFrames.Length > 0)
        {
            spriteRenderer.sprite = idleFrames[frameIndex];
        }
    }

    public void PlayAttack()
    {
        if (!initialized || state == AnimState.Die) return;
        state = AnimState.Attack;
        frameIndex = 0;
        frameTimer = 0f;
        ApplyCurrentFrame();
    }

    public void PlayHurt()
    {
        if (!initialized || state == AnimState.Die) return;
        state = AnimState.Hurt;
        frameIndex = 0;
        frameTimer = 0f;
        ApplyCurrentFrame();
    }

    public void PlayDie()
    {
        if (!initialized) return;
        state = AnimState.Die;
        frameIndex = 0;
        frameTimer = 0f;
        ApplyCurrentFrame();
    }

    private void Update()
    {
        if (!initialized || spriteRenderer == null) return;

        Sprite[] current = GetFramesForState(state);
        if (current == null || current.Length == 0) return;

        float fps = state == AnimState.Idle ? idleFps : actionFps;
        frameTimer += Time.deltaTime;
        float step = 1f / fps;

        if (frameTimer >= step)
        {
            frameTimer -= step;
            frameIndex++;

            if (frameIndex >= current.Length)
            {
                if (state == AnimState.Idle)
                {
                    frameIndex = 0;
                }
                else if (state == AnimState.Die)
                {
                    frameIndex = current.Length - 1; // Hold dead pose
                    return;
                }
                else
                {
                    state = AnimState.Idle;
                    frameIndex = 0;
                }
            }

            ApplyCurrentFrame();
        }
    }

    private void ApplyCurrentFrame()
    {
        Sprite[] current = GetFramesForState(state);
        if (current != null && current.Length > 0 && spriteRenderer != null)
        {
            int idx = Mathf.Clamp(frameIndex, 0, current.Length - 1);
            spriteRenderer.sprite = current[idx];
        }
    }

    private Sprite[] GetFramesForState(AnimState s)
    {
        switch (s)
        {
            case AnimState.Attack: return attackFrames != null && attackFrames.Length > 0 ? attackFrames : idleFrames;
            case AnimState.Hurt:   return hurtFrames != null && hurtFrames.Length > 0 ? hurtFrames : idleFrames;
            case AnimState.Die:    return dieFrames != null && dieFrames.Length > 0 ? dieFrames : idleFrames;
            default:               return idleFrames;
        }
    }

    private static Sprite[] GetOrSliceRow(Texture2D tex, int rowFromTop, int count, int cellSize, float ppu)
    {
        string key = $"{tex.GetInstanceID()}_{rowFromTop}_{count}_{cellSize}_{ppu}";
        if (FrameCache.TryGetValue(key, out Sprite[] cached))
        {
            return cached;
        }

        int maxCols = Mathf.Max(1, tex.width / cellSize);
        int maxRows = Mathf.Max(1, tex.height / cellSize);
        int clampedRow = Mathf.Clamp(rowFromTop, 0, maxRows - 1);
        int clampedCount = Mathf.Clamp(count, 1, maxCols);

        float y = tex.height - (clampedRow + 1) * cellSize;
        if (y < 0f) y = 0f;

        Sprite[] result = new Sprite[clampedCount];
        for (int i = 0; i < clampedCount; i++)
        {
            Rect rect = new Rect(i * cellSize, y, cellSize, cellSize);
            Sprite sp = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), ppu);
            sp.name = $"{tex.name}_r{clampedRow}_f{i}";
            result[i] = sp;
        }

        FrameCache[key] = result;
        return result;
    }
}
