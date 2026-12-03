using UnityEngine;

public partial class ForestGame
{
    [Header("Room 2: Cave")]
    public TextAsset caveMap;
    public float[] caveTileWeights = { 80, 15, 4, .05f, .15f, .003f, 1 };
    public Sprite caveFloor, caveRock, caveRubble, caveBat, caveSpider, caveMiniboss, caveBoss;
    public ForestAnimatedActor caveBatPrefab, caveSpiderPrefab, caveMinibossPrefab, caveBossPrefab;
    bool InCave => room == 2;
    string RoomName => InCave ? "Cave" : "Forest";
    float[] GenerationWeights => InCave ? caveTileWeights : tileWeights;
    Sprite FloorArt => InCave ? caveFloor : grass;
    Sprite ObstacleArt => InCave ? caveRock : tree;
    Sprite ClearedArt => InCave ? caveRubble : stump;

    void LoadCaveArt()
    {
        if (!caveFloor) caveFloor = Resources.Load<Sprite>("CaveArt/cave_floor");
        if (!caveRock) caveRock = Resources.Load<Sprite>("CaveArt/cave_rock");
        if (!caveRubble) caveRubble = Resources.Load<Sprite>("CaveArt/cave_rubble");
        if (!caveBat) caveBat = Resources.Load<Sprite>("CaveArt/cave_bat");
        if (!caveSpider) caveSpider = Resources.Load<Sprite>("CaveArt/cave_spider");
        if (!caveMiniboss) caveMiniboss = Resources.Load<Sprite>("CaveArt/cave_miniboss");
        if (!caveBoss) caveBoss = Resources.Load<Sprite>("CaveArt/cave_boss");
    }

    Sprite EnemyArt(int kind) => InCave
        ? kind == 3 ? caveBoss : kind == 2 ? caveMiniboss : kind == 1 ? caveSpider : caveBat
        : kind == 3 ? bossArt : kind == 2 ? miniArt : kind == 1 ? rangedArt : meleeArt;

    ForestAnimatedActor EnemyPrefab(int kind) => InCave
        ? kind == 3 ? caveBossPrefab : kind == 2 ? caveMinibossPrefab : kind == 1 ? caveSpiderPrefab : caveBatPrefab
        : kind == 3 ? bossPrefab : kind == 2 ? minibossPrefab : kind == 1 ? rangedPrefab : meleePrefab;
}
