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
    public Crippled()
    {
        Name = "Crippled";
        Duration = BattleDuration.Turns(1);
    }
}
