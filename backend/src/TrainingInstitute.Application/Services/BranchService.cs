using Microsoft.Extensions.Logging;
using TrainingInstitute.Application.Abstractions;
using TrainingInstitute.Application.DTOs;
using TrainingInstitute.Domain.Exceptions;

namespace TrainingInstitute.Application.Services;

public sealed class BranchService(
    IBranchRepository branchRepository,
    ICacheService cache,
    IBangladeshClock clock,
    ILogger<BranchService> logger)
{
    private static readonly TimeSpan BranchCacheTtl = TimeSpan.FromMinutes(30);

    public async Task<IReadOnlyList<BranchDto>> GetAllBranchesAsync(CancellationToken ct = default)
    {
        var cached = await cache.GetAsync<List<BranchDto>>(CacheKeys.AllBranches, ct);
        if (cached is not null)
        {
            return cached;
        }

        var branches = await branchRepository.GetAllAsync(ct);
        await cache.SetAsync(CacheKeys.AllBranches, branches.ToList(), BranchCacheTtl, ct);
        return branches;
    }

    public async Task<BranchDto> CreateBranchAsync(CreateBranchRequest request, CancellationToken ct = default)
    {
        string trimmedName = request.Name.Trim();
        if (await branchRepository.ExistsByNameAsync(trimmedName, ct))
        {
            throw new ConflictException($"Branch '{trimmedName}' already exists.");
        }

        var created = await branchRepository.CreateWithSequenceAsync(
            trimmedName,
            string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim(),
            clock.UtcNow,
            ct);

        await cache.RemoveAsync(CacheKeys.AllBranches, ct);
        logger.LogInformation("Created branch {BranchId} ({BranchCode}) - {BranchName}", created.Id, created.Code, created.Name);

        return created;
    }
}
