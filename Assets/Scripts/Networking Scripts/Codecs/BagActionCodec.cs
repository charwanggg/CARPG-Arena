using System.Collections.Generic;
using System.IO;

// Body: inventory slot count, followed by one hand count per slot.
public sealed class BagActionCodec : IChoiceCodec
{
    public static readonly BagActionCodec Instance = new BagActionCodec();

    public void Write(SimpleAction action, BinaryWriter writer)
    {
        if (action is not BagAction bag || !bag.isInputComplete ||
            bag.ActionUser?.Inventory == null)
            throw new InvalidDataException("Bag action has no valid final hand setup");

        IWeapon[] inventory = bag.ActionUser.Inventory;
        writer.Write(inventory.Length);
        foreach (IWeapon weapon in inventory)
        {
            int hands = 0;
            if (weapon != null && !bag.WeaponHands.TryGetValue(weapon, out hands))
                throw new InvalidDataException("Bag action omitted an inventory weapon");
            writer.Write((byte)hands);
        }
    }

    public void ReadInto(SimpleAction action, BinaryReader reader)
    {
        if (action is not BagAction bag || bag.ActionUser is not Hero hero ||
            hero.Inventory == null || reader.BaseStream.Length - reader.BaseStream.Position < 4)
            throw new InvalidDataException("Invalid bag action context or choice length");

        int count = reader.ReadInt32();
        if (count != hero.Inventory.Length ||
            reader.BaseStream.Length - reader.BaseStream.Position != count)
            throw new InvalidDataException("Bag choice does not match inventory slots");

        var handsByWeapon = new Dictionary<IWeapon, int>();
        int handsUsed = 0;
        for (int i = 0; i < count; i++)
        {
            IWeapon weapon = hero.Inventory[i];
            int hands = reader.ReadByte();
            if (weapon == null)
            {
                if (hands != 0) throw new InvalidDataException("Empty inventory slot uses hands");
                continue;
            }
            if (hands > weapon.MaxHands || !handsByWeapon.TryAdd(weapon, hands))
                throw new InvalidDataException("Bag choice contains invalid or repeated weapon hands");
            handsUsed += hands;
            if (handsUsed > hero.HandSize)
                throw new InvalidDataException("Bag choice exceeds available hands");
        }

        if (!hero.IsLegalBagRearrangement(handsByWeapon))
            throw new InvalidDataException("Bag choice is not a legal rearrangement");
        bag.SetFinalBagSetUp(handsByWeapon);
        if (!bag.isInputComplete)
            throw new InvalidDataException("Bag action rejected its final hand setup");
    }
}
