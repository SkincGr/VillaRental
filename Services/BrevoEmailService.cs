using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace VillaRentalApp.Services
{
    public class BrevoEmailService
    {
        private const string SendEmailEndpoint = "https://api.brevo.com/v3/smtp/email";

        // TODO: βάλε εδώ το πραγματικό API key ή πέρασέ το από configuration / secure storage
        private const string ApiKey = "YOUR_BREVO_API_KEY";

        // Default sender για backward compatibility με τα παλιά pages
        private const string DefaultSenderName = "Villa Rental App";
        private const string DefaultSenderEmail = "noreply@yourdomain.com";

        private readonly HttpClient _httpClient;

        public BrevoEmailService()
        {
            _httpClient = new HttpClient();
        }

        public BrevoEmailService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public bool ValidateApiKey()
        {
            return !string.IsNullOrWhiteSpace(ApiKey) && ApiKey != "YOUR_BREVO_API_KEY";
        }

        public string ReplacePlaceholders(string template, Dictionary<string, string> placeholders)
        {
            if (string.IsNullOrWhiteSpace(template))
                return string.Empty;

            var result = template;
            foreach (var kvp in placeholders)
            {
                result = result.Replace($"{{{kvp.Key}}}", kvp.Value ?? string.Empty, StringComparison.OrdinalIgnoreCase);
                result = result.Replace($"{{{{{kvp.Key}}}}}", kvp.Value ?? string.Empty, StringComparison.OrdinalIgnoreCase);
            }

            return result;
        }

        public Task<bool> SendEmailAsync(string toEmail, string toName, string subject, string htmlBody)
        {
            return SendEmailAsync(
                toEmail,
                toName,
                subject,
                htmlBody,
                DefaultSenderEmail,
                DefaultSenderName,
                null,
                null);
        }

        public Task<bool> SendEmailAsync(
            string toEmail,
            string toName,
            string subject,
            string htmlBody,
            string senderEmail,
            string senderName)
        {
            return SendEmailAsync(toEmail, toName, subject, htmlBody, senderEmail, senderName, null, null);
        }

        public async Task<bool> SendEmailAsync(
            string toEmail,
            string toName,
            string subject,
            string htmlBody,
            string senderEmail,
            string senderName,
            string? replyToEmail,
            string? replyToName)
        {
            if (!ValidateApiKey())
                return false;

            if (string.IsNullOrWhiteSpace(toEmail) || string.IsNullOrWhiteSpace(subject))
                return false;

            var payload = new Dictionary<string, object?>
            {
                ["sender"] = new Dictionary<string, string>
                {
                    ["name"] = string.IsNullOrWhiteSpace(senderName) ? DefaultSenderName : senderName,
                    ["email"] = string.IsNullOrWhiteSpace(senderEmail) ? DefaultSenderEmail : senderEmail
                },
                ["to"] = new object[]
                {
                    new Dictionary<string, string>
                    {
                        ["email"] = toEmail.Trim(),
                        ["name"] = string.IsNullOrWhiteSpace(toName) ? toEmail.Trim() : toName.Trim()
                    }
                },
                ["subject"] = subject,
                ["htmlContent"] = string.IsNullOrWhiteSpace(htmlBody) ? "<p></p>" : htmlBody
            };

            if (!string.IsNullOrWhiteSpace(replyToEmail))
            {
                payload["replyTo"] = new Dictionary<string, string>
                {
                    ["email"] = replyToEmail.Trim(),
                    ["name"] = string.IsNullOrWhiteSpace(replyToName) ? replyToEmail.Trim() : replyToName.Trim()
                };
            }

            var json = JsonSerializer.Serialize(payload);
            using var request = new HttpRequestMessage(HttpMethod.Post, SendEmailEndpoint);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Headers.Add("api-key", ApiKey);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                using var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
    }
}
