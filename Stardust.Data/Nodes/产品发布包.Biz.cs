using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Script.Serialization;
using System.Xml.Serialization;
using NewLife;
using NewLife.Data;
using NewLife.Log;
using NewLife.Model;
using NewLife.Reflection;
using NewLife.Threading;
using NewLife.Web;
using XCode;
using XCode.Cache;
using XCode.Configuration;
using XCode.DataAccessLayer;
using XCode.Membership;
using XCode.Shards;

namespace Stardust.Data.Nodes;

public partial class ProductPackage : Entity<ProductPackage>
{
    #region 对象操作
    // 控制最大缓存数量，Find/FindAll查询方法在表行数小于该值时走实体缓存
    private static Int32 MaxCacheCount = 1000;

    static ProductPackage()
    {
        // 累加字段，生成 Update xx Set Count=Count+1234 Where xxx
        //var df = Meta.Factory.AdditionalFields;
        //df.Add(nameof(ReleaseId));

        // 拦截器 UserFilter、TimeFilter、IPFilter
        Meta.Filters.Add(new UserFilter { AllowEmpty = false });
        Meta.Filters.Add<TimeFilter>();
        Meta.Filters.Add(new IPFilter { AllowEmpty = false });

        // 实体缓存
        // var ec = Meta.Cache;
        // ec.Expire = 60;
    }

    /// <summary>验证并修补数据，返回验证结果，或者通过抛出异常的方式提示验证失败。</summary>
    /// <param name="method">添删改方法</param>
    public override Boolean Valid(DataMethod method)
    {
        //if (method == DataMethod.Delete) return true;
        // 如果没有脏数据，则不需要进行任何处理
        if (!HasDirty) return true;

        // 建议先调用基类方法，基类方法会做一些统一处理
        if (!base.Valid(method)) return false;

        // 在新插入数据或者修改了指定字段时进行修正

        // 处理当前已登录用户信息，可以由UserFilter拦截器代劳
        /*var user = ManageProvider.User;
        if (user != null)
        {
            if (method == DataMethod.Insert && !Dirtys[nameof(CreateUserID)]) CreateUserID = user.ID;
        }*/
        //if (method == DataMethod.Insert && !Dirtys[nameof(CreateTime)]) CreateTime = DateTime.Now;
        //if (method == DataMethod.Insert && !Dirtys[nameof(CreateIP)]) CreateIP = ManageProvider.UserHost;

        return true;
    }

    ///// <summary>首次连接数据库时初始化数据，仅用于实体类重载，用户不应该调用该方法</summary>
    //[EditorBrowsable(EditorBrowsableState.Never)]
    //protected override void InitData()
    //{
    //    // InitData一般用于当数据表没有数据时添加一些默认数据，该实体类的任何第一次数据库操作都会触发该方法，默认异步调用
    //    if (Meta.Session.Count > 0) return;

    //    if (XTrace.Debug) XTrace.WriteLine("开始初始化ProductPackage[产品发布包]数据……");

    //    var entity = new ProductPackage();
    //    entity.ReleaseId = 0;
    //    entity.TargetRuntime = "abc";
    //    entity.FileName = "abc";
    //    entity.Source = "abc";
    //    entity.Size = 0;
    //    entity.FileHash = "abc";
    //    entity.Preinstall = "abc";
    //    entity.Executor = "abc";
    //    entity.Insert();

    //    if (XTrace.Debug) XTrace.WriteLine("完成初始化ProductPackage[产品发布包]数据！");
    //}

    ///// <summary>已重载。基类先调用Valid(true)验证数据，然后在事务保护内调用OnInsert</summary>
    ///// <returns></returns>
    //public override Int32 Insert()
    //{
    //    return base.Insert();
    //}

    ///// <summary>已重载。在事务保护范围内处理业务，位于Valid之后</summary>
    ///// <returns></returns>
    //protected override Int32 OnDelete()
    //{
    //    return base.OnDelete();
    //}
    #endregion

    #region 扩展属性
    #endregion

    #region 高级查询

    // Select Count(Id) as Id,Category From ProductPackage Where CreateTime>'2020-01-24 00:00:00' Group By Category Order By Id Desc limit 20
    //static readonly FieldCache<ProductPackage> _CategoryCache = new(nameof(Category))
    //{
    //Where = _.CreateTime > DateTime.Today.AddDays(-30) & Expression.Empty
    //};

    ///// <summary>获取类别列表，字段缓存10分钟，分组统计数据最多的前20种，用于魔方前台下拉选择</summary>
    ///// <returns></returns>
    //public static IDictionary<String, String> GetCategoryList() => _CategoryCache.FindAllName();
    #endregion

    #region 业务操作
    /// <summary>统计发布版本的包数量</summary>
    /// <param name="releaseId">发布版本编号</param>
    /// <returns></returns>
    public static Int32 FindCountByReleaseId(Int32 releaseId)
    {
        if (releaseId <= 0) return 0;

        return (Int32)FindCount(_.ReleaseId == releaseId);
    }

    /// <summary>取得目标运行时的界面显示名称</summary>
    /// <param name="targetRuntime">内部匹配值。.NET 为主版本号，原生 Agent 为 go/rust/cpp，* 表示万能包</param>
    /// <param name="fileName">安装包文件名，可选。用于还原 .NET Framework 4.x 的精确版本</param>
    /// <returns>与发布中心一致的短名称，如 net4.5、net11.0</returns>
    public static String GetRuntimeDisplayName(String targetRuntime, String fileName = null)
    {
        if (targetRuntime.IsNullOrEmpty()) return "-";

        var code = targetRuntime.Trim();
        if (code == "*") return "Any";
        if (code.EqualIgnoreCase("go")) return "Go";
        if (code.EqualIgnoreCase("rust")) return "Rust";
        if (code.EqualIgnoreCase("cpp")) return "C++";

        if (code == "4")
        {
            var version = GetFrameworkVersion(fileName);
            return "net" + (version ?? "4.x");
        }
        if (code == "3") return "netcoreapp3.1";

        if (Int32.TryParse(code, out var major) && major > 0) return $"net{major}.0";

        return targetRuntime;
    }

    /// <summary>从 StarAgent 包名还原 .NET Framework 版本，如 staragent461.zip 对应 4.6.1</summary>
    /// <param name="fileName">安装包文件名</param>
    /// <returns>版本号；无法识别时返回 null</returns>
    private static String GetFrameworkVersion(String fileName)
    {
        if (fileName.IsNullOrEmpty()) return null;

        var path = fileName.Replace('\\', '/');
        var name = path[(path.LastIndexOf('/') + 1)..];
        if (!name.StartsWith("staragent", StringComparison.OrdinalIgnoreCase)) return null;

        var start = "staragent".Length;
        var end = start;
        while (end < name.Length && Char.IsDigit(name[end])) end++;
        if (end - start < 2 || name[start] != '4') return null;

        var sb = new StringBuilder("4");
        for (var i = start + 1; i < end; i++) sb.Append('.').Append(name[i]);

        return sb.ToString();
    }
    #endregion
}
