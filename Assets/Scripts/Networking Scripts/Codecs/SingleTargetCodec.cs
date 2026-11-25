using System;
using System.IO;

public sealed class SingleTargetCodec : IChoiceCodec
{
    public static readonly SingleTargetCodec Instance = new SingleTargetCodec();

    public void Write(SimpleAction action, BinaryWriter writer)
    {
        if (action is not SingleTarget singleTarget)
            throw new InvalidDataException("Single target choice requires a SingleTarget action");
        ITargetable target = singleTarget.Target;
        if (target == null || !target.DuelID.HasValue)
            throw new InvalidDataException("Single target has no DuelID");

        writer.Write(target.DuelID.Value);
    }

    public void ReadInto(SimpleAction action, BinaryReader reader)
    {
        if (action is not SingleTarget st)
        {
            throw new InvalidDataException($"SingleTargetCodec.Read: action is not a SingleTarget type");
        }
        int duelID = reader.ReadInt32();
        DuelManager duelManager = DuelManager.Instance;
        if (duelManager == null)
            throw new InvalidDataException("No active duel to resolve the target");
        IBoardEntity target = duelManager.GetBoardEntityByDuelID(duelID);
        if (target is ITargetable targetable)
        {
            st.TargetTargetable(targetable);
            if (!ReferenceEquals(st.Target, targetable))
                throw new InvalidDataException($"Action rejected target with DuelID {duelID}");
        }
        else
        {
            throw new InvalidDataException($"SingleTargetCodec.Read: no ITargetable with DuelID {duelID}");
        }
    }
}
