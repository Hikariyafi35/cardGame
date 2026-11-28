using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

/// <summary>
/// Spawns endless scaling enemy waves using all 9 pixel-art monsters from Assets/_Asset/Sprites/Enemy.
/// </summary>
public class EnemyWaveSpawner : Singelton<EnemyWaveSpawner>
{
    private readonly List<EnemyBrain> activeEnemies = new List<EnemyBrain>();
    private EndlessGameConfig config;

    // Right-side formation slots (camera orthoSize = 5.4, x in [-9.6, 9.6])
    private static readonly Vector3[] OneEnemySlots =
    {
        new Vector3(5.3f, 1.25f, 0f)
    };

    private static readonly Vector3[] TwoEnemySlots =
    {
        new Vector3(3.1f, 1.55f, 0f),
        new Vector3(6.6f, 0.95f, 0f)
    };

    private static readonly Vector3[] ThreeEnemySlots =
    {
        new Vector3(2.1f, 1.65f, 0f),
        new Vector3(5.0f, 0.75f, 0f),
        new Vector3(7.6f, 1.55f, 0f)
    };

    public IReadOnlyList<EnemyBrain> ActiveEnemies => activeEnemies;

    public void Initialize(EndlessGameConfig gameConfig)
    {
        config = gameConfig;
    }

    public bool IsBossFloor(int floor)
    {
        return floor > 0 && floor % 5 == 0;
    }

    public int GetAliveEnemyCount()
    {
        int count = 0;
        for (int i = activeEnemies.Count - 1; i >= 0; i--)
        {
            if (activeEnemies[i] == null)
            {
                activeEnemies.RemoveAt(i);
                continue;
            }

            HealthManager hm = activeEnemies[i].GetComponent<HealthManager>();
            if (hm != null && hm.IsAlive) count++;
        }
        return count;
    }

    public List<HealthManager> GetAliveEnemyHealths()
    {
        List<HealthManager> list = new List<HealthManager>();
        for (int i = 0; i < activeEnemies.Count; i++)
        {
            if (activeEnemies[i] == null) continue;
            HealthManager hm = activeEnemies[i].GetComponent<HealthManager>();
            if (hm != null && hm.IsAlive) list.Add(hm);
        }
        return list;
    }

