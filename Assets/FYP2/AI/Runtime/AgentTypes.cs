using System;
using Newtonsoft.Json.Linq;

namespace FYP2.AI
{
    public enum AgentProviderMode
    {
        OfflineOnly,
        LocalOllama,
        OpenAICompatible
    }

    public enum AgentIntent
    {
        HubGreeting,
        DiagnoseWeakness,
        FitnessReport,
        RecommendNext,
        CulturalStory,
        PostRaceDragonBoat,
        PostSessionLantern,
        PostSessionTaiChi,
        SocraticHint
    }

    [Serializable]
    public sealed class AgentSettings
    {
        public AgentProviderMode mode = AgentProviderMode.OfflineOnly;
        public string endpoint = "http://localhost:11434/api/chat";
        public string model = "qwen2.5:3b";
        public string apiKey = "";
        public float timeoutSeconds = 3.0f;

        public static AgentSettings FromJson(JObject json)
        {
            var s = new AgentSettings();
            if (json == null) return s;
            if (Enum.TryParse((string)json["mode"], true, out AgentProviderMode parsed)) s.mode = parsed;
            if (!string.IsNullOrWhiteSpace((string)json["endpoint"])) s.endpoint = (string)json["endpoint"];
            if (!string.IsNullOrWhiteSpace((string)json["model"])) s.model = (string)json["model"];
            if (!string.IsNullOrWhiteSpace((string)json["apiKey"])) s.apiKey = (string)json["apiKey"];
            float? t = (float?)json["timeoutSeconds"];
            if (t.HasValue && t.Value >= 0.5f && t.Value <= 15f) s.timeoutSeconds = t.Value;
            return s;
        }

        public JObject ToJson() => new JObject
        {
            ["mode"] = mode.ToString(),
            ["endpoint"] = endpoint,
            ["model"] = model,
            ["timeoutSeconds"] = timeoutSeconds
        };
    }

    public sealed class AgentToolResult
    {
        public string toolName;
        public JObject data;
        public string summary;
    }

    public sealed class AgentResponse
    {
        public string textEn;
        public string textZh;
        public string providerUsed;
        public string[] toolsUsed;
        public bool usedFallback;
        public float latencyMs;
        public string recommendedGameId;
        public CircuitState circuitState;

        public string Localized(bool chinese) => chinese && !string.IsNullOrEmpty(textZh) ? textZh : textEn;
    }
}
