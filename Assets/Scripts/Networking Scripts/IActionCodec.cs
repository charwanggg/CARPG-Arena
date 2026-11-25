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

public interface IChoiceCodec
{
    void Write(SimpleAction action, BinaryWriter writer);
    void ReadInto(SimpleAction action, BinaryReader reader);
}

// Actions with no player-selected fields still need an explicit choice format.
public sealed class NoChoiceCodec : IChoiceCodec
{
    public static readonly NoChoiceCodec Instance = new NoChoiceCodec();

    public void Write(SimpleAction action, BinaryWriter writer) { }

    public void ReadInto(SimpleAction action, BinaryReader reader) { }
}
