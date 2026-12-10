#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;
using NewLife;
using NewLife.Data;
using XCode;
using XCode.Cache;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace Stardust.Data.Deployment;

/// <summary>NuGet包。内网NuGet源的包索引，管理员在后台上传nupkg后自动解析包名、版本与依赖，StarServer据此提供V3协议服务</summary>
[Serializable]
[DataObject]
[Description("NuGet包。内网NuGet源的包索引，管理员在后台上传nupkg后自动解析包名、版本与依赖，StarServer据此提供V3协议服务")]
[BindIndex("IU_NuGetPackage_PackageId_Version", true, "PackageId,Version")]
[BindIndex("IX_NuGetPackage_UpdateTime", false, "UpdateTime")]
[BindTable("NuGetPackage", Description = "NuGet包。内网NuGet源的包索引，管理员在后台上传nupkg后自动解析包名、版本与依赖，StarServer据此提供V3协议服务", ConnName = "Stardust", DbType = DatabaseType.None)]
public partial class NuGetPackage
{
    #region 属性
    private Int32 _Id;
    /// <summary>编号</summary>
    [DisplayName("编号")]
    [Description("编号")]
    [DataObjectField(true, true, false, 0)]
    [BindColumn("Id", "编号", "")]
    public Int32 Id { get => _Id; set { if (OnPropertyChanging("Id", value)) { _Id = value; OnPropertyChanged("Id"); } } }

    private Int32 _ProjectId;
    /// <summary>项目。资源归属的团队</summary>
    [DisplayName("项目")]
    [Description("项目。资源归属的团队")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("ProjectId", "项目。资源归属的团队", "")]
    public Int32 ProjectId { get => _ProjectId; set { if (OnPropertyChanging("ProjectId", value)) { _ProjectId = value; OnPropertyChanged("ProjectId"); } } }

    private String _PackageId;
    /// <summary>包名。NuGet包标识，大小写不敏感，对应nuspec的id</summary>
    [DisplayName("包名")]
    [Description("包名。NuGet包标识，大小写不敏感，对应nuspec的id")]
    [DataObjectField(false, false, false, 100)]
    [BindColumn("PackageId", "包名。NuGet包标识，大小写不敏感，对应nuspec的id", "", Master = true)]
    public String PackageId { get => _PackageId; set { if (OnPropertyChanging("PackageId", value)) { _PackageId = value; OnPropertyChanged("PackageId"); } } }

    private String _Version;
    /// <summary>版本。SemVer版本号，对应nuspec的version</summary>
    [DisplayName("版本")]
    [Description("版本。SemVer版本号，对应nuspec的version")]
    [DataObjectField(false, false, false, 50)]
    [BindColumn("Version", "版本。SemVer版本号，对应nuspec的version", "")]
    public String Version { get => _Version; set { if (OnPropertyChanging("Version", value)) { _Version = value; OnPropertyChanged("Version"); } } }

    private String _Title;
    /// <summary>标题。包显示名</summary>
    [DisplayName("标题")]
    [Description("标题。包显示名")]
    [DataObjectField(false, false, true, 200)]
    [BindColumn("Title", "标题。包显示名", "")]
    public String Title { get => _Title; set { if (OnPropertyChanging("Title", value)) { _Title = value; OnPropertyChanged("Title"); } } }

    private String _Description;
    /// <summary>描述。包功能说明</summary>
    [DisplayName("描述")]
    [Description("描述。包功能说明")]
    [DataObjectField(false, false, true, 1000)]
    [BindColumn("Description", "描述。包功能说明", "")]
    public String Description { get => _Description; set { if (OnPropertyChanging("Description", value)) { _Description = value; OnPropertyChanged("Description"); } } }

    private String _Authors;
    /// <summary>作者</summary>
    [DisplayName("作者")]
    [Description("作者")]
    [DataObjectField(false, false, true, 200)]
    [BindColumn("Authors", "作者", "")]
    public String Authors { get => _Authors; set { if (OnPropertyChanging("Authors", value)) { _Authors = value; OnPropertyChanged("Authors"); } } }

    private String _Tags;
    /// <summary>标签。逗号分隔的关键字，用于搜索</summary>
    [DisplayName("标签")]
    [Description("标签。逗号分隔的关键字，用于搜索")]
    [DataObjectField(false, false, true, 500)]
    [BindColumn("Tags", "标签。逗号分隔的关键字，用于搜索", "")]
    public String Tags { get => _Tags; set { if (OnPropertyChanging("Tags", value)) { _Tags = value; OnPropertyChanged("Tags"); } } }

