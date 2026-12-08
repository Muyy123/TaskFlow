using Microsoft.Extensions.Logging.Abstractions;
using TaskFlow.Services;

namespace TaskFlow.Tests;

/// <summary>
/// ProjectService 项目服务的集成测试
/// 使用SQLite内存数据库，走真实EF Core逻辑
/// 测试项目相关的业务逻辑
/// </summary>
public class ProjectServiceTests
{
    // 测试用例：尝试删除不存在Id的项目，返回false
    [Fact(DisplayName = "删除不存在的项目返回 false")]
    public async Task DeleteAsync_WhenNotExists_ReturnsFalse()
    {
        // 直接实例化ProjectService，传入内存库工厂 + 空日志
        var service = new ProjectService(TestDatabase.CreateFactory(), NullLogger<ProjectService>.Instance);
        // 尝试删除Id=999的项目
        var result = await service.DeleteAsync(999);
        // 断言：预期返回删除失败false
        Assert.False(result);
    }
}