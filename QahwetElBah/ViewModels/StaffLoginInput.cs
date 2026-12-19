using System.ComponentModel.DataAnnotations;

namespace QahwetElBah.ViewModels;

public class StaffLoginInput
{
    [Required(ErrorMessage = "اكتب رقم الدخول يا ريّس.")]
    [RegularExpression("^[0-9]{4}$", ErrorMessage = "رقم الدخول 4 أرقام.")]
    [Display(Name = "رقم دخول العاملين")]
    public string Pin { get; set; } = string.Empty;
}
