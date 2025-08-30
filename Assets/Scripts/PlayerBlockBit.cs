using System;
using UnityEngine;
using UnityEngine.TextCore.Text;

public class PlayerBlockBit : IReaction
{
    private Hero reactor;
    private float chance;
    private bool currIsSuccess;
    private float _neg;
    public float DMGmult => 1 - _neg;
    public int ActionCost => 1;
    public string ResolutionInfo => "Blocked!";
    public GameObject Token => TokenManager.Instance.BlockToken;
    public PlayerBlockBit(Hero p)
    {
        reactor = p;
        _neg = 0.7f + reactor.DMGnegation;
        // rollReaction();
    }

    // private void rollReaction()
    // {
    //     float chance = ((float)reactor.DFS) / ((float)(reactor.DFS + 5));
    //     Debug.Log(chance);
    //     if (UnityEngine.Random.Range(0f, 1f) < chance)
    //     {
    //         currIsSuccess = true;
    //     }
    //     else
    //     {
    //         currIsSuccess = false;
    //     }
    // }
    // public bool isSuccessful => currIsSuccess;
    
}