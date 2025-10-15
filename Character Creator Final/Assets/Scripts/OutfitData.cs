using UnityEngine;

[System.Serializable]
public class OutfitData
{
    public string outfitName;
    public SO_BodyPart bodyPart;
    public SO_BodyPart hairPart;
    public SO_BodyPart torsoPart;
    public SO_BodyPart legsPart;

    public OutfitData(string name, SO_BodyPart body, SO_BodyPart hair, SO_BodyPart torso, SO_BodyPart legs)
    {
        outfitName = name;
        bodyPart = body;
        hairPart = hair;
        torsoPart = torso;
        legsPart = legs;
    }

    // Check if outfit has valid data
    public bool IsValid()
    {
        return bodyPart != null && hairPart != null && torsoPart != null && legsPart != null;
    }
}