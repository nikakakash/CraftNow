namespace CraftNow.API.Models;

public static class AppConstants
{
    public const string DefaultCurrency = "GEL";
}

public static class SystemMessages
{
    public const string VerificationApproved =
        "✅ თქვენი ვერიფიკაცია დამტკიცებულია! / Your verification has been approved! You now have a verified badge on your profile.";

    public const string VerificationRevoked =
        "❌ თქვენი ვერიფიკაცია გაუქმებულია. / Your verification has been revoked.";

    public static string VerificationDenied(string reason) =>
        $"❌ თქვენი ვერიფიკაცია უარყოფილია. / Your verification has been denied.\n\nმიზეზი / Reason: {reason}\n\nგთხოვთ ატვირთოთ ახალი დოკუმენტი. / Please upload a new document.";
}
