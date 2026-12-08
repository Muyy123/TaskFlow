using Microsoft.Extensions.Logging.Abstractions;
using TaskFlow.Models;
using TaskFlow.Models.Enums;
using TaskFlow.Services;

namespace TaskFlow.Tests;

/// <summary>
/// TaskService 服务层集成测试
/// 依赖TastDatabase内存SQLite数据库，走真实EF Core
/// 和ViewModel单元测试区分：这里是真数据库交互，测服务里的业务规则
/// </summary>
public class TaskServiceTests
{
    // 造一个真实的服务（真实 EF Core + SQLite 内存库，只是不碰真实文件）
    private static TaskService CreateService()
        => new(TestDatabase.CreateFactory(), NullLogger<TaskService>.Instance);

    // 测试用例：新增任务，数据库自动生成Id，并且自动填充创建时间
    [Fact(DisplayName = "创建任务时会填充 Id 和创建时间")]
    public async Task CreateAsync_SetsIdAndCreatedAt()
    {
        var service = CreateService();

        var task = await service.CreateAsync(new TaskItem { Title = "测试任务" });

        Assert.True(task.Id > 0);                    // Id 由数据库生成
        Assert.NotEqual(default, task.CreatedAt);     // CreatedAt 被填充
    }

    // 测试用例：删除一个不存在Id的任务，返回false，删除失败
    [Fact(DisplayName = "删除不存在的任务返回 false")]
    public async Task DeleteAsync_WhenNotExists_ReturnsFalse()
    {
        var service = CreateService();

        var result = await service.DeleteAsync(999);  // 不存在的 Id

        Assert.False(result);
    }

    // 测试用例：编辑任务的时候，不能修改创建时间CreatedAt
    [Fact(DisplayName = "编辑任务不会覆盖创建时间")]
    public async Task UpdateAsync_PreservesCreatedAt()
    {
        var service = CreateService();

        // 先创建一个任务，记录真正的创建时间
        var created = await service.CreateAsync(new TaskItem { Title = "原标题" });
        var originalCreatedAt = created.CreatedAt;

        // 模拟"对话框"：new 一个全新对象来更新，它的 CreatedAt 是错误的新值
        var updated = new TaskItem
        {
            Id = created.Id,
            Title = "新标题",
            CreatedAt = DateTime.UtcNow.AddDays(1), // 故意给错误值，验证它不会被写进库
        };

        await service.UpdateAsync(updated);

        // 重新查出来：标题变了，但创建时间必须还是原来的
        var reloaded = await service.GetByIdAsync(created.Id);
        Assert.Equal("新标题", reloaded!.Title);
        Assert.Equal(originalCreatedAt, reloaded.CreatedAt);
    }


    // 仪表盘统计接口：统计不同状态任务数量是否正确
    [Fact(DisplayName = "仪表盘统计数字正确")]
    public async Task GetDashboardStats_CountsCorrectly()
    {
        var service = CreateService();

        // 造数据：2 待办、1 进行中、1 已完成
        await service.CreateAsync(new TaskItem { Title = "A", Status = TaskItemStatus.Todo });
        await service.CreateAsync(new TaskItem { Title = "B", Status = TaskItemStatus.Todo });
        await service.CreateAsync(new TaskItem { Title = "C", Status = TaskItemStatus.InProgress });
        await service.CreateAsync(new TaskItem { Title = "D", Status = TaskItemStatus.Done });

        var stats = await service.GetDashboardStatsAsync();

        Assert.Equal(4, stats.TotalCount);
        Assert.Equal(2, stats.TodoCount);
        Assert.Equal(1, stats.InProgressCount);
        Assert.Equal(1, stats.DoneCount);
    }
}