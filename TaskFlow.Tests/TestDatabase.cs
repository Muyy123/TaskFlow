using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Data;

namespace TaskFlow.Tests;

/// <summary>测试用数据库助手：用 SQLite 内存库，不碰真实文件。</summary>
internal static class TestDatabase
{
    /// <summary>创建一个基于内存库的 DbContext 工厂，并建好表。</summary>
    public static IDbContextFactory<AppDbContext> CreateFactory()
    {
        // 关键：内存库是"每个连接一份"，所以连接必须保持打开，所有上下文共用它
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)   // 用同一个打开的连接
            .Options;

        // 使用自定义工厂, 避免直接 new EF 内置 DbContextFactory 缺少构造参数
        var factory = new TestDbContextFactory(options);

        // 建表（测试里用 EnsureCreated 最省事）
        using var db = factory.CreateDbContext();
        db.Database.EnsureCreated();

        return factory;
    }

    /// <summary>
    /// 测试专用 DbContext 工厂：每次都用同一个 options 创建新的 AppDbContext。
    /// </summary>
    private sealed class TestDbContextFactory(DbContextOptions<AppDbContext> options)
        : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);

        public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new AppDbContext(options));
    }
}