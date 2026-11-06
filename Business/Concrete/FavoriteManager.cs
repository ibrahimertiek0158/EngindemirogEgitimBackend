using Business.Abstract;
using Core.Utilities.Results;
using DataAccess.Abstract;
using Entities.Concrete;
using System;
using System.Collections.Generic;
using System.Linq;
namespace Business.Concrete
{
    public class FavoriteManager : IFavoriteService
    {
        private readonly IFavoriteDal _favoriteDal;
        public FavoriteManager(IFavoriteDal favoriteDal)
        {
            _favoriteDal = favoriteDal;
        }
        public IResult Add(Favorite favorite)
        {
            var exists = _favoriteDal.Get(f => f.UserId == favorite.UserId && f.ProductId == favorite.ProductId);
            if (exists != null)
            {
                return new ErrorResult("Ürün zaten favorilerinizde.");
            }
            _favoriteDal.Add(favorite);
            return new SuccessResult("Ürün favorilere eklendi.");
        }
        public IResult Delete(int userId, int productId)
        {
            var favorite = _favoriteDal.Get(f => f.UserId == userId && f.ProductId == productId);
            if (favorite == null)
            {
                return new ErrorResult("Favori bulunamadı.");
            }
            _favoriteDal.Delete(favorite);
            return new SuccessResult("Ürün favorilerden çıkarıldı.");
        }
        public IDataResult<List<int>> GetFavoriteProductIds(int userId)
        {
            var productIds = _favoriteDal.GetAll(f => f.UserId == userId)
                                        .Select(f => f.ProductId)
                                        .ToList();
            return new SuccessDataResult<List<int>>(productIds);
        }
    }
}