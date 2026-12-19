using System.Globalization;
using QahwetElBah.Models;

namespace QahwetElBah.Helpers;

public class DisplayText(TimeProvider clock)
{
    public string Money(decimal value) => value.ToString("#,0.##", CultureInfo.InvariantCulture) + " ج.م";
    public string Number(decimal value) => value.ToString("#,0.##", CultureInfo.InvariantCulture);

    public string TimeAgoArabic(DateTime createdAt)
    {
        var utc = DateTime.SpecifyKind(createdAt, DateTimeKind.Utc);
        var age = clock.GetUtcNow().UtcDateTime - utc;
        if (age.TotalMinutes < 1) return "دلوقتي";
        if (age.TotalMinutes < 2) return "من دقيقة";
        if (age.TotalMinutes < 3) return "من دقيقتين";
        if (age.TotalHours < 1) return $"من {Number((int)age.TotalMinutes)} دقايق";
        if (age.TotalHours < 2) return "من ساعة";
        if (age.TotalDays < 1) return $"من {Number((int)age.TotalHours)} ساعات";
        return $"من {Number((int)age.TotalDays)} يوم";
    }

    public static string CategoryKey(Category category) => category.Name switch
    {
        "مشروبات سخنة" => "hot-drinks",
        "مشروبات ساقعة" => "cold-drinks",
        "شيشة" => "shisha",
        "حاجة تتاكل" or "أكل خفيف" => "light-bites",
        _ => $"category-{category.Id}"
    };

    public static string CategoryIcon(Category category) => CategoryKey(category) switch
    {
        "hot-drinks" => "  ",
        "cold-drinks" => "  ",
        "shisha" => " ",
        "light-bites" => "  ",
        _ => ""
    };
}

public static class OrderStatusExtensions
{
    public static string ToArabic(this OrderStatus status) => status switch
    {
        OrderStatus.New => "جديد",
        OrderStatus.Preparing => "بيتحضّر",
        OrderStatus.Served => "اتسلّم",
        OrderStatus.Paid => "اتدفع",
        _ => "غير معروف"
    };
}
