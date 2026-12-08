using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace AppStarter.Web.Localization
{
    /// <summary>
    /// Arabic + English.
    /// Which language is used, in this order:
    ///   1. the language the user picked from the header (saved in a cookie)
    ///   2. the browser's language (Accept-Language), when it is Arabic or English
    ///   3. English
    /// All texts live in AppStarter.Application/Resources: Global.resx (English) and Global.ar.resx (Arabic).
    /// </summary>
    public static class LocalizationSetup
    {
        public const string English = "en";
        public const string Arabic = "ar";

        public static readonly string[] SupportedCultures = [English, Arabic];

        public static IServiceCollection AddAppLocalization(this IServiceCollection services)
        {
            services.Configure<RequestLocalizationOptions>(options =>
            {
                var cultures = SupportedCultures.Select(c => new CultureInfo(c)
                {
                    // Keep Western digits and the Gregorian calendar in both languages.
                    NumberFormat = { DigitSubstitution = DigitShapes.None },
                }).ToList();

                foreach (var culture in cultures.Where(c => c.Name == Arabic))
                    culture.DateTimeFormat = new CultureInfo("en-GB").DateTimeFormat;

                options.DefaultRequestCulture = new RequestCulture(English);
                options.SupportedCultures = cultures;
                options.SupportedUICultures = cultures;
                options.RequestCultureProviders =
                [
                    new CookieRequestCultureProvider(),
                    new AcceptLanguageHeaderRequestCultureProvider(),
                ];
            });

            return services;
        }

        public static bool IsRightToLeft => CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft;

        // "en" or "ar": for <html lang="...">
        public static string CurrentLanguage => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
    }
}
