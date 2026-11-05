using System;
using System.IO;

// Read reconstructs an action against the current planning ghost. It must not
// execute the action or advance the ghost; Hero does that between actions.
public interface IActionCodec
{
    byte TypeID { get; }
    Type ActionType { get; }
    void Write(SimpleAction action, BinaryWriter writer);
    SimpleAction Read(Actor actor, BinaryReader reader);
}
