using System;
using System.Collections.Generic;

public class DragonBoatPerformanceRecord
{
    public const string DragonBoatGameKey = "dragonboat";

    public string Game { get; private set; }
    public int Score { get; private set; }
    public int Stars { get; private set; }
    public int PlayTimeSeconds { get; private set; }
    public string TimeText { get; private set; }
    public string Timestamp { get; private set; }

    public DragonBoatPerformanceRecord(int score, int stars, int playTimeSeconds, string timeText, string timestamp)
    {
        Game = DragonBoatGameKey;
        Score = score;
        Stars = stars;
        PlayTimeSeconds = playTimeSeconds;
        TimeText = string.IsNullOrEmpty(timeText) ? "00:00" : timeText;
        Timestamp = string.IsNullOrEmpty(timestamp) ? DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") : timestamp;
    }

    public Dictionary<string, object> ToFirestoreData()
    {
        return new Dictionary<string, object>
        {
            { "game", Game },
            { "score", Score },
            { "playTime", PlayTimeSeconds },
            { "timeText", TimeText },
            { "stars", Stars },
            { "timestamp", Timestamp }
        };
    }

    public static DragonBoatPerformanceRecord FromFirestoreData(Dictionary<string, object> data)
    {
        if (data == null)
            data = new Dictionary<string, object>();

        int score = ReadInt(data, "score");
        int playTime = ReadInt(data, "playTime");
        int stars = ReadInt(data, "stars");
        string timeText = ReadString(data, "timeText");
        string timestamp = ReadString(data, "timestamp");

        return new DragonBoatPerformanceRecord(score, stars, playTime, timeText, timestamp);
    }

    private static int ReadInt(Dictionary<string, object> data, string key)
    {
        if (!data.TryGetValue(key, out object value) || value == null)
            return 0;

        if (value is int intValue)
            return intValue;

        if (value is long longValue)
            return (int)longValue;

        if (int.TryParse(value.ToString(), out int parsed))
            return parsed;

        return 0;
    }

    private static string ReadString(Dictionary<string, object> data, string key)
    {
        if (!data.TryGetValue(key, out object value) || value == null)
            return "";

        return value.ToString();
    }
}
