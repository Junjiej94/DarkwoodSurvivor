using UnityEngine;

public partial class ForestGame
{
    [Header("Optional animated visual prefabs")]
    public ForestAnimatedActor playerPrefab, meleePrefab, rangedPrefab, minibossPrefab, bossPrefab;
    ForestAnimatedActor playerAnimation;
    const int EnemyAttackDirections = 4, EnemyAttackPhases = 3;
    const float EnemyAttackSeconds = .42f;
    const int EnemyWalkDirections = 4, EnemyWalkPhases = 4;
    const float EnemyWalkFramesPerSecond = 8f;
    static readonly string[] EnemyAttackSheetPaths = {
        "EnemyAttackSheets/forest_melee_attack_directions",
        "EnemyAttackSheets/forest_ranged_attack_directions",
        "EnemyAttackSheets/forest_miniboss_attack_directions",
        "EnemyAttackSheets/forest_boss_attack_directions"
    };
    static readonly string[] CaveEnemyAttackSheetPaths = {
        null,
        "EnemyAttackSheets/cave_spider_attack_directions",
        "EnemyAttackSheets/cave_miniboss_attack_directions",
        "EnemyAttackSheets/cave_boss_attack_directions"
    };
    static readonly string[] EnemyWalkSheetPaths = {
        "EnemyWalkSheets/forest_melee_walk_directions",
        "EnemyWalkSheets/forest_ranged_walk_directions",
        "EnemyWalkSheets/forest_miniboss_walk_directions",
        "EnemyWalkSheets/forest_boss_walk_directions"
    };
    readonly Sprite[][] enemyAttackFrames = new Sprite[EnemyAttackSheetPaths.Length][];
    readonly Vector2[][] enemyAttackScales = new Vector2[EnemyAttackSheetPaths.Length][];
    readonly Sprite[][] enemyWalkFrames = new Sprite[EnemyWalkSheetPaths.Length][];
    readonly Vector2[][] enemyWalkScales = new Vector2[EnemyWalkSheetPaths.Length][];
    public bool AnimationPaused => paused || choosing || won || shopOpen;

    void LoadEnemyAttackAnimations()
    {
        string[] sheetPaths = InCave ? CaveEnemyAttackSheetPaths : EnemyAttackSheetPaths;
        for (int kind = 0; kind < sheetPaths.Length; kind++)
        {
            // Never retain a prior room's frames when this room's asset cannot load.
            enemyAttackFrames[kind] = null;
            enemyAttackScales[kind] = null;
            string sheetPath = sheetPaths[kind];
            if (string.IsNullOrEmpty(sheetPath))
                continue;
            Texture2D texture = Resources.Load<Texture2D>(sheetPath);
            if (!texture || texture.width % EnemyAttackDirections != 0 || texture.height % EnemyAttackPhases != 0)
            {
                Debug.LogWarning("Enemy attack sheet is missing or has the wrong dimensions: " +
                    sheetPath, this);
                continue;
            }

            int cellSize = texture.width / EnemyAttackDirections;
            if (texture.height / EnemyAttackPhases != cellSize)
            {
                Debug.LogWarning("Enemy attack sheet cells must be square: " + sheetPath, this);
                continue;
            }

            if (!texture.isReadable)
            {
                Debug.LogWarning("Enemy attack sheet must be readable: " + sheetPath, this);
                continue;
            }
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = texture.GetPixels32();
            Sprite idle = EnemyArt(kind);
            if (!idle)
            {
                Debug.LogWarning("Enemy idle sprite is missing: " + kind, this);
                continue;
            }
            Rect idleRect = idle.textureRect;
            Rect idleBounds = idle.texture.isReadable
                ? OpaqueBounds(idle.texture.GetPixels32(), idle.texture.width,
                    Mathf.RoundToInt(idleRect.x), Mathf.RoundToInt(idleRect.y),
                    Mathf.RoundToInt(idleRect.width), Mathf.RoundToInt(idleRect.height))
                : new Rect(0, 0, idleRect.width, idleRect.height);
            Vector2 idleSize = new Vector2(idleBounds.width / idleRect.width, idleBounds.height / idleRect.height);
            float idleFoot = idle.texture.isReadable ? idleBounds.yMin / idleRect.height :
                idle.pivot.y / idleRect.height;
            float enemySize = kind < 2 ? 1 : kind;
            Sprite[] frames = new Sprite[EnemyAttackDirections * EnemyAttackPhases];
            Vector2[] scales = new Vector2[EnemyAttackDirections];
            for (int direction = 0; direction < EnemyAttackDirections; direction++)
            {
                Rect recoveryBounds = OpaqueBounds(pixels, texture.width, direction * cellSize, 0, cellSize,
                    cellSize);
                Vector2 scale = new Vector2(idleSize.x * enemySize / (recoveryBounds.width / cellSize),
                    idleSize.y * enemySize / (recoveryBounds.height / cellSize));
                scales[direction] = scale;
                float pivotY = (recoveryBounds.yMin + .5f) / cellSize - idleFoot * enemySize / scale.y;
                pivotY = Mathf.Clamp01(pivotY);
                for (int phase = 0; phase < EnemyAttackPhases; phase++)
                {
                    // Sheets are authored top-to-bottom: wind-up, release, recovery.
                    float y = texture.height - (phase + 1) * cellSize;
                    frames[direction * EnemyAttackPhases + phase] = Sprite.Create(texture,
                        new Rect(direction * cellSize, y, cellSize, cellSize), new Vector2(.5f, pivotY), cellSize);
                }
            }
            enemyAttackFrames[kind] = frames;
            enemyAttackScales[kind] = scales;
        }
    }

