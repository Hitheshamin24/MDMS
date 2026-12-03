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
}