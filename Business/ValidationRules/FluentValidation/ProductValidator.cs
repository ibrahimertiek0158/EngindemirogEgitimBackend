using Entities.Concrete;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Business.ValidationRules.FluentValidation
{
    public class ProductValidator : AbstractValidator<Product>
    {
        public ProductValidator()
        {
            RuleFor(p => p.ProductName).NotEmpty();
            RuleFor(p => p.ProductName).MinimumLength(2);
            RuleFor(p => p.UnitPrice).NotEmpty();
            RuleFor(p => p.UnitPrice).GreaterThan(0);
            RuleFor(p => p.UnitPrice).GreaterThanOrEqualTo(10).When(p => p.CategoryId == 1);
            RuleFor(p => p.ProductName).Must(StartWithA).WithMessage("Ürünler A harfi ile başlamalı");

            // Not: Product entity'sinde VatRate özelliği eklendiğinde aşağıdaki kurallar açılabilir:
            // RuleFor(p => p.VatRate).GreaterThanOrEqualTo(0).WithMessage("KDV oranı negatif olamaz.");
            // RuleFor(p => p.VatRate).Must(ValidVatRates).WithMessage("Geçersiz KDV oranı! Sadece %1, %10 veya %20 girilebilir.");
        }

        private bool ValidVatRates(decimal vatRate)
        {
            decimal[] validRates = { 1, 10, 20 };
            return validRates.Contains(vatRate);
        }

        private bool StartWithA(string arg)
        {
            return arg != null && arg.StartsWith("A");
        }
    }
}
