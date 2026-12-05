using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Campfire.Localization;
using Campfire.Online;

namespace Campfire.Pages
{
    /// <summary>Sends a suggestion or problem report to the developer, with a contact for the reply.</summary>
    public partial class FeedbackPage : UserControl
    {
        private static readonly (string Kind, string Key)[] Kinds =
        {
            ("suggestion", "Feedback.Kind.Suggestion"),
            ("problem", "Feedback.Kind.Problem"),
            ("other", "Feedback.Kind.Other"),
        };

        private static readonly (string Kind, string Key)[] Contacts =
        {
            (ContactKinds.QQ, "Contact.QQ"),
            (ContactKinds.Email, "Contact.Email"),
            (ContactKinds.Phone, "Contact.Phone"),
        };

        private const string ContactTypeKey = "feedback.contacttype";
        private const string ContactKey = "feedback.contact";

        private bool _sending;

        public FeedbackPage()
        {
            InitializeComponent();
            Text.LanguageChanged += (sender, e) => LoadChoices();
            LoadChoices();
            int contact = Array.FindIndex(Contacts, c => c.Kind == AppSettings.Get(ContactTypeKey));
            CmbContact.SelectedIndex = Math.Max(0, contact);
            TxtContact.Text = AppSettings.Get(ContactKey) ?? "";
        }

        /// <summary>Fills the drop-downs in the display language and keeps the selection.</summary>
        private void LoadChoices()
        {
            int kind = Math.Max(0, CmbKind.SelectedIndex);
            int contact = Math.Max(0, CmbContact.SelectedIndex);
            CmbKind.ItemsSource = Kinds.Select(k => Text.Get(k.Key)).ToList();
            CmbContact.ItemsSource = Contacts.Select(c => Text.Get(c.Key)).ToList();
            CmbKind.SelectedIndex = kind;
            CmbContact.SelectedIndex = contact;
        }

        private async void BtnSubmit_Click(object sender, RoutedEventArgs e)
        {
            if (_sending)
                return;
            var dialogs = Dialogs.Of(this);
            string kind = Kinds[Math.Max(0, CmbKind.SelectedIndex)].Kind;
            string contactType = Contacts[Math.Max(0, CmbContact.SelectedIndex)].Kind;
            string contact = TxtContact.Text.Trim();
            string content = TxtContent.Text.Trim();

            if (!OnlineService.IsAvailable)
            {
                await dialogs.ErrorAsync(Text.Get("Submit.FailedTitle"), Text.Get("Submit.Unavailable"));
                return;
            }
            if (content.Length < 5)
            {
                await dialogs.ErrorAsync(Text.Get("Submit.FailedTitle"), Text.Get("Submit.ContentTooShort"));
                return;
            }
            if (!Submissions.IsValidContact(contactType, contact))
            {
                await dialogs.ErrorAsync(Text.Get("Submit.FailedTitle"), Text.Get("Submit.InvalidContact"));
                return;
            }

            _sending = true;
            BtnSubmit.IsEnabled = false;
            LabState.Text = Text.Get("Submit.Sending");
            SubmitResult result;
            try
            {
                result = await Submissions.SendFeedbackAsync(kind, content, contactType, contact);
            }
            finally
            {
                _sending = false;
                BtnSubmit.IsEnabled = true;
                LabState.Text = "";
            }

            if (result != SubmitResult.Sent)
            {
                await dialogs.ErrorAsync(Text.Get("Submit.FailedTitle"), SubmitText.Describe(result));
                return;
            }
            AppSettings.Set(ContactTypeKey, contactType);
            AppSettings.Set(ContactKey, contact);
            TxtContent.Text = "";
            Telemetry.Count("feedback.send");
            await dialogs.AlertAsync(Text.Get("Feedback.SentTitle"), Text.Get("Feedback.Sent"));
        }
    }

    /// <summary>Messages for the outcomes of a submission.</summary>
    internal static class SubmitText
    {
        public static string Describe(SubmitResult result)
        {
            switch (result)
            {
                case SubmitResult.Offline:
                    return Text.Get("Submit.Offline");
                case SubmitResult.TooMany:
                    return Text.Get("Submit.TooMany");
                case SubmitResult.DailyQuota:
                    return Text.Get("Online.DailyQuota");
                case SubmitResult.InvalidContact:
                    return Text.Get("Submit.InvalidContact");
                case SubmitResult.InvalidContent:
                    return Text.Get("Submit.InvalidContent");
                case SubmitResult.InvalidUrl:
                    return Text.Get("Submit.InvalidUrl");
                case SubmitResult.Duplicate:
                    return Text.Get("Submit.Duplicate");
                default:
                    return Text.Get("Submit.Failed");
            }
        }
    }
}