    private String _Dependencies;
    /// <summary>依赖。JSON数组，记录目标框架及依赖包</summary>
    [DisplayName("依赖")]
    [Description("依赖。JSON数组，记录目标框架及依赖包")]
    [DataObjectField(false, false, true, -1)]
    [BindColumn("Dependencies", "依赖。JSON数组，记录目标框架及依赖包", "")]
    public String Dependencies { get => _Dependencies; set { if (OnPropertyChanging("Dependencies", value)) { _Dependencies = value; OnPropertyChanged("Dependencies"); } } }

    private String _TargetFrameworks;
    /// <summary>目标框架。逗号分隔，取自依赖分组与lib目录</summary>
    [DisplayName("目标框架")]
    [Description("目标框架。逗号分隔，取自依赖分组与lib目录")]
    [DataObjectField(false, false, true, 200)]
    [BindColumn("TargetFrameworks", "目标框架。逗号分隔，取自依赖分组与lib目录", "")]
    public String TargetFrameworks { get => _TargetFrameworks; set { if (OnPropertyChanging("TargetFrameworks", value)) { _TargetFrameworks = value; OnPropertyChanged("TargetFrameworks"); } } }

    private Int64 _Size;
    /// <summary>大小。nupkg文件字节数</summary>
    [DisplayName("大小")]
    [Description("大小。nupkg文件字节数")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("Size", "大小。nupkg文件字节数", "", ItemType = "GMK")]
    public Int64 Size { get => _Size; set { if (OnPropertyChanging("Size", value)) { _Size = value; OnPropertyChanged("Size"); } } }

    private String _Hash;
    /// <summary>哈希。MD5散列，避免下载的文件有缺失</summary>
    [DisplayName("哈希")]
    [Description("哈希。MD5散列，避免下载的文件有缺失")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("Hash", "哈希。MD5散列，避免下载的文件有缺失", "")]
    public String Hash { get => _Hash; set { if (OnPropertyChanging("Hash", value)) { _Hash = value; OnPropertyChanged("Hash"); } } }

    private String _Source;
    /// <summary>文件地址。nupkg下载地址，如/cube/file?id=123.nupkg</summary>
    [DisplayName("文件地址")]
    [Description("文件地址。nupkg下载地址，如/cube/file?id=123.nupkg")]
    [DataObjectField(false, false, true, 200)]
    [BindColumn("Source", "文件地址。nupkg下载地址，如/cube/file?id=123.nupkg", "", ItemType = "file")]
    public String Source { get => _Source; set { if (OnPropertyChanging("Source", value)) { _Source = value; OnPropertyChanged("Source"); } } }

    private Int32 _Downloads;
    /// <summary>下载次数</summary>
    [DisplayName("下载次数")]
    [Description("下载次数")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("Downloads", "下载次数", "")]
    public Int32 Downloads { get => _Downloads; set { if (OnPropertyChanging("Downloads", value)) { _Downloads = value; OnPropertyChanged("Downloads"); } } }

    private DateTime _LastDownload;
    /// <summary>最后下载。最后一次下载的时间</summary>
    [DisplayName("最后下载")]
    [Description("最后下载。最后一次下载的时间")]
    [DataObjectField(false, false, true, 0)]
    [BindColumn("LastDownload", "最后下载。最后一次下载的时间", "")]
    public DateTime LastDownload { get => _LastDownload; set { if (OnPropertyChanging("LastDownload", value)) { _LastDownload = value; OnPropertyChanged("LastDownload"); } } }

    private Boolean _Enable;
    /// <summary>启用。停用后不再出现在版本列表与搜索中</summary>
    [DisplayName("启用")]
    [Description("启用。停用后不再出现在版本列表与搜索中")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("Enable", "启用。停用后不再出现在版本列表与搜索中", "")]
    public Boolean Enable { get => _Enable; set { if (OnPropertyChanging("Enable", value)) { _Enable = value; OnPropertyChanged("Enable"); } } }

    private String _TraceId;
    /// <summary>追踪。链路追踪，用于APM性能追踪定位，还原该事件的调用链</summary>
    [Category("扩展")]
    [DisplayName("追踪")]
    [Description("追踪。链路追踪，用于APM性能追踪定位，还原该事件的调用链")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("TraceId", "追踪。链路追踪，用于APM性能追踪定位，还原该事件的调用链", "")]
    public String TraceId { get => _TraceId; set { if (OnPropertyChanging("TraceId", value)) { _TraceId = value; OnPropertyChanged("TraceId"); } } }

