using System;
using System.Collections.Generic;
using Stardust.Models;

namespace Stardust.Data.Nodes;

/// <summary>框架推荐。按节点环境仅保留最新且兼容的运行时与 SDK</summary>
public class FrameworkRecommendation
{
    /// <summary>推荐运行时安装包</summary>
    public DotNetPackage Runtime { get; set; }

    /// <summary>推荐 SDK 安装包</summary>
    public DotNetPackage Sdk { get; set; }

    /// <summary>运行时安装类型。如 aspnet/desktop/host/runtime</summary>
    public String RuntimeKind { get; set; }

    /// <summary>节点当前运行时版本集合，按版本从高到低</summary>
    public IList<Version> CurrentRuntimeVersions { get; set; } = [];

    /// <summary>节点当前最高运行时版本</summary>
    public Version CurrentRuntimeVersion { get; set; }

    /// <summary>推荐运行时版本</summary>
    public Version RuntimeVersion { get; set; }

    /// <summary>推荐 SDK 版本</summary>
    public Version SdkVersion { get; set; }

    /// <summary>是否建议安装或升级运行时</summary>
    public Boolean RuntimeUpdateAvailable { get; set; }

    /// <summary>无可用兼容运行时安装包时的原因</summary>
    public String RuntimeReason { get; set; }

    /// <summary>无可用兼容 SDK 安装包时的原因</summary>
    public String SdkReason { get; set; }

    /// <summary>节点操作系统分类</summary>
    public OSKind OperatingSystem { get; set; }

    /// <summary>节点 CPU 指令集</summary>
    public CpuArch Architecture { get; set; }
}
