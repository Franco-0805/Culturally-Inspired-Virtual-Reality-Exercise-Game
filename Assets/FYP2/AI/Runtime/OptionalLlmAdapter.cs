using System;
using System.Collections;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace FYP2.AI
{
    /// <summary>
    /// Layer 2 optional zero-cost local Ollama / OpenAI-compatible HTTP adapter.
    /// Protected by a strict timeout and CircuitBreaker; fails cleanly to Layer 1 without blocking VR frames.
    /// </summary>
    public sealed class OptionalLlmAdapter
    {
        readonly CircuitBreaker breaker;

        public CircuitBreaker Breaker => breaker;

        public OptionalLlmAdapter(CircuitBreaker circuitBreaker = null)
        {
            breaker = circuitBreaker ?? new CircuitBreaker(2, 30.0);
        }

        public IEnumerator TryGenerate(AgentSettings settings, string systemPrompt, string userPrompt, Action<string> onResult)
        {
            if (settings == null || settings.mode == AgentProviderMode.OfflineOnly || string.IsNullOrWhiteSpace(settings.endpoint))
            {
                onResult?.Invoke(null);
                yield break;
            }

            if (!breaker.AllowRequest())
            {
                onResult?.Invoke(null);
                yield break;
            }

            JObject payload;
            if (settings.mode == AgentProviderMode.LocalOllama)
            {
                payload = new JObject
                {
                    ["model"] = settings.model,
                    ["stream"] = false,
                    ["messages"] = new JArray
                    {
                        new JObject { ["role"] = "system", ["content"] = systemPrompt },
                        new JObject { ["role"] = "user", ["content"] = userPrompt }
                    }
                };
            }
            else
            {
                payload = new JObject
                {
                    ["model"] = settings.model,
                    ["temperature"] = 0.4,
                    ["max_tokens"] = 180,
                    ["messages"] = new JArray
                    {
                        new JObject { ["role"] = "system", ["content"] = systemPrompt },
                        new JObject { ["role"] = "user", ["content"] = userPrompt }
                    }
                };
            }

            byte[] body = Encoding.UTF8.GetBytes(payload.ToString(Formatting.None));
            using (var request = new UnityWebRequest(settings.endpoint, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                if (settings.mode == AgentProviderMode.OpenAICompatible && !string.IsNullOrWhiteSpace(settings.apiKey))
                    request.SetRequestHeader("Authorization", "Bearer " + settings.apiKey);
                request.timeout = Mathf.Clamp(Mathf.CeilToInt(settings.timeoutSeconds), 1, 10);

                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success || string.IsNullOrWhiteSpace(request.downloadHandler?.text))
                {
                    breaker.RecordFailure();
                    onResult?.Invoke(null);
                    yield break;
                }

                try
                {
                    string reply = ParseReply(settings.mode, request.downloadHandler.text);
                    if (string.IsNullOrWhiteSpace(reply))
                    {
                        breaker.RecordFailure();
                        onResult?.Invoke(null);
                        yield break;
                    }
                    breaker.RecordSuccess();
                    onResult?.Invoke(reply.Trim());
                }
                catch
                {
                    breaker.RecordFailure();
                    onResult?.Invoke(null);
                }
            }
        }

        public static string ParseReply(AgentProviderMode mode, string rawJson)
        {
            if (string.IsNullOrWhiteSpace(rawJson)) return null;
            var obj = JObject.Parse(rawJson);
            string text = mode == AgentProviderMode.LocalOllama
                ? (string)obj["message"]?["content"] ?? (string)obj["response"]
                : (string)obj["choices"]?[0]?["message"]?["content"];
            if (string.IsNullOrWhiteSpace(text)) return null;
            return text.Length > 420 ? text.Substring(0, 420).Trim() : text.Trim();
        }
    }
}
