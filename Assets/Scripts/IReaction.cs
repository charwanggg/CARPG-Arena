using UnityEngine;

public interface IReaction
{
    string resolutionInfo { get; }
    float DMGmult { get; }
    bool isSuccessful { get; }
}
