using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace MusicSchool.Web.Infrastructure;

/// <summary>
/// Українське повідомлення «поле обов'язкове» для всіх полів: і з явним [Required] без тексту,
/// і для неявно обов'язкових (числа, дати, час), де ASP.NET Core інакше підставляє англійське «The … field is required».
/// </summary>
public class UkrainianValidationMetadataProvider : IValidationMetadataProvider
{
    private const string Message = "Поле «{0}» обов'язкове.";

    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        // Лише поля сутностей (форми), а не службові властивості сторінок на кшталт номера сторінки
        if (context.Key.MetadataKind != ModelMetadataKind.Property || context.Key.ContainerType?.Namespace != typeof(Models.Student).Namespace) return;
        var validators = context.ValidationMetadata.ValidatorMetadata;
        var type = context.Key.ModelType;
        if (type.IsValueType && Nullable.GetUnderlyingType(type) is null && !validators.OfType<RequiredAttribute>().Any())
            validators.Add(new RequiredAttribute { ErrorMessage = Message });
        foreach (var r in validators.OfType<RequiredAttribute>())
            if (string.IsNullOrEmpty(r.ErrorMessage) && r.ErrorMessageResourceName is null)
                r.ErrorMessage = Message;
        foreach (var l in validators.OfType<StringLengthAttribute>())
            if (string.IsNullOrEmpty(l.ErrorMessage))
                l.ErrorMessage = l.MinimumLength > 0 ? "Поле «{0}»: від {2} до {1} символів." : "Поле «{0}»: не більше {1} символів.";
    }
}
