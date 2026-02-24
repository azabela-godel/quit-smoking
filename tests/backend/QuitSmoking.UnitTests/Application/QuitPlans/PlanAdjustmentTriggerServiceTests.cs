using QuitSmoking.Application.Common;
using QuitSmoking.Application.QuitPlans;
using QuitSmoking.Domain.QuitPlans;
using QuitSmoking.Domain.Relapses;

namespace QuitSmoking.UnitTests.Application.QuitPlans;

public sealed class PlanAdjustmentTriggerServiceTests
{
    [Fact]
    public async Task EvaluateTriggersAsync_WhenPlanNotFound_ReturnsNotFound()
    {
        // Arrange
        var quitPlanRepo = new FakeQuitPlanRepository();
        var relapseRepo = new FakeRelapseEventRepository();
        var service = new PlanAdjustmentTriggerService(relapseRepo, quitPlanRepo);

        var userId = Guid.NewGuid();
        var planId = Guid.NewGuid();

        // Act
        var result = await service.EvaluateTriggersAsync(userId, planId);

        // Assert
        Assert.True(result.IsNotFound);
        Assert.False(result.IsTriggered);
    }

    [Fact]
    public async Task EvaluateTriggersAsync_WhenUnauthorized_ReturnsUnauthorized()
    {
        // Arrange
        var quitPlanRepo = new FakeQuitPlanRepository();
        var relapseRepo = new FakeRelapseEventRepository();
        var service = new PlanAdjustmentTriggerService(relapseRepo, quitPlanRepo);

        var userId = Guid.NewGuid();
        var differentUserId = Guid.NewGuid();
        var plan = CreateTestPlan(differentUserId);
        quitPlanRepo.AddPlan(plan);

        // Act
        var result = await service.EvaluateTriggersAsync(userId, plan.Id);

        // Assert
        Assert.True(result.IsUnauthorized);
        Assert.False(result.IsTriggered);
    }

    [Fact]
    public async Task EvaluateTriggersAsync_WithMultipleRelapses_TriggersAdjustment()
    {
        // Arrange
        var quitPlanRepo = new FakeQuitPlanRepository();
        var relapseRepo = new FakeRelapseEventRepository();
        var service = new PlanAdjustmentTriggerService(relapseRepo, quitPlanRepo);

        var userId = Guid.NewGuid();
        var plan = CreateTestPlan(userId);
        plan.Accept();
        quitPlanRepo.AddPlan(plan);

        // Add 3 relapses after plan acceptance
        var acceptedAt = plan.AcceptedAtUtc!.Value;
        relapseRepo.AddRelapse(RelapseEvent.Create(userId, acceptedAt.AddDays(1), "Relapse 1"));
        relapseRepo.AddRelapse(RelapseEvent.Create(userId, acceptedAt.AddDays(2), "Relapse 2"));
        relapseRepo.AddRelapse(RelapseEvent.Create(userId, acceptedAt.AddDays(3), "Relapse 3"));

        // Act
        var result = await service.EvaluateTriggersAsync(userId, plan.Id);

        // Assert
        Assert.True(result.IsTriggered);
        Assert.Contains("relapse", result.Reason!, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("3", result.Reason!);
    }

    [Fact]
    public async Task EvaluateTriggersAsync_WithFewerThan3Relapses_DoesNotTrigger()
    {
        // Arrange
        var quitPlanRepo = new FakeQuitPlanRepository();
        var relapseRepo = new FakeRelapseEventRepository();
        var service = new PlanAdjustmentTriggerService(relapseRepo, quitPlanRepo);

        var userId = Guid.NewGuid();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-10));
        var endDate = startDate.AddDays(30);
        
        // Create plan with 10 tasks
        var tasks = new List<QuitPlanTask>();
        for (int i = 0; i < 10; i++)
        {
            tasks.Add(QuitPlanTask.Create(
                Guid.NewGuid(),
                $"Task {i + 1}",
                "Description",
                startDate.AddDays(i),
                i + 1,
                "Category"
            ));
        }

        var plan = QuitPlan.Create(userId, 1, startDate, endDate, "Test Plan", "Description", tasks);
        plan.Accept();
        quitPlanRepo.AddPlan(plan);

        // Complete 5 out of 8 due tasks (good adherence)
        for (int i = 0; i < 5; i++)
        {
            plan.Tasks.ElementAt(i).Complete();
        }

        // Add only 2 relapses
        var acceptedAt = plan.AcceptedAtUtc!.Value;
        relapseRepo.AddRelapse(RelapseEvent.Create(userId, acceptedAt.AddDays(1), "Relapse 1"));
        relapseRepo.AddRelapse(RelapseEvent.Create(userId, acceptedAt.AddDays(2), "Relapse 2"));

        // Act
        var result = await service.EvaluateTriggersAsync(userId, plan.Id);