    void LoadEnemyWalkAnimations()
    {
        string[] sheetPaths = EnemyWalkSheetPaths;
        for (int kind = 0; kind < sheetPaths.Length; kind++)
        {
            string sheetPath = sheetPaths[kind];
            if (string.IsNullOrEmpty(sheetPath))
            {
                enemyWalkFrames[kind] = null;
                enemyWalkScales[kind] = null;
                continue;
            }

            Texture2D texture = Resources.Load<Texture2D>(sheetPath);
            if (!texture || texture.width < EnemyWalkPhases || texture.height < EnemyWalkDirections)
            {
                Debug.LogWarning("Enemy walk sheet is missing or has the wrong dimensions: " +
                    sheetPath, this);
                continue;
            }

            // Generated sheets have four columns and rows, but their output size is not always
            // evenly divisible by four. Use the complete pixels of each cell and ignore the
            // transparent one-to-three-pixel edge remainder rather than rejecting the sheet.
            int cellWidth = texture.width / EnemyWalkPhases;
            int cellHeight = texture.height / EnemyWalkDirections;

            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            Sprite idle = EnemyArt(kind);
            if (!idle || !idle.texture.isReadable || !texture.isReadable)
            {
                Debug.LogWarning("Enemy walk sheet and idle sprite must be readable: " + kind, this);
                continue;
            }

            Rect idleRect = idle.textureRect;
            Rect idleBounds = OpaqueBounds(idle.texture.GetPixels32(), idle.texture.width,
                Mathf.RoundToInt(idleRect.x), Mathf.RoundToInt(idleRect.y),
                Mathf.RoundToInt(idleRect.width), Mathf.RoundToInt(idleRect.height));
            Vector2 idleSize = new Vector2(idleBounds.width / idleRect.width, idleBounds.height / idleRect.height);
            float idleFoot = idleBounds.yMin / idleRect.height;
            float enemySize = kind < 2 ? 1 : kind;
            Color32[] pixels = texture.GetPixels32();
            Sprite[] frames = new Sprite[EnemyWalkDirections * EnemyWalkPhases];
            Vector2[] scales = new Vector2[EnemyWalkDirections];

            for (int direction = 0; direction < EnemyWalkDirections; direction++)
            {
                Rect[] bounds = new Rect[EnemyWalkPhases];
                Rect union = new Rect(cellWidth, cellHeight, 0, 0);
                for (int phase = 0; phase < EnemyWalkPhases; phase++)
                {
                    bounds[phase] = OpaqueBounds(pixels, texture.width, phase * cellWidth,
                        texture.height - (direction + 1) * cellHeight, cellWidth, cellHeight);
                    union.xMin = Mathf.Min(union.xMin, bounds[phase].xMin);
                    union.yMin = Mathf.Min(union.yMin, bounds[phase].yMin);
                    union.xMax = Mathf.Max(union.xMax, bounds[phase].xMax);
                    union.yMax = Mathf.Max(union.yMax, bounds[phase].yMax);
                }

                // Use cell width as the sprite's pixels-per-unit. This keeps the generated
                // rectangular cells in the same world-space proportions as the idle sprites.
                Vector2 scale = new Vector2(idleSize.x * enemySize / (union.width / cellWidth),
                    idleSize.y * enemySize / (union.height / cellWidth));
                scales[direction] = scale;
                float cellY = texture.height - (direction + 1) * cellHeight;
                for (int phase = 0; phase < EnemyWalkPhases; phase++)
                {
                    float pivotY = (bounds[phase].yMin - cellY + .5f -
                        idleFoot * enemySize * cellWidth / scale.y) / cellHeight;
                    pivotY = Mathf.Clamp01(pivotY);
                    frames[direction * EnemyWalkPhases + phase] = Sprite.Create(texture,
                        new Rect(phase * cellWidth, texture.height - (direction + 1) * cellHeight,
                            cellWidth, cellHeight), new Vector2(.5f, pivotY), cellWidth);
                }
            }
            enemyWalkFrames[kind] = frames;
            enemyWalkScales[kind] = scales;
        }
    }

