using System;
using UnityEngine;

public partial class ForestGame
{
    const string BestClearTimeKey = "DarkwoodSurvivor.BestClearSeconds";
    double runElapsed;
    float bestClearSeconds;
    bool runClockFinished;

    void ResetRunClock()
    {
        runElapsed = 0;
        runClockFinished = false;
        bestClearSeconds = PlayerPrefs.GetFloat(BestClearTimeKey, 0);
        if (float.IsNaN(bestClearSeconds) || float.IsInfinity(bestClearSeconds) || bestClearSeconds < 0)
            bestClearSeconds = 0;
    }

    void FinishRunClock()
    {
        if (runClockFinished || dead || runElapsed <= 0) return;
        runClockFinished = true;
        if (bestClearSeconds > 0 && runElapsed >= bestClearSeconds) return;
        bestClearSeconds = (float)runElapsed;
        PlayerPrefs.SetFloat(BestClearTimeKey, bestClearSeconds);
        PlayerPrefs.Save();
    }

    static string FormatRunTime(double seconds)
    {
        TimeSpan elapsed = TimeSpan.FromSeconds(Math.Max(0, seconds));
        return $"{(int)elapsed.TotalMinutes:00}:{elapsed.Seconds:00}.{elapsed.Milliseconds / 10:00}";
    }

    void DrawRunTimes()
    {
        if (NarrativeActive || choosing || paused || shopOpen || dead || won) return;
        float height = Screen.height / GUI.matrix.m11;
        float top = height - 48;
        var style = new GUIStyle(GUI.skin.label) { fontSize = 11 };
        Fill(new Rect(12, top, 178, 36), PanelColor);
        GUI.Label(new Rect(20, top + 2, 162, 16), $"Time: {FormatRunTime(runElapsed)}", style);
        GUI.Label(new Rect(20, top + 18, 162, 16),
            $"Best: {(bestClearSeconds > 0 ? FormatRunTime(bestClearSeconds) : "--:--")}", style);
    }
}
