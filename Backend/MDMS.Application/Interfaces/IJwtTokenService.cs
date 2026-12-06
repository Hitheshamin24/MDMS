
using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IJwtTokenService
{
    string GenerateAccessToken(User user);
}