    private Int32 _CreateUserId;
    /// <summary>创建者</summary>
    [Category("扩展")]
    [DisplayName("创建者")]
    [Description("创建者")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("CreateUserId", "创建者", "")]
    public Int32 CreateUserId { get => _CreateUserId; set { if (OnPropertyChanging("CreateUserId", value)) { _CreateUserId = value; OnPropertyChanged("CreateUserId"); } } }

    private DateTime _CreateTime;
    /// <summary>创建时间</summary>
    [Category("扩展")]
    [DisplayName("创建时间")]
    [Description("创建时间")]
    [DataObjectField(false, false, true, 0)]
    [BindColumn("CreateTime", "创建时间", "")]
    public DateTime CreateTime { get => _CreateTime; set { if (OnPropertyChanging("CreateTime", value)) { _CreateTime = value; OnPropertyChanged("CreateTime"); } } }

    private String _CreateIP;
    /// <summary>创建地址</summary>
    [Category("扩展")]
    [DisplayName("创建地址")]
    [Description("创建地址")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("CreateIP", "创建地址", "")]
    public String CreateIP { get => _CreateIP; set { if (OnPropertyChanging("CreateIP", value)) { _CreateIP = value; OnPropertyChanged("CreateIP"); } } }

    private Int32 _UpdateUserId;
    /// <summary>更新者</summary>
    [Category("扩展")]
    [DisplayName("更新者")]
    [Description("更新者")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("UpdateUserId", "更新者", "")]
    public Int32 UpdateUserId { get => _UpdateUserId; set { if (OnPropertyChanging("UpdateUserId", value)) { _UpdateUserId = value; OnPropertyChanged("UpdateUserId"); } } }

    private DateTime _UpdateTime;
    /// <summary>更新时间</summary>
    [Category("扩展")]
    [DisplayName("更新时间")]
    [Description("更新时间")]
    [DataObjectField(false, false, true, 0)]
    [BindColumn("UpdateTime", "更新时间", "")]
    public DateTime UpdateTime { get => _UpdateTime; set { if (OnPropertyChanging("UpdateTime", value)) { _UpdateTime = value; OnPropertyChanged("UpdateTime"); } } }

    private String _UpdateIP;
    /// <summary>更新地址</summary>
    [Category("扩展")]
    [DisplayName("更新地址")]
    [Description("更新地址")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("UpdateIP", "更新地址", "")]
    public String UpdateIP { get => _UpdateIP; set { if (OnPropertyChanging("UpdateIP", value)) { _UpdateIP = value; OnPropertyChanged("UpdateIP"); } } }

    private String _Remark;
    /// <summary>备注</summary>
    [Category("扩展")]
    [DisplayName("备注")]
    [Description("备注")]
    [DataObjectField(false, false, true, 500)]
    [BindColumn("Remark", "备注", "")]
    public String Remark { get => _Remark; set { if (OnPropertyChanging("Remark", value)) { _Remark = value; OnPropertyChanged("Remark"); } } }
    #endregion

    #region 获取/设置 字段值
    /// <summary>获取/设置 字段值</summary>
    /// <param name="name">字段名</param>
    /// <returns></returns>
    public override Object this[String name]
    {
        get => name switch
        {
            "Id" => _Id,
            "ProjectId" => _ProjectId,
            "PackageId" => _PackageId,
            "Version" => _Version,
            "Title" => _Title,
            "Description" => _Description,
            "Authors" => _Authors,
            "Tags" => _Tags,
            "Dependencies" => _Dependencies,
            "TargetFrameworks" => _TargetFrameworks,
            "Size" => _Size,
            "Hash" => _Hash,
            "Source" => _Source,
            "Downloads" => _Downloads,
            "LastDownload" => _LastDownload,
            "Enable" => _Enable,
            "TraceId" => _TraceId,
            "CreateUserId" => _CreateUserId,
            "CreateTime" => _CreateTime,
            "CreateIP" => _CreateIP,
            "UpdateUserId" => _UpdateUserId,
            "UpdateTime" => _UpdateTime,
            "UpdateIP" => _UpdateIP,
            "Remark" => _Remark,
            _ => base[name]
        };
        set
        {
            switch (name)
            {
                case "Id": _Id = value.ToInt(); break;
                case "ProjectId": _ProjectId = value.ToInt(); break;
                case "PackageId": _PackageId = value?.ToString() ?? ""; break;
                case "Version": _Version = value?.ToString() ?? ""; break;
                case "Title": _Title = value?.ToString() ?? ""; break;
                case "Description": _Description = value?.ToString() ?? ""; break;
                case "Authors": _Authors = value?.ToString() ?? ""; break;
                case "Tags": _Tags = value?.ToString() ?? ""; break;
                case "Dependencies": _Dependencies = value?.ToString() ?? ""; break;
                case "TargetFrameworks": _TargetFrameworks = value?.ToString() ?? ""; break;
                case "Size": _Size = value.ToLong(); break;
                case "Hash": _Hash = value?.ToString() ?? ""; break;
                case "Source": _Source = value?.ToString() ?? ""; break;
                case "Downloads": _Downloads = value.ToInt(); break;
                case "LastDownload": _LastDownload = value.ToDateTime(); break;
                case "Enable": _Enable = value.ToBoolean(); break;
                case "TraceId": _TraceId = value?.ToString() ?? ""; break;
                case "CreateUserId": _CreateUserId = value.ToInt(); break;
                case "CreateTime": _CreateTime = value.ToDateTime(); break;
                case "CreateIP": _CreateIP = value?.ToString() ?? ""; break;
                case "UpdateUserId": _UpdateUserId = value.ToInt(); break;
                case "UpdateTime": _UpdateTime = value.ToDateTime(); break;
                case "UpdateIP": _UpdateIP = value?.ToString() ?? ""; break;
                case "Remark": _Remark = value?.ToString() ?? ""; break;
                default: base[name] = value; break;
            }
        }
    }
    #endregion

