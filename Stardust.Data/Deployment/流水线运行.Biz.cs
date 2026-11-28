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

namespace Stardust.Data.Deployment;

public partial class AppPipelineRun : Entity<AppPipelineRun>
{
    #region 对象操作
    static AppPipelineRun()
    {
        // 累加字段，生成 Update xx Set Count=Count+1234 Where xxx
        //var df = Meta.Factory.AdditionalFields;
        //df.Add(nameof(PipelineId));

        // 拦截器 UserFilter、TimeFilter、IPFilter
        Meta.Filters.Add(new UserFilter { AllowEmpty = false });
        Meta.Filters.Add<TimeFilter>();
        Meta.Filters.Add(new IPFilter { AllowEmpty = false });
        Meta.Filters.Add<TraceFilter>();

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
            if (method == DataMethod.Insert && !Dirtys[nameof(CreateUserId)]) CreateUserId = user.ID;
            if (!Dirtys[nameof(UpdateUserId)]) UpdateUserId = user.ID;
        }*/
        //if (method == DataMethod.Insert && !Dirtys[nameof(CreateTime)]) CreateTime = DateTime.Now;
        //if (!Dirtys[nameof(UpdateTime)]) UpdateTime = DateTime.Now;
        //if (method == DataMethod.Insert && !Dirtys[nameof(CreateIP)]) CreateIP = ManageProvider.UserHost;
        //if (!Dirtys[nameof(UpdateIP)]) UpdateIP = ManageProvider.UserHost;

        return true;
    }

    ///// <summary>首次连接数据库时初始化数据，仅用于实体类重载，用户不应该调用该方法</summary>
    //[EditorBrowsable(EditorBrowsableState.Never)]
    //protected override void InitData()
    //{
    //    // InitData一般用于当数据表没有数据时添加一些默认数据，该实体类的任何第一次数据库操作都会触发该方法，默认异步调用
    //    if (Meta.Session.Count > 0) return;

    //    if (XTrace.Debug) XTrace.WriteLine("开始初始化AppPipelineRun[流水线运行]数据……");

    //    var entity = new AppPipelineRun();
    //    entity.Id = 0;
    //    entity.PipelineId = 0;
    //    entity.Status = 0;
    //    entity.TriggerSource = "abc";
    //    entity.CommitId = "abc";
    //    entity.CommitMessage = "abc";
    //    entity.CommitAuthor = "abc";
    //    entity.CommitTime = DateTime.Now;
    //    entity.Branch = "abc";
    //    entity.BuildNodeId = 0;
    //    entity.AppVersionId = 0;
    //    entity.BuildStartedTime = DateTime.Now;
    //    entity.BuildFinishedTime = DateTime.Now;
    //    entity.DeployStartedTime = DateTime.Now;
    //    entity.DeployFinishedTime = DateTime.Now;
    //    entity.Insert();

    //    if (XTrace.Debug) XTrace.WriteLine("完成初始化AppPipelineRun[流水线运行]数据！");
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

    // Select Count(Id) as Id,Category From AppPipelineRun Where CreateTime>'2020-01-24 00:00:00' Group By Category Order By Id Desc limit 20
    //static readonly FieldCache<AppPipelineRun> _CategoryCache = new(nameof(Category))
    //{
    //Where = _.CreateTime > DateTime.Today.AddDays(-30) & Expression.Empty
    //};

    ///// <summary>获取类别列表，字段缓存10分钟，分组统计数据最多的前20种，用于魔方前台下拉选择</summary>
    ///// <returns></returns>
    //public static IDictionary<String, String> GetCategoryList() => _CategoryCache.FindAllName();
    #endregion

    #region 业务操作
    #endregion

    #region 扩展查询
    /// <summary>统计流水线指定状态的任务数</summary>
    /// <param name="pipelineId">流水线</param>
    /// <param name="status">状态</param>
    /// <returns></returns>
    public static Int64 FindCountByPipelineIdAndStatus(Int32 pipelineId, Int32 status) => FindCount(_.PipelineId == pipelineId & _.Status == status);

    /// <summary>按状态查找任务</summary>
    /// <param name="status">状态</param>
    /// <param name="count">最大条数</param>
    /// <returns>实体列表</returns>
    public static IList<AppPipelineRun> FindAllByStatus(Int32 status, Int32 count) => FindAll(_.Status == status, _.Id.Asc(), null, 0, count);

    /// <summary>按流水线、状态查找任务</summary>
    /// <param name="pipelineId">流水线</param>
    /// <param name="status">状态</param>
    /// <returns>实体列表</returns>
    public static IList<AppPipelineRun> FindAllByPipelineIdAndStatus(Int32 pipelineId, Int32 status) => FindAll(_.PipelineId == pipelineId & _.Status == status);

    /// <summary>按流水线、多个状态查找任务</summary>
    /// <param name="pipelineId">流水线</param>
    /// <param name="status1">状态一</param>
    /// <param name="status2">状态二</param>
    /// <returns>实体列表</returns>
    public static IList<AppPipelineRun> FindAllByPipelineIdAndStatuses(Int32 pipelineId, Int32 status1, Int32 status2) => FindAll(_.PipelineId == pipelineId & (_.Status == status1 | _.Status == status2));

    /// <summary>判断流水线在指定时间之后是否已有该提交的任务</summary>
    /// <param name="pipelineId">流水线</param>
    /// <param name="commitId">提交号</param>
    /// <param name="since">起始时间</param>
    /// <returns>实体列表</returns>
    public static IList<AppPipelineRun> FindAllByPipelineIdAndCommitIdAfter(Int32 pipelineId, String commitId, DateTime since) => FindAll(_.PipelineId == pipelineId & _.CommitId == commitId & _.CreateTime >= since);
    #endregion
    #region 扩展查询
    /// <summary>查找流水线在指定时间之后的任务</summary>
    /// <param name="pipelineId">流水线</param>
    /// <param name="start">起始时间</param>
    /// <param name="count">最大条数</param>
    /// <returns>实体列表</returns>
    public static IList<AppPipelineRun> FindAllByPipelineIdAfter(Int32 pipelineId, DateTime start, Int32 count) => FindAll(_.PipelineId == pipelineId & _.CreateTime >= start, _.CreateTime.Desc(), null, 0, count);
    #endregion
    #region 高级查询
    /// <summary>高级查询</summary>
    /// <param name="pipelineId">流水线</param>
    /// <param name="status">状态</param>
    /// <param name="start">创建时间开始</param>
    /// <param name="end">创建时间结束</param>
    /// <param name="page">分页参数</param>
    /// <returns>实体列表</returns>
    public static IList<AppPipelineRun> Search(Int32 pipelineId, Int32 status, DateTime start, DateTime end, PageParameter page)
    {
        var exp = new WhereExpression();

        if (pipelineId >= 0) exp &= _.PipelineId == pipelineId;
        if (status >= 0) exp &= _.Status == status;
        exp &= _.CreateTime.Between(start, end);

        return FindAll(exp, page);
    }
    #endregion
}
