using System;
using System.Security.Cryptography;
using System.Text;

namespace GuchaoSportsChronicle.Traits
{
    /// <summary>
    /// 账号命格的稳定种子。种子来自账号 ID 与赛季盐的 SHA-256 派生值，仅用于叙事、外观和收藏维度。
    /// </summary>
    public readonly struct FateSeed
    {
        public FateSeed(string accountId, string seasonSalt)
        {
            AccountId = string.IsNullOrWhiteSpace(accountId) ? "anonymous" : accountId.Trim();
            SeasonSalt = string.IsNullOrWhiteSpace(seasonSalt) ? "launch" : seasonSalt.Trim();
            DerivationKey = AccountId + "|" + SeasonSalt;
            StableValue = HashToUInt64(DerivationKey, 0);
        }

        public string AccountId { get; }
        public string SeasonSalt { get; }
        public ulong StableValue { get; }
        internal string DerivationKey { get; }

        internal static ulong HashToUInt64(string input, int offset)
        {
            using SHA256 sha = SHA256.Create();
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input ?? string.Empty));
            int start = Math.Clamp(offset, 0, bytes.Length - 8);
            ulong value = 0UL;

            for (int i = 0; i < 8; i++)
            {
                value = (value << 8) | bytes[start + i];
            }

            return value;
        }
    }
}
