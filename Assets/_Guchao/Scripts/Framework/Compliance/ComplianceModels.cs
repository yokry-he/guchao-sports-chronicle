using System;

namespace GuchaoSportsChronicle.Framework
{
    /// <summary>
    /// 隐私协议与用户协议状态。在线服务入口必须先检查该状态，不能在 UI 层各自散落判断。
    /// </summary>
    public readonly struct ComplianceConsentState
    {
        private ComplianceConsentState(
            string privacyPolicyVersion,
            string userAgreementVersion,
            long acceptedUnixSeconds)
        {
            PrivacyPolicyVersion = privacyPolicyVersion ?? string.Empty;
            UserAgreementVersion = userAgreementVersion ?? string.Empty;
            AcceptedUnixSeconds = Math.Max(0, acceptedUnixSeconds);
        }

        public string PrivacyPolicyVersion { get; }
        public string UserAgreementVersion { get; }
        public long AcceptedUnixSeconds { get; }
        public bool HasAcceptedPrivacyPolicy => !string.IsNullOrWhiteSpace(PrivacyPolicyVersion);
        public bool HasAcceptedUserAgreement => !string.IsNullOrWhiteSpace(UserAgreementVersion);
        public bool CanEnterOnlineServices => HasAcceptedPrivacyPolicy && HasAcceptedUserAgreement;

        public static ComplianceConsentState Pending => new(string.Empty, string.Empty, acceptedUnixSeconds: 0);

        public static ComplianceConsentState Accepted(
            string privacyPolicyVersion,
            string userAgreementVersion,
            long acceptedUnixSeconds)
        {
            return new ComplianceConsentState(privacyPolicyVersion, userAgreementVersion, acceptedUnixSeconds);
        }
    }

    /// <summary>
    /// 防沉迷与未成年人保护状态。它只决定账号和在线服务准入，不提供任何竞技加成或惩罚数值。
    /// </summary>
    public readonly struct MinorProtectionProfile
    {
        private MinorProtectionProfile(
            bool isMinor,
            bool realNameVerified,
            bool guardianConsentGranted,
            int dailyPlaySecondsLimit)
        {
            IsMinor = isMinor;
            RealNameVerified = realNameVerified;
            GuardianConsentGranted = guardianConsentGranted;
            DailyPlaySecondsLimit = Math.Max(0, dailyPlaySecondsLimit);
        }

        public bool IsMinor { get; }
        public bool RealNameVerified { get; }
        public bool GuardianConsentGranted { get; }
        public int DailyPlaySecondsLimit { get; }
        public bool CanUseOnlineMatchmaking => !IsMinor || (RealNameVerified && GuardianConsentGranted && DailyPlaySecondsLimit > 0);

        public static MinorProtectionProfile AdultVerified()
        {
            return new MinorProtectionProfile(
                isMinor: false,
                realNameVerified: true,
                guardianConsentGranted: true,
                dailyPlaySecondsLimit: 0);
        }

        public static MinorProtectionProfile CreateMinor(
            bool realNameVerified,
            bool guardianConsentGranted,
            int dailyPlaySecondsLimit)
        {
            return new MinorProtectionProfile(
                isMinor: true,
                realNameVerified: realNameVerified,
                guardianConsentGranted: guardianConsentGranted,
                dailyPlaySecondsLimit: dailyPlaySecondsLimit);
        }

        public int RemainingPlaySeconds(int alreadyPlayedTodaySeconds)
        {
            if (!IsMinor)
            {
                return int.MaxValue;
            }

            return Math.Max(0, DailyPlaySecondsLimit - Math.Max(0, alreadyPlayedTodaySeconds));
        }
    }
}
