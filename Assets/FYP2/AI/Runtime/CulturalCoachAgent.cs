using System;
using System.Collections;
using FYP2.LocalData;
using FYP2.Shared;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace FYP2.AI
{
    /// <summary>
    /// Unified Facade for Master Lin (林师傅): Hybrid Offline-First AI Cultural & Fitness Coach.
    /// Zero mandatory cost: runs 100% locally via BDI/Tool-Calling Reasoner, and optionally
    /// enhances phrasing via free local Ollama (localhost:11434) with Circuit Breaker fallback.
    /// </summary>
    public sealed class CulturalCoachAgent
    {
        public static readonly CulturalCoachAgent Shared = new CulturalCoachAgent();

        readonly LocalCoachReasoner localReasoner = new LocalCoachReasoner();
        readonly OptionalLlmAdapter llmAdapter;

        public CircuitBreaker Breaker => llmAdapter.Breaker;

        public CulturalCoachAgent(CircuitBreaker breaker = null)
        {
            llmAdapter = new OptionalLlmAdapter(breaker);
        }

        public static AgentSettings LoadSettings()
        {
            try { return AgentSettings.FromJson(LocalGameDatabase.Config("ai_coach_settings")); }
            catch { return new AgentSettings(); }
        }

        public static void SaveSettings(AgentSettings settings)
        {
            if (settings == null) return;
            try { LocalGameDatabase.SetConfig("ai_coach_settings", settings.ToJson(), true); }
            catch { }
        }

        public AgentResponse AskSync(AgentIntent intent, string profileId = null, JObject context = null, bool persistMemory = false, string scene = "hub")
        {
            var resp = localReasoner.Reason(intent, profileId, context);
            resp.circuitState = llmAdapter.Breaker.State;
            if (persistMemory)
            {
                try { LocalGameDatabase.AppendAgentMemory(scene, "coach", resp.textEn, profileId); }
                catch { }
            }
            return resp;
        }

        public void AskAsync(MonoBehaviour runner, AgentIntent intent, Action<AgentResponse> onDone, string profileId = null, JObject context = null, string scene = "hub")
        {
            var fallback = AskSync(intent, profileId, context, persistMemory: false, scene: scene);
            var settings = LoadSettings();
            if (!runner || !runner.isActiveAndEnabled || settings.mode == AgentProviderMode.OfflineOnly)
            {
                onDone?.Invoke(fallback);
                return;
            }
            runner.StartCoroutine(RunHybrid(settings, intent, fallback, onDone, profileId, scene));
        }

        IEnumerator RunHybrid(AgentSettings settings, AgentIntent intent, AgentResponse baseline, Action<AgentResponse> onDone, string profileId, string scene)
        {
            float start = Time.realtimeSinceStartup;
            bool chinese = SessionLanguage.IsChinese;
            string sys = chinese
                ? "你是马来西亚文化VR游园的AI教练林师傅。请基于下方真实运动与文化数据，用温和专业、2-3句简明中文给出个性化指导，不要编造数据。"
                : "You are Master Lin, AI Cultural & Fitness Coach for a Malaysian Heritage VR Exergame. Rephrase the grounded telemetry below into 2-3 warm, encouraging, concise sentences without inventing facts.";
            string user = $"Intent: {intent}\nTools: {string.Join(", ", baseline.toolsUsed)}\nGrounded facts:\n{baseline.Localized(chinese)}";

            string llmReply = null;
            yield return llmAdapter.TryGenerate(settings, sys, user, r => llmReply = r);

            float elapsedMs = (Time.realtimeSinceStartup - start) * 1000f;
            if (!string.IsNullOrWhiteSpace(llmReply))
            {
                var enhanced = new AgentResponse
                {
                    textEn = chinese ? baseline.textEn : llmReply,
                    textZh = chinese ? llmReply : baseline.textZh,
                    providerUsed = settings.mode == AgentProviderMode.LocalOllama ? $"Ollama({settings.model})" : $"LLM({settings.model})",
                    toolsUsed = baseline.toolsUsed,
                    usedFallback = false,
                    latencyMs = elapsedMs,
                    recommendedGameId = baseline.recommendedGameId,
                    circuitState = llmAdapter.Breaker.State
                };
                try { LocalGameDatabase.AppendAgentMemory(scene, "coach_llm", llmReply, profileId); } catch { }
                onDone?.Invoke(enhanced);
            }
            else
            {
                baseline.usedFallback = true;
                baseline.latencyMs = elapsedMs;
                baseline.circuitState = llmAdapter.Breaker.State;
                try { LocalGameDatabase.AppendAgentMemory(scene, "coach_fallback", baseline.textEn, profileId); } catch { }
                onDone?.Invoke(baseline);
            }
        }
    }
}
