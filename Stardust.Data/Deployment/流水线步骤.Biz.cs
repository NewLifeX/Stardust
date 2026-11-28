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
using Stardust.Models;
using XCode;
using XCode.Cache;
using XCode.Configuration;
using XCode.DataAccessLayer;
using XCode.Membership;
using XCode.Shards;

namespace Stardust.Data.Deployment;

public partial class AppPipelineStep : Entity<AppPipelineStep>
{
    #region 对象操作
    // 控制最大缓存数量，Find/FindAll查询方法在表行数小于该值时走实体缓存
    private static Int32 MaxCacheCount = 1000;

    static AppPipelineStep()
    {
        // 累加字段，生成 Update xx Set Count=Count+1234 Where xxx
        //var df = Meta.Factory.AdditionalFields;
        //df.Add(nameof(RunId));

        // 拦截器 UserFilter、TimeFilter、IPFilter
        Meta.Filters.Add<TimeFilter>();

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
        //if (method == DataMethod.Insert && !Dirtys[nameof(CreateTime)]) CreateTime = DateTime.Now;

        return true;
    }

    ///// <summary>首次连接数据库时初始化数据，仅用于实体类重载，用户不应该调用该方法</summary>
    //[EditorBrowsable(EditorBrowsableState.Never)]
    //protected override void InitData()
    //{
    //    // InitData一般用于当数据表没有数据时添加一些默认数据，该实体类的任何第一次数据库操作都会触发该方法，默认异步调用
    //    if (Meta.Session.Count > 0) return;

    //    if (XTrace.Debug) XTrace.WriteLine("开始初始化AppPipelineStep[流水线步骤]数据……");

    //    var entity = new AppPipelineStep();
    //    entity.RunId = 0;
    //    entity.StepType = "abc";
    //    entity.StepIndex = 0;
    //    entity.NodeId = 0;
    //    entity.Status = "abc";
    //    entity.Message = "abc";
    //    entity.StartedTime = DateTime.Now;
    //    entity.FinishedTime = DateTime.Now;
    //    entity.Insert();

    //    if (XTrace.Debug) XTrace.WriteLine("完成初始化AppPipelineStep[流水线步骤]数据！");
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

    #region 工具
    /// <summary>截断超长消息：只保留尾部内容（异常输出越靠后越有价值），并在截断处加省略号，
    /// 防止超出数据库列宽导致写入报“String or binary data would be truncated”</summary>
    /// <param name="message">原始消息</param>
    /// <param name="maxLength">保留的最大长度，默认1900（Message 列宽2000，留出余量）；写入 Remark 等短列时由调用方指定</param>
    /// <returns>截断后的消息；输入为 null/空时返回空字符串</returns>
    public static String CutMessage(String message, Int32 maxLength = 1900)
    {
        if (message.IsNullOrEmpty()) return "";
        if (message.Length <= maxLength) return message;

        // 掐头去尾：含省略号在内共保留 maxLength 个字符，构建日志尾部（真正的失败原因）优先保留
        return "…" + message.Substring(message.Length - maxLength + 1);
    }
    #endregion

    #region 扩展属性
    #endregion

    #region 高级查询

    // Select Count(Id) as Id,Category From AppPipelineStep Where CreateTime>'2020-01-24 00:00:00' Group By Category Order By Id Desc limit 20
    //static readonly FieldCache<AppPipelineStep> _CategoryCache = new(nameof(Category))
    //{
    //Where = _.CreateTime > DateTime.Today.AddDays(-30) & Expression.Empty
    //};

    ///// <summary>获取类别列表，字段缓存10分钟，分组统计数据最多的前20种，用于魔方前台下拉选择</summary>
    ///// <returns></returns>
    //public static IDictionary<String, String> GetCategoryList() => _CategoryCache.FindAllName();
    #endregion

    #region 业务操作
    /// <summary>根据运行查找</summary>
    public static IList<AppPipelineStep> FindAllByRunId(Int64 runId)
    {
        if (runId < 0) return [];
        if (Meta.Session.Count < MaxCacheCount) return Meta.Cache.FindAll(e => e.RunId == runId);
        return FindAll(_.RunId == runId);
    }

    /// <summary>命令过期或取消时联动失败对应步骤与运行。节点离线导致命令无人取走时，步骤不能一直停留在 Running。</summary>
    /// <param name="commandId">命令编号</param>
    /// <param name="message">失败原因</param>
    /// <returns>更新的步骤数</returns>
    public static Int32 FailByCommandId(Int32 commandId, String message)
    {
        if (commandId <= 0) return 0;

        var step = FindAllByCommandId(commandId).FirstOrDefault();
        if (step == null || step.Status != "Running") return 0;

        var rs = Update(
            [nameof(Status), nameof(FinishedTime), nameof(Message)],
            ["Failed", DateTime.Now, CutMessage(message)],
            [nameof(Id), nameof(Status)],
            [step.Id, "Running"]);
        if (rs == 0) return 0;

        var run = AppPipelineRun.FindById(step.RunId);
        if (run != null && run.Status is PipelineStatus.Pending or PipelineStatus.Building or PipelineStatus.Deploying)
        {
            run.Status = PipelineStatus.Failed;
            run.Remark = CutMessage(message, 480);
            if (run.BuildStartedTime != default && run.BuildFinishedTime == default) run.BuildFinishedTime = DateTime.Now;
            if (run.DeployStartedTime != default && run.DeployFinishedTime == default) run.DeployFinishedTime = DateTime.Now;
            run.Update();
        }

        return rs;
    }
    #endregion

    #region 扩展查询
    /// <summary>按运行、状态查找步骤</summary>
    /// <param name="runId">运行</param>
    /// <param name="status">状态</param>
    /// <returns>实体列表</returns>
    public static IList<AppPipelineStep> FindAllByRunIdAndStatus(Int32 runId, String status) => FindAll(_.RunId == runId & _.Status == status);

    /// <summary>按运行、步骤类型查找步骤</summary>
    /// <param name="runId">运行</param>
    /// <param name="stepType">步骤类型</param>
    /// <returns>实体列表</returns>
    public static IList<AppPipelineStep> FindAllByRunIdAndStepType(Int32 runId, String stepType) => FindAll(_.RunId == runId & _.StepType == stepType);
    #endregion

    #region 高级查询
    /// <summary>高级查询</summary>
    /// <param name="runId">运行</param>
    /// <param name="page">分页参数</param>
    /// <returns>实体列表</returns>
    public static IList<AppPipelineStep> Search(Int64 runId, PageParameter page)
    {
        var exp = new WhereExpression();

        if (runId >= 0) exp &= _.RunId == runId;

        return FindAll(exp, page);
    }
    #endregion
}
