public static class QuestFlags
{
    public static bool HasLightPulse;
    public static bool BossDefeated;

    public static void Reset()
    {
        HasLightPulse = false;
        BossDefeated = false;
    }
}
