using UnityEngine;

public static class CardManager : object
{

    public static void playerAttacksTarget(int x, BattleEntity target)
    {
        target.TakeDamage(x);
    }
    public static void targetGainsBlock(int x, BattleEntity target)
    {
        if (target != null)
        {
            target.GainBlock(x);
        }
    }
    public static void playerGainsEnergy(int x, DeckManager deck)
    {
        if (deck == null)
        {
            Debug.LogWarning("playerGainsEnergy: no DeckManager to give energy to.");
            return;
        }
        deck.GainEnergy(x);
    }

    public static void playerDrawsCard(int x, DeckManager deck)
    {
        if (deck == null)
        {
            Debug.LogWarning("targetDrawsCard: no DeckManager to give energy to.");
            return;
        }
        for (int i = 0; i < x; i++)
        {
            deck.DrawOne();
        }
    }
}
