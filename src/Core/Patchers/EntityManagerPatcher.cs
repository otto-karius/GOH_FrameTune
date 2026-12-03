using System;
using System.Collections.Generic;
using GohFrameTune.Core;

namespace GohFrameTune.Core.Patchers
{
    /// <summary>
    /// 模块 2：实体管理器数量上限与即时移除补丁。
    /// </summary>
    public static class EntityManagerPatcher
    {
        /// <summary>按首个字符串参数匹配实体组。</summary>
        /// <param name="manager">entitymanager 节点。</param>
        /// <param name="name">实体组名称。</param>
        /// <returns>匹配的 group 节点。</returns>
        private static GemNode GroupByName(GemNode manager, string name)
        {
            List<GemNode> groups = manager.ChildrenNamed("group");
            for (int index = 0; index < groups.Count; index++)
            {
                GemNode group = groups[index];
                if (group.Args.Count > 0
                    && string.Equals(PatchUtils.TokenValue(group.Args[0]), name,
                        StringComparison.Ordinal))
                {
                    return group;
                }
            }
            throw new InvalidOperationException("entitymanager 缺少实体组 " + name);
        }

        /// <summary>更新裸 limit 或 MP/SP 两类 mod limit。</summary>
        /// <param name="group">实体组节点。</param>
        /// <param name="mp">多人上限。</param>
        /// <param name="sp">单人（非 mp）上限。</param>
        /// <param name="patcher">当前补丁集合。</param>
        /// <param name="bare">是否使用单一裸 limit。</param>
        private static void SetLimit(
            GemNode group, int mp, int sp, SpanPatcher patcher, bool bare)
        {
            string groupName = group.Args.Count > 0
                ? PatchUtils.TokenValue(group.Args[0]) : string.Empty;
            if (bare)
            {
                GemNode limit = PatchUtils.RequireChild(
                    group, "limit", "实体组 " + groupName);
                PatchUtils.ReplaceScalar(patcher, limit, mp);
                return;
            }

            bool seenMp = false;
            bool seenSp = false;
            List<GemNode> mods = group.ChildrenNamed("mod");
            for (int index = 0; index < mods.Count; index++)
            {
                GemNode mod = mods[index];
                List<string> values = new List<string>();
                for (int argIndex = 0; argIndex < mod.Args.Count; argIndex++)
                {
                    values.Add(PatchUtils.TokenValue(mod.Args[argIndex]));
                }
                GemNode limit = mod.Child("limit");
                if (limit == null)
                {
                    continue;
                }
                if (values.Count == 1 && values[0] == "mp")
                {
                    PatchUtils.ReplaceScalar(patcher, limit, mp);
                    seenMp = true;
                }
                else if (values.Count == 2 && values[0] == "not" && values[1] == "mp")
                {
                    PatchUtils.ReplaceScalar(patcher, limit, sp);
                    seenSp = true;
                }
            }
            if (!seenMp || !seenSp)
            {
                throw new InvalidOperationException(
                    "实体组 " + groupName + " 缺少 mp 或非 mp limit");
            }
        }

        /// <summary>返回指定实体组的多人上限配置值。</summary>
        /// <param name="cfg">实体管理器配置。</param>
        /// <param name="groupName">实体组名称。</param>
        /// <returns>多人上限。</returns>
        private static int GetMp(EntityManagerConfig cfg, string groupName)
        {
            switch (groupName)
            {
                case "dead":
                    return cfg.DeadMp;
                case "broken":
                    return cfg.BrokenMp;
                case "piece":
                    return cfg.PieceMp;
                case "piece_large":
                    return cfg.PieceLargeMp;
                case "piece_medium":
                    return cfg.PieceMediumMp;
                case "piece_small":
                    return cfg.PieceSmallMp;
                case "stuff":
                    return cfg.StuffMp;
                case "equip":
                    return cfg.EquipMp;
                case "shellhole":
                    return cfg.ShellholeMp;
                default:
                    throw new InvalidOperationException("未知实体组：" + groupName);
            }
        }

        /// <summary>返回指定实体组的单人上限配置值。</summary>
        /// <param name="cfg">实体管理器配置。</param>
        /// <param name="groupName">实体组名称。</param>
        /// <returns>单人上限。</returns>
        private static int GetSp(EntityManagerConfig cfg, string groupName)
        {
            switch (groupName)
            {
                case "dead":
                    return cfg.DeadSp;
                case "broken":
                    return cfg.BrokenSp;
                case "piece":
                    return cfg.PieceSp;
                case "piece_large":
                    return cfg.PieceLargeSp;
                case "piece_medium":
                    return cfg.PieceMediumSp;
                case "piece_small":
                    return cfg.PieceSmallSp;
                case "stuff":
                    return cfg.StuffSp;
                case "equip":
                    return cfg.EquipSp;
                case "shellhole":
                    return cfg.ShellholeSp;
                default:
                    throw new InvalidOperationException("未知实体组：" + groupName);
            }
        }

        /// <summary>更新实体组上限、锁定 mine、改写指定组的移除方式。</summary>
        /// <param name="rawBytes">原始 GEM 字节。</param>
        /// <param name="cfg">实体管理器配置。</param>
        /// <returns>补丁后的字节；未启用时原样返回。</returns>
        public static byte[] PatchEntityManagerFile(
            byte[] rawBytes, EntityManagerConfig cfg)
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
                root, "entitymanager", "实体管理器文件");
            SpanPatcher patcher = new SpanPatcher(text);

            for (int index = 0; index < EntityManagerConfig.EntityGroups.Count; index++)
            {
                string groupName = EntityManagerConfig.EntityGroups[index];
                GemNode group = GroupByName(manager, groupName);
                SetLimit(group, GetMp(cfg, groupName), GetSp(cfg, groupName),
                    patcher, false);
            }
            GemNode mine = GroupByName(manager, "mine");
            SetLimit(mine, 9999, 9999, patcher, false);

            for (int index = 0; index < EntityManagerConfig.SingleLimitGroups.Count; index++)
            {
                string groupName = EntityManagerConfig.SingleLimitGroups[index];
                GemNode group = GroupByName(manager, groupName);
                int value = string.Equals(groupName, "shell_auto", StringComparison.Ordinal)
                    ? cfg.ShellAuto : cfg.Shell;
                SetLimit(group, value, value, patcher, true);
            }

            if (cfg.InstantRemoveSmallAndShells)
            {
                string[] instantGroups = new string[] { "piece_small", "shell_auto", "shell" };
                for (int index = 0; index < instantGroups.Length; index++)
                {
                    GemNode group = GroupByName(manager, instantGroups[index]);
                    GemNode remove = group.Child("remove");
                    if (remove != null && remove.Args.Count > 0
                        && string.Equals(PatchUtils.TokenValue(remove.Args[0]),
                            "dissolve", StringComparison.Ordinal))
                    {
                        PatchUtils.ReplaceScalar(patcher, remove, "instant");
                    }
                }
            }
            return PatchUtils.EncodeGem(patcher.Apply());
        }
    }
}
