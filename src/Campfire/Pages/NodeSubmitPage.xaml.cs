using System;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using Campfire.Link;
using Campfire.Link.Runtime;
using Campfire.Localization;
using Campfire.Online;

namespace Campfire.Pages
{
    /// <summary>
    /// Sends a self-hosted node for review. The node is tested from this computer first; once approved it joins
    /// the relay list of every Campfire.
    /// </summary>
    public partial class NodeSubmitPage : UserControl
    {
        private static readonly (string Kind, string Key)[] Contacts =
        {
            (ContactKinds.QQ, "Contact.QQ"),
            (ContactKinds.Phone, "Contact.Phone"),
        };

        private const string ContactTypeKey = "nodesubmit.contacttype";
        private const string ContactKey = "nodesubmit.contact";

        private bool _busy;

        public NodeSubmitPage()
        {
            InitializeComponent();
            Text.LanguageChanged += (sender, e) => LoadChoices();
            LoadChoices();
            CmbContact.SelectedIndex = Math.Max(0, Array.FindIndex(Contacts, c => c.Kind == AppSettings.Get(ContactTypeKey)));
            TxtContact.Text = AppSettings.Get(ContactKey) ?? "";
        }

        /// <summary>Raised after the node was sent.</summary>
        public event EventHandler Submitted;

        private void LoadChoices()
        {
            int contact = Math.Max(0, CmbContact.SelectedIndex);
            CmbContact.ItemsSource = Contacts.Select(c => Text.Get(c.Key)).ToList();
            CmbContact.SelectedIndex = contact;
        }

        private async void BtnSubmit_Click(object sender, RoutedEventArgs e)
        {
            if (_busy)
                return;
            var dialogs = Dialogs.Of(this);
            string contactType = Contacts[Math.Max(0, CmbContact.SelectedIndex)].Kind;
            string contact = TxtContact.Text.Trim();
            string name = TxtName.Text.Trim();
            string region = TxtRegion.Text.Trim();
            var urls = LinkSettings.ParseNodes(TxtUrl.Text, out var invalid);

            if (!OnlineService.IsAvailable)
            {
                await dialogs.ErrorAsync(Text.Get("Submit.FailedTitle"), Text.Get("Submit.Unavailable"));
                return;
            }
            if (urls.Count == 0 || name.Length == 0 || region.Length == 0 || contact.Length == 0)
            {
                await dialogs.ErrorAsync(Text.Get("Submit.FailedTitle"), Text.Get("NodeSubmit.Missing"));
                return;
            }
            if (urls.Count != 1 || invalid.Count > 0)
            {
                await dialogs.ErrorAsync(Text.Get("Submit.FailedTitle"), Text.Get("Submit.InvalidUrl"));
                return;
            }
            if (!Submissions.IsValidContact(contactType, contact))
            {
                await dialogs.ErrorAsync(Text.Get("Submit.FailedTitle"), Text.Get("Submit.InvalidContact"));
                return;
            }

            string url = urls[0];
            _busy = true;
            BtnSubmit.IsEnabled = false;
            try
            {
                if (EasyTierPackage.IsSupportedSystem)
                {
                    LabState.Text = Text.Get("NodeSubmit.Testing");
                    double? latency;
                    try
                    {
                        await EasyTierPackage.InstallAsync(null, CancellationToken.None);
                        latency = await NodeProbe.MeasureAsync(url, CancellationToken.None);
                    }
                    catch (Exception ex)
                    {
                        LabState.Text = "";
                        await dialogs.ErrorAsync(Text.Get("NodeSubmit.TestFailedTitle"), Text.Format("NodeSubmit.TestFailed", ex.Message));
                        return;
                    }
                    if (latency == null)
                    {
                        LabState.Text = "";
                        await dialogs.ErrorAsync(Text.Get("NodeSubmit.UnreachableTitle"), Text.Format("NodeSubmit.Unreachable", url));
                        return;
                    }
                }

                LabState.Text = Text.Get("Submit.Sending");
                var result = await Submissions.SubmitNodeAsync(url, name, region, TxtBandwidth.Text.Trim(), TxtNote.Text.Trim(),
                    contactType, contact);
                LabState.Text = "";
                if (result != SubmitResult.Sent)
                {
                    await dialogs.ErrorAsync(Text.Get("Submit.FailedTitle"), SubmitText.Describe(result));
                    return;
                }

                AppSettings.Set(ContactTypeKey, contactType);
                AppSettings.Set(ContactKey, contact);
                TxtUrl.Text = TxtName.Text = TxtRegion.Text = TxtBandwidth.Text = TxtNote.Text = "";
                Telemetry.Count("node.submit");
                await dialogs.AlertAsync(Text.Get("NodeSubmit.SentTitle"), Text.Get("NodeSubmit.Sent"));
                Submitted?.Invoke(this, EventArgs.Empty);
            }
            finally
            {
                _busy = false;
                BtnSubmit.IsEnabled = true;
            }
        }
    }
}
