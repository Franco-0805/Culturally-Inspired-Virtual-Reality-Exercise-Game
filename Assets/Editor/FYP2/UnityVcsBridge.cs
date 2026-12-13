#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace FYP2.Editor
{
    public static class UnityVcsBridge
    {
        const string StatusOut = "Library/FYP2/uvcs-status.json";
        const string CheckinIn = "Library/FYP2/uvcs-checkin.json";
        const string CheckinOut = "Library/FYP2/uvcs-checkin-result.json";

        [Serializable]
        class ChangeEntry
        {
            public string path;
            public string oldPath;
            public string changeTypes;
            public bool isDirectory;
        }

        [Serializable]
        class StatusReport
        {
            public bool ok;
            public string error;
            public string workspacePath;
            public string repository;
            public string branch;
            public bool isGluon;
            public long currentChangesetId;
            public bool hasIncomingChanges;
            public int incomingChangesetsCount;
            public bool incomingHasConflicts;
            public ChangeEntry[] pendingChanges;
        }

        [Serializable]
        class CheckinRequest
        {
            public string comment;
            public string[] addPaths;
            public string[] checkoutPaths;
            public string[] checkinPaths;
        }

        [Serializable]
        class CheckinReport
        {
            public bool ok;
            public string error;
            public long createdChangesetId;
            public string[] addedPaths;
            public string[] checkedInPaths;
        }

        static Type FindType(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        static void EnsurePlasticEnabled()
        {
            var pluginType = FindType("Unity.PlasticSCM.Editor.PlasticPlugin");
            var enable = pluginType?.GetMethod("Enable", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            enable?.Invoke(null, null);
        }

        static object GetPlasticApi()
        {
            var plasticType = FindType("PlasticGui.Plastic");
            if (plasticType == null) throw new InvalidOperationException("PlasticGui.Plastic type not loaded.");
            var apiProp = plasticType.GetProperty("API", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var api = apiProp?.GetValue(null);
            if (api == null) throw new InvalidOperationException("PlasticGui.Plastic.API is null.");
            return api;
        }

        static object InvokeMethod(object target, string name, params object[] args)
        {
            var type = target.GetType();
            var candidates = new List<Type> { type };
            candidates.AddRange(type.GetInterfaces());
            foreach (var t in candidates)
            {
                var methods = t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Where(m => (m.Name == name || m.Name.EndsWith("." + name, StringComparison.Ordinal)) && m.GetParameters().Length == args.Length).ToArray();
                foreach (var m in methods)
                {
                    var ps = m.GetParameters();
                    bool match = true;
                    for (int i = 0; i < ps.Length; i++)
                    {
                        if (args[i] == null) continue;
                        var pt = ps[i].ParameterType.IsByRef ? ps[i].ParameterType.GetElementType() : ps[i].ParameterType;
                        if (!pt.IsInstanceOfType(args[i])) { match = false; break; }
                    }
                    if (match) return m.Invoke(target, args);
                }
            }
            throw new MissingMethodException(type.FullName, name);
        }

        public static void RunStatus()
        {
            EnsurePlasticEnabled();
            var wkRoot = Path.GetDirectoryName(Application.dataPath);
            Directory.CreateDirectory("Library/FYP2");
            Task.Run(() =>
            {
                var report = new StatusReport { workspacePath = wkRoot };
                try
                {
                    var api = GetPlasticApi();
                    var wkInfo = InvokeMethod(api, "GetWorkspaceFromPath", wkRoot);
                    if (wkInfo == null) throw new InvalidOperationException("No Unity Version Control workspace found at " + wkRoot);

                    var repSpec = InvokeMethod(api, "GetRepositorySpec", wkInfo);
                    report.repository = repSpec?.ToString() ?? "";
                    report.isGluon = (bool)InvokeMethod(api, "IsGluonWorkspace", wkInfo);
                    report.currentChangesetId = (long)InvokeMethod(api, "GetCurrentChangesetOnWorkspace", wkInfo);

                    var branchInfo = InvokeMethod(api, "GetWorkingBranch", wkInfo);
                    report.branch = branchInfo?.ToString() ?? "";

                    try
                    {
                        if (!report.isGluon && branchInfo != null)
                        {
                            var calcType = FindType("PlasticGui.WorkspaceWindow.CheckIncomingChanges+CalculateIncomingChanges");
                            var ifaceType = FindType("PlasticGui.WorkspaceWindow.CheckIncomingChanges+ICalculateIncomingChanges");
                            if (calcType != null && ifaceType != null)
                            {
                                var calc = Activator.CreateInstance(calcType);
                                var areNew = ifaceType.GetMethod("AreNewChangesAvailable");
                                report.hasIncomingChanges = (bool)areNew.Invoke(calc, new[] { wkInfo, branchInfo });
                                var repInfo = InvokeMethod(api, "GetRepositoryInfo", repSpec);
                                var csInfo = InvokeMethod(api, "GetChangesetInfoFromId", wkInfo, report.currentChangesetId);
                                if (repInfo != null && csInfo != null)
                                {
                                    var getCount = ifaceType.GetMethod("GetChangesetsCount");
                                    report.incomingChangesetsCount = (int)getCount.Invoke(calc, new[] { repInfo, branchInfo, csInfo });
                                }
                                if (report.hasIncomingChanges)
                                {
                                    var areConf = ifaceType.GetMethod("AreConflictsInvolved");
                                    report.incomingHasConflicts = (bool)areConf.Invoke(calc, new[] { wkInfo, repInfo, branchInfo });
                                }
                            }
                        }
                        else if (report.isGluon)
                        {
                            var baseCmdType = FindType("Codice.Client.BaseCommands.BaseCommandsImpl");
                            var baseCmd = Activator.CreateInstance(baseCmdType);
                            var ood = InvokeMethod(baseCmd, "PartialCalulateOutOfDateItems", wkInfo);
                            var countProp = ood?.GetType().GetProperty("Count");
                            int count = countProp != null ? (int)countProp.GetValue(ood) : 0;
                            report.hasIncomingChanges = count > 0;
                            report.incomingChangesetsCount = count;
                        }
                    }
                    catch (Exception incEx)
                    {
                        report.error = "IncomingCheckWarning: " + incEx.Message;
                    }

                    var filterMgrType = FindType("Codice.Client.Common.FilterManager");
                    if (filterMgrType != null)
                    {
                        var fm = filterMgrType.GetMethod("Get", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, null);
                        if (fm != null) InvokeMethod(fm, "Reload", wkInfo);
                    }

                    var getStatusType = FindType("PlasticGui.WorkspaceWindow.PendingChanges.GetStatus");
                    var optEnumType = FindType("Codice.Client.Commands.WorkspaceStatusOptions");
                    var mmoType = FindType("Codice.Client.Commands.MovedMatchingOptions");
                    int optVal = Convert.ToInt32(getStatusType.GetMethod("DefaultOptions", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, null));
                    foreach (var flagName in new[] { "FindChanged", "FindCheckouts", "FindAdded", "FindPrivates", "FindDeleted", "FindLocallyDeleted", "FindMoved", "SplitModifiedMoved" })
                    {
                        try { optVal |= Convert.ToInt32(Enum.Parse(optEnumType, flagName)); } catch { }
                    }
                    var options = Enum.ToObject(optEnumType, optVal);
                    var mmo = Activator.CreateInstance(mmoType);
                    var statusRes = getStatusType.GetMethod("ForWorkspace", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                        .Invoke(null, new[] { wkInfo, options, mmo });

                    var changesField = statusRes.GetType().GetField("Changes", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    var changesList = changesField?.GetValue(statusRes) as IEnumerable;
                    var entries = new List<ChangeEntry>();
                    if (changesList != null)
                    {
                        foreach (var ch in changesList)
                        {
                            var ct = ch.GetType();
                            string p = ct.GetField("Path")?.GetValue(ch) as string ?? "";
                            string oldP = ct.GetField("OldPath")?.GetValue(ch) as string ?? "";
                            string typesStr = ct.GetField("ChangeTypes")?.GetValue(ch)?.ToString() ?? "";
                            bool isDir = (bool)(ct.GetProperty("IsDirectory")?.GetValue(ch) ?? false);
                            if (p.StartsWith(wkRoot, StringComparison.OrdinalIgnoreCase))
                                p = p.Substring(wkRoot.Length).TrimStart('\\', '/');
                            entries.Add(new ChangeEntry { path = p, oldPath = oldP, changeTypes = typesStr, isDirectory = isDir });
                        }
                    }
                    report.pendingChanges = entries.OrderBy(e => e.path, StringComparer.OrdinalIgnoreCase).ToArray();
                    report.ok = true;
                }
                catch (Exception ex)
                {
                    report.ok = false;
                    report.error = (ex is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : ex).ToString();
                }
                File.WriteAllText(Path.Combine(wkRoot, StatusOut), JsonUtility.ToJson(report, true));
            });
        }

        public static void RunCheckin()
        {
            EnsurePlasticEnabled();
            var wkRoot = Path.GetDirectoryName(Application.dataPath);
            var reqFile = Path.Combine(wkRoot, CheckinIn);
            var outFile = Path.Combine(wkRoot, CheckinOut);
            if (!File.Exists(reqFile)) throw new FileNotFoundException("Missing check-in request file.", reqFile);
            var req = JsonUtility.FromJson<CheckinRequest>(File.ReadAllText(reqFile));
            if (req == null || string.IsNullOrWhiteSpace(req.comment) || req.checkinPaths == null || req.checkinPaths.Length == 0)
                throw new InvalidOperationException("CheckinRequest requires non-empty comment and checkinPaths.");

            string[] ResolvePaths(string[] rels) => (rels ?? Array.Empty<string>())
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => Path.IsPathRooted(p) ? Path.GetFullPath(p) : Path.GetFullPath(Path.Combine(wkRoot, p)))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var addAbs = ResolvePaths(req.addPaths);
            var coAbs = ResolvePaths(req.checkoutPaths);
            var ciAbs = ResolvePaths(req.checkinPaths);

            Task.Run(() =>
            {
                var report = new CheckinReport
                {
                    addedPaths = req.addPaths ?? Array.Empty<string>(),
                    checkedInPaths = req.checkinPaths ?? Array.Empty<string>()
                };
                try
                {
                    var api = GetPlasticApi();
                    var wkInfo = InvokeMethod(api, "GetWorkspaceFromPath", wkRoot);
                    if (wkInfo == null) throw new InvalidOperationException("No Unity Version Control workspace found.");

                    bool isGluon = (bool)InvokeMethod(api, "IsGluonWorkspace", wkInfo);

                    if (addAbs.Length > 0)
                    {
                        var addOptType = FindType("Codice.Client.Commands.AddOptions");
                        var addOpt = Activator.CreateInstance(addOptType);
                        addOptType.GetField("AddPrivateParents")?.SetValue(addOpt, true);
                        addOptType.GetField("CheckoutParent")?.SetValue(addOpt, true);
                        addOptType.GetField("Recurse")?.SetValue(addOpt, false);
                        addOptType.GetField("SearchForPrivatePaths")?.SetValue(addOpt, true);
                        addOptType.GetField("SkipIgnored")?.SetValue(addOpt, true);

                        object[] addArgs = { addAbs, addOpt, null };
                        InvokeMethod(api, "Add", addArgs);
                    }

                    if (coAbs.Length > 0)
                    {
                        InvokeMethod(api, "Checkout", new object[] { coAbs });
                    }

                    var baseCmdType = FindType("Codice.Client.BaseCommands.BaseCommandsImpl");
                    var baseCmd = Activator.CreateInstance(baseCmdType);

                    if (isGluon)
                    {
                        InvokeMethod(baseCmd, "PartialCheckin", wkInfo, new List<string>(ciAbs), req.comment);
                        report.createdChangesetId = (long)InvokeMethod(api, "GetCurrentChangesetOnWorkspace", wkInfo);
                    }
                    else
                    {
                        var ciParamsType = FindType("Codice.Client.Commands.CheckIn.CheckinParams");
                        var flagsType = FindType("Codice.Client.Commands.CheckIn.CheckinFlags");
                        var ciParams = Activator.CreateInstance(ciParamsType);
                        ciParamsType.GetField("paths").SetValue(ciParams, ciAbs);
                        ciParamsType.GetField("comment").SetValue(ciParams, req.comment);
                        ciParamsType.GetField("time").SetValue(ciParams, DateTime.MinValue);
                        int flagsVal = Convert.ToInt32(Enum.Parse(flagsType, "Full")) | Convert.ToInt32(Enum.Parse(flagsType, "ProcessSymlinks"));
                        ciParamsType.GetField("flags").SetValue(ciParams, Enum.ToObject(flagsType, flagsVal));

                        var res = InvokeMethod(baseCmd, "CheckIn", ciParams);
                        var csField = res?.GetType().GetField("LastCreatedChangesetId");
                        if (csField != null) report.createdChangesetId = (long)csField.GetValue(res);
                    }
                    report.ok = true;
                }
                catch (Exception ex)
                {
                    report.ok = false;
                    report.error = (ex is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : ex).ToString();
                }
                File.WriteAllText(outFile, JsonUtility.ToJson(report, true));
            });
        }
    }
}
#endif
