using UnityEngine;

// The basic yellow card: costs 0 and gives energy back, like a battery,
// so the player can afford one more (or a more expensive) card this turn.
public class BasicIdeate : Card
{
    // Set by DeckManager when the card is drawn.
    [SerializeField] private int cardDraw = 1;

    public override string Description => $"Draw {cardDraw} card.";

    public override void playFromHand()
    {
        CardManager.playerDrawsCard(cardDraw, deck);
    }
}
