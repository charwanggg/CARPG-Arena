using UnityEngine;

public interface IReaction
{
    string ResolutionInfo { get; }
    float DMGmult { get; }
    int ActionCost { get; }
    GameObject Token { get; }
    
}
