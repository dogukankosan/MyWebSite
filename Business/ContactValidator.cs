using FluentValidation;
using MyWebSite.Models;
using PhoneNumbers;

namespace MyWebSite.Business
{
    public class ContactValidator : AbstractValidator<Contacts>
    {
        public ContactValidator()
        {
            RuleFor(user => user.ContactName)
                .NotEmpty().WithMessage("İsminiz boş geçilemez.")
                .Length(2, 75).WithMessage("İsim 2 ile 75 karakter arasında olmalıdır.")
                // Any Unicode letter (incl. ı, é, ß), plus space, hyphen, apostrophe and dot inside the name.
                .Matches(@"^\p{L}[\p{L}\s'’.\-]*$").WithMessage("İsim yalnızca harf, boşluk, tire, kesme işareti ve noktadan oluşabilir.");

            RuleFor(mail => mail.ContactMail)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("E-posta boş geçilemez.")
                // Browsers convert Turkish-character domains to punycode ("xn--...") before sending, so check that first.
                .Must(m => !m.Contains("xn--", StringComparison.OrdinalIgnoreCase) && m.All(ch => ch < 128))
                    .WithMessage("E-posta adresinde Türkçe karakter (ç, ğ, ı, ö, ş, ü) kullanılamaz.")
                .Length(5, 75).WithMessage("E-posta 5 ile 75 karakter arasında olmalıdır.")
                .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.")
                .Matches(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$").WithMessage("Geçerli bir e-posta adresi giriniz. (ornek@alanadi.com gibi)");

            RuleFor(x => x.ContactPhone)
            .Cascade(CascadeMode.Stop) // show only the first failing message
            .NotEmpty().WithMessage("Telefon numarası boş geçilemez.")
            .MinimumLength(7).WithMessage("Telefon numarası en az 7 karakter olmalıdır.")
            .MaximumLength(25).WithMessage("Telefon numarası en fazla 25 karakter olabilir.")
            .Matches(@"^\+?[0-9\s\-\(\)]{7,25}$")
                .WithMessage("Geçerli bir telefon numarası giriniz. (+90 532 123 4567 gibi)")
            .Must(BeValidPhoneNumber)
                .WithMessage(p => p.ContactPhone.TrimStart().StartsWith("+90")
                    ? "Geçerli bir Türkiye numarası giriniz. (10 hane, +90 532 123 45 67 gibi)"
                    : "Seçilen ülke için geçerli bir telefon numarası giriniz.");

            RuleFor(user => user.ContactSubject)
                .NotEmpty().WithMessage("Konu boş geçilemez.")
                .Length(4, 75).WithMessage("Konu 4 ile 75 karakter arasında olmalıdır.");

            RuleFor(user => user.ContactMessage)
                .NotEmpty().WithMessage("Mesaj boş geçilemez.")
                .Length(4, 500).WithMessage("Mesaj 4 ile 500 karakter arasında olmalıdır.");
        }

        private static readonly PhoneNumberUtil PhoneUtil = PhoneNumberUtil.GetInstance();

        // Google libphonenumber: checks length and number ranges per country (the form always sends "+<code> ...").
        // Numbers without a country code are treated as Turkish.
        private static bool BeValidPhoneNumber(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return true; // NotEmpty reports this case
            try
            {
                return PhoneUtil.IsValidNumber(PhoneUtil.Parse(phone, "TR"));
            }
            catch (NumberParseException)
            {
                return false;
            }
        }
    }
}