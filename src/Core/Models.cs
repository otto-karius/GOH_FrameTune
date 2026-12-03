using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace GohFrameTune.Core
{
    /// <summary>
    /// 配置缺字段、未知字段、类型错误或取值越界时抛出的中文异常。
    /// </summary>
    public class ConfigValidationException : ArgumentException
    {
        /// <summary>使用明确的中文原因构造异常。</summary>
        /// <param name="message">面向用户的中文错误信息。</param>
        public ConfigValidationException(string message)
            : base(message)
        {
        }

        /// <summary>使用明确的中文原因与内部异常构造异常。</summary>
        /// <param name="message">面向用户的中文错误信息。</param>
        /// <param name="innerException">导致校验失败的内部异常。</param>
        public ConfigValidationException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    /// <summary>
    /// 计算配置对象哈希的共享工具，保证 Equals 与 GetHashCode 语义一致。
    /// </summary>
    internal static class ConfigHash
    {
        /// <summary>按顺序混合全部字段值并返回稳定哈希。</summary>
        /// <param name="values">参与哈希的字段值，允许为 null。</param>
        /// <returns>组合后的整数哈希。</returns>
        internal static int Combine(params object[] values)
        {
            unchecked
            {
                int hash = 17;
                for (int index = 0; index < values.Length; index++)
                {
                    object value = values[index];
                    if (value == null)
                    {
                        hash = hash * 31;
                    }
                    else
                    {
                        hash = hash * 31 + value.GetHashCode();
                    }
                }
                return hash;
            }
        }
    }

    /// <summary>
    /// 描述生成模组的元信息。
    /// </summary>
    public class ModMetaConfig
    {
        /// <summary>模组目录名，必须可安全用作 Windows 子目录名。</summary>
        public string ModName { get; set; }

        /// <summary>游戏内显示的模组名称。</summary>
        public string DisplayName { get; set; }

        /// <summary>模组描述文本。</summary>
        public string Description { get; set; }

        /// <summary>最低兼容游戏版本；默认 any。</summary>
        public string MinGameVersion { get; set; }

        /// <summary>最高兼容游戏版本；默认 any。</summary>
        public string MaxGameVersion { get; set; }

        /// <summary>是否在生成后安装到游戏 mods 目录；默认 true。</summary>
        public bool InstallToGameMods { get; set; }

        /// <summary>可选的自定义输出目录；空字符串表示使用默认位置。</summary>
        public string OutputDir { get; set; }

        /// <summary>创建采用 GOH FPS MAX 默认元信息的配置。</summary>
        public ModMetaConfig()
        {
            ModName = "GOH_FPS_MAX";
            DisplayName = "GOH FPS MAX";
            Description = "Custom FPS and performance optimization mod.";
            MinGameVersion = "any";
            MaxGameVersion = "any";
            InstallToGameMods = true;
            OutputDir = string.Empty;
        }

        /// <summary>创建字段完全独立的副本。</summary>
        /// <returns>新的元信息对象。</returns>
        public ModMetaConfig Clone()
        {
            ModMetaConfig copy = new ModMetaConfig();
            copy.ModName = ModName;
            copy.DisplayName = DisplayName;
            copy.Description = Description;
            copy.MinGameVersion = MinGameVersion;
            copy.MaxGameVersion = MaxGameVersion;
            copy.InstallToGameMods = InstallToGameMods;
            copy.OutputDir = OutputDir;
            return copy;
        }

        /// <summary>比较全部元信息字段。</summary>
        /// <param name="obj">待比较对象。</param>
        /// <returns>字段完全一致时返回 true。</returns>
        public override bool Equals(object obj)
        {
            ModMetaConfig other = obj as ModMetaConfig;
            if (ReferenceEquals(other, null))
            {
                return false;
            }
            if (ReferenceEquals(this, other))
            {
                return true;
            }
            return string.Equals(ModName, other.ModName, StringComparison.Ordinal)
                && string.Equals(DisplayName, other.DisplayName, StringComparison.Ordinal)
                && string.Equals(Description, other.Description, StringComparison.Ordinal)
                && string.Equals(MinGameVersion, other.MinGameVersion, StringComparison.Ordinal)
                && string.Equals(MaxGameVersion, other.MaxGameVersion, StringComparison.Ordinal)
                && InstallToGameMods == other.InstallToGameMods
                && string.Equals(OutputDir, other.OutputDir, StringComparison.Ordinal);
        }

        /// <summary>返回与字段比较一致的哈希值。</summary>
        /// <returns>组合哈希。</returns>
        public override int GetHashCode()
        {
            return ConfigHash.Combine(
                ModName, DisplayName, Description, MinGameVersion,
                MaxGameVersion, InstallToGameMods, OutputDir);
        }
    }

    /// <summary>
    /// 模块 1：环境雾、后期、天气、风与水面优化配置。
    /// </summary>
    public class EnvConfig
    {
        /// <summary>是否启用模块 1。</summary>
        public bool Enabled { get; set; }

        /// <summary>雾处理模式：vanilla、push 或 disable。</summary>
        public string HazeMode { get; set; }

        /// <summary>雾区间平移比例，范围 0.0..0.98。</summary>
        public double HazePushRatio { get; set; }

        /// <summary>是否删除景深开关。</summary>
        public bool DisableDof { get; set; }

        /// <summary>是否删除光散射开关。</summary>
        public bool DisableLightScattering { get; set; }

        /// <summary>是否删除泛光开关。</summary>
        public bool DisableGlow { get; set; }

        /// <summary>是否删除镜头污渍开关。</summary>
        public bool DisableLensDirt { get; set; }

        /// <summary>是否删除屏幕提亮开关。</summary>
        public bool DisableScreenBrightening { get; set; }

        /// <summary>是否删除颜色校正开关。</summary>
        public bool DisableColorShading { get; set; }

        /// <summary>是否删除雨滴特效（保留声音）。</summary>
        public bool DisableRainFx { get; set; }

        /// <summary>是否删除雪花特效（保留声音）。</summary>
        public bool DisableSnowFx { get; set; }

        /// <summary>是否把环境风速与细节风速同时置零。</summary>
        public bool DisableWind { get; set; }

        /// <summary>是否把轮廓光强度置零。</summary>
        public bool DisableRimLight { get; set; }

        /// <summary>是否包含西线 WIP 环境文件。</summary>
        public bool IncludeWestWip { get; set; }

        /// <summary>水面模式：vanilla、light 或 calm。</summary>
        public string OceanMode { get; set; }

        /// <summary>创建与 Python 版一致的默认环境配置。</summary>
        public EnvConfig()
        {
            Enabled = true;
            HazeMode = "vanilla";
            HazePushRatio = 0.0;
            DisableDof = false;
            DisableLightScattering = false;
            DisableGlow = false;
            DisableLensDirt = false;
            DisableScreenBrightening = false;
            DisableColorShading = false;
            DisableRainFx = false;
            DisableSnowFx = false;
            DisableWind = false;
            DisableRimLight = false;
            IncludeWestWip = false;
            OceanMode = "vanilla";
        }

        /// <summary>创建字段完全独立的副本。</summary>
        /// <returns>新的环境配置对象。</returns>
        public EnvConfig Clone()
        {
            EnvConfig copy = new EnvConfig();
            copy.Enabled = Enabled;
            copy.HazeMode = HazeMode;
            copy.HazePushRatio = HazePushRatio;
            copy.DisableDof = DisableDof;
            copy.DisableLightScattering = DisableLightScattering;
            copy.DisableGlow = DisableGlow;
            copy.DisableLensDirt = DisableLensDirt;
            copy.DisableScreenBrightening = DisableScreenBrightening;
            copy.DisableColorShading = DisableColorShading;
            copy.DisableRainFx = DisableRainFx;
            copy.DisableSnowFx = DisableSnowFx;
            copy.DisableWind = DisableWind;
            copy.DisableRimLight = DisableRimLight;
            copy.IncludeWestWip = IncludeWestWip;
            copy.OceanMode = OceanMode;
            return copy;
        }

        /// <summary>比较全部环境配置字段。</summary>
        /// <param name="obj">待比较对象。</param>
        /// <returns>字段完全一致时返回 true。</returns>
        public override bool Equals(object obj)
        {
            EnvConfig other = obj as EnvConfig;
            if (ReferenceEquals(other, null))
            {
                return false;
            }
            if (ReferenceEquals(this, other))
            {
                return true;
            }
            return Enabled == other.Enabled
                && string.Equals(HazeMode, other.HazeMode, StringComparison.Ordinal)
                && HazePushRatio.Equals(other.HazePushRatio)
                && DisableDof == other.DisableDof
                && DisableLightScattering == other.DisableLightScattering
                && DisableGlow == other.DisableGlow
                && DisableLensDirt == other.DisableLensDirt
                && DisableScreenBrightening == other.DisableScreenBrightening
                && DisableColorShading == other.DisableColorShading
                && DisableRainFx == other.DisableRainFx
                && DisableSnowFx == other.DisableSnowFx
                && DisableWind == other.DisableWind
                && DisableRimLight == other.DisableRimLight
                && IncludeWestWip == other.IncludeWestWip
                && string.Equals(OceanMode, other.OceanMode, StringComparison.Ordinal);
        }

        /// <summary>返回与字段比较一致的哈希值。</summary>
        /// <returns>组合哈希。</returns>
        public override int GetHashCode()
        {
            return ConfigHash.Combine(
                Enabled, HazeMode, HazePushRatio, DisableDof, DisableLightScattering,
                DisableGlow, DisableLensDirt, DisableScreenBrightening,
                DisableColorShading, DisableRainFx, DisableSnowFx, DisableWind,
                DisableRimLight, IncludeWestWip, OceanMode);
        }
    }

    /// <summary>
    /// 模块 2：实体组数量上限与即时移除策略配置。
    /// </summary>
    public class EntityManagerConfig
    {
        /// <summary>参与 MP/SP 成对限制的九个实体组名称。</summary>
        public static readonly ReadOnlyCollection<string> EntityGroups =
            new ReadOnlyCollection<string>(new string[]
            {
                "dead", "broken", "piece", "piece_large", "piece_medium",
                "piece_small", "stuff", "equip", "shellhole"
            });

        /// <summary>使用单一裸 limit 的两个实体组名称。</summary>
        public static readonly ReadOnlyCollection<string> SingleLimitGroups =
            new ReadOnlyCollection<string>(new string[]
            {
                "shell_auto", "shell"
            });

        /// <summary>是否启用模块 2。</summary>
        public bool Enabled { get; set; }

        /// <summary>dead 组多人上限。</summary>
        public int DeadMp { get; set; }

        /// <summary>dead 组单人上限。</summary>
        public int DeadSp { get; set; }

        /// <summary>broken 组多人上限。</summary>
        public int BrokenMp { get; set; }

        /// <summary>broken 组单人上限。</summary>
        public int BrokenSp { get; set; }

        /// <summary>piece 组多人上限。</summary>
        public int PieceMp { get; set; }

        /// <summary>piece 组单人上限。</summary>
        public int PieceSp { get; set; }

        /// <summary>piece_large 组多人上限。</summary>
        public int PieceLargeMp { get; set; }

        /// <summary>piece_large 组单人上限。</summary>
        public int PieceLargeSp { get; set; }

        /// <summary>piece_medium 组多人上限。</summary>
        public int PieceMediumMp { get; set; }

        /// <summary>piece_medium 组单人上限。</summary>
        public int PieceMediumSp { get; set; }

        /// <summary>piece_small 组多人上限。</summary>
        public int PieceSmallMp { get; set; }

        /// <summary>piece_small 组单人上限。</summary>
        public int PieceSmallSp { get; set; }

        /// <summary>stuff 组多人上限。</summary>
        public int StuffMp { get; set; }

        /// <summary>stuff 组单人上限。</summary>
        public int StuffSp { get; set; }

        /// <summary>equip 组多人上限。</summary>
        public int EquipMp { get; set; }

        /// <summary>equip 组单人上限。</summary>
        public int EquipSp { get; set; }

        /// <summary>shellhole 组多人上限。</summary>
        public int ShellholeMp { get; set; }

        /// <summary>shellhole 组单人上限。</summary>
        public int ShellholeSp { get; set; }

        /// <summary>shell_auto 组裸 limit。</summary>
        public int ShellAuto { get; set; }

        /// <summary>shell 组裸 limit。</summary>
        public int Shell { get; set; }

        /// <summary>是否把小型碎片与弹壳的移除方式改为 instant。</summary>
        public bool InstantRemoveSmallAndShells { get; set; }

        /// <summary>地雷组上限，硬锁定为 9999。</summary>
        public int Mine { get; set; }

        /// <summary>创建与 Python 版一致的默认实体管理器配置。</summary>
        public EntityManagerConfig()
        {
            Enabled = true;
            DeadMp = 50;
            DeadSp = 200;
            BrokenMp = 30;
            BrokenSp = 60;
            PieceMp = 25;
            PieceSp = 40;
            PieceLargeMp = 40;
            PieceLargeSp = 60;
            PieceMediumMp = 40;
            PieceMediumSp = 80;
            PieceSmallMp = 40;
            PieceSmallSp = 80;
            StuffMp = 100;
            StuffSp = 200;
            EquipMp = 30;
            EquipSp = 60;
            ShellholeMp = 50;
            ShellholeSp = 100;
            ShellAuto = 50;
            Shell = 50;
            InstantRemoveSmallAndShells = false;
            Mine = 9999;
        }

        /// <summary>创建字段完全独立的副本。</summary>
        /// <returns>新的实体管理器配置对象。</returns>
        public EntityManagerConfig Clone()
        {
            EntityManagerConfig copy = new EntityManagerConfig();
            copy.Enabled = Enabled;
            copy.DeadMp = DeadMp;
            copy.DeadSp = DeadSp;
            copy.BrokenMp = BrokenMp;
            copy.BrokenSp = BrokenSp;
            copy.PieceMp = PieceMp;
            copy.PieceSp = PieceSp;
            copy.PieceLargeMp = PieceLargeMp;
            copy.PieceLargeSp = PieceLargeSp;
            copy.PieceMediumMp = PieceMediumMp;
            copy.PieceMediumSp = PieceMediumSp;
            copy.PieceSmallMp = PieceSmallMp;
            copy.PieceSmallSp = PieceSmallSp;
            copy.StuffMp = StuffMp;
            copy.StuffSp = StuffSp;
            copy.EquipMp = EquipMp;
            copy.EquipSp = EquipSp;
            copy.ShellholeMp = ShellholeMp;
            copy.ShellholeSp = ShellholeSp;
            copy.ShellAuto = ShellAuto;
            copy.Shell = Shell;
            copy.InstantRemoveSmallAndShells = InstantRemoveSmallAndShells;
            copy.Mine = Mine;
            return copy;
        }

        /// <summary>比较全部实体管理器字段。</summary>
        /// <param name="obj">待比较对象。</param>
        /// <returns>字段完全一致时返回 true。</returns>
        public override bool Equals(object obj)
        {
            EntityManagerConfig other = obj as EntityManagerConfig;
            if (ReferenceEquals(other, null))
            {
                return false;
            }
            if (ReferenceEquals(this, other))
            {
                return true;
            }
            return Enabled == other.Enabled
                && DeadMp == other.DeadMp && DeadSp == other.DeadSp
                && BrokenMp == other.BrokenMp && BrokenSp == other.BrokenSp
                && PieceMp == other.PieceMp && PieceSp == other.PieceSp
                && PieceLargeMp == other.PieceLargeMp && PieceLargeSp == other.PieceLargeSp
                && PieceMediumMp == other.PieceMediumMp && PieceMediumSp == other.PieceMediumSp
                && PieceSmallMp == other.PieceSmallMp && PieceSmallSp == other.PieceSmallSp
                && StuffMp == other.StuffMp && StuffSp == other.StuffSp
                && EquipMp == other.EquipMp && EquipSp == other.EquipSp
                && ShellholeMp == other.ShellholeMp && ShellholeSp == other.ShellholeSp
                && ShellAuto == other.ShellAuto && Shell == other.Shell
                && InstantRemoveSmallAndShells == other.InstantRemoveSmallAndShells
                && Mine == other.Mine;
        }

        /// <summary>返回与字段比较一致的哈希值。</summary>
        /// <returns>组合哈希。</returns>
        public override int GetHashCode()
        {
            return ConfigHash.Combine(
                Enabled, DeadMp, DeadSp, BrokenMp, BrokenSp, PieceMp, PieceSp,
                PieceLargeMp, PieceLargeSp, PieceMediumMp, PieceMediumSp,
                PieceSmallMp, PieceSmallSp, StuffMp, StuffSp, EquipMp, EquipSp,
                ShellholeMp, ShellholeSp, ShellAuto, Shell,
                InstantRemoveSmallAndShells, Mine);
        }
    }

    /// <summary>
    /// 模块 3：白名单植被稀疏概率配置。
    /// </summary>
    public class VegetationConfig
    {
        /// <summary>是否启用模块 3。</summary>
        public bool Enabled { get; set; }

        /// <summary>树木删除概率，范围 0.0..0.99。</summary>
        public double TreeDeleteProb { get; set; }

        /// <summary>灌木删除概率，范围 0.0..0.99。</summary>
        public double BushDeleteProb { get; set; }

        /// <summary>苔藓岩石 2D 删除概率，范围 0.0..0.99。</summary>
        public double MossyRock2dProb { get; set; }

        /// <summary>苔藓岩石 2E 删除概率，范围 0.0..0.99。</summary>
        public double MossyRock2eProb { get; set; }

        /// <summary>小型岩石删除概率，范围 0.0..0.99。</summary>
        public double RocksSmallProb { get; set; }

        /// <summary>散布小型岩石删除概率，范围 0.0..0.99。</summary>
        public double RocksSmallSpreadProb { get; set; }

        /// <summary>延迟模式：staggered 或 fixed_v3。</summary>
        public string DelayMode { get; set; }

        /// <summary>创建与 Python 版一致的默认植被配置。</summary>
        public VegetationConfig()
        {
            Enabled = false;
            TreeDeleteProb = 0.0;
            BushDeleteProb = 0.0;
            MossyRock2dProb = 0.0;
            MossyRock2eProb = 0.0;
            RocksSmallProb = 0.0;
            RocksSmallSpreadProb = 0.0;
            DelayMode = "staggered";
        }

        /// <summary>创建字段完全独立的副本。</summary>
        /// <returns>新的植被配置对象。</returns>
        public VegetationConfig Clone()
        {
            VegetationConfig copy = new VegetationConfig();
            copy.Enabled = Enabled;
            copy.TreeDeleteProb = TreeDeleteProb;
            copy.BushDeleteProb = BushDeleteProb;
            copy.MossyRock2dProb = MossyRock2dProb;
            copy.MossyRock2eProb = MossyRock2eProb;
            copy.RocksSmallProb = RocksSmallProb;
            copy.RocksSmallSpreadProb = RocksSmallSpreadProb;
            copy.DelayMode = DelayMode;
            return copy;
        }

        /// <summary>比较全部植被配置字段。</summary>
        /// <param name="obj">待比较对象。</param>
        /// <returns>字段完全一致时返回 true。</returns>
        public override bool Equals(object obj)
        {
            VegetationConfig other = obj as VegetationConfig;
            if (ReferenceEquals(other, null))
            {
                return false;
            }
            if (ReferenceEquals(this, other))
            {
                return true;
            }
            return Enabled == other.Enabled
                && TreeDeleteProb.Equals(other.TreeDeleteProb)
                && BushDeleteProb.Equals(other.BushDeleteProb)
                && MossyRock2dProb.Equals(other.MossyRock2dProb)
                && MossyRock2eProb.Equals(other.MossyRock2eProb)
                && RocksSmallProb.Equals(other.RocksSmallProb)
                && RocksSmallSpreadProb.Equals(other.RocksSmallSpreadProb)
                && string.Equals(DelayMode, other.DelayMode, StringComparison.Ordinal);
        }

        /// <summary>返回与字段比较一致的哈希值。</summary>
        /// <returns>组合哈希。</returns>
        public override int GetHashCode()
        {
            return ConfigHash.Combine(
                Enabled, TreeDeleteProb, BushDeleteProb, MossyRock2dProb,
                MossyRock2eProb, RocksSmallProb, RocksSmallSpreadProb, DelayMode);
        }
    }

    /// <summary>
    /// 模块 4：草地距离与密度配置。
    /// </summary>
    public class GrassConfig
    {
        /// <summary>是否启用模块 4。</summary>
        public bool Enabled { get; set; }

        /// <summary>草地可视距离，范围 0..3500。</summary>
        public int GrassDistance { get; set; }

        /// <summary>草地密度缩放比例，范围 0.01..1.0。</summary>
        public double DensityScale { get; set; }

        /// <summary>创建与 Python 版一致的默认草地配置。</summary>
        public GrassConfig()
        {
            Enabled = true;
            GrassDistance = 3500;
            DensityScale = 1.0;
        }

        /// <summary>创建字段完全独立的副本。</summary>
        /// <returns>新的草地配置对象。</returns>
        public GrassConfig Clone()
        {
            GrassConfig copy = new GrassConfig();
            copy.Enabled = Enabled;
            copy.GrassDistance = GrassDistance;
            copy.DensityScale = DensityScale;
            return copy;
        }

        /// <summary>比较全部草地配置字段。</summary>
        /// <param name="obj">待比较对象。</param>
        /// <returns>字段完全一致时返回 true。</returns>
        public override bool Equals(object obj)
        {
            GrassConfig other = obj as GrassConfig;
            if (ReferenceEquals(other, null))
            {
                return false;
            }
            if (ReferenceEquals(this, other))
            {
                return true;
            }
            return Enabled == other.Enabled
                && GrassDistance == other.GrassDistance
                && DensityScale.Equals(other.DensityScale);
        }

        /// <summary>返回与字段比较一致的哈希值。</summary>
        /// <returns>组合哈希。</returns>
        public override int GetHashCode()
        {
            return ConfigHash.Combine(Enabled, GrassDistance, DensityScale);
        }
    }

    /// <summary>
    /// 模块 5：安全装饰 LOD 距离与材质开关配置。
    /// </summary>
    public class LodConfig
    {
        /// <summary>十四个必须逐字节锁定的作战 LOD 类。</summary>
        public static readonly ReadOnlyCollection<string> LockedCombatLodClasses =
            new ReadOnlyCollection<string>(new string[]
            {
                "human", "stuff_weapon", "tracer", "cannon", "vehicle",
                "vehicle_plane", "stuff_grenade", "stuff_mine", "concrete",
                "decor_building", "decor_landmark", "decor_trench", "huge", "enormous"
            });

        /// <summary>十二个允许缩放的安全装饰 LOD 类。</summary>
        public static readonly ReadOnlyCollection<string> SafeDecorLodClasses =
            new ReadOnlyCollection<string>(new string[]
            {
                "stuff_small", "part_small", "casing", "part_big", "decor_tiny",
                "decor_small", "decor_medium", "decor_big", "decor_tree",
                "decor_bush", "decor_shellhole", "decor_decal"
            });

        /// <summary>是否启用模块 5。</summary>
        public bool Enabled { get; set; }

        /// <summary>安全装饰 LOD 距离缩放比例，范围 0.25..1.0。</summary>
        public double DecorDistanceScale { get; set; }

        /// <summary>是否注入 NoParallax 与 NoBump 抑制视差与凹凸。</summary>
        public bool StripDecorBumpParallax { get; set; }

        /// <summary>是否注入 NoCastShadow 抑制装饰投影。</summary>
        public bool StripDecorCastShadow { get; set; }

        /// <summary>创建与 Python 版一致的默认 LOD 配置。</summary>
        public LodConfig()
        {
            Enabled = true;
            DecorDistanceScale = 1.0;
            StripDecorBumpParallax = false;
            StripDecorCastShadow = false;
        }

        /// <summary>创建字段完全独立的副本。</summary>
        /// <returns>新的 LOD 配置对象。</returns>
        public LodConfig Clone()
        {
            LodConfig copy = new LodConfig();
            copy.Enabled = Enabled;
            copy.DecorDistanceScale = DecorDistanceScale;
            copy.StripDecorBumpParallax = StripDecorBumpParallax;
            copy.StripDecorCastShadow = StripDecorCastShadow;
            return copy;
        }

        /// <summary>比较全部 LOD 配置字段。</summary>
        /// <param name="obj">待比较对象。</param>
        /// <returns>字段完全一致时返回 true。</returns>
        public override bool Equals(object obj)
        {
            LodConfig other = obj as LodConfig;
            if (ReferenceEquals(other, null))
            {
                return false;
            }
            if (ReferenceEquals(this, other))
            {
                return true;
            }
            return Enabled == other.Enabled
                && DecorDistanceScale.Equals(other.DecorDistanceScale)
                && StripDecorBumpParallax == other.StripDecorBumpParallax
                && StripDecorCastShadow == other.StripDecorCastShadow;
        }

        /// <summary>返回与字段比较一致的哈希值。</summary>
        /// <returns>组合哈希。</returns>
        public override int GetHashCode()
        {
            return ConfigHash.Combine(
                Enabled, DecorDistanceScale, StripDecorBumpParallax, StripDecorCastShadow);
        }
    }

    /// <summary>
    /// 模块 6：履带特效管理器限制配置。
    /// </summary>
    public class FxManagerConfig
    {
        /// <summary>是否启用模块 6。</summary>
        public bool Enabled { get; set; }

        /// <summary>特效组数量上限，范围 20..1000。</summary>
        public int TrackCountLimit { get; set; }

        /// <summary>特效组时间上限，范围 3..30。</summary>
        public int TrackTimeLimit { get; set; }

        /// <summary>创建与 Python 版一致的默认特效管理器配置。</summary>
        public FxManagerConfig()
        {
            Enabled = true;
            TrackCountLimit = 1000;
            TrackTimeLimit = 30;
        }

        /// <summary>创建字段完全独立的副本。</summary>
        /// <returns>新的特效管理器配置对象。</returns>
        public FxManagerConfig Clone()
        {
            FxManagerConfig copy = new FxManagerConfig();
            copy.Enabled = Enabled;
            copy.TrackCountLimit = TrackCountLimit;
            copy.TrackTimeLimit = TrackTimeLimit;
            return copy;
        }

        /// <summary>比较全部特效管理器字段。</summary>
        /// <param name="obj">待比较对象。</param>
        /// <returns>字段完全一致时返回 true。</returns>
        public override bool Equals(object obj)
        {
            FxManagerConfig other = obj as FxManagerConfig;
            if (ReferenceEquals(other, null))
            {
                return false;
            }
            if (ReferenceEquals(this, other))
            {
                return true;
            }
            return Enabled == other.Enabled
                && TrackCountLimit == other.TrackCountLimit
                && TrackTimeLimit == other.TrackTimeLimit;
        }

        /// <summary>返回与字段比较一致的哈希值。</summary>
        /// <returns>组合哈希。</returns>
        public override int GetHashCode()
        {
            return ConfigHash.Combine(Enabled, TrackCountLimit, TrackTimeLimit);
        }
    }

    /// <summary>
    /// 完整 FrameTune 配置；包含全部子模块与 schema 版本。
    /// </summary>
    public class FrameTuneConfig
    {
        /// <summary>模组元信息。</summary>
        public ModMetaConfig Meta { get; set; }

        /// <summary>模块 1 环境配置。</summary>
        public EnvConfig Env { get; set; }

        /// <summary>模块 2 实体管理器配置。</summary>
        public EntityManagerConfig EntityManager { get; set; }

        /// <summary>模块 3 植被配置。</summary>
        public VegetationConfig Vegetation { get; set; }

        /// <summary>模块 4 草地配置。</summary>
        public GrassConfig Grass { get; set; }

        /// <summary>模块 5 LOD 配置。</summary>
        public LodConfig Lod { get; set; }

        /// <summary>模块 6 特效管理器配置。</summary>
        public FxManagerConfig FxManager { get; set; }

        /// <summary>配置 schema 版本；第二版为当前默认值。</summary>
        public int SchemaVersion { get; set; }

        /// <summary>创建全部子配置均已初始化的 schema_version=2 配置。</summary>
        public FrameTuneConfig()
        {
            Meta = new ModMetaConfig();
            Env = new EnvConfig();
            EntityManager = new EntityManagerConfig();
            Vegetation = new VegetationConfig();
            Grass = new GrassConfig();
            Lod = new LodConfig();
            FxManager = new FxManagerConfig();
            SchemaVersion = 2;
        }

        /// <summary>深拷贝完整配置，后续修改不会影响原对象。</summary>
        /// <returns>新的独立配置对象。</returns>
        public FrameTuneConfig Clone()
        {
            FrameTuneConfig copy = new FrameTuneConfig();
            copy.Meta = Meta == null ? null : Meta.Clone();
            copy.Env = Env == null ? null : Env.Clone();
            copy.EntityManager = EntityManager == null ? null : EntityManager.Clone();
            copy.Vegetation = Vegetation == null ? null : Vegetation.Clone();
            copy.Grass = Grass == null ? null : Grass.Clone();
            copy.Lod = Lod == null ? null : Lod.Clone();
            copy.FxManager = FxManager == null ? null : FxManager.Clone();
            copy.SchemaVersion = SchemaVersion;
            return copy;
        }

        /// <summary>比较 schema 版本与全部子配置字段。</summary>
        /// <param name="obj">待比较对象。</param>
        /// <returns>完全一致时返回 true。</returns>
        public override bool Equals(object obj)
        {
            FrameTuneConfig other = obj as FrameTuneConfig;
            if (ReferenceEquals(other, null))
            {
                return false;
            }
            if (ReferenceEquals(this, other))
            {
                return true;
            }
            return SchemaVersion == other.SchemaVersion
                && Equals(Meta, other.Meta)
                && Equals(Env, other.Env)
                && Equals(EntityManager, other.EntityManager)
                && Equals(Vegetation, other.Vegetation)
                && Equals(Grass, other.Grass)
                && Equals(Lod, other.Lod)
                && Equals(FxManager, other.FxManager);
        }

        /// <summary>返回与字段比较一致的哈希值。</summary>
        /// <returns>组合哈希。</returns>
        public override int GetHashCode()
        {
            return ConfigHash.Combine(
                Meta, Env, EntityManager, Vegetation, Grass, Lod, FxManager, SchemaVersion);
        }
    }

    /// <summary>
    /// 完整配置校验器；所有错误信息均为可定位到字段的中文文本。
    /// </summary>
    public static class ConfigValidator
    {
        private static readonly HashSet<string> WindowsReservedNames = BuildReservedNames();

        /// <summary>
        /// 严格校验完整配置；存在缺字段、未知字段、类型错误或越界时抛出中文异常。
        /// </summary>
        /// <param name="cfg">待校验配置。</param>
        public static void Validate(FrameTuneConfig cfg)
        {
            if (cfg == null)
            {
                throw new ConfigValidationException("config 不能为空");
            }
            if (cfg.SchemaVersion != 1 && cfg.SchemaVersion != 2)
            {
                throw new ConfigValidationException(
                    "config.schema_version 仅支持 1 或 2，实际为 "
                    + cfg.SchemaVersion.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            if (cfg.Meta == null)
            {
                throw new ConfigValidationException("config.meta 不能为空");
            }
            if (cfg.Env == null)
            {
                throw new ConfigValidationException("config.env 不能为空");
            }
            if (cfg.EntityManager == null)
            {
                throw new ConfigValidationException("config.entity_manager 不能为空");
            }
            if (cfg.Vegetation == null)
            {
                throw new ConfigValidationException("config.vegetation 不能为空");
            }
            if (cfg.Grass == null)
            {
                throw new ConfigValidationException("config.grass 不能为空");
            }
            if (cfg.Lod == null)
            {
                throw new ConfigValidationException("config.lod 不能为空");
            }
            if (cfg.FxManager == null)
            {
                throw new ConfigValidationException("config.fx_manager 不能为空");
            }

            ValidateMeta(cfg.Meta);
            ValidateEnv(cfg.Env);
            ValidateEntityManager(cfg.EntityManager);
            ValidateVegetation(cfg.Vegetation);
            ValidateGrass(cfg.Grass);
            ValidateLod(cfg.Lod);
            ValidateFxManager(cfg.FxManager);
        }

        /// <summary>校验模组元信息，包括 Windows 目录名与保留名。</summary>
        /// <param name="meta">待校验元信息。</param>
        private static void ValidateMeta(ModMetaConfig meta)
        {
            ValidateModName(meta.ModName);
            RequireNonEmpty(meta.DisplayName, "meta.display_name");
            RequireNonEmpty(meta.Description, "meta.description");
            RequireNonEmpty(meta.MinGameVersion, "meta.min_game_version");
            RequireNonEmpty(meta.MaxGameVersion, "meta.max_game_version");
            if (meta.OutputDir == null)
            {
                throw new ConfigValidationException("meta.output_dir 不能为 null");
            }
        }

        /// <summary>校验环境模块的范围与枚举值。</summary>
        /// <param name="env">待校验环境配置。</param>
        private static void ValidateEnv(EnvConfig env)
        {
            RequireChoice(env.HazeMode, new string[] { "vanilla", "push", "disable" },
                "env.haze_mode");
            RequireRange(env.HazePushRatio, 0.0, 0.98, "env.haze_push_ratio");
            RequireChoice(env.OceanMode, new string[] { "vanilla", "light", "calm" },
                "env.ocean_mode");
        }

        /// <summary>校验实体组上限范围与 mine 硬锁。</summary>
        /// <param name="entity">待校验实体管理器配置。</param>
        private static void ValidateEntityManager(EntityManagerConfig entity)
        {
            RequireIntRange(entity.DeadMp, 1, 9999, "entity_manager.dead_mp");
            RequireIntRange(entity.DeadSp, 1, 9999, "entity_manager.dead_sp");
            RequireIntRange(entity.BrokenMp, 1, 9999, "entity_manager.broken_mp");
            RequireIntRange(entity.BrokenSp, 1, 9999, "entity_manager.broken_sp");
            RequireIntRange(entity.PieceMp, 1, 9999, "entity_manager.piece_mp");
            RequireIntRange(entity.PieceSp, 1, 9999, "entity_manager.piece_sp");
            RequireIntRange(entity.PieceLargeMp, 1, 9999, "entity_manager.piece_large_mp");
            RequireIntRange(entity.PieceLargeSp, 1, 9999, "entity_manager.piece_large_sp");
            RequireIntRange(entity.PieceMediumMp, 1, 9999, "entity_manager.piece_medium_mp");
            RequireIntRange(entity.PieceMediumSp, 1, 9999, "entity_manager.piece_medium_sp");
            RequireIntRange(entity.PieceSmallMp, 1, 9999, "entity_manager.piece_small_mp");
            RequireIntRange(entity.PieceSmallSp, 1, 9999, "entity_manager.piece_small_sp");
            RequireIntRange(entity.StuffMp, 1, 9999, "entity_manager.stuff_mp");
            RequireIntRange(entity.StuffSp, 1, 9999, "entity_manager.stuff_sp");
            RequireIntRange(entity.EquipMp, 1, 9999, "entity_manager.equip_mp");
            RequireIntRange(entity.EquipSp, 1, 9999, "entity_manager.equip_sp");
            RequireIntRange(entity.ShellholeMp, 1, 9999, "entity_manager.shellhole_mp");
            RequireIntRange(entity.ShellholeSp, 1, 9999, "entity_manager.shellhole_sp");
            RequireIntRange(entity.ShellAuto, 1, 9999, "entity_manager.shell_auto");
            RequireIntRange(entity.Shell, 1, 9999, "entity_manager.shell");
            if (entity.Mine != 9999)
            {
                throw new ConfigValidationException("entity_manager.mine 被锁定为 9999，不可修改");
            }
        }

        /// <summary>校验植被概率范围与延迟模式。</summary>
        /// <param name="vegetation">待校验植被配置。</param>
        private static void ValidateVegetation(VegetationConfig vegetation)
        {
            RequireRange(vegetation.TreeDeleteProb, 0.0, 0.99,
                "vegetation.tree_delete_prob");
            RequireRange(vegetation.BushDeleteProb, 0.0, 0.99,
                "vegetation.bush_delete_prob");
            RequireRange(vegetation.MossyRock2dProb, 0.0, 0.99,
                "vegetation.mossy_rock2d_prob");
            RequireRange(vegetation.MossyRock2eProb, 0.0, 0.99,
                "vegetation.mossy_rock2e_prob");
            RequireRange(vegetation.RocksSmallProb, 0.0, 0.99,
                "vegetation.rocks_small_prob");
            RequireRange(vegetation.RocksSmallSpreadProb, 0.0, 0.99,
                "vegetation.rocks_small_spread_prob");
            RequireChoice(vegetation.DelayMode, new string[] { "staggered", "fixed_v3" },
                "vegetation.delay_mode");
        }

        /// <summary>校验草地距离与密度范围。</summary>
        /// <param name="grass">待校验草地配置。</param>
        private static void ValidateGrass(GrassConfig grass)
        {
            RequireIntRange(grass.GrassDistance, 0, 3500, "grass.grass_distance");
            RequireRange(grass.DensityScale, 0.01, 1.0, "grass.density_scale");
        }

        /// <summary>校验安全装饰 LOD 缩放范围。</summary>
        /// <param name="lod">待校验 LOD 配置。</param>
        private static void ValidateLod(LodConfig lod)
        {
            RequireRange(lod.DecorDistanceScale, 0.25, 1.0, "lod.decor_distance_scale");
        }

        /// <summary>校验特效管理器计数与时长范围。</summary>
        /// <param name="fx">待校验特效管理器配置。</param>
        private static void ValidateFxManager(FxManagerConfig fx)
        {
            RequireIntRange(fx.TrackCountLimit, 20, 1000, "fx_manager.track_count_limit");
            RequireIntRange(fx.TrackTimeLimit, 3, 30, "fx_manager.track_time_limit");
        }

        /// <summary>校验模组名可安全用作 Windows 子目录名。</summary>
        /// <param name="name">模组目录名。</param>
        private static void ValidateModName(string name)
        {
            if (string.IsNullOrEmpty(name) || name == "." || name == "..")
            {
                throw new ConfigValidationException("meta.mod_name 不能为空");
            }
            if (name.IndexOf("..", StringComparison.Ordinal) >= 0
                || name.IndexOf('/') >= 0
                || name.IndexOf('\\') >= 0)
            {
                throw new ConfigValidationException("meta.mod_name 不能包含 ..、/ 或 \\");
            }
            for (int index = 0; index < name.Length; index++)
            {
                char current = name[index];
                if (current < 32 || current == '<' || current == '>'
                    || current == ':' || current == '"' || current == '|'
                    || current == '?' || current == '*')
                {
                    throw new ConfigValidationException(
                        "meta.mod_name 包含 Windows 不允许的字符");
                }
            }
            char last = name[name.Length - 1];
            if (last == ' ' || last == '.')
            {
                throw new ConfigValidationException("meta.mod_name 不能以空格或句点结尾");
            }
            int dot = name.IndexOf('.');
            string stem = (dot < 0 ? name : name.Substring(0, dot)).ToUpperInvariant();
            if (WindowsReservedNames.Contains(stem))
            {
                throw new ConfigValidationException(
                    "meta.mod_name 不能使用 Windows 保留名 " + stem);
            }
        }

        /// <summary>要求文本非空且不是纯空白。</summary>
        /// <param name="value">待检查文本。</param>
        /// <param name="path">字段路径，用于错误信息。</param>
        private static void RequireNonEmpty(string value, string path)
        {
            if (value == null || value.Trim().Length == 0)
            {
                throw new ConfigValidationException(path + " 不能为空");
            }
        }

        /// <summary>要求整数位于闭区间内。</summary>
        /// <param name="value">待检查整数。</param>
        /// <param name="minimum">允许的最小值。</param>
        /// <param name="maximum">允许的最大值。</param>
        /// <param name="path">字段路径，用于错误信息。</param>
        private static void RequireIntRange(int value, int minimum, int maximum, string path)
        {
            if (value < minimum || value > maximum)
            {
                throw new ConfigValidationException(
                    string.Format(
                        System.Globalization.CultureInfo.InvariantCulture,
                        "{0} 必须在 {1}..{2} 内，实际为 {3}", path, minimum, maximum, value));
            }
        }

        /// <summary>要求浮点数为有限值并位于闭区间内。</summary>
        /// <param name="value">待检查浮点数。</param>
        /// <param name="minimum">允许的最小值。</param>
        /// <param name="maximum">允许的最大值。</param>
        /// <param name="path">字段路径，用于错误信息。</param>
        private static void RequireRange(double value, double minimum, double maximum, string path)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)
                || value < minimum || value > maximum)
            {
                throw new ConfigValidationException(
                    string.Format(
                        System.Globalization.CultureInfo.InvariantCulture,
                        "{0} 必须在 {1}..{2} 内，实际为 {3}", path, minimum, maximum, value));
            }
        }

        /// <summary>要求字符串是给定枚举之一。</summary>
        /// <param name="value">待检查文本。</param>
        /// <param name="choices">允许的取值。</param>
        /// <param name="path">字段路径，用于错误信息。</param>
        private static void RequireChoice(string value, string[] choices, string path)
        {
            for (int index = 0; index < choices.Length; index++)
            {
                if (string.Equals(value, choices[index], StringComparison.Ordinal))
                {
                    return;
                }
            }
            throw new ConfigValidationException(
                path + " 必须是 " + string.Join("、", choices) + " 之一");
        }

        /// <summary>构造 Windows 设备保留名集合。</summary>
        /// <returns>包含 CON..NUL 与 COM1..LPT9 的集合。</returns>
        private static HashSet<string> BuildReservedNames()
        {
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            names.Add("CON");
            names.Add("PRN");
            names.Add("AUX");
            names.Add("NUL");
            for (int index = 1; index <= 9; index++)
            {
                names.Add("COM" + index.ToString(System.Globalization.CultureInfo.InvariantCulture));
                names.Add("LPT" + index.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            return names;
        }
    }
}
