using Core.Utilities.Results;
using Entities.Concrete;
using System.Collections.Generic;
namespace Business.Abstract
{
    public interface IFavoriteService
    {
        IResult Add(Favorite favorite);
        IResult Delete(int userId, int productId);
        IDataResult<List<int>> GetFavoriteProductIds(int userId);
    }
}
