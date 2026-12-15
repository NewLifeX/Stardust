using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using NewLife;
using NewLife.Cube;
using NewLife.Cube.ViewModels;
using NewLife.Web;
using Stardust.Data.Deployment;
using XCode;
using Attachment = NewLife.Cube.Entity.Attachment;

namespace Stardust.Web.Areas.Deployment.Controllers;

/// <summary>NuGet包。管理内网NuGet源，上传nupkg时自动解析包名、版本与依赖，StarServer据此提供V3协议服务</summary>
[Menu(90, true, Icon = "fa-cube")]
[DisplayName("NuGet包")]
[DeploymentArea]
public class NuGetPackageController : ProjectScopedEntityController<NuGetPackage>
{
    static NuGetPackageController()
    {
        LogOnChange = true;

        ListFields.RemoveField("Dependencies", "TargetFrameworks", "Hash", "CreateIP", "UpdateIP");
        ListFields.RemoveCreateField().RemoveRemarkField();
    }

    /// <summary>高级搜索。按条件分页查询</summary>
    /// <param name="p">分页参数</param>
    /// <returns>实体列表</returns>
    protected override IEnumerable<NuGetPackage> Search(Pager p)
    {
        var version = p["version"];
        var projectId = p["projectId"].ToInt(-1);
        var enable = p["enable"]?.ToBoolean();

        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();

        return NuGetPackage.Search(version, projectId, enable, start, end, p["Q"], p);
    }

    /// <summary>表单字段。新增时只允许上传nupkg，其余元数据由解析得到</summary>
    /// <param name="kind">视图类型</param>
    /// <param name="model">模型</param>
    /// <returns>字段集合</returns>
    protected override FieldCollection OnGetFields(ViewKinds kind, Object model)
    {
        var fields = base.OnGetFields(kind, model);

        if (kind == ViewKinds.AddForm)
        {
            // 只保留包文件字段，包名、版本、依赖等均由上传的nupkg解析后回填
            foreach (var item in fields.ToArray())
            {
                if (!item.Name.EqualIgnoreCase("Source")) fields.RemoveField(item.Name);
            }
        }

        return fields;
    }

    /// <summary>上传文件后自动计算哈希和大小，并解析nupkg元数据</summary>
    /// <remarks>解析失败时删除刚写入的附件并抛出异常，避免留下孤立的包文件</remarks>
    /// <param name="entity">实体对象</param>
    /// <param name="file">上传文件</param>
    /// <param name="uploadPath">上传目录</param>
    /// <param name="fileName">文件名</param>
    /// <returns>附件。返回null阻止Cube用物理路径覆盖Source字段</returns>
    protected override async Task<Attachment> SaveFile(NuGetPackage entity, IFormFile file, String uploadPath, String fileName)
    {
        if (!file.FileName.EndsWith(".nupkg", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(L.T("Only .nupkg files are supported."));

        var att = await base.SaveFile(entity, file, uploadPath, fileName);
        if (att == null) return null;

        try
        {
            // 解析刚上传的nupkg
            var pkgFile = att.GetFilePath(uploadPath);
            var info = NuGetPackageHelper.Parse(pkgFile);

            // 同包名同版本已存在时拒绝重复上传
            var exist = NuGetPackage.FindByPackageIdAndVersion(info.Id, info.Version);
            if (exist != null && exist.Id != entity.Id)
                throw new InvalidOperationException(L.T("The package {0} {1} already exists.", info.Id, info.Version));

            entity.PackageId = info.Id;
            entity.Version = info.Version;
            entity.Title = info.Title;
            entity.Description = info.Description;
            entity.Authors = info.Authors;
            entity.Tags = info.Tags;
            entity.TargetFrameworks = info.TargetFrameworks;
            entity.Dependencies = NuGetPackageHelper.SerializeDependencies(info.Dependencies);
            entity.Hash = att.Hash;
            entity.Size = att.Size;
            entity.Source = $"/cube/file?id={att.Id}{att.Extension}";
        }
        catch
        {
            // 解析失败，清理刚写入的附件与文件
            try
            {
                var pkgFile = att.GetFilePath(uploadPath);
                if (!pkgFile.IsNullOrEmpty() && System.IO.File.Exists(pkgFile)) System.IO.File.Delete(pkgFile);
                att.Delete();
            }
            catch { }

            throw;
        }

        // 返回null阻止Cube用物理路径覆盖Source字段
        return null;
    }

    /// <summary>删除包时同步删除附件</summary>
    /// <param name="entity">实体对象</param>
    /// <returns>删除行数</returns>
    protected override Int32 OnDelete(NuGetPackage entity)
    {
        var attId = NuGetPackage.GetAttachmentId(entity.Source);
        var rs = base.OnDelete(entity);
        if (attId > 0) Stardust.Data.Platform.ProjectScopeRules.FilterVisible(Attachment.FindById(attId))?.Delete();

        return rs;
    }
}