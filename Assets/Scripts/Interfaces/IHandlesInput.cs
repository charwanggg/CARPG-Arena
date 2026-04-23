using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public interface IHandlesInput
{
    IInputHandler GetInputHandler(); 
    void InitializeInput(PlayerController pc);
    //void HandleInput(PlayerController pc);
    bool isInputComplete { get; }
}
