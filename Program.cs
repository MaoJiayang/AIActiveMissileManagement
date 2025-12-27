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
    public partial class Program : MyGridProgram
    {
        #region 状态管理

        private 参数管理器 参数们;
        private 导弹识别器 导弹识别器;
        private StringBuilder 显示信息;
        private int 更新计数器 = 0;

        #endregion

        #region 性能统计

        private double 总运行时间毫秒 = 0;
        private double 最大运行时间毫秒 = 0;
        private int 运行次数 = 0;
        private const int 性能统计重置间隔 = 600;

        #endregion

        #region 指令参数

        // 指令关键词定义
        private const string 发射指令 = "launch";
        private const string 自毁指令 = "detonate";
        private const string 初始化指令 = "init";

        #endregion

        public Program()
        {
            // 初始化参数管理器
            参数们 = new 参数管理器(Me);
            
            // 初始化导弹识别器
            导弹识别器 = new 导弹识别器(参数们, Me, GridTerminalSystem);
            
            // 初始化显示信息缓存
            显示信息 = new StringBuilder();
            
            // 设置更新频率为每tick执行
            Runtime.UpdateFrequency = UpdateFrequency.Update1;
        }

        // public void Save()
        // {
        //     // 保存参数配置到Me.CustomData
        //     Me.CustomData = 参数们.生成配置字符串();
        // }

        public void Main(string argument, UpdateType updateSource)
        {
            更新计数器++;
            显示信息.Clear();

            // 显示标题信息
            显示信息.AppendLine($"导弹管理系统 - 版本: {参数们.版本号}");
            显示信息.AppendLine($"同类识别前缀: {参数们.同类识别前缀}");
            显示信息.AppendLine("===========================");

            // 定期重新识别导弹（每100帧识别一次，或接收到初始化指令）
            if (更新计数器 % 100 == 0 || argument == 初始化指令)
            {
                导弹识别器.识别导弹();
                显示信息.AppendLine($"待发射导弹: {导弹识别器.待发射数量}");
            }
            else
            {
                显示信息.AppendLine($"待发射导弹: {导弹识别器.待发射数量}");
            }

            显示信息.AppendLine($"已发射导弹: {导弹识别器.已发射数量}");
            显示信息.AppendLine();

            // 处理指令
            if (!string.IsNullOrWhiteSpace(argument))
            {
                处理指令(argument);
            }
            else
            {
                显示信息.AppendLine("等待指令...");
            }

            显示信息.AppendLine("===========================");
            显示信息.AppendLine("可用指令:");
            显示信息.AppendLine($"  {发射指令} - 发射下一枚待发射导弹");
            显示信息.AppendLine($"  {自毁指令} - 自毁所有已发射导弹");
            显示信息.AppendLine($"  {初始化指令} - 重新识别导弹");

            // 更新并显示性能统计
            更新性能统计();

            Echo(显示信息.ToString());
        }

        #region 指令处理

        /// <summary>
        /// 处理传入的指令
        /// </summary>
        private void 处理指令(string argument)
        {
            string 主指令 = argument.Trim().ToLower();

            显示信息.AppendLine($"接收指令: {argument}");
            显示信息.AppendLine();

            if (主指令 == 发射指令)
            {
                string 结果信息;
                导弹识别器.发射下一枚(out 结果信息);
                显示信息.AppendLine(结果信息);
                显示信息.AppendLine($"剩余待发射: {导弹识别器.待发射数量}");
            }
            else if (主指令 == 自毁指令)
            {
                导弹识别器.自毁所有已发射(显示信息);
            }
            else if (主指令 == 初始化指令)
            {
                显示信息.AppendLine("重新识别导弹...");
                导弹识别器.识别导弹();
                显示信息.AppendLine($"待发射导弹: {导弹识别器.待发射数量}");
            }
            else
            {
                显示信息.AppendLine($"错误: 未知的指令 '{主指令}'");
            }
        }

        #endregion

        #region 性能统计

        /// <summary>
        /// 更新并显示性能统计信息
        /// </summary>
        private void 更新性能统计()
        {
            double 上次运行时间毫秒 = Runtime.LastRunTimeMs;

            总运行时间毫秒 += 上次运行时间毫秒;
            运行次数 = (运行次数 + 1) % int.MaxValue;

            if (运行次数 % 性能统计重置间隔 == 0)
            {
                总运行时间毫秒 = 0;
                运行次数 = 0;
                最大运行时间毫秒 = 0;
            }

            if (上次运行时间毫秒 > 最大运行时间毫秒)
                最大运行时间毫秒 = 上次运行时间毫秒;

            double 平均运行时间毫秒 = 运行次数 > 0 ? 总运行时间毫秒 / 运行次数 : 0;

            显示信息.AppendLine("===========================");
            显示信息.AppendLine("性能统计:");
            显示信息.AppendLine($"  平均: {平均运行时间毫秒:F3} ms");
            显示信息.AppendLine($"  最大: {最大运行时间毫秒:F3} ms");
            显示信息.AppendLine($"  指令: {Runtime.CurrentInstructionCount}/{Runtime.MaxInstructionCount}");
        }

        #endregion
    }
}
