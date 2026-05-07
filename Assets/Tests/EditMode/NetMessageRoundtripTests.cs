using NUnit.Framework;
using Unity.Collections;
using Unity.Networking.Transport;

[TestFixture]
public class NetMessageRoundtripTests
{
    [Test]
    public void NetWelcome_RoundtripsAssignedTeam()
    {
        var original = new NetWelcome { assignedTeam = 1 };

        var read = Roundtrip(original, reader => new NetWelcome(reader));

        Assert.AreEqual(1, read.assignedTeam);
    }

    [Test]
    public void NetSkillLoadout_RoundtripsWeaponOrder()
    {
        var original = new NetSkillLoadout
        {
            weaponOrder = new[] { 3, 0, 1, 2, 7, 5, 4, 6 },
            skillIDsPerWeapon = NewJagged(8, 0),
        };

        var read = Roundtrip(original, reader => new NetSkillLoadout(reader));

        Assert.AreEqual(original.weaponOrder, read.weaponOrder);
    }

    [Test]
    public void NetSkillLoadout_RoundtripsJaggedSkillArray()
    {
        var original = new NetSkillLoadout
        {
            weaponOrder = new[] { 0, 1, 2, 3, 4, 5, 6, 7 },
            skillIDsPerWeapon = new[]
            {
                new[] { 10, 11, 12 },
                new[] { 20, 21 },
                new int[0],
                new[] { 40 },
                new[] { 50, 51, 52 },
                new int[0],
                new[] { 70 },
                new[] { 80, 81 },
            },
        };

        var read = Roundtrip(original, reader => new NetSkillLoadout(reader));

        Assert.AreEqual(original.skillIDsPerWeapon.Length, read.skillIDsPerWeapon.Length);
        for (int i = 0; i < original.skillIDsPerWeapon.Length; i++)
        {
            Assert.AreEqual(original.skillIDsPerWeapon[i], read.skillIDsPerWeapon[i],
                $"row {i} should roundtrip");
        }
    }

    [Test]
    public void NetSkillLoadout_NullArraysSerializeAsEmpty()
    {
        // Senders may pass nulls (e.g. empty initial state); receivers should
        // observe empty arrays rather than nulls so callers don't NRE.
        var original = new NetSkillLoadout { weaponOrder = null, skillIDsPerWeapon = null };

        var read = Roundtrip(original, reader => new NetSkillLoadout(reader));

        Assert.IsNotNull(read.weaponOrder);
        Assert.AreEqual(0, read.weaponOrder.Length);
        Assert.IsNotNull(read.skillIDsPerWeapon);
        Assert.AreEqual(0, read.skillIDsPerWeapon.Length);
    }

    // Helpers --------------------------------------------------------

    private static T Roundtrip<T>(T original, System.Func<DataStreamReader, T> ctor)
        where T : NetMessage
    {
        var buffer = new NativeArray<byte>(4096, Allocator.Temp);
        try
        {
            var writer = new DataStreamWriter(buffer);
            original.Serialize(ref writer);
            int len = writer.Length;

            var reader = new DataStreamReader(buffer.GetSubArray(0, len));
            reader.ReadByte(); // production NetUtility.OnData consumes the opcode here
            return ctor(reader);
        }
        finally
        {
            buffer.Dispose();
        }
    }

    private static int[][] NewJagged(int rows, int colsPerRow)
    {
        var result = new int[rows][];
        for (int i = 0; i < rows; i++) result[i] = new int[colsPerRow];
        return result;
    }
}
