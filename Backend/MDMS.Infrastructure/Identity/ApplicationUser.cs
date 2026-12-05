using Microsoft.AspNetCore.Identity;
namespace MDMS.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<Guid>
{
    public Guid DomainUserId { get; set; }
}