    static Rect OpaqueBounds(Color32[] pixels, int textureWidth, int startX, int startY, int width, int height)
    {
        int left = width, bottom = height, right = -1, top = -1;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            if (pixels[(startY + y) * textureWidth + startX + x].a <= 8) continue;
            left = Mathf.Min(left, x); bottom = Mathf.Min(bottom, y);
            right = Mathf.Max(right, x); top = Mathf.Max(top, y);
        }
        return right < 0 ? new Rect(0, 0, width, height) :
            Rect.MinMaxRect(left, bottom, right + 1, top + 1);
    }

    static int EnemyAttackFacing(Vector2 direction)
    {
        if (Mathf.Abs(direction.y) >= Mathf.Abs(direction.x)) return direction.y < 0 ? 0 : 3;
        return direction.x < 0 ? 1 : 2;
    }

    void StartEnemyAttack(Enemy enemy, Vector2 direction)
    {
        if (enemy.kind < 0 || enemy.kind >= enemyAttackFrames.Length ||
            enemyAttackFrames[enemy.kind] == null) return;
        enemy.attackFacing = EnemyAttackFacing(direction);
        enemy.attackEnd = time + EnemyAttackSeconds;
    }

    void SetEnemySprite(Enemy enemy, Sprite sprite)
    {
        if (!sprite || enemy.art.sprite == sprite) return;
        enemy.art.sprite = sprite;
        Vector3 bounds = sprite.bounds.size;
        enemy.art.transform.localScale = new Vector3(enemy.Size / bounds.x, enemy.Size / bounds.y, 1);
    }

    void SetEnemyAttackSprite(Enemy enemy, Sprite sprite, Vector2 scale)
    {
        if (!sprite || enemy.art.sprite == sprite) return;
        enemy.art.sprite = sprite;
        enemy.art.transform.localScale = new Vector3(scale.x, scale.y, 1);
    }

    void TickEnemyAttackAnimations()
    {
        foreach (Enemy enemy in enemies)
        {
            if (!enemy.art || enemy.kind < 0 || enemy.kind >= EnemyWalkSheetPaths.Length) continue;
            Sprite[] attackFrames = enemyAttackFrames[enemy.kind];
            if (time < enemy.attackEnd && attackFrames != null)
            {
                float elapsed = EnemyAttackSeconds - (enemy.attackEnd - time);
                int phase = Mathf.Clamp(Mathf.FloorToInt(elapsed / EnemyAttackSeconds * EnemyAttackPhases),
                    0, EnemyAttackPhases - 1);
                SetEnemyAttackSprite(enemy, attackFrames[enemy.attackFacing * EnemyAttackPhases + phase],
                    enemyAttackScales[enemy.kind][enemy.attackFacing]);
                continue;
            }

            if (InCave)
            {
                SetEnemySprite(enemy, EnemyArt(enemy.kind));
                continue;
            }

            Sprite[] walkFrames = enemyWalkFrames[enemy.kind];
            if (enemy.walking && walkFrames != null)
            {
                int walkFrame = Mathf.FloorToInt(enemy.walkPhase) % EnemyWalkPhases;
                SetEnemyAttackSprite(enemy, walkFrames[enemy.walkFacing * EnemyWalkPhases + walkFrame],
                    enemyWalkScales[enemy.kind][enemy.walkFacing]);
            }
            else SetEnemySprite(enemy, EnemyArt(enemy.kind));
        }
    }

    ForestAnimatedActor SpawnActor(ForestAnimatedActor prefab, Vector2 point, float size, int order)
    {
        if (!prefab) return null;
        ForestAnimatedActor actor = Instantiate(prefab, (Vector3)point, Quaternion.identity, visuals);
        actor.transform.localScale *= size;
        actor.Initialize(this, order);
        if (actor.mainSprite) return actor;
        Debug.LogWarning("Animated prefab needs a SpriteRenderer. Using the static sprite.", prefab);
        Destroy(actor.gameObject);
        return null;
    }
}
