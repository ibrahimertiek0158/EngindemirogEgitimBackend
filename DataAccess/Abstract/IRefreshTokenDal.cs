using Core.DataAccess;
using Core.Entities.Concrete;

namespace DataAccess.Abstract
{
    public interface IRefreshTokenDal : IEntityRepository<RefreshToken>
    {
        RefreshToken GetByToken(string token);
        void RevokeToken(int tokenId);
        void RevokeAllUserTokens(int userId);
    }
}
