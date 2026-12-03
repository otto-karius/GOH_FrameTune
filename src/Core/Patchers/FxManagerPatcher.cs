using System;
using System.Collections.Generic;
using GohFrameTune.Core;

namespace GohFrameTune.Core.Patchers
{
    /// <summary>
    /// 模块 6：履带特效组限制补丁。
    /// </summary>
    public static class FxManagerPatcher
    {
        /// <summary>更新包含 tracks_big 的特效组计数与时长。</summary>
        /// <param name="rawBytes">原始 GEM 字节。</param>
        /// <param name="cfg">特效管理器配置。</param>
        /// <returns>补丁后的字节；未启用时原样返回。</returns>
        public static byte[] PatchFxManagerFile(byte[] rawBytes, FxManagerConfig cfg)
        {
            if (rawBytes == null)
            {
                throw new ArgumentNullException("rawBytes");
            }
            if (cfg == null)
            {
                throw new ArgumentNullException("cfg");
            }
            if (!cfg.Enabled)
            {
                return rawBytes;
            }
            string text = PatchUtils.DecodeGem(rawBytes);
            GemNode root = GemParser.Parse(text);
            GemNode manager = PatchUtils.RequireChild(
                root, "fxmanager", "特效管理器文件");

            GemNode target = null;
            List<GemNode> groups = manager.ChildrenNamed("group");
            for (int groupIndex = 0; groupIndex < groups.Count && target == null;
                groupIndex++)
            {
                List<GemNode> effects = groups[groupIndex].ChildrenNamed("fx");
                for (int fxIndex = 0; fxIndex < effects.Count; fxIndex++)
                {
                    GemNode fx = effects[fxIndex];
                    if (fx.Args.Count > 0
                        && string.Equals(PatchUtils.TokenValue(fx.Args[0]),
                            "tracks_big", StringComparison.Ordinal))
                    {
                        target = groups[groupIndex];
                        break;
                    }
                }
            }
            if (target == null)
            {
                throw new InvalidOperationException(
                    "fxmanager 缺少包含 tracks_big 的分组");
            }

            SpanPatcher patcher = new SpanPatcher(text);
            PatchUtils.ReplaceScalar(
                patcher,
                PatchUtils.RequireChild(target, "countLimit", "tracks_big 分组"),
                cfg.TrackCountLimit);
            PatchUtils.ReplaceScalar(
                patcher,
                PatchUtils.RequireChild(target, "timeLimit", "tracks_big 分组"),
                cfg.TrackTimeLimit);
            return PatchUtils.EncodeGem(patcher.Apply());
        }
    }
}