    #region 关联映射
    /// <summary>项目</summary>
    [XmlIgnore, IgnoreDataMember, ScriptIgnore]
    public Stardust.Data.Platform.GalaxyProject Project => Extends.Get(nameof(Project), k => Stardust.Data.Platform.GalaxyProject.FindById(ProjectId));

    /// <summary>项目</summary>
    [Map(nameof(ProjectId), typeof(Stardust.Data.Platform.GalaxyProject), "Id")]
    public String ProjectName => Project?.Name;

    #endregion

    #region 扩展查询
    /// <summary>根据编号查找</summary>
    /// <param name="id">编号</param>
    /// <returns>实体对象</returns>
    public static NuGetPackage FindById(Int32 id)
    {
        if (id < 0) return null;

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.Find(e => e.Id == id);

        // 单对象缓存
        return Meta.SingleCache[id];

        //return Find(_.Id == id);
    }

    /// <summary>根据包名、版本查找</summary>
    /// <param name="packageId">包名</param>
    /// <param name="version">版本</param>
    /// <returns>实体对象</returns>
    public static NuGetPackage FindByPackageIdAndVersion(String packageId, String version)
    {
        if (packageId.IsNullOrEmpty()) return null;
        if (version.IsNullOrEmpty()) return null;

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.Find(e => e.PackageId.EqualIgnoreCase(packageId) && e.Version.EqualIgnoreCase(version));

        return Find(_.PackageId == packageId & _.Version == version);
    }

    /// <summary>根据包名查找</summary>
    /// <param name="packageId">包名</param>
    /// <returns>实体列表</returns>
    public static IList<NuGetPackage> FindAllByPackageId(String packageId)
    {
        if (packageId.IsNullOrEmpty()) return [];

        // 实体缓存
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.FindAll(e => e.PackageId.EqualIgnoreCase(packageId));

        return FindAll(_.PackageId == packageId);
    }
    #endregion

    #region 字段名
    /// <summary>取得NuGet包字段信息的快捷方式</summary>
    public partial class _
    {
        /// <summary>编号</summary>
        public static readonly Field Id = FindByName("Id");

        /// <summary>项目。资源归属的团队</summary>
        public static readonly Field ProjectId = FindByName("ProjectId");

        /// <summary>包名。NuGet包标识，大小写不敏感，对应nuspec的id</summary>
        public static readonly Field PackageId = FindByName("PackageId");

        /// <summary>版本。SemVer版本号，对应nuspec的version</summary>
        public static readonly Field Version = FindByName("Version");

        /// <summary>标题。包显示名</summary>
        public static readonly Field Title = FindByName("Title");

        /// <summary>描述。包功能说明</summary>
        public static readonly Field Description = FindByName("Description");

        /// <summary>作者</summary>
        public static readonly Field Authors = FindByName("Authors");

        /// <summary>标签。逗号分隔的关键字，用于搜索</summary>
        public static readonly Field Tags = FindByName("Tags");

        /// <summary>依赖。JSON数组，记录目标框架及依赖包</summary>
        public static readonly Field Dependencies = FindByName("Dependencies");

