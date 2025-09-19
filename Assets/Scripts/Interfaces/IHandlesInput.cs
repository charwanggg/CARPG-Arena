using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public interface IHandlesInput
{
    void HandleInput(PlayerController pc);
    bool isInputComplete { get; }
}
