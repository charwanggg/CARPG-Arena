using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.VFX;

public class MoveBit : IActionBit
{
    private ICharacter actor;
    private IUnit unit;
    private float _dur;
    private VisualEffect vfx;
    private Vector2Int destination;
    private int movespeed;
    public MoveBit(ICharacter a, Vector2Int d, int ms)
    {
        actor = a;
        unit = (IUnit)a;
        destination = d;
        if (ms == 0)
        {
            _dur = 0.2f;
        }
        else
        {
            _dur = 1 / (float)ms;
            Debug.Log(_dur);
        }
    }

    public float dur
    {
        get
        {
            return _dur;
        }
    }
    public void SetDur(float d)
    {
        _dur = d;
    }

    public void Resolve(out string info)
    {
        info = "";
        unit.MoveTo(destination);
    }
    public void SetVFX(VisualEffect v)
    {
        vfx = v;
    }
    public VisualEffect GetVFX()
    {
        return null;
    }

    public IEnumerator AnimationCoroutine
    {
        get
        {
            Vector3 start = actor.ObjectTransform.position;
            Vector3 end = BattleField.BoardToWorldSpace(destination);
            float elapsed = 0f;
            while (elapsed < dur)
            {
                float t = elapsed / dur;
                actor.ObjectTransform.position = Vector3.Lerp(start, end, t);
                elapsed += Time.deltaTime;
                yield return null;
            }
            actor.ObjectTransform.position = end;
        }
    }
}
