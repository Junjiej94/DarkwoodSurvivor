using UnityEngine;

public partial class ForestGame
{
    [Header("Developer tools (Editor and Development Builds only)")]
    public bool enableDeveloperTools = true;
    [Min(3)] public float bossTeleportDistance = 6;
    bool developerPanel, developerEditingWave, clearDeveloperFocus;
    string developerWaveInput = "1";
    string developerStatus = "";
    bool DeveloperAvailable => enableDeveloperTools && (Application.isEditor || Debug.isDebugBuild);
    bool DeveloperCanAct => !choosing && !dead && !won;

    bool HandleDeveloperInput()
    {
        if (!DeveloperAvailable) return false;
        if (Input.GetKeyDown(KeyCode.F8))
        {
            developerPanel = !developerPanel;
            developerWaveInput = stage.ToString();
            clearDeveloperFocus = true;
            developerEditingWave = false;
            return true;
        }
        if (!DeveloperCanAct) return false;
        if (Input.GetKeyDown(KeyCode.F9))
        {
            DeveloperNextFloor();
            return true;
        }
        if (Input.GetKeyDown(KeyCode.F10))
        {
            DeveloperTeleportBoss();
            return true;
        }
        return developerPanel && developerEditingWave;
    }

    void DeveloperSetWave()
    {
        if (!DeveloperAvailable || !DeveloperCanAct || NarrativeActive) return;
        if (!int.TryParse(developerWaveInput, out int requested) || requested < 1 || requested > 100)
        {
            developerStatus = "Enter a wave number from 1 to 100.";
            return;
        }
        stage = requested;
        stageRemaining = Mathf.Max(1, stageSeconds);
        developerStatus = $"Wave set to {stage}. Countdown restarted.";
        GUI.FocusControl(null);
        developerEditingWave = false;
    }

    void DeveloperNextFloor()
    {
        if (!DeveloperAvailable || !DeveloperCanAct) return;
        if (room >= 3)
        {
            developerStatus = "Already on the final floor.";
            return;
        }
        room++;
        BuildRoom();
        developerStatus = $"Moved to floor {room}.";
    }

    bool DeveloperSpotFree(Vector2 point)
    {
        if (Blocked(point, .32f) || safeWall.Contains(Cell(point))) return false;
        foreach (Enemy enemy in enemies)
            if (DeveloperOverlapsEnemy(point, enemy)) return false;
        foreach (Enemy enemy in dormant.Values)
            if (DeveloperOverlapsEnemy(point, enemy)) return false;
        foreach (Chest chest in chests)
            if (Vector2.SqrMagnitude(point - chest.point) < 1) return false;
        return true;
    }

    static bool DeveloperOverlapsEnemy(Vector2 point, Enemy enemy)
    {
        Vector2 offset = point - enemy.point;
        float separation = enemy.Size / 2 + .65f;
        return Mathf.Abs(offset.x) < separation && Mathf.Abs(offset.y) < separation;
    }

    void DeveloperTeleportBoss()
    {
        if (!DeveloperAvailable || !DeveloperCanAct) return;
        if (boss == null || boss.hp <= 0)
        {
            developerStatus = "No living boss on this floor.";
            return;
        }
        float preferred = Mathf.Clamp(bossTeleportDistance, 3, 30);
        float minimum = Mathf.Max(3, boss.Size / 2 + 1.5f);
        int radius = Mathf.CeilToInt(preferred + 6);
        Vector2Int center = Cell(boss.point);
        Vector2 destination = position;
        float best = float.PositiveInfinity;
        for (int y = -radius; y <= radius; y++)
        for (int x = -radius; x <= radius; x++)
        {
            Vector2 point = Point(center + new Vector2Int(x, y));
            float distance = Vector2.Distance(point, boss.point);
            if (distance < minimum || distance > radius) continue;
            float score = Mathf.Abs(distance - preferred);
            if (score >= best || !DeveloperSpotFree(point)) continue;
            best = score;
            destination = point;
        }
        if (float.IsPositiveInfinity(best))
        {
            developerStatus = "No clear landing spot near the boss.";
            return;
        }
        position = destination;
        opening = null;
        progress = chopEnd = 0;
        lastWakeCell = new Vector2Int(-100, -100);
        WakeEnemies();
        RefreshView();
        developerStatus = $"Teleported {Vector2.Distance(position, boss.point):0.0} blocks from boss.";
    }

    void DrawDeveloperPanel(float width)
    {
        if (!DeveloperAvailable) return;
        if (clearDeveloperFocus)
        {
            GUI.FocusControl(null);
            clearDeveloperFocus = false;
        }
        if (!developerPanel)
        {
            GUI.Label(new Rect(width - 160, 49, 150, 24), "F8  Developer tools");
            return;
        }
        Rect panel = new Rect(width - 270, 82, 258, 273);
        GUI.Box(panel, "Developer tools · F8 to close");
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && DeveloperCanAct && room < 3;
        if (GUI.Button(new Rect(panel.x + 10, panel.y + 28, 238, 28), "F9 · Next floor"))
            DeveloperNextFloor();
        GUI.enabled = enabled && DeveloperCanAct && boss != null && boss.hp > 0;
        if (GUI.Button(new Rect(panel.x + 10, panel.y + 62, 238, 28), "F10 · Teleport near boss"))
            DeveloperTeleportBoss();
        GUI.enabled = enabled && DeveloperCanAct && !NarrativeActive;
        GUI.Label(new Rect(panel.x + 10, panel.y + 98, 106, 24), $"Wave: {stage}");
        GUI.SetNextControlName("DeveloperWaveInput");
        developerWaveInput = GUI.TextField(new Rect(panel.x + 120, panel.y + 98, 128, 24),
            developerWaveInput, 3);
        developerEditingWave = GUI.GetNameOfFocusedControl() == "DeveloperWaveInput";
        if (GUI.Button(new Rect(panel.x + 10, panel.y + 128, 238, 28), "Set wave number"))
            DeveloperSetWave();
        if (GUI.Button(new Rect(panel.x + 10, panel.y + 162, 238, 28), "+100 Gold"))
        {
            gold = (int)System.Math.Min(int.MaxValue, (long)gold + 100);
            developerStatus = $"Gold: {gold}";
            GUI.FocusControl(null);
            developerEditingWave = false;
        }
        GUI.enabled = enabled;
        GUI.Label(new Rect(panel.x + 10, panel.y + 197, 238, 22), "Editing pauses gameplay. Apply to resume.");
        GUI.Label(new Rect(panel.x + 10, panel.y + 222, 238, 48), developerStatus,
            new GUIStyle(GUI.skin.label) { wordWrap = true });
    }
}
