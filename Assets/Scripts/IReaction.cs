using UnityEngine;

public interface IReaction
{
    string resolutionInfo { get; }
    float DMGmult { get; }
    int ActionCost { get; }
}
