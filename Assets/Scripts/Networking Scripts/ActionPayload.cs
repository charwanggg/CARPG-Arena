using Unity.Collections;
using Unity.Networking.Transport;
using UnityEngine;

// Wire format for one declared IAction. Discriminated union by `kind`.
// Filled fields vary per ActionKind:
//   Move/Sprint/Jump*       : actorDuelID, path
//   Save                    : actorDuelID
//   BasicAttack             : actorDuelID, weaponSlot, targetDuelID
//   Skill                   : actorDuelID, weaponSlot, skillID, targetDuelID OR targetSpace OR direction
public enum ActionKind : byte
{
    Unknown = 0,
    Move = 1,
    Sprint = 2,
    Jump = 3,
    JumpMove = 4,
    JumpSprint = 5,
    Save = 6,
    BasicAttack = 10,
    Skill = 20,
}

public struct ActionPayload
{
    public byte kind;
    public int actorDuelID;
    public int weaponSlot;       // -1 if N/A
    public int skillID;          // -1 if N/A
    public int targetDuelID;     // -1 if N/A
    public Vector2Int targetSpace;
    public Vector2Int direction;
    public Vector2Int[] path;    // null/empty if N/A

    public static ActionPayload Empty(ActionKind k, int actorDuelID) => new ActionPayload
    {
        kind = (byte)k,
        actorDuelID = actorDuelID,
        weaponSlot = -1,
        skillID = -1,
        targetDuelID = -1,
        targetSpace = new Vector2Int(-1, -1),
        direction = new Vector2Int(0, 0),
        path = null,
    };

    public void Write(ref DataStreamWriter w)
    {
        w.WriteByte(kind);
        w.WriteInt(actorDuelID);
        w.WriteInt(weaponSlot);
        w.WriteInt(skillID);
        w.WriteInt(targetDuelID);
        w.WriteInt(targetSpace.x);
        w.WriteInt(targetSpace.y);
        w.WriteInt(direction.x);
        w.WriteInt(direction.y);
        int n = path == null ? 0 : path.Length;
        w.WriteInt(n);
        for (int i = 0; i < n; i++)
        {
            w.WriteInt(path[i].x);
            w.WriteInt(path[i].y);
        }
    }

    public static ActionPayload Read(DataStreamReader r)
    {
        ActionPayload p = new ActionPayload();
        p.kind = r.ReadByte();
        p.actorDuelID = r.ReadInt();
        p.weaponSlot = r.ReadInt();
        p.skillID = r.ReadInt();
        p.targetDuelID = r.ReadInt();
        int sx = r.ReadInt(); int sy = r.ReadInt();
        p.targetSpace = new Vector2Int(sx, sy);
        int dx = r.ReadInt(); int dy = r.ReadInt();
        p.direction = new Vector2Int(dx, dy);
        int n = r.ReadInt();
        p.path = new Vector2Int[n];
        for (int i = 0; i < n; i++)
        {
            int px = r.ReadInt(); int py = r.ReadInt();
            p.path[i] = new Vector2Int(px, py);
        }
        return p;
    }
}
