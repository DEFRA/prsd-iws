namespace EA.Iws.Web.Infrastructure
{
    using System;

    /// <summary>
    /// Marks an action that must still run when the notification can no longer be edited.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class IgnoreNotificationReadOnlyFilterAttribute : Attribute
    {
    }
}