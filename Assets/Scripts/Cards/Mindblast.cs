using UnityEngine;

// The basic yellow card: costs 0 and gives energy back, like a battery,
// so the player can afford one more (or a more expensive) card this turn.
public class Mindblast : Card
{
    int damage = 2;
    // Set by DeckManager when the card is drawn.
    int FinalDamage => owner != null ? owner.OutgoingDamage(damage, ColorWhenPlayed) : damage;

    public override string Description => $"Draw cards until hand is full. Deal {FinalDamage} for each card drawn";

    public override void playFromHand()
    {
        while (deck.DrawOne())
        {
            CardManager.playerAttacksTarget(FinalDamage, target);
        }
    }
}
