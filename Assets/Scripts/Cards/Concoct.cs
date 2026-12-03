using UnityEngine;

public class Concoct : Card
{
    int block = 5;
    int draw = 1;

    // Base block plus the colour buff the player will have when this resolves.
    int FinalBlock => owner != null ? owner.BlockGain(block, ColorWhenPlayed) : block;

    public override string Description => $"Gain {FinalBlock} block. Draw {draw} card";

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Debug.Log("I cost " + cost + " energy and my color is " + color);
    }

    public override void playFromHand()
    {
        CardManager.targetGainsBlock(FinalBlock, target);
        CardManager.playerDrawsCard(draw, deck);
    }
}
