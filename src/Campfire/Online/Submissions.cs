using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Campfire.Link;

namespace Campfire.Online
{
    /// <summary>Outcome of sending feedback or a node to the service.</summary>
    internal enum SubmitResult
    {
        Sent,
        /// <summary>The service is not built in or cannot be reached.</summary>
        Offline,
        /// <summary>Too many submissions from this IP address for now.</summary>
        TooMany,
        /// <summary>The service has used up its requests for the day.</summary>
        DailyQuota,
        InvalidContact,
        InvalidContent,
        InvalidUrl,
        /// <summary>The node address is already listed or waiting for review.</summary>
        Duplicate,
        Failed,
    }

    /// <summary>Kinds of contact a submission can carry, as the service names them.</summary>
    internal static class ContactKinds
    {
        public const string QQ = "qq";
        public const string Email = "email";
        public const string Phone = "phone";
    }

    /// <summary>Sends suggestions and self-hosted nodes to the service.</summary>
    internal static class Submissions
    {
        /// <summary>Sends a suggestion or problem report together with the version, system and display language.</summary>
        public static Task<SubmitResult> SendFeedbackAsync(string kind, string content, string contactType, string contact,
            CancellationToken cancellation = default)
        {
            var body = new Dictionary<string, object>
            {
                ["kind"] = kind,
                ["content"] = content,
                ["contactType"] = contactType,
                ["contact"] = contact,
                ["platform"] = "windows",
                ["app"] = OnlineService.ShortVersion.ToString(3),
                ["os"] = Environment.OSVersion.Version + (Environment.Is64BitOperatingSystem ? " x64" : " x86"),
                ["lang"] = Localization.Text.Language.ToString(),
            };
            return PostAsync("/v1/feedback", body, cancellation);
        }

        /// <summary>Sends a node for review.</summary>
        public static Task<SubmitResult> SubmitNodeAsync(string url, string name, string region, string bandwidth, string note,
            string contactType, string contact, CancellationToken cancellation = default)
        {
            var body = new Dictionary<string, object>
            {
                ["url"] = url,
                ["name"] = name,
                ["region"] = region,
                ["bandwidth"] = bandwidth,
                ["note"] = note,
                ["contactType"] = contactType,
                ["contact"] = contact,
            };
            return PostAsync("/v1/nodes", body, cancellation);
        }

        private static async Task<SubmitResult> PostAsync(string path, Dictionary<string, object> body, CancellationToken cancellation)
        {
            if (!OnlineService.IsAvailable)
                return SubmitResult.Offline;
            try
            {
                using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
                using (var content = new StringContent(Json.Serialize(body), Encoding.UTF8, "application/json"))
                using (var response = await OnlineService.Client.PostAsync(OnlineService.BaseUrl + path, content,
                           OnlineService.WithTimeout(timeout, 15)).ConfigureAwait(false))
                {
                    if (response.IsSuccessStatusCode)
                        return SubmitResult.Sent;
                    string text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    string code = null;
                    if (Json.TryParse(text) is Dictionary<string, object> json && json.TryGetValue("error", out var value))
                        code = value as string;
                    switch (OnlineService.GetRateLimit(response.StatusCode, text))
                    {
                        case RateLimit.Address:
                            return SubmitResult.TooMany;
                        case RateLimit.DailyQuota:
                            return SubmitResult.DailyQuota;
                    }
                    if (response.StatusCode == HttpStatusCode.Conflict || code == "duplicate")
                        return SubmitResult.Duplicate;
                    switch (code)
                    {
                        case "contact":
                            return SubmitResult.InvalidContact;
                        case "content":
                        case "name":
                        case "region":
                            return SubmitResult.InvalidContent;
                        case "url":
                            return SubmitResult.InvalidUrl;
                        default:
                            return SubmitResult.Failed;
                    }
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                return SubmitResult.Offline;
            }
        }

        /// <summary>Whether <paramref name="contact"/> looks like a contact of the given kind; the service checks again.</summary>
        public static bool IsValidContact(string contactType, string contact)
        {
            string text = (contact ?? "").Trim();
            switch (contactType)
            {
                case ContactKinds.QQ:
                    return Regex.IsMatch(text, "^[1-9][0-9]{4,11}$");
                case ContactKinds.Email:
                    return text.Length <= 254 && Regex.IsMatch(text, @"^[^\s@]{1,64}@[^\s@.]+(\.[^\s@.]+)+$");
                case ContactKinds.Phone:
                    return Regex.IsMatch(Regex.Replace(text, @"[\s()-]", ""),
                        @"^\+?[0-9]{6,15}$");
                default:
                    return false;
            }
        }
    }
}
