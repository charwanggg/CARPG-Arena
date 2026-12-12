using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Collections;
using UnityEngine;

public sealed class NetSubmitHuskTeam : NetMessage
{
    [Serializable]
    private sealed class TeamPayload
    {
        public HuskBuild[] builds;
    }

    private static readonly UTF8Encoding PayloadEncoding = new(false, true);
    private readonly byte[] payload;

    public NetSubmitHuskTeam(IReadOnlyList<ActorDataAndBuild> members)
    {
        Code = OpCode.SUBMIT_HUSK_TEAM;
        if (members == null || members.Count != HuskTeamBuilder.TeamSize)
            throw new ArgumentException($"Submit exactly {HuskTeamBuilder.TeamSize} husk builds.", nameof(members));

        var builds = new HuskBuild[members.Count];
        for (int i = 0; i < members.Count; i++)
        {
            HuskBuild build = members[i].Build;
            if (build == null)
                throw new ArgumentException("Each team slot needs a husk build.", nameof(members));

            builds[i] = build;
        }

        payload = PayloadEncoding.GetBytes(JsonUtility.ToJson(new TeamPayload { builds = builds }));
        if (payload.Length >= NetSkillLoadout.PacketCapacity)
            throw new InvalidDataException("The husk team exceeds the network packet capacity.");
    }

    public NetSubmitHuskTeam(DataStreamReader reader)
    {
        Code = OpCode.SUBMIT_HUSK_TEAM;
        int length = reader.Length - reader.GetBytesRead();
        if (length <= 0 || length >= NetSkillLoadout.PacketCapacity)
        {
            payload = Array.Empty<byte>();
            return;
        }

        payload = new byte[length];
        for (int i = 0; i < length; i++)
            payload[i] = reader.ReadByte();
    }

    public override void Serialize(ref DataStreamWriter writer)
    {
        base.Serialize(ref writer);
        foreach (byte value in payload)
            writer.WriteByte(value);
    }

    public bool TryGetBuilds(out HuskBuild[] builds)
    {
        builds = null;
        if (payload.Length == 0)
            return false;

        TeamPayload team;
        try
        {
            team = JsonUtility.FromJson<TeamPayload>(PayloadEncoding.GetString(payload));
        }
        catch (ArgumentException)
        {
            return false;
        }

        if (team?.builds?.Length != HuskTeamBuilder.TeamSize)
            return false;

        foreach (HuskBuild build in team.builds)
        {
            if (build == null)
                return false;
        }

        builds = team.builds;
        return true;
    }
}
