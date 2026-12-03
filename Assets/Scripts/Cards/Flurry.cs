using UnityEngine;
using System.Collections;

public class Flurry : Card
{
    int damage = 1;

    // Base damage plus the colour buff the player will have when this resolves.
    int FinalDamage => owner != null ? owner.OutgoingDamage(damage, ColorWhenPlayed) : damage;

    public override string Description => $"Deal {FinalDamage} damage 3 times";

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Debug.Log("I cost " + cost + " energy and my color is " + color);
    }

    public override void playFromHand()
    {
        CardManager.playerAttacksTarget(FinalDamage, target);
        CardManager.playerAttacksTarget(FinalDamage, target);
        CardManager.playerAttacksTarget(FinalDamage, target);
    }

}
