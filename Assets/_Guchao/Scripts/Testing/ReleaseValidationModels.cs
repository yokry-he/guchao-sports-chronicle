using System;
using System.Collections.Generic;
using System.Text;

namespace GuchaoSportsChronicle.Testing
{
    /// <summary>
    /// 发布验收检查项 ID。每个值对应一类上线前必须可追溯的公平性、稳定性或性能门禁。
    /// </summary>
    public enum ValidationCheckId
    {
        FullModuleSmoke = 0,
        RuleOfficiatingAccuracy = 1,
        ServerAuthoritativeIntegrity = 2,
        SecurityTamperResistance = 3,
        PerformanceBudget = 4,
        WeakNetworkStress = 5,
        AIBalanceFairness = 6,
        FrameSyncStability = 7
    }

    /// <summary>
    /// 单项发布验收结果。Message 面向迭代报告和命令行日志，避免只留下布尔值而无法定位风险。
    /// </summary>
    public readonly struct ValidationResult
    {
        private ValidationResult(ValidationCheckId checkId, bool passed, string message)
        {
            CheckId = checkId;
            Passed = passed;
            Message = message ?? string.Empty;
        }

        public ValidationCheckId CheckId { get; }
        public bool Passed { get; }
        public string Message { get; }

        public static ValidationResult Pass(ValidationCheckId checkId, string message)
        {
            return new ValidationResult(checkId, true, message);
        }

        public static ValidationResult Fail(ValidationCheckId checkId, string message)
        {
            return new ValidationResult(checkId, false, message);
        }
    }

    /// <summary>
    /// 上线发布门禁报告。它只聚合验证结论，不修改任何玩法、规则、同步或商业化模块状态。
    /// </summary>
    public sealed class ReleaseGateReport
    {
        private readonly List<ValidationResult> results = new();

        public ReleaseGateReport(string releaseId)
        {
            ReleaseId = string.IsNullOrWhiteSpace(releaseId) ? "unknown-release" : releaseId;
        }

        public string ReleaseId { get; }
        public int TotalChecks => results.Count;
        public IReadOnlyList<ValidationResult> Results => results;

        public bool IsPass
        {
            get
            {
                if (results.Count == 0)
                {
                    return false;
                }

                for (int i = 0; i < results.Count; i++)
                {
                    if (!results[i].Passed)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public void Add(ValidationResult result)
        {
            results.Add(result);
        }

        public string BuildSummary()
        {
            StringBuilder builder = new();
            builder.Append("ReleaseGateReport[")
                .Append(ReleaseId)
                .Append("] ")
                .Append(IsPass ? "PASS" : "FAIL")
                .Append(" checks=")
                .Append(results.Count);

            for (int i = 0; i < results.Count; i++)
            {
                ValidationResult result = results[i];
                builder.Append(Environment.NewLine)
                    .Append("- ")
                    .Append(result.CheckId)
                    .Append(": ")
                    .Append(result.Passed ? "PASS" : "FAIL")
                    .Append(" | ")
                    .Append(result.Message);
            }

            return builder.ToString();
        }
    }
}
