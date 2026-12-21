// Which finishing strikes reach out with the free hand. A grab needs a torso at the executor's height to take hold of:
// low and four-legged bodies are pinned instead, fliers are seized by the weapon's own finish.
public static class ExecutionStyles
{
    public static bool Grabs(CombatController c,IExecutable t)
    {
        if(c==null || t==null)return false;
        if(t.Physique is ExecutionShape.Low or ExecutionShape.Quadruped or ExecutionShape.Flier)return false;
        return c.Variant.family is ExecutionFamily.Blade or ExecutionFamily.Curved or ExecutionFamily.Dagger or ExecutionFamily.Spear
            or ExecutionFamily.Axe or ExecutionFamily.Mace or ExecutionFamily.Unarmed or ExecutionFamily.Wand or ExecutionFamily.Focus;
    }
}
