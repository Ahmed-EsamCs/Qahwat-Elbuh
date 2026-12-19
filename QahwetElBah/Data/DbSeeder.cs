using Microsoft.EntityFrameworkCore;
using QahwetElBah.Models;

namespace QahwetElBah.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(QahwetElBahDbContext db)
    {
        MenuItem[] menuItems =
        [
            Item(1, "شاي على الفحم", 15m, 1, "egyptian-tea"),
            Item(2, "شاي بالنعناع", 18m, 1, "mint-tea"),
            Item(3, "شاي بلبن", 25m, 1, "milk-tea"),
            Item(4, "قهوة تركي سادة", 25m, 1, "turkish-coffee"),
            Item(5, "قهوة تركي مظبوط", 25m, 1, "turkish-coffee"),
            Item(6, "قهوة تركي زيادة", 25m, 1, "turkish-coffee"),
            Item(7, "ينسون", 18m, 1, "anise"),
            Item(8, "سحلب بالمكسرات", 40m, 1, "sahlab"),
            Item(9, "عصير ليمون", 30m, 2, "lemonade"),
            Item(10, "ليمون بالنعناع", 35m, 2, "mint-lemonade"),
            Item(11, "قصب ساقع", 20m, 2, "sugarcane"),
            Item(12, "كركديه ساقع", 25m, 2, "hibiscus"),
            Item(13, "شيشة تفاح", 65m, 3, "shisha"),
            Item(14, "شيشة نعناع", 65m, 3, "shisha"),
            Item(15, "شيشة مخلوطة", 75m, 3, "shisha"),
            Item(16, "فطير مشلتت بالعسل", 55m, 4, "feteer"),
            Item(17, "فطير بالجبنة", 50m, 4, "feteer-cheese"),
            Item(18, "ساندوتش طعمية", 12m, 4, "falafel"),
            Item(19, "ساندوتش فول", 15m, 4, "foul"),
            Item(20, "طبق فول بالزيت الحار", 30m, 4, "foul")
        ];

        if (!await db.Categories.AnyAsync() && !await db.MenuItems.AnyAsync())
        {
            db.Categories.AddRange(
                new Category { Id = 1, Name = "مشروبات سخنة", SortOrder = 1 },
                new Category { Id = 2, Name = "مشروبات ساقعة", SortOrder = 2 },
                new Category { Id = 3, Name = "شيشة", SortOrder = 3 },
                new Category { Id = 4, Name = "حاجة تتاكل", SortOrder = 4 });
            db.MenuItems.AddRange(menuItems);
        }
        else
        {
            // Fill missing editorial content only for the original named seed items.
            var itemsMissingContent = await db.MenuItems
                .Where(x => x.ImageUrl == null || x.ImageUrl == "" || x.Description == null || x.Description == "")
                .ToListAsync();
            foreach (var item in itemsMissingContent)
            {
                var seed = menuItems.SingleOrDefault(x => x.Name == item.Name);
                if (seed is not null)
                {
                    if (string.IsNullOrEmpty(item.ImageUrl)) item.ImageUrl = seed.ImageUrl;
                    if (string.IsNullOrEmpty(item.Description)) item.Description = seed.Description;
                }
            }
        }

        await db.SaveChangesAsync();
    }

    private static MenuItem Item(int id, string name, decimal price, int categoryId, string photo) => new()
    {
        Id = id,
        Name = name,
        Description = Description(name),
        Price = price,
        CategoryId = categoryId,
        ImageUrl = $"/images/{photo}.webp",
        IsAvailable = true
    };

    private static string? Description(string name) => name switch
    {
        "شاي على الفحم" => "شاي كشري مظبوط على جمر هادي",
        "شاي بالنعناع" => "شاي سخن مع نعناع فريش",
        "شاي بلبن" => "شاي تقيل بالحليب الدافي",
        "قهوة تركي سادة" or "قهوة تركي مظبوط" or "قهوة تركي زيادة" => "بن محمص غامق بوش تقيل يظبط المود",
        "ينسون" => "دافي وهادي يريّح البال آخر الليل",
        "سحلب بالمكسرات" => "كريمي بالقرفة وجوز الهند والزبيب",
        "عصير ليمون" or "ليمون بالنعناع" => "فريش ومثلج يرد الروح",
        "قصب ساقع" => "معصور طازة يروي العطش",
        "كركديه ساقع" => "عناب أسواني تقيل ومنعش",
        "شيشة تفاح" => "تفاحتين على فحم طبيعي",
        "شيشة نعناع" => "نعناع بارد ومنعش",
        "شيشة مخلوطة" => "خلطة القهوة الخاصة تفاح على نعناع",
        "فطير مشلتت بالعسل" => "مورّق وسخن طالع من الفرن",
        "فطير بالجبنة" => "فطير سخن بحشوة جبنة",
        "ساندوتش طعمية" => "مقرمشة بالسمسم والطحينة والجرجير",
        "ساندوتش فول" => "فول مدمس في عيش بلدي",
        "طبق فول بالزيت الحار" => "فول مدمس بالليمون والكمون والعيش البلدي",
        _ => null
    };
}
