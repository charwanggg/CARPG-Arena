using System;
using System.Collections.Generic;
using UnityEngine;

public class TurnDeclarationCanvas : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private static TurnDeclarationCanvas instance;
    
    public static TurnDeclarationCanvas Instance
    {
        get => instance;
    }
    [SerializeField] private Transform content;
    [SerializeField] private GameObject genericToken;
    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    public void AddDeclaration(IAction a)
    {
        if (a.Token == null)
        {
            Instantiate(genericToken, content);
        }
        else
        {
            Instantiate(a.Token, content);
        }
    }

    public void UpdateDeclaration()
    {
        Clear();
    }

    public void Clear()
    {
        List<GameObject> children = new List<GameObject>();

        foreach (Transform child in content)
        {
            children.Add(child.gameObject);
        }

        foreach (GameObject child in children)
        {
            Destroy(child);
        }
    }
}
