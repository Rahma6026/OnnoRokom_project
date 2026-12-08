using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using TrainingInstitute.Application.Abstractions;
using TrainingInstitute.Application.DTOs;
using TrainingInstitute.Domain.Entities;
using TrainingInstitute.Domain.Exceptions;

namespace TrainingInstitute.Infrastructure.Persistence.Repositories;

public sealed class BranchRepository(AppDbContext db) : IBranchRepository
{
    public async Task<IReadOnlyList<BranchDto>> GetAllAsync(CancellationToken ct = default)
    {
        return await db.Branches
            .AsNoTracking()
            .OrderBy(b => b.Code)
            .Select(b => new BranchDto(b.Id, b.Code, b.Name, b.Address, b.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<BranchDto?> GetByIdAsync(long branchId, CancellationToken ct = default)
    {
        return await db.Branches
            .AsNoTracking()
            .Where(b => b.Id == branchId)
            .Select(b => new BranchDto(b.Id, b.Code, b.Name, b.Address, b.CreatedAt))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<bool> ExistsByNameAsync(string name, CancellationToken ct = default)
    {
        return await db.Branches
            .AsNoTracking()
            .AnyAsync(b => b.Name.ToLower() == name.ToLower(), ct);
    }

    public async Task<BranchDto> CreateWithSequenceAsync(
        string name,
        string? address,
        DateTimeOffset createdAt,
        CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            await db.Database.ExecuteSqlRawAsync("LOCK TABLE branches IN EXCLUSIVE MODE", ct);

            bool duplicate = await db.Branches.AnyAsync(b => b.Name.ToLower() == name.ToLower(), ct);
            if (duplicate)
            {
                throw new ConflictException($"Branch '{name}' already exists.");
            }

            var conn = (NpgsqlConnection)db.Database.GetDbConnection();
            await using var cmd = new NpgsqlCommand(
                "SELECT COALESCE(MAX(code::int), 0) + 1 FROM branches",
                conn,
                (NpgsqlTransaction)tx.GetDbTransaction());

            int nextCodeNumber = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
            if (nextCodeNumber > 999)
            {
                throw new ConflictException("Maximum number of 3-digit branch codes (999) has been reached.");
            }

            string code = nextCodeNumber.ToString("D3");
            var branch = new Branch
            {
                Code = code,
                Name = name,
                Address = address,
                CreatedAt = createdAt
            };

            db.Branches.Add(branch);
            await db.SaveChangesAsync(ct);

            db.BranchReceiptSequences.Add(new BranchReceiptSequence
            {
                BranchId = branch.Id,
                LastSequence = 0
            });
            await db.SaveChangesAsync(ct);

            await tx.CommitAsync(ct);
            return new BranchDto(branch.Id, branch.Code, branch.Name, branch.Address, branch.CreatedAt);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }
}
