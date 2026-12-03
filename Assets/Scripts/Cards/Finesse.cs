using UnityEngine;
using System.Collections;

public class Finesse : Card
{
    public override string Description => $"Gain 1 energy";

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Debug.Log("I cost " + cost + " energy and my color is " + color);
    }

    public override void playFromHand()
    {
        deck.GainEnergy(1);
    }

}
