using System.IO;
using Unity.Collections;
using Unity.Networking.Transport;

public struct WeaponLoadout
{
    public int prefabIndex;
    public int[] skillIDs;
}

public struct ActorLoadout
{
    public int duelID;
    public WeaponLoadout[] weapons;
}

// Host-selected inventories, addressed by stable actor IDs rather than turn order.
public class NetSkillLoadout : NetMessage
{
    public ActorLoadout[] actors;

    public NetSkillLoadout()
    {
        Code = OpCode.SKILL_LOADOUT;
    }

    public NetSkillLoadout(DataStreamReader reader) : this()
    {
        Deserialize(reader);
    }

    public override void Serialize(ref DataStreamWriter writer)
    {
        writer.WriteByte((byte)Code);
        writer.WriteInt(actors.Length);
        foreach (ActorLoadout actor in actors)
        {
            writer.WriteInt(actor.duelID);
            writer.WriteInt(actor.weapons.Length);
            foreach (WeaponLoadout weapon in actor.weapons)
            {
                writer.WriteInt(weapon.prefabIndex);
                writer.WriteInt(weapon.skillIDs.Length);
                foreach (int skillID in weapon.skillIDs) writer.WriteInt(skillID);
            }
        }
    }

    public override void Deserialize(DataStreamReader reader)
    {
        actors = new ActorLoadout[ReadCount(ref reader)];
        for (int i = 0; i < actors.Length; i++)
        {
            int duelID = reader.ReadInt();
            var weapons = new WeaponLoadout[ReadCount(ref reader)];
            for (int j = 0; j < weapons.Length; j++)
            {
                int prefabIndex = reader.ReadInt();
                var skills = new int[ReadCount(ref reader)];
                for (int k = 0; k < skills.Length; k++) skills[k] = reader.ReadInt();
                weapons[j] = new WeaponLoadout { prefabIndex = prefabIndex, skillIDs = skills };
            }
            actors[i] = new ActorLoadout { duelID = duelID, weapons = weapons };
        }
        if (reader.HasFailedReads) throw new InvalidDataException("Truncated actor loadout");
    }

    private static int ReadCount(ref DataStreamReader reader)
    {
        int count = reader.ReadInt();
        if (reader.HasFailedReads || count < 0 || count > (reader.Length - reader.GetBytesRead()) / sizeof(int))
            throw new InvalidDataException("Invalid actor loadout count");
        return count;
    }
}
