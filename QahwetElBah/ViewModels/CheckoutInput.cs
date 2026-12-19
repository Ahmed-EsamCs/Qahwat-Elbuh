using System.ComponentModel.DataAnnotations;

namespace QahwetElBah.ViewModels;

public class CheckoutInput : IValidatableObject
{
    [Required(ErrorMessage = "قولنا اسمك يا غالي.")]
    [StringLength(60, ErrorMessage = "الاسم يكون في حدود 60 حرف.")]
    [Display(Name = "اسمك يا غالي")]
    public string CustomerName { get; set; } = string.Empty;

    [Range(1, 999, ErrorMessage = "رقم الترابيزة من ١ لـ ٩٩٩.")]
    [Display(Name = "رقم الترابيزة")]
    public int? TableNumber { get; set; }

    [Display(Name = "تيك أواي")]
    public bool IsTakeaway { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!IsTakeaway && TableNumber is null)
            yield return new ValidationResult("اكتب رقم الترابيزة أو اختار تيك أواي.", [nameof(TableNumber)]);
    }
}
