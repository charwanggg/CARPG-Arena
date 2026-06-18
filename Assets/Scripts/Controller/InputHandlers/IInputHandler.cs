using UnityEngine;

public interface IInputHandler
{
    void OnMouseDown(Vector2 pos);
    void OnMouseUp(Vector2 pos);
    void OnMouseMove(Vector2 pos);
    void OnAltUp(Vector2 pos);
    void OnAltDown(Vector2 pos);
    void SetController(PlayerController c);
    void Enter();
    void Exit();
    void FirstInitialize();
    void HideIndicators();

    void InitializeInput();
    //bool isInputComplete { get; }
}

public interface IUndoableInput
{
    bool canUndo {get; }
    void Undo();
}
