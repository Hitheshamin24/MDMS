using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Repositories;

public class EnterpriseSettingsRepository : IEnterpriseSettingsRepository
{
    private readonly ApplicationDbContext _context;

    public EnterpriseSettingsRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<EnterpriseSettings?> GetAsync()
    {
        return await _context.EnterpriseSettings
            .AsNoTracking()
            .FirstOrDefaultAsync();
    }

    public async Task<EnterpriseSettings?> GetTrackedAsync()
    {
        return await _context.EnterpriseSettings.FirstOrDefaultAsync();
    }

    public async Task AddAsync(EnterpriseSettings settings)
    {
        _context.EnterpriseSettings.Add(settings);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(EnterpriseSettings settings)
    {
        settings.UpdatedAt = DateTime.UtcNow;
        if (_context.Entry(settings).State == EntityState.Detached)
            _context.EnterpriseSettings.Update(settings);

        await _context.SaveChangesAsync();
    }
}