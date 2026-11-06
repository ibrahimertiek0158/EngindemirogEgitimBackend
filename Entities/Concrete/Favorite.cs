using Core.Entities;
using System;
using Core.Entities;
using System;
namespace Entities.Concrete
{
    public class Favorite : IEntity
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int ProductId { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}