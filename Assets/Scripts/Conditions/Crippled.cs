public class Crippled : Buff
{
    public override bool IsBuff => false;
    public override bool isType(BuffType t)
    {
        return t == BuffType.Dazed || t == BuffType.MoveSpeedPercent;
    } 
    public override float getModifierOfType(BuffType t)
    {
        if (t == BuffType.MoveSpeedPercent)
        {
            return -0.9f;
        }
        return 0f;
    }

    private Actor afflictedCharacter;

    public Crippled()
    {
        Name = "Crippled";
    }

    public override void OnApply(Actor c)
    {
        afflictedCharacter = c;
        afflictedCharacter.OnTurnEnd += Remove;
    }

    public override void OnRemove()
    {
        afflictedCharacter.OnTurnEnd -= Remove;
        afflictedCharacter = null;
    }

    private void Remove()
    {
        afflictedCharacter?.RemoveBuff(this);
    }
}