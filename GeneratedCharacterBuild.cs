using System;
using System.Collections.Generic;

[Serializable]
public class GeneratedCharacterBuild
{
    public BodyTone tone;

    public Dictionary<PartGroup, CharacterPartGroupSet_SO> chosenSets = new();
    public Dictionary<SlotId, CharacterBodyPart_SO> chosenParts = new();

    public CharacterHead_SO chosenHead;
    public CharacterEye_SO chosenEye;
    public CharacterHair_SO chosenHair;

    public HashSet<SlotId> lockedSlots = new();

    public ArmorCostume_SO equippedArmor;

    public void LockSlot(SlotId slot)
    {
        lockedSlots.Add(slot);
    }

    public bool IsLocked(SlotId slot)
    {
        return lockedSlots.Contains(slot);
    }
}