    public void ClearAllEnemies()
    {
        for (int i = 0; i < activeEnemies.Count; i++)
        {
            if (activeEnemies[i] != null)
            {
                activeEnemies[i].transform.DOKill();
                activeEnemies[i].gameObject.SetActive(false);
                Destroy(activeEnemies[i].gameObject);
            }
        }
        activeEnemies.Clear();

        EnemyBrain[] sceneEnemies = FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < sceneEnemies.Length; i++)
        {
            if (sceneEnemies[i] != null)
            {
                sceneEnemies[i].transform.DOKill();
                sceneEnemies[i].gameObject.SetActive(false);
                Destroy(sceneEnemies[i].gameObject);
            }
        }
    }

    public void SpawnWaveForFloor(int floor)
    {
        ClearAllEnemies();

        if (config == null) config = EndlessGameConfig.Load();
        if (config == null || config.enemies == null || config.enemies.Count == 0)
        {
            Debug.LogWarning("EnemyWaveSpawner: EndlessGameConfig missing or empty. Run Tools/Card Medieval/Rebuild Endless Assets.");
            return;
        }

        List<EnemyArchetype> waveSelection = PickWaveArchetypes(floor);
        Vector3[] slots = GetSlots(waveSelection.Count);

        // Smooth endless scaling curve
        float hpMultiplier = 1f + (floor - 1) * 0.16f;
        float dmgBonus = Mathf.Floor((floor - 1) * 0.45f);
        bool isBossWave = IsBossFloor(floor);

        for (int i = 0; i < waveSelection.Count; i++)
        {
            EnemyArchetype arch = waveSelection[i];
            Vector3 targetPos = slots[Mathf.Min(i, slots.Length - 1)];

            EnemyBrain spawned = SpawnSingleEnemy(arch, targetPos, floor, hpMultiplier, (int)dmgBonus, isBossWave && i == 0);
            if (spawned != null)
            {
                activeEnemies.Add(spawned);
            }
        }
    }

    private List<EnemyArchetype> PickWaveArchetypes(int floor)
    {
        List<EnemyArchetype> selected = new List<EnemyArchetype>();

        // Curated early floors so player meets variety rapidly
        if (floor == 1)
        {
            selected.Add(FindByNameOrFallback("Slime", false));
            return selected;
        }
        if (floor == 2)
        {
            selected.Add(FindByNameOrFallback("Slime", false));
            selected.Add(FindByNameOrFallback("Skeleton", false));
            return selected;
        }
        if (floor == 3)
        {
            selected.Add(FindByNameOrFallback("Orc", false));
            selected.Add(FindByNameOrFallback("Skeleton Archer", false));
            return selected;
        }
        if (floor == 4)
        {
            selected.Add(FindByNameOrFallback("Werewolf", false));
            selected.Add(FindByNameOrFallback("Skeleton", false));
            return selected;
        }

        // Every 5th floor is a Boss Battle!
        if (IsBossFloor(floor))
        {
            List<EnemyArchetype> bosses = config.enemies.FindAll(e => e != null && e.isBoss);
            if (bosses.Count == 0) bosses = config.enemies;

            int bossIndex = ((floor / 5) - 1) % bosses.Count;
            selected.Add(bosses[bossIndex]);

            // High-floor bosses bring a minion!
            if (floor >= 10)
            {
                List<EnemyArchetype> minions = config.enemies.FindAll(e => e != null && !e.isBoss);
                if (minions.Count > 0)
                {
                    selected.Add(minions[Random.Range(0, minions.Count)]);
                }
            }
            return selected;
        }

        // Endless normal floors (Floor 6+): 2 enemies, or 3 enemies from Floor 8+
        int count = floor >= 8 && Random.value < 0.45f ? 3 : 2;
        List<EnemyArchetype> pool = config.enemies.FindAll(e => e != null && !e.isBoss && e.minFloor <= floor);
        if (pool.Count == 0) pool = config.enemies;

        for (int i = 0; i < count; i++)
        {
            selected.Add(pool[Random.Range(0, pool.Count)]);
        }

        return selected;
    }

    private EnemyArchetype FindByNameOrFallback(string nameQuery, bool bossFallback)
    {
        for (int i = 0; i < config.enemies.Count; i++)
        {
            EnemyArchetype e = config.enemies[i];
            if (e != null && string.Equals(e.enemyName, nameQuery, System.StringComparison.OrdinalIgnoreCase))
            {
                return e;
            }
        }
        return config.enemies[0];
    }

    private Vector3[] GetSlots(int count)
    {
        if (count <= 1) return OneEnemySlots;
        if (count == 2) return TwoEnemySlots;
        return ThreeEnemySlots;
    }

    private EnemyBrain SpawnSingleEnemy(
        EnemyArchetype arch,
        Vector3 position,
        int floor,
        float hpMult,
        int dmgBonus,
        bool asBoss)
    {
        GameObject obj = new GameObject(asBoss ? $"BOSS: {arch.enemyName}" : arch.enemyName);
        obj.tag = "Enemy";

        float scale = arch.visualScale > 0f ? arch.visualScale : 1f;
        if (asBoss) scale *= 1.25f;

        obj.transform.position = position;
        obj.transform.rotation = Quaternion.identity;
        obj.transform.localScale = Vector3.one * scale;

        // SpriteRenderer facing left toward the Player
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "character";
        sr.sortingOrder = 5;
        sr.flipX = true;

        // 3D BoxCollider for card drag raycast (matches existing CardViews Physics.RaycastAll)
        BoxCollider col = obj.AddComponent<BoxCollider>();
        col.size = new Vector3(2.8f, 3.2f, 1.0f);
        col.center = new Vector3(0f, 0.1f, 0f);

        // Sprite sheet animator
        SpriteSheetEnemyAnimator anim = obj.AddComponent<SpriteSheetEnemyAnimator>();
        anim.Initialize(sr, arch);

        // HealthManager
        HealthManager hm = obj.AddComponent<HealthManager>();
        int scaledHP = Mathf.RoundToInt(arch.baseHP * hpMult * (asBoss ? 1.35f : 1f));
        hm.maxHP = Mathf.Max(12, scaledHP);
        hm.hitEffectPrefab = config.hitEffectPrefab;
        hm.displayName = asBoss ? $"[BOSS] {arch.enemyName}" : arch.enemyName;
        hm.SetBasePosition(position);
        hm.InitializeHealth(hm.maxHP, true);

        // EnemyBrain
        EnemyBrain brain = obj.AddComponent<EnemyBrain>();
        brain.Configure(
            hm.displayName,
            arch.behavior,
            asBoss,
            arch.minAttack + dmgBonus,
            arch.maxAttack + dmgBonus,
            arch.minDefend + dmgBonus,
            arch.maxDefend + dmgBonus,
            config.attackIntentSprite,
            config.defendIntentSprite
        );

        // Crisp slide-in entrance from offscreen right
        obj.transform.position = position + new Vector3(4.5f, 0f, 0f);
        obj.transform.DOMove(position, 0.42f).SetEase(Ease.OutBack);

        return brain;
    }

    public void RefreshAllEnemyIntents()
    {
        for (int i = 0; i < activeEnemies.Count; i++)
        {
            if (activeEnemies[i] != null)
            {
                activeEnemies[i].RefreshIntentVisuals();
            }
        }
    }
}
