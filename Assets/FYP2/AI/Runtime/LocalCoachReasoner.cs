using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace FYP2.AI
{
    /// <summary>
    /// Layer 1 zero-cost, 0ms offline BDI/Utility coach ("Master Lin / 林师傅").
    /// Always available regardless of internet connectivity or LLM availability.
    /// </summary>
    public sealed class LocalCoachReasoner
    {
        public AgentResponse Reason(AgentIntent intent, string profileId = null, JObject context = null)
        {
            var tools = new List<string>();
            string recGame = null;
            string en, zh;

            switch (intent)
            {
                case AgentIntent.HubGreeting:
                {
                    var ov = AgentToolRegistry.GetPlayerOverview(profileId);
                    var fit = AgentToolRegistry.GetFitnessStats(profileId);
                    var rec = AgentToolRegistry.RecommendNextGame(profileId);
                    tools.AddRange(new[] { ov.toolName, fit.toolName, rec.toolName });
                    recGame = (string)rec.data["gameId"];
                    string name = (string)ov.data["profileName"];
                    int sessions = (int)ov.data["totalSessions"];
                    float kcal = (float)fit.data["totalKcal"];
                    int codex = (int)ov.data["codexUnlocked"];

                    if (sessions == 0)
                    {
                        en = $"Welcome, {name}! I am Master Lin, your Cultural Park AI Coach.\nStart with Dragon Boat for hydrodynamic cardio, or Lantern Riddles to light up your first sky lanterns.";
                        zh = $"欢迎来到文化游园，{name}！我是你的 AI 文化健身教练「林师傅」。\n建议先体验「赛龙舟」感受流体力学划桨与节奏竞速，或前往「元宵灯谜」放飞祈福孔明灯。";
                    }
                    else
                    {
                        en = $"Welcome back, {name}! You have logged {sessions} sessions (~{kcal:0.0} kcal) and unlocked {codex} heritage entries.\nNext suggestion: {GameNameEn(recGame)} — {(string)rec.data["reasonEn"]}";
                        zh = $"欢迎回来，{name}！你已累计完成 {sessions} 场体验（约消耗 {kcal:0.0} 千卡），解锁 {codex} 条文化图鉴。\n今日推荐：{GameNameZh(recGame)} — {(string)rec.data["reasonZh"]}";
                    }
                    break;
                }

                case AgentIntent.DiagnoseWeakness:
                {
                    var db = AgentToolRegistry.GetDragonBoatDiagnostics(profileId);
                    var lr = AgentToolRegistry.GetLanternDiagnostics(profileId);
                    var tc = AgentToolRegistry.GetTaiChiDiagnostics(profileId);
                    tools.AddRange(new[] { db.toolName, lr.toolName, tc.toolName });

                    var linesEn = new List<string>();
                    var linesZh = new List<string>();

                    int races = (int)db.data["raceCount"];
                    if (races > 0)
                    {
                        float mad = (float)db.data["latestMadMs"];
                        float med = (float)db.data["latestMedianMs"];
                        float spd = (float)db.data["latestAvgSpeed"];
                        if (mad >= 0 && mad > 75f)
                        {
                            linesEn.Add($"• Dragon Boat: timing spread MAD is {mad:0} ms (variable). Anchor your pull on the drum flash.");
                            linesZh.Add($"• 赛龙舟：节奏离散度 MAD 为 {mad:0} ms（略波动），建议紧盯鼓面光环稳定发力。");
                        }
                        else if (mad >= 0 && Math.Abs(med) > 60f)
                        {
                            string dirEn = med < 0 ? "early" : "late";
                            string dirZh = med < 0 ? "偏早" : "偏晚";
                            linesEn.Add($"• Dragon Boat: median offset is {med:+0;-0;0} ms ({dirEn}), avg speed {spd:0.0} m/s.");
                            linesZh.Add($"• 赛龙舟：节奏中位偏差 {med:+0;-0;0} ms（{dirZh}），均速 {spd:0.0} m/s，微调入水时机即可提速。");
                        }
                        else
                        {
                            linesEn.Add($"• Dragon Boat: steady rhythm! {((int)db.data["unlockedStage"] + 1)}/5 rivers unlocked, avg speed {spd:0.0} m/s.");
                            linesZh.Add($"• 赛龙舟：节奏稳健！已解锁 {((int)db.data["unlockedStage"] + 1)}/5 条河道，均速 {spd:0.0} m/s。");
                        }
                    }
                    else
                    {
                        linesEn.Add("• Dragon Boat: no races yet — try Sarawak River to benchmark your rhythm.");
                        linesZh.Add("• 赛龙舟：暂无记录，建议先挑战砂拉越河建立节奏基线。");
                    }

                    int runs = (int)lr.data["runCount"];
                    if (runs > 0)
                    {
                        float theta = (float)lr.data["irtTheta"];
                        float acc = (float)lr.data["averageAccuracy"] * 100f;
                        linesEn.Add($"• Lantern Riddles: IRT mastery θ={theta:+0.00;-0.00;0.00}, accuracy {acc:0}%. Try Adaptive Streak to push higher difficulty.");
                        linesZh.Add($"• 猜灯谜：IRT 文化能力值 θ={theta:+0.00;-0.00;0.00}，准确率 {acc:0}%。可开启「自适应连胜」挑战高阶谜题。");
                    }
                    else
                    {
                        linesEn.Add("• Lantern Riddles: not yet played — great for cultural heritage recall.");
                        linesZh.Add("• 猜灯谜：尚未体验，适合了解马来西亚华人节庆与民俗典故。");
                    }

                    int tcRuns = (int)tc.data["runCount"];
                    if (tcRuns > 0)
                    {
                        float cov = (float)tc.data["latestCoverage"];
                        linesEn.Add(cov >= 0f
                            ? $"• Tai Chi: webcam tracking coverage {cov * 100f:0}%, {(int)tc.data["latestMatchedSteps"]} steps matched."
                            : "• Tai Chi: completed in controller mode. Enable webcam next time for 3D knee & footwork analysis.");
                        linesZh.Add(cov >= 0f
                            ? $"• 太极：摄像头覆盖率 {cov * 100f:0}%，步法匹配 {(int)tc.data["latestMatchedSteps"]} 式。"
                            : "• 太极：已完成手柄练习。下次可开启摄像头获得 3D 屈膝与步法实时分析。");
                    }

                    en = "Master Lin's Telemetry Diagnosis:\n" + string.Join("\n", linesEn);
                    zh = "林师傅运动与文化数据诊断：\n" + string.Join("\n", linesZh);
                    break;
                }

                case AgentIntent.FitnessReport:
                {
                    var fit = AgentToolRegistry.GetFitnessStats(profileId);
                    var ov = AgentToolRegistry.GetPlayerOverview(profileId);
                    tools.AddRange(new[] { fit.toolName, ov.toolName });
                    float kcal = (float)fit.data["totalKcal"];
                    float mins = (float)fit.data["totalMinutes"];
                    float peak = (float)fit.data["peakMet"];
                    en = $"Fitness Telemetry (FR-04):\n• Estimated Energy: {kcal:0.0} kcal across {mins:0.1} active min\n• Peak Intensity: {(peak > 0 ? peak.ToString("0.0") + " MET" : "Baseline")}\n• Heritage Codex: {(int)ov.data["codexUnlocked"]} cultural entries unlocked.";
                    zh = $"实时运动健康统计（FR-04）：\n• 累计估算消耗：{kcal:0.0} 千卡（活跃 {mins:0.1} 分钟）\n• 峰值代谢当量：{(peak > 0 ? peak.ToString("0.0") + " MET" : "基础强度")}\n• 文化护照图鉴：已解锁 {(int)ov.data["codexUnlocked"]} 项非遗知识点。";
                    break;
                }

                case AgentIntent.RecommendNext:
                {
                    var rec = AgentToolRegistry.RecommendNextGame(profileId);
                    tools.Add(rec.toolName);
                    recGame = (string)rec.data["gameId"];
                    en = $"Recommended Next Experience: {GameNameEn(recGame)}\n{(string)rec.data["reasonEn"]}";
                    zh = $"林师傅推荐下一站：{GameNameZh(recGame)}\n{(string)rec.data["reasonZh"]}";
                    break;
                }

                case AgentIntent.PostRaceDragonBoat:
                {
                    tools.Add("DragonRaceTelemetry");
                    int rank = (int?)context?["rank"] ?? 1;
                    float avgSpeed = (float?)context?["avgSpeedMs"] ?? 0f;
                    float efficiency = (float?)context?["bladeEfficiency"] ?? 0.8f;
                    int maxCombo = (int?)context?["maxCombo"] ?? 0;
                    int surges = (int?)context?["surgeCount"] ?? 0;
                    float kcal = (float?)context?["kcal"] ?? 0f;
                    string stageEn = (string)context?["stageEn"] ?? "River";
                    string stageZh = (string)context?["stageZh"] ?? "赛道";

                    string tipEn = efficiency < 0.65f
                        ? "Dip your paddle deeper and keep the blade face perpendicular to the pull for stronger hydrodynamic thrust."
                        : maxCombo < 6
                            ? "Chain 6+ rhythm hits in a row to ignite Dragon Surge (+20% catch efficiency)!"
                            : "Superb cadence and blade catch! Challenge the next river's stronger current zones.";
                    string tipZh = efficiency < 0.65f
                        ? "入水时可让桨叶更垂直切水并加深浸没，能显著提升水动力推力。"
                        : maxCombo < 6
                            ? "尝试连续 6 拍以上踩准鼓点，即可触发「龙魂冲刺」获得 +20% 桨效加成！"
                            : "节奏与水动力桨效俱佳！可以向下一条更湍急的河道发起冲刺。";

                    en = $"Master Lin ({stageEn}): Rank #{rank} · Avg {avgSpeed:0.0} m/s · Surges {surges} · ~{kcal:0.0} kcal.\n{tipEn}";
                    zh = $"林师傅点评（{stageZh}）：第 {rank} 名 · 均速 {avgSpeed:0.0} m/s · 龙魂冲刺 {surges} 次 · 约 {kcal:0.0} 千卡。\n{tipZh}";
                    break;
                }

                case AgentIntent.PostSessionLantern:
                {
                    tools.Add("LanternIrtTelemetry");
                    float theta = (float?)context?["theta"] ?? 0f;
                    int solved = (int?)context?["solved"] ?? 0;
                    int hints = (int?)context?["hintsUsed"] ?? 0;
                    int sky = (int?)context?["skyLanterns"] ?? solved;
                    float kcal = (float?)context?["kcal"] ?? 0f;

                    string evalEn = theta >= 0.8f
                        ? "Scholarly mastery! Your cultural knowledge handled difficult riddles effortlessly."
                        : hints > 2
                            ? "Great use of Socratic hints — try recalling those festival metaphors without hints next round!"
                            : "Steady progress! Try Adaptive Streak mode to test higher-difficulty Malaysian heritage riddles.";
                    string evalZh = theta >= 0.8f
                        ? "博闻强识！你的文化积淀轻松驾驭了高难度灯谜。"
                        : hints > 2
                            ? "善用启发提示是学习的好方法，下一轮可以尝试不看提示冲刺满分连击！"
                            : "表现稳健！欢迎挑战「自适应连胜模式」，体验难度随能力跃升的元宵灯会。";

                    en = $"Master Lin: {sky} sky lanterns released · IRT θ={theta:+0.00;-0.00;0.00} · ~{kcal:0.0} kcal.\n{evalEn}";
                    zh = $"林师傅点评：已放飞 {sky} 盏祈福孔明灯 · IRT 能力值 θ={theta:+0.00;-0.00;0.00} · 约 {kcal:0.0} 千卡。\n{evalZh}";
                    break;
                }

                case AgentIntent.PostSessionTaiChi:
                {
                    tools.Add("TaiChiBiomechanicsEvaluator");
                    float smooth = (float?)context?["smoothness"] ?? 80f;
                    float harmony = (float?)context?["harmony"] ?? 80f;
                    float kcal = (float?)context?["kcal"] ?? 0f;
                    string tipEn = smooth >= 82f
                        ? "Graceful silk-reeling flow with low jerk — your Qi mist stayed luminous throughout!"
                        : "Slow your palm transitions slightly and breathe evenly to raise smoothness above 85.";
                    string tipZh = smooth >= 82f
                        ? "行云流水、收放自如，掌心气雾全程圆融贯通！"
                        : "换势时稍放缓节奏、匀沉呼吸，可进一步提升行气平滑度。";
                    en = $"Master Lin: Smoothness {smooth:0}/100 · Harmony {harmony:0}/100 · ~{kcal:0.0} kcal. {tipEn}";
                    zh = $"林师傅：行气平滑 {smooth:0}/100 · 双手协调 {harmony:0}/100 · 约 {kcal:0.0} 千卡。{tipZh}";
                    break;
                }

                case AgentIntent.SocraticHint:
                {
                    tools.Add("SocraticHintEngine");
                    int tier = Math.Max(1, Math.Min(3, (int?)context?["tier"] ?? 1));
                    string hintEn = (string)context?["hintEn"] ?? "Look closely at the imagery in the riddle and connect it to traditional festive customs.";
                    string hintZh = (string)context?["hintZh"] ?? "细读谜面中的意象与动词，联想马来西亚华人的传统节庆习俗。";
                    en = $"Master Lin (Hint {tier}/3): {hintEn}";
                    zh = $"林师傅提示（{tier}/3）：{hintZh}";
                    break;
                }

                default:
                {
                    tools.Add("HeritageKnowledgeBase");
                    en = "Malaysian heritage blends vibrant traditions: Sarawak & Penang host iconic Dragon Boat regattas, Yuanxiao lantern riddles sharpen wit with poetic metaphors, and Tai Chi cultivates steady breath and rooted footwork.";
                    zh = "马来西亚中华文化底蕴深厚：砂拉越与槟城每年举办盛大龙舟竞渡，元宵灯谜以诗意隐喻启迪智慧，太极则讲究虚实分明、松静圆融、动静相兼。";
                    break;
                }
            }

            return new AgentResponse
            {
                textEn = en,
                textZh = zh,
                providerUsed = "LocalBDIReasoner",
                toolsUsed = tools.ToArray(),
                usedFallback = false,
                latencyMs = 0.2f,
                recommendedGameId = recGame,
                circuitState = CircuitState.Closed
            };
        }

        static string GameNameEn(string id) => id == "dragonboat" ? "Dragon Boat Racing" : id == "lantern_riddle" ? "Lantern Riddles" : id == "tai_chi" ? "Tai Chi Practice" : "Cultural Park";
        static string GameNameZh(string id) => id == "dragonboat" ? "赛龙舟竞渡" : id == "lantern_riddle" ? "元宵猜灯谜" : id == "tai_chi" ? "太极云手" : "文化游园";
    }
}
