using System;
using System.Collections.Generic;

namespace GuchaoSportsChronicle.Framework
{
    /// <summary>
    /// 资源包渠道。RequiredGameplay 只能承载规则无关资源，不能热更竞技判定逻辑。
    /// </summary>
    public enum ResourcePackChannel
    {
        BuiltIn = 0,
        RequiredGameplay = 1,
        OptionalCosmetic = 2,
        EventContent = 3
    }

    /// <summary>
    /// 单个资源分包版本信息，用于后续对接 Addressables、AssetBundle 或平台增量更新系统。
    /// </summary>
    public readonly struct ResourcePackManifestEntry
    {
        public ResourcePackManifestEntry(
            string packId,
            string version,
            long compressedBytes,
            ResourcePackChannel channel)
        {
            PackId = packId ?? string.Empty;
            Version = version ?? string.Empty;
            CompressedBytes = Math.Max(0, compressedBytes);
            Channel = channel;
        }

        public string PackId { get; }
        public string Version { get; }
        public long CompressedBytes { get; }
        public ResourcePackChannel Channel { get; }
        public bool IsValid => !string.IsNullOrWhiteSpace(PackId) && !string.IsNullOrWhiteSpace(Version);
        public bool IsRequired => Channel == ResourcePackChannel.RequiredGameplay;
    }

    /// <summary>
    /// 资源包更新项。后续下载器根据 IsRequired 决定阻塞启动还是后台增量下载。
    /// </summary>
    public readonly struct ResourcePackUpdate
    {
        public ResourcePackUpdate(ResourcePackManifestEntry remoteEntry, bool isInstall, bool isRequired)
        {
            RemoteEntry = remoteEntry;
            IsInstall = isInstall;
            IsRequired = isRequired;
        }

        public ResourcePackManifestEntry RemoteEntry { get; }
        public bool IsInstall { get; }
        public bool IsRequired { get; }
        public long DownloadBytes => RemoteEntry.CompressedBytes;
    }

    /// <summary>
    /// 一次差分资源检查结果。它只描述资源更新，不处理可执行代码热更。
    /// </summary>
    public sealed class ContentUpdatePlan
    {
        public ContentUpdatePlan(IReadOnlyList<ResourcePackUpdate> updates)
        {
            Updates = updates ?? Array.Empty<ResourcePackUpdate>();
        }

        public IReadOnlyList<ResourcePackUpdate> Updates { get; }
        public bool HasRequiredUpdates
        {
            get
            {
                for (int i = 0; i < Updates.Count; i++)
                {
                    if (Updates[i].IsRequired)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public long TotalDownloadBytes
        {
            get
            {
                long total = 0;
                for (int i = 0; i < Updates.Count; i++)
                {
                    total += Updates[i].DownloadBytes;
                }

                return total;
            }
        }
    }

    /// <summary>
    /// 差分热更新规划器。当前只比较 manifest 版本，真实下载、校验和解压由后续资源系统接入。
    /// </summary>
    public static class ContentUpdatePlanner
    {
        public static ContentUpdatePlan BuildPlan(
            IReadOnlyList<ResourcePackManifestEntry> localManifest,
            IReadOnlyList<ResourcePackManifestEntry> remoteManifest)
        {
            Dictionary<string, ResourcePackManifestEntry> localByPackId = new(StringComparer.Ordinal);
            if (localManifest != null)
            {
                for (int i = 0; i < localManifest.Count; i++)
                {
                    ResourcePackManifestEntry local = localManifest[i];
                    if (local.IsValid)
                    {
                        localByPackId[local.PackId] = local;
                    }
                }
            }

            List<ResourcePackUpdate> updates = new();
            if (remoteManifest != null)
            {
                for (int i = 0; i < remoteManifest.Count; i++)
                {
                    ResourcePackManifestEntry remote = remoteManifest[i];
                    if (!remote.IsValid || remote.Channel == ResourcePackChannel.BuiltIn)
                    {
                        continue;
                    }

                    bool hasLocal = localByPackId.TryGetValue(remote.PackId, out ResourcePackManifestEntry local);
                    if (!hasLocal || !string.Equals(local.Version, remote.Version, StringComparison.Ordinal))
                    {
                        updates.Add(new ResourcePackUpdate(remote, isInstall: !hasLocal, isRequired: remote.IsRequired));
                    }
                }
            }

            return new ContentUpdatePlan(updates);
        }
    }
}
