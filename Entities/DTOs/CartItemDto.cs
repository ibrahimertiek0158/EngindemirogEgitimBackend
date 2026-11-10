using Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Entities.DTOs
{
    public class CartItemDto : IDto
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }

    }

    public class OrderSummaryDto : IDto
    {
        public decimal SubTotal { get; set; }
        public decimal TotalVat { get; set; }
        public decimal GrandTotal { get; set; }

    }
}
