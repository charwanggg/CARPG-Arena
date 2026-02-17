using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public interface IHandlesInput
{
    void InitializeInput(PlayerController pc);
    void HandleInput(PlayerController pc);
    bool isInputComplete { get; }
}
