
using Core.Entities;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace Entities.DTOs
{
    public class ProductDetailDto : IDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string CategoryName { get; set; }
        public short UnitsInStock { get; set; }
        public decimal UnitPrice { get; set; }


        //kdv alanları

        public decimal VatRate { get; set; } = 18;
        public decimal VatAmount => UnitPrice * (VatRate / 100m);
        public decimal PriceWithVat => UnitPrice + VatAmount;

    }
}
