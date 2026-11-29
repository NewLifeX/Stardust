using System;
using System.Linq;
using Stardust.Data.Nodes;
using Xunit;

namespace ServerTest.Nodes;

/// <summary>节点数据实体测试</summary>
public class NodeDataTests
{
    [Fact(DisplayName = "按节点与时间区间查询返回升序，并按行数上限截断保留最近数据")]
    public void FindAllByNodeIdAndTime_OrderedAscendingAndCapped()
    {
        // 使用随机节点编号，避免测试库残留数据干扰
        var nodeId = Random.Shared.Next(900_000, 999_999);
        var now = DateTime.Now;
        var rows = new[]
        {
            new NodeData { NodeID = nodeId, Name = "t1", CreateTime = now.AddMinutes(-10), CpuRate = 1 },
            new NodeData { NodeID = nodeId, Name = "t2", CreateTime = now.AddMinutes(-5), CpuRate = 2 },
            new NodeData { NodeID = nodeId, Name = "t3", CreateTime = now.AddMinutes(-1), CpuRate = 3 },
        };

        foreach (var item in rows) item.Insert();

        var list = NodeData.FindAllByNodeIdAndTime(nodeId, now.AddHours(-1), now.AddMinutes(1));

        Assert.Equal(3, list.Count);
        Assert.Equal([1d, 2d, 3d], list.Select(e => e.CpuRate));
        Assert.True(list.Zip(list.Skip(1), (a, b) => a.Id < b.Id).All(e => e));

        // 超过上限时保留最近一段，仍然按时间升序
        var capped = NodeData.FindAllByNodeIdAndTime(nodeId, now.AddHours(-1), now.AddMinutes(1), 2);
        Assert.Equal(2, capped.Count);
        Assert.Equal([2d, 3d], capped.Select(e => e.CpuRate));
    }
}
