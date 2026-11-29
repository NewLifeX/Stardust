using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NewLife;
using NewLife.Log;
using Stardust.Data.Monitors;
using Stardust.Data.Nodes;
using XCode.DataAccessLayer;
using XCode.Shards;

namespace Stardust.Data;

/// <summary>星尘数据助手</summary>
public static class StarDataHelper
{
    /// <summary>SQLite 单月分库容量告警阈值。超过后应评估迁移到 MySQL/PostgreSQL</summary>
    public const Int64 SqliteMonthWarnSize = 4L * 1024 * 1024 * 1024;

    /// <summary>预热数据库驱动工厂</summary>
    /// <remarks>
    /// XCode 12.3.2026.1128-beta0445 的 DbBase.GetFactory(false) 会把实例标记为已初始化，
    /// 能力探测先于驱动创建时，后续 Factory 访问会一直为空，MySQL 首次启动必现。
    /// 在读取任何数据库配置之前先创建一次工厂；升级到修复该问题的 XCode 后可删除本方法及调用。
    /// </remarks>
    public static void WarmUpFactories()
    {
        var conns = DAL.ConnStrs;
        if (conns == null) return;

        foreach (var item in conns.ToArray())
        {
            try
            {
                _ = DAL.Create(item.Key).Db.Factory;
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex);
            }
        }
    }

    /// <summary>检查 SQLite 分月库容量。只读取文件大小，不删除任何数据</summary>
    /// <param name="root">数据目录</param>
    /// <param name="warnSize">单文件告警阈值（字节）</param>
    /// <returns>超限时返回告警文本，正常返回空</returns>
    public static String CheckSqliteCapacity(String root, Int64 warnSize = SqliteMonthWarnSize)
    {
        if (root.IsNullOrEmpty()) return null;

        var di = root.AsDirectory();
        if (di == null || !di.Exists) return null;

        var max = 0L;
        var total = 0L;
        String biggest = null;
        foreach (var fi in di.GetFiles("StardustData_*.db"))
        {
            total += fi.Length;
            if (fi.Length > max)
            {
                max = fi.Length;
                biggest = fi.Name;
            }
        }
        if (biggest == null) return null;

        XTrace.WriteLine("SQLite month shard storage: {0} = {1:F2} GB, total = {2:F2} GB", biggest, max / 1024d / 1024 / 1024, total / 1024d / 1024 / 1024);

        if (max < warnSize) return null;

        return $"SQLite month shard [{biggest}] has grown to {max / 1024d / 1024 / 1024:F2} GB, above the {warnSize / 1024d / 1024 / 1024:F0} GB threshold; evaluate migrating StardustData to MySQL/PostgreSQL";
    }

    /// <summary>按 StardustData 连接串定位数据目录并检查容量</summary>
    /// <returns>超限时返回告警文本，正常或非 SQLite 返回空</returns>
    public static String CheckSqliteCapacity()
    {
        try
        {
            var dal = DAL.Create("StardustData");
            if (dal.DbType != DatabaseType.SQLite) return null;

            var builder = new ConnectionStringBuilder(dal.ConnStr);
            var dbfile = builder["Data Source"];
            if (dbfile.IsNullOrEmpty()) return null;

            var p = dbfile.LastIndexOfAny('/', '\\');
            var root = p >= 0 ? dbfile[..p] : ".";

            return CheckSqliteCapacity(root.GetFullPath());
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
            return null;
        }
    }

    /// <summary>在Sqlite中拆分TraceData和SampleData到多个Sqlite数据库</summary>
    public static void SplitSqliteTables()
    {
        try
        {
            var dal = DAL.Create("StardustData");
            if (dal.DbType != DatabaseType.SQLite) return;

            // 调整分表逻辑
            if (TraceData.Meta.ShardPolicy is TimeShardPolicy tsp1)
                tsp1.ConnPolicy = "Trace{1:dd}";
            if (SampleData.Meta.ShardPolicy is TimeShardPolicy tsp2)
                tsp2.ConnPolicy = "Trace{1:dd}";

            var builder = new ConnectionStringBuilder(dal.ConnStr);
            var dbfile = builder["Data Source"];
            if (dbfile.IsNullOrEmpty()) return;

            // 判断Traces目录是否存在，存在则表示已经拆分过
            var p = dbfile.LastIndexOfAny('/', '\\');
            var root = p >= 0 ? dbfile[..p] : ".";
            var dir = root + "/Traces";
            var existed = Directory.Exists(dir.GetFullPath());

            // 如果已存在，不要显示太多日志
            using var show = dal.Session.SetShowSql(!existed);
            //DAL.Debug = !existed;

            var tables = dal.Tables;
            var tnames = tables.Select(e => e.TableName).ToArray();
            var tableTrace = TraceData.Meta.Table.DataTable;
            var tableSample = SampleData.Meta.Table.DataTable;

            // 添加31个分库连接字符串，同一天的TraceData表和SampleData表必须在同一个库，有关联查询
            for (var i = 0; i < 31; i++)
            {
                var date = i + 1;
                var key = $"Trace{date:00}";
                var file = $"{dir}/{key}.db";
                if (!DAL.ConnStrs.ContainsKey(key))
                {
                    builder["Data Source"] = file;
                    DAL.AddConnStr(key, builder.ToString(), null, "sqlite");

                    if (!File.Exists(file))
                    {
                        var table1 = tableTrace.Clone() as IDataTable;
                        table1.TableName = $"TraceData_{date:00}";

                        var table2 = tableSample.Clone() as IDataTable;
                        table2.TableName = $"SampleData_{date:00}";

                        DAL.Create(key).Db.CreateMetaData().SetTables(Migration.On, [table1, table2]);
                    }
                }
            }

            // 准备迁移表数据，并在原始库中删除表
            var success = 0;
            for (var i = 0; i < 31; i++)
            {
                var date = i + 1;
                var key = $"Trace{date:00}";
                var name = $"TraceData_{date:00}";
                var file = $"{dir}/{key}.db".GetFullPath();
                if (name.EqualIgnoreCase(tnames))
                {
                    try
                    {
                        // 迁移数据
                        XTrace.WriteLine("Migrating table [{0}] to database [{1}], file: {2}", name, key, file);

                        var sql = $"""
                        ATTACH DATABASE '{file}' AS target;
                        INSERT INTO target.{name} SELECT * FROM main.{name};
                        DETACH DATABASE target;
                        DROP TABLE main.{name};
                        """;
                        success += dal.Execute(sql);
                    }
                    catch (Exception ex)
                    {
                        XTrace.WriteException(ex);
                        XTrace.WriteLine("Failed to migrate table [{0}]; continuing with other tables", name);
                    }
                }

                //key = $"SampleData{date:00}";
                name = $"SampleData_{date:00}";
                //file = $"{dir}/{key}.db".GetFullPath();
                if (name.EqualIgnoreCase(tnames))
                {
                    try
                    {
                        // 迁移数据
                        XTrace.WriteLine("Migrating table [{0}] to database [{1}], file: {2}", name, key, file);

                        var sql = $"""
                        ATTACH DATABASE '{file}' AS target;
                        INSERT INTO target.{name} SELECT * FROM main.{name};
                        DETACH DATABASE target;
                        DROP TABLE main.{name};
                        """;
                        success += dal.Execute(sql);
                    }
                    catch (Exception ex)
                    {
                        XTrace.WriteException(ex);
                        XTrace.WriteLine("Failed to migrate table [{0}]; continuing with other tables", name);
                    }
                }
            }

            // 准备拆分频繁写入的表，避免数据库文件过大
            var targets = new[] { AppMinuteStat.Meta.Factory, TraceMinuteStat.Meta.Factory, TraceHourStat.Meta.Factory, NodeData.Meta.Factory, NodeHistory.Meta.Factory, AppMeter.Meta.Factory, AppHistory.Meta.Factory };
            foreach (var factory in targets)
            {
                // 强制修改连接名
                var key = factory.TableName;
                //factory.ConnName = key;
                factory.Table.ConnName = key;

                var file = $"{root}/{key}.db";
                if (!DAL.ConnStrs.ContainsKey(key))
                {
                    builder["Data Source"] = file;
                    DAL.AddConnStr(key, builder.ToString(), null, "sqlite");

                    if (!File.Exists(file))
                    {
                        var table1 = factory.Table.DataTable.Clone() as IDataTable;
                        //factory.Table.ConnName = key;

                        DAL.Create(key).Db.CreateMetaData().SetTables(Migration.On, [table1]);
                    }
                }
            }

            // AppClientLog 按月分库（StardustData_yyyyMM）+按天分表（AppClientLog_dd）：
            // 分库连接名不在任何配置文件中，若不显式注册，各进程会落到各自的默认 DataPath
            // （服务端与测试进程不同，造成读写分叉——2026-11-02 app_logs 集成测试踩中）。
            // 这里按基础连接同目录显式注册当月与次月分库，保证所有进程共享同一分表文件；
            // 当天分表由 XCode 首次访问自动创建，无需在此预建。
            var today = DateTime.Now;
            foreach (var monthOffset in new[] { 0, 1 })
            {
                var month = today.AddMonths(monthOffset);
                var monthKey = $"StardustData_{month:yyyyMM}";
                if (!DAL.ConnStrs.ContainsKey(monthKey))
                {
                    builder["Data Source"] = $"{root}/StardustData_{month:yyyyMM}.db";
                    DAL.AddConnStr(monthKey, builder.ToString(), null, "sqlite");
                }
            }
            foreach (var factory in targets)
            {
                var key = factory.TableName;
                var name = factory.TableName;
                var file = $"{root}/{key}.db".GetFullPath();
                if (name.EqualIgnoreCase(tnames))
                {
                    try
                    {
                        // 迁移数据
                        XTrace.WriteLine("Migrating table [{0}] to database [{1}], file: {2}", name, key, file);

                        var oldTable = tables.FirstOrDefault(e => e.TableName.EqualIgnoreCase(name));
                        var insertSql = BuildSafeInsertSql(factory.Table.DataTable, oldTable, "main", "target");
                        if (insertSql.IsNullOrEmpty())
                        {
                            XTrace.WriteLine("Skipping migration of table [{0}]", name);
                            continue;
                        }

                        var sql = $"""
                        ATTACH DATABASE '{file}' AS target;
                        {insertSql};
                        DETACH DATABASE target;
                        DROP TABLE main.{name};
                        """;
                        success += dal.Execute(sql);
                    }
                    catch (Exception ex)
                    {
                        XTrace.WriteException(ex);
                        XTrace.WriteLine("Failed to migrate table [{0}]; continuing with other tables", name);
                    }
                }
            }

            // 压缩StardustData库
            if (success > 0)
            {
                try
                {
                    dal.Execute("VACUUM");
                }
                catch (Exception ex)
                {
                    XTrace.WriteException(ex);
                    XTrace.WriteLine("VACUUM failed; normal use is not affected");
                }
            }
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
            XTrace.WriteLine("SplitSqliteTables failed, but application startup is not affected");
        }
    }

    /// <summary>构建安全的INSERT语句，处理不可空字段的空值问题和新旧表字段不一致问题</summary>
    /// <param name="newTable">新表信息（目标表结构）</param>
    /// <param name="oldTable">旧表信息（源表结构），如果为null则使用新表结构</param>
    /// <param name="sourceSchema">源数据库架构名称（如 main）</param>
    /// <param name="targetSchema">目标数据库架构名称（如 target）</param>
    /// <returns>安全的INSERT语句</returns>
    private static String BuildSafeInsertSql(IDataTable newTable, IDataTable oldTable, String sourceSchema, String targetSchema)
    {
        var newColumns = newTable.Columns;
        if (newColumns == null || newColumns.Count == 0)
            return $"INSERT INTO {targetSchema}.{newTable.TableName} SELECT * FROM {sourceSchema}.{oldTable?.TableName ?? newTable.TableName}";

        // 获取旧表的字段名集合（用于判断字段是否存在）
        var oldColumnNames = oldTable?.Columns?.Select(c => c.ColumnName).ToHashSet(StringComparer.OrdinalIgnoreCase) ?? [];

        var fieldNames = new List<String>();
        var selectFields = new List<String>();

        foreach (var column in newColumns)
        {
            // 如果指定了旧表，只处理旧表中也存在的字段
            if (oldTable != null && oldColumnNames.Count > 0 && !oldColumnNames.Contains(column.ColumnName))
            {
                // 新表有但旧表没有的字段，跳过
                continue;
            }

            fieldNames.Add(column.ColumnName);

            // 如果字段不可空，使用 IFNULL 处理
            if (!column.Nullable)
            {
                var defaultValue = GetDefaultValue(column);
                selectFields.Add($"IFNULL({column.ColumnName}, {defaultValue})");
            }
            else
            {
                selectFields.Add(column.ColumnName);
            }
        }

        // 如果没有公共字段，返回空操作（避免SQL错误）
        if (fieldNames.Count == 0)
        {
            XTrace.WriteLine("Warning: table [{0}] has no common columns in the old and new schemas; skipping migration", newTable.TableName);
            return null;
        }

        var fields = String.Join(", ", fieldNames);
        var selects = String.Join(", ", selectFields);
        var sourceTableName = oldTable?.TableName ?? newTable.TableName;

        return $"INSERT INTO {targetSchema}.{newTable.TableName} ({fields}) SELECT {selects} FROM {sourceSchema}.{sourceTableName}";
    }

    /// <summary>根据字段类型获取默认值</summary>
    /// <param name="column">字段信息</param>
    /// <returns>默认值字符串</returns>
    private static String GetDefaultValue(IDataColumn column)
    {
        // 根据字段类型返回适当的默认值
        return column.DataType?.Name switch
        {
            nameof(Int16) or nameof(Int32) or nameof(Int64) or
            nameof(UInt16) or nameof(UInt32) or nameof(UInt64) or
            nameof(Byte) or nameof(SByte) => "0",

            nameof(Single) or nameof(Double) or nameof(Decimal) => "0.0",

            nameof(Boolean) => "0",

            nameof(DateTime) => "'1970-01-01 00:00:00'",

            nameof(String) => "''",

            _ => "''"
        };
    }
}
