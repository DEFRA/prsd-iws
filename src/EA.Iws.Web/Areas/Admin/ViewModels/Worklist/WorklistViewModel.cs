namespace EA.Iws.Web.Areas.Admin.ViewModels.Worklist
{
    using Core.ImportNotificationAssessment;
    using Core.NotificationAssessment;

    public class WorklistViewModel
    {
        public ExportWorklistFilterViewModel ExportFilter { get; set; }
        public ExportWorklistResult ExportResult { get; set; }

        public ImportWorklistFilterViewModel ImportFilter { get; set; }
        public ImportWorklistResult ImportResult { get; set; }

        public AwaitingPaymentFilterViewModel AwaitingPaymentFilter { get; set; }
        public AwaitingPaymentWorklistResult AwaitingPaymentResult { get; set; }

        public bool ShowAwaitingPaymentTab { get; set; }
        public int AwaitingPaymentCount { get; set; }
        public bool HasInvalidNotificationCharge { get; set; }

        public NotificationStatus[] ExportStatuses { get; set; }
        public ImportNotificationStatus[] ImportStatuses { get; set; }

        public WorklistViewModel()
        {
            ExportFilter = new ExportWorklistFilterViewModel();
            ImportFilter = new ImportWorklistFilterViewModel();
            AwaitingPaymentFilter = new AwaitingPaymentFilterViewModel();
        }
    }
}
