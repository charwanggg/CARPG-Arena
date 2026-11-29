using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Collections;
using UnityEngine;

// The host sends roster order and stable definition IDs before either side creates actors.
public class NetSkillLoadout : NetMessage
{
    public const int PacketCapacity = 48 * 1024;
    [Serializable] private class Roster
    {
        public string map, spawns;
        public bool skipIntro;
        public BattleType battleType;
        public List<Team> teams = new();
    }

    [Serializable] private class Team
    {
        public int id;
        public bool player;
        public List<Member> members = new();
    }

    [Serializable] private class Member
    {
        public string definitionID;
        public bool hasBuild;
        public HuskBuild build;
    }

    private readonly byte[] payload;

    public NetSkillLoadout(BattleRequest request)
    {
        Code = OpCode.SKILL_LOADOUT;
        var roster = new Roster {
            map = request.MapName, spawns = request.SpawnSetName,
            skipIntro = request.SkipBattleIntro, battleType = request.BattleType
        };
        foreach (var source in request.TeamInfo)
        {
            var team = new Team { id = source.TeamID, player = source.isPlayer };
            foreach (var member in source.Members)
            {
                var id = member.Data.DefinitionID;
                if (string.IsNullOrEmpty(id) || GeneralInfoManager.Instance.GetActorDefinition(id) != member.Data)
                    throw new InvalidDataException($"Actor '{member.Data.name}' has no unique registered definition ID.");
                team.members.Add(new Member { definitionID = id, hasBuild = member.Build != null, build = member.Build });
            }
            roster.teams.Add(team);
        }
        payload = Encoding.UTF8.GetBytes(JsonUtility.ToJson(roster));
        if (payload.Length + 1 > PacketCapacity)
            throw new InvalidDataException("Battle roster exceeds the network packet capacity.");
    }

    public NetSkillLoadout(DataStreamReader reader)
    {
        Code = OpCode.SKILL_LOADOUT;
        int length = reader.Length - reader.GetBytesRead();
        if (length <= 0 || length >= PacketCapacity) throw new InvalidDataException("Invalid battle roster length.");
        payload = new byte[length];
        for (int i = 0; i < length; i++) payload[i] = reader.ReadByte();
    }

    public override void Serialize(ref DataStreamWriter writer)
    {
        writer.WriteByte((byte)Code);
        foreach (byte b in payload) writer.WriteByte(b);
    }

    public BattleRequest ToRequest(GeneralInfoManager catalog)
    {
        var roster = JsonUtility.FromJson<Roster>(Encoding.UTF8.GetString(payload));
        if (roster?.teams == null) throw new InvalidDataException("Missing network roster.");
        var teams = new List<TeamInfo>();
        foreach (var team in roster.teams)
        {
            var members = new List<ActorDataAndBuild>();
            foreach (var member in team.members)
            {
                var data = catalog.GetActorDefinition(member.definitionID);
                if (data == null) throw new InvalidDataException($"Unknown actor definition '{member.definitionID}'.");
                members.Add(new ActorDataAndBuild { Data = data, Build = member.hasBuild ? member.build : null });
            }
            teams.Add(new TeamInfo { TeamID = team.id, isPlayer = team.player, Members = members });
        }
        return new BattleRequest { MapName = roster.map, SpawnSetName = roster.spawns, SkipBattleIntro = roster.skipIntro,
            BattleType = roster.battleType, TeamInfo = teams };
    }
}
