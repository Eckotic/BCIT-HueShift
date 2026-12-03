using UnityEngine;

// The basic yellow card: costs 0 and gives energy back, like a battery,
// so the player can afford one more (or a more expensive) card this turn.
public class Brainstorm : Card
{
    // Set by DeckManager when the card is drawn.
    [SerializeField] private int cardDraw = 3;

    public override string Description => $"Draw {cardDraw} cards";

    public override void playFromHand()
    {
        CardManager.playerDrawsCard(cardDraw, deck);
    }
}
