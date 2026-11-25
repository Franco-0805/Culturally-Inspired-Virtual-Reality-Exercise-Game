public static class RaceResultUtility
{
    public static string FormatTime(float seconds)
    {
        if (seconds < 0f)
            seconds = 0f;

        int totalSeconds = (int)seconds;
        int minutes = totalSeconds / 60;
        int remainingSeconds = totalSeconds % 60;
        return minutes.ToString("00") + ":" + remainingSeconds.ToString("00");
    }

    public static int CalculateScore(float seconds)
    {
        if (seconds < 0f)
            seconds = 0f;

        int score = 100 - (int)(seconds * 1.2f);
        if (score < 1)
            return 1;
        if (score > 100)
            return 100;

        return score;
    }

    public static int CalculateStars(int score)
    {
        if (score >= 80)
            return 3;
        if (score >= 50)
            return 2;

        return 1;
    }
}