        // Assert
        Assert.False(result.IsTriggered);
    }

    [Fact]
    public async Task EvaluateTriggersAsync_WithLowAdherence_TriggersAdjustment()
    {
        // Arrange
        var quitPlanRepo = new FakeQuitPlanRepository();
        var relapseRepo = new FakeRelapseEventRepository();
        var service = new PlanAdjustmentTriggerService(relapseRepo, quitPlanRepo);

        var userId = Guid.NewGuid();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-10));
        var endDate = startDate.AddDays(20);
        
        // Create plan with 10 tasks, where 8 are due
        var tasks = new List<QuitPlanTask>();
        for (int i = 0; i < 10; i++)
        {
            tasks.Add(QuitPlanTask.Create(
                Guid.NewGuid(),
                $"Task {i + 1}",
                "Description",
                startDate.AddDays(i),
                i + 1,
                "Category"
            ));
        }

        var plan = QuitPlan.Create(userId, 1, startDate, endDate, "Test Plan", "Description", tasks);
        plan.Accept();
        quitPlanRepo.AddPlan(plan);

        // Complete only 2 out of 8 due tasks (25% adherence, below 40% threshold)
        plan.Tasks.ElementAt(0).Complete();
        plan.Tasks.ElementAt(1).Complete();

        // Act
        var result = await service.EvaluateTriggersAsync(userId, plan.Id);

        // Assert
        Assert.True(result.IsTriggered);
        Assert.Contains("Low adherence", result.Reason!);
    }

    [Fact]
    public async Task EvaluateTriggersAsync_WithSufficientAdherence_DoesNotTrigger()
    {
        // Arrange
        var quitPlanRepo = new FakeQuitPlanRepository();
        var relapseRepo = new FakeRelapseEventRepository();
        var service = new PlanAdjustmentTriggerService(relapseRepo, quitPlanRepo);

        var userId = Guid.NewGuid();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-10));
        var endDate = startDate.AddDays(20);
        
        // Create plan with 10 tasks
        var tasks = new List<QuitPlanTask>();
        for (int i = 0; i < 10; i++)
        {
            tasks.Add(QuitPlanTask.Create(
                Guid.NewGuid(),
                $"Task {i + 1}",
                "Description",
                startDate.AddDays(i),
                i + 1,
                "Category"
            ));
        }

        var plan = QuitPlan.Create(userId, 1, startDate, endDate, "Test Plan", "Description", tasks);
        plan.Accept();
        quitPlanRepo.AddPlan(plan);

        // Complete 5 out of 8 due tasks (62.5% adherence, above 40% threshold)
        for (int i = 0; i < 5; i++)
        {
            plan.Tasks.ElementAt(i).Complete();
        }

        // Act
        var result = await service.EvaluateTriggersAsync(userId, plan.Id);

        // Assert
        Assert.False(result.IsTriggered);
    }

    [Fact]
    public async Task EvaluateTriggersAsync_WhenPlanNotStarted_DoesNotCheckAdherence()
    {
        // Arrange
        var quitPlanRepo = new FakeQuitPlanRepository();
        var relapseRepo = new FakeRelapseEventRepository();
        var service = new PlanAdjustmentTriggerService(relapseRepo, quitPlanRepo);

        var userId = Guid.NewGuid();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)); // Future date
        var endDate = startDate.AddDays(30);
        
        var tasks = new List<QuitPlanTask>
        {
            QuitPlanTask.Create(Guid.NewGuid(), "Task 1", "Description", startDate, 1, "Category")
        };

        var plan = QuitPlan.Create(userId, 1, startDate, endDate, "Future Plan", "Description", tasks);
        plan.Accept();
        quitPlanRepo.AddPlan(plan);

        // Act
        var result = await service.EvaluateTriggersAsync(userId, plan.Id);

        // Assert
        Assert.False(result.IsTriggered);
    }

    private static QuitPlan CreateTestPlan(Guid userId)
    {
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5));
        var endDate = startDate.AddDays(30);
        var tasks = new List<QuitPlanTask>
        {
            QuitPlanTask.Create(Guid.NewGuid(), "Task 1", "Description", startDate, 1, "Category")
        };
        return QuitPlan.Create(userId, 1, startDate, endDate, "Test Plan", "Description", tasks);
    }
}

// Fake implementations for testing
internal sealed class FakeQuitPlanRepository : IQuitPlanRepository
{
    private readonly List<QuitPlan> plans = new();

    public void AddPlan(QuitPlan plan) => plans.Add(plan);

    public Task<QuitPlan?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(plans.FirstOrDefault(p => p.Id == id));
    }

    public Task<QuitPlan?> FindCurrentByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(plans
            .Where(p => p.UserId == userId && p.Status == PlanStatus.Accepted)
            .OrderByDescending(p => p.Version)
            .FirstOrDefault());
    }

    public Task<QuitPlan?> FindLatestByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(plans
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.Version)
            .FirstOrDefault());
    }

    public Task<List<QuitPlan>> FindAllByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(plans.Where(p => p.UserId == userId).ToList());
    }

    public Task<QuitPlan?> FindByUserIdAndVersionAsync(Guid userId, int version, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(plans.FirstOrDefault(p => p.UserId == userId && p.Version == version));
    }

    public Task AddAsync(QuitPlan quitPlan, CancellationToken cancellationToken = default)
    {
        plans.Add(quitPlan);
        return Task.CompletedTask;
    }

    public void Update(QuitPlan quitPlan) { }

    public void Delete(QuitPlan quitPlan) => plans.Remove(quitPlan);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}

internal sealed class FakeRelapseEventRepository : IRelapseEventRepository
{
    private readonly List<RelapseEvent> relapses = new();

    public void AddRelapse(RelapseEvent relapse) => relapses.Add(relapse);

    public Task<RelapseEvent?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(relapses.FirstOrDefault(r => r.Id == id));
    }

    public Task<List<RelapseEvent>> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(relapses.Where(r => r.UserId == userId).ToList());
    }

    public Task AddAsync(RelapseEvent relapseEvent, CancellationToken cancellationToken = default)
    {
        relapses.Add(relapseEvent);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}
