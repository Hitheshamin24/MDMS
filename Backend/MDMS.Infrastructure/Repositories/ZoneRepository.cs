using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Repositories;

public class ZoneRepository : IZoneRepository
{
    private readonly ApplicationDbContext _context;

    public ZoneRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Zone?> GetByIdAsync(Guid id)
    {
        return await _context.Zones
            .Include(z => z.AssignedAdmin)
            .FirstOrDefaultAsync(z => z.Id == id);
    }

    public async Task<IEnumerable<Zone>> GetAllAsync()
    {
        return await _context.Zones
            .Include(z => z.AssignedAdmin)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Zone?> GetByAdminIdAsync(Guid adminId)
    {
        return await _context.Zones
            .Include(z => z.AssignedAdmin)
            .AsNoTracking()
            .FirstOrDefaultAsync(z => z.AssignedAdminId == adminId);
    }
}