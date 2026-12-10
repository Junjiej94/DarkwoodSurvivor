using UnityEngine;

public partial class ForestGame
{
    enum NarrativeState { StartMenu, Prologue, ForestVictory, CaveVictory, None }

    static readonly string[] ProloguePages = {
        "The old ward beneath Darkwood has failed.",
        "Creatures from the deep now spill into the forest, drawn to a stolen ember.",
        "You carry the last ember-sigil. Find its source—and seal the breach."
    };

    NarrativeState narrative;
    int narrativePage;
    float narrativeNext;

    bool NarrativeActive => narrative != NarrativeState.None;

    string NarrativeTitle => narrative == NarrativeState.StartMenu ? "DARKWOOD SURVIVOR" :
        narrative == NarrativeState.Prologue ? "THE LAST EMBER" :
        narrative == NarrativeState.ForestVictory ? "THE FOREST BREATHES" : "THE BREACH IS SEALED";

    string NarrativeBody => narrative == NarrativeState.StartMenu
        ? "The ward is failing. Carry the last ember into Darkwood and face what waits below."
        : narrative == NarrativeState.Prologue ? ProloguePages[narrativePage]
        : narrative == NarrativeState.ForestVictory
            ? "The forest guardian falls, and its corruption loosens.\n\nIn the roots below, a cold wind answers. A path into the buried caverns has opened."
            : "The heart of the breach shatters.\n\nThe ember-sigil burns bright one last time, sealing the dark below. Darkwood will heal. You return—not unscarred, but victorious.";

    string NarrativeHint => narrative == NarrativeState.StartMenu ? "" : narrative == NarrativeState.Prologue
        ? "The story continues automatically · Space to skip"
        : "Click Continue or press Space/Enter";

    void ResetNarrative()
    {
        narrative = NarrativeState.StartMenu;
        narrativePage = 0;
        narrativeNext = 0;
    }

    void StartJourney()
    {
        if (narrative != NarrativeState.StartMenu) return;
        narrative = NarrativeState.Prologue;
        narrativePage = 0;
        narrativeNext = Time.unscaledTime + 3.8f;
    }

    void TickNarrative()
    {
        if (narrative == NarrativeState.StartMenu) return;
        bool continuePressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
        if (narrative == NarrativeState.Prologue)
        {
            if (continuePressed)
            {
                narrative = NarrativeState.None;
                return;
            }
            if (Time.unscaledTime < narrativeNext) return;
            narrativePage++;
            if (narrativePage >= ProloguePages.Length) narrative = NarrativeState.None;
            else narrativeNext = Time.unscaledTime + 3.8f;
            return;
        }

        if (!continuePressed) return;
        ContinueBossEpilogue();
    }

    void ContinueBossEpilogue()
    {
        if (narrative == NarrativeState.ForestVictory)
        {
            portal = DrawSprite("Exit", ringSprite, Color.white, Point(bossTile), 2, 1);
            portal.color = new Color(.4f, .8f, 1);
        }
        else if (narrative == NarrativeState.CaveVictory) won = true;
        narrative = NarrativeState.None;
    }

    void BeginBossEpilogue()
    {
        if (InCave) FinishRunClock();
        narrative = InCave ? NarrativeState.CaveVictory : NarrativeState.ForestVictory;
    }
}
