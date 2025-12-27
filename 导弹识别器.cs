using Sandbox.Game.EntityComponents;
using Sandbox.ModAPI.Ingame;
using Sandbox.ModAPI.Interfaces;
using SpaceEngineers.Game.ModAPI.Ingame;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using VRage;
using VRage.Collections;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.GUI.TextPanel;
using VRage.Game.ModAPI.Ingame;
using VRage.Game.ModAPI.Ingame.Utilities;
using VRage.Game.ObjectBuilders.Definitions;
using VRageMath;

namespace IngameScript
{
    /// <summary>
    /// 导弹识别器 - 统一管理待发射和已发射导弹列表
    /// </summary>
    public class 导弹识别器
    {
        private 参数管理器 参数们;
        private IMyCubeGrid 网格;
        private IMyGridTerminalSystem GridTerminalSystem;

        // 待发射导弹列表（网格上识别到的，按名称升序排序）
        private List<IMyProgrammableBlock> 待发射列表;
        
        // 已发射导弹列表（"量子通讯"远程控制引用）
        private List<IMyProgrammableBlock> 已发射列表;

        /// <summary>
        /// 待发射导弹数量
        /// </summary>
        public int 待发射数量 { get { return 待发射列表.Count; } }

        /// <summary>
        /// 已发射导弹数量
        /// </summary>
        public int 已发射数量 { get { return 已发射列表.Count; } }

        /// <summary>
        /// 导弹识别器构造函数
        /// </summary>
        public 导弹识别器(参数管理器 参数们, IMyTerminalBlock 参考方块, IMyGridTerminalSystem GridTerminalSystem)
        {
            this.参数们 = 参数们;
            this.网格 = 参考方块.CubeGrid;
            this.GridTerminalSystem = GridTerminalSystem;
            this.待发射列表 = new List<IMyProgrammableBlock>();
            this.已发射列表 = new List<IMyProgrammableBlock>();
        }

        /// <summary>
        /// 识别网格中所有待发射导弹（已按名称升序排序）
        /// </summary>
        public void 识别导弹()
        {
            待发射列表.Clear();

            // 直接获取可编程方块类型，避免二次转换
            GridTerminalSystem.GetBlocksOfType(待发射列表, block => 
                block.CubeGrid == 网格 && block.CustomName.StartsWith(参数们.同类识别前缀));

            // 直接排序，无需额外转换
            待发射列表.Sort((a, b) => string.Compare(a.CustomName, b.CustomName, StringComparison.Ordinal));
        }

        /// <summary>
        /// 尝试发射下一枚导弹
        /// </summary>
        /// <param name="结果信息">输出发射结果信息</param>
        /// <returns>true表示发射成功，false表示失败或无导弹</returns>
        public bool 发射下一枚(out string 结果信息)
        {
            if (待发射列表.Count == 0)
            {
                结果信息 = "错误: 没有待发射的导弹";
                return false;
            }

            IMyProgrammableBlock 导弹脚本 = 待发射列表[0];

            if (!导弹脚本.Enabled)
            {
                结果信息 = $"✗ 导弹已禁用: {导弹脚本.CustomName}";
                待发射列表.RemoveAt(0);
                return false;
            }

            bool 成功 = 导弹脚本.TryRun("launch");
            if (成功)
            {
                结果信息 = $"✓ 发射成功: {导弹脚本.CustomName}";
                待发射列表.RemoveAt(0);
                已发射列表.Add(导弹脚本);
                return true;
            }
            else
            {
                结果信息 = $"✗ 发射失败: {导弹脚本.CustomName}";
                return false;
            }
        }

        /// <summary>
        /// 自毁所有已发射导弹并清空列表
        /// </summary>
        /// <param name="结果信息">输出自毁结果信息</param>
        /// <returns>成功发送自毁指令的数量</returns>
        public int 自毁所有已发射(StringBuilder 结果信息)
        {
            if (已发射列表.Count == 0)
            {
                结果信息.AppendLine("没有已发射的导弹需要自毁");
                return 0;
            }

            int 成功数 = 0;
            int 总数 = 已发射列表.Count;
            结果信息.AppendLine($"正在自毁 {总数} 枚已发射导弹...");

            // 从后向前遍历并逐个移除（无论成功与否都移除）
            for (int i = 已发射列表.Count - 1; i >= 0; i--)
            {
                IMyProgrammableBlock 导弹脚本 = 已发射列表[i];
                string 导弹名称 = 导弹脚本.CustomName;

                // 尝试发送自毁指令（条件自毁）
                try
                {
                    if (!导弹脚本.Closed && 导弹脚本.TryRun("detonate"))
                    {
                        成功数++;
                        结果信息.AppendLine($"  ✓ {导弹名称}");
                    }
                    else
                    {
                        结果信息.AppendLine($"  ✗ {导弹名称} (失败/保险未解除)");
                    }
                }
                catch
                {
                    结果信息.AppendLine($"  - {导弹名称} (已销毁)");
                }

                // 无论结果如何，都从列表移除
                已发射列表.RemoveAt(i);
            }

            结果信息.AppendLine($"自毁指令发送完成: {成功数}/{总数}");
            return 成功数;
        }
    }
}
