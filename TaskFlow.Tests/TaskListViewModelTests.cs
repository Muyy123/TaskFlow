using TaskFlow.Models;
using TaskFlow.Models.Dtos;
using TaskFlow.Services;
using TaskFlow.ViewModels.Pages;

namespace TaskFlow.Tests;

// 测试任务列表页
public class TaskListViewModelTests
{
    // 假任务服务，用来解耦数据库，不访问真实的SQLite
    private sealed class FakeTaskService : ITaskService
    {
        public int TotalCount { get; set; } = 60; // 默认 3 页（每页 20）
        public int GetPagedCallCount { get; private set; }

        // 模拟分页查询任务列表，只计数，不返回真实数据
        public Task<PagedResult<TaskItem>> GetPagedAsync(TaskFilter filter, CancellationToken ct = default)
        {
            GetPagedCallCount++; // 调用一次就+1
            return Task.FromResult(new PagedResult<TaskItem>
            {
                Items = new List<TaskItem>(),
                TotalCount = TotalCount,
                PageIndex = filter.PageIndex,
                PageSize = filter.PageSize,
            });
        }

        // 模拟
        public Task<TaskItem?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult<TaskItem?>(null);
        public Task<TaskItem> CreateAsync(TaskItem task, CancellationToken ct = default) => Task.FromResult(task);
        public Task<TaskItem> UpdateAsync(TaskItem task, CancellationToken ct = default) => Task.FromResult(task);
        public Task<bool> DeleteAsync(int id, CancellationToken ct = default) => Task.FromResult(true);
        public Task<DashboardStats> GetDashboardStatsAsync(CancellationToken ct = default) => Task.FromResult(new DashboardStats());
    }

    // 假对话框服务：这些测试不弹窗，直接返回默认值
    private sealed class FakeDialogService : IDialogService
    {
        public bool Confirm(string message, string title = "确认") => false;
        public Project? ShowProjectDialog(Project? existing = null) => null;
        public TaskItem? ShowTaskDialog(TaskItem? existing = null) => null;
    }

    private static TaskListViewModel CreateViewModel(FakeTaskService? service = null)
        => new(service ?? new FakeTaskService(), new FakeDialogService());

    [Fact(DisplayName = "未选中任务时，删除和编辑不可用")]
    public void DeleteEdit_WhenNoSelection_AreDisabled()
    {
        var vm = CreateViewModel();

        Assert.False(vm.DeleteTaskCommand.CanExecute(null));
        Assert.False(vm.EditTaskCommand.CanExecute(null));
    }

    [Fact(DisplayName = "选中任务后，删除和编辑可用")]
    public void DeleteEdit_WhenSelected_AreEnabled()
    {
        var vm = CreateViewModel();
        vm.SelectedTask = new TaskItem { Id = 1, Title = "任务" };

        Assert.True(vm.DeleteTaskCommand.CanExecute(null));
        Assert.True(vm.EditTaskCommand.CanExecute(null));
    }

    [Fact(DisplayName = "翻页越界时被忽略，不发起加载")]
    public async Task GoToPage_WhenOutOfRange_IsIgnored()
    {
        var service = new FakeTaskService { TotalCount = 60 }; // 3 页
        var vm = CreateViewModel(service);
        // 构造函数已加载一次，GetPagedCallCount = 1

        var callsBefore = service.GetPagedCallCount;
        await vm.GoToPageCommand.ExecuteAsync(0);   // 页码 < 1 → 忽略
        await vm.GoToPageCommand.ExecuteAsync(4);   // 页码 > 总页数(3) → 忽略

        Assert.Equal(callsBefore, service.GetPagedCallCount); // 没有新请求
    }
}
