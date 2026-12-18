namespace EA.Iws.Web.Areas.Admin.ViewModels.Worklist
{
    public class AwaitingPaymentFilterViewModel
    {
        public string NotificationNumber { get; set; }

        public string Notifier { get; set; }

        // Kept as text so that an amount typed with a pound sign or commas can be shown back to the user as entered.
        public string NotificationCharge { get; set; }
    }
}
