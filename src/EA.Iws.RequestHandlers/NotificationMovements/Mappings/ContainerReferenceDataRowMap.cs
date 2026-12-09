namespace EA.Iws.RequestHandlers.NotificationMovements.Mappings
{
    using System.Data;
    using Core.Movement.BulkPrenotification;
    using Prsd.Core.Mapper;

    public class ContainerReferenceDataRowMap : IMap<DataRow, ContainerReferenceString>
    {
        public ContainerReferenceString Map(DataRow source)
        {
            ContainerReferenceString result = new ContainerReferenceString();

            try
            {
                result.ContainerReference = source.ItemArray[(int)PrenotificationColumnIndex.ContainerReference].ToString();
            }
            catch
            {
                //ignored
            }

            return result;
        }
    }
}
