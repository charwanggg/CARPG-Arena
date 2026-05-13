using Unity.Collections;
using Unity.Networking.Transport;

// Host-authoritative match-init bundle. Carries:
//   - weaponOrder: permutation of TempWeaponList after host's Fisher-Yates shuffle.
//                  weaponOrder[i] = original index of the weapon now at slot i.
//   - skillIDsPerWeapon: for each post-shuffle weapon slot, the skill registry IDs to apply.
//
// Sent by host once at match start; guest applies before completing DuelManager match init.
public class NetSkillLoadout : NetMessage
{
    public int[] weaponOrder;
    public int[][] skillIDsPerWeapon;

    public NetSkillLoadout()
    {
        Code = OpCode.SKILL_LOADOUT;
    }

    public NetSkillLoadout(DataStreamReader reader)
    {
        Code = OpCode.SKILL_LOADOUT;
        Deserialize(reader);
    }

    public override void Serialize(ref DataStreamWriter writer)
    {
        writer.WriteByte((byte)Code);

        int n = weaponOrder == null ? 0 : weaponOrder.Length;
        writer.WriteInt(n);
        for (int i = 0; i < n; i++) writer.WriteInt(weaponOrder[i]);

        int m = skillIDsPerWeapon == null ? 0 : skillIDsPerWeapon.Length;
        writer.WriteInt(m);
        for (int i = 0; i < m; i++)
        {
            int[] row = skillIDsPerWeapon[i];
            int rn = row == null ? 0 : row.Length;
            writer.WriteInt(rn);
            for (int j = 0; j < rn; j++) writer.WriteInt(row[j]);
        }
    }

    public override void Deserialize(DataStreamReader reader)
    {
        int n = reader.ReadInt();
        weaponOrder = new int[n];
        for (int i = 0; i < n; i++) weaponOrder[i] = reader.ReadInt();

        int m = reader.ReadInt();
        skillIDsPerWeapon = new int[m][];
        for (int i = 0; i < m; i++)
        {
            int rn = reader.ReadInt();
            skillIDsPerWeapon[i] = new int[rn];
            for (int j = 0; j < rn; j++) skillIDsPerWeapon[i][j] = reader.ReadInt();
        }
    }

    public override void ReceivedOnClient()
    {
        NetUtility.C_SKILL_LOADOUT?.Invoke(this);
    }

    public override void ReceivedOnServer(NetworkConnection cnn)
    {
        NetUtility.S_SKILL_LOADOUT?.Invoke(this, cnn);
    }
}
