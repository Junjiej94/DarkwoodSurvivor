using UnityEngine;

public partial class ForestGame
{
    [Header("Shop")]
    [Min(1)] public int healFivePrice = 10, healTenPrice = 18, fullHealPrice = 25;
    [Min(1)] public int damageUpgradePrice = 20, shieldUpgradePrice = 20;
    [Header("Level progression")]
    [Min(5)] public int firstLevelXp = 20;
    [Min(1)] public float xpGrowth = 1.35f;
    bool shopOpen;
    int baseDamageBonus;
    bool ShopAvailable => !choosing && !dead && !won && !NarrativeActive;

    int ShopPrice(int item)
    {
        switch (item)
        {
            case 0: return Mathf.Max(1, healFivePrice);
            case 1: return Mathf.Max(1, healTenPrice);
            case 2: return Mathf.Max(1, fullHealPrice);
            case 3: return Mathf.Max(1, damageUpgradePrice);
            default: return Mathf.Max(1, shieldUpgradePrice);
        }
    }

    bool CanBuy(int item) => ShopAvailable && item >= 0 && item < 5 &&
        gold >= ShopPrice(item) && (item >= 3 || hp < maxHp);

    void BuyShopItem(int item)
    {
        if (!shopOpen || !CanBuy(item)) return;
        gold -= ShopPrice(item);
        switch (item)
        {
            case 0: hp = Mathf.Min(maxHp, hp + 5); break;
            case 1: hp = Mathf.Min(maxHp, hp + 10); break;
            case 2: hp = maxHp; break;
            case 3: baseDamageBonus++; break;
            case 4: maxShield++; shield = Mathf.Min(maxShield, shield + 1); break;
        }
        PlaySfx(powerUpSfx);
    }

    bool HandleShopInput()
    {
        if (!ShopAvailable) { shopOpen = false; return false; }
        if (Input.GetKeyDown(KeyCode.B) || (shopOpen && Input.GetKeyDown(KeyCode.Escape)))
        {
            shopOpen = !shopOpen;
            return true;
        }
        if (!shopOpen) return false;
        for (int i = 0; i < 5; i++)
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) BuyShopItem(i);
        return true;
    }

    void DrawShop(float width, float height)
    {
        if (!ShopAvailable) return;
        if (!shopOpen)
        {
            if (GUI.Button(new Rect(width - 270, 15, 72, 27), "Shop [B]")) shopOpen = true;
            return;
        }
        Fill(new Rect(0, 0, width, height), new Color(0, 0, 0, .85f));
        var panel = new Rect(width / 2 - 220, height / 2 - 170, 440, 340);
        GUI.Box(panel, "SHOP");
        CenterLabel(new Rect(panel.x + 10, panel.y + 25, 420, 25),
            $"Gold {gold}   HP {hp}/{maxHp}   Shield {shield}/{maxShield}");
        string[] items = { "Heal +5 HP", "Heal +10 HP", "Full heal",
            "+1 damage to all weapons", "+1 maximum shield (fills +1)" };
        bool enabled = GUI.enabled;
        for (int i = 0; i < items.Length; i++)
        {
            GUI.enabled = enabled && CanBuy(i);
            if (GUI.Button(new Rect(panel.x + 20, panel.y + 60 + i * 38, 400, 32),
                $"{i + 1}  {items[i]}  -  {ShopPrice(i)} gold")) BuyShopItem(i);
        }
        GUI.enabled = enabled;
        CenterLabel(new Rect(panel.x + 10, panel.y + 253, 420, 24),
            $"Weapon damage bonus: +{baseDamageBonus}   |   Game paused");
        if (GUI.Button(new Rect(panel.x + 110, panel.y + 288, 220, 30), "Close [B / Esc]")) shopOpen = false;
    }
}
