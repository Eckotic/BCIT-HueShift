using UnityEngine;

public class ShieldBash : Card
{
    int block = 8;

    // Base block plus the colour buff the player will have when this resolves.
    int FinalBlock => owner != null ? owner.BlockGain(block, ColorWhenPlayed) : block;

    public override string Description => $"Gain {FinalBlock} block. Deal damage equal to block gained";

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Debug.Log("I cost " + cost + " energy and my color is " + color);
    }

    public override void playFromHand()
    {
        CardManager.targetGainsBlock(FinalBlock, owner);
        CardManager.playerAttacksTarget(FinalBlock, target);
    }
}
