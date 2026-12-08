namespace Rahkar.UI.Services;

public static class CategoryImages
{
    public static string UrlFor(string? code) => (code ?? "").ToUpperInvariant() switch
    {
        "CAR-DOM" => "_content/Rahkar.UI/images/categories/car-dom.jpg",
        "CAR-FOR" => "_content/Rahkar.UI/images/categories/car-for.jpg",
        "HOME" => "_content/Rahkar.UI/images/categories/home.jpg",
        "DIGITAL" => "_content/Rahkar.UI/images/categories/digital.jpg",
        "OFFICE" => "_content/Rahkar.UI/images/categories/office.jpg",
        "MEDICAL" => "_content/Rahkar.UI/images/categories/medical.jpg",
        _ => "_content/Rahkar.UI/images/categories/default.jpg"
    };
}
