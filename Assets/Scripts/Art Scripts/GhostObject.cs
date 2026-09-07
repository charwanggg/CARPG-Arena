using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GhostObject : MonoBehaviour
{
    [SerializeField] private Material blueMat;
    [SerializeField] private Material redMat;
    [SerializeField] private MeshRenderer baseRenderer;
    private Material runtimeMaterial;
    [SerializeField] private Transform visualRoot;
    private GameObject visualInstance;
    private List<SkinnedMeshRenderer> skinRenderers;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private GhostColors ghostColor;

    public void Awake()
    {
        
        runtimeMaterial = blueMat;
        
    }

    public void SetActor(Actor actor)
    {
        // if (a is Hero h)
        // {
        //     
        //     if (this.gameObject.activeInHierarchy)
        //     {
        //         RiggedMiniAnimator.SetIdle(animator, h.ActorData.idlePose);
        //     }
        // }
        this.transform.rotation = Quaternion.LookRotation(actor.ObjectTransform.forward);
        if (visualInstance) {Destroy(visualInstance);}

        visualInstance = Instantiate(
            actor.ActorData.ModelPrefab,
            visualRoot);
        visualInstance.transform.localPosition -= Vector3.up * 0.05f;
        Animator animator = visualInstance.GetComponentInChildren<Animator>();

        //SWITCH THIS OUT WHEN DOING POSES
        if (actor.ActorData.idlePose != null)
        {
            RiggedMiniAnimator.SetIdle(
            animator,
            actor.ActorData.idlePose);
        }
        else
        {
            animator.enabled = false;
        }
        
        // ApplyGhostMaterial(
        //     visualInstance.GetComponentsInChildren<Renderer>());
        switch (ghostColor)
        {
            case GhostColors.Red: SetMaterial(redMat); break;
            case GhostColors.Blue: SetMaterial(blueMat); break;
            default: SetMaterial(blueMat); break;
        }
    }

    // public void ApplyGhostMaterial(Renderer[] renderers)
    // {
    //     skinRenderers = parent.GetComponentsInChildren<SkinnedMeshRenderer>().ToList();
    //     runtimeMaterial = blueMat;

    //     foreach (Renderer r in skinRenderers)
    //         r.sharedMaterial = runtimeMaterial;
    //     baseRenderer.sharedMaterial = runtimeMaterial;
    // }
    public void ApplyGhostMaterial(Renderer[] renderers)
    {
        skinRenderers = this.GetComponentsInChildren<SkinnedMeshRenderer>().ToList();
        runtimeMaterial = blueMat;

        foreach (Renderer r in skinRenderers)
            r.sharedMaterial = runtimeMaterial;
        baseRenderer.sharedMaterial = runtimeMaterial;
    }

    public void SetColor(GhostColors newGhostColor)
    {
        ghostColor = newGhostColor;    
    }
    public void SetMaterial(Material newMaterial)
    {
        runtimeMaterial = newMaterial;
        skinRenderers = this.GetComponentsInChildren<SkinnedMeshRenderer>().ToList();
        runtimeMaterial = blueMat;

        foreach (Renderer r in skinRenderers)
            r.sharedMaterial = runtimeMaterial;

        baseRenderer.sharedMaterial = runtimeMaterial;
    }
}


public enum GhostColors
{
    Red,
    Blue,
}
