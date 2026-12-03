using UnityEngine;
using Random = UnityEngine.Random;

public partial class ForestGame
{
    [Header("Timed stages")]
    [Min(1)] public float stageSeconds = 60;
    [Min(1)] public int firstStageEnemies = 8;
    [Min(1)] public int extraEnemiesPerStage = 4;
    [Min(2)] public float stageSpawnMinDistance = 8;
    [Min(2)] public float stageSpawnMaxDistance = 14;
    int stage = 1;
    float stageRemaining;

    void ResetStages()
    {
        stage = 1;
        stageRemaining = Mathf.Max(1, stageSeconds);
    }

    void TickStages(float elapsed)
    {
        stageRemaining -= elapsed;
        while (stageRemaining <= 0)
        {
            stage++;
            stageRemaining += Mathf.Max(1, stageSeconds);
            int count = Mathf.Max(1, firstStageEnemies) + (stage - 2) * Mathf.Max(1, extraEnemiesPerStage);
            SpawnStageEnemies(count);
        }
    }

    void SpawnStageEnemies(int count)
    {
        float minimum = Mathf.Max(2, stageSpawnMinDistance);
        float maximum = Mathf.Max(minimum + 1, stageSpawnMaxDistance);
        // A finite search keeps a crowded or obstructed map from hanging the game.
        int spawned = 0;
        for (int attempt = 0; attempt < count * 40 && spawned < count; attempt++)
        {
            float angle = Random.Range(0, Mathf.PI * 2);
            float radius = Mathf.Sqrt(Random.Range(minimum * minimum, maximum * maximum));
            Vector2 point = position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            Vector2Int tile = Cell(point);
            if (!Inside(tile.x, tile.y) || safeWall.Contains(tile)) continue;
            if (tiles[tile.y, tile.x] != 0 && tiles[tile.y, tile.x] != 2) continue;
            point = Point(tile);
            if (Vector2.Distance(point, position) < minimum || Vector2.Distance(point, position) > maximum) continue;
            if (!EnemyCanStand(tile, .4f) || dormant.ContainsKey(tile) || StageSpawnOccupied(point)) continue;
            dormant.Add(tile, NewEnemy(tile, Random.Range(0, 2)));
            spawned++;
        }
        lastWakeCell = new Vector2Int(-100, -100);
        if (spawned < count)
            Debug.Log($"Stage {stage}: placed {spawned}/{count} enemies. Nearby spawn space is full.", this);
    }

    bool StageSpawnOccupied(Vector2 point)
    {
        foreach (Enemy enemy in enemies)
        {
            Vector2 offset = point - enemy.point;
            float separation = enemy.Size / 2 + .5f;
            if (Mathf.Abs(offset.x) < separation && Mathf.Abs(offset.y) < separation) return true;
        }
        foreach (Enemy enemy in dormant.Values)
        {
            if (enemy.kind < 2) continue;
            Vector2 offset = point - enemy.point;
            float separation = enemy.Size / 2 + .5f;
            if (Mathf.Abs(offset.x) < separation && Mathf.Abs(offset.y) < separation) return true;
        }
        foreach (Chest chest in chests)
            if (Vector2.SqrMagnitude(chest.point - point) < 1) return true;
        return Vector2.Distance(Point(bossTile), point) < 3;
    }
}
