using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace GuchaoSportsChronicle.Security
{
    /// <summary>
    /// 对局完整性 token。它记录服务端可复核的对局、帧号、操作者和签名，不承载真实密钥。
    /// </summary>
    public readonly struct MatchIntegrityToken
    {
        private MatchIntegrityToken(string matchId, int frameIndex, string actorId, string signature)
        {
            MatchId = matchId ?? string.Empty;
            FrameIndex = Math.Max(0, frameIndex);
            ActorId = actorId ?? string.Empty;
            Signature = signature ?? string.Empty;
        }

        public string MatchId { get; }
        public int FrameIndex { get; }
        public string ActorId { get; }
        public string Signature { get; }
        public bool IsSigned => !string.IsNullOrWhiteSpace(Signature);

        public string BuildSigningScope(string payload)
        {
            return string.Join("|",
                MatchId,
                FrameIndex.ToString(CultureInfo.InvariantCulture),
                ActorId,
                payload ?? string.Empty);
        }

        public static MatchIntegrityToken Create(
            string matchId,
            int frameIndex,
            string actorId,
            string payload,
            AuthoritativePayloadSigner signer)
        {
            MatchIntegrityToken unsigned = new(matchId, frameIndex, actorId, string.Empty);
            string signature = signer.Sign(unsigned.BuildSigningScope(payload));
            return new MatchIntegrityToken(matchId, frameIndex, actorId, signature);
        }
    }

    /// <summary>
    /// 防篡改检查结果。Reason 必须可读，便于弱网、外挂、重放和服务端复核日志定位原因。
    /// </summary>
    public readonly struct TamperCheckResult
    {
        private TamperCheckResult(bool isClean, string reason)
        {
            IsClean = isClean;
            Reason = reason ?? string.Empty;
        }

        public bool IsClean { get; }
        public string Reason { get; }

        public static TamperCheckResult Clean()
        {
            return new TamperCheckResult(true, "payload signature accepted.");
        }

        public static TamperCheckResult Tampered(string reason)
        {
            return new TamperCheckResult(false, reason);
        }
    }

    /// <summary>
    /// 权威 payload 签名器。当前使用 HMAC/SHA256 风格占位，正式接入时应由服务端密钥管理系统替换 secret 来源。
    /// </summary>
    public sealed class AuthoritativePayloadSigner
    {
        private readonly byte[] secretBytes;

        public AuthoritativePayloadSigner(string testSecret)
        {
            string secret = string.IsNullOrEmpty(testSecret) ? "guchao-dev-placeholder-secret" : testSecret;
            secretBytes = Encoding.UTF8.GetBytes(secret);
        }

        public string Sign(string signingScope)
        {
            using HMACSHA256 hmac = new(secretBytes);
            byte[] digest = hmac.ComputeHash(Encoding.UTF8.GetBytes(signingScope ?? string.Empty));
            return ToLowerHex(digest);
        }

        public TamperCheckResult Verify(MatchIntegrityToken token, string payload)
        {
            if (!token.IsSigned)
            {
                return TamperCheckResult.Tampered("signature missing.");
            }

            string expected = Sign(token.BuildSigningScope(payload));
            return FixedTimeEquals(expected, token.Signature)
                ? TamperCheckResult.Clean()
                : TamperCheckResult.Tampered("signature mismatch: payload may be tampered.");
        }

        private static string ToLowerHex(byte[] bytes)
        {
            StringBuilder builder = new(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++)
            {
                builder.Append(bytes[i].ToString("x2", CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }

        private static bool FixedTimeEquals(string left, string right)
        {
            byte[] leftBytes = Encoding.UTF8.GetBytes(left ?? string.Empty);
            byte[] rightBytes = Encoding.UTF8.GetBytes(right ?? string.Empty);
            return CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
        }
    }
}