        /// <summary>目标框架。逗号分隔，取自依赖分组与lib目录</summary>
        public static readonly Field TargetFrameworks = FindByName("TargetFrameworks");

        /// <summary>大小。nupkg文件字节数</summary>
        public static readonly Field Size = FindByName("Size");

        /// <summary>哈希。MD5散列，避免下载的文件有缺失</summary>
        public static readonly Field Hash = FindByName("Hash");

        /// <summary>文件地址。nupkg下载地址，如/cube/file?id=123.nupkg</summary>
        public static readonly Field Source = FindByName("Source");

        /// <summary>下载次数</summary>
        public static readonly Field Downloads = FindByName("Downloads");

        /// <summary>最后下载。最后一次下载的时间</summary>
        public static readonly Field LastDownload = FindByName("LastDownload");

        /// <summary>启用。停用后不再出现在版本列表与搜索中</summary>
        public static readonly Field Enable = FindByName("Enable");

        /// <summary>追踪。链路追踪，用于APM性能追踪定位，还原该事件的调用链</summary>
        public static readonly Field TraceId = FindByName("TraceId");

        /// <summary>创建者</summary>
        public static readonly Field CreateUserId = FindByName("CreateUserId");

        /// <summary>创建时间</summary>
        public static readonly Field CreateTime = FindByName("CreateTime");

        /// <summary>创建地址</summary>
        public static readonly Field CreateIP = FindByName("CreateIP");

        /// <summary>更新者</summary>
        public static readonly Field UpdateUserId = FindByName("UpdateUserId");

        /// <summary>更新时间</summary>
        public static readonly Field UpdateTime = FindByName("UpdateTime");

        /// <summary>更新地址</summary>
        public static readonly Field UpdateIP = FindByName("UpdateIP");

        /// <summary>备注</summary>
        public static readonly Field Remark = FindByName("Remark");

        static Field FindByName(String name) => Meta.Table.FindByName(name);
    }

    /// <summary>取得NuGet包字段名称的快捷方式</summary>
    public partial class __
    {
        /// <summary>编号</summary>
        public const String Id = "Id";

        /// <summary>项目。资源归属的团队</summary>
        public const String ProjectId = "ProjectId";

        /// <summary>包名。NuGet包标识，大小写不敏感，对应nuspec的id</summary>
        public const String PackageId = "PackageId";

        /// <summary>版本。SemVer版本号，对应nuspec的version</summary>
        public const String Version = "Version";

        /// <summary>标题。包显示名</summary>
        public const String Title = "Title";

        /// <summary>描述。包功能说明</summary>
        public const String Description = "Description";

        /// <summary>作者</summary>
        public const String Authors = "Authors";

        /// <summary>标签。逗号分隔的关键字，用于搜索</summary>
        public const String Tags = "Tags";

        /// <summary>依赖。JSON数组，记录目标框架及依赖包</summary>
        public const String Dependencies = "Dependencies";

        /// <summary>目标框架。逗号分隔，取自依赖分组与lib目录</summary>
        public const String TargetFrameworks = "TargetFrameworks";

        /// <summary>大小。nupkg文件字节数</summary>
        public const String Size = "Size";

        /// <summary>哈希。MD5散列，避免下载的文件有缺失</summary>
        public const String Hash = "Hash";

        /// <summary>文件地址。nupkg下载地址，如/cube/file?id=123.nupkg</summary>
        public const String Source = "Source";

        /// <summary>下载次数</summary>
        public const String Downloads = "Downloads";

        /// <summary>最后下载。最后一次下载的时间</summary>
        public const String LastDownload = "LastDownload";

        /// <summary>启用。停用后不再出现在版本列表与搜索中</summary>
        public const String Enable = "Enable";

        /// <summary>追踪。链路追踪，用于APM性能追踪定位，还原该事件的调用链</summary>
        public const String TraceId = "TraceId";

        /// <summary>创建者</summary>
        public const String CreateUserId = "CreateUserId";

        /// <summary>创建时间</summary>
        public const String CreateTime = "CreateTime";

        /// <summary>创建地址</summary>
        public const String CreateIP = "CreateIP";

        /// <summary>更新者</summary>
        public const String UpdateUserId = "UpdateUserId";

        /// <summary>更新时间</summary>
        public const String UpdateTime = "UpdateTime";

        /// <summary>更新地址</summary>
        public const String UpdateIP = "UpdateIP";

        /// <summary>备注</summary>
        public const String Remark = "Remark";
    }
    #endregion
